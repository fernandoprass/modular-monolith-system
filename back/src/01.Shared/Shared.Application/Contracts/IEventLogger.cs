using Shared.Domain.Enums;

namespace Shared.Application.Contracts;

public interface IEventLogger
{
   Task LogAuditAsync(
      string module,
      string feature,
      string action,
      AuditPrivacyLevel privacyLevel,
      RetentionPolicy retentionPolicy,
      string description,
      Guid? targetId = null,
      object? metadata = null,
      Guid? organizationId = null,
      CancellationToken cancellationToken = default);

   Task LogSystemAsync(
      string module,
      SystemLogLevel level,
      SystemLogStatus status,
      string message,
      Exception? exception = null,
      Guid? organizationId = null,
      Guid? userId = null,
      Dictionary<string, object>? properties = null,
      CancellationToken cancellationToken = default);
}
