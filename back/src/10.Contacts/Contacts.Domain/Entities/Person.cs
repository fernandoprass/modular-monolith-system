using Contacts.Domain.Enums;
using Shared.Domain.Entities;

namespace Contacts.Domain.Entities;

public class Person : EntityAudited
{
   public required PersonType Type { get; set; }
   public required string Name { get; set; }
   public string Phone { get; set; }
   public string Email { get; set; }
   public string DocumentNumber { get; set; }
   public Guid CountryLkpId { get; set; }
   public Guid DocumentTypeId { get; set; }
   public Guid OrganizationId { get; private set; }

   private Person() { }

   public static Person Create(
      PersonType type, 
      string name, 
      Guid documentType, 
      string documentNumber, 
      string phone, 
      string email, 
      Guid countryLkpId,
      Guid organizationId) =>
      new()
      {
         Id = Guid.CreateVersion7(),
         Type = type,
         Name = name,
         DocumentTypeId = documentType,
         DocumentNumber = documentNumber,
         Phone = phone,
         Email = email,
         CountryLkpId = countryLkpId,
         OrganizationId = organizationId
      };

   public void Update(PersonType type,
      string name,
      Guid documentType,
      string documentNumber,
      string phone,
      string email,
      Guid countryLkpId)
   {
      Type = type;
      Name = name;
      DocumentTypeId = documentType;
      DocumentNumber = documentNumber;
      Phone = phone;
      Email = email;
      CountryLkpId = countryLkpId;
   }
}
