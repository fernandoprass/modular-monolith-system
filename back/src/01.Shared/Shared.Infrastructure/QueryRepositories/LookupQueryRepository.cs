using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;
using Shared.Domain;
using Shared.Domain.Catalogs;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Entities;
using Shared.Domain.Enums;
using Shared.Domain.Interfaces;
using Shared.Domain.Mappers;
using System.Linq.Expressions;

namespace Shared.Infrastructure.QueryRepositories;

internal class LookupQueryRepository(SharedDbContext dbContext, IUserContext userContext, LookupTypeCatalog catalog)
   : OrganizationScopedQueryRepository<Lookup>(dbContext, userContext), ILookupQueryRepository
{
   // Validating a selection always uses the caller's organization, even for system administrators.
   public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
      GetQueryForCurrentAndGlobalOrganization().AnyAsync(x => x.Id == id && x.IsActive, cancellationToken);

   public async Task<LookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var lookup = await GetQueryForAccessibleOrganizations()
         .Include(x => x.Translations)
         .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

      return lookup?.ToLookupDto();
   }

   public async Task<List<LookupItemLiteDto>> GetByIdsAsync(string languageCode, bool includeInactive, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
   {
      if (ids.Count == 0)
         return [];

      var baseQuery = GetQueryForAccessibleOrganizations()
         .Where(x => ids.Contains(x.Id) && (x.IsActive || includeInactive));

      return await ApplyOrdering(Localize(baseQuery, languageCode))
         .Select(x => new LookupItemLiteDto(x.Lookup.Id, x.Value))
         .ToListAsync(cancellationToken);
   }

   public async Task<LookupParentDto?> GetParentAsync(Guid id, string? languageCode, CancellationToken cancellationToken = default)
   {
      var query = GetQueryForAccessibleOrganizations().Where(x => x.Id == id);
      return await Localize(query, languageCode)
         .Select(x => new LookupParentDto(x.Lookup.Id, x.Lookup.Code, x.Value, x.Lookup.Type))
         .SingleOrDefaultAsync(cancellationToken);
   }

   public async Task<IReadOnlyList<LookupItemDto>> GetItemsAsync(LookupItemsRequest request,
      CancellationToken cancellationToken = default)
   {
      var query = BuildScopedQuery(new LookupSearchRequest(Type: request.Type, ParentId: request.ParentId,
         OrganizationId: request.OrganizationId));

      var active = request.IncludeInactive ? query : query.Where(x => x.IsActive);

      var take = Math.Min(request.Take, SharedConst.Pagination.MaxPageSize);

      var matches = Localize(active, request.LanguageCode);
      Expression<Func<LocalizedLookup, bool>>? startsWith = null;
      if (!string.IsNullOrWhiteSpace(request.Search))
      {
         var showCode = catalog.Find(request.Type)?.ShowCode == true;
         var prefix = EscapeLike(request.Search.Trim()) + "%";
         matches = matches.Where(Matches("%" + prefix, showCode));
         startsWith = Matches(prefix, showCode);
      }

      var items = await ApplyOrdering(matches, request.Type, startsWith)
         .Take(take)
         .Select(x => new LookupItemDto(x.Lookup.Id, x.Lookup.Code, x.Value, x.Lookup.IsActive))
         .ToListAsync(cancellationToken);

      // Preserve the saved selection, including inactive items, without widening tenant/type/parent scope.
      if (request.SelectedId.HasValue && items.All(x => x.Id != request.SelectedId.Value))
      {
         var selected = await Localize(query.Where(x => x.Id == request.SelectedId.Value), request.LanguageCode)
            .Select(x => new LookupItemDto(x.Lookup.Id, x.Lookup.Code, x.Value, x.Lookup.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
         if (selected != null) items.Add(selected);
      }
      return items;
   }

   public async Task<PagedResultDto<LookupLiteDto>> GetAsync(LookupSearchRequest request, CancellationToken cancellationToken = default)
   {
      var query = BuildScopedQuery(request);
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
         var pattern = "%" + EscapeLike(request.Value!.Trim()) + "%";
         localized = localized.Where(x => EF.Functions.ILike(x.Value, pattern, "\\"));
      }
      var pageSize = Math.Min(request.PageSize, SharedConst.Pagination.MaxPageSize);
      var count = filterByValue
         ? await localized.LongCountAsync(cancellationToken)
         : await query.LongCountAsync(cancellationToken);
      var items = await ApplyOrdering(localized, request.Type)
         .Skip(checked((request.PageNumber - 1) * pageSize)).Take(pageSize)
         .Select(x => new LookupLiteDto(x.Lookup.Id, x.Lookup.Type, x.Lookup.Code, x.Value, x.LanguageCode,
                                        x.Lookup.IsActive, x.Lookup.ParentId, x.Lookup.OrganizationId, x.Lookup.Revision))
         .ToListAsync(cancellationToken);
      return new(items, request.PageNumber, pageSize, count, (int)Math.Ceiling(count / (double)pageSize));
   }

   private IQueryable<Lookup> BuildScopedQuery(LookupSearchRequest request)
   {
      var query = GetQueryForAccessibleOrganizations();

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
      var translations = Context.Set<LookupTranslation>().AsNoTracking()
         .Where(t => t.IsActive)
         .OrderBy(t => t.LanguageCode == language ? 0 :
                       t.LanguageCode == SharedConst.System.DefaultLanguage ? 1 : 2)
         .ThenBy(t => t.LanguageCode);

      return from lookup in query
             select new LocalizedLookup
             {
                Lookup = lookup,
                // Scalar projections let PostgreSQL use the lookup_id index and skip unused fields.
                Value = translations.Where(t => t.LookupId == lookup.Id).Select(t => t.Value).FirstOrDefault() ?? lookup.Code,
                LanguageCode = translations.Where(t => t.LookupId == lookup.Id).Select(t => t.LanguageCode).FirstOrDefault()
             };
   }

   private static Expression<Func<LocalizedLookup, bool>> Matches(string pattern, bool showCode) =>
      x => EF.Functions.ILike(x.Value, pattern, "\\") ||
         (showCode && EF.Functions.ILike(x.Lookup.Code, pattern, "\\"));

   private IOrderedQueryable<LocalizedLookup> ApplyOrdering(IQueryable<LocalizedLookup> query,
      string? type = null, Expression<Func<LocalizedLookup, bool>>? startsWith = null)
   {
      if (!string.IsNullOrWhiteSpace(type))
      {
         var ordered = startsWith == null ? null : query.OrderByDescending(startsWith);
         if (catalog.Find(type)?.SortedBy == LookupSortBy.Value)
            ordered = ordered?.ThenBy(x => x.Value) ?? query.OrderBy(x => x.Value);

         return (ordered?.ThenBy(x => x.Lookup.Code) ?? query.OrderBy(x => x.Lookup.Code))
            .ThenBy(x => x.Lookup.Id);
      }

      var byValue = catalog.All.Where(x => x.SortedBy == LookupSortBy.Value).Select(x => x.Type).ToArray();
      if (byValue.Length == 0)
         return query.OrderBy(x => x.Lookup.Type).ThenBy(x => x.Lookup.Code).ThenBy(x => x.Lookup.Id);

      return query.OrderBy(x => x.Lookup.Type)
         .ThenBy(x => byValue.Contains(x.Lookup.Type) ? x.Value : x.Lookup.Code)
         .ThenBy(x => x.Lookup.Code).ThenBy(x => x.Lookup.Id);
   }

   private sealed class LocalizedLookup
   {
      public Lookup Lookup { get; init; } = null!;
      public string Value { get; init; } = string.Empty;
      public string? LanguageCode { get; init; }
   }

   private static string EscapeLike(string value) =>
      value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
