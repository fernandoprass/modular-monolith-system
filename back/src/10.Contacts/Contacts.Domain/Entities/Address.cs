using Shared.Domain.Entities;
using System.Security.Cryptography.X509Certificates;

namespace Contacts.Domain.Entities;

public class Address : EntityAudited
{
   public string Street { get; set; }
   public string Number { get; set; }
   public string Complement { get; set; }
   public string Neighborhood { get; set; }
   public string PostalCode { get; set; }
   public Guid PersonId { get; private set; }
   public Guid CountryLkpId { get; set; }
   public Guid CountrySubdivisionLkpId { get; set; }
   public Guid CityLkpId { get; set; }

   public Person Person { get; set; }

   private Address() { }

   public static Address Create(
      Guid personId,
      string street,
      string number,
      string complement,
      string neighborhood,
      string postalCode,
      Guid countryLkpId,
      Guid countrySubdivisionLkpId,
      Guid cityLkpId) =>
      new()
      {
         Id = Guid.CreateVersion7(),
         PersonId = personId,
         Street = street,
         Number = number,
         Complement = complement,
         Neighborhood = neighborhood,
         PostalCode = postalCode,
         CountryLkpId = countryLkpId,
         CountrySubdivisionLkpId = countrySubdivisionLkpId,
         CityLkpId = cityLkpId
      };

   public void Update(
      string street,
      string number,
      string complement,
      string neighborhood,
      string postalCode,
      Guid countryLkpId,
      Guid countrySubdivisionLkpId,
      Guid cityLkpId)
   {
      Street = street;
      Number = number;
      Complement = complement;
      Neighborhood = neighborhood;
      PostalCode = postalCode;
      CountryLkpId = countryLkpId;
      CountrySubdivisionLkpId = countrySubdivisionLkpId;
      CityLkpId = cityLkpId;
   }

}
