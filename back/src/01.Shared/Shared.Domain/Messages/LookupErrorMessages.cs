using Myce.Response.Messages;

namespace Shared.Domain.Messages;

internal class LookupInvalidTranslationsError : ErrorMessage
{
   public LookupInvalidTranslationsError()
      : base(
         SharedTranslatedMessagesProvider.LookupInvalidTranslationsError,
         SharedTranslatedMessagesProvider.Instance.GetTranslations(SharedTranslatedMessagesProvider.LookupInvalidTranslationsError)) { }
}

internal class LookupInvalidParentError : ErrorMessage
{
   public LookupInvalidParentError()
      : base(
         SharedTranslatedMessagesProvider.LookupInvalidParentError,
         SharedTranslatedMessagesProvider.Instance.GetTranslations(SharedTranslatedMessagesProvider.LookupInvalidParentError)) { }
}

internal class LookupDuplicateCodeError : ErrorMessage
{
   public LookupDuplicateCodeError()
      : base(
         SharedTranslatedMessagesProvider.LookupDuplicateCodeError,
         SharedTranslatedMessagesProvider.Instance.GetTranslations(SharedTranslatedMessagesProvider.LookupDuplicateCodeError)) { }
}

internal class LookupInvalidPageError : ErrorMessage
{
   public LookupInvalidPageError()
      : base(
         SharedTranslatedMessagesProvider.LookupInvalidPageError,
         SharedTranslatedMessagesProvider.Instance.GetTranslations(SharedTranslatedMessagesProvider.LookupInvalidPageError)) { }
}

internal class LookupConcurrencyError : Myce.Response.Messages.ErrorMessage
{
   public LookupConcurrencyError() : base(SharedTranslatedMessagesProvider.LookupConcurrencyError,
      SharedTranslatedMessagesProvider.Instance.GetTranslations(SharedTranslatedMessagesProvider.LookupConcurrencyError)) { }
}

internal class LookupInvalidCodeError : Myce.Response.Messages.ErrorMessage
{
   public LookupInvalidCodeError() : base(SharedTranslatedMessagesProvider.LookupInvalidCodeError,
      SharedTranslatedMessagesProvider.Instance.GetTranslations(SharedTranslatedMessagesProvider.LookupInvalidCodeError)) { }
}
