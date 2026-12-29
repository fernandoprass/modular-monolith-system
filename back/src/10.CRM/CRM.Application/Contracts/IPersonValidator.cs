using CRM.Domain.DTOs.Requests;
using CRM.Domain.Entities;
using Myce.Response;

namespace CRM.Application.Contracts;

public interface IPersonValidator
{
   Result ValidateCreate(PersonCreateRequest request, bool isDocumentNumberUsed);
   Result ValidateUpdate(Person? entity, PersonUpdateRequest request, bool isDocumentNumberUsed);
}
