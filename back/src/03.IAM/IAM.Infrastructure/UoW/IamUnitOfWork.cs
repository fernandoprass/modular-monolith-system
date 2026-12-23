using IAM.Domain;
using Myce.Response;
using Shared.Domain.Messages;
using Microsoft.EntityFrameworkCore;
using IAM.Domain.Interfaces;
using IAM.Domain.Repositories;
using IAM.Infrastructure.Repositories;
using Shared.Application.Contracts;
using Shared.Infrastructure.UoW;

namespace IAM.Infrastructure.UoW;

/// <summary>
/// IamUnitOfWork is a concrete implementation of the IIamUnitOfWork interface, which extends the generic UnitOfWork class.
/// </summary>
public class IamUnitOfWork(IamDbContext dbContext, IUserContext userContext) : UnitOfWork<IamDbContext>(dbContext, userContext), IIamUnitOfWork
{
   private readonly IamDbContext _dbContext = dbContext;

   public async Task<Result> ExecuteGrantChangeAsync(Guid roleId, Guid? organizationId, Guid[] permissionIds,
      Func<CancellationToken, Task<Result>> change, CancellationToken cancellationToken = default)
   {
      await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
      // Lock referenced permissions before the role, then read the current grant set.
      // Deletes wait for these references. Writers for the same role serialize.
      await _dbContext.Database.ExecuteSqlInterpolatedAsync(
         $"SELECT id FROM iam.permissions WHERE id = ANY({permissionIds}) ORDER BY id FOR KEY SHARE", cancellationToken);
      var locked = await _dbContext.Database.SqlQuery<Guid>($"""
         SELECT id FROM iam.roles WHERE id = {roleId}
           AND organization_id IS NOT DISTINCT FROM {organizationId}::uuid
         FOR UPDATE
         """).ToListAsync(cancellationToken);
      if (locked.Count == 0)
         return Result.Failure(new NotFoundError(IamConst.Entity.Role));

      var result = await change(cancellationToken);
      if (result.IsSuccess)
         await transaction.CommitAsync(cancellationToken);

      return result;
   }

   public IOrganizationRepository Organizations => new OrganizationRepository(_dbContext);
   public IRoleRepository Roles => new RoleRepository(_dbContext);
   public IUserRepository Users => new UserRepository(_dbContext);
   public IPermissionRepository Permissions => new PermissionRepository(_dbContext);
}
