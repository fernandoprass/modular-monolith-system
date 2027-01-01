using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Shared.Domain.DTOs.Responses;

namespace Contacts.Domain.QueryRepositories;

public interface IAddressQueryRepository
{
   Task<AddressDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
   Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}
