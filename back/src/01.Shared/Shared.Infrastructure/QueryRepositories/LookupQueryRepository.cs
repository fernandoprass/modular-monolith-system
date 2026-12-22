using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Domain.Enums;
using Shared.Domain;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Interfaces;
using Shared.Domain.Mappers;

namespace Shared.Infrastructure.QueryRepositories;

internal class LookupQueryRepository(SharedDbContext dbContext) : ILookupQueryRepository
{
   public Task<bool> ExistsAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default) =>
      dbContext.Lookups.AsNoTracking().AnyAsync(x => x.Id == id && x.IsActive &&
         (x.OrganizationId == null || x.OrganizationId == organizationId), cancellationToken);

   public async Task<LookupTypeDto?> GetTypeAsync(string type, CancellationToken cancellationToken = default)
   {
      if (string.IsNullOrWhiteSpace(type)) return null;

      var normalizedType = type.Trim().ToLowerInvariant();
      return await dbContext.LookupTypes.AsNoTracking()
         .Where(x => x.Type == normalizedType)
         .Select(x => LookupMappers.ToLookupTypeDto(x))
         .SingleOrDefaultAsync(cancellationToken);
   }

   public async Task<IReadOnlyList<LookupTypeDto>> GetTypesAsync(CancellationToken cancellationToken = default) =>
   await dbContext.LookupTypes.AsNoTracking()
      .OrderBy(x => x.Type)
      .Select(x => LookupMappers.ToLookupTypeDto(x))
      .ToListAsync(cancellationToken);

   public async Task<LookupDto?> GetByIdAsync(Guid id, Guid? authorizedOrganizationId, CancellationToken cancellationToken = default)
   {
      var lookup = await dbContext.Lookups.AsNoTracking()
         .Include(x => x.Translations)
         .SingleOrDefaultAsync(x => x.Id == id && (!authorizedOrganizationId.HasValue || x.OrganizationId == null || x.OrganizationId == authorizedOrganizationId), cancellationToken);

      return lookup?.ToLookupDto();
   }

   public async Task<LookupParentDto?> GetParentAsync(Guid id, string? languageCode, Guid? authorizedOrganizationId,
      CancellationToken cancellationToken = default)
   {
      var query = BuildScopedQuery(new LookupSearchRequest(), authorizedOrganizationId).Where(x => x.Id == id);
      return await Localize(query, languageCode)
         .Select(x => new LookupParentDto(x.Lookup.Id, x.Lookup.Code, x.Value, x.Lookup.Type))
         .SingleOrDefaultAsync(cancellationToken);
   }

   public async Task<IReadOnlyList<LookupItemDto>> GetItemsAsync(LookupItemsRequest request, Guid? authorizedOrganizationId,
      LookupSortBy sortedBy, CancellationToken cancellationToken = default)
   {
      var query = BuildScopedQuery(new LookupSearchRequest(Type: request.Type, ParentId: request.ParentId,
         OrganizationId: request.OrganizationId), authorizedOrganizationId);
      var localized = Localize(query, request.LanguageCode);
      var matches = localized.Where(x => request.IncludeInactive || x.Lookup.IsActive);
      if (!string.IsNullOrWhiteSpace(request.Search))
      {
         var pattern = "%" + EscapeLike(request.Search.Trim()) + "%";
         matches = matches.Where(x => EF.Functions.ILike(x.Lookup.Code, pattern, "\\") || EF.Functions.ILike(x.Value, pattern, "\\"));
      }

      var ordered = ApplyOrdering(matches, sortedBy);
      var items = await ordered.Take(Math.Min(request.Take, SharedConst.Pagination.MaxPageSize))
         .Select(x => new LookupItemDto(x.Lookup.Id, x.Lookup.Code, x.Value, x.Lookup.IsActive)).ToListAsync(cancellationToken);

      // Preserve the saved selection, including inactive items, without widening tenant/type/parent scope.
      if (request.SelectedId.HasValue && items.All(x => x.Id != request.SelectedId.Value))
      {
         var selected = await localized.Where(x => x.Lookup.Id == request.SelectedId.Value)
            .Select(x => new LookupItemDto(x.Lookup.Id, x.Lookup.Code, x.Value, x.Lookup.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
         if (selected != null) items.Add(selected);
      }
      return items;
   }

   public async Task<PagedResultDto<LookupLiteDto>> GetAsync(LookupSearchRequest request, Guid? authorizedOrganizationId,
      CancellationToken cancellationToken = default)
   {
      var query = BuildScopedQuery(request, authorizedOrganizationId);
      if (request.IsActive.HasValue)
      {
         query = query.Where(x => x.IsActive == request.IsActive);
      }
      if (!string.IsNullOrWhiteSpace(request.Code))
      {
         var pattern = "%" + EscapeLike(request.Code.Trim()) + "%";
         query = query.Where(x => EF.Functions.ILike(x.Code, pattern, "\\"));
      }
      var localized = Localize(query, request.LanguageCode);
      var filterByValue = !string.IsNullOrWhiteSpace(request.Value);
      if (filterByValue)
      {
         var pattern = "%" + EscapeLike(request.Value.Trim()) + "%";
         localized = localized.Where(x => EF.Functions.ILike(x.Value, pattern, "\\"));
      }
      var pageSize = Math.Min(request.PageSize, SharedConst.Pagination.MaxPageSize);
      var count = filterByValue
         ? await localized.LongCountAsync(cancellationToken)
         : await query.LongCountAsync(cancellationToken);
      var items = await ApplyOrdering(localized)
         .Skip(checked((request.PageNumber - 1) * pageSize)).Take(pageSize)
         .Select(x => new LookupLiteDto(x.Lookup.Id, x.Lookup.Type, x.Lookup.Code, x.Value, x.LanguageCode,
                                        x.Lookup.IsActive, x.Lookup.ParentId, x.Lookup.OrganizationId, x.Lookup.Revision))
         .ToListAsync(cancellationToken);
      return new(items, request.PageNumber, pageSize, count, (int)Math.Ceiling(count / (double)pageSize));
   }

   private IQueryable<Lookup> BuildScopedQuery(LookupSearchRequest request, Guid? authorizedOrganizationId)
   {
      var query = dbContext.Lookups.AsNoTracking()
         .Where(x => !authorizedOrganizationId.HasValue || x.OrganizationId == null || x.OrganizationId == authorizedOrganizationId);

      if (request.OrganizationId.HasValue)
      {
         query = query.Where(x => x.OrganizationId == request.OrganizationId);   
      }

      if (!string.IsNullOrWhiteSpace(request.Type))
      {
         var type = request.Type.Trim().ToLowerInvariant();
         query = query.Where(x => x.Type == type);
      }
      
      if (request.ParentId.HasValue)
      {
         query = query.Where(x => x.ParentId == request.ParentId);
      }
      return query;
   }

   private IQueryable<LocalizedLookup> Localize(IQueryable<Lookup> query, string? languageCode)
   {
      var language = LanguageOptions.Normalize(languageCode ?? SharedConst.System.DefaultLanguage);
      var translations = dbContext.LookupTranslations.AsNoTracking().Where(t => t.IsActive);
      return from lookup in query
             join requested in translations.Where(t => t.LanguageCode == language)
                on lookup.Id equals requested.LookupId into requestedTranslations
             from requested in requestedTranslations.DefaultIfEmpty()
             join fallback in translations.Where(t => t.LanguageCode == SharedConst.System.DefaultLanguage)
                on lookup.Id equals fallback.LookupId into fallbackTranslations
             from fallback in fallbackTranslations.DefaultIfEmpty()
             select new LocalizedLookup
             {
                Lookup = lookup,
                Value = requested.Value ?? fallback.Value ?? lookup.Code,
                LanguageCode = requested.LanguageCode ?? fallback.LanguageCode
             };
   }

   private IOrderedQueryable<LocalizedLookup> ApplyOrdering(IQueryable<LocalizedLookup> query, LookupSortBy? sortedBy = null)
   {
      // Selectors already have one type's configuration. Management lists group by type first.
      if (sortedBy.HasValue)
      {
         return (sortedBy == LookupSortBy.Value ? query.OrderBy(x => x.Value) : query.OrderBy(x => x.Lookup.Code))
            .ThenBy(x => x.Lookup.Code).ThenBy(x => x.Lookup.Id);
      }
      var configured = from item in query
                       join definition in dbContext.LookupTypes.AsNoTracking()
                          on item.Lookup.Type equals definition.Type into definitions
                       from definition in definitions.DefaultIfEmpty()
                       select new LocalizedLookup
                       {
                          Lookup = item.Lookup,
                          Value = item.Value,
                          LanguageCode = item.LanguageCode,
                          SortByValue = definition.SortedBy == LookupSortBy.Value
                       };
      return configured.OrderBy(x => x.Lookup.Type)
         .ThenBy(x => x.SortByValue ? x.Value : x.Lookup.Code)
         .ThenBy(x => x.Lookup.Code).ThenBy(x => x.Lookup.Id);
   }

   private sealed class LocalizedLookup
   {
      public Lookup Lookup { get; init; } = null!;
      public string Value { get; init; } = string.Empty;
      public bool SortByValue { get; init; }
      public string? LanguageCode { get; init; }
   }

   private static string EscapeLike(string value) =>
      value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
