using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Shared.Infrastructure.ExceptionHandling;

public static class ExceptionHandlingExtensions
{
   public static IServiceCollection AddSharedExceptionHandling(this IServiceCollection services, string moduleName)
   {
      services.AddProblemDetails();
      services.AddSingleton<IExceptionHandler>(provider => new SharedGlobalExceptionHandler(
         moduleName,
         provider.GetRequiredService<ILogger<SharedGlobalExceptionHandler>>(),
         provider.GetRequiredService<IServiceScopeFactory>()));

      return services;
   }
}
