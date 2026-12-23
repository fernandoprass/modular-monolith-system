using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Infrastructure.Authorization;
using System.Security.Claims;

namespace Shared.Infrastructure.Tests.Authorization;

public class PermissionAuthorizationHandlerTests
{
   [Theory]
   [InlineData(true, true)]
   [InlineData(false, true)]
   [InlineData(true, false)]
   public async Task HandleAsync_UsesRequestPrincipalAndCancellation(bool allowed, bool samePrincipal)
   {
      var evaluator = Substitute.For<IPermissionEvaluator>();
      var ct = TestContext.Current.CancellationToken;
      evaluator.HasPermissionAsync("iam.users.read", ct).Returns(allowed);
      using var services = new ServiceCollection().AddSingleton(evaluator).BuildServiceProvider();
      var http = new DefaultHttpContext { RequestServices = services, RequestAborted = ct };
      var handler = new PermissionAuthorizationHandler(new HttpContextAccessor { HttpContext = http });
      var context = new AuthorizationHandlerContext([new RequirePermissionAttribute("iam.users.read")],
         samePrincipal ? http.User : new ClaimsPrincipal(), http);

      await handler.HandleAsync(context);

      context.HasSucceeded.Should().Be(allowed && samePrincipal);
      context.HasFailed.Should().Be(!allowed || !samePrincipal);
      await evaluator.Received(samePrincipal ? 1 : 0).HasPermissionAsync("iam.users.read", ct);
   }
}
