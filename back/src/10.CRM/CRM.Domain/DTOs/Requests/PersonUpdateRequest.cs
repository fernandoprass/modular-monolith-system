using CRM.Domain.Enums;

namespace CRM.Domain.DTOs.Requests;

public sealed record PersonUpdateRequest(
   PersonType Type,
   string Name,
   Guid DocumentType,
   string DocumentNumber,
   string Phone,
   string Email
);
