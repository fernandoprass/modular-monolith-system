using IAM.Domain.Repositories;
using Shared.Application.Contracts;

namespace IAM.Application.Services;

internal static class DefaultRoleResolver
{
   // Both registration parameters reference global roles. Tenant defaults are resolved separately.
   internal static async Task<Guid?> ResolveAsync(
      IParameterService parameters, IRoleRepository roles, string key, CancellationToken cancellationToken)
   {
      var setting = await parameters.GetValueAsync(key, cancellationToken);
      if (setting.HasError || !Guid.TryParse(setting.Data?.Value, out var id) || id == Guid.Empty)
      {
         return null;
      }

      var role = await roles.GetByIdAsync(id, cancellationToken);
      return role is { IsActive: true, OrganizationId: null } ? role.Id : null;
   }
}
