using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Requests;

public sealed record PersonSearchRequest(
   PersonType? Type,
   Guid? DocumentTypeId,
   string DocumentNumber,
   string Name,
   string Email,
   int PageNumber = 1,
   int PageSize = 25
);
