using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.Enums;
using Shared.Domain.DTOs.Responses;

namespace Contacts.Domain.QueryRepositories;

public interface IPersonQueryRepository
{
   Task<PersonDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
   Task<PagedResultDto<PersonLiteDto>> GetAsync(PersonSearchRequest request, CancellationToken cancellationToken = default);
   Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
   Task<bool> IsDocumentNumberUsedAsync(Guid id, DocumentType documentType, string documentNumber, CancellationToken cancellationToken = default);
}
