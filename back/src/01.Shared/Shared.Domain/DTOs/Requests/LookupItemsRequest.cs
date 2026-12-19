namespace Shared.Domain.DTOs.Requests;

public record LookupItemsRequest(
   string Type,
   Guid? ParentId = null,
   string? Search = null,
   string? LanguageCode = null,
   Guid? SelectedId = null,
   bool IncludeInactive = false,
   int Take = SharedConst.Pagination.DefaultPageSize,
   Guid? OrganizationId = null);
