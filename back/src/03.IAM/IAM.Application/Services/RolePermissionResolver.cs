using IAM.Domain.QueryRepositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using System.Data.Common;

namespace IAM.Application.Services;

public sealed class RolePermissionResolver(IRoleQueryRepository roles, ILogger<RolePermissionResolver> logger)
   : IRolePermissionResolver
{
   public async Task<bool> HasPermissionAsync(Guid[] roleIds, string code, CancellationToken cancellationToken = default)
   {
      try
      {
         return await roles.HasPermissionAsync(roleIds, code, cancellationToken);
      }
      catch (Exception ex) when (ex is DbException or TimeoutException or OperationCanceledException
         && !cancellationToken.IsCancellationRequested)
      {
         logger.LogError("Permission query failed ({FailureType})", ex.GetType().Name);
         return false;
      }
   }
}
