using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Responses;

public sealed record PersonLiteDto(
    Guid Id, 
    DocumentType DocumentType,
    string DocumentNumber,
    PersonType Type,
    string Name
);
