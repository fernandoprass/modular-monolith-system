using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;
using Shared.Domain.Interfaces;

namespace Shared.Infrastructure.QueryRepositories;

public abstract class BaseQueryRepository<T>(DbContext dbContext, IUserContext userContext)
   where T : class, IOrganizationScoped
{
   protected DbContext Context { get; } = dbContext;

   /// <summary>Returns all records without organization filtering or change tracking.</summary>
   protected IQueryable<T> GetQuery() => Context.Set<T>().AsNoTracking();

   /// <summary>Includes global records and the caller's organization, even for system administrators.</summary>
   protected IQueryable<T> GetQueryForCurrentOrganization()
   {
      var organizationId = userContext.OrganizationId;
      return GetQuery().Where(x => x.OrganizationId == null || x.OrganizationId == organizationId);
   }

   /// <summary>Only system administrators can read across organizations.</summary>
   protected IQueryable<T> GetQueryWithOrganizationFilter() =>
      userContext.IsSystemAdmin ? GetQuery() : GetQueryForCurrentOrganization();
}
