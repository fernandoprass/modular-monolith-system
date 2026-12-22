using Core.API.EndToEnd.Tests.Infrastructure;
using Courier.Domain;
using Courier.Domain.Entities;
using Courier.Domain.Enums;
using Courier.Domain.Interfaces.Repositories;
using Courier.Domain.ValueObjects;
using Courier.Infrastructure;
using Courier.Infrastructure.BackgroundServices;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using IAM.Domain;
using IAM.Domain.Entities;
using IAM.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sentinel.Domain;
using Sentinel.Infrastructure;
using Sentinel.Infrastructure.BackgroundServices;
using Shared.Domain;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Enums;
using IConnectionMultiplexer = StackExchange.Redis.IConnectionMultiplexer;

namespace Core.API.EndToEnd.Tests.CrossModule;

[CollectionDefinition(DisableParallelization = true)]
public sealed class MessagingCollection : ICollectionFixture<MessagingFixture>
{
}

public sealed class MessagingFixture(CoreApiTestFixture core) : IAsyncLifetime
{
   private const int MongoPort = 27017;
   private readonly IContainer _mongo = new ContainerBuilder("mongo:7.0")
      .WithPortBinding(MongoPort, true)
      .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(MongoPort))
      .Build();
   private IAsyncDisposable? _host;

   public AuthenticatedCoreApiClient Admin { get; private set; } = null!;
   internal string MongoUrl => $"mongodb://{_mongo.Hostname}:{_mongo.GetMappedPublicPort(MongoPort)}";
   public Guid OrganizationId { get; private set; }
   public Guid UserId { get; private set; }
   public string OrganizationName { get; private set; } = null!;
   public string Email { get; private set; } = null!;
   public CourierDbContext Courier { get; private set; } = null!;

   public async ValueTask InitializeAsync()
   {
      var ct = TestContext.Current.CancellationToken;
      await _mongo.StartAsync(ct);
      var uri = MongoUrl;
      var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
      {
         ["ConnectionStrings:SentinelDb"] = uri,
         ["ConnectionStrings:CourierDb"] = uri
      }).Build();
      var sentinel = new SentinelDbContext(configuration);
      Courier = new CourierDbContext(configuration);
      await sentinel.ConfigureIndexesAsync(ct);
      await Courier.ConfigureIndexesAsync(ct);

      // Start at the end of each stream so earlier IAM tests do not become delivery work.
      var redis = core.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();
      await redis.StreamCreateConsumerGroupAsync(SentinelConst.Redis.AuditLogEventsStream,
         SentinelConst.Redis.AuditConsumerGroup, "$", createStream: true);
      await redis.StreamCreateConsumerGroupAsync(CourierConst.Redis.MessageRequestsStream,
         CourierConst.Redis.MessageRequestConsumerGroup, "$", createStream: true);

      // Reuse the assembly's PostgreSQL and Redis. Only this host runs the two consumers.
      var host = core.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
      {
         services.AddSingleton(sentinel);
         services.AddSingleton(Courier);
         services.AddHostedService<AuditLogConsumer>();
         services.AddHostedService<MessageRequestConsumer>();
      }));
      _host = host;
      var api = new CoreApiClient(host.CreateClient());
      using var scope = host.Services.CreateScope();
      var templates = scope.ServiceProvider.GetRequiredService<ITemplateWriteRepository>();
      await templates.AddAsync(CreateWelcomeTemplate(), ct);

      var request = ScenarioDataFactory.CreateOrganization();
      var organization = await api.CreateOrganizationAsync(request, ct);
      OrganizationId = organization.Id;
      OrganizationName = organization.Name;
      Email = request.User.Email;
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      UserId = await db.Users.Where(u => u.OrganizationId == organization.Id).Select(u => u.Id).SingleAsync(ct);
      var role = Role.Create("Messaging", "Read audits and manage personal notifications", false, true, organization.Id);
      foreach (var code in new[] { SentinelPermission.AuditLogs.Read, CourierPermission.Notifications.Read, CourierPermission.Notifications.Write })
      {
         var permission = CoreApiTestFixture.CreatePermission(code);
         db.Permissions.Add(permission);
         role.AddPermission(permission.Id);
      }
      db.Roles.Add(role);
      db.UserRoles.Add(UserRole.Create(UserId, role.Id, DateTime.UtcNow, null));
      await db.SaveChangesAsync(ct);
      Admin = await api.LoginAsync(Email, request.User.Password, ct);
   }

   internal async Task<T> WaitForItemAsync<T>(string path, CancellationToken cancellationToken = default)
   {
      using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
      timeout.CancelAfter(TimeSpan.FromSeconds(20));
      try
      {
         while (true)
         {
            using var response = await Admin.SendAsync(HttpMethod.Get, path, cancellationToken: timeout.Token);
            await response.EnsureSuccessStatusCodeAsync(timeout.Token);
            var page = await response.ReadResultDataAsync<PagedResultDto<T>>(timeout.Token);
            if (page.TotalCount > 0)
            {
               Assert.Equal(1, page.TotalCount);
               return Assert.Single(page.Items);
            }
            await Task.Delay(250, timeout.Token);
         }
      }
      catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
      {
         throw new TimeoutException($"No {typeof(T).Name} appeared at {path} within 20 seconds.");
      }
   }

   private static Template CreateWelcomeTemplate()
   {
      var author = Guid.NewGuid();
      var template = Template.Create(IamConst.System.ModuleName, IamConst.Templates.OrganizationWelcome,
         false, NotificationSeverity.Information, RetentionPolicy.Standard, author);
      const string welcome = "Welcome {{organization.name}}.";
      template.AddTranslation(TemplateTranslation.Create(LanguageOptions.English, "Organization welcome",
         TemplateTranslationEmail.Create(welcome, $"<p>{welcome}</p>"),
         TemplateTranslationNotification.Create("Welcome", welcome, null)), author);
      return template;
   }

   public async ValueTask DisposeAsync()
   {
      try
      {
         if (_host != null) await _host.DisposeAsync();
      }
      finally
      {
         await _mongo.DisposeAsync();
      }
   }
}
