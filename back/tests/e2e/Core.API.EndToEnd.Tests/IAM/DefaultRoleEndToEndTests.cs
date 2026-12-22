using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using IAM.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Application.Contracts;
using Shared.Domain;
using Shared.Domain.Interfaces;
using Shared.Domain.Messages;
using Shared.Infrastructure;
using System.Net;
using System.Net.Http.Json;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class DefaultRoleEndToEndTests(IamFixture fixture)
{
   // Scenario: Registration rejects a malformed or dangling default role
   // Given a valid registration request and an invalid global role parameter
   // When a user or an organization is registered
   // Then the API returns a controlled role error without revealing the configured value
   // And no organization, user or role assignment is added
   // And the same registration succeeds after the setting is restored
   [Theory]
   [InlineData(true, true)]
   [InlineData(true, false)]
   [InlineData(false, true)]
   [InlineData(false, false)]
   public async Task Registration_ShouldRejectInvalidDefaultAndRecover(bool registerOrganization, bool malformed)
   {
      var ct = TestContext.Current.CancellationToken;
      var request = ScenarioDataFactory.CreateOrganization();
      var key = registerOrganization ? IamParam.Role.DefaultRoleIdForOrganizationAdministrator : IamParam.Role.DefaultRoleIdForNewUser;
      var invalid = malformed ? "invalid-role-id" : Guid.NewGuid().ToString();
      using var client = fixture.Core.CreateClient();
      Func<Task<HttpResponseMessage>> register;
      if (registerOrganization)
      {
         register = () => client.PostAsJsonAsync("/api/v1/iam/organizations", request, ct);
      }
      else
      {
         var (organization, admin) = await fixture.GetPrimaryAsync(ct);
         var user = ScenarioDataFactory.CreateUser(organization.Id);
         register = () => admin.SendAsync(HttpMethod.Post, "/api/v1/iam/users", user, ct);
      }

      using var scope = fixture.Core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var shared = scope.ServiceProvider.GetRequiredService<SharedDbContext>();
      var cache = scope.ServiceProvider.GetRequiredService<IParameterCacheRespository>();
      var parameter = await shared.Parameters.SingleAsync(p => p.Key == key, ct);
      var original = parameter.Value;
      var before = await CountsAsync();
      try
      {
         await SetDefaultAsync(invalid, ct);
         using var rejected = await register();
         Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
         var body = await rejected.Content.ReadAsStringAsync(ct);
         Assert.Contains(SharedTranslatedMessagesProvider.NotFoundDetailedError, body);
         Assert.DoesNotContain(invalid, body);
         Assert.Equal(before, await CountsAsync());
      }
      finally
      {
         await SetDefaultAsync(original, CancellationToken.None);
      }

      using var accepted = await register();
      await accepted.EnsureSuccessStatusCodeAsync(ct);
      Assert.Equal((before.Organizations + (registerOrganization ? 1 : 0), before.Users + 1, before.Links + 1), await CountsAsync());

      async Task SetDefaultAsync(string value, CancellationToken token)
      {
         parameter.Value = value;
         await shared.SaveChangesAsync(token);
         await cache.RemoveAsync(key, token);
      }

      async Task<(int Organizations, int Users, int Links)> CountsAsync() =>
         (await db.Organizations.CountAsync(ct), await db.Users.CountAsync(ct), await db.UserRoles.CountAsync(ct));
   }

   // Scenario: Seeded roles stay consistent across cold and warm registrations
   // Given active global user and organization administrator roles and their stored parameters
   // When two organizations and their users register before and after the cache warms
   // Then each account receives exactly the role referenced by its parameter
   // And the administrator has profile management while the user has only personal grants
   // And neither role grants global organization management
   [Fact]
   public async Task SeededRoles_ShouldMatchParametersGrantsAndPersistedAssignments()
   {
      var ct = TestContext.Current.CancellationToken;
      using var scope = fixture.Core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var shared = scope.ServiceProvider.GetRequiredService<SharedDbContext>();
      var cache = scope.ServiceProvider.GetRequiredService<IParameterCacheRespository>();
      var parameters = scope.ServiceProvider.GetRequiredService<IParameterService>();
      var adminId = await ReadDefaultAsync(IamParam.Role.DefaultRoleIdForOrganizationAdministrator, "Organization Admin");
      var userId = await ReadDefaultAsync(IamParam.Role.DefaultRoleIdForNewUser, "User");
      Assert.NotEqual(adminId, userId);

      var adminGrants = await GrantsAsync(adminId);
      var userGrants = await GrantsAsync(userId);
      Assert.Contains(IamPermission.OrganizationProfile.Write, adminGrants);
      Assert.Contains(IamPermission.Users.Write, adminGrants);
      Assert.Contains(SharedPermission.Parameters.MyOrganization, adminGrants);
      Assert.Contains(SharedPermission.Parameters.Override, adminGrants);
      Assert.DoesNotContain(SharedPermission.Parameters.Write, adminGrants);
      string[] personalGrants =
      [
         IamPermission.UserProfile.Read, IamPermission.UserProfile.Write, IamPermission.UserProfile.Delete,
         IamPermission.UserProfile.ViewAccess, SharedPermission.Parameters.Me
      ];
      Assert.Equal(personalGrants.Order(), userGrants.Order());
      Assert.DoesNotContain(IamPermission.Organizations.Write, adminGrants);
      Assert.DoesNotContain(IamPermission.Organizations.Read, adminGrants);

      for (var pass = 0; pass < 2; pass++)
      {
         var request = ScenarioDataFactory.CreateOrganization();
         var organization = await fixture.Core.Api.CreateOrganizationAsync(request, ct);
         var admin = await fixture.Core.Api.LoginAsync(request.User.Email, request.User.Password, ct);
         var me = await admin.GetCurrentUserAsync(ct);
         var user = await admin.CreateUserAsync(ScenarioDataFactory.CreateUser(organization.Id), ct);
         Assert.Equal(adminId, await db.UserRoles.Where(link => link.UserId == me.Id).Select(link => link.RoleId).SingleAsync(ct));
         Assert.Equal(userId, await db.UserRoles.Where(link => link.UserId == user.Id).Select(link => link.RoleId).SingleAsync(ct));
         Assert.Equal(adminId, await parameters.GetGuidAsync(IamParam.Role.DefaultRoleIdForOrganizationAdministrator, ct));
         Assert.Equal(userId, await parameters.GetGuidAsync(IamParam.Role.DefaultRoleIdForNewUser, ct));
      }

      async Task<Guid> ReadDefaultAsync(string key, string name)
      {
         var role = await db.Roles.SingleAsync(r => r.Name == name && r.OrganizationId == null, ct);
         Assert.True(role.IsActive);
         var setting = await shared.Parameters.SingleAsync(p => p.Key == key, ct);
         Assert.Equal(role.Id, Guid.Parse(setting.Value));
         await cache.RemoveAsync(key, ct);
         return role.Id;
      }

      Task<List<string>> GrantsAsync(Guid id) => db.RolePermissions
         .Where(link => link.RoleId == id && link.Permission.IsActive)
         .Select(link => link.Permission.Code).ToListAsync(ct);
   }
}
