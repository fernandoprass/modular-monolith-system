using Contacts.Application.Contracts;
using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.QueryRepositories;
using Myce.Response;

namespace Contacts.Application.Services;

public sealed class AddressService(
   IAddressValidator validator,
   IAddressQueryRepository queryRepository) : IAddressService
{
   public Result ValidateInput(AddressInputDto? input) => validator.ValidateInput(input);

   public Task<AddressDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
      queryRepository.GetByIdAsync(id, cancellationToken);

   public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
      queryRepository.ExistsAsync(id, cancellationToken);
}
