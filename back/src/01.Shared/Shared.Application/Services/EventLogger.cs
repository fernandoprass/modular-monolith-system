using Shared.Application.Contracts;
using Shared.Domain.Enums;
using Shared.Domain.Events;
using Shared.Domain.Interfaces;
using System.Text.Json;

namespace Shared.Application.Services;

internal sealed class EventLogger(IEventPublisher publisher, IUserContext userContext) : IEventLogger
{
   public Task LogAuditAsync(
      string module,
      string feature,
      string action,
      AuditPrivacyLevel privacyLevel,
      RetentionPolicy retentionPolicy,
      string description,
      Guid? targetId = null,
      object? metadata = null,
      Guid? organizationId = null,
      CancellationToken cancellationToken = default)
   {
      var auditLog = AuditLogEvent.Create(
         module: module.ToLowerInvariant(),
         feature: feature,
         action: action,
         description: description,
         privacyLevel: privacyLevel,
         retentionPolicy: retentionPolicy,
         ipAddress: userContext.IpAddress,
         userAgent: userContext.UserAgent,
         userId: userContext.UserId,
         targetId: targetId ?? Guid.Empty,
         organizationId: organizationId ?? userContext.OrganizationId,
         metadata: JsonSerializer.Serialize(metadata ?? new { })
      );

      return publisher.PublishAuditLogEventAsync(auditLog, cancellationToken);
   }

   public Task LogSystemAsync(
      string module,
      SystemLogLevel level,
      SystemLogStatus status,
      string message,
      Exception? exception = null,
      Guid? organizationId = null,
      Guid? userId = null,
      Dictionary<string, object>? properties = null,
      CancellationToken cancellationToken = default)
   {
      var systemLog = new SystemLogEvent
      {
         Module = module,
         Level = level,
         Status = status,
         Message = message,
         // Do not forward raw exception text or source paths to Sentinel.
         Exception = exception?.GetType().Name,
         OrganizationId = organizationId ?? OptionalId(userContext.OrganizationId),
         UserId = userId ?? OptionalId(userContext.UserId),
         Properties = properties ?? []
      };

      return publisher.PublishSystemLogEventAsync(systemLog, cancellationToken);
   }

   private static Guid? OptionalId(Guid id) => id == Guid.Empty ? null : id;
}
