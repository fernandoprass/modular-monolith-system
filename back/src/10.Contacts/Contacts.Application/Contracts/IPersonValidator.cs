using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.Entities;
using Myce.Response;

namespace Contacts.Application.Contracts;

public interface IPersonValidator
{
   Result ValidateCreate(PersonCreateRequest request, bool isDocumentNumberUsed);
   Result ValidateUpdate(Person? entity, PersonUpdateRequest request, bool isDocumentNumberUsed);
}
