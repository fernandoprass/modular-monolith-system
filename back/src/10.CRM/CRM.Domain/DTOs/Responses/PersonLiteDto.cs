using CRM.Domain.Enums;

namespace CRM.Domain.DTOs.Responses;

public sealed record PersonLiteDto(
    Guid Id, 
    PersonType Type,
    string Name,
    string Phone
);
