using Shared.Domain.Messages;

namespace CRM.Domain.Messages;

public sealed class CrmTranslatedMessagesProvider : BaseTranslatedMessagesProvider
{
   public static CrmTranslatedMessagesProvider Instance { get; } = new();

   private CrmTranslatedMessagesProvider()
   {
      // Register module messages and entity names for every language in LanguageOptions.
   }
}
