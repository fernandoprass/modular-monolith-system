namespace Shared.Application.Contracts;

public interface IRolePermissionResolver
{
   Task<bool> HasPermissionAsync(Guid[] roleIds, string code, CancellationToken cancellationToken = default);
}
