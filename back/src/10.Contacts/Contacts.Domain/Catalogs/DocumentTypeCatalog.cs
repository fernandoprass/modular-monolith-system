using Contacts.Domain.Enums;
using Contacts.Domain.ValueObjects;
using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;

namespace Contacts.Domain.Catalogs;

public static class DocumentTypeCatalog
{
   private static class CountryCodes
   {
      public const string Brazil = "BRA";
      public const string Portugal = "PRT";
      public const string UnitedStates = "USA";
      public const string Spain = "ESP";
      public const string France = "FRA";
   }

   private static readonly Cache Definitions = new(Create);

   public static IReadOnlyList<DocumentTypeDefinition> All => Definitions.All;

   public static bool TryGet(DocumentType type, [NotNullWhen(true)] out DocumentTypeDefinition? definition) =>
      Definitions.TryGet(type, out definition);

   internal sealed class Cache
   {
      private readonly FrozenDictionary<DocumentType, Lazy<DocumentTypeDefinition>> _byType;
      private readonly Lazy<IReadOnlyList<DocumentTypeDefinition>> _all;

      internal Cache(Func<DocumentType, DocumentTypeDefinition> create)
      {
         var types = Enum.GetValues<DocumentType>();
         _byType = types.ToFrozenDictionary(
            type => type,
            type => new Lazy<DocumentTypeDefinition>(() => create(type)));
         _all = new(() => Array.AsReadOnly(types.Select(type => _byType[type].Value).ToArray()));
      }

      internal IReadOnlyList<DocumentTypeDefinition> All => _all.Value;

      internal bool TryGet(DocumentType type, [NotNullWhen(true)] out DocumentTypeDefinition? definition)
      {
         definition = _byType.TryGetValue(type, out var entry) ? entry.Value : null;
         return definition is not null;
      }
   }

   internal static DocumentTypeDefinition Create(DocumentType type) => type switch
   {
      DocumentType.Other => new(type, code: "Other", name: "Other Document",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: true,
          parentType: null, countryCode: null),

      DocumentType.Passport => new(type, code: "Passport", name: "Passport",
          displayMask: null, inputRegex: @"^[A-Z0-9]{5,12}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      DocumentType.NationalId => new(type, code: "National ID", name: "National ID",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      DocumentType.DriverLicense => new(type, code: "Driver License", name: "Driver License",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      DocumentType.TaxId => new(type, code: "Tax ID", name: "Tax ID",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: true,
          parentType: null, countryCode: null),

      DocumentType.SocialSecurity => new(type, code: "Social Security", name: "Social Security",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      DocumentType.ResidencePermit => new(type, code: "Residence Permit", name: "Residence Permit",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      DocumentType.BrazilCpf => new(type, code: "CPF", name: "Cadastro de Pessoas Físicas",
          displayMask: "000.000.000-00", inputRegex: @"^[0-9]{11}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.Brazil),

      DocumentType.BrazilCnpj => new(type, code: "CNPJ", name: "Cadastro Nacional da Pessoa Jurídica",
          displayMask: "AA.AAA.AAA/AAAA-00", inputRegex: @"^[A-Z0-9]{12}[0-9]{2}$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.Brazil),

      DocumentType.BrazilRg => new(type, code: "RG", name: "Carteira de Identidade",
          displayMask: null, inputRegex: @"^[A-Z0-9]{5,14}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.NationalId, countryCode: CountryCodes.Brazil),

      DocumentType.PortugalNif => new(type, code: "NIF", name: "Número de Identificação Fiscal",
          displayMask: "000000000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: true, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.Portugal),

      DocumentType.UsSsn => new(type, code: "SSN", name: "Social Security Number",
          displayMask: "000-00-0000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.UnitedStates),

      DocumentType.UsEin => new(type, code: "EIN", name: "Employer Identification Number",
          displayMask: "00-0000000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.UnitedStates),

      DocumentType.UsItin => new(type, code: "ITIN", name: "Individual Taxpayer Identification Number",
          displayMask: "000-00-0000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.UnitedStates),

      DocumentType.SpainDni => new(type, code: "DNI", name: "Documento Nacional de Identidad",
          displayMask: "00000000A", inputRegex: @"^[0-9]{8}[A-Z]$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.NationalId, countryCode: CountryCodes.Spain),

      DocumentType.SpainNie => new(type, code: "NIE", name: "Número de Identidad de Extranjero",
          displayMask: "A0000000A", inputRegex: @"^[XYZ][0-9]{7}[A-Z]$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.NationalId, countryCode: CountryCodes.Spain),

      DocumentType.SpainCif => new(type, code: "CIF", name: "Código de Identificación Fiscal",
          displayMask: "A0000000A", inputRegex: @"^[ABCDEFGHJKLMNPQRSUVW][0-9]{7}[0-9A-J]$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.Spain),

      DocumentType.FranceNir => new(type, code: "NIR", name: "Numéro d'Inscription au Répertoire",
          displayMask: "0 00 00 0A 000 000 00", inputRegex: @"^[12][0-9]{4}(?:[0-9]{2}|2[AB])[0-9]{8}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.SocialSecurity, countryCode: CountryCodes.France),

      DocumentType.FranceSiren => new(type, code: "SIREN", name: "Système d'Identification du Répertoire des Entreprises",
          displayMask: "000 000 000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.France),

      DocumentType.FranceSiret => new(type, code: "SIRET", name: "Système d'Identification du Répertoire des Entreprises",
          displayMask: "000 000 000 00000", inputRegex: @"^[0-9]{14}$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.France),
      _ => throw new InvalidOperationException($"Missing catalog definition for {type}.")
   };
}
