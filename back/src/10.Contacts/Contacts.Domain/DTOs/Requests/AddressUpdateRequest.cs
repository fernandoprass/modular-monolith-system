namespace Contacts.Domain.DTOs.Requests;

public sealed record AddressUpdateRequest(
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

