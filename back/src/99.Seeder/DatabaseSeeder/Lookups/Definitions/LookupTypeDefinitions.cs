using Shared.Domain;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace DatabaseSeeder.Lookups.Definitions;

internal static class LookupTypeDefinitions
{
   public static LookupType CreateCountry()
   {
      return LookupType.Create(
         type: SharedConst.Lookup.Country,
         parentType: null,
         allowTenantEdit: false,
         codeFormat: LookupCodeFormat.Text,
         codeMaxLength: 3,
         codePaddingWidth: null,
         padCodeWithZeros: false,
         codeGenerationMode: LookupCodeGenerationMode.Manual,
         metadataSchema: null,
         sortedBy: LookupSortBy.Code,
         showCode: false);
   }

   public static LookupType CreateCountrySubdivision()
   {
      return LookupType.Create(
         type: SharedConst.Lookup.CountrySubdivision,
         parentType: SharedConst.Lookup.Country,
         allowTenantEdit: false,
         codeFormat: LookupCodeFormat.Text,
         codeMaxLength: 2,
         codePaddingWidth: null,
         padCodeWithZeros: false,
         codeGenerationMode: LookupCodeGenerationMode.Manual,
         metadataSchema: null,
         sortedBy: LookupSortBy.Code,
         showCode: false);
   }

   // Keep parent definitions before their children.
   public static IReadOnlyList<LookupType> CreateAll() =>
      [CreateCountry(), CreateCountrySubdivision()];
}
