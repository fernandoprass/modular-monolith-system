using IAM.Domain.Entities;
using IAM.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Repositories;

namespace IAM.Infrastructure.Repositories;

public class RoleRepository(IamDbContext dbContext) : BaseRepository<Role>(dbContext), IRoleRepository
{
   public Task<Role?> GetWithoutPermissionsAsync(Guid id, CancellationToken cancellationToken = default)
      => _dbSet.AsNoTracking().SingleOrDefaultAsync(role => role.Id == id, cancellationToken);

   public async Task<bool> DeleteOwnedAsync(Guid id, Guid? organizationId, CancellationToken cancellationToken = default)
   {
      // Delete the parent first. PostgreSQL cascades grants and restricts assigned roles.
      return await _dbSet.Where(role => role.Id == id && role.OrganizationId == organizationId)
         .ExecuteDeleteAsync(cancellationToken) == 1;
   }

   public override async Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
   {
      return await _dbSet
         .Include(r => r.RolePermissions)
         .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
   }
   public async Task<IEnumerable<Role?>> GetAllByOrganizationAsync(Guid? organizationId, CancellationToken cancellationToken = default)
   {
      return await _dbSet
         .Where(r => r.OrganizationId == organizationId)
         .ToListAsync(cancellationToken);
   }

}
