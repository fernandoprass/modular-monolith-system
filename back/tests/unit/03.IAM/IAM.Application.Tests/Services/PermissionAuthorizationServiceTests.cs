using FluentAssertions;
using IAM.Application.Services;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using NSubstitute;
using Shared.Application.Contracts;

namespace IAM.Application.Tests.Services;

public class PermissionAuthorizationServiceTests
{
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public async Task CheckPermissionAsync_ReturnsEvaluatorDecision(bool allowed)
   {
      var ct = TestContext.Current.CancellationToken;
      var evaluator = Substitute.For<IPermissionEvaluator>();
      evaluator.HasPermissionAsync("iam.users.read", ct).Returns(allowed);
      var service = new PermissionAuthorizationService(evaluator);

      var result = await service.CheckPermissionAsync(new PermissionCheckRequest("iam.users.read"), ct);

      result.Should().Be(new PermissionCheckResponse(allowed));
      await evaluator.Received(1).HasPermissionAsync("iam.users.read", ct);
   }
}
