using FluentAssertions;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Application.Services;

namespace Shared.Application.Tests.Services;

public class PermissionEvaluatorTests
{
   private readonly IUserContext _user = Substitute.For<IUserContext>();
   private readonly IRolePermissionResolver _resolver = Substitute.For<IRolePermissionResolver>();

   [Theory]
   [InlineData(true, true, "read", true)]
   [InlineData(false, true, "read", false)]
   [InlineData(true, true, " ", false)]
   [InlineData(true, false, "read", false)]
   public async Task HasPermissionAsync_ValidatesBeforeAdminBypass(bool authenticated, bool admin, string code, bool allowed)
   {
      _user.IsAuthenticated.Returns(authenticated);
      _user.IsSystemAdmin.Returns(admin);
      var evaluator = new PermissionEvaluator(_user, _resolver);

      var result = await evaluator.HasPermissionAsync(code, TestContext.Current.CancellationToken);

      result.Should().Be(allowed);
      _resolver.ReceivedCalls().Should().BeEmpty();
   }

   [Theory]
   [InlineData(false)]
   [InlineData(true)]
   public async Task HasPermissionAsync_ResolvesDistinctValidRolesAndIgnoresCase(bool multiple)
   {
      var ct = TestContext.Current.CancellationToken;
      Guid[] ids = multiple ? [Guid.NewGuid(), Guid.NewGuid()] : [Guid.NewGuid()];
      _user.IsAuthenticated.Returns(true);
      _user.Roles.Returns(ids.Select(id => id.ToString()).Append("bad").Append(ids[0].ToString("N")).Append(Guid.Empty.ToString()));
      _resolver.HasPermissionAsync(Arg.Is<Guid[]>(values => values.SequenceEqual(ids)), "read", ct).Returns(true);

      var result = await new PermissionEvaluator(_user, _resolver).HasPermissionAsync("READ", ct);

      result.Should().BeTrue();
   }

   [Fact]
   public async Task HasPermissionAsync_InvalidRolesOnlySkipsDatabase()
   {
      _user.IsAuthenticated.Returns(true);
      _user.Roles.Returns(new[] { "bad", Guid.Empty.ToString() });
      var evaluator = new PermissionEvaluator(_user, _resolver);

      (await evaluator.HasPermissionAsync("read", TestContext.Current.CancellationToken)).Should().BeFalse();
      _resolver.ReceivedCalls().Should().BeEmpty();
   }
}
