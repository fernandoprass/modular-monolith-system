using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using IAM.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Messages;
using System.Net;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class TenantIsolationEndToEndTests(IamFixture fixture)
{
   private const string Users = "/api/v1/iam/users";

   // Scenario: Organization administrators can only read and update their own users
   // Given two organizations with separate administrators and users
   // When the first administrator requests the second organization's users
   // Then the page, total and lookup expose only the first organization's records
   // And a direct read of the other user returns 404
   // When the administrator updates both users
   // Then only the local update succeeds and the other user's stored data is unchanged
   [Fact]
   public async Task Users_ShouldIsolateListsLookupsReadsAndUpdates()
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = await fixture.GetSecondaryAsync(ct);
      var local = await admin.CreateUserAsync(ScenarioDataFactory.CreateUser(organization.Id), ct);
      var other = await fixture.GetRegularUserAsync(ct);
      var me = await admin.GetCurrentUserAsync(ct);

      using var list = await admin.SendAsync(HttpMethod.Get, $"{Users}?OrganizationId={other.OrganizationId}", cancellationToken: ct);
      await list.EnsureSuccessStatusCodeAsync(ct);
      var page = await list.ReadResultDataAsync<PagedResultDto<UserLiteDto>>(ct);
      Assert.Equal(2, page.TotalCount);
      Assert.Equal(new[] { me.Id, local.Id }.Order(), page.Items.Select(item => item.Id).Order());

      using var lookup = await admin.SendAsync(HttpMethod.Get, $"{Users}/lookup", cancellationToken: ct);
      await lookup.EnsureSuccessStatusCodeAsync(ct);
      var items = await lookup.ReadResultDataAsync<UserLookupDto[]>(ct);
      Assert.Contains(items, item => item.Id == local.Id);
      Assert.All(items, item => Assert.Equal(local.OrganizationId, item.OrganizationId));

      using var read = await admin.SendAsync(HttpMethod.Get, $"{Users}/{other.Id}", cancellationToken: ct);
      Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
      Assert.DoesNotContain(other.Email, await read.Content.ReadAsStringAsync(ct));

      var update = ScenarioDataFactory.UpdateUser();
      using var allowed = await admin.SendAsync(HttpMethod.Put, $"{Users}/{local.Id}", update, ct);
      await allowed.EnsureSuccessStatusCodeAsync(ct);
      using var denied = await admin.SendAsync(HttpMethod.Put, $"{Users}/{other.Id}", update, ct);
      Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
      Assert.Contains(SharedTranslatedMessagesProvider.UnauthorizedAccessError, await denied.Content.ReadAsStringAsync(ct));

      using var scope = fixture.Core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var saved = await db.Users.AsNoTracking().SingleAsync(user => user.Id == other.Id, ct);
      Assert.Equal(other.Name, saved.Name);
      Assert.Equal(other.Language, saved.Language);
      Assert.Equal(other.OrganizationId, saved.OrganizationId);
      Assert.Equal(update.Name, (await db.Users.SingleAsync(user => user.Id == local.Id, ct)).Name);
   }

   // Scenario: Another organization's role and its permissions remain private
   // Given a role owned by the second organization
   // When the primary administrator searches, reads, renames, assigns a permission and tries to delete it
   // Then the role is absent from search and all direct operations are rejected
   // And PostgreSQL preserves its name, owner and empty permission set
   [Fact]
   public async Task Roles_ShouldIsolateReadsUpdatesAndPermissionAssignments()
   {
      var ct = TestContext.Current.CancellationToken;
      var (_, admin) = await fixture.GetPrimaryAsync(ct);
      var (other, owner) = await fixture.GetSecondaryAsync(ct);
      var role = await owner.CreateRoleAsync(ScenarioDataFactory.CreateRole(other.Id), ct);
      try
      {
         var results = await admin.SearchRolesAsync(new RoleSearchRequest(role.Name, null, true), ct);
         Assert.DoesNotContain(results, item => item.Id == role.Id);
         var path = $"/api/v1/iam/roles/{role.Id}";
         using var read = await admin.SendAsync(HttpMethod.Get, path, cancellationToken: ct);
         Assert.Equal(HttpStatusCode.BadRequest, read.StatusCode);
         Assert.DoesNotContain(role.Name, await read.Content.ReadAsStringAsync(ct));
         using var update = await admin.SendAsync(HttpMethod.Put, path,
            ScenarioDataFactory.UpdateRoleAsDefault() with { IsDefault = false }, ct);
         Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
         var permissions = await admin.SearchPermissionsAsync(new PermissionSearchRequest(null, "iam", "users", "read", null), ct);
         var grant = Assert.Single(permissions, p => p.Code == IamPermission.Users.Read);
         using var assign = await admin.SendAsync(HttpMethod.Post, "/api/v1/iam/roles/permissions/assign",
            new RolePermissionAssignRequest(role.Id, [grant.Id]), ct);
         Assert.Equal(HttpStatusCode.BadRequest, assign.StatusCode);
         Assert.Contains(SharedTranslatedMessagesProvider.UnauthorizedAccessError, await assign.Content.ReadAsStringAsync(ct));
         using var delete = await admin.SendAsync(HttpMethod.Delete, path, cancellationToken: ct);
         Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);
         Assert.Contains(SharedTranslatedMessagesProvider.UnauthorizedAccessError, await delete.Content.ReadAsStringAsync(ct));
         using var scope = fixture.Core.Services.CreateScope();
         var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
         var stored = await db.Roles.AsNoTracking().SingleAsync(r => r.Id == role.Id, ct);
         Assert.Equal(other.Id, stored.OrganizationId);
         Assert.Equal(role.Name, stored.Name);
         Assert.False(await db.RolePermissions.AnyAsync(p => p.RoleId == role.Id, ct));
      }
      finally
      {
         await owner.DeleteRoleAsync(role.Id, CancellationToken.None);
      }
   }
}
