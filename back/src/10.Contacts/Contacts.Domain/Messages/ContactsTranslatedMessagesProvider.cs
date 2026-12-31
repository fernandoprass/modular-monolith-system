using Shared.Domain;
using Shared.Domain.Messages;

namespace Contacts.Domain.Messages;

public sealed class ContactsTranslatedMessagesProvider : BaseTranslatedMessagesProvider
{
   //error messages
   public const string DocumentNumberAlreadyExistsError = nameof(DocumentNumberAlreadyExistsError);

   public static ContactsTranslatedMessagesProvider Instance { get; } = new();

   private ContactsTranslatedMessagesProvider()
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
      AddVariableTranslation(ContactsConst.Message.Variable.DocumentType, Shared.Domain.LanguageOptions.English, "DocumentType");
      AddVariableTranslation(ContactsConst.Message.Variable.DocumentType, Shared.Domain.LanguageOptions.Spanish, "DocumentType");
      AddVariableTranslation(ContactsConst.Message.Variable.DocumentType, Shared.Domain.LanguageOptions.PortugueseBrazil, "DocumentType");
      AddTranslation(ContactsConst.Message.Variable.DocumentNumber, LanguageOptions.English, "Document Number");
      AddTranslation(ContactsConst.Message.Variable.DocumentNumber, LanguageOptions.Spanish, "Número de Documento");
      AddTranslation(ContactsConst.Message.Variable.DocumentNumber, LanguageOptions.PortugueseBrazil, "Número do Documento");
   }
}
