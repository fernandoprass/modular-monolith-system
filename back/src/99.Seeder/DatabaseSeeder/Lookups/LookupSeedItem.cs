using System.Text.Json;

namespace DatabaseSeeder.Lookups;

internal sealed record LookupSeedItem(
   string Code, 
   IReadOnlyDictionary<string, string> Translations,
   JsonDocument? Metadata = null);
