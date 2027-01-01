using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Requests;

public sealed record PersonSearchRequest(
   PersonType? Type,
   DocumentType? DocumentType,
   string DocumentNumber,
   string Name,
   string Email,
   int PageNumber = 1,
   int PageSize = 25
);
