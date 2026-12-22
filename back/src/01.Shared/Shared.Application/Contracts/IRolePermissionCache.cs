namespace Shared.Application.Contracts;

public sealed record CachedRolePermissions(string Version, string[] Permissions);

public interface IRolePermissionCache
{
   Task<CachedRolePermissions?> GetPermissionsAsync(Guid roleId, CancellationToken cancellationToken = default);

   Task SetPermissionsAsync(Guid roleId, CachedRolePermissions entry, DateTime expiresAt, CancellationToken cancellationToken = default);
}
