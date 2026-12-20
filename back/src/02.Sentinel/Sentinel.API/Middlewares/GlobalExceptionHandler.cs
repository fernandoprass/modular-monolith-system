using Microsoft.AspNetCore.Diagnostics;
using Sentinel.Domain;
using Sentinel.Domain.Entities;
using Sentinel.Domain.Interfaces;
using Shared.Application.Contracts;
using Shared.Infrastructure.ExceptionHandling;
using System.Text.Json;

namespace Sentinel.API.Middlewares;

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
      await SaveSystemLogAsync(httpContext, exception, cancellationToken);
      return true;
   }

   private async Task SaveSystemLogAsync(
      HttpContext httpContext,
      Exception exception,
      CancellationToken cancellationToken)
   {
      try
      {
         using var scope = _serviceProvider.CreateScope();
         var unitOfWork = scope.ServiceProvider.GetRequiredService<ISentinelUnitOfWork>();
         var userContext = scope.ServiceProvider.GetRequiredService<IUserContext>();

         var systemLogEvent = SystemLogEventFactory.Create(
            module: SentinelConst.System.ModuleName, 
            httpContext: httpContext,
            exception: exception, 
            userContext: userContext);
         
         var propertiesJson = JsonSerializer.Serialize(systemLogEvent.Properties);

         var systemLog = SystemLog.Create(
            systemLogEvent.Id,
            systemLogEvent.Level,
            systemLogEvent.Status,
            systemLogEvent.RetentionPolicy,
            systemLogEvent.Module,
            systemLogEvent.Message,
            systemLogEvent.Exception,
            systemLogEvent.StackTrace,
            systemLogEvent.RequestId,
            systemLogEvent.UserId,
            systemLogEvent.OrganizationId,
            propertiesJson);

         await unitOfWork.SystemLogs.AddAsync(systemLog, cancellationToken);
         await unitOfWork.SaveChangesAsync(cancellationToken);
      }
      catch (Exception)
      {
         _logger.LogError("Failed to persist Sentinel exception log for request {RequestId}", httpContext.TraceIdentifier);
      }
   }
}
