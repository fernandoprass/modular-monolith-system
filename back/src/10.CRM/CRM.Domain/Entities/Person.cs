using CRM.Domain.Enums;
using Shared.Domain.Entities;

namespace CRM.Domain.Entities;

public class Person : EntityAudited
{
   public PersonType Type { get; set; }
   public string Name { get; set; }
   public string Phone { get; set; }
   public string Email { get; set; }
   public string DocumentNumber { get; set; }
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
      Guid organizationId) =>
      new()
      {
         Id = Guid.NewGuid(),
         Type = type,
         Name = name,
         DocumentTypeId = documentType,
         DocumentNumber = documentNumber,
         Phone = phone,
         Email = email,
         OrganizationId = organizationId
      };

   public void Update(PersonType type,
      string name,
      Guid documentType,
      string documentNumber,
      string phone,
      string email)
   {
      Type = type;
      Name = name;
      DocumentTypeId = documentType;
      DocumentNumber = documentNumber;
      Phone = phone;
      Email = email;
   }
}
