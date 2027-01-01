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
      AddVariableTranslation(ContactsConst.Message.Variable.Address, LanguageOptions.English, "Address");
      AddVariableTranslation(ContactsConst.Message.Variable.Address, LanguageOptions.Spanish, "Dirección");
      AddVariableTranslation(ContactsConst.Message.Variable.Address, LanguageOptions.PortugueseBrazil, "Endereço");

      AddVariableTranslation(ContactsConst.Message.Variable.DocumentType, LanguageOptions.English, "DocumentType");
      AddVariableTranslation(ContactsConst.Message.Variable.DocumentType, LanguageOptions.Spanish, "Tipo de Documento");
      AddVariableTranslation(ContactsConst.Message.Variable.DocumentType, LanguageOptions.PortugueseBrazil, "Tipo de Documento");

      AddVariableTranslation(ContactsConst.Message.Variable.DocumentNumber, LanguageOptions.English, "Document Number");
      AddVariableTranslation(ContactsConst.Message.Variable.DocumentNumber, LanguageOptions.Spanish, "Número de Documento");
      AddVariableTranslation(ContactsConst.Message.Variable.DocumentNumber, LanguageOptions.PortugueseBrazil, "Número do Documento");

      AddVariableTranslation(ContactsConst.Message.Variable.Person, LanguageOptions.English, "Person");
      AddVariableTranslation(ContactsConst.Message.Variable.Person, LanguageOptions.Spanish, "Persona");
      AddVariableTranslation(ContactsConst.Message.Variable.Person, LanguageOptions.PortugueseBrazil, "Pessoa");
   }
}
