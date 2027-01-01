using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Myce.Response;
using Shared.Domain.DTOs.Responses;

namespace Contacts.Application.Contracts;

public interface IAddressService
{
   Task<AddressDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
   Task<Result<AddressDto>> CreateAsync(AddressCreateRequest request, CancellationToken cancellationToken = default);
   Task<Result> UpdateAsync(Guid id, AddressUpdateRequest request, CancellationToken cancellationToken = default);
   Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
   Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}
