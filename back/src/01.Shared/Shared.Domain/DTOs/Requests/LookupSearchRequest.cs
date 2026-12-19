namespace Shared.Domain.DTOs.Requests;

public record LookupSearchRequest(
   string? Type = null,
   Guid? ParentId = null,
   string? LanguageCode = null,
   string? Code = null,
   string? Value = null,
   bool? IsActive = true,
   Guid? OrganizationId = null,
   int PageNumber = SharedConst.Pagination.DefaultPageNumber,
   int PageSize = SharedConst.Pagination.DefaultPageSize
);
