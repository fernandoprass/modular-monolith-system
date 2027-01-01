namespace IAM.Domain.DTOs.Requests;

public sealed record OrganizationSearchRequest(
   string? Code = null,
   string? Name = null,
   Guid? OrganizationId = null,
   bool? IsActive = null,
   Guid? CountryLkpId = null,
   int PageNumber = 1,
   int PageSize = 25);
