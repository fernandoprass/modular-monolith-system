using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Requests;

public sealed record PersonUpdateRequest(
   PersonType Type,
   string Name,
   Guid DocumentTypeId,
   string DocumentNumber,
   string Phone,
   string Email,
   Guid CountryLkpId
);
