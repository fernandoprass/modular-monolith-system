using CRM.Domain.DTOs.Requests;
using CRM.Domain.DTOs.Responses;
using Shared.Domain.DTOs.Responses;

namespace CRM.Domain.QueryRepositories;

public interface IPersonQueryRepository
{
   Task<PersonDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
   Task<PagedResultDto<PersonLiteDto>> GetAsync(PersonSearchRequest request, CancellationToken cancellationToken = default);
   Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
   Task<bool> IsDocumentNumberUsedAsync(Guid id, Guid documentTypeId, string documentNumber, CancellationToken cancellationToken = default);
}
