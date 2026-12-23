using Myce.Response;
using IAM.Domain.Repositories;
using Shared.Domain.Interfaces;

namespace IAM.Domain.Interfaces;

public interface IIamUnitOfWork : IUnitOfWork
{
   Task<Result> ExecuteGrantChangeAsync(Guid roleId, Guid? organizationId, Guid[] permissionIds,
      Func<CancellationToken, Task<Result>> change, CancellationToken cancellationToken = default);
   IOrganizationRepository Organizations { get; }
   IRoleRepository Roles { get; }
   IUserRepository Users { get; }
   IPermissionRepository Permissions { get; }
}
