using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Requests;

public sealed record PersonCreateRequest(
   PersonType Type,
   string Name,
   Guid DocumentTypeId,
   string DocumentNumber,
   string Phone,
   string Email,
   Guid CountryLkpId
);
