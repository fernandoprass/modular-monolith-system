using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Responses;

public sealed record PersonDto(
    Guid Id,
    PersonType Type,
    string Name,
    Guid DocumentTypeId,
    string DocumentNumber,
    string Phone,
    string Email,
    Guid CountryLkpId,
    Guid OrganizationId
);
