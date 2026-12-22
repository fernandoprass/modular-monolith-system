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

   public async Task<Guid[]> SavePermissionChangesAsync(Guid permissionId, CancellationToken cancellationToken = default)
   {
      await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
      // A new grant's foreign-key check must wait until the permission edit commits.
      // Otherwise it could miss the affected-role query and cache the old permission.
      await _dbContext.Database.ExecuteSqlInterpolatedAsync(
         $"SELECT id FROM iam.permissions WHERE id = {permissionId} FOR UPDATE", cancellationToken);
      var roleIds = await Roles.TouchRolesForPermissionAsync(permissionId, cancellationToken);
      await SaveChangesAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
      return roleIds;
   }

   public IOrganizationRepository Organizations => new OrganizationRepository(_dbContext);
   public IRoleRepository Roles => new RoleRepository(_dbContext);
   public IUserRepository Users => new UserRepository(_dbContext);
   public IPermissionRepository Permissions => new PermissionRepository(_dbContext);
}