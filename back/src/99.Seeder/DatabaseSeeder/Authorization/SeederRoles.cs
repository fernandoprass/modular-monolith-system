using DatabaseSeeder.Interfaces;
using IAM.Domain.Entities;
using IAM.Domain.Interfaces;
using IAM.Domain.Repositories;

namespace DatabaseSeeder.Authorization;

public class SeederRoles(IRoleRepository roleRepository, IIamUnitOfWork iamUnitOfWork)
{
   public async Task SeedAsync(ISeederData seederData, CancellationToken cancellationToken = default)
   {
      var roles = (await roleRepository.GetAllByOrganizationAsync(null, cancellationToken))
         .OfType<Role>()
         .ToLookup(role => role.Name, StringComparer.OrdinalIgnoreCase);

      seederData.SysAdminRoleId = await EnsureRoleAsync(seederData.SystemAdminRoleName, "Full access to all resources.", false);
      seederData.OrganizationAdminRoleId = await EnsureRoleAsync(seederData.OrganizationAdminRoleName, "Access to all Organization resources and data.", false);
      seederData.UserRoleId = await EnsureRoleAsync(seederData.UserRoleName, "Access to own resources.", true);

      await iamUnitOfWork.SaveChangesAsync(cancellationToken);

      async Task<Guid> EnsureRoleAsync(string name, string description, bool isDefault)
      {
         var matches = roles[name].ToArray();
         if (matches.Length > 1)
         {
            throw new InvalidOperationException($"Multiple global roles match '{name}'. Resolve the duplicate names before seeding.");
         }

         if (matches.Length == 1)
         {
            return matches[0].Id;
         }

         var role = Role.Create(name, description, isDefault, true, null);
         await roleRepository.AddAsync(role, cancellationToken);
         return role.Id;
      }
   }
}
