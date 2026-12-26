using CRM.Domain.DTOs.Requests;
using CRM.Domain.DTOs.Responses;
using Myce.Response;
using Shared.Domain.DTOs.Responses;

namespace CRM.Application.Contracts;

public interface IPersonService
{
   Task<PersonDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
   Task<PagedResultDto<PersonLiteDto>> GetAsync(PersonSearchRequest request, CancellationToken cancellationToken = default);
   Task<Result<PersonDto>> CreateAsync(PersonCreateRequest request, CancellationToken cancellationToken = default);
   Task<Result> UpdateAsync(Guid id, PersonUpdateRequest request, CancellationToken cancellationToken = default);
   Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
   Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}
