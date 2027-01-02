using Shared.Domain.Enums;
using Shared.Domain.ValueObjects;
using System.Collections.Frozen;

namespace Shared.Domain.Catalogs;

internal sealed class LookupTypeCatalog
{
   private readonly FrozenDictionary<string, LookupTypeDefinition> _byType;
   private const bool _allowTenantEdit = true;
   private const bool _dontAllowTenantEdit = false;


   public static LookupTypeCatalog Default { get; } = new([
   new(SharedConst.Lookup.Country, null, _dontAllowTenantEdit, LookupCodeFormat.Text, 3),
      new(SharedConst.Lookup.CountrySubdivision, SharedConst.Lookup.Country, _allowTenantEdit, LookupCodeFormat.Text, 2)
]);
   public IReadOnlyList<LookupTypeDefinition> All { get; }

   internal LookupTypeCatalog(IEnumerable<LookupTypeDefinition> definitions)
   {
      var entries = definitions.OrderBy(x => x.Type, StringComparer.Ordinal).ToArray();
      All = Array.AsReadOnly(entries);
      _byType = entries.ToDictionary(x => x.Type, StringComparer.Ordinal).ToFrozenDictionary(StringComparer.Ordinal);

      foreach (var entry in entries)
      {
         if (string.IsNullOrWhiteSpace(entry.Type) || entry.Type != entry.Type.Trim().ToLowerInvariant() ||
             entry.Type.Length > SharedConst.Lookup.TypeMaxLength ||
             entry.CodeMaxLength is <= 0 or > SharedConst.Lookup.CodeMaxLength ||
             entry.CodePaddingWidth is <= 0 || entry.CodePaddingWidth > entry.CodeMaxLength ||
             !Enum.IsDefined(entry.CodeFormat) || !Enum.IsDefined(entry.CodeGenerationMode) || !Enum.IsDefined(entry.SortedBy) ||
             (entry.PadCodeWithZeros && (entry.CodeFormat != LookupCodeFormat.Numeric || entry.CodePaddingWidth == null)))
            throw new InvalidOperationException($"Invalid lookup settings for '{entry.Type}'.");

         var visited = new HashSet<string> { entry.Type };
         var parent = entry.ParentType;
         while (parent != null)
         {
            if (!visited.Add(parent) || !_byType.TryGetValue(parent, out var ancestor))
               throw new InvalidOperationException($"Invalid lookup hierarchy for '{entry.Type}' at '{parent}'.");
            parent = ancestor.ParentType;
         }
      }
   }

   public LookupTypeDefinition? Find(string? type) =>
      type == null ? null : _byType.GetValueOrDefault(type.Trim().ToLowerInvariant());
}
