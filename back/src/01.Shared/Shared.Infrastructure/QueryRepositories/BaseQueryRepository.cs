using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;

namespace Shared.Infrastructure.QueryRepositories;

public abstract class BaseQueryRepository<T>(DbContext dbContext, IUserContext userContext)
   where T : class
{
   protected DbContext Context { get; } = dbContext;

   protected IUserContext UserContext { get; } = userContext;

   /// <summary>Admins can request another user ID. The caller must enforce organization membership separately.</summary>
   protected Guid GetUserIdWithSecurityContext(Guid userId) =>
      UserContext.IsSystemAdmin || UserContext.IsOrganizationAdmin ? userId : UserContext.UserId;

   /// <summary>Returns all records without organization filtering or change tracking.</summary>
   protected IQueryable<T> GetUnrestrictedQuery() => Context.Set<T>().AsNoTracking();

   private protected abstract IQueryable<T> FilterByOrganization(Guid organizationId);

   /// <summary>Excludes global records. Only system administrators can select another organization.</summary>
   protected IQueryable<T> GetQueryForSpecificOrganization(Guid organizationId)
   {
      var effectiveId = UserContext.IsSystemAdmin ? organizationId : UserContext.OrganizationId;
      return FilterByOrganization(effectiveId);
   }

   /// <summary>Excludes global records and returns the caller's organization.</summary>
   protected IQueryable<T> GetQueryForUserOrganization()
   {
      return GetQueryForSpecificOrganization(UserContext.OrganizationId);
   }

   /// <summary>Only system administrators can read across organizations.</summary>
   protected abstract IQueryable<T> GetQueryForAccessibleOrganizations();
}
