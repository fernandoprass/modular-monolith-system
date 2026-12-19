using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.Entities;
using Shared.Infrastructure;

namespace DatabaseSeeder.Lookups;

internal class SeederLookupItems(SharedDbContext dbContext)
{
   public async Task<IReadOnlyDictionary<string, Lookup>> SeedAsync(
      string type, Guid? parentId, IReadOnlyList<LookupSeedItem> items,
      CancellationToken cancellationToken = default)
   {
      var definition = await dbContext.LookupTypes.AsNoTracking()
         .SingleOrDefaultAsync(x => x.Type == type, cancellationToken);

      var existing = await dbContext.Lookups.Include(x => x.Translations)
         .Where(x => x.Type == type && x.OrganizationId == null && x.ParentId == parentId)
         .ToListAsync(cancellationToken);

      var byCode = existing.ToDictionary(x => x.Code, StringComparer.Ordinal);

      foreach (var item in items)
      {
         cancellationToken.ThrowIfCancellationRequested();

         var code = definition == null ? item.Code.Trim() : LookupCodeFormatter.Format(
            item.Code, definition.CodeFormat, definition.PadCodeWithZeros, definition.CodePaddingWidth);

         var seedTranslations = item.Translations.Select(t => new LookupTranslationRequest(
            LanguageOptions.Normalize(t.Key), code, t.Value, Description: null, IsActive: true)).ToList();

         if (!byCode.TryGetValue(item.Code, out var lookup) && !byCode.TryGetValue(code, out lookup))
         {
            lookup = Lookup.Create(new LookupCreateRequest(type, parentId, OrganizationId: null, IsActive: true,
               seedTranslations, item.Metadata));
            await dbContext.Lookups.AddAsync(lookup, cancellationToken);
            byCode.Add(code, lookup);
         }
         else
         {
            var existingLanguages = lookup.Translations.Select(t => t.LanguageCode)
               .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missingTranslations = seedTranslations.Where(t => !existingLanguages.Contains(t.LanguageCode)).ToList();
            var metadata = lookup.Metadata ?? item.Metadata;
            if (missingTranslations.Count == 0 && metadata == lookup.Metadata) continue;

            // Update expects the complete translation list. Preserve all existing languages.
            var translations = lookup.Translations.Select(t => new LookupTranslationRequest(
               t.LanguageCode, t.Code, t.Value, t.Description, t.IsActive)).ToList();
            translations.AddRange(missingTranslations);
            lookup.Update(new(parentId, lookup.IsActive, translations, metadata, UpdateMetadata: true));
            dbContext.Entry(lookup).State = EntityState.Modified;
         }
      }

      return byCode;
   }
}
