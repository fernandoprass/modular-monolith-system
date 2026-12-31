using Contacts.Domain;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Shared.Domain;
using Shared.Infrastructure.Authorization;
using Shared.Infrastructure.ExceptionHandling;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Net;
using System.Text.Json;

namespace Contacts.API.Tests;

public class HealthTests
{
   private readonly string _secret = Guid.NewGuid().ToString("N");

   private WebApplicationFactory<Program> CreateHost() =>
      new WebApplicationFactory<Program>()
         .WithWebHostBuilder(builder =>
         {
            builder.UseSetting("Jwt:Secret", _secret);
            builder.UseSetting("Iam:BaseUrl", "https://iam/");
            builder.UseSetting("Iam:InternalApiKey", "test-key");
            builder.UseSetting("ConnectionStrings:SharedDb", "Host=localhost;Database=shared_test");
            builder.UseSetting("ConnectionStrings:Redis", "localhost:6379,abortConnect=false");
            builder.UseSetting("ConnectionStrings:ContactsDb", "Host=localhost;Database=contacts_test");
         });

   [Fact]
   public async Task HostUsesSharedExceptionHandlingAndRawJwtClaims()
   {
      await using var factory = CreateHost();
      factory.Services.GetServices<IExceptionHandler>().Should().ContainSingle()
         .Which.Should().BeOfType<SharedGlobalExceptionHandler>();
      var bearer = factory.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
         .Get(JwtBearerDefaults.AuthenticationScheme);
      bearer.MapInboundClaims.Should().BeFalse();
      bearer.TokenValidationParameters.ValidateLifetime.Should().BeTrue();
   }

   [Fact]
   public async Task HealthIsAvailableWithoutCredentials()
   {
      await using var factory = CreateHost();
      using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
      var token = TestContext.Current.CancellationToken;
      using var response = await client.GetAsync("/api/v1/contacts/health", token);

      response.StatusCode.Should().Be(HttpStatusCode.OK);
      using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
      json.RootElement.GetProperty("module").GetString().Should().Be("Contacts");
      json.RootElement.GetProperty("status").GetString().Should().Be("Ok");
   }

   [Theory]
   [InlineData("/permission-probe", SharedPermission.Lookups.Read, true, HttpStatusCode.OK)]
   [InlineData("/permission-probe", SharedPermission.Lookups.Read, false, HttpStatusCode.Forbidden)]
   [InlineData("/api/v1/contacts/people/document-types", ContactsPermission.People.Read, true, HttpStatusCode.OK)]
   [InlineData("/api/v1/contacts/people/document-types", ContactsPermission.People.Read, false, HttpStatusCode.Forbidden)]
   [InlineData("/api/v1/contacts/people", ContactsPermission.People.Read, false, HttpStatusCode.Forbidden)]
   public async Task ProtectedRouteUsesIam(string route, string permission, bool allowed, HttpStatusCode expected)
   {
      var ct = TestContext.Current.CancellationToken;
      var jwt = new JwtSecurityToken(SharedConst.Security.Claim.Issuer, SharedConst.Security.Claim.Audience,
         expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret)), SecurityAlgorithms.HmacSha256));
      var token = new JwtSecurityTokenHandler().WriteToken(jwt);
      var iam = new IamHandler(allowed, token, permission);
      await using var factory = CreateHost().WithWebHostBuilder(builder => builder.ConfigureServices(services =>
      {
         var manager = (ApplicationPartManager)services.Single(service =>
            service.ServiceType == typeof(ApplicationPartManager)).ImplementationInstance!;
         manager.ApplicationParts.Add(new AssemblyPart(typeof(ProbeController).Assembly));
         services.AddHttpClient("IamAuthorization").ConfigurePrimaryHttpMessageHandler(() => iam);
      }));
      using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
      using var anonymous = await client.GetAsync(route, ct);
      anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
      client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
      using var response = await client.GetAsync(route, ct);

      response.StatusCode.Should().Be(expected);
      iam.Calls.Should().Be(1);
   }

   private sealed class IamHandler(bool allowed, string token, string permission) : HttpMessageHandler
   {
      public int Calls { get; private set; }

      protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
      {
         Calls++;
         request.Method.Should().Be(HttpMethod.Post);
         request.RequestUri.Should().Be(new Uri("https://iam/api/v1/iam/authorization/check"));
         request.Headers.Authorization?.Parameter.Should().Be(token);
         request.Headers.GetValues("X-Internal-Api-Key").Should().Equal("test-key");
         var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
         body.GetProperty("permission").GetString().Should().Be(permission);
         return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { allowed }) };
      }
   }
}

// Registered only in the test host.
public sealed class ProbeController : ControllerBase
{
   [HttpGet("/permission-probe")]
   [RequirePermission(SharedPermission.Lookups.Read)]
   public IActionResult Get() => Ok();
}
