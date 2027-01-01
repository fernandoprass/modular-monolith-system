namespace IAM.Domain.DTOs.Requests;

public sealed record OrganizationCreateRequest
(
    string Name,
    string Code,
    string Description,
    string DefaultLanguage,
    Guid CountryLkpId,
    OrganizationUserCreateRequest User
);