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

namespace Shared.Infrastructure.QueryRepositories;

internal class LookupQueryRepository(SharedDbContext dbContext, IUserContext userContext, LookupTypeCatalog catalog) : ILookupQueryRepository
{
   private IQueryable<Lookup> OrganizationLookups()
   {
      var organizationId = userContext.OrganizationId;
      return dbContext.Lookups.AsNoTracking()
         .Where(x => x.OrganizationId == null || x.OrganizationId == organizationId);
   }

   private IQueryable<Lookup> AuthorizedLookups() =>
      userContext.IsSystemAdmin ? dbContext.Lookups.AsNoTracking() : OrganizationLookups();

   // Validating a selection always uses the caller's organization, even for system administrators.
   public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
      OrganizationLookups().AnyAsync(x => x.Id == id && x.IsActive, cancellationToken);

   public async Task<LookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var lookup = await AuthorizedLookups()
         .Include(x => x.Translations)
         .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

      return lookup?.ToLookupDto();
   }

   public async Task<List<LookupItemLiteDto>> GetByIdsAsync(string languageCode, bool includeInactive, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
   {
      if (ids.Count == 0)
         return [];

      var baseQuery = AuthorizedLookups()
         .Where(x => ids.Contains(x.Id) && (x.IsActive || includeInactive));

      return await Localize(baseQuery, languageCode)
         .Select(x => new LookupItemLiteDto(x.Lookup.Id, x.Value))
         .ToListAsync(cancellationToken);
   }

   public async Task<LookupParentDto?> GetParentAsync(Guid id, string? languageCode, CancellationToken cancellationToken = default)
   {
      var query = AuthorizedLookups().Where(x => x.Id == id);
      return await Localize(query, languageCode)
         .Select(x => new LookupParentDto(x.Lookup.Id, x.Lookup.Code, x.Value, x.Lookup.Type))
         .SingleOrDefaultAsync(cancellationToken);
   }

   public async Task<IReadOnlyList<LookupItemDto>> GetItemsAsync(LookupItemsRequest request,
      LookupSortBy sortedBy, CancellationToken cancellationToken = default)
   {
      var query = BuildScopedQuery(new LookupSearchRequest(Type: request.Type, ParentId: request.ParentId,
         OrganizationId: request.OrganizationId));

      var active = request.IncludeInactive ? query : query.Where(x => x.IsActive);

      var take = Math.Min(request.Take, SharedConst.Pagination.MaxPageSize);

      IQueryable<LocalizedLookup> page;
      if (sortedBy == LookupSortBy.Code && string.IsNullOrWhiteSpace(request.Search))
      {
         // Only this ordering can select the page without reading translations.
         var candidates = active.OrderBy(x => x.Code).ThenBy(x => x.Id).Take(take);
         page = Localize(candidates, request.LanguageCode);
      }
      else
      {
         var matches = Localize(active, request.LanguageCode);
         if (!string.IsNullOrWhiteSpace(request.Search))
         {
            var pattern = "%" + EscapeLike(request.Search.Trim()) + "%";
            matches = matches.Where(x => EF.Functions.ILike(x.Lookup.Code, pattern, "\\") ||
               EF.Functions.ILike(x.Value, pattern, "\\"));
         }
         page = ApplyOrdering(matches, sortedBy).Take(take);
      }

      var items = await page.Select(x => new LookupItemDto(x.Lookup.Id, x.Lookup.Code, x.Value, x.Lookup.IsActive))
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
      var items = await ApplyOrdering(localized)
         .Skip(checked((request.PageNumber - 1) * pageSize)).Take(pageSize)
         .Select(x => new LookupLiteDto(x.Lookup.Id, x.Lookup.Type, x.Lookup.Code, x.Value, x.LanguageCode,
                                        x.Lookup.IsActive, x.Lookup.ParentId, x.Lookup.OrganizationId, x.Lookup.Revision))
         .ToListAsync(cancellationToken);
      return new(items, request.PageNumber, pageSize, count, (int)Math.Ceiling(count / (double)pageSize));
   }

   private IQueryable<Lookup> BuildScopedQuery(LookupSearchRequest request)
   {
      var query = AuthorizedLookups();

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
      var translations = dbContext.LookupTranslations.AsNoTracking()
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

   private IOrderedQueryable<LocalizedLookup> ApplyOrdering(IQueryable<LocalizedLookup> query, LookupSortBy? sortedBy = null)
   {
      // Selectors already have one type's configuration. Management lists group by type first.
      if (sortedBy.HasValue)
      {
         return (sortedBy == LookupSortBy.Value ? query.OrderBy(x => x.Value) : query.OrderBy(x => x.Lookup.Code))
            .ThenBy(x => x.Lookup.Code).ThenBy(x => x.Lookup.Id);
      }
      var byValue = catalog.All.Where(x => x.SortedBy == LookupSortBy.Value).Select(x => x.Type).ToArray();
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
