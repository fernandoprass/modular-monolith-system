using IAM.Application.Contracts;
using IAM.Domain;
using Shared.Application.Contracts;
using Shared.Domain;
using Shared.Domain.Events;
using Shared.Domain.Interfaces;

namespace IAM.Application.Services;

public class IamEventPublisher(
   IEventPublisher eventPublisher,
   IUserContext userContext) : IIamEventPublisher
{
   private readonly IEventPublisher _eventPublisher = eventPublisher;
   private readonly IUserContext _userContext = userContext;

   public async Task NotifyUserAsync(
   string templateKey,
   Guid organizationId,
   Guid userId,
   string recipient,
   string feature,
   IReadOnlyDictionary<string, string>? values = null,
   CancellationToken cancellationToken = default)
   {
      var messageRequest = new UserMessageEvent(
         organizationId,
         userId,
         IamConst.System.ModuleName.ToLowerInvariant(),
         feature,
         templateKey,
         GetLanguage(),
         recipient,
         values);

      await _eventPublisher.PublishUserMessageEventAsync(messageRequest, cancellationToken);
   }

   public async Task NotifyUserAsync(
      string templateKey,
      string feature,
      IReadOnlyDictionary<string, string>? values = null,
      CancellationToken cancellationToken = default)
   {
      var messageRequest = new UserMessageEvent(
         _userContext.OrganizationId,
         _userContext.UserId, 
         IamConst.System.ModuleName.ToLowerInvariant(),
         feature,
         templateKey,
         GetLanguage(),
         _userContext.UserEmail,
         values);

      await _eventPublisher.PublishUserMessageEventAsync(messageRequest, cancellationToken);
   }

   private string GetLanguage()
   {
      return string.IsNullOrWhiteSpace(_userContext.Language)
         ? SharedConst.System.DefaultLanguage
         : _userContext.Language.Trim().ToLowerInvariant();
   }
}
