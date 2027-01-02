using Contacts.Domain.Enums;
using Shared.Domain.Entities;
using Shared.Domain.Interfaces;

namespace Contacts.Domain.Entities;

public class Person : EntityAudited, IOrganizationOwned
{
   public required PersonType Type { get; set; }
   public required string Name { get; set; }
   public string Phone { get; set; }
   public string Email { get; set; }
   public DocumentType DocumentType { get; set; }
   public string DocumentNumber { get; set; }
   public Guid CountryLkpId { get; set; }
   public Guid OrganizationId { get; private set; }

   private Person() { }

   public ICollection<Address> Addresses { get; set; } = new List<Address>();

   public static Person Create(
      PersonType type, 
      string name, 
      DocumentType documentType, 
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
         DocumentType = documentType,
         DocumentNumber = documentNumber,
         Phone = phone,
         Email = email,
         CountryLkpId = countryLkpId,
         OrganizationId = organizationId
      };

   public void Update(PersonType type,
      string name,
      DocumentType documentType,
      string documentNumber,
      string phone,
      string email,
      Guid countryLkpId)
   {
      Type = type;
      Name = name;
      DocumentType = documentType;
      DocumentNumber = documentNumber;
      Phone = phone;
      Email = email;
      CountryLkpId = countryLkpId;
   }
}
