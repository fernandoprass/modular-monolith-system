extern alias CoreApi;

using Asp.Versioning;
using Core.API.EndToEnd.Tests.Infrastructure;
using Courier.API.Controllers;
using Courier.Infrastructure.BackgroundServices;
using IAM.API.Controllers;
using IAM.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sentinel.API.Controllers;
using Sentinel.Infrastructure.BackgroundServices;
using Shared.API.Controllers;
using Shared.Application.Contracts;
using Shared.Application.Services;
using Shared.Domain;
using Shared.Domain.Interfaces;
using Shared.Infrastructure;
using Shared.Infrastructure.Authorization;
using Shared.Infrastructure.ExceptionHandling;
using StackExchange.Redis;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace Core.API.EndToEnd.Tests.CrossModule;

[Collection<MessagingCollection>]
public class ApiHostCharacterizationTests(CoreApiTestFixture core, MessagingFixture messaging)
{
   private const string VersionedPath = "/api/v1/characterization";
   private const string VersionHeader = "X-Api-Version";

   private static readonly Type[] SentinelWorkers = [typeof(AuditLogConsumer), typeof(SystemLogConsumer)];
   private static readonly Type[] CourierWorkers = [typeof(CourierIndexInitializer), typeof(MessageRequestConsumer), typeof(EmailDeliveryWorker)];
   private static readonly Type[] WorkerTypes = [.. SentinelWorkers, .. CourierWorkers];

   // Scenario: Preserve authentication, versioning and composition in all API hosts
   // Given the actual API startup and a token issued by IAM
   // And a test controller that exposes version and authorization outcomes
   // When anonymous, authorized and invalid requests reach the host
   // Then the host preserves its HTTP and claim behavior
   // And it registers the intended controllers, scoped services and workers
   [Theory]
   [InlineData("Core", "Core,IAM,Sentinel,Courier,Shared", true, true, true)]
   [InlineData("Shared", "Shared", false, false, false)]
   [InlineData("IAM", "IAM", true, true, true)]
   [InlineData("Sentinel", "Sentinel", false, true, false)]
   [InlineData("Courier", "Courier", false, true, false)]
   public Task Host_ShouldPreserveCurrentApiBehavior(
      string host, string controllerModules, bool localPermissions, bool readsVersionHeader, bool usesRawClaims)
   {
      return host switch
      {
         "Core" => VerifyHostAsync<CoreApi::Program>([.. SentinelWorkers, .. CourierWorkers]),
         "Shared" => VerifyHostAsync<LookupController>([]),
         "IAM" => VerifyHostAsync<AuthorizationController>([]),
         "Sentinel" => VerifyHostAsync<LogController>(SentinelWorkers),
         "Courier" => VerifyHostAsync<EmailController>(CourierWorkers),
         _ => throw new ArgumentOutOfRangeException(nameof(host))
      };

      async Task VerifyHostAsync<TEntryPoint>(Type[] expectedWorkers) where TEntryPoint : class
      {
         var ct = TestContext.Current.CancellationToken;
         var settings = core.Services.GetRequiredService<IConfiguration>();
         var jwtSecret = settings["Jwt:Secret"]!;
         Type[] registeredWorkers = [];
         await using var factory = new WebApplicationFactory<TEntryPoint>().WithWebHostBuilder(builder =>
         {
            builder.UseEnvironment("EndToEnd");
            builder.UseSetting("ConnectionStrings:IamDb", settings["ConnectionStrings:IamDb"]);
            builder.UseSetting("ConnectionStrings:SharedDb", host == "Sentinel" ? "" : settings["ConnectionStrings:SharedDb"]);
            builder.UseSetting("ConnectionStrings:Redis", settings["ConnectionStrings:Redis"]);
            builder.UseSetting("ConnectionStrings:SentinelDb", messaging.MongoUrl);
            builder.UseSetting("ConnectionStrings:CourierDb", messaging.MongoUrl);
            builder.UseSetting("Jwt:Secret", jwtSecret);
            builder.UseSetting("Iam:BaseUrl", "https://iam.example/");
            builder.UseSetting("Iam:InternalApiKey", settings["InternalApi:Key"]);
            builder.UseSetting("Sentinel:HostedServicesEnabled", "true");
            builder.UseSetting("Courier:HostedServicesEnabled", "true");
            builder.ConfigureServices(services =>
            {
               services.AddControllers().AddApplicationPart(typeof(ApiCharacterizationController).Assembly);
               if (!localPermissions)
               {
                  services.AddHttpClient("IamAuthorization")
                     .ConfigurePrimaryHttpMessageHandler(() => core.Server.CreateHandler());
               }

               var workers = services.Where(descriptor => descriptor.ServiceType == typeof(IHostedService)
                  && descriptor.ImplementationType is { } type && WorkerTypes.Contains(type)).ToArray();
               registeredWorkers = workers.Select(descriptor => descriptor.ImplementationType!).ToArray();
               // Isolate HTTP startup from the worker databases and consumers.
               foreach (var worker in workers)
                  services.Remove(worker);
            });
         });
         using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
         {
            BaseAddress = new Uri("https://localhost")
         });

         Assert.Equal(expectedWorkers.Select(type => type.Name).Order(), registeredWorkers.Select(type => type.Name).Order());
         var controllers = factory.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Select(action => action.ControllerTypeInfo.Assembly.GetName().Name!)
            .Where(assembly => assembly != typeof(ApiCharacterizationController).Assembly.GetName().Name)
            .Distinct()
            .Order();
         Assert.Equal(controllerModules.Split(',').Select(module => module + ".API").Order(), controllers);

         var schemes = factory.Services.GetRequiredService<IAuthenticationSchemeProvider>();
         Assert.Equal(JwtBearerDefaults.AuthenticationScheme, Assert.Single(await schemes.GetAllSchemesAsync()).Name);
         Assert.Equal(JwtBearerDefaults.AuthenticationScheme, (await schemes.GetDefaultAuthenticateSchemeAsync())?.Name);
         Assert.Equal(JwtBearerDefaults.AuthenticationScheme, (await schemes.GetDefaultChallengeSchemeAsync())?.Name);
         var options = factory.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
         Assert.Equal(!usesRawClaims, options.MapInboundClaims);
         Assert.Equal(usesRawClaims ? JwtRegisteredClaimNames.Sub : System.Security.Claims.ClaimsIdentity.DefaultNameClaimType,
            options.TokenValidationParameters.NameClaimType);
         Assert.Equal(usesRawClaims ? SharedConst.Security.Claim.Role : System.Security.Claims.ClaimsIdentity.DefaultRoleClaimType,
            options.TokenValidationParameters.RoleClaimType);
         Assert.Equal(TokenValidationParameters.DefaultClockSkew, options.TokenValidationParameters.ClockSkew);

         using var scope = factory.Services.CreateScope();
         var services = scope.ServiceProvider;
         var user = Assert.Single(services.GetServices<IUserContext>());
         Assert.Same(user, services.GetRequiredService<IUserContext>());
         using var secondScope = factory.Services.CreateScope();
         Assert.NotSame(user, secondScope.ServiceProvider.GetRequiredService<IUserContext>());
         Assert.Single(services.GetServices<IAuthorizationHandler>(), handler => handler is PermissionAuthorizationHandler);
         Assert.IsType<SharedGlobalExceptionHandler>(Assert.Single(services.GetServices<IExceptionHandler>()));
         var publisher = Assert.Single(services.GetServices<IExceptionSystemLogPublisher>());
         Assert.Equal(host == "Sentinel" ? "SentinelExceptionSystemLogPublisher" : nameof(ExceptionSystemLogPublisher),
            publisher.GetType().Name);
         Assert.Single(services.GetServices<IConnectionMultiplexer>());
         var evaluator = services.GetRequiredService<IPermissionEvaluator>();
         Assert.Equal(localPermissions ? typeof(PermissionEvaluator).Name : "IamPermissionClient", evaluator.GetType().Name);
         if (host == "Sentinel")
            Assert.Null(services.GetService<SharedDbContext>());
         else
            Assert.NotNull(services.GetService<SharedDbContext>());

         var versioning = factory.Services.GetRequiredService<IOptions<ApiVersioningOptions>>().Value;
         Assert.Equal(new ApiVersion(1), versioning.DefaultApiVersion);
         Assert.True(versioning.AssumeDefaultVersionWhenUnspecified);
         Assert.True(versioning.ReportApiVersions);
         var headerOnly = new DefaultHttpContext { RequestServices = factory.Services }.Request;
         headerOnly.Headers[VersionHeader] = "2";
         Assert.Equal(readsVersionHeader ? ["2"] : Array.Empty<string>(), versioning.ApiVersionReader.Read(headerOnly));

         using var versionOne = await client.GetAsync(VersionedPath, ct);
         Assert.Equal(HttpStatusCode.OK, versionOne.StatusCode);
         // The hosts configure versioning but do not integrate it with MVC.
         Assert.False(versionOne.Headers.Contains("api-supported-versions"));
         using var unsupported = await client.GetAsync("/api/v2/characterization", ct);
         Assert.Equal(HttpStatusCode.OK, unsupported.StatusCode);
         using var omitted = await client.GetAsync("/api/characterization", ct);
         Assert.Equal(HttpStatusCode.NotFound, omitted.StatusCode);
         using var conflictingRequest = new HttpRequestMessage(HttpMethod.Get, VersionedPath);
         conflictingRequest.Headers.Add(VersionHeader, "2");
         using var conflicting = await client.SendAsync(conflictingRequest, ct);
         Assert.Equal(HttpStatusCode.OK, conflicting.StatusCode);

         if (host != "Shared")
         {
            using var health = await client.GetAsync($"/api/v1/{host.ToLowerInvariant()}/health", ct);
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
         }

         const string identityPath = VersionedPath + "/identity";
         using var anonymous = await client.GetAsync(identityPath, ct);
         Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

         var registration = ScenarioDataFactory.CreateOrganization();
         var organization = await core.Api.CreateOrganizationAsync(registration, ct);
         using var login = await core.Api.RequestLoginAsync(registration.User.Email, registration.User.Password, cancellationToken: ct);
         await login.EnsureSuccessStatusCodeAsync(ct);
         var token = (await login.ReadResultDataAsync<LoginData>(ct)).Token;
         var issued = new JwtSecurityTokenHandler().ReadJwtToken(token);
         var roles = issued.Claims.Where(claim => claim.Type == SharedConst.Security.Claim.Role).Select(claim => claim.Value).ToArray();
         Assert.NotEmpty(roles);
         client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, token);
         var identity = await client.GetFromJsonAsync<CharacterizedIdentity>(identityPath, ct);
         Assert.NotNull(identity);
         Assert.Equal(Guid.Parse(issued.Subject), identity.UserId);
         Assert.Equal(organization.Id, identity.OrganizationId);
         Assert.Equal(roles, identity.Roles);
         using var granted = await client.GetAsync(VersionedPath + "/permitted", ct);
         Assert.Equal(HttpStatusCode.OK, granted.StatusCode);
         using var denied = await client.GetAsync(VersionedPath + "/restricted", ct);
         Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

         var now = DateTime.UtcNow;
         var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
         var unrelatedKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("an-independent-signing-key-used-only-by-this-test"));
         foreach (var (issuer, audience, key, expiry) in new[]
         {
            (issued.Issuer, issued.Audiences.Single(), signingKey, now.AddHours(-1)),
            ("invalid-issuer", issued.Audiences.Single(), signingKey, now.AddHours(1)),
            (issued.Issuer, "invalid-audience", signingKey, now.AddHours(1)),
            (issued.Issuer, issued.Audiences.Single(), unrelatedKey, now.AddHours(1))
         })
         {
            var invalid = new JwtSecurityToken(issuer, audience, issued.Claims.Where(claim => claim.Type == JwtRegisteredClaimNames.Sub),
               now.AddHours(-2), expiry, new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme,
               new JwtSecurityTokenHandler().WriteToken(invalid));
            using var rejected = await client.GetAsync(identityPath, ct);
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
         }
      }
   }
}

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/characterization")]
public sealed class ApiCharacterizationController : ControllerBase
{
   [HttpGet]
   [AllowAnonymous]
   public IActionResult Version() => Ok();

   [HttpGet("identity")]
   [Authorize]
   public CharacterizedIdentity Identity([FromServices] IUserContext user) =>
      new(user.UserId, user.OrganizationId, User.Identities
         .SelectMany(identity => identity.FindAll(identity.RoleClaimType))
         .Select(claim => claim.Value).ToArray());

   [HttpGet("permitted")]
   [RequirePermission(IamPermission.Users.Read)]
   public IActionResult Permitted() => Ok();

   [HttpGet("restricted")]
   [RequirePermission(IamPermission.Organizations.Read)]
   public IActionResult Restricted() => Ok();
}

public sealed record CharacterizedIdentity(Guid UserId, Guid OrganizationId, string[] Roles);
