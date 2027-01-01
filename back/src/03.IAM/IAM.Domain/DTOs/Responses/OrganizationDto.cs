namespace IAM.Domain.DTOs.Responses;

public sealed record OrganizationDto
(
   Guid Id,
   string Code,
   string Name,
   string? Description,
   string DefaultLanguage,
   bool IsActive,
   Guid CountryLkpId
);