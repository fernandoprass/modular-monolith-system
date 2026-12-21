using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Shared.API.Controllers;
using Shared.Domain;
using Shared.Infrastructure.Authorization;
using System.Reflection;

namespace Shared.API.Tests.Controllers;

public class ParameterEndpointTests
{
   [Theory]
   [InlineData(nameof(ParameterController.GetById), "GET", "{id:guid}", SharedPermission.Parameters.Read)]
   [InlineData(nameof(ParameterController.GetByParams), "GET", null, SharedPermission.Parameters.Read)]
   [InlineData(nameof(ParameterController.GetOrganizationParameters), "GET", "my-organization", SharedPermission.Parameters.MyOrganization)]
   [InlineData(nameof(ParameterController.GetUserParameters), "GET", "me", SharedPermission.Parameters.Me)]
   [InlineData(nameof(ParameterController.GetValue), "GET", "value", SharedPermission.Parameters.Read)]
   [InlineData(nameof(ParameterController.Update), "PUT", "{id:guid}", SharedPermission.Parameters.Write)]
   [InlineData(nameof(ParameterController.SaveOverride), "PUT", "{id:guid}/override", SharedPermission.Parameters.Override)]
   [InlineData(nameof(ParameterController.Delete), "DELETE", "{id:guid}/override", SharedPermission.Parameters.Override)]
   public void Action_ShouldUseSharedRouteAndPermission(string action, string verb, string? template, string permission)
   {
      var controller = typeof(ParameterController);
      Assert.Equal("api/v{version:apiVersion}/shared/parameters", controller.GetCustomAttribute<RouteAttribute>()?.Template);
      var method = controller.GetMethod(action)!;
      var route = Assert.Single(method.GetCustomAttributes<HttpMethodAttribute>());
      Assert.Equal(verb, Assert.Single(route.HttpMethods));
      Assert.Equal(template, route.Template);
      Assert.Equal(permission, method.GetCustomAttribute<RequirePermissionAttribute>()?.Permission);
   }
}
