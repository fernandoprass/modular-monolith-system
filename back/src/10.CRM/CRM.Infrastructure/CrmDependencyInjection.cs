using CRM.Domain;
using CRM.Domain.Interfaces;
using CRM.Infrastructure.UoW;
using Shared.Domain;
using Shared.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CRM.Infrastructure;

public static class CrmDependencyInjection
{
   public static IServiceCollection AddCrmInfrastructure(this IServiceCollection services, IConfiguration configuration)
   {
      var connection = configuration.GetConnectionString(CrmConst.Database.ConnectionString)
         ?? configuration.GetConnectionString(SharedConst.Database.ConnectionString)
         ?? throw new InvalidOperationException("CRM database connection string is required.");
      services.AddDbContext<CrmDbContext>(options => options.ConfigureApiDatabase(connection));
      services.AddScoped<ICrmUnitOfWork, CrmUnitOfWork>();
      return services;
   }
}
