using CRM.Domain.Enums;

namespace CRM.Domain.DTOs.Requests;

public sealed record PersonCreateRequest(
   PersonType Type,
   string Name,
   Guid DocumentTypeId,
   string DocumentNumber,
   string Phone,
   string Email,
   Guid CountryLkpId
);
