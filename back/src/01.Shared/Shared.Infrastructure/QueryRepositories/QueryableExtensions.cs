using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Shared.Domain.DTOs.Responses;

namespace Shared.Infrastructure.QueryRepositories;

public static class QueryableExtensions
{
   /// <summary>Pages a filtered query with a stable ordering supplied by the caller.</summary>
   public static async Task<PagedResultDto<T>> ToPagedResultAsync<T>(this IQueryable<T> query,
      int pageNumber, int pageSize, CancellationToken cancellationToken = default)
   {
      var totalCount = await query.LongCountAsync(cancellationToken);
      return await query.ToPagedResultAsync(pageNumber, pageSize, totalCount, cancellationToken);
   }

   // A repository can count a simpler query when the projection is expensive.
   internal static async Task<PagedResultDto<T>> ToPagedResultAsync<T>(this IQueryable<T> query,
      int pageNumber, int pageSize, long totalCount, CancellationToken cancellationToken)
   {
      if (pageNumber < 1) pageNumber = SharedConst.Pagination.DefaultPageNumber;
      pageSize = pageSize < 1 ? SharedConst.Pagination.DefaultPageSize : Math.Min(pageSize, SharedConst.Pagination.MaxPageSize);

      var totalPages = checked((int)Math.Ceiling(totalCount / (double)pageSize));
      var offset = (long)(pageNumber - 1) * pageSize;
      if (offset >= totalCount)
         return new([], pageNumber, pageSize, totalCount, totalPages);

      var items = await query.Skip(checked((int)offset)).Take(pageSize).ToListAsync(cancellationToken);
      return new(items, pageNumber, pageSize, totalCount, totalPages);
   }
}
