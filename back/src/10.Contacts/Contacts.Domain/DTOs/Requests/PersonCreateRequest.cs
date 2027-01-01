using Contacts.Domain.Enums;

namespace Contacts.Domain.DTOs.Requests;

public sealed record PersonCreateRequest(
   PersonType Type,
   string Name,
   DocumentType DocumentType,
   string DocumentNumber,
   string Phone,
   string Email,
   Guid CountryLkpId,
   AddressInputDto Address
);
