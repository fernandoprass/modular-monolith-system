namespace IAM.Application.Contracts;

public interface IIamEventPublisher
{
   Task NotifyUserAsync(
   string templateKey,
   string feature,
   IReadOnlyDictionary<string, string>? values = null,
   CancellationToken cancellationToken = default);

   Task NotifyUserAsync(
      string templateKey,
      Guid organizationId,
      Guid userId,
      string recipient,
      string feature,
      IReadOnlyDictionary<string, string>? values = null,
      CancellationToken cancellationToken = default);
}
