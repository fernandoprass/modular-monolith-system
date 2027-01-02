using Shared.Domain.DTOs.Requests;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Enums;

namespace Shared.Domain.Interfaces;

internal interface ILookupQueryRepository
{
   Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
   Task<LookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
   Task<List<LookupItemLiteDto>> GetByIdsAsync(string languageCode, bool includeInactive, IReadOnlyCollection<Guid> ids, 
      CancellationToken cancellationToken = default);
   Task<LookupParentDto?> GetParentAsync(Guid id, string? languageCode, CancellationToken cancellationToken = default);
   Task<IReadOnlyList<LookupItemDto>> GetItemsAsync(LookupItemsRequest request, LookupSortBy sortedBy, CancellationToken cancellationToken = default);
   Task<PagedResultDto<LookupLiteDto>> GetAsync(LookupSearchRequest request, CancellationToken cancellationToken = default);
}
