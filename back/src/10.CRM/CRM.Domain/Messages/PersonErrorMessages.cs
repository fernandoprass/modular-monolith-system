using CRM.Domain;
using CRM.Domain.Messages;
using Myce.Response.Messages;

namespace IAM.Domain.Messages;


public class DocumentNumberAlreadyExistsError : ErrorMessage
{
   public DocumentNumberAlreadyExistsError(string documentNumber)
      : base(
         CrmTranslatedMessagesProvider.DocumentNumberAlreadyExistsError,
         CrmTranslatedMessagesProvider.Instance.GetTranslations(CrmTranslatedMessagesProvider.DocumentNumberAlreadyExistsError))
   {
      AddVariable(CrmConst.Message.Variable.DocumentNumber, documentNumber);
   }
}
