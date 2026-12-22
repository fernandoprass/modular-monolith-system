using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Domain;
using System.Text.Json;

namespace Shared.Infrastructure.Authorization;

public class DistributedRolePermissionCache(IDistributedCache cache, ILogger<DistributedRolePermissionCache> logger)
   : IRolePermissionCache, IRolePermissionCacheInvalidator
{
   public async Task<CachedRolePermissions?> GetPermissionsAsync(Guid roleId, CancellationToken cancellationToken = default)
   {
      var value = await cache.GetStringAsync(GetCacheKey(roleId), cancellationToken);
      if (string.IsNullOrWhiteSpace(value))
         return null;

      var entry = JsonSerializer.Deserialize<CachedRolePermissions>(value);
      return entry is { Permissions: not null, Version.Length: > 0 } ? entry : null;
   }

   public Task SetPermissionsAsync(Guid roleId, CachedRolePermissions entry, DateTime expiresAt,
      CancellationToken cancellationToken = default)
      => cache.SetStringAsync(GetCacheKey(roleId), JsonSerializer.Serialize(entry),
         new DistributedCacheEntryOptions { AbsoluteExpiration = new DateTimeOffset(expiresAt) }, cancellationToken);

   public async Task RemoveAsync(Guid roleId, CancellationToken cancellationToken = default)
   {
      try
      {
         await cache.RemoveAsync(GetCacheKey(roleId), cancellationToken);
      }
      catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
      {
         // The committed database version already makes the previous entry unusable.
         logger.LogWarning("Permission cache eviction failed ({FailureType})", ex.GetType().Name);
      }
   }

   private static string GetCacheKey(Guid roleId) => $"{SharedConst.Redis.CacheKeyPrefixForRole}v2:{roleId}";
}
