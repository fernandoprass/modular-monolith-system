using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Responses;

public sealed record PersonLiteDto(
    Guid Id, 
    PersonType Type,
    string Name,
    string Phone
);
