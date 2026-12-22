using IAM.Application.Contracts;
using IAM.Domain.Entities;
using IAM.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Application.Contracts;
using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using IAM.Domain.DTOs.Requests;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class PermissionEndToEndTests(IamFixture fixture)
{
   // Scenario: Find a known permission using search filters
   // Given the shared organization with a logged-in administrator
   // When the administrator searches active permissions for IAM users
   // And filters by the read action
   // Then the results contain the iam.users.read permission
   [Fact]
   public async Task PermissionFlow_ShouldSearchPermissionsAndFindKnownPermission()
   {
      var (_, adminApi) = await fixture.GetPrimaryAsync(TestContext.Current.CancellationToken);

      var permissions = await adminApi.SearchPermissionsAsync(
         new PermissionSearchRequest(null, "iam", "users", IamPermission.Users.Read.Split('.')[2], null, false),
         TestContext.Current.CancellationToken);

      Assert.Contains(permissions, permission => permission.Code == IamPermission.Users.Read);
   }

   // Scenario: A permission edit invalidates every linked role
   // Given two global roles and an organization role with the same grant
   // When the permission is renamed and an old cache entry is restored
   // Then the global roles resolve the new code and the foreign role grants nothing
   // And deleting the permission removes the grant from both global roles
   [Fact]
   public async Task PermissionEdits_ShouldInvalidateAllLinkedRolesAndRespectOrganizationScope()
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, _) = await fixture.GetPrimaryAsync(ct);
      using var scope = fixture.Core.Services.CreateScope();
      var services = scope.ServiceProvider;
      var db = services.GetRequiredService<IamDbContext>();
      var permission = Permission.Create("sample", "invoices", "read", "Read", "Test grant", true);
      var first = Role.Create("First", "Test role", false, true, null);
      var second = Role.Create("Second", "Test role", false, true, null);
      var foreign = Role.Create("Foreign", "Test role", false, true, organization.Id);
      foreach (var role in new[] { first, second, foreign })
         role.AddPermission(permission.Id);
      db.AddRange(first, second, foreign, permission);
      await db.SaveChangesAsync(ct);
      db.ChangeTracker.Clear();

      var cache = services.GetRequiredService<IRolePermissionCache>();
      var resolver = services.GetRequiredService<IRolePermissionResolver>();
      var editor = services.GetRequiredService<IPermissionService>();
      Guid[] ids = [first.Id, second.Id];
      Assert.Contains(permission.Code, await resolver.ResolveAsync(ids, ct));
      var old = Assert.IsType<CachedRolePermissions>(await cache.GetPermissionsAsync(first.Id, ct));
      await cache.SetPermissionsAsync(foreign.Id, old, DateTime.UtcNow.AddMinutes(15), ct);
      Assert.Empty(await resolver.ResolveAsync([foreign.Id], ct));

      var edit = new PermissionUpdateRequest("sample", "invoices", "view", "View", "Test grant", true);
      Assert.True((await editor.UpdateAsync(permission.Id, edit, ct)).IsSuccess);
      foreach (var id in ids)
         Assert.Null(await cache.GetPermissionsAsync(id, ct));
      await cache.SetPermissionsAsync(first.Id, old, DateTime.UtcNow.AddMinutes(15), ct);
      Assert.Equal("sample.invoices.view", Assert.Single(await resolver.ResolveAsync(ids, ct)));
      Assert.True((await editor.DeleteAsync(permission.Id, ct)).IsSuccess);
      Assert.Empty(await resolver.ResolveAsync(ids, ct));
      await db.Roles.Where(role => ids.Contains(role.Id) || role.Id == foreign.Id).ExecuteDeleteAsync(ct);
   }
}
