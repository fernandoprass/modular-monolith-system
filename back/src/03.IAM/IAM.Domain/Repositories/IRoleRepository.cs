using IAM.Domain.Entities;

namespace IAM.Domain.Repositories
{
   public interface IRoleRepository
   {
      Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
      Task<Role?> GetWithoutPermissionsAsync(Guid id, CancellationToken cancellationToken = default);
      Task<IEnumerable<Role?>> GetAllByOrganizationAsync(Guid? organizationId, CancellationToken cancellationToken = default);
      Task AddAsync(Role role, CancellationToken cancellationToken = default);
      void Update(Role role);
      Task<bool> DeleteOwnedAsync(Guid id, Guid? organizationId, CancellationToken cancellationToken = default);
   }
}
