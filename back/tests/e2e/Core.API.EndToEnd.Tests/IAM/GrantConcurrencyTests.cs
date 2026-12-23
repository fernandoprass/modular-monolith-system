using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Application.Contracts;
using IAM.Domain;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.Entities;
using IAM.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain;
using Shared.Application.Contracts;
using Shared.Domain.Enums;
using System.Net;
using System.Security.Claims;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class GrantConcurrencyTests(IamFixture fixture)
{
   // Scenario: A denied grant request cannot block the role owner
   // Given an administrator from another tenant and a paused denial audit
   // When the owner assigns a different permission while the audit is paused
   // Then the owner succeeds before the audit resumes
   // And the foreign request is denied without adding its grant
   [Fact]
   public async Task DeniedGrant_ShouldReleaseOwnerBeforeAuditing()
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, owner) = await fixture.GetPrimaryAsync(ct);
      var role = await owner.CreateRoleAsync(ScenarioDataFactory.CreateRole(organization.Id), ct);
      var foreign = ScenarioDataFactory.CreateOrganization();
      await fixture.Core.Api.CreateOrganizationAsync(foreign, ct);
      var audit = new PausedAudit();
      await using var host = fixture.Core.WithWebHostBuilder(builder =>
         builder.ConfigureServices(services => services.AddSingleton<IEventLogger>(audit)));
      using var client = host.CreateClient();
      var caller = await new CoreApiClient(client).LoginAsync(foreign.User.Email, foreign.User.Password, ct);
      using var scope = fixture.Core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var read = await db.Permissions.SingleAsync(p => p.Code == IamPermission.Users.Read, ct);
      var write = await db.Permissions.SingleAsync(p => p.Code == IamPermission.Users.Write, ct);
      var denied = caller.SendAsync(HttpMethod.Post, "/api/v1/iam/roles/permissions/assign",
         new RolePermissionAssignRequest(role.Id, [write.Id]), ct);
      try
      {
         await audit.Started.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
         await owner.AssignPermissionsAsync(new(role.Id, [read.Id]), ct).WaitAsync(TimeSpan.FromSeconds(10), ct);
      }
      finally
      {
         audit.Resume.TrySetResult();
      }

      using var response = await denied;
      Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
      var grant = await db.RolePermissions.SingleAsync(link => link.RoleId == role.Id, ct);
      Assert.Equal(read.Id, grant.PermissionId);
      await owner.DeleteRoleAsync(role.Id, ct);
   }

   // Scenario: Grant removal and role deletion serialize on the same role
   // Given a role with a grant and a barrier holding the role row
   // When both operations queue in the specified order and the barrier releases
   // Then deletion succeeds and removal succeeds only if it ran first
   // And neither the role nor the grant remains
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public async Task DeleteAndRemove_ShouldSerializeWithoutDeadlock(bool deleteFirst)
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, owner) = await fixture.GetPrimaryAsync(ct);
      var role = await owner.CreateRoleAsync(ScenarioDataFactory.CreateRole(organization.Id), ct);
      using var scope = fixture.Core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var read = await db.Permissions.SingleAsync(p => p.Code == IamPermission.Users.Read, ct);
      await owner.AssignPermissionsAsync(new(role.Id, [read.Id]), ct);
      using var observer = fixture.Core.Services.CreateScope();
      var monitor = observer.ServiceProvider.GetRequiredService<IamDbContext>();
      using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
      timeout.CancelAfter(TimeSpan.FromSeconds(20));
      await using var barrier = await db.Database.BeginTransactionAsync(ct);
      await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM iam.roles WHERE id = {role.Id} FOR UPDATE", ct);
      var first = SendAsync(deleteFirst);
      await WaitForWritersAsync(1);
      var second = SendAsync(!deleteFirst);
      await WaitForWritersAsync(2);
      await barrier.CommitAsync(ct);

      using var firstResponse = await first;
      using var secondResponse = await second;
      Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
      Assert.Equal(deleteFirst ? HttpStatusCode.BadRequest : HttpStatusCode.OK, secondResponse.StatusCode);
      Assert.False(await db.Roles.AnyAsync(r => r.Id == role.Id, ct));
      Assert.False(await db.RolePermissions.AnyAsync(link => link.RoleId == role.Id, ct));

      Task<HttpResponseMessage> SendAsync(bool delete) => delete
         ? owner.SendAsync(HttpMethod.Delete, $"/api/v1/iam/roles/{role.Id}", cancellationToken: timeout.Token)
         : owner.SendAsync(HttpMethod.Delete, "/api/v1/iam/roles/permissions/unassign",
            new RolePermissionUnassignRequest(role.Id, [read.Id]), timeout.Token);

      async Task WaitForWritersAsync(int count)
      {
         while (await monitor.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_stat_activity
            WHERE datname = current_database() AND wait_event_type = 'Lock'
              AND (query LIKE 'SELECT id FROM iam.roles WHERE id = %FOR UPDATE%'
                   OR query LIKE 'DELETE FROM iam.roles%')
            """).SingleAsync(timeout.Token) < count)
            await Task.Delay(20, timeout.Token);
      }
   }

   private sealed class PausedAudit : IEventLogger
   {
      public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
      public TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

      public Task LogAuditAsync(string module, string feature, string action, AuditPrivacyLevel privacyLevel,
         RetentionPolicy retentionPolicy, string description, Guid? targetId, object? metadata,
         Guid? organizationId, CancellationToken cancellationToken)
      {
         if (action != SharedConst.Logger.Action.UnauthorizedResourceAccess)
            return Task.CompletedTask;

         Started.TrySetResult();
         return Resume.Task.WaitAsync(cancellationToken);
      }

      public Task LogSystemAsync(string module, SystemLogLevel level, SystemLogStatus status, string message,
         Exception? exception, Guid? organizationId, Guid? userId, Dictionary<string, object>? properties,
         CancellationToken cancellationToken) => Task.CompletedTask;
   }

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
