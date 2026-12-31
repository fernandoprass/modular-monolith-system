using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Responses;

public sealed record DocumentTypeDto(
    DocumentType Type,
    string Code,
    string Name,
    string? DisplayMask,
    string? InputRegex,
    bool IsForIndividuals,
    bool IsForCompanies,
    string? CountryCode,
    DocumentType? ParentType,
    bool IsActive);
