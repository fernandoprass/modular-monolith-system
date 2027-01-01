using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Requests;

public sealed record PersonUpdateRequest(
   PersonType Type,
   string Name,
   DocumentType DocumentType,
   string DocumentNumber,
   string Phone,
   string Email,
   Guid CountryLkpId,
   AddressInputDto Address
);
