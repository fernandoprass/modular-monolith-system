namespace Contacts.Domain.Enums;

public enum DocumentType : byte
{
   Other = 1,
   Passport = 2,
   NationalId = 3,
   DriverLicense = 4,
   TaxId = 5,
   SocialSecurity = 6,
   ResidencePermit = 7,

   // Brazil
   BrazilCpf = 8, //Cadastro de Pessoas Físicas (Individual)
   BrazilCnpj = 9, //Cadastro Nacional da Pessoa Jurídica (Company)
   BrazilRg = 10, // Carteira de Identidade (RG / Individual)

   // Portugal
   PortugalNif = 11, //Número de Identificação Fiscal

   // United States
   UsSsn = 12,  // Social Security Number (Individual)
   UsEin = 13,  // Employer Identification Number (Company)
   UsItin = 14, // Individual Taxpayer Identification Number (Individual)

   // Spain
   SpainDni = 15, // Documento Nacional de Identidad (Individual - citizens)
   SpainNie = 16, // Número de Identidad de Extranjero (Individual - foreigners)
   SpainCif = 17, // Código de Identificación Fiscal (Company / Legal Entity)

   // France
   FranceNir = 18,   // Numéro d'Inscription au Répertoire / Sécurité Sociale (Individual)
   FranceSiren = 19, // Système d'Identification du Répertoire des Entreprises (Company)
   FranceSiret = 20, // Système d'Identification du Répertoire des Établissements (Branch/Establishment)
}


