using CRM.Domain.Enums;

namespace CRM.Domain.DTOs.Requests;

public sealed record PersonUpdateRequest(
   PersonType Type,
   string Name,
   Guid DocumentTypeId,
   string DocumentNumber,
   string Phone,
   string Email,
   Guid CountryLkpId
);
