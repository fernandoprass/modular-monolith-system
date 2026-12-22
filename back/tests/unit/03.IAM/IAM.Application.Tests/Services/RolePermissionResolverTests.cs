using FluentAssertions;
using IAM.Application.Services;
using IAM.Domain.DTOs.Responses;
using IAM.Domain.QueryRepositories;
using Microsoft.Extensions.Configuration;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shared.Application.Contracts;

namespace IAM.Application.Tests.Services;

public class RolePermissionResolverTests
{
   private readonly IRoleQueryRepository _roles = Substitute.For<IRoleQueryRepository>();
   private readonly IRolePermissionCache _cache = Substitute.For<IRolePermissionCache>();
   private readonly Guid _id = Guid.NewGuid();
   private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
   private readonly RolePermissionResolver _resolver;

   public RolePermissionResolverTests()
   {
      _roles.GetActiveRoleVersionsAsync(Arg.Any<Guid[]>(), _ct).Returns(new Dictionary<Guid, string> { [_id] = "2" });
      _resolver = new RolePermissionResolver(_roles, _cache, Substitute.For<IConfiguration>(), () => Substitute.For<IEventLogger>());
   }

   [Fact]
   public async Task ResolveAsync_EmptyHitSkipsGrantQuery()
   {
      _cache.GetPermissionsAsync(_id, _ct).Returns(new CachedRolePermissions("2", []));
      (await _resolver.ResolveAsync([_id], _ct)).Should().BeEmpty();
      await _roles.DidNotReceive().GetPermissionCodesByRoleIdsAsync(Arg.Any<IEnumerable<Guid>>(), _ct);
   }

   [Theory]
   [InlineData("miss")]
   [InlineData("stale")]
   [InlineData("offline")]
   [InlineData("writeFailure")]
   public async Task ResolveAsync_UsesCurrentGrantsWhenCacheCannotBeTrusted(string scenario)
   {
      if (scenario == "stale")
         _cache.GetPermissionsAsync(_id, _ct).Returns(new CachedRolePermissions("1", ["revoked"]));
      if (scenario == "offline")
         _cache.GetPermissionsAsync(_id, _ct).ThrowsAsync(new TimeoutException());
      if (scenario == "writeFailure")
         _cache.SetPermissionsAsync(_id, Arg.Any<CachedRolePermissions>(), Arg.Any<DateTime>(), _ct).ThrowsAsync(new TimeoutException());
      _roles.GetPermissionCodesByRoleIdsAsync(Arg.Is<IEnumerable<Guid>>(ids => ids.Single() == _id), _ct)
         .Returns(new[] { new RolePermissionCodeDto(_id, "read") });

      (await _resolver.ResolveAsync([_id], _ct)).Should().Equal("read");
      if (scenario == "miss")
         await _cache.Received().SetPermissionsAsync(_id, Arg.Is<CachedRolePermissions>(p => p.Version == "2" && p.Permissions.Single() == "read"),
            Arg.Any<DateTime>(), _ct);
   }

   [Fact]
   public async Task ResolveAsync_DeniesWhenDatabaseFails()
   {
      _roles.GetActiveRoleVersionsAsync(Arg.Any<Guid[]>(), _ct).ThrowsAsync(new TimeoutException());
      (await _resolver.ResolveAsync([_id], _ct)).Should().BeEmpty();
      _cache.ReceivedCalls().Should().BeEmpty();
   }
}
