using CRM.Infrastructure;

namespace CRM.API.Configure;

public static class CrmModule
{
   public static IServiceCollection AddCrmModule(this IServiceCollection services, IConfiguration configuration) =>
      services.AddCrmInfrastructure(configuration);
}
