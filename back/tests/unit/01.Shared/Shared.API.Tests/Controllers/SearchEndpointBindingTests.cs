using Microsoft.AspNetCore.Mvc;
using Shared.API.Controllers;
using Shared.Domain.DTOs.Requests;

namespace Shared.API.Tests.Controllers;

public class SearchEndpointBindingTests
{
   [Theory]
   [InlineData(typeof(ParameterController), nameof(ParameterController.GetByParams), typeof(ParameterSearchRequest))]
   public void SearchEndpoints_ShouldBindRequestFromQuery(Type controllerType, string methodName, Type requestType)
   {
      var method = controllerType.GetMethod(methodName);
      var requestParameter = method!
         .GetParameters()
         .Single(parameter => parameter.ParameterType == requestType);

      var attribute = requestParameter.GetCustomAttributes(typeof(FromQueryAttribute), inherit: false);

      Assert.Single(attribute);
   }
}
