using Shared.Domain;

namespace DatabaseSeeder.Lookups.Definitions;

internal static class LookupDefinitions
{
   public static LookupSeedDefinition CreateCountry() => new(
      Type: SharedConst.Lookup.Country,
      ParentType: null,
      ParentCode: null,
      Items: CountryDefinitions.Items);

   public static LookupSeedDefinition CreateCountrySubdivisionUnitedStates() => new(
      Type: SharedConst.Lookup.CountrySubdivision,
      ParentType: SharedConst.Lookup.Country,
      ParentCode: LookupSeedConst.UnitedStates,
      Items: CountrySubdivisionDefinitions.CreateUnitedStates());

   public static LookupSeedDefinition CreateCountrySubdivisionBrazil() => new(
      Type: SharedConst.Lookup.CountrySubdivision,
      ParentType: SharedConst.Lookup.Country,
      ParentCode: LookupSeedConst.Brazil,
      Items: CountrySubdivisionDefinitions.CreateBrazil());

   // Seed parents before definitions that reference them.
   public static IReadOnlyList<LookupSeedDefinition> CreateAll() =>
      [CreateCountry(), CreateCountrySubdivisionUnitedStates(), CreateCountrySubdivisionBrazil()];
}
