using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.Entities;
using Myce.Response;

namespace Contacts.Application.Contracts;

public interface IAddressValidator
{
   Result ValidateInput(AddressInputDto? input);
}
