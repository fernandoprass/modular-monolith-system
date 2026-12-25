using Sentinel.Domain.Entities;
using Sentinel.Domain.Interfaces;
using Shared.Application.Contracts;
using Shared.Domain.Interfaces;
using Shared.Infrastructure.ExceptionHandling;
using System.Text.Json;

namespace Sentinel.API.Middlewares;

internal sealed class SentinelExceptionSystemLogPublisher(
   ISentinelUnitOfWork unitOfWork,
   IUserContext userContext) : IExceptionSystemLogPublisher
{
   public async Task PublishAsync(
      string module,
      HttpContext httpContext,
      Exception exception,
      CancellationToken cancellationToken = default)
   {
      var systemLogEvent = SystemLogEventFactory.Create(module, httpContext, exception, userContext);
      var propertiesJson = JsonSerializer.Serialize(systemLogEvent.Properties);
      var systemLog = SystemLog.FromEvent(systemLogEvent, propertiesJson);

      await unitOfWork.SystemLogs.AddAsync(systemLog, cancellationToken);
      await unitOfWork.SaveChangesAsync(cancellationToken);
   }
}
