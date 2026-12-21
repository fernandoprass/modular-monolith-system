using DatabaseSeeder.Interfaces;
using IAM.Domain;
using IAM.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Enums;
using Shared.Infrastructure;

namespace DatabaseSeeder.Parameters;

public class SeederParametersIam(ISeederData seederData, SharedDbContext dbContext, IRoleRepository roleRepository)
   : SeederParametersBase(dbContext)
{
   public async Task SeedAsync(CancellationToken cancellationToken = default)
   {
      await ValidateDefaultRoleAsync(IamParam.Role.DefaultRoleIdForOrganizationAdministrator, seederData.OrganizationAdminRoleId, cancellationToken);
      await ValidateDefaultRoleAsync(IamParam.Role.DefaultRoleIdForNewUser, seederData.UserRoleId, cancellationToken);

      await AddParameterAsync(
         IamParam.Security.MaxPasswordAgeInDays,
         "Maximum Password Age",
         "The maximum number of days a password remains valid before the user is required to change it.",
         ParameterType.Integer,
         value: "90",
         ParameterOverrideType.Organization,
         isVisible: true,
         cancellationToken);

      await AddParameterAsync(
         IamParam.Security.LockoutDurationInMins,
         "Duration of Lockout",
         "Duration of lockout in minutes after reaching the maximum number of failed login attempts.",
         ParameterType.Integer,
         value: "60",
         ParameterOverrideType.None,
         isVisible: true,
         cancellationToken);

      await AddParameterAsync(
         IamParam.Security.MaxFailedLoginAttempts,
         "Maximum failed logins attemps",
         "The maximum number of failed login attempts allowed before a user account is locked.",
         ParameterType.Integer,
         value: "3",
         ParameterOverrideType.None,
         isVisible: true,
         cancellationToken);

      await AddParameterAsync(
         IamParam.Security.JwtExpirationInHours,
         "JWT Expiration in Hours",
         "The lifespan of the JSON Web Token (JWT) in hours.",
         ParameterType.Integer,
         value: "24",
         ParameterOverrideType.None,
         isVisible: true,
         cancellationToken);

      await AddParameterAsync(
         IamParam.Role.DefaultRoleIdForOrganizationAdministrator,
         "Default Roles for Organization Administrators",
         "The default role Id assigned to the organization's administrator user when it is created.",
         ParameterType.UUID,
         value: seederData.OrganizationAdminRoleId.ToString(),
         ParameterOverrideType.None,
         isVisible: true,
         cancellationToken);

      await AddParameterAsync(
         IamParam.Role.DefaultRoleIdForNewUser,
         "Default Roles for User",
         "The default role Id assigned to the user when it is created.",
         ParameterType.UUID,
         value: seederData.UserRoleId.ToString(),
         ParameterOverrideType.None,
         isVisible: true,
         cancellationToken);
   }

   private async Task ValidateDefaultRoleAsync(string key, Guid fallbackId, CancellationToken cancellationToken)
   {
      var parameter = await DbContext.Parameters.AsNoTracking().SingleOrDefaultAsync(p => p.Key == key, cancellationToken);
      var roleId = fallbackId;
      if (parameter != null && !Guid.TryParse(parameter.Value, out roleId))
      {
         throw new InvalidOperationException($"Parameter '{key}' must contain a role UUID. Correct it and rerun the seeder.");
      }

      var role = roleId == Guid.Empty ? null : await roleRepository.GetByIdAsync(roleId, cancellationToken);
      if (role is not { IsActive: true, OrganizationId: null })
      {
         throw new InvalidOperationException($"Parameter '{key}' requires an active global role. Verify the role and parameter before rerunning the seeder.");
      }
   }
}
