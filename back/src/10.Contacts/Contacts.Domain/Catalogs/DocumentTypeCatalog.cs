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

   public static IReadOnlyList<DocumentTypeDefinition> All { get; } = Array.AsReadOnly<DocumentTypeDefinition>(
   [
      new(type: DocumentType.Other, code: "other", name: "Other Document",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: true,
          parentType: null, countryCode: null),

      new(type: DocumentType.Passport, code: "passport", name: "Passport",
          displayMask: null, inputRegex: @"^[A-Z0-9]{5,12}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      new(type: DocumentType.NationalId, code: "national-id", name: "National ID",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      new(type: DocumentType.DriverLicense, code: "driver-license", name: "Driver License",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      new(type: DocumentType.TaxId, code: "tax-id", name: "Tax ID",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: true,
          parentType: null, countryCode: null),

      new(type: DocumentType.SocialSecurity, code: "social-security", name: "Social Security",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      new(type: DocumentType.ResidencePermit, code: "residence-permit", name: "Residence Permit",
          displayMask: null, inputRegex: null,
          isForIndividuals: true, isForCompanies: false,
          parentType: null, countryCode: null),

      new(type: DocumentType.BrazilCpf, code: "cpf", name: "Cadastro de Pessoas Físicas",
          displayMask: "000.000.000-00", inputRegex: @"^[0-9]{11}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.Brazil),

      new(type: DocumentType.BrazilCnpj, code: "cnpj", name: "Cadastro Nacional da Pessoa Jurídica",
          displayMask: "AA.AAA.AAA/AAAA-00", inputRegex: @"^[A-Z0-9]{12}[0-9]{2}$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.Brazil),

      new(type: DocumentType.BrazilRg, code: "rg", name: "Carteira de Identidade",
          displayMask: null, inputRegex: @"^[A-Z0-9]{5,14}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.NationalId, countryCode: CountryCodes.Brazil),

      new(type: DocumentType.PortugalNif, code: "nif", name: "Número de Identificação Fiscal",
          displayMask: "000000000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: true, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.Portugal),

      new(type: DocumentType.UsSsn, code: "ssn", name: "Social Security Number",
          displayMask: "000-00-0000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.UnitedStates),

      new(type: DocumentType.UsEin, code: "ein", name: "Employer Identification Number",
          displayMask: "00-0000000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.UnitedStates),

      new(type: DocumentType.UsItin, code: "itin", name: "Individual Taxpayer Identification Number",
          displayMask: "000-00-0000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.UnitedStates),

      new(type: DocumentType.SpainDni, code: "dni", name: "Documento Nacional de Identidad",
          displayMask: "00000000A", inputRegex: @"^[0-9]{8}[A-Z]$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.NationalId, countryCode: CountryCodes.Spain),

      new(type: DocumentType.SpainNie, code: "nie", name: "Número de Identidad de Extranjero",
          displayMask: "A0000000A", inputRegex: @"^[XYZ][0-9]{7}[A-Z]$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.NationalId, countryCode: CountryCodes.Spain),

      new(type: DocumentType.SpainCif, code: "cif", name: "Código de Identificación Fiscal",
          displayMask: "A0000000A", inputRegex: @"^[ABCDEFGHJKLMNPQRSUVW][0-9]{7}[0-9A-J]$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.Spain),

      new(type: DocumentType.FranceNir, code: "nir", name: "Numéro d'Inscription au Répertoire",
          displayMask: "0 00 00 0A 000 000 00", inputRegex: @"^[12][0-9]{4}(?:[0-9]{2}|2[AB])[0-9]{8}$",
          isForIndividuals: true, isForCompanies: false,
          parentType: DocumentType.SocialSecurity, countryCode: CountryCodes.France),

      new(type: DocumentType.FranceSiren, code: "siren", name: "Système d'Identification du Répertoire des Entreprises",
          displayMask: "000 000 000", inputRegex: @"^[0-9]{9}$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.France),

      new(type: DocumentType.FranceSiret, code: "siret", name: "Système d'Identification du Répertoire des Entreprises",
          displayMask: "000 000 000 00000", inputRegex: @"^[0-9]{14}$",
          isForIndividuals: false, isForCompanies: true,
          parentType: DocumentType.TaxId, countryCode: CountryCodes.France),
   ]);

   private static readonly FrozenDictionary<DocumentType, DocumentTypeDefinition> ByType =
      All.ToFrozenDictionary(definition => definition.Type);

   public static bool TryGet(DocumentType type, [NotNullWhen(true)] out DocumentTypeDefinition? definition) =>
      ByType.TryGetValue(type, out definition);
}
