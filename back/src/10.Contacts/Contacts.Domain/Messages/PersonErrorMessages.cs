using Contacts.Domain;
using Contacts.Domain.Messages;
using Myce.Response.Messages;

namespace IAM.Domain.Messages;


public class DocumentNumberAlreadyExistsError : ErrorMessage
{
   public DocumentNumberAlreadyExistsError(string documentNumber)
      : base(
         ContactsTranslatedMessagesProvider.DocumentNumberAlreadyExistsError,
         ContactsTranslatedMessagesProvider.Instance.GetTranslations(ContactsTranslatedMessagesProvider.DocumentNumberAlreadyExistsError))
   {
      AddVariable(ContactsConst.Message.Variable.DocumentNumber, documentNumber);
   }
}
