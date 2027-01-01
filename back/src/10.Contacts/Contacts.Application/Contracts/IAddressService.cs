using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Myce.Response;

namespace Contacts.Application.Contracts;

public interface IAddressService
{
   Result ValidateInput(AddressInputDto? input);

   Task<AddressDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
   Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}
