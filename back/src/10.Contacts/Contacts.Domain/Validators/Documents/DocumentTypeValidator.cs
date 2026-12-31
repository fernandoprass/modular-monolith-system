using Contacts.Domain.Catalogs;
using Contacts.Domain.Enums;

namespace Contacts.Domain.Validators.Documents;

public static class DocumentTypeValidator
{
   public static bool IsValidForPersonType(DocumentType documentType, PersonType personType)
   {
      if (!DocumentTypeCatalog.TryGet(documentType, out var definition))
         return false;

      return personType switch
      {
         PersonType.Individual => definition.IsForIndividuals,
         PersonType.Company => definition.IsForCompanies,
         _ => false
      };
   }

   public static bool IsValidNumber(DocumentType type, string? number)
   {
      return type switch
      {
         DocumentType.BrazilCpf => BrazilDocumentTypeValidator.IsCpf(number),
         DocumentType.BrazilCnpj => BrazilDocumentTypeValidator.IsCnpj(number),
         DocumentType.PortugalNif => PortugalDocumentTypeValidator.IsNif(number),
         DocumentType.UsEin => UsDocumentTypeValidator.IsEin(number),
         DocumentType.UsItin => UsDocumentTypeValidator.IsItin(number),
         DocumentType.UsSsn => UsDocumentTypeValidator.IsSsn(number),
         DocumentType.SpainCif => SpainDocumentTypeValidator.IsCif(number),
         DocumentType.SpainDni => SpainDocumentTypeValidator.IsDni(number),
         DocumentType.SpainNie => SpainDocumentTypeValidator.IsNie(number),
         DocumentType.FranceNir => FranceDocumentTypeValidator.IsNir(number),
         DocumentType.FranceSiren => FranceDocumentTypeValidator.IsSiren(number),
         DocumentType.FranceSiret => FranceDocumentTypeValidator.IsSiret(number),
         _ => GenericDocumentTypeValidator.IsValid(type, number)
      };
   }
}
