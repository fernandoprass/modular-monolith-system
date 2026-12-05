using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Interfaces;
using Shared.Domain.Mappers;

namespace Shared.Infrastructure.QueryRepositories;

internal class LookupQueryRepository(SharedDbContext dbContext) : ILookupQueryRepository
{
   public async Task<IReadOnlyList<LookupItemDto>> GetItemsAsync(LookupItemsRequest request, Guid organizationId,
      Shared.Domain.Enums.LookupSortBy sortedBy, CancellationToken cancellationToken = default)
   {
      var language = LanguageOptions.Normalize(request.LanguageCode ?? SharedConst.System.DefaultLanguage);
      var type = request.Type.Trim().ToLowerInvariant();
      var query = dbContext.Lookups.AsNoTracking()
         .Where(x => x.Type == type && (x.OrganizationId == null || x.OrganizationId == organizationId));
      if (request.ParentId.HasValue) query = query.Where(x => x.ParentId == request.ParentId);

      var localized = query.Select(x => new
      {
         x.Id, x.Code, x.IsActive,
         Value = x.Translations.Where(t => t.IsActive &&
               (t.LanguageCode == language || t.LanguageCode == SharedConst.System.DefaultLanguage))
            .OrderByDescending(t => t.LanguageCode == language)
            .Select(t => t.Value).FirstOrDefault() ?? x.Code
      });
      var matches = localized.Where(x => request.IncludeInactive || x.IsActive);
      if (!string.IsNullOrWhiteSpace(request.Search))
      {
         var pattern = "%" + EscapeLike(request.Search.Trim()) + "%";
         matches = matches.Where(x => EF.Functions.ILike(x.Code, pattern, "\\") || EF.Functions.ILike(x.Value, pattern, "\\"));
      }

      var ordered = sortedBy == Shared.Domain.Enums.LookupSortBy.Value
         ? matches.OrderBy(x => x.Value).ThenBy(x => x.Code).ThenBy(x => x.Id)
         : matches.OrderBy(x => x.Code).ThenBy(x => x.Id);
      var items = await ordered.Take(Math.Min(request.Take, SharedConst.Pagination.MaxPageSize))
         .Select(x => new LookupItemDto(x.Id, x.Code, x.Value, x.IsActive)).ToListAsync(cancellationToken);

      // Preserve the saved selection, including inactive items, without widening tenant/type/parent scope.
      if (request.SelectedId.HasValue && items.All(x => x.Id != request.SelectedId.Value))
      {
         var selected = await localized.Where(x => x.Id == request.SelectedId.Value)
            .Select(x => new LookupItemDto(x.Id, x.Code, x.Value, x.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
         if (selected != null) items.Add(selected);
      }
      return items;
   }

   public async Task<LookupTypeDto?> GetTypeAsync(string type, CancellationToken cancellationToken = default)
   {
      cancellationToken.ThrowIfCancellationRequested();
      if (string.IsNullOrWhiteSpace(type)) return null;

      var normalizedType = type.Trim().ToLowerInvariant();
      return await dbContext.LookupTypes.AsNoTracking()
         .Where(x => x.Type == normalizedType)
         .Select(x => new LookupTypeDto(x.Type, x.ParentType, x.AllowTenantEdit, x.CodeFormat,
            x.CodeMaxLength, x.CodePaddingWidth, x.PadCodeWithZeros, x.CodeGenerationMode, x.MetadataSchema, x.SortedBy, x.ShowCode))
         .SingleOrDefaultAsync(cancellationToken);
   }

   public async Task<LookupDto?> GetByIdAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default)
   {
      var lookup = await dbContext.Lookups.AsNoTracking()
         .Include(x => x.Translations)
         .SingleOrDefaultAsync(x => x.Id == id && (x.OrganizationId == null || x.OrganizationId == organizationId), cancellationToken);
      
      return lookup?.ToLookupDto();
   }

   public async Task<PagedResultDto<LookupLiteDto>> GetAsync(LookupSearchRequest request, Guid organizationId,
      CancellationToken cancellationToken = default)
   {
      var language = LanguageOptions.Normalize(request.LanguageCode ?? SharedConst.System.DefaultLanguage);
      var query = dbContext.Lookups.AsNoTracking().Where(x => x.OrganizationId == null || x.OrganizationId == organizationId);
      if (!string.IsNullOrWhiteSpace(request.Type))
      {
         var type = request.Type.Trim().ToLowerInvariant();
         query = query.Where(x => x.Type == type);
      }

      if (request.RootsOnly)
      {
         query = query.Where(x => x.ParentId == null);
      }
      else if (request.ParentId.HasValue)
      {
         query = query.Where(x => x.ParentId == request.ParentId);
      }
      if (request.IsActive.HasValue)
      {
         query = query.Where(x => x.IsActive == request.IsActive);
      }

      if (!string.IsNullOrWhiteSpace(request.Code) || !string.IsNullOrWhiteSpace(request.Value))
      {
         var codePattern = string.IsNullOrWhiteSpace(request.Code) ? null : "%" + EscapeLike(request.Code.Trim()) + "%";
         var valuePattern = string.IsNullOrWhiteSpace(request.Value) ? null : "%" + EscapeLike(request.Value.Trim()) + "%";
         query = query.Where(x => x.Translations.Any(t => t.IsActive && t.LanguageCode == language &&
            (codePattern == null || EF.Functions.ILike(t.Code, codePattern, "\\")) &&
            (valuePattern == null || EF.Functions.ILike(t.Value, valuePattern, "\\"))));
      }

      var pageSize = Math.Min(request.PageSize, SharedConst.Pagination.MaxPageSize);
      var count = await query.LongCountAsync(cancellationToken);
      var items = await query.OrderBy(x => x.Type)
         .ThenBy(x => x.Code).ThenBy(x => x.Id)
         .Skip(checked((request.PageNumber - 1) * pageSize)).Take(pageSize)
         .Select(x => new
         {
            x.Id, x.Type, x.Code, x.IsActive, x.ParentId, x.OrganizationId, x.Metadata,
            Translation = x.Translations.Where(t => t.IsActive &&
               (t.LanguageCode == language || t.LanguageCode == SharedConst.System.DefaultLanguage))
               .OrderByDescending(t => t.LanguageCode == language).FirstOrDefault()
         })
         .Select(x => new LookupLiteDto(x.Id, x.Type, x.Code, x.IsActive, x.ParentId, x.OrganizationId,
            x.Translation == null ? x.Code : x.Translation.Value,
            x.Translation == null ? null : x.Translation.Description,
            x.Translation == null ? null : x.Translation.LanguageCode, x.Metadata))
         .ToListAsync(cancellationToken);
      return new(items, request.PageNumber, pageSize, count, (int)Math.Ceiling(count / (double)pageSize));
   }

   private static string EscapeLike(string value) =>
      value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
