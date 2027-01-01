namespace Contacts.Domain.DTOs.Responses;

public sealed record AddressDto(
   Guid Id,
   string Street,
   string Number,
   string Complement,
   string PostalCode,
   string Neighborhood,
   Guid PersonId,
   Guid CountryLkpId,
   Guid CountrySubdivisionLkpId,
   Guid CityLkpId
);
