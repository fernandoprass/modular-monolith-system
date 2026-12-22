using IAM.Domain;
using IAM.Domain.QueryRepositories;
using Microsoft.Extensions.Configuration;
using Shared.Application.Contracts;
using Shared.Domain.Enums;

namespace IAM.Application.Services;

public sealed class RolePermissionResolver(
   IRoleQueryRepository roles,
   IRolePermissionCache cache,
   IConfiguration configuration,
   Func<IEventLogger> getLogger) : IRolePermissionResolver
{
   private readonly int _ttlMinutes = int.TryParse(configuration["Authorization:PermissionCacheMinutes"], out var ttl)
      && ttl is > 0 and <= 1440 ? ttl : 15;

   public async Task<IReadOnlyCollection<string>> ResolveAsync(Guid[] roleIds, CancellationToken cancellationToken = default)
   {
      try
      {
         var versions = await roles.GetActiveRoleVersionsAsync(roleIds, cancellationToken);
         var grants = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
         var missing = new List<Guid>();
         var available = true;
         foreach (var (id, version) in versions)
         {
            CachedRolePermissions? entry = null;
            if (available)
            {
               try
               {
                  entry = await cache.GetPermissionsAsync(id, cancellationToken);
               }
               catch (Exception) when (!cancellationToken.IsCancellationRequested)
               {
                  available = false;
                  await LogFailureAsync("Permission cache read failed", cancellationToken);
               }
            }

            if (entry?.Version == version)
               grants.UnionWith(entry.Permissions);
            else
               missing.Add(id);
         }

         if (missing.Count == 0)
            return grants;

         var codes = (await roles.GetPermissionCodesByRoleIdsAsync(missing, cancellationToken))
            .ToLookup(row => row.RoleId, row => row.Code);
         var expiresAt = DateTime.UtcNow.AddMinutes(_ttlMinutes);
         foreach (var id in missing)
         {
            var permissions = codes[id].Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            grants.UnionWith(permissions);
            if (!available)
               continue;

            try
            {
               await cache.SetPermissionsAsync(id, new(versions[id], permissions), expiresAt, cancellationToken);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
               available = false;
               await LogFailureAsync("Permission cache write failed", cancellationToken);
            }
         }

         return grants;
      }
      catch (Exception) when (!cancellationToken.IsCancellationRequested)
      {
         await LogFailureAsync("IAM permission resolution failed", cancellationToken);
         return [];
      }
   }

   private async Task LogFailureAsync(string message, CancellationToken cancellationToken)
   {
      try
      {
         await getLogger().LogSystemAsync(IamConst.System.ModuleName, SystemLogLevel.Error, SystemLogStatus.Failure,
            message, cancellationToken: cancellationToken);
      }
      catch (Exception) when (!cancellationToken.IsCancellationRequested)
      {
         // The system log transport can share the unavailable Redis connection.
      }
   }
}
