namespace DatabaseSeeder.Lookups;

internal sealed record LookupSeedDefinition(
   string Type,
   string? ParentType,
   string? ParentCode,
   IReadOnlyList<LookupSeedItem> Items);
