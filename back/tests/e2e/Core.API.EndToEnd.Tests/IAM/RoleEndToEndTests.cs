using IAM.API.Configure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Shared.Infrastructure;
using Shared.Infrastructure.Authorization;
using System.Net.Http.Headers;
using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using Microsoft.Extensions.DependencyInjection;
using Shared.Application.Contracts;
using System.Net;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class RoleEndToEndTests(IamFixture fixture)
{
   // Scenario: A new user inherits the permissions of a default organization role
   // Given the shared organization with a logged-in administrator
   // When the administrator creates a role and updates it to be a default role
   // And assigns user-read and organization-admin-update permissions to it
   // And removes the organization-admin-update permission
   // And searches for the updated active role
   // And creates a user who logs in
   // Then the role appears in the search results
   // And the user's permission checks allow user reads but deny organization-admin updates
   // And the administrator's permissions and permission check allow role writes
   // And deleting the user and role succeeds
   [Fact]
   public async Task RoleFlow_ShouldCreateUpdateAssignPermissionsSearchCreateUserVerifyPermissionsAndDelete()
   {
      var (organization, adminApi) = await fixture.GetPrimaryAsync(TestContext.Current.CancellationToken);
      var roleRequest = ScenarioDataFactory.CreateRole(organization.Id);
      var roleUpdateRequest = ScenarioDataFactory.UpdateRoleAsDefault();

      var role = await adminApi.CreateRoleAsync(roleRequest, TestContext.Current.CancellationToken);
      await adminApi.UpdateRoleAsync(role.Id, roleUpdateRequest, TestContext.Current.CancellationToken);

      var userPermissions = await adminApi.SearchPermissionsAsync(
         new PermissionSearchRequest(null, "iam", "users", null, null, false),
         TestContext.Current.CancellationToken);
      var viewPermission = GetPermissionByCode(userPermissions, IamPermission.Users.Read);
      var updateOrganizationAdminPermission = GetPermissionByCode(userPermissions, IamPermission.Users.UpdateOrganizationAdmin);

      await adminApi.AssignPermissionsAsync(
         new RolePermissionAssignRequest(
            role.Id,
            [viewPermission.Id, updateOrganizationAdminPermission.Id]),
         TestContext.Current.CancellationToken);
      await adminApi.UnassignPermissionsAsync(
         new RolePermissionUnassignRequest(
            role.Id,
            [updateOrganizationAdminPermission.Id]),
         TestContext.Current.CancellationToken);

      var roles = await adminApi.SearchRolesAsync(
         new RoleSearchRequest(roleUpdateRequest.Name, null, true),
         TestContext.Current.CancellationToken);
      var userRequest = ScenarioDataFactory.CreateUser(organization.Id);
      var user = await adminApi.CreateUserAsync(userRequest, TestContext.Current.CancellationToken);
      var userApi = await fixture.Core.Api.LoginAsync(
         userRequest.Email,
         userRequest.Password,
         TestContext.Current.CancellationToken);

      var hasViewPermission = await userApi.CheckPermissionAsync(
         new PermissionCheckRequest(IamPermission.Users.Read),
         TestContext.Current.CancellationToken);
      var hasUpdateOrganizationAdminPermission = await userApi.CheckPermissionAsync(
         new PermissionCheckRequest(IamPermission.Users.UpdateOrganizationAdmin),
         TestContext.Current.CancellationToken);

      var adminUser = await adminApi.GetCurrentUserAsync(TestContext.Current.CancellationToken);
      var adminPermissions = await adminApi.GetUserRolePermissionsAsync(
         adminUser.Id,
         TestContext.Current.CancellationToken);
      Assert.Contains(adminPermissions, permission => permission.Code == IamPermission.Roles.Write);
      var adminHasRoleDeletePermission = await adminApi.CheckPermissionAsync(
         new PermissionCheckRequest(IamPermission.Roles.Write),
         TestContext.Current.CancellationToken);
      Assert.True(adminHasRoleDeletePermission.Allowed);
      await adminApi.DeleteUserAsync(user.Id, TestContext.Current.CancellationToken);
      await adminApi.DeleteRoleAsync(role.Id, TestContext.Current.CancellationToken);

      Assert.Contains(roles, searchedRole => searchedRole.Id == role.Id);
      Assert.True(hasViewPermission.Allowed);
      Assert.False(hasUpdateOrganizationAdminPermission.Allowed);
   }

   // Scenario: Role changes invalidate cached permissions and fresh logins reflect membership
   // Given the shared organization with a logged-in administrator
   // And the administrator creates a role with the user-read permission
   // When the administrator creates a user and assigns that role to the user
   // And the user logs in
   // Then the user can read users and Redis contains the grant
   // When the administrator removes the permission
   // Then the cached grant disappears and the same session is denied
   // When the grant is restored and the Redis entry is evicted
   // Then user reads succeed again with the original token
   // When the administrator removes and then reassigns the role
   // Then fresh logins deny and then allow user reads respectively
   // And deleting the user and role succeeds
   [Fact]
   public async Task RoleFlow_ShouldInvalidatePermissionsAndReflectRoleChangesOnLogin()
   {
      var (organization, adminApi) = await fixture.GetPrimaryAsync(TestContext.Current.CancellationToken);
      var roleRequest = ScenarioDataFactory.CreateRole(organization.Id);
      var userRequest = ScenarioDataFactory.CreateUser(organization.Id);

      var role = await adminApi.CreateRoleAsync(roleRequest, TestContext.Current.CancellationToken);
      var permissions = await adminApi.SearchPermissionsAsync(
         new PermissionSearchRequest(null, "iam", "users", IamPermission.Users.Read.Split('.')[2], null, false),
         TestContext.Current.CancellationToken);
      var viewPermission = GetPermissionByCode(permissions, IamPermission.Users.Read);
      await adminApi.AssignPermissionsAsync(
         new RolePermissionAssignRequest(role.Id, [viewPermission.Id]),
         TestContext.Current.CancellationToken);

      var user = await adminApi.CreateUserAsync(userRequest, TestContext.Current.CancellationToken);
      await adminApi.AssignRoleAsync(
         new RoleAssignRequest(user.Id, DateTime.UtcNow, null, [role.Id]),
         TestContext.Current.CancellationToken);
      var userApi = await fixture.Core.Api.LoginAsync(
         userRequest.Email,
         userRequest.Password,
         TestContext.Current.CancellationToken);

      var ct = TestContext.Current.CancellationToken;
      var cache = fixture.Core.Services.GetRequiredService<IRolePermissionCache>();
      Assert.Null(await cache.GetPermissionsAsync(role.Id, ct));
      await AssertUserReadAsync(userApi, user.Id, true, ct);
      var original = Assert.IsType<CachedRolePermissions>(await cache.GetPermissionsAsync(role.Id, ct));
      Assert.Contains(IamPermission.Users.Read, original.Permissions);

      await adminApi.UnassignPermissionsAsync(new RolePermissionUnassignRequest(role.Id, [viewPermission.Id]), ct);
      Assert.Null(await cache.GetPermissionsAsync(role.Id, ct));
      // Simulate an older in-flight request publishing after invalidation.
      await cache.SetPermissionsAsync(role.Id, original, DateTime.UtcNow.AddMinutes(15), ct);
      await AssertUserReadAsync(userApi, user.Id, false, ct);

      await adminApi.AssignPermissionsAsync(new RolePermissionAssignRequest(role.Id, [viewPermission.Id]), ct);
      await AssertUserReadAsync(userApi, user.Id, true, ct);
      await fixture.Core.Services.GetRequiredService<IRolePermissionCacheInvalidator>().RemoveAsync(role.Id, ct);
      await AssertUserReadAsync(userApi, user.Id, true, ct);

      using var removal = await adminApi.SendAsync(HttpMethod.Delete, "/api/v1/iam/user-access/roles/unassign",
         new RoleUnassignRequest(user.Id, [role.Id]), ct);
      await removal.EnsureSuccessStatusCodeAsync(ct);
      await AssertUserReadAsync(await LoginAsync(), user.Id, false, ct);
      await adminApi.AssignRoleAsync(new RoleAssignRequest(user.Id, DateTime.UtcNow, null, [role.Id]), ct);
      await AssertUserReadAsync(await LoginAsync(), user.Id, true, ct);

      await adminApi.DeleteUserAsync(user.Id, ct);
      await adminApi.DeleteRoleAsync(role.Id, ct);

      Task<AuthenticatedCoreApiClient> LoginAsync() => fixture.Core.Api.LoginAsync(userRequest.Email, userRequest.Password, ct);
   }

   // Scenario: Live role updates reach Core and a separate module through IAM
   // Given a user with two grants and one bearer token
   // When a third grant is added, a previous grant is removed and Redis loses the role
   // Then both hosts enforce exactly the current grants without another login
   // And concurrent reads finish before checking revocation and disabling the role
   [Fact]
   public async Task PermissionChanges_ShouldReachCoreAndStandaloneWithTheSameToken()
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = await fixture.GetPrimaryAsync(ct);
      var role = await admin.CreateRoleAsync(ScenarioDataFactory.CreateRole(organization.Id), ct);
      var permissions = await admin.SearchPermissionsAsync(new PermissionSearchRequest(null, "iam", "users", null, null, false), ct);
      var a = GetPermissionByCode(permissions, IamPermission.Users.Read);
      var b = GetPermissionByCode(permissions, IamPermission.Users.Write);
      var c = GetPermissionByCode(permissions, IamPermission.Users.UpdateOrganizationAdmin);
      await admin.AssignPermissionsAsync(new RolePermissionAssignRequest(role.Id, [a.Id, b.Id]), ct);
      var request = ScenarioDataFactory.CreateUser(organization.Id);
      var user = await admin.CreateUserAsync(request, ct);
      await admin.AssignRoleAsync(new RoleAssignRequest(user.Id, DateTime.UtcNow, null, [role.Id]), ct);
      using var login = await fixture.Core.Api.RequestLoginAsync(request.Email, request.Password, cancellationToken: ct);
      var token = (await login.ReadResultDataAsync<LoginData>(ct)).Token;
      using var coreClient = fixture.Core.CreateClient();
      var core = new AuthenticatedCoreApiClient(coreClient, token);

      var configuration = fixture.Core.Services.GetRequiredService<IConfiguration>();
      var iamBuilder = CreateHost();
      iamBuilder.Services.AddControllers().AddApplicationPart(typeof(IAM.API.Controllers.AuthorizationController).Assembly);
      iamBuilder.Services.AddIamModule(iamBuilder.Configuration);
      ApiVersioning.Configure(iamBuilder);
      await using var iam = iamBuilder.Build();
      iam.MapControllers();
      await iam.StartAsync(ct);

      var moduleBuilder = CreateHost();
      moduleBuilder.Configuration["Iam:BaseUrl"] = "http://iam/";
      moduleBuilder.Configuration["Iam:InternalApiKey"] = configuration["InternalApi:Key"];
      moduleBuilder.Services.AddSharedAuthorization(moduleBuilder.Configuration);
      moduleBuilder.Services.AddHttpClient("IamAuthorization")
         .ConfigurePrimaryHttpMessageHandler(() => iam.GetTestServer().CreateHandler());
      await using var module = moduleBuilder.Build();
      foreach (var grant in new[] { a, b, c })
         module.MapGet("/" + grant.Code, () => "ok").RequireAuthorization(new RequirePermissionAttribute(grant.Code));
      await module.StartAsync(ct);
      using var client = module.GetTestClient();
      client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

      await VerifyAsync(true, false);
      await admin.AssignPermissionsAsync(new RolePermissionAssignRequest(role.Id, [c.Id]), ct);
      await VerifyAsync(true, true);
      var pendingReads = Enumerable.Range(0, 3)
         .Select(_ => core.CheckPermissionAsync(new PermissionCheckRequest(b.Code), ct)).ToArray();
      await admin.UnassignPermissionsAsync(new RolePermissionUnassignRequest(role.Id, [b.Id]), ct);
      await Task.WhenAll(pendingReads);
      await VerifyAsync(false, true);
      await fixture.Core.Services.GetRequiredService<IRolePermissionCacheInvalidator>().RemoveAsync(role.Id, ct);
      await VerifyAsync(false, true);
      await admin.UpdateRoleAsync(role.Id, new RoleUpdateRequest(role.Name, role.Description, false, false), ct);
      await VerifyAsync(false, false, false);
      await admin.DeleteUserAsync(user.Id, ct);
      await admin.DeleteRoleAsync(role.Id, ct);

      WebApplicationBuilder CreateHost()
      {
         var builder = WebApplication.CreateBuilder();
         builder.WebHost.UseTestServer();
         foreach (var key in new[] { "ConnectionStrings:IamDb", "ConnectionStrings:Redis", "Jwt:Secret", "InternalApi:Key" })
            builder.Configuration[key] = configuration[key];
         JWTAuthentication.Configure(builder);
         return builder;
      }

      async Task VerifyAsync(bool write, bool updateAdmin, bool read = true)
      {
         foreach (var (grant, allowed) in new[] { (a, read), (b, write), (c, updateAdmin) })
         {
            using var response = await client.GetAsync("/" + grant.Code, ct);
            Assert.Equal(allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal(allowed, (await core.CheckPermissionAsync(new PermissionCheckRequest(grant.Code), ct)).Allowed);
         }
      }
   }

   private static async Task AssertUserReadAsync(AuthenticatedCoreApiClient api, Guid userId, bool allowed, CancellationToken ct)
   {
      var check = await api.CheckPermissionAsync(new PermissionCheckRequest(IamPermission.Users.Read), ct);
      Assert.Equal(allowed, check.Allowed);
      using var response = await api.SendAsync(HttpMethod.Get, $"/api/v1/iam/users/{userId}", cancellationToken: ct);
      Assert.Equal(allowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden, response.StatusCode);
   }

   private static PermissionDto GetPermissionByCode(
      IReadOnlyCollection<PermissionDto> permissions,
      string code)
   {
      return permissions.First(permission => string.Equals(permission.Code, code, StringComparison.OrdinalIgnoreCase));
   }
}
