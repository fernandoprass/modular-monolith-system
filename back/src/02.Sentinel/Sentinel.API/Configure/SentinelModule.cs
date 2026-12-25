using Sentinel.Infrastructure;

namespace Sentinel.API.Configure;

public static class SentinelModule
{
   public static IServiceCollection AddSentinelModule(
      this IServiceCollection services,
      IConfiguration configuration)
   {
      return services.AddSentinelInfrastructure(configuration);
   }
}
