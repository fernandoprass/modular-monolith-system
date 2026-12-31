using Contacts.Domain.Catalogs;
using Contacts.Domain.Enums;

namespace Contacts.Domain.Validators.Documents;

public static class DocumentValidator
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
         DocumentType.BrazilCpf => BrazilDocumentValidator.IsCpf(number),
         DocumentType.BrazilCnpj => BrazilDocumentValidator.IsCnpj(number),
         DocumentType.PortugalNif => PortugalDocumentValidator.IsNif(number),
         DocumentType.UsEin => UsDocumentValidator.IsEin(number),
         DocumentType.UsItin => UsDocumentValidator.IsItin(number),
         DocumentType.UsSsn => UsDocumentValidator.IsSsn(number),
         DocumentType.SpainCif => SpainDocumentValidator.IsCif(number),
         DocumentType.SpainDni => SpainDocumentValidator.IsDni(number),
         DocumentType.SpainNie => SpainDocumentValidator.IsNie(number),
         DocumentType.FranceNir => FranceDocumentValidator.IsNir(number),
         DocumentType.FranceSiren => FranceDocumentValidator.IsSiren(number),
         DocumentType.FranceSiret => FranceDocumentValidator.IsSiret(number),
         _ => GenericDocumentValidator.IsValid(type, number)
      };
   }
}
