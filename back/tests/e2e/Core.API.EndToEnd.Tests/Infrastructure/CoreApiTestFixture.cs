extern alias CoreApi;

using Shared.Domain.Catalogs;

using Courier.Infrastructure.BackgroundServices;
using IAM.Domain;
using IAM.Domain.Entities;
using IAM.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Shared.Application.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Sentinel.Infrastructure.BackgroundServices;
using Shared.Domain;
using Shared.Domain.Entities;
using Shared.Domain.Enums;
using Shared.Infrastructure;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

[assembly: AssemblyFixture(typeof(Core.API.EndToEnd.Tests.Infrastructure.CoreApiTestFixture))]

namespace Core.API.EndToEnd.Tests.Infrastructure;

public sealed class CoreApiTestFixture : WebApplicationFactory<CoreApi::Program>, IAsyncLifetime
{
   private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
      .WithImage("postgres:16-alpine")
      .WithDatabase("iam")
      .WithUsername("postgres")
      .WithPassword("postgres")
      .Build();

   private readonly RedisContainer _redis = new RedisBuilder()
      .WithImage("redis:7-alpine")
      .Build();

   public CoreApiClient Api { get; private set; } = null!;

   public async ValueTask InitializeAsync()
   {
      await _postgres.StartAsync();
      await _redis.StartAsync();

      var client = CreateClient();
      Api = new CoreApiClient(client);

      await MigrateAsync();
      await SeedAsync();
   }

   public override async ValueTask DisposeAsync()
   {
      await _redis.DisposeAsync();
      await _postgres.DisposeAsync();
      await base.DisposeAsync();
   }

   protected override void ConfigureWebHost(IWebHostBuilder builder)
   {
      builder.UseEnvironment("EndToEnd");
      // Program.cs reads these settings while registering modules, before ConfigureAppConfiguration runs.
      builder.UseSetting("ConnectionStrings:IamDb", _postgres.GetConnectionString());
      builder.UseSetting("ConnectionStrings:SharedDb", _postgres.GetConnectionString());
      builder.UseSetting("ConnectionStrings:Redis", _redis.GetConnectionString());
      builder.UseSetting("ConnectionStrings:SentinelDb", "mongodb://localhost:27017");
      builder.UseSetting("ConnectionStrings:CourierDb", "mongodb://localhost:27017");
      builder.UseSetting("Jwt:Secret", "your-super-secret-jwt-key-here-make-it-long-and-secure-at-least-32-characters");
      builder.UseSetting("Jwt:ExpirationHours", "24");
      builder.UseSetting("InternalApi:Key", "test-key");
      builder.UseSetting("Sentinel:HostedServicesEnabled", "false");
      builder.UseSetting("Courier:HostedServicesEnabled", "false");
      builder.ConfigureServices(services =>
      {
         services.AddSingleton(new LookupTypeCatalog([
            .. LookupTypeCatalog.Default.All,
            new("e2e-scope", null, true, LookupCodeFormat.Text, 12),
            new("e2e-colour", null, true, LookupCodeFormat.Text, 12, SortedBy: LookupSortBy.Code, ShowCode: true)
         ]));
         services.RemoveHostedService<AuditLogConsumer>();
         services.RemoveHostedService<SystemLogConsumer>();
         services.RemoveHostedService<CourierIndexInitializer>();
         services.RemoveHostedService<MessageRequestConsumer>();
         services.RemoveHostedService<EmailDeliveryWorker>();
      });
   }

   private async Task MigrateAsync()
   {
      using var scope = Services.CreateScope();
      var iamDbContext = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var sharedDbContext = scope.ServiceProvider.GetRequiredService<SharedDbContext>();

      // Check the actual registrations before migrating or writing any test data.
      if (iamDbContext.Database.GetConnectionString() != _postgres.GetConnectionString() ||
          sharedDbContext.Database.GetConnectionString() != _postgres.GetConnectionString())
         throw new InvalidOperationException("Refusing to migrate outside the fixture PostgreSQL container.");
      var redis = scope.ServiceProvider.GetRequiredService<StackExchange.Redis.IConnectionMultiplexer>();
      if (redis.Configuration != _redis.GetConnectionString())
         throw new InvalidOperationException("The fixture must use its own Redis container.");

      await sharedDbContext.Database.MigrateAsync();
      // Shared already owns tables in this database. IAM currently has no migrations.
      if (iamDbContext.Database.GetMigrations().Any())
         await iamDbContext.Database.MigrateAsync();
      else
         await iamDbContext.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
   }

   private async Task SeedAsync()
   {
      using var scope = Services.CreateScope();
      var iamDbContext = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var sharedDbContext = scope.ServiceProvider.GetRequiredService<SharedDbContext>();

      var permissions = CreatePermissions();
      iamDbContext.Permissions.AddRange(permissions);

      var organizationAdminRole = Role.Create("Organization Admin", "Access to organization resources.", false, true, null);
      var userRole = Role.Create("User", "Access to own resources.", true, true, null);

      // Match the IAM grants in SeederRolePermissions. Global organization management is system-only.
      string[] profileGrants =
      [
         IamPermission.UserProfile.Read, IamPermission.UserProfile.Write, IamPermission.UserProfile.Delete,
         IamPermission.UserProfile.ViewAccess, SharedPermission.Parameters.Me
      ];
      string[] adminGrants =
      [
         .. profileGrants,
         IamPermission.OrganizationProfile.Read, IamPermission.OrganizationProfile.Write,
         IamPermission.OrganizationProfile.Delete, SharedPermission.Parameters.MyOrganization,
         IamPermission.Roles.Read, IamPermission.Roles.Write, IamPermission.Roles.Assign,
         SharedPermission.Parameters.Read, SharedPermission.Parameters.Override,
         IamPermission.Permissions.Read, IamPermission.Permissions.Assign,
         IamPermission.Users.Read, IamPermission.Users.Write, IamPermission.Users.UpdateOrganizationAdmin
      ];

      foreach (var code in profileGrants)
         userRole.AddPermission(permissions.Single(permission => permission.Code == code).Id);
      foreach (var code in adminGrants)
         organizationAdminRole.AddPermission(permissions.Single(permission => permission.Code == code).Id);

      iamDbContext.Roles.AddRange(organizationAdminRole, userRole);
      await iamDbContext.SaveChangesAsync();

      sharedDbContext.Parameters.AddRange(
         CreateParameter(IamParam.Security.MaxPasswordAgeInDays, ParameterType.Integer, "90", ParameterOverrideType.Organization),
         CreateParameter(IamParam.Security.LockoutDurationInMins, ParameterType.Integer, "60", ParameterOverrideType.None),
         CreateParameter(IamParam.Security.MaxFailedLoginAttempts, ParameterType.Integer, "3", ParameterOverrideType.None),
         CreateParameter(IamParam.Security.JwtExpirationInHours, ParameterType.Integer, "24", ParameterOverrideType.None),
         CreateParameter(IamParam.Role.DefaultRoleIdForOrganizationAdministrator, ParameterType.UUID, organizationAdminRole.Id.ToString(), ParameterOverrideType.None),
         CreateParameter(IamParam.Role.DefaultRoleIdForNewUser, ParameterType.UUID, userRole.Id.ToString(), ParameterOverrideType.None));

      await sharedDbContext.SaveChangesAsync();

      var parameters = scope.ServiceProvider.GetRequiredService<IParameterService>();
      Assert.Equal(userRole.Id, await parameters.GetGuidAsync(IamParam.Role.DefaultRoleIdForNewUser));
      Assert.Equal(organizationAdminRole.Id, await parameters.GetGuidAsync(IamParam.Role.DefaultRoleIdForOrganizationAdministrator));
   }

   private static List<Permission> CreatePermissions()
   {
      return typeof(IamPermission)
         .GetNestedTypes()
         .Append(typeof(SharedPermission.Parameters))
         .SelectMany(type => type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
         .Where(field => field.IsLiteral && field.FieldType == typeof(string))
         .Select(field => (string)field.GetRawConstantValue()!)
         .Distinct(StringComparer.OrdinalIgnoreCase)
         .Select(CreatePermission)
         .ToList();
   }

   internal static Permission CreatePermission(string code)
   {
      var parts = code.Split('.');

      return Permission.Create(
         parts[0],
         parts[1],
         parts[2],
         code,
         code,
         isActive: true);
   }

   private static Parameter CreateParameter(
      string key,
      ParameterType type,
      string value,
      ParameterOverrideType overrideType)
   {
      var parameterKey = new ParameterKey(key);

      return Parameter.Create(
         parameterKey.Module,
         parameterKey.Group,
         parameterKey.Name,
         parameterKey.Name,
         parameterKey.Key,
         type,
         value,
         validationRegex: null,
         validationErrorCustomMessage: null,
         listItems: null,
         externalListEndpoint: null,
         overrideType,
         isVisible: true);
   }
}

internal static class ServiceCollectionExtensions
{
   public static void RemoveHostedService<TImplementation>(this IServiceCollection services)
   {
      var descriptors = services
         .Where(descriptor => descriptor.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService)
            && descriptor.ImplementationType == typeof(TImplementation))
         .ToArray();

      foreach (var descriptor in descriptors)
      {
         services.Remove(descriptor);
      }
   }
}
