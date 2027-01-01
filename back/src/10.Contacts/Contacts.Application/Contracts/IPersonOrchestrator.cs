using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Myce.Response;

namespace Contacts.Application.Contracts;

public interface IPersonOrchestrator
{
   Task<Result<PersonDto>> CreateAsync(PersonCreateRequest request, CancellationToken cancellationToken = default);
   Task<Result<PersonDto>> UpdateAsync(Guid id, PersonUpdateRequest request, CancellationToken cancellationToken = default);
   Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
