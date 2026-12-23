using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.API.Controllers;
using IAM.Domain.DTOs.Requests;
using IAM.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sentinel.API.Controllers;
using Sentinel.Domain;
using Microsoft.IdentityModel.Tokens;
using Shared.Domain;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Net;
using System.Net.Http.Headers;

namespace Core.API.EndToEnd.Tests.CrossModule;

[Collection<MessagingCollection>]
public class StandaloneAuthorizationTests(MessagingFixture fixture, CoreApiTestFixture core)
{
   // Scenario: A standalone API delegates to IAM over HTTP
   // Given the real IAM and Sentinel hosts with a shared signing key and internal key
   // When a user calls the audit controller before and after a role grant is revoked
   // Then the same token changes from allowed to forbidden
   // And expired tokens receive 401
   // And a wrong internal key is denied even while the role is still authorized
   // And a fresh system administrator token bypasses the revoked grant
   [Fact]
   public async Task Sentinel_ShouldUseStandaloneIamForLiveDecisions()
   {
      var ct = TestContext.Current.CancellationToken;
      var settings = core.Services.GetRequiredService<IConfiguration>();
      await using var iam = new WebApplicationFactory<AuthorizationController>().WithWebHostBuilder(builder =>
      {
         Configure(builder);
         builder.UseSetting("ConnectionStrings:IamDb", settings["ConnectionStrings:IamDb"]);
         builder.UseSetting("InternalApi:Key", "standalone-test-key");
      });
      iam.UseKestrel(0);
      using var iamHttp = iam.CreateClient();
      var api = new CoreApiClient(iamHttp);
      var role = await fixture.Admin.CreateRoleAsync(ScenarioDataFactory.CreateRole(fixture.OrganizationId), ct);
      using var scope = core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var permission = await db.Permissions.SingleAsync(p => p.Code == SentinelPermission.AuditLogs.Read, ct);
      await fixture.Admin.AssignPermissionsAsync(new RolePermissionAssignRequest(role.Id, [permission.Id]), ct);
      var request = ScenarioDataFactory.CreateUser(fixture.OrganizationId);
      var user = await fixture.Admin.CreateUserAsync(request, ct);
      await fixture.Admin.AssignRoleAsync(new RoleAssignRequest(user.Id, DateTime.UtcNow, null, [role.Id]), ct);
      using var login = await api.RequestLoginAsync(request.Email, request.Password, cancellationToken: ct);
      await login.EnsureSuccessStatusCodeAsync(ct);
      var token = (await login.ReadResultDataAsync<LoginData>(ct)).Token;

      await using var sentinel = CreateSentinel("standalone-test-key");
      using var client = sentinel.CreateClient();
      const string path = "/api/v1/sentinel/logs/audit";
      using var anonymous = await client.GetAsync(path, ct);
      Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
      var expired = new JwtSecurityToken(SharedConst.Security.Claim.Issuer, SharedConst.Security.Claim.Audience,
         notBefore: DateTime.UtcNow.AddHours(-2), expires: DateTime.UtcNow.AddHours(-1),
         signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings["Jwt:Secret"]!)),
            SecurityAlgorithms.HmacSha256));
      client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(expired));
      using var expiredResponse = await client.GetAsync(path, ct);
      Assert.Equal(HttpStatusCode.Unauthorized, expiredResponse.StatusCode);
      client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
      using var allowed = await client.GetAsync(path, ct);
      await allowed.EnsureSuccessStatusCodeAsync(ct);

      await using var invalid = CreateSentinel("wrong-test-key");
      using var wrong = invalid.CreateClient();
      wrong.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;
      using var rejected = await wrong.GetAsync(path, ct);
      Assert.Equal(HttpStatusCode.Forbidden, rejected.StatusCode);

      await fixture.Admin.UnassignPermissionsAsync(new RolePermissionUnassignRequest(role.Id, [permission.Id]), ct);
      using var revoked = await client.GetAsync(path, ct);
      Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);
      var account = await db.Users.SingleAsync(u => u.Id == user.Id, ct);
      account.IsSystemAdmin = true;
      await db.SaveChangesAsync(ct);
      using var adminLogin = await api.RequestLoginAsync(request.Email, request.Password, cancellationToken: ct);
      await adminLogin.EnsureSuccessStatusCodeAsync(ct);
      var adminToken = (await adminLogin.ReadResultDataAsync<LoginData>(ct)).Token;
      client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
      using var bypass = await client.GetAsync(path, ct);
      await bypass.EnsureSuccessStatusCodeAsync(ct);
      account.IsSystemAdmin = false;
      await db.SaveChangesAsync(ct);
      await fixture.Admin.DeleteUserAsync(user.Id, ct);
      await fixture.Admin.DeleteRoleAsync(role.Id, ct);

      void Configure(IWebHostBuilder builder)
      {
         builder.UseEnvironment("EndToEnd");
         builder.UseSetting("Kestrel:Endpoints:Http:Url", "http://127.0.0.1:0");
         builder.UseSetting("ConnectionStrings:Redis", settings["ConnectionStrings:Redis"]);
         builder.UseSetting("Jwt:Secret", settings["Jwt:Secret"]);
      }

      WebApplicationFactory<LogController> CreateSentinel(string key)
      {
         var factory = new WebApplicationFactory<LogController>().WithWebHostBuilder(builder =>
         {
            Configure(builder);
            builder.UseSetting("ConnectionStrings:SentinelDb", fixture.MongoUrl);
            builder.UseSetting("Sentinel:HostedServicesEnabled", "false");
            builder.UseSetting("Iam:BaseUrl", iamHttp.BaseAddress!.AbsoluteUri);
            builder.UseSetting("Iam:InternalApiKey", key);
         });
         factory.UseKestrel(0);
         return factory;
      }
   }
}
