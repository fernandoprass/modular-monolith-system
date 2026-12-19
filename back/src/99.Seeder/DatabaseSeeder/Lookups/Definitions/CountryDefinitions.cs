using Shared.Domain;

namespace DatabaseSeeder.Lookups.Definitions;

// ISO 3166-1 alpha-3 codes and existing English names:
// https://github.com/pycountry/pycountry/blob/4c6a69927a25326a69bf753671fb571bb437cd7d/src/pycountry/databases/iso3166-1.json
// Portuguese (Brazil) and Spanish names: Unicode CLDR (pt and es locales).
// https://github.com/unicode-org/cldr-json/tree/7d2b9cb11cec08f4d333ad73209deb3df0711c3b/cldr-json/cldr-localenames-full/main
// Unicode data license: https://www.unicode.org/license.txt
internal static class CountryDefinitions
{
   public static readonly IReadOnlyList<LookupSeedItem> Items = Array.AsReadOnly<LookupSeedItem>(
   [
      new("ABW", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Aruba",
         [LanguageOptions.PortugueseBrazil] = "Aruba",
         [LanguageOptions.Spanish] = "Aruba"
      }),
      new("AFG", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Afghanistan",
         [LanguageOptions.PortugueseBrazil] = "Afeganistão",
         [LanguageOptions.Spanish] = "Afganistán"
      }),
      new("AGO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Angola",
         [LanguageOptions.PortugueseBrazil] = "Angola",
         [LanguageOptions.Spanish] = "Angola"
      }),
      new("AIA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Anguilla",
         [LanguageOptions.PortugueseBrazil] = "Anguila",
         [LanguageOptions.Spanish] = "Anguila"
      }),
      new("ALA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Åland Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Aland",
         [LanguageOptions.Spanish] = "Islas Aland"
      }),
      new("ALB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Albania",
         [LanguageOptions.PortugueseBrazil] = "Albânia",
         [LanguageOptions.Spanish] = "Albania"
      }),
      new("AND", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Andorra",
         [LanguageOptions.PortugueseBrazil] = "Andorra",
         [LanguageOptions.Spanish] = "Andorra"
      }),
      new("ARE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "United Arab Emirates",
         [LanguageOptions.PortugueseBrazil] = "Emirados Árabes Unidos",
         [LanguageOptions.Spanish] = "Emiratos Árabes Unidos"
      }),
      new("ARG", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Argentina",
         [LanguageOptions.PortugueseBrazil] = "Argentina",
         [LanguageOptions.Spanish] = "Argentina"
      }),
      new("ARM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Armenia",
         [LanguageOptions.PortugueseBrazil] = "Armênia",
         [LanguageOptions.Spanish] = "Armenia"
      }),
      new("ASM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "American Samoa",
         [LanguageOptions.PortugueseBrazil] = "Samoa Americana",
         [LanguageOptions.Spanish] = "Samoa Americana"
      }),
      new("ATA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Antarctica",
         [LanguageOptions.PortugueseBrazil] = "Antártida",
         [LanguageOptions.Spanish] = "Antártida"
      }),
      new("ATF", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "French Southern Territories",
         [LanguageOptions.PortugueseBrazil] = "Territórios Franceses do Sul",
         [LanguageOptions.Spanish] = "Territorios Australes Franceses"
      }),
      new("ATG", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Antigua and Barbuda",
         [LanguageOptions.PortugueseBrazil] = "Antígua e Barbuda",
         [LanguageOptions.Spanish] = "Antigua y Barbuda"
      }),
      new("AUS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Australia",
         [LanguageOptions.PortugueseBrazil] = "Austrália",
         [LanguageOptions.Spanish] = "Australia"
      }),
      new("AUT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Austria",
         [LanguageOptions.PortugueseBrazil] = "Áustria",
         [LanguageOptions.Spanish] = "Austria"
      }),
      new("AZE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Azerbaijan",
         [LanguageOptions.PortugueseBrazil] = "Azerbaijão",
         [LanguageOptions.Spanish] = "Azerbaiyán"
      }),
      new("BDI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Burundi",
         [LanguageOptions.PortugueseBrazil] = "Burundi",
         [LanguageOptions.Spanish] = "Burundi"
      }),
      new("BEL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Belgium",
         [LanguageOptions.PortugueseBrazil] = "Bélgica",
         [LanguageOptions.Spanish] = "Bélgica"
      }),
      new("BEN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Benin",
         [LanguageOptions.PortugueseBrazil] = "Benin",
         [LanguageOptions.Spanish] = "Benín"
      }),
      new("BES", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bonaire, Sint Eustatius and Saba",
         [LanguageOptions.PortugueseBrazil] = "Países Baixos Caribenhos",
         [LanguageOptions.Spanish] = "Caribe neerlandés"
      }),
      new("BFA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Burkina Faso",
         [LanguageOptions.PortugueseBrazil] = "Burquina Faso",
         [LanguageOptions.Spanish] = "Burkina Faso"
      }),
      new("BGD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bangladesh",
         [LanguageOptions.PortugueseBrazil] = "Bangladesh",
         [LanguageOptions.Spanish] = "Bangladés"
      }),
      new("BGR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bulgaria",
         [LanguageOptions.PortugueseBrazil] = "Bulgária",
         [LanguageOptions.Spanish] = "Bulgaria"
      }),
      new("BHR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bahrain",
         [LanguageOptions.PortugueseBrazil] = "Barein",
         [LanguageOptions.Spanish] = "Baréin"
      }),
      new("BHS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bahamas",
         [LanguageOptions.PortugueseBrazil] = "Bahamas",
         [LanguageOptions.Spanish] = "Bahamas"
      }),
      new("BIH", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bosnia and Herzegovina",
         [LanguageOptions.PortugueseBrazil] = "Bósnia e Herzegovina",
         [LanguageOptions.Spanish] = "Bosnia y Herzegovina"
      }),
      new("BLM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Saint Barthélemy",
         [LanguageOptions.PortugueseBrazil] = "São Bartolomeu",
         [LanguageOptions.Spanish] = "San Bartolomé"
      }),
      new("BLR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Belarus",
         [LanguageOptions.PortugueseBrazil] = "Bielorrússia",
         [LanguageOptions.Spanish] = "Bielorrusia"
      }),
      new("BLZ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Belize",
         [LanguageOptions.PortugueseBrazil] = "Belize",
         [LanguageOptions.Spanish] = "Belice"
      }),
      new("BMU", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bermuda",
         [LanguageOptions.PortugueseBrazil] = "Bermudas",
         [LanguageOptions.Spanish] = "Bermudas"
      }),
      new("BOL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bolivia, Plurinational State of",
         [LanguageOptions.PortugueseBrazil] = "Bolívia",
         [LanguageOptions.Spanish] = "Bolivia"
      }),
      new("BRA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Brazil",
         [LanguageOptions.PortugueseBrazil] = "Brasil",
         [LanguageOptions.Spanish] = "Brasil"
      }),
      new("BRB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Barbados",
         [LanguageOptions.PortugueseBrazil] = "Barbados",
         [LanguageOptions.Spanish] = "Barbados"
      }),
      new("BRN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Brunei Darussalam",
         [LanguageOptions.PortugueseBrazil] = "Brunei",
         [LanguageOptions.Spanish] = "Brunéi"
      }),
      new("BTN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bhutan",
         [LanguageOptions.PortugueseBrazil] = "Butão",
         [LanguageOptions.Spanish] = "Bután"
      }),
      new("BVT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Bouvet Island",
         [LanguageOptions.PortugueseBrazil] = "Ilha Bouvet",
         [LanguageOptions.Spanish] = "Isla Bouvet"
      }),
      new("BWA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Botswana",
         [LanguageOptions.PortugueseBrazil] = "Botsuana",
         [LanguageOptions.Spanish] = "Botsuana"
      }),
      new("CAF", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Central African Republic",
         [LanguageOptions.PortugueseBrazil] = "República Centro-Africana",
         [LanguageOptions.Spanish] = "República Centroafricana"
      }),
      new("CAN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Canada",
         [LanguageOptions.PortugueseBrazil] = "Canadá",
         [LanguageOptions.Spanish] = "Canadá"
      }),
      new("CCK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Cocos (Keeling) Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Cocos (Keeling)",
         [LanguageOptions.Spanish] = "Islas Cocos"
      }),
      new("CHE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Switzerland",
         [LanguageOptions.PortugueseBrazil] = "Suíça",
         [LanguageOptions.Spanish] = "Suiza"
      }),
      new("CHL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Chile",
         [LanguageOptions.PortugueseBrazil] = "Chile",
         [LanguageOptions.Spanish] = "Chile"
      }),
      new("CHN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "China",
         [LanguageOptions.PortugueseBrazil] = "China",
         [LanguageOptions.Spanish] = "China"
      }),
      new("CIV", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Côte d'Ivoire",
         [LanguageOptions.PortugueseBrazil] = "Costa do Marfim",
         [LanguageOptions.Spanish] = "Côte d’Ivoire"
      }),
      new("CMR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Cameroon",
         [LanguageOptions.PortugueseBrazil] = "Camarões",
         [LanguageOptions.Spanish] = "Camerún"
      }),
      new("COD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Congo, The Democratic Republic of the",
         [LanguageOptions.PortugueseBrazil] = "Congo - Kinshasa",
         [LanguageOptions.Spanish] = "República Democrática del Congo"
      }),
      new("COG", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Congo",
         [LanguageOptions.PortugueseBrazil] = "República do Congo",
         [LanguageOptions.Spanish] = "Congo"
      }),
      new("COK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Cook Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Cook",
         [LanguageOptions.Spanish] = "Islas Cook"
      }),
      new("COL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Colombia",
         [LanguageOptions.PortugueseBrazil] = "Colômbia",
         [LanguageOptions.Spanish] = "Colombia"
      }),
      new("COM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Comoros",
         [LanguageOptions.PortugueseBrazil] = "Comores",
         [LanguageOptions.Spanish] = "Comoras"
      }),
      new("CPV", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Cabo Verde",
         [LanguageOptions.PortugueseBrazil] = "Cabo Verde",
         [LanguageOptions.Spanish] = "Cabo Verde"
      }),
      new("CRI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Costa Rica",
         [LanguageOptions.PortugueseBrazil] = "Costa Rica",
         [LanguageOptions.Spanish] = "Costa Rica"
      }),
      new("CUB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Cuba",
         [LanguageOptions.PortugueseBrazil] = "Cuba",
         [LanguageOptions.Spanish] = "Cuba"
      }),
      new("CUW", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Curaçao",
         [LanguageOptions.PortugueseBrazil] = "Curaçao",
         [LanguageOptions.Spanish] = "Curazao"
      }),
      new("CXR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Christmas Island",
         [LanguageOptions.PortugueseBrazil] = "Ilha Christmas",
         [LanguageOptions.Spanish] = "Isla de Navidad"
      }),
      new("CYM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Cayman Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Cayman",
         [LanguageOptions.Spanish] = "Islas Caimán"
      }),
      new("CYP", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Cyprus",
         [LanguageOptions.PortugueseBrazil] = "Chipre",
         [LanguageOptions.Spanish] = "Chipre"
      }),
      new("CZE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Czechia",
         [LanguageOptions.PortugueseBrazil] = "Tchéquia",
         [LanguageOptions.Spanish] = "Chequia"
      }),
      new("DEU", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Germany",
         [LanguageOptions.PortugueseBrazil] = "Alemanha",
         [LanguageOptions.Spanish] = "Alemania"
      }),
      new("DJI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Djibouti",
         [LanguageOptions.PortugueseBrazil] = "Djibuti",
         [LanguageOptions.Spanish] = "Yibuti"
      }),
      new("DMA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Dominica",
         [LanguageOptions.PortugueseBrazil] = "Dominica",
         [LanguageOptions.Spanish] = "Dominica"
      }),
      new("DNK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Denmark",
         [LanguageOptions.PortugueseBrazil] = "Dinamarca",
         [LanguageOptions.Spanish] = "Dinamarca"
      }),
      new("DOM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Dominican Republic",
         [LanguageOptions.PortugueseBrazil] = "República Dominicana",
         [LanguageOptions.Spanish] = "República Dominicana"
      }),
      new("DZA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Algeria",
         [LanguageOptions.PortugueseBrazil] = "Argélia",
         [LanguageOptions.Spanish] = "Argelia"
      }),
      new("ECU", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Ecuador",
         [LanguageOptions.PortugueseBrazil] = "Equador",
         [LanguageOptions.Spanish] = "Ecuador"
      }),
      new("EGY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Egypt",
         [LanguageOptions.PortugueseBrazil] = "Egito",
         [LanguageOptions.Spanish] = "Egipto"
      }),
      new("ERI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Eritrea",
         [LanguageOptions.PortugueseBrazil] = "Eritreia",
         [LanguageOptions.Spanish] = "Eritrea"
      }),
      new("ESH", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Western Sahara",
         [LanguageOptions.PortugueseBrazil] = "Saara Ocidental",
         [LanguageOptions.Spanish] = "Sáhara Occidental"
      }),
      new("ESP", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Spain",
         [LanguageOptions.PortugueseBrazil] = "Espanha",
         [LanguageOptions.Spanish] = "España"
      }),
      new("EST", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Estonia",
         [LanguageOptions.PortugueseBrazil] = "Estônia",
         [LanguageOptions.Spanish] = "Estonia"
      }),
      new("ETH", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Ethiopia",
         [LanguageOptions.PortugueseBrazil] = "Etiópia",
         [LanguageOptions.Spanish] = "Etiopía"
      }),
      new("FIN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Finland",
         [LanguageOptions.PortugueseBrazil] = "Finlândia",
         [LanguageOptions.Spanish] = "Finlandia"
      }),
      new("FJI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Fiji",
         [LanguageOptions.PortugueseBrazil] = "Fiji",
         [LanguageOptions.Spanish] = "Fiyi"
      }),
      new("FLK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Falkland Islands (Malvinas)",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Malvinas",
         [LanguageOptions.Spanish] = "Islas Malvinas"
      }),
      new("FRA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "France",
         [LanguageOptions.PortugueseBrazil] = "França",
         [LanguageOptions.Spanish] = "Francia"
      }),
      new("FRO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Faroe Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Faroé",
         [LanguageOptions.Spanish] = "Islas Feroe"
      }),
      new("FSM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Micronesia, Federated States of",
         [LanguageOptions.PortugueseBrazil] = "Micronésia",
         [LanguageOptions.Spanish] = "Micronesia"
      }),
      new("GAB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Gabon",
         [LanguageOptions.PortugueseBrazil] = "Gabão",
         [LanguageOptions.Spanish] = "Gabón"
      }),
      new("GBR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "United Kingdom",
         [LanguageOptions.PortugueseBrazil] = "Reino Unido",
         [LanguageOptions.Spanish] = "Reino Unido"
      }),
      new("GEO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Georgia",
         [LanguageOptions.PortugueseBrazil] = "Geórgia",
         [LanguageOptions.Spanish] = "Georgia"
      }),
      new("GGY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Guernsey",
         [LanguageOptions.PortugueseBrazil] = "Guernsey",
         [LanguageOptions.Spanish] = "Guernesey"
      }),
      new("GHA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Ghana",
         [LanguageOptions.PortugueseBrazil] = "Gana",
         [LanguageOptions.Spanish] = "Ghana"
      }),
      new("GIB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Gibraltar",
         [LanguageOptions.PortugueseBrazil] = "Gibraltar",
         [LanguageOptions.Spanish] = "Gibraltar"
      }),
      new("GIN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Guinea",
         [LanguageOptions.PortugueseBrazil] = "Guiné",
         [LanguageOptions.Spanish] = "Guinea"
      }),
      new("GLP", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Guadeloupe",
         [LanguageOptions.PortugueseBrazil] = "Guadalupe",
         [LanguageOptions.Spanish] = "Guadalupe"
      }),
      new("GMB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Gambia",
         [LanguageOptions.PortugueseBrazil] = "Gâmbia",
         [LanguageOptions.Spanish] = "Gambia"
      }),
      new("GNB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Guinea-Bissau",
         [LanguageOptions.PortugueseBrazil] = "Guiné-Bissau",
         [LanguageOptions.Spanish] = "Guinea-Bisáu"
      }),
      new("GNQ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Equatorial Guinea",
         [LanguageOptions.PortugueseBrazil] = "Guiné Equatorial",
         [LanguageOptions.Spanish] = "Guinea Ecuatorial"
      }),
      new("GRC", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Greece",
         [LanguageOptions.PortugueseBrazil] = "Grécia",
         [LanguageOptions.Spanish] = "Grecia"
      }),
      new("GRD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Grenada",
         [LanguageOptions.PortugueseBrazil] = "Granada",
         [LanguageOptions.Spanish] = "Granada"
      }),
      new("GRL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Greenland",
         [LanguageOptions.PortugueseBrazil] = "Groenlândia",
         [LanguageOptions.Spanish] = "Groenlandia"
      }),
      new("GTM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Guatemala",
         [LanguageOptions.PortugueseBrazil] = "Guatemala",
         [LanguageOptions.Spanish] = "Guatemala"
      }),
      new("GUF", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "French Guiana",
         [LanguageOptions.PortugueseBrazil] = "Guiana Francesa",
         [LanguageOptions.Spanish] = "Guayana Francesa"
      }),
      new("GUM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Guam",
         [LanguageOptions.PortugueseBrazil] = "Guam",
         [LanguageOptions.Spanish] = "Guam"
      }),
      new("GUY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Guyana",
         [LanguageOptions.PortugueseBrazil] = "Guiana",
         [LanguageOptions.Spanish] = "Guyana"
      }),
      new("HKG", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Hong Kong",
         [LanguageOptions.PortugueseBrazil] = "Hong Kong, RAE da China",
         [LanguageOptions.Spanish] = "RAE de Hong Kong (China)"
      }),
      new("HMD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Heard Island and McDonald Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Heard e McDonald",
         [LanguageOptions.Spanish] = "Islas Heard y McDonald"
      }),
      new("HND", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Honduras",
         [LanguageOptions.PortugueseBrazil] = "Honduras",
         [LanguageOptions.Spanish] = "Honduras"
      }),
      new("HRV", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Croatia",
         [LanguageOptions.PortugueseBrazil] = "Croácia",
         [LanguageOptions.Spanish] = "Croacia"
      }),
      new("HTI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Haiti",
         [LanguageOptions.PortugueseBrazil] = "Haiti",
         [LanguageOptions.Spanish] = "Haití"
      }),
      new("HUN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Hungary",
         [LanguageOptions.PortugueseBrazil] = "Hungria",
         [LanguageOptions.Spanish] = "Hungría"
      }),
      new("IDN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Indonesia",
         [LanguageOptions.PortugueseBrazil] = "Indonésia",
         [LanguageOptions.Spanish] = "Indonesia"
      }),
      new("IMN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Isle of Man",
         [LanguageOptions.PortugueseBrazil] = "Ilha de Man",
         [LanguageOptions.Spanish] = "Isla de Man"
      }),
      new("IND", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "India",
         [LanguageOptions.PortugueseBrazil] = "Índia",
         [LanguageOptions.Spanish] = "India"
      }),
      new("IOT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "British Indian Ocean Territory",
         [LanguageOptions.PortugueseBrazil] = "Território Britânico do Oceano Índico",
         [LanguageOptions.Spanish] = "Territorio Británico del Océano Índico"
      }),
      new("IRL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Ireland",
         [LanguageOptions.PortugueseBrazil] = "Irlanda",
         [LanguageOptions.Spanish] = "Irlanda"
      }),
      new("IRN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Iran, Islamic Republic of",
         [LanguageOptions.PortugueseBrazil] = "Irã",
         [LanguageOptions.Spanish] = "Irán"
      }),
      new("IRQ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Iraq",
         [LanguageOptions.PortugueseBrazil] = "Iraque",
         [LanguageOptions.Spanish] = "Irak"
      }),
      new("ISL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Iceland",
         [LanguageOptions.PortugueseBrazil] = "Islândia",
         [LanguageOptions.Spanish] = "Islandia"
      }),
      new("ISR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Israel",
         [LanguageOptions.PortugueseBrazil] = "Israel",
         [LanguageOptions.Spanish] = "Israel"
      }),
      new("ITA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Italy",
         [LanguageOptions.PortugueseBrazil] = "Itália",
         [LanguageOptions.Spanish] = "Italia"
      }),
      new("JAM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Jamaica",
         [LanguageOptions.PortugueseBrazil] = "Jamaica",
         [LanguageOptions.Spanish] = "Jamaica"
      }),
      new("JEY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Jersey",
         [LanguageOptions.PortugueseBrazil] = "Jersey",
         [LanguageOptions.Spanish] = "Jersey"
      }),
      new("JOR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Jordan",
         [LanguageOptions.PortugueseBrazil] = "Jordânia",
         [LanguageOptions.Spanish] = "Jordania"
      }),
      new("JPN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Japan",
         [LanguageOptions.PortugueseBrazil] = "Japão",
         [LanguageOptions.Spanish] = "Japón"
      }),
      new("KAZ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Kazakhstan",
         [LanguageOptions.PortugueseBrazil] = "Cazaquistão",
         [LanguageOptions.Spanish] = "Kazajistán"
      }),
      new("KEN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Kenya",
         [LanguageOptions.PortugueseBrazil] = "Quênia",
         [LanguageOptions.Spanish] = "Kenia"
      }),
      new("KGZ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Kyrgyzstan",
         [LanguageOptions.PortugueseBrazil] = "Quirguistão",
         [LanguageOptions.Spanish] = "Kirguistán"
      }),
      new("KHM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Cambodia",
         [LanguageOptions.PortugueseBrazil] = "Camboja",
         [LanguageOptions.Spanish] = "Camboya"
      }),
      new("KIR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Kiribati",
         [LanguageOptions.PortugueseBrazil] = "Quiribati",
         [LanguageOptions.Spanish] = "Kiribati"
      }),
      new("KNA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Saint Kitts and Nevis",
         [LanguageOptions.PortugueseBrazil] = "São Cristóvão e Névis",
         [LanguageOptions.Spanish] = "San Cristóbal y Nieves"
      }),
      new("KOR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Korea, Republic of",
         [LanguageOptions.PortugueseBrazil] = "Coreia do Sul",
         [LanguageOptions.Spanish] = "Corea del Sur"
      }),
      new("KWT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Kuwait",
         [LanguageOptions.PortugueseBrazil] = "Kuwait",
         [LanguageOptions.Spanish] = "Kuwait"
      }),
      new("LAO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Lao People's Democratic Republic",
         [LanguageOptions.PortugueseBrazil] = "Laos",
         [LanguageOptions.Spanish] = "Laos"
      }),
      new("LBN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Lebanon",
         [LanguageOptions.PortugueseBrazil] = "Líbano",
         [LanguageOptions.Spanish] = "Líbano"
      }),
      new("LBR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Liberia",
         [LanguageOptions.PortugueseBrazil] = "Libéria",
         [LanguageOptions.Spanish] = "Liberia"
      }),
      new("LBY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Libya",
         [LanguageOptions.PortugueseBrazil] = "Líbia",
         [LanguageOptions.Spanish] = "Libia"
      }),
      new("LCA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Saint Lucia",
         [LanguageOptions.PortugueseBrazil] = "Santa Lúcia",
         [LanguageOptions.Spanish] = "Santa Lucía"
      }),
      new("LIE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Liechtenstein",
         [LanguageOptions.PortugueseBrazil] = "Liechtenstein",
         [LanguageOptions.Spanish] = "Liechtenstein"
      }),
      new("LKA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Sri Lanka",
         [LanguageOptions.PortugueseBrazil] = "Sri Lanka",
         [LanguageOptions.Spanish] = "Sri Lanka"
      }),
      new("LSO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Lesotho",
         [LanguageOptions.PortugueseBrazil] = "Lesoto",
         [LanguageOptions.Spanish] = "Lesoto"
      }),
      new("LTU", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Lithuania",
         [LanguageOptions.PortugueseBrazil] = "Lituânia",
         [LanguageOptions.Spanish] = "Lituania"
      }),
      new("LUX", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Luxembourg",
         [LanguageOptions.PortugueseBrazil] = "Luxemburgo",
         [LanguageOptions.Spanish] = "Luxemburgo"
      }),
      new("LVA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Latvia",
         [LanguageOptions.PortugueseBrazil] = "Letônia",
         [LanguageOptions.Spanish] = "Letonia"
      }),
      new("MAC", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Macao",
         [LanguageOptions.PortugueseBrazil] = "Macau, RAE da China",
         [LanguageOptions.Spanish] = "RAE de Macao (China)"
      }),
      new("MAF", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Saint Martin (French part)",
         [LanguageOptions.PortugueseBrazil] = "São Martinho",
         [LanguageOptions.Spanish] = "San Martín"
      }),
      new("MAR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Morocco",
         [LanguageOptions.PortugueseBrazil] = "Marrocos",
         [LanguageOptions.Spanish] = "Marruecos"
      }),
      new("MCO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Monaco",
         [LanguageOptions.PortugueseBrazil] = "Mônaco",
         [LanguageOptions.Spanish] = "Mónaco"
      }),
      new("MDA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Moldova, Republic of",
         [LanguageOptions.PortugueseBrazil] = "Moldávia",
         [LanguageOptions.Spanish] = "Moldavia"
      }),
      new("MDG", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Madagascar",
         [LanguageOptions.PortugueseBrazil] = "Madagascar",
         [LanguageOptions.Spanish] = "Madagascar"
      }),
      new("MDV", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Maldives",
         [LanguageOptions.PortugueseBrazil] = "Maldivas",
         [LanguageOptions.Spanish] = "Maldivas"
      }),
      new("MEX", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mexico",
         [LanguageOptions.PortugueseBrazil] = "México",
         [LanguageOptions.Spanish] = "México"
      }),
      new("MHL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Marshall Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Marshall",
         [LanguageOptions.Spanish] = "Islas Marshall"
      }),
      new("MKD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "North Macedonia",
         [LanguageOptions.PortugueseBrazil] = "Macedônia do Norte",
         [LanguageOptions.Spanish] = "Macedonia del Norte"
      }),
      new("MLI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mali",
         [LanguageOptions.PortugueseBrazil] = "Mali",
         [LanguageOptions.Spanish] = "Mali"
      }),
      new("MLT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Malta",
         [LanguageOptions.PortugueseBrazil] = "Malta",
         [LanguageOptions.Spanish] = "Malta"
      }),
      new("MMR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Myanmar",
         [LanguageOptions.PortugueseBrazil] = "Mianmar (Birmânia)",
         [LanguageOptions.Spanish] = "Myanmar (Birmania)"
      }),
      new("MNE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Montenegro",
         [LanguageOptions.PortugueseBrazil] = "Montenegro",
         [LanguageOptions.Spanish] = "Montenegro"
      }),
      new("MNG", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mongolia",
         [LanguageOptions.PortugueseBrazil] = "Mongólia",
         [LanguageOptions.Spanish] = "Mongolia"
      }),
      new("MNP", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Northern Mariana Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Marianas do Norte",
         [LanguageOptions.Spanish] = "Islas Marianas del Norte"
      }),
      new("MOZ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mozambique",
         [LanguageOptions.PortugueseBrazil] = "Moçambique",
         [LanguageOptions.Spanish] = "Mozambique"
      }),
      new("MRT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mauritania",
         [LanguageOptions.PortugueseBrazil] = "Mauritânia",
         [LanguageOptions.Spanish] = "Mauritania"
      }),
      new("MSR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Montserrat",
         [LanguageOptions.PortugueseBrazil] = "Montserrat",
         [LanguageOptions.Spanish] = "Montserrat"
      }),
      new("MTQ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Martinique",
         [LanguageOptions.PortugueseBrazil] = "Martinica",
         [LanguageOptions.Spanish] = "Martinica"
      }),
      new("MUS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mauritius",
         [LanguageOptions.PortugueseBrazil] = "Maurício",
         [LanguageOptions.Spanish] = "Mauricio"
      }),
      new("MWI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Malawi",
         [LanguageOptions.PortugueseBrazil] = "Malaui",
         [LanguageOptions.Spanish] = "Malaui"
      }),
      new("MYS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Malaysia",
         [LanguageOptions.PortugueseBrazil] = "Malásia",
         [LanguageOptions.Spanish] = "Malasia"
      }),
      new("MYT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Mayotte",
         [LanguageOptions.PortugueseBrazil] = "Mayotte",
         [LanguageOptions.Spanish] = "Mayotte"
      }),
      new("NAM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Namibia",
         [LanguageOptions.PortugueseBrazil] = "Namíbia",
         [LanguageOptions.Spanish] = "Namibia"
      }),
      new("NCL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "New Caledonia",
         [LanguageOptions.PortugueseBrazil] = "Nova Caledônia",
         [LanguageOptions.Spanish] = "Nueva Caledonia"
      }),
      new("NER", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Niger",
         [LanguageOptions.PortugueseBrazil] = "Níger",
         [LanguageOptions.Spanish] = "Níger"
      }),
      new("NFK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Norfolk Island",
         [LanguageOptions.PortugueseBrazil] = "Ilha Norfolk",
         [LanguageOptions.Spanish] = "Isla Norfolk"
      }),
      new("NGA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Nigeria",
         [LanguageOptions.PortugueseBrazil] = "Nigéria",
         [LanguageOptions.Spanish] = "Nigeria"
      }),
      new("NIC", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Nicaragua",
         [LanguageOptions.PortugueseBrazil] = "Nicarágua",
         [LanguageOptions.Spanish] = "Nicaragua"
      }),
      new("NIU", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Niue",
         [LanguageOptions.PortugueseBrazil] = "Niue",
         [LanguageOptions.Spanish] = "Niue"
      }),
      new("NLD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Netherlands",
         [LanguageOptions.PortugueseBrazil] = "Países Baixos",
         [LanguageOptions.Spanish] = "Países Bajos"
      }),
      new("NOR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Norway",
         [LanguageOptions.PortugueseBrazil] = "Noruega",
         [LanguageOptions.Spanish] = "Noruega"
      }),
      new("NPL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Nepal",
         [LanguageOptions.PortugueseBrazil] = "Nepal",
         [LanguageOptions.Spanish] = "Nepal"
      }),
      new("NRU", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Nauru",
         [LanguageOptions.PortugueseBrazil] = "Nauru",
         [LanguageOptions.Spanish] = "Nauru"
      }),
      new("NZL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "New Zealand",
         [LanguageOptions.PortugueseBrazil] = "Nova Zelândia",
         [LanguageOptions.Spanish] = "Nueva Zelanda"
      }),
      new("OMN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Oman",
         [LanguageOptions.PortugueseBrazil] = "Omã",
         [LanguageOptions.Spanish] = "Omán"
      }),
      new("PAK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Pakistan",
         [LanguageOptions.PortugueseBrazil] = "Paquistão",
         [LanguageOptions.Spanish] = "Pakistán"
      }),
      new("PAN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Panama",
         [LanguageOptions.PortugueseBrazil] = "Panamá",
         [LanguageOptions.Spanish] = "Panamá"
      }),
      new("PCN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Pitcairn",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Pitcairn",
         [LanguageOptions.Spanish] = "Islas Pitcairn"
      }),
      new("PER", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Peru",
         [LanguageOptions.PortugueseBrazil] = "Peru",
         [LanguageOptions.Spanish] = "Perú"
      }),
      new("PHL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Philippines",
         [LanguageOptions.PortugueseBrazil] = "Filipinas",
         [LanguageOptions.Spanish] = "Filipinas"
      }),
      new("PLW", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Palau",
         [LanguageOptions.PortugueseBrazil] = "Palau",
         [LanguageOptions.Spanish] = "Palaos"
      }),
      new("PNG", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Papua New Guinea",
         [LanguageOptions.PortugueseBrazil] = "Papua-Nova Guiné",
         [LanguageOptions.Spanish] = "Papúa Nueva Guinea"
      }),
      new("POL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Poland",
         [LanguageOptions.PortugueseBrazil] = "Polônia",
         [LanguageOptions.Spanish] = "Polonia"
      }),
      new("PRI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Puerto Rico",
         [LanguageOptions.PortugueseBrazil] = "Porto Rico",
         [LanguageOptions.Spanish] = "Puerto Rico"
      }),
      new("PRK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Korea, Democratic People's Republic of",
         [LanguageOptions.PortugueseBrazil] = "Coreia do Norte",
         [LanguageOptions.Spanish] = "Corea del Norte"
      }),
      new("PRT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Portugal",
         [LanguageOptions.PortugueseBrazil] = "Portugal",
         [LanguageOptions.Spanish] = "Portugal"
      }),
      new("PRY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Paraguay",
         [LanguageOptions.PortugueseBrazil] = "Paraguai",
         [LanguageOptions.Spanish] = "Paraguay"
      }),
      new("PSE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Palestine, State of",
         [LanguageOptions.PortugueseBrazil] = "Territórios palestinos",
         [LanguageOptions.Spanish] = "Territorios Palestinos"
      }),
      new("PYF", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "French Polynesia",
         [LanguageOptions.PortugueseBrazil] = "Polinésia Francesa",
         [LanguageOptions.Spanish] = "Polinesia Francesa"
      }),
      new("QAT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Qatar",
         [LanguageOptions.PortugueseBrazil] = "Catar",
         [LanguageOptions.Spanish] = "Catar"
      }),
      new("REU", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Réunion",
         [LanguageOptions.PortugueseBrazil] = "Reunião",
         [LanguageOptions.Spanish] = "Reunión"
      }),
      new("ROU", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Romania",
         [LanguageOptions.PortugueseBrazil] = "Romênia",
         [LanguageOptions.Spanish] = "Rumanía"
      }),
      new("RUS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Russian Federation",
         [LanguageOptions.PortugueseBrazil] = "Rússia",
         [LanguageOptions.Spanish] = "Rusia"
      }),
      new("RWA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Rwanda",
         [LanguageOptions.PortugueseBrazil] = "Ruanda",
         [LanguageOptions.Spanish] = "Ruanda"
      }),
      new("SAU", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Saudi Arabia",
         [LanguageOptions.PortugueseBrazil] = "Arábia Saudita",
         [LanguageOptions.Spanish] = "Arabia Saudí"
      }),
      new("SDN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Sudan",
         [LanguageOptions.PortugueseBrazil] = "Sudão",
         [LanguageOptions.Spanish] = "Sudán"
      }),
      new("SEN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Senegal",
         [LanguageOptions.PortugueseBrazil] = "Senegal",
         [LanguageOptions.Spanish] = "Senegal"
      }),
      new("SGP", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Singapore",
         [LanguageOptions.PortugueseBrazil] = "Singapura",
         [LanguageOptions.Spanish] = "Singapur"
      }),
      new("SGS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "South Georgia and the South Sandwich Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Geórgia do Sul e Sandwich do Sul",
         [LanguageOptions.Spanish] = "Islas Georgia del Sur y Sandwich del Sur"
      }),
      new("SHN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Saint Helena, Ascension and Tristan da Cunha",
         [LanguageOptions.PortugueseBrazil] = "Santa Helena",
         [LanguageOptions.Spanish] = "Santa Elena"
      }),
      new("SJM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Svalbard and Jan Mayen",
         [LanguageOptions.PortugueseBrazil] = "Svalbard e Jan Mayen",
         [LanguageOptions.Spanish] = "Svalbard y Jan Mayen"
      }),
      new("SLB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Solomon Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Salomão",
         [LanguageOptions.Spanish] = "Islas Salomón"
      }),
      new("SLE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Sierra Leone",
         [LanguageOptions.PortugueseBrazil] = "Serra Leoa",
         [LanguageOptions.Spanish] = "Sierra Leona"
      }),
      new("SLV", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "El Salvador",
         [LanguageOptions.PortugueseBrazil] = "El Salvador",
         [LanguageOptions.Spanish] = "El Salvador"
      }),
      new("SMR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "San Marino",
         [LanguageOptions.PortugueseBrazil] = "San Marino",
         [LanguageOptions.Spanish] = "San Marino"
      }),
      new("SOM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Somalia",
         [LanguageOptions.PortugueseBrazil] = "Somália",
         [LanguageOptions.Spanish] = "Somalia"
      }),
      new("SPM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Saint Pierre and Miquelon",
         [LanguageOptions.PortugueseBrazil] = "São Pedro e Miquelão",
         [LanguageOptions.Spanish] = "San Pedro y Miquelón"
      }),
      new("SRB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Serbia",
         [LanguageOptions.PortugueseBrazil] = "Sérvia",
         [LanguageOptions.Spanish] = "Serbia"
      }),
      new("SSD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "South Sudan",
         [LanguageOptions.PortugueseBrazil] = "Sudão do Sul",
         [LanguageOptions.Spanish] = "Sudán del Sur"
      }),
      new("STP", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Sao Tome and Principe",
         [LanguageOptions.PortugueseBrazil] = "São Tomé e Príncipe",
         [LanguageOptions.Spanish] = "Santo Tomé y Príncipe"
      }),
      new("SUR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Suriname",
         [LanguageOptions.PortugueseBrazil] = "Suriname",
         [LanguageOptions.Spanish] = "Surinam"
      }),
      new("SVK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Slovakia",
         [LanguageOptions.PortugueseBrazil] = "Eslováquia",
         [LanguageOptions.Spanish] = "Eslovaquia"
      }),
      new("SVN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Slovenia",
         [LanguageOptions.PortugueseBrazil] = "Eslovênia",
         [LanguageOptions.Spanish] = "Eslovenia"
      }),
      new("SWE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Sweden",
         [LanguageOptions.PortugueseBrazil] = "Suécia",
         [LanguageOptions.Spanish] = "Suecia"
      }),
      new("SWZ", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Eswatini",
         [LanguageOptions.PortugueseBrazil] = "Essuatíni",
         [LanguageOptions.Spanish] = "Esuatini"
      }),
      new("SXM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Sint Maarten (Dutch part)",
         [LanguageOptions.PortugueseBrazil] = "Sint Maarten",
         [LanguageOptions.Spanish] = "Sint Maarten"
      }),
      new("SYC", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Seychelles",
         [LanguageOptions.PortugueseBrazil] = "Seicheles",
         [LanguageOptions.Spanish] = "Seychelles"
      }),
      new("SYR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Syrian Arab Republic",
         [LanguageOptions.PortugueseBrazil] = "Síria",
         [LanguageOptions.Spanish] = "Siria"
      }),
      new("TCA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Turks and Caicos Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Turcas e Caicos",
         [LanguageOptions.Spanish] = "Islas Turcas y Caicos"
      }),
      new("TCD", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Chad",
         [LanguageOptions.PortugueseBrazil] = "Chade",
         [LanguageOptions.Spanish] = "Chad"
      }),
      new("TGO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Togo",
         [LanguageOptions.PortugueseBrazil] = "Togo",
         [LanguageOptions.Spanish] = "Togo"
      }),
      new("THA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Thailand",
         [LanguageOptions.PortugueseBrazil] = "Tailândia",
         [LanguageOptions.Spanish] = "Tailandia"
      }),
      new("TJK", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Tajikistan",
         [LanguageOptions.PortugueseBrazil] = "Tadjiquistão",
         [LanguageOptions.Spanish] = "Tayikistán"
      }),
      new("TKL", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Tokelau",
         [LanguageOptions.PortugueseBrazil] = "Tokelau",
         [LanguageOptions.Spanish] = "Tokelau"
      }),
      new("TKM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Turkmenistan",
         [LanguageOptions.PortugueseBrazil] = "Turcomenistão",
         [LanguageOptions.Spanish] = "Turkmenistán"
      }),
      new("TLS", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Timor-Leste",
         [LanguageOptions.PortugueseBrazil] = "Timor-Leste",
         [LanguageOptions.Spanish] = "Timor-Leste"
      }),
      new("TON", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Tonga",
         [LanguageOptions.PortugueseBrazil] = "Tonga",
         [LanguageOptions.Spanish] = "Tonga"
      }),
      new("TTO", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Trinidad and Tobago",
         [LanguageOptions.PortugueseBrazil] = "Trinidad e Tobago",
         [LanguageOptions.Spanish] = "Trinidad y Tobago"
      }),
      new("TUN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Tunisia",
         [LanguageOptions.PortugueseBrazil] = "Tunísia",
         [LanguageOptions.Spanish] = "Túnez"
      }),
      new("TUR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Türkiye",
         [LanguageOptions.PortugueseBrazil] = "Turquia",
         [LanguageOptions.Spanish] = "Turquía"
      }),
      new("TUV", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Tuvalu",
         [LanguageOptions.PortugueseBrazil] = "Tuvalu",
         [LanguageOptions.Spanish] = "Tuvalu"
      }),
      new("TWN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Taiwan, Province of China",
         [LanguageOptions.PortugueseBrazil] = "Taiwan",
         [LanguageOptions.Spanish] = "Taiwán"
      }),
      new("TZA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Tanzania, United Republic of",
         [LanguageOptions.PortugueseBrazil] = "Tanzânia",
         [LanguageOptions.Spanish] = "Tanzania"
      }),
      new("UGA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Uganda",
         [LanguageOptions.PortugueseBrazil] = "Uganda",
         [LanguageOptions.Spanish] = "Uganda"
      }),
      new("UKR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Ukraine",
         [LanguageOptions.PortugueseBrazil] = "Ucrânia",
         [LanguageOptions.Spanish] = "Ucrania"
      }),
      new("UMI", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "United States Minor Outlying Islands",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Menores Distantes dos EUA",
         [LanguageOptions.Spanish] = "Islas menores alejadas de EE. UU."
      }),
      new("URY", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Uruguay",
         [LanguageOptions.PortugueseBrazil] = "Uruguai",
         [LanguageOptions.Spanish] = "Uruguay"
      }),
      new("USA", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "United States",
         [LanguageOptions.PortugueseBrazil] = "Estados Unidos",
         [LanguageOptions.Spanish] = "Estados Unidos"
      }),
      new("UZB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Uzbekistan",
         [LanguageOptions.PortugueseBrazil] = "Uzbequistão",
         [LanguageOptions.Spanish] = "Uzbekistán"
      }),
      new("VAT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Holy See (Vatican City State)",
         [LanguageOptions.PortugueseBrazil] = "Cidade do Vaticano",
         [LanguageOptions.Spanish] = "Ciudad del Vaticano"
      }),
      new("VCT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Saint Vincent and the Grenadines",
         [LanguageOptions.PortugueseBrazil] = "São Vicente e Granadinas",
         [LanguageOptions.Spanish] = "San Vicente y las Granadinas"
      }),
      new("VEN", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Venezuela, Bolivarian Republic of",
         [LanguageOptions.PortugueseBrazil] = "Venezuela",
         [LanguageOptions.Spanish] = "Venezuela"
      }),
      new("VGB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Virgin Islands, British",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Virgens Britânicas",
         [LanguageOptions.Spanish] = "Islas Vírgenes Británicas"
      }),
      new("VIR", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Virgin Islands, U.S.",
         [LanguageOptions.PortugueseBrazil] = "Ilhas Virgens Americanas",
         [LanguageOptions.Spanish] = "Islas Vírgenes de EE. UU."
      }),
      new("VNM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Viet Nam",
         [LanguageOptions.PortugueseBrazil] = "Vietnã",
         [LanguageOptions.Spanish] = "Vietnam"
      }),
      new("VUT", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Vanuatu",
         [LanguageOptions.PortugueseBrazil] = "Vanuatu",
         [LanguageOptions.Spanish] = "Vanuatu"
      }),
      new("WLF", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Wallis and Futuna",
         [LanguageOptions.PortugueseBrazil] = "Wallis e Futuna",
         [LanguageOptions.Spanish] = "Wallis y Futuna"
      }),
      new("WSM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Samoa",
         [LanguageOptions.PortugueseBrazil] = "Samoa",
         [LanguageOptions.Spanish] = "Samoa"
      }),
      new("YEM", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Yemen",
         [LanguageOptions.PortugueseBrazil] = "Iêmen",
         [LanguageOptions.Spanish] = "Yemen"
      }),
      new("ZAF", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "South Africa",
         [LanguageOptions.PortugueseBrazil] = "África do Sul",
         [LanguageOptions.Spanish] = "Sudáfrica"
      }),
      new("ZMB", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Zambia",
         [LanguageOptions.PortugueseBrazil] = "Zâmbia",
         [LanguageOptions.Spanish] = "Zambia"
      }),
      new("ZWE", new Dictionary<string, string>
      {
         [LanguageOptions.English] = "Zimbabwe",
         [LanguageOptions.PortugueseBrazil] = "Zimbábue",
         [LanguageOptions.Spanish] = "Zimbabue"
      }),
   ]);
}
