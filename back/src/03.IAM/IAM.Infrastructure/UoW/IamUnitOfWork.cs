using Myce.Response;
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

   public async Task<Result> ExecuteGrantChangeAsync(Guid roleId, Guid[] permissionIds,
      Func<CancellationToken, Task<Result>> change, CancellationToken cancellationToken = default)
   {
      await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
      // Lock referenced permissions before the role, then read the current grant set.
      // Deletes wait for these references. Writers for the same role serialize.
      await _dbContext.Database.ExecuteSqlInterpolatedAsync(
         $"SELECT id FROM iam.permissions WHERE id = ANY({permissionIds}) ORDER BY id FOR KEY SHARE", cancellationToken);
      await _dbContext.Database.ExecuteSqlInterpolatedAsync(
         $"SELECT id FROM iam.roles WHERE id = {roleId} FOR UPDATE", cancellationToken);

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