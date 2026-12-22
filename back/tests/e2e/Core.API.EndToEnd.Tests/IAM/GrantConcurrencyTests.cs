using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Application.Contracts;
using IAM.Domain;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.Entities;
using IAM.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain;
using System.Net;
using System.Security.Claims;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class GrantConcurrencyTests(IamFixture fixture)
{
   // Scenario: A stale grant writer cannot undo deactivation
   // Given a grant writer tracking an active role and an authenticated member
   // When another scope deactivates and renames the role before the grant save
   // Then the grant changes without overwriting the new name or active state
   // And both entry points deny the original token
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public async Task GrantSave_ShouldPreserveConcurrentDeactivation(bool assigning)
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = await fixture.GetPrimaryAsync(ct);
      var role = await admin.CreateRoleAsync(ScenarioDataFactory.CreateRole(organization.Id), ct);
      using var scope = fixture.Core.Services.CreateScope();
      var services = scope.ServiceProvider;
      var db = services.GetRequiredService<IamDbContext>();
      var read = await db.Permissions.SingleAsync(p => p.Code == IamPermission.Users.Read, ct);
      var write = await db.Permissions.SingleAsync(p => p.Code == IamPermission.Users.Write, ct);
      await admin.AssignPermissionsAsync(new RolePermissionAssignRequest(role.Id, assigning ? [read.Id] : [read.Id, write.Id]), ct);
      var request = ScenarioDataFactory.CreateUser(organization.Id);
      var user = await admin.CreateUserAsync(request, ct);
      await admin.AssignRoleAsync(new RoleAssignRequest(user.Id, DateTime.UtcNow, null, [role.Id]), ct);
      var member = await fixture.Core.Api.LoginAsync(request.Email, request.Password, ct);
      Assert.True((await member.CheckPermissionAsync(new(IamPermission.Users.Read), ct)).Allowed);

      // Deliberately retain the first scope's tracked snapshot across the HTTP commit.
      var stale = await db.Roles.Include(r => r.RolePermissions).SingleAsync(r => r.Id == role.Id, ct);
      var name = role.Name + " disabled";
      await admin.UpdateRoleAsync(role.Id, new(name, role.Description, false, false), ct);
      Assert.True(stale.IsActive);
      var accessor = services.GetRequiredService<IHttpContextAccessor>();
      var previous = accessor.HttpContext;
      try
      {
         accessor.HttpContext = new DefaultHttpContext
         {
            User = new ClaimsPrincipal(new ClaimsIdentity(
               [new Claim(SharedConst.Security.Claim.OrganizationId, organization.Id.ToString())], "test"))
         };
         var editor = services.GetRequiredService<IPermissionService>();
         var result = assigning
            ? await editor.AssignToRoleAsync(new(role.Id, [write.Id]), ct)
            : await editor.UnassignFromRoleAsync(new(role.Id, [write.Id]), ct);
         Assert.True(result.IsSuccess);
      }
      finally
      {
         accessor.HttpContext = previous;
      }

      var saved = await db.Roles.AsNoTracking().Include(r => r.RolePermissions).SingleAsync(r => r.Id == role.Id, ct);
      Assert.False(saved.IsActive);
      Assert.Equal(name, saved.Name);
      Assert.Equal(assigning, saved.RolePermissions.Any(link => link.PermissionId == write.Id));
      Assert.False((await member.CheckPermissionAsync(new(IamPermission.Users.Read), ct)).Allowed);
      using var response = await member.SendAsync(HttpMethod.Get, $"/api/v1/iam/users/{user.Id}", cancellationToken: ct);
      Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
      await admin.DeleteUserAsync(user.Id, ct);
      await admin.DeleteRoleAsync(role.Id, ct);
   }

   // Scenario: Concurrent assignment and timed membership
   // Given two requests assigning the same permission to a role
   // When the user signs in before, during and after the membership window
   // Then only one link exists and only the in-window login captures the role
   // And that token retains its role until token expiry
   [Fact]
   public async Task DuplicateAssignments_ShouldBeIdempotentAndMembershipShouldBeSnapshotted()
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = await fixture.GetPrimaryAsync(ct);
      var role = await admin.CreateRoleAsync(ScenarioDataFactory.CreateRole(organization.Id), ct);
      using var scope = fixture.Core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var read = await db.Permissions.SingleAsync(p => p.Code == IamPermission.Users.Read, ct);
      var grant = new RolePermissionAssignRequest(role.Id, [read.Id]);
      await using (var barrier = await db.Database.BeginTransactionAsync(ct))
      {
         await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM iam.roles WHERE id = {role.Id} FOR UPDATE", ct);
         var first = admin.AssignPermissionsAsync(grant, ct);
         var second = admin.AssignPermissionsAsync(grant, ct);
         // Wait for both HTTP requests to reach the row lock before releasing it.
         using var observer = fixture.Core.Services.CreateScope();
         var monitor = observer.ServiceProvider.GetRequiredService<IamDbContext>();
         using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
         timeout.CancelAfter(TimeSpan.FromSeconds(15));
         while (await monitor.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_stat_activity
            WHERE datname = current_database() AND wait_event_type = 'Lock'
              AND query LIKE 'SELECT id FROM iam.roles WHERE id = %FOR UPDATE%'
            """).SingleAsync(timeout.Token) < 2)
         {
            if (first.IsCompleted || second.IsCompleted)
               throw new InvalidOperationException("A grant writer completed before the row lock was released.");
            await Task.Delay(20, timeout.Token);
         }
         await barrier.CommitAsync(ct);
         await Task.WhenAll(first, second);
      }
      Assert.Equal(1, await db.RolePermissions.CountAsync(link => link.RoleId == role.Id, ct));

      var request = ScenarioDataFactory.CreateUser(organization.Id);
      var user = await admin.CreateUserAsync(request, ct);
      var now = DateTime.UtcNow;
      var membership = UserRole.Create(user.Id, role.Id, now.AddHours(1), null);
      db.UserRoles.Add(membership);
      await db.SaveChangesAsync(ct);
      Assert.False(await AllowedAsync(await LoginAsync()));
      membership.UpdateValidity(now.AddHours(-1), now.AddHours(1));
      await db.SaveChangesAsync(ct);
      var active = await LoginAsync();
      Assert.True(await AllowedAsync(active));
      membership.UpdateValidity(now.AddHours(-2), now.AddHours(-1));
      await db.SaveChangesAsync(ct);
      Assert.False(await AllowedAsync(await LoginAsync()));
      Assert.True(await AllowedAsync(active));
      await admin.DeleteUserAsync(user.Id, ct);
      await admin.DeleteRoleAsync(role.Id, ct);

      Task<AuthenticatedCoreApiClient> LoginAsync() => fixture.Core.Api.LoginAsync(request.Email, request.Password, ct);
      async Task<bool> AllowedAsync(AuthenticatedCoreApiClient api)
         => (await api.CheckPermissionAsync(new(IamPermission.Users.Read), ct)).Allowed;
   }
}
