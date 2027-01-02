using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;
using Shared.Domain.Interfaces;

namespace Shared.Infrastructure.QueryRepositories;

public abstract class OrganizationScopedQueryRepository<T>(DbContext dbContext, IUserContext userContext)
   : BaseQueryRepository<T>(dbContext, userContext)
   where T : class, IOrganizationScoped
{
   private protected override IQueryable<T> FilterByOrganization(Guid organizationId) =>
      GetUnrestrictedQuery().Where(x => x.OrganizationId == organizationId);

   /// <summary>Includes global records and the caller's organization, even for system administrators.</summary>
   protected IQueryable<T> GetQueryForCurrentAndGlobalOrganization()
   {
      var organizationId = UserContext.OrganizationId;
      return GetUnrestrictedQuery().Where(x => x.OrganizationId == null || x.OrganizationId == organizationId);
   }

   protected override IQueryable<T> GetQueryForAccessibleOrganizations() =>
      UserContext.IsSystemAdmin ? GetUnrestrictedQuery() : GetQueryForCurrentAndGlobalOrganization();
}
