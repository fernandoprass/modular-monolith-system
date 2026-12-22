using IAM.Domain.Entities;
using IAM.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Repositories;

namespace IAM.Infrastructure.Repositories;

public class RoleRepository(IamDbContext dbContext) : BaseRepository<Role>(dbContext), IRoleRepository
{
   public async Task<Guid[]> TouchRolesForPermissionAsync(Guid permissionId, CancellationToken cancellationToken = default)
   {
      var roles = await _dbSet.Where(role => role.RolePermissions.Any(link => link.PermissionId == permissionId))
         .ToListAsync(cancellationToken);
      // Advance the role version in the same SaveChanges transaction as the permission edit.
      foreach (var role in roles)
         _context.Entry(role).Property(item => item.UpdatedAt).IsModified = true;

      return roles.Select(role => role.Id).ToArray();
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
