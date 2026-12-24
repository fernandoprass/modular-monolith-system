using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Domain.Interfaces;

namespace Shared.Infrastructure.ExceptionHandling;

public class SharedGlobalExceptionHandler(
   string moduleName,
   ILogger logger,
   IServiceScopeFactory scopeFactory) : IExceptionHandler
{
   public async ValueTask<bool> TryHandleAsync(
      HttpContext httpContext,
      Exception exception,
      CancellationToken cancellationToken)
   {
      logger.LogError("Unhandled {ExceptionType} in {Module} for request {RequestId}",
         exception.GetType().Name, moduleName, httpContext.TraceIdentifier);

      if (httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint is RouteEndpoint endpoint &&
          endpoint.RoutePattern.RawText is { } template)
      {
         httpContext.Features.Set(new ExceptionRoute(template));
      }

      await ExceptionResponseWriter.WriteAsync(httpContext, exception, cancellationToken);

      try
      {
         // The failing request may already have a failed database operation in its scope.
         await using var scope = scopeFactory.CreateAsyncScope();
         var publisher = scope.ServiceProvider.GetRequiredService<IExceptionSystemLogPublisher>();
         await publisher.PublishAsync(moduleName, httpContext, exception, cancellationToken);
      }
      catch (Exception)
      {
         logger.LogError("Failed to record {Module} exception log for request {RequestId}", moduleName, httpContext.TraceIdentifier);
      }

      return true;
   }
}
