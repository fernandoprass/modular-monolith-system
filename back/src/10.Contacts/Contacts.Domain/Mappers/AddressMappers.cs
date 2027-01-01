using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.Entities;

namespace Contacts.Domain.Mappers;

public static class AddressMappers
{
   public static AddressDto ToAddressDto(this Address entity) => new(
      entity.Id, 
      entity.Street,
      entity.Number, 
      entity.Complement,
      entity.PostalCode, 
      entity.Neighborhood,
      entity.PersonId, 
      entity.CountryLkpId, 
      entity.CountrySubdivisionLkpId, 
      entity.CityLkpId
   );
}
