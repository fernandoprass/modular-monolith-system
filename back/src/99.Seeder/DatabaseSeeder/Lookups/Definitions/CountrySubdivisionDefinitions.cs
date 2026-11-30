using Shared.Domain;

namespace DatabaseSeeder.Lookups.Definitions;

internal static class CountrySubdivisionDefinitions
{
   // The 50 US states only. District of Columbia and territories are not states.
   // Postal names/codes: https://pe.usps.com/TEXT/pub28/28apb.htm
   // Portuguese and Spanish names: Unicode CLDR (pt and es subdivisions).
   // https://github.com/unicode-org/cldr/tree/951424004be6546803d531ee4a81d879d2aaaf5d/common/subdivisions
   // Unicode data license: https://www.unicode.org/license.txt
   // Omit CLDR's disambiguation marker from the Portuguese name for Washington.
   public static IReadOnlyList<LookupSeedItem> CreateUnitedStates() => Array.AsReadOnly<LookupSeedItem>(
   [
      new("AL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Alabama",
         [LanguageOptions.PortugueseBrazil] = "Alabama",
         [LanguageOptions.Spanish] = "Alabama"
      }),
      new("AK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Alaska",
         [LanguageOptions.PortugueseBrazil] = "Alasca",
         [LanguageOptions.Spanish] = "Alaska"
      }),
      new("AZ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Arizona",
         [LanguageOptions.PortugueseBrazil] = "Arizona",
         [LanguageOptions.Spanish] = "Arizona"
      }),
      new("AR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Arkansas",
         [LanguageOptions.PortugueseBrazil] = "Arkansas",
         [LanguageOptions.Spanish] = "Arkansas"
      }),
      new("CA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "California",
         [LanguageOptions.PortugueseBrazil] = "Califórnia",
         [LanguageOptions.Spanish] = "California"
      }),
      new("CO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Colorado",
         [LanguageOptions.PortugueseBrazil] = "Colorado",
         [LanguageOptions.Spanish] = "Colorado"
      }),
      new("CT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Connecticut",
         [LanguageOptions.PortugueseBrazil] = "Connecticut",
         [LanguageOptions.Spanish] = "Connecticut"
      }),
      new("DE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Delaware",
         [LanguageOptions.PortugueseBrazil] = "Delaware",
         [LanguageOptions.Spanish] = "Delaware"
      }),
      new("FL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Florida",
         [LanguageOptions.PortugueseBrazil] = "Flórida",
         [LanguageOptions.Spanish] = "Florida"
      }),
      new("GA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Georgia",
         [LanguageOptions.PortugueseBrazil] = "Geórgia",
         [LanguageOptions.Spanish] = "Georgia"
      }),
      new("HI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Hawaii",
         [LanguageOptions.PortugueseBrazil] = "Havaí",
         [LanguageOptions.Spanish] = "Hawái"
      }),
      new("ID", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Idaho",
         [LanguageOptions.PortugueseBrazil] = "Idaho",
         [LanguageOptions.Spanish] = "Idaho"
      }),
      new("IL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Illinois",
         [LanguageOptions.PortugueseBrazil] = "Illinois",
         [LanguageOptions.Spanish] = "Illinois"
      }),
      new("IN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Indiana",
         [LanguageOptions.PortugueseBrazil] = "Indiana",
         [LanguageOptions.Spanish] = "Indiana"
      }),
      new("IA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Iowa",
         [LanguageOptions.PortugueseBrazil] = "Iowa",
         [LanguageOptions.Spanish] = "Iowa"
      }),
      new("KS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Kansas",
         [LanguageOptions.PortugueseBrazil] = "Kansas",
         [LanguageOptions.Spanish] = "Kansas"
      }),
      new("KY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Kentucky",
         [LanguageOptions.PortugueseBrazil] = "Kentucky",
         [LanguageOptions.Spanish] = "Kentucky"
      }),
      new("LA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Louisiana",
         [LanguageOptions.PortugueseBrazil] = "Luisiana",
         [LanguageOptions.Spanish] = "Luisiana"
      }),
      new("ME", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Maine",
         [LanguageOptions.PortugueseBrazil] = "Maine",
         [LanguageOptions.Spanish] = "Maine"
      }),
      new("MD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Maryland",
         [LanguageOptions.PortugueseBrazil] = "Maryland",
         [LanguageOptions.Spanish] = "Maryland"
      }),
      new("MA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Massachusetts",
         [LanguageOptions.PortugueseBrazil] = "Massachusetts",
         [LanguageOptions.Spanish] = "Massachusetts"
      }),
      new("MI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Michigan",
         [LanguageOptions.PortugueseBrazil] = "Michigan",
         [LanguageOptions.Spanish] = "Míchigan"
      }),
      new("MN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Minnesota",
         [LanguageOptions.PortugueseBrazil] = "Minnesota",
         [LanguageOptions.Spanish] = "Minnesota"
      }),
      new("MS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mississippi",
         [LanguageOptions.PortugueseBrazil] = "Mississippi",
         [LanguageOptions.Spanish] = "Misisipi"
      }),
      new("MO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Missouri",
         [LanguageOptions.PortugueseBrazil] = "Missouri",
         [LanguageOptions.Spanish] = "Misuri"
      }),
      new("MT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Montana",
         [LanguageOptions.PortugueseBrazil] = "Montana",
         [LanguageOptions.Spanish] = "Montana"
      }),
      new("NE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Nebraska",
         [LanguageOptions.PortugueseBrazil] = "Nebraska",
         [LanguageOptions.Spanish] = "Nebraska"
      }),
      new("NV", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Nevada",
         [LanguageOptions.PortugueseBrazil] = "Nevada",
         [LanguageOptions.Spanish] = "Nevada"
      }),
      new("NH", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "New Hampshire",
         [LanguageOptions.PortugueseBrazil] = "Nova Hampshire",
         [LanguageOptions.Spanish] = "Nuevo Hampshire"
      }),
      new("NJ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "New Jersey",
         [LanguageOptions.PortugueseBrazil] = "Nova Jérsia",
         [LanguageOptions.Spanish] = "Nueva Jersey"
      }),
      new("NM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "New Mexico",
         [LanguageOptions.PortugueseBrazil] = "Novo México",
         [LanguageOptions.Spanish] = "Nuevo México"
      }),
      new("NY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "New York",
         [LanguageOptions.PortugueseBrazil] = "Nova Iorque",
         [LanguageOptions.Spanish] = "Nueva York"
      }),
      new("NC", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "North Carolina",
         [LanguageOptions.PortugueseBrazil] = "Carolina do Norte",
         [LanguageOptions.Spanish] = "Carolina del Norte"
      }),
      new("ND", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "North Dakota",
         [LanguageOptions.PortugueseBrazil] = "Dakota do Norte",
         [LanguageOptions.Spanish] = "Dakota del Norte"
      }),
      new("OH", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Ohio",
         [LanguageOptions.PortugueseBrazil] = "Ohio",
         [LanguageOptions.Spanish] = "Ohio"
      }),
      new("OK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Oklahoma",
         [LanguageOptions.PortugueseBrazil] = "Oklahoma",
         [LanguageOptions.Spanish] = "Oklahoma"
      }),
      new("OR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Oregon",
         [LanguageOptions.PortugueseBrazil] = "Oregon",
         [LanguageOptions.Spanish] = "Oregón"
      }),
      new("PA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Pennsylvania",
         [LanguageOptions.PortugueseBrazil] = "Pensilvânia",
         [LanguageOptions.Spanish] = "Pensilvania"
      }),
      new("RI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Rhode Island",
         [LanguageOptions.PortugueseBrazil] = "Rhode Island",
         [LanguageOptions.Spanish] = "Rhode Island"
      }),
      new("SC", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "South Carolina",
         [LanguageOptions.PortugueseBrazil] = "Carolina do Sul",
         [LanguageOptions.Spanish] = "Carolina del Sur"
      }),
      new("SD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "South Dakota",
         [LanguageOptions.PortugueseBrazil] = "Dakota do Sul",
         [LanguageOptions.Spanish] = "Dakota del Sur"
      }),
      new("TN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Tennessee",
         [LanguageOptions.PortugueseBrazil] = "Tennessee",
         [LanguageOptions.Spanish] = "Tennessee"
      }),
      new("TX", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Texas",
         [LanguageOptions.PortugueseBrazil] = "Texas",
         [LanguageOptions.Spanish] = "Texas"
      }),
      new("UT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Utah",
         [LanguageOptions.PortugueseBrazil] = "Utah",
         [LanguageOptions.Spanish] = "Utah"
      }),
      new("VT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Vermont",
         [LanguageOptions.PortugueseBrazil] = "Vermont",
         [LanguageOptions.Spanish] = "Vermont"
      }),
      new("VA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Virginia",
         [LanguageOptions.PortugueseBrazil] = "Virgínia",
         [LanguageOptions.Spanish] = "Virginia"
      }),
      new("WA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Washington",
         [LanguageOptions.PortugueseBrazil] = "Washington",
         [LanguageOptions.Spanish] = "Washington"
      }),
      new("WV", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "West Virginia",
         [LanguageOptions.PortugueseBrazil] = "Virgínia Ocidental",
         [LanguageOptions.Spanish] = "Virginia Occidental"
      }),
      new("WI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Wisconsin",
         [LanguageOptions.PortugueseBrazil] = "Wisconsin",
         [LanguageOptions.Spanish] = "Wisconsin"
      }),
      new("WY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Wyoming",
         [LanguageOptions.PortugueseBrazil] = "Wyoming",
         [LanguageOptions.Spanish] = "Wyoming"
      }),
   ]);

   // Brazil's 26 states and Federal District. ISO 3166-2 suffixes are the state codes.
   // English, Portuguese and Spanish names: Unicode CLDR subdivisions.
   // https://github.com/unicode-org/cldr/tree/951424004be6546803d531ee4a81d879d2aaaf5d/common/subdivisions
   // Unicode data license: https://www.unicode.org/license.txt
   public static IReadOnlyList<LookupSeedItem> CreateBrazil() => Array.AsReadOnly<LookupSeedItem>(
   [
      new("AC", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Acre",
         [LanguageOptions.PortugueseBrazil] = "Acre",
         [LanguageOptions.Spanish] = "Estado de Acre"
      }),
      new("AL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Alagoas",
         [LanguageOptions.PortugueseBrazil] = "Alagoas",
         [LanguageOptions.Spanish] = "Alagoas"
      }),
      new("AM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Amazonas",
         [LanguageOptions.PortugueseBrazil] = "Amazonas",
         [LanguageOptions.Spanish] = "Estado de Amazonas"
      }),
      new("AP", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Amapá",
         [LanguageOptions.PortugueseBrazil] = "Amapá",
         [LanguageOptions.Spanish] = "Amapá"
      }),
      new("BA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bahia",
         [LanguageOptions.PortugueseBrazil] = "Bahia",
         [LanguageOptions.Spanish] = "Estado de Bahía"
      }),
      new("CE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Ceará",
         [LanguageOptions.PortugueseBrazil] = "Ceará",
         [LanguageOptions.Spanish] = "Ceará"
      }),
      new("DF", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Federal District",
         [LanguageOptions.PortugueseBrazil] = "Distrito Federal",
         [LanguageOptions.Spanish] = "Distrito Federal"
      }),
      new("ES", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Espírito Santo",
         [LanguageOptions.PortugueseBrazil] = "Espírito Santo",
         [LanguageOptions.Spanish] = "Estado de Espírito Santo"
      }),
      new("GO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Goiás",
         [LanguageOptions.PortugueseBrazil] = "Goiás",
         [LanguageOptions.Spanish] = "Estado de Goiás"
      }),
      new("MA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Maranhão",
         [LanguageOptions.PortugueseBrazil] = "Maranhão",
         [LanguageOptions.Spanish] = "Maranhão"
      }),
      new("MG", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Minas Gerais",
         [LanguageOptions.PortugueseBrazil] = "Minas Gerais",
         [LanguageOptions.Spanish] = "Estado de Minas Gerais"
      }),
      new("MS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mato Grosso do Sul",
         [LanguageOptions.PortugueseBrazil] = "Mato Grosso do Sul",
         [LanguageOptions.Spanish] = "Mato Grosso del Sur"
      }),
      new("MT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mato Grosso",
         [LanguageOptions.PortugueseBrazil] = "Mato Grosso",
         [LanguageOptions.Spanish] = "Mato Grosso"
      }),
      new("PA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Pará",
         [LanguageOptions.PortugueseBrazil] = "Pará",
         [LanguageOptions.Spanish] = "Pará"
      }),
      new("PB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Paraíba",
         [LanguageOptions.PortugueseBrazil] = "Paraíba",
         [LanguageOptions.Spanish] = "Paraíba"
      }),
      new("PE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Pernambuco",
         [LanguageOptions.PortugueseBrazil] = "Pernambuco",
         [LanguageOptions.Spanish] = "Pernambuco"
      }),
      new("PI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Piauí",
         [LanguageOptions.PortugueseBrazil] = "Piauí",
         [LanguageOptions.Spanish] = "Piauí"
      }),
      new("PR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Paraná",
         [LanguageOptions.PortugueseBrazil] = "Paraná",
         [LanguageOptions.Spanish] = "Paraná"
      }),
      new("RJ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Rio de Janeiro",
         [LanguageOptions.PortugueseBrazil] = "Rio de Janeiro",
         [LanguageOptions.Spanish] = "Estado de Río de Janeiro"
      }),
      new("RN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Rio Grande do Norte",
         [LanguageOptions.PortugueseBrazil] = "Rio Grande do Norte",
         [LanguageOptions.Spanish] = "Río Grande del Norte"
      }),
      new("RO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Rondônia",
         [LanguageOptions.PortugueseBrazil] = "Rondônia",
         [LanguageOptions.Spanish] = "Rondonia"
      }),
      new("RR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Roraima",
         [LanguageOptions.PortugueseBrazil] = "Roraima",
         [LanguageOptions.Spanish] = "Roraima"
      }),
      new("RS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Rio Grande do Sul",
         [LanguageOptions.PortugueseBrazil] = "Rio Grande do Sul",
         [LanguageOptions.Spanish] = "Río Grande del Sur"
      }),
      new("SC", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Santa Catarina",
         [LanguageOptions.PortugueseBrazil] = "Santa Catarina",
         [LanguageOptions.Spanish] = "Santa Catarina"
      }),
      new("SE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Sergipe",
         [LanguageOptions.PortugueseBrazil] = "Sergipe",
         [LanguageOptions.Spanish] = "Sergipe"
      }),
      new("SP", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "São Paulo",
         [LanguageOptions.PortugueseBrazil] = "São Paulo",
         [LanguageOptions.Spanish] = "São Paulo"
      }),
      new("TO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Tocantins",
         [LanguageOptions.PortugueseBrazil] = "Tocantins",
         [LanguageOptions.Spanish] = "Tocantins"
      }),
   ]);
}
