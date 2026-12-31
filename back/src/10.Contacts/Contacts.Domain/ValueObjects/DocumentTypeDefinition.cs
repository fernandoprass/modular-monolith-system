using Contacts.Domain.Enums;

namespace Contacts.Domain.ValueObjects;

public sealed record DocumentTypeDefinition
{
   public DocumentType Type { get; }
   public string Code { get; }
   public string Name { get; }
   public string? DisplayMask { get; }
   public string? InputRegex { get; }
   public bool IsForIndividuals { get; }
   public bool IsForCompanies { get; }
   public string? CountryCode { get; }
   public DocumentType? ParentType { get; }
   public bool IsActive { get; }

   internal DocumentTypeDefinition(
      DocumentType type,
      string code,
      string name,
      string? displayMask,
      string? inputRegex,
      bool isForIndividuals,
      bool isForCompanies,
      string? countryCode,
      DocumentType? parentType,
      bool isActive = true)
   {
      Type = type;
      Code = code;
      Name = name;
      DisplayMask = displayMask;
      InputRegex = inputRegex;
      IsForIndividuals = isForIndividuals;
      IsForCompanies = isForCompanies;
      CountryCode = countryCode;
      ParentType = parentType;
      IsActive = isActive;
   }
}
