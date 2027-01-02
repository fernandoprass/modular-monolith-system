using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using Shared.Domain.DTOs.Responses;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class UserEndToEndTests(IamFixture fixture)
{
   // Scenario: Create a user, update their profile and password, and delete them
   // Given the shared organization with a logged-in administrator
   // When the administrator creates a user and lists the organization's users
   // Then the list contains the new user and the creation response has the requested email
   // When the user logs in and updates their profile and password
   // Then the old password returns 401 and the new password opens a fresh session
   // When the user reads their profile in that session
   // Then the profile has the updated name, language, and active status
   // And the user still belongs to the same organization
   // And after deletion the administrator can no longer retrieve the user
   [Fact]
   public async Task UserFlow_ShouldCreateSearchLoginUpdatePasswordVerifyAndDeleteUser()
   {
      var (organization, adminApi) = await fixture.GetPrimaryAsync(TestContext.Current.CancellationToken);
      var userRequest = ScenarioDataFactory.CreateUser(organization.Id);
      var userUpdateRequest = ScenarioDataFactory.UpdateUser();
      var passwordUpdateRequest = ScenarioDataFactory.UpdatePassword();

      var user = await adminApi.CreateUserAsync(userRequest, TestContext.Current.CancellationToken);
      var organizationUsers = await adminApi.GetUsersByOrganizationAsync(organization.Id, TestContext.Current.CancellationToken);
      var userApi = await fixture.Core.Api.LoginAsync(
         userRequest.Email,
         userRequest.Password,
         TestContext.Current.CancellationToken);

      await userApi.UpdateMeAsync(userUpdateRequest, TestContext.Current.CancellationToken);
      await userApi.UpdatePasswordAsync(passwordUpdateRequest, TestContext.Current.CancellationToken);
      var ct = TestContext.Current.CancellationToken;
      using var rejected = await fixture.Core.Api.RequestLoginAsync(userRequest.Email, userRequest.Password, cancellationToken: ct);
      Assert.Equal(System.Net.HttpStatusCode.Unauthorized, rejected.StatusCode);
      var fresh = await fixture.Core.Api.LoginAsync(userRequest.Email, ScenarioDataFactory.UpdatedPassword, ct);
      var updatedUser = await fresh.GetCurrentUserAsync(ct);
      Assert.Equal(user.Id, updatedUser.Id);
      await adminApi.DeleteUserAsync(user.Id, TestContext.Current.CancellationToken);
      using var deleted = await adminApi.SendAsync(HttpMethod.Get, $"/api/v1/iam/users/{user.Id}", cancellationToken: ct);
      Assert.Equal(System.Net.HttpStatusCode.NotFound, deleted.StatusCode);

      Assert.Contains(organizationUsers, organizationUser => organizationUser.Id == user.Id);
      Assert.Equal(userRequest.Email, user.Email);
      Assert.Equal(userUpdateRequest.Name, updatedUser.Name);
      Assert.Equal(userUpdateRequest.Language, updatedUser.Language);
      Assert.Equal(userUpdateRequest.IsActive, updatedUser.IsActive);
      Assert.Equal(organization.Id, updatedUser.OrganizationId);
   }

   // Scenario: Promote a user and allow them to update their organization's profile
   // Given the shared organization with a logged-in administrator
   // And a role with organization profile read and write permissions
   // When the administrator creates a user, assigns that role, and promotes the user
   // And the promoted user logs in and reads their profile
   // Then the profile identifies the user as an organization administrator
   // When the promoted user updates the organization's profile and reads it back
   // Then the organization has the requested name and its original code
   // And the original profile is restored before the user and role are deleted
   [Fact]
   public async Task UserFlow_ShouldCreateOrganizationAdminAndAllowAdminAction()
   {
      var (organization, adminApi) = await fixture.GetPrimaryAsync(TestContext.Current.CancellationToken);
      var userRequest = ScenarioDataFactory.CreateUser(organization.Id);
      var roleRequest = ScenarioDataFactory.CreateRole(organization.Id);
      var update = ScenarioDataFactory.UpdateOrganization();

      var role = await adminApi.CreateRoleAsync(roleRequest, TestContext.Current.CancellationToken);
      var organizationPermissions = await adminApi.SearchPermissionsAsync(
         new PermissionSearchRequest(null, "iam", "organizationprofile", null, null, false),
         TestContext.Current.CancellationToken);
      var viewPermission = Assert.Single(organizationPermissions, permission => permission.Code == IamPermission.OrganizationProfile.Read);
      var updatePermission = Assert.Single(organizationPermissions, permission => permission.Code == IamPermission.OrganizationProfile.Write);
      await adminApi.AssignPermissionsAsync(
         new RolePermissionAssignRequest(role.Id, [viewPermission.Id, updatePermission.Id]),
         TestContext.Current.CancellationToken);
      var user = await adminApi.CreateUserAsync(userRequest, TestContext.Current.CancellationToken);
      await adminApi.AssignRoleAsync(
         new RoleAssignRequest(user.Id, DateTime.UtcNow, null, [role.Id]),
         TestContext.Current.CancellationToken);
      await adminApi.UpdateOrganizationAdminAsync(
         user.Id,
         new UserUpdateOrganizationAdminRequest(true),
         TestContext.Current.CancellationToken);

      var newAdminApi = await fixture.Core.Api.LoginAsync(
         userRequest.Email,
         userRequest.Password,
         TestContext.Current.CancellationToken);
      var newAdmin = await newAdminApi.GetCurrentUserAsync(TestContext.Current.CancellationToken);
      try
      {
         await newAdminApi.UpdateOrganizationProfileAsync(update, TestContext.Current.CancellationToken);
         var updatedOrganization = await newAdminApi.GetOrganizationProfileAsync(TestContext.Current.CancellationToken);
         Assert.Equal(organization.Id, updatedOrganization.Id);
         Assert.Equal(update.Name, updatedOrganization.Name);
         Assert.Equal(organization.Code, updatedOrganization.Code);
      }
      finally
      {
         await adminApi.UpdateOrganizationProfileAsync(new OrganizationUpdateRequest(
            organization.Name, organization.Description, organization.IsActive, organization.DefaultLanguage,
            organization.CountryLkpId), CancellationToken.None);
      }

      await adminApi.DeleteUserAsync(user.Id, TestContext.Current.CancellationToken);
      await adminApi.DeleteRoleAsync(role.Id, TestContext.Current.CancellationToken);

      Assert.True(newAdmin.IsOrganizationAdmin);
   }

   // Scenario: Filtered pages report only matching users
   // Given two users with a unique name prefix and an unrelated administrator
   // When the administrator requests one matching user per page
   // Then the first two pages contain distinct users in name order
   // And the third page is empty with the same filtered total
   [Fact]
   public async Task UserSearch_ShouldFilterBeforePaging()
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = await fixture.GetPrimaryAsync(ct);
      var prefix = $"Page{Guid.NewGuid():N}"[..12];
      var second = await admin.CreateUserAsync(ScenarioDataFactory.CreateUser(organization.Id) with { Name = prefix + " Beta" }, ct);
      var first = await admin.CreateUserAsync(ScenarioDataFactory.CreateUser(organization.Id) with { Name = prefix + " Alpha" }, ct);
      for (var number = 1; number <= 3; number++)
      {
         using var response = await admin.SendAsync(HttpMethod.Get,
            $"/api/v1/iam/users?Name={prefix}&PageNumber={number}&PageSize=1", cancellationToken: ct);
         await response.EnsureSuccessStatusCodeAsync(ct);
         var page = await response.ReadResultDataAsync<PagedResultDto<UserLiteDto>>(ct);
         Assert.Equal(2, page.TotalCount);
         Assert.Equal(2, page.TotalPages);
         Assert.Equal(number, page.PageNumber);
         Assert.Equal(1, page.PageSize);
         if (number == 3)
            Assert.Empty(page.Items);
         else
            Assert.Equal(number == 1 ? first.Id : second.Id, Assert.Single(page.Items).Id);
      }
   }
}
