using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Responses;

public sealed record PersonDto(
    Guid Id,
    PersonType Type,
    string Name,
    DocumentType DocumentType,
    string DocumentNumber,
    string Phone,
    string Email,
    Guid CountryLkpId,
    Guid OrganizationId,
    AddressDto? Address
);
