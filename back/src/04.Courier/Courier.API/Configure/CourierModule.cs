using Courier.Infrastructure;

namespace Courier.API.Configure;

public static class CourierModule
{
   public static IServiceCollection AddCourierModule(
      this IServiceCollection services,
      IConfiguration configuration)
   {
      return services.AddCourierInfrastructure(configuration);
   }
}
