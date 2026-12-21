using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using Microsoft.Extensions.DependencyInjection;
using Shared.Application.Contracts;
using System.Net;

namespace Core.API.EndToEnd.Tests.Scenarios;

public class RoleEndToEndTests(CoreApiTestFixture fixture) : IClassFixture<CoreApiTestFixture>
{
   private readonly CoreApiTestFixture _fixture = fixture;

   // Scenario: A new user inherits the permissions of a default organization role
   // Given a new organization with a logged-in administrator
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
      var organizationRequest = ScenarioDataFactory.CreateOrganization();
      var organization = await _fixture.Api.CreateOrganizationAsync(
         organizationRequest,
         TestContext.Current.CancellationToken);
      var adminApi = await _fixture.Api.LoginAsync(
         organizationRequest.User.Email,
         organizationRequest.User.Password,
         TestContext.Current.CancellationToken);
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
      var userApi = await _fixture.Api.LoginAsync(
         userRequest.Email,
         userRequest.Password,
         TestContext.Current.CancellationToken);

      var hasViewPermission = await userApi.CheckPermissionAsync(
         new PermissionCheckRequest(IamPermission.Users.Read),
         TestContext.Current.CancellationToken);
      var hasUpdateOrganizationAdminPermission = await userApi.CheckPermissionAsync(
         new PermissionCheckRequest(IamPermission.Users.UpdateOrganizationAdmin),
         TestContext.Current.CancellationToken);

      var cleanupAdminApi = await _fixture.Api.LoginAsync(
         organizationRequest.User.Email,
         organizationRequest.User.Password,
         TestContext.Current.CancellationToken);
      var adminUser = await cleanupAdminApi.GetCurrentUserAsync(TestContext.Current.CancellationToken);
      var adminPermissions = await cleanupAdminApi.GetUserRolePermissionsAsync(
         adminUser.Id,
         TestContext.Current.CancellationToken);
      Assert.Contains(adminPermissions, permission => permission.Code == IamPermission.Roles.Write);
      var adminHasRoleDeletePermission = await cleanupAdminApi.CheckPermissionAsync(
         new PermissionCheckRequest(IamPermission.Roles.Write),
         TestContext.Current.CancellationToken);
      Assert.True(adminHasRoleDeletePermission.Allowed);
      await cleanupAdminApi.DeleteUserAsync(user.Id, TestContext.Current.CancellationToken);
      await cleanupAdminApi.DeleteRoleAsync(role.Id, TestContext.Current.CancellationToken);

      Assert.Contains(roles, searchedRole => searchedRole.Id == role.Id);
      Assert.True(hasViewPermission.Allowed);
      Assert.False(hasUpdateOrganizationAdminPermission.Allowed);
   }

   // Scenario: Role changes invalidate cached permissions and fresh logins reflect membership
   // Given a new organization with a logged-in administrator
   // And the administrator creates a role with the user-read permission
   // When the administrator creates a user and assigns that role to the user
   // And the user logs in
   // Then the user can read users and Redis contains the grant
   // When the administrator removes the permission
   // Then the cached grant disappears and the same session is denied
   // When the grant is restored and the user logs in again
   // Then user reads succeed again
   // When the administrator removes and then reassigns the role
   // Then fresh logins deny and then allow user reads respectively
   // And deleting the user and role succeeds
   [Fact]
   public async Task RoleFlow_ShouldInvalidatePermissionsAndReflectRoleChangesOnLogin()
   {
      var organizationRequest = ScenarioDataFactory.CreateOrganization();
      var organization = await _fixture.Api.CreateOrganizationAsync(
         organizationRequest,
         TestContext.Current.CancellationToken);
      var adminApi = await _fixture.Api.LoginAsync(
         organizationRequest.User.Email,
         organizationRequest.User.Password,
         TestContext.Current.CancellationToken);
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
      var userApi = await _fixture.Api.LoginAsync(
         userRequest.Email,
         userRequest.Password,
         TestContext.Current.CancellationToken);

      var ct = TestContext.Current.CancellationToken;
      var cache = _fixture.Services.GetRequiredService<IRolePermissionCache>();
      var roleKey = role.Id.ToString();
      Assert.Contains(IamPermission.Users.Read, await cache.GetPermissionsAsync(roleKey, ct));
      await AssertUserReadAsync(userApi, user.Id, true, ct);

      await adminApi.UnassignPermissionsAsync(new RolePermissionUnassignRequest(role.Id, [viewPermission.Id]), ct);
      Assert.Empty(await cache.GetPermissionsAsync(roleKey, ct));
      await AssertUserReadAsync(userApi, user.Id, false, ct);

      await adminApi.AssignPermissionsAsync(new RolePermissionAssignRequest(role.Id, [viewPermission.Id]), ct);
      await AssertUserReadAsync(await LoginAsync(), user.Id, true, ct);

      using var removal = await adminApi.SendAsync(HttpMethod.Delete, "/api/v1/iam/user-access/roles/unassign",
         new RoleUnassignRequest(user.Id, [role.Id]), ct);
      await removal.EnsureSuccessStatusCodeAsync(ct);
      await AssertUserReadAsync(await LoginAsync(), user.Id, false, ct);
      await adminApi.AssignRoleAsync(new RoleAssignRequest(user.Id, DateTime.UtcNow, null, [role.Id]), ct);
      await AssertUserReadAsync(await LoginAsync(), user.Id, true, ct);

      await adminApi.DeleteUserAsync(user.Id, ct);
      await adminApi.DeleteRoleAsync(role.Id, ct);

      Task<AuthenticatedCoreApiClient> LoginAsync() => _fixture.Api.LoginAsync(userRequest.Email, userRequest.Password, ct);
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
