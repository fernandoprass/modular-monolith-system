using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.Entities;

namespace Contacts.Domain.Mappers;

public static class PersonMappers
{
   public static PersonDto ToPersonDto(this Person entity, Address? address) =>
      new(entity.Id, 
          entity.Type, 
          entity.Name, 
          entity.DocumentType, 
          entity.DocumentNumber, 
          entity.Phone, 
          entity.Email,
          entity.CountryLkpId,
          entity.OrganizationId,
          address?.ToAddressDto()
      );

   public static PersonLiteDto ToPersonLiteDto(this Person entity) =>
      new(entity.Id, 
          entity.DocumentType,
          entity.DocumentNumber,
          entity.Type, 
          entity.Name
      );
}
