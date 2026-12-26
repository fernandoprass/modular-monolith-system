using Courier.API.Controllers;
using FluentAssertions;
using IAM.API.Controllers;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Sentinel.API.Controllers;
using Shared.API.Controllers;
using Shared.Infrastructure.Controllers;

namespace Core.API.Tests;

public class ControllerApplicationPartTests
{
   [Fact]
   public void CoreHostApplicationParts_ShouldExposeModuleControllers()
   {
      var services = new ServiceCollection();

      var mvcBuilder = services
         .AddControllers()
         .AddApplicationPart(typeof(UserController).Assembly)
         .AddApplicationPart(typeof(LogController).Assembly)
         .AddApplicationPart(typeof(EmailController).Assembly)
         .AddApplicationPart(typeof(CRM.API.Controllers.CrmHealthController).Assembly)
         .AddApplicationPart(typeof(LookupController).Assembly);

      var feature = new ControllerFeature();
      mvcBuilder.PartManager.PopulateFeature(feature);

      var controllerTypes = feature.Controllers.Select(controller => controller.AsType()).ToList();

      controllerTypes.Should().Contain([typeof(UserController), typeof(LogController), typeof(EmailController),
         typeof(TemplateController), typeof(LookupController), typeof(ParameterController)]);
      controllerTypes.Should().Contain(typeof(CRM.API.Controllers.CrmHealthController));
      controllerTypes.Should().OnlyContain(type => type.BaseType == typeof(BaseController));
      controllerTypes.Should().NotContain(type => type.Namespace == "Core.API.Controllers");
   }

   [Theory]
   [InlineData(typeof(UserController))]
   [InlineData(typeof(LogController))]
   [InlineData(typeof(EmailController))]
   [InlineData(typeof(CRM.API.Controllers.CrmHealthController))]
   [InlineData(typeof(LookupController))]
   public void StandaloneModuleWithSharedInfrastructureExposesOnlyItsOwnControllers(Type controller)
   {
      var mvc = new ServiceCollection().AddControllers();
      mvc.PartManager.ApplicationParts.Clear();
      mvc.AddApplicationPart(controller.Assembly).AddApplicationPart(typeof(BaseController).Assembly);

      var feature = new ControllerFeature();
      mvc.PartManager.PopulateFeature(feature);

      feature.Controllers.Should().Contain(type => type.AsType() == controller);
      feature.Controllers.Should().OnlyContain(type => type.Assembly == controller.Assembly);
      controller.Assembly.GetReferencedAssemblies().Should().NotContain(a => a.Name == "Shared.API");
   }
}
