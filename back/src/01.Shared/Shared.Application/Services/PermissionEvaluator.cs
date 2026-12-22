using Shared.Application.Contracts;

namespace Shared.Application.Services;

public sealed class PermissionEvaluator(IUserContext user, IRolePermissionResolver resolver) : IPermissionEvaluator
{
   public async Task<bool> HasPermissionAsync(string permission, CancellationToken cancellationToken = default)
   {
      cancellationToken.ThrowIfCancellationRequested();
      if (!user.IsAuthenticated || string.IsNullOrWhiteSpace(permission))
         return false;

      if (user.IsSystemAdmin)
         return true;

      var roles = user.Roles
         .Select(value => Guid.TryParse(value, out var id) ? id : Guid.Empty)
         .Where(id => id != Guid.Empty)
         .Distinct()
         .ToArray();

      return roles.Length > 0 && (await resolver.ResolveAsync(roles, cancellationToken))
         .Contains(permission, StringComparer.OrdinalIgnoreCase);
   }
}
