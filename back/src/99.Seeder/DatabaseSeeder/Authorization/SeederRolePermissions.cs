using DatabaseSeeder.Authorization.Permissions;
using DatabaseSeeder.Interfaces;
using IAM.Domain.Interfaces;
using IAM.Domain.Repositories;

namespace DatabaseSeeder.Authorization;

public class SeederRolePermissions(
   IRoleRepository roleRepository,
   IPermissionRepository permissionRepository,
   IIamUnitOfWork iamUnitOfWork)
{
   public async Task SeedAsync(
      ISeederData seederData,
      CancellationToken cancellationToken = default)
   {
      Console.WriteLine("Starting to assign permissions to roles...");
      var permissions = await permissionRepository.GetAll(cancellationToken);
      var permissionsByCode = permissions.ToDictionary(permission => permission.Code, permission => permission.Id);

      await AssignAsync(seederData.SysAdminRoleId, permissionsByCode, SystemAdminPermissions(), cancellationToken);
      await AssignAsync(seederData.OrganizationAdminRoleId, permissionsByCode, OrganizationAdminPermissions(), cancellationToken);
      await AssignAsync(seederData.UserRoleId, permissionsByCode, UserPermissions(), cancellationToken);

      Console.WriteLine("Finished assigning permissions to roles...");
      Console.WriteLine();
   }

   private async Task AssignAsync(
      Guid roleId,
      IReadOnlyDictionary<string, Guid> permissionsByCode,
      List<string> permissionCodes,
      CancellationToken cancellationToken)
   {
      var role = await roleRepository.GetByIdAsync(roleId, cancellationToken)
         ?? throw new InvalidOperationException("A seeded role was removed before permission assignment.");

      foreach (var permissionCode in permissionCodes)
      {
         if (permissionsByCode.TryGetValue(permissionCode, out var permissionId))
         {
            role.AddPermission(permissionId);
         }
      }

      await iamUnitOfWork.SaveChangesAsync(cancellationToken);
   }

   private static List<string> SystemAdminPermissions()
   {
      Console.WriteLine("Adding System Admin permissions...");
      var sysAdminPermissions = SharedRolePermissions.GetSystemAdminPermissions();

      sysAdminPermissions.AddRange(SentinelRolePermissions.GetSystemAdminPermissions());
      sysAdminPermissions.AddRange(CourierRolePermissions.GetSystemAdminPermissions());
      sysAdminPermissions.AddRange(IamRolePermissions.GetSystemAdminPermissions());
      sysAdminPermissions.AddRange(ContactsRolePermissions.GetSystemAdminPermissions());

      return sysAdminPermissions.Distinct().ToList();
   }

   private static List<string> OrganizationAdminPermissions()
   {
      Console.WriteLine("Adding Organization Admin permissions...");
      var orgAdminPermissions = SharedRolePermissions.GetOrganizationAdminPermissions();

      orgAdminPermissions.AddRange(SentinelRolePermissions.GetOrganizationAdminPermissions());
      orgAdminPermissions.AddRange(CourierRolePermissions.GetOrganizationAdminPermissions());
      orgAdminPermissions.AddRange(IamRolePermissions.GetOrganizationAdminPermissions());
      orgAdminPermissions.AddRange(ContactsRolePermissions.GetOrganizationAdminPermissions());

      return orgAdminPermissions.Distinct().ToList();
   }

   private static List<string> UserPermissions()
   { 
      Console.WriteLine("Adding User permissions...");
      var userPermissions = SharedRolePermissions.GetUserPermissions().ToList();
      userPermissions.AddRange(SentinelRolePermissions.GetUserPermissions());
      userPermissions.AddRange(CourierRolePermissions.GetUserPermissions());
      userPermissions.AddRange(IamRolePermissions.GetUserPermissions());
      userPermissions.AddRange(ContactsRolePermissions.GetUserPermissions());

      return userPermissions.Distinct().ToList();
   }
}
