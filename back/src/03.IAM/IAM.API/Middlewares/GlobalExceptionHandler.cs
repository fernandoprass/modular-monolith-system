using IAM.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Shared.Domain.Interfaces;
using Shared.Infrastructure.ExceptionHandling;

namespace IAM.API.Middlewares;

public class GlobalExceptionHandler(
   ILogger<GlobalExceptionHandler> logger,
   IServiceProvider serviceProvider) : IExceptionHandler
{
   private readonly ILogger<GlobalExceptionHandler> _logger = logger;
   private readonly IServiceProvider _serviceProvider = serviceProvider;

   public async ValueTask<bool> TryHandleAsync(
       HttpContext httpContext,
       Exception exception,
       CancellationToken cancellationToken)
   {
      _logger.LogError("Unhandled {ExceptionType} for request {RequestId}", exception.GetType().Name, httpContext.TraceIdentifier);

      if (httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint is RouteEndpoint endpoint &&
          endpoint.RoutePattern.RawText is { } template)
      {
         httpContext.Features.Set(new ExceptionRoute(template));
      }

      await ExceptionResponseWriter.WriteAsync(httpContext, exception, cancellationToken);
      await PublishSystemLogAsync(httpContext, exception, cancellationToken);
      return true;
   }

   private async Task PublishSystemLogAsync(
      HttpContext httpContext,
      Exception exception,
      CancellationToken cancellationToken)
   {
      try
      {
         using var scope = _serviceProvider.CreateScope();
         var publisher = scope.ServiceProvider.GetRequiredService<IExceptionSystemLogPublisher>();

         await publisher.PublishAsync(
            IamConst.System.ModuleName,
            httpContext,
            exception,
            cancellationToken);
      }
      catch (Exception)
      {
         _logger.LogError("Failed to publish IAM exception log for request {RequestId}", httpContext.TraceIdentifier);
      }
   }
}
