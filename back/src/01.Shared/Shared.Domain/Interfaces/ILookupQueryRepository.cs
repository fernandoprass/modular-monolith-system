using Shared.Domain.DTOs.Requests;
using Shared.Domain.DTOs.Responses;

namespace Shared.Domain.Interfaces;

internal interface ILookupQueryRepository
{
   Task<IReadOnlyList<LookupItemDto>> GetItemsAsync(LookupItemsRequest request, Guid organizationId,
      Shared.Domain.Enums.LookupSortBy sortedBy, CancellationToken cancellationToken = default);
   Task<LookupTypeDto?> GetTypeAsync(string type, CancellationToken cancellationToken = default);
   Task<LookupDto?> GetByIdAsync(Guid id, Guid organizationId, CancellationToken cancellationToken = default);
   Task<PagedResultDto<LookupLiteDto>> GetAsync(LookupSearchRequest request, Guid organizationId,
      CancellationToken cancellationToken = default);
}
