using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Shared.Application.Contracts;

namespace Shared.Infrastructure.Authorization;

public class PermissionAuthorizationHandler(IHttpContextAccessor accessor)
   : AuthorizationHandler<RequirePermissionAttribute>
{
   protected override async Task HandleRequirementAsync(
      AuthorizationHandlerContext context,
      RequirePermissionAttribute requirement)
   {
      // The evaluator reads HttpContext.User. Never authorize a different principal on its behalf.
      var http = accessor.HttpContext;
      if (http is null || !ReferenceEquals(context.User, http.User) ||
          !await http.RequestServices.GetRequiredService<IPermissionEvaluator>()
             .HasPermissionAsync(requirement.Permission, http.RequestAborted))
      {
         context.Fail();
         return;
      }

      context.Succeed(requirement);
   }
}
