namespace Contacts.Domain.DTOs.Requests;

public sealed record AddressCreateRequest(
   Guid PersonId,
   string Street,
   string Number,
   string Complement,
   string PostalCode,
   string Neighborhood,
   Guid CountryLkpId,
   Guid CountrySubdivisionLkpId,
   Guid CityLkpId
);
