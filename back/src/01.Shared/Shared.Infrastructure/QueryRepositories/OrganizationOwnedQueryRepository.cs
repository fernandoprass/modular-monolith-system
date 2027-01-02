using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;
using Shared.Domain.Interfaces;

namespace Shared.Infrastructure.QueryRepositories;

public abstract class OrganizationOwnedQueryRepository<T>(DbContext dbContext, IUserContext userContext)
   : BaseQueryRepository<T>(dbContext, userContext)
   where T : class, IOrganizationOwned
{
   private protected override IQueryable<T> FilterByOrganization(Guid organizationId) =>
      GetUnrestrictedQuery().Where(x => x.OrganizationId == organizationId);

   protected override IQueryable<T> GetQueryForAccessibleOrganizations() =>
      UserContext.IsSystemAdmin ? GetUnrestrictedQuery() : GetQueryForUserOrganization();
}
