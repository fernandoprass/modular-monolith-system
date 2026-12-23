using FluentAssertions;
using IAM.Application.Services;
using IAM.Domain.QueryRepositories;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace IAM.Application.Tests.Services;

public class RolePermissionResolverTests
{
   private readonly IRoleQueryRepository _roles = Substitute.For<IRoleQueryRepository>();

   [Fact]
   public async Task HasPermissionAsync_DeniesDatabaseTimeout()
   {
      var ct = TestContext.Current.CancellationToken;
      Guid[] ids = [Guid.NewGuid()];
      _roles.HasPermissionAsync(ids, "read", ct).ThrowsAsync(new TimeoutException());
      var resolver = new RolePermissionResolver(_roles, NullLogger<RolePermissionResolver>.Instance);

      (await resolver.HasPermissionAsync(ids, "read", ct)).Should().BeFalse();
      await _roles.Received(1).HasPermissionAsync(ids, "read", ct);
   }

   [Fact]
   public async Task HasPermissionAsync_PropagatesCancellationDuringQuery()
   {
      using var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
      Guid[] ids = [Guid.NewGuid()];
      _roles.HasPermissionAsync(ids, "read", source.Token).Returns(_ =>
      {
         source.Cancel();
         return Task.FromCanceled<bool>(source.Token);
      });
      var resolver = new RolePermissionResolver(_roles, NullLogger<RolePermissionResolver>.Instance);

      var act = () => resolver.HasPermissionAsync(ids, "read", source.Token);
      await act.Should().ThrowAsync<OperationCanceledException>();
   }
}
