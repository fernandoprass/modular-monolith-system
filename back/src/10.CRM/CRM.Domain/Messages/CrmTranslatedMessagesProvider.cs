using Shared.Domain;
using Shared.Domain.Messages;

namespace CRM.Domain.Messages;

public sealed class CrmTranslatedMessagesProvider : BaseTranslatedMessagesProvider
{
   //error messages
   public const string DocumentNumberAlreadyExistsError = nameof(DocumentNumberAlreadyExistsError);

   public static CrmTranslatedMessagesProvider Instance { get; } = new();

   private CrmTranslatedMessagesProvider()
   {
      AddErrorMessagesTranslations();
      AddVariableTranslations();
   }

   private void AddErrorMessagesTranslations()
   {
      AddTranslation(DocumentNumberAlreadyExistsError, LanguageOptions.English, "The document number '{documentNumber}' already exists.");
      AddTranslation(DocumentNumberAlreadyExistsError, LanguageOptions.Spanish, "El número de documento '{documentNumber}' ya existe.");
      AddTranslation(DocumentNumberAlreadyExistsError, LanguageOptions.PortugueseBrazil, "O número do documento '{documentNumber}' já existe.");
   }

   private void AddVariableTranslations()
   {
      AddTranslation(CrmConst.Message.Variable.DocumentNumber, LanguageOptions.English, "Document Number");
      AddTranslation(CrmConst.Message.Variable.DocumentNumber, LanguageOptions.Spanish, "Número de Documento");
      AddTranslation(CrmConst.Message.Variable.DocumentNumber, LanguageOptions.PortugueseBrazil, "Número do Documento");
   }
}
