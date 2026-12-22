using Courier.Domain;
using DatabaseSeeder.Interfaces;
using IAM.Domain;
using IAM.Domain.Interfaces;
using IAM.Domain.Repositories;
using Sentinel.Domain;
using Shared.Domain;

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

      iamUnitOfWork.Roles.Update(role);
      await iamUnitOfWork.SaveChangesAsync(cancellationToken);
   }

   private static List<string> SystemAdminPermissions()
   {
      Console.WriteLine("Adding System Admin permissions...");
      var sysAdminPermissions = GetIamSystemAdminPermissions();
      sysAdminPermissions.AddRange(GetSentinelSystemAdminPermissions());
      sysAdminPermissions.AddRange(GetCourierSystemAdminPermissions());
      sysAdminPermissions.AddRange(GetSharedAdminPermissions());

      sysAdminPermissions.Add(SharedPermission.Parameters.Write);

      return sysAdminPermissions.Distinct().ToList();
   }

   private static List<string> OrganizationAdminPermissions()
   {
      Console.WriteLine("Adding Organization Admin permissions...");
      var orgAdminPermissions = GetIamOrganizationAdminPermissions();
      orgAdminPermissions.AddRange(GetSentinelOrganizationAdminPermissions());
      orgAdminPermissions.AddRange(GetCourierOrganizationAdminPermissions());
      orgAdminPermissions.AddRange(GetSharedAdminPermissions());

      return orgAdminPermissions.Distinct().ToList();
   }

   private static List<string> UserPermissions()
   { 
      Console.WriteLine("Adding User permissions...");
      var userPermissions = GetIamUserPermissions().ToList();
      userPermissions.AddRange(GetSentinelUserPermissions());
      userPermissions.AddRange(GetCourierUserPermissions());
      userPermissions.Add(SharedPermission.Lookups.Read);
      userPermissions.Add(SharedPermission.Parameters.Me);

      return userPermissions.Distinct().ToList();
   }

   private static List<string> GetSharedAdminPermissions() =>
      [SharedPermission.Lookups.Read, SharedPermission.Lookups.Create, SharedPermission.Lookups.Update, SharedPermission.Lookups.Delete,
       SharedPermission.Parameters.Read, SharedPermission.Parameters.Override, SharedPermission.Parameters.Me,
       SharedPermission.Parameters.MyOrganization];

   #region Sentinel Permissions
   private static List<string> GetSentinelSystemAdminPermissions()
   {
      var sentinelSytemAdminPermissions = new List<string>
      {
         SentinelPermission.AuditLogs.Read,
         SentinelPermission.SystemLogs.Read
      };

      sentinelSytemAdminPermissions.AddRange(GetSentinelOrganizationAdminPermissions());

      return sentinelSytemAdminPermissions;
   }

   private static List<string> GetSentinelOrganizationAdminPermissions()
   {
      List<string> sentinelOrgPermissions = [ ];

      sentinelOrgPermissions.AddRange(GetSentinelUserPermissions());

      return sentinelOrgPermissions;
   }

   private static List<string> GetSentinelUserPermissions()
   {
      return [];
   }
   #endregion

   #region Iam Permissions
   private static List<string> GetIamSystemAdminPermissions()
   {
      List<string> sysAdminPermissions = [
         IamPermission.Organizations.Read,
         IamPermission.Organizations.Write,

         IamPermission.Permissions.Write,

         IamPermission.Users.UpdateSupportUser,
      ];

      sysAdminPermissions.AddRange(GetIamOrganizationAdminPermissions());
      sysAdminPermissions.AddRange(GetIamUserPermissions());

      return sysAdminPermissions;
   }

   private static List<string> GetIamOrganizationAdminPermissions()
   {
      List<string> organizationPermissions =
      [
         IamPermission.OrganizationProfile.Read,
         IamPermission.OrganizationProfile.Write,
         IamPermission.OrganizationProfile.Delete,

         IamPermission.Roles.Read,
         IamPermission.Roles.Write,
         IamPermission.Roles.Assign,

         IamPermission.Permissions.Read,
         IamPermission.Permissions.Assign,

         IamPermission.Users.Read,
         IamPermission.Users.Write,
         IamPermission.Users.UpdateOrganizationAdmin
      ];

      organizationPermissions.AddRange(GetIamUserPermissions());

      return organizationPermissions;
   }

   private static IEnumerable<string> GetIamUserPermissions()
   {
      return
      [
         IamPermission.UserProfile.Read,
         IamPermission.UserProfile.Write,
         IamPermission.UserProfile.Delete,
         IamPermission.UserProfile.ViewAccess,
      ];
   }
   #endregion

   #region Courier Permissions
   private static List<string> GetCourierSystemAdminPermissions()
   {
      var courierSystemAdminPermissions = new List<string>
      {
         CourierPermission.Emails.Read,
         CourierPermission.Emails.Write,
         CourierPermission.Notifications.Read,
         CourierPermission.Notifications.Write,
         CourierPermission.Templates.Read,
         CourierPermission.Templates.Write,
         CourierPermission.UserPreferences.Read,
         CourierPermission.UserPreferences.Write
      };

      courierSystemAdminPermissions.AddRange(GetCourierOrganizationAdminPermissions());

      return courierSystemAdminPermissions;
   }

   private static List<string> GetCourierOrganizationAdminPermissions()
   {
      List<string> courierOrgPermissions =[];

      courierOrgPermissions.AddRange(GetCourierUserPermissions());

      return courierOrgPermissions;
   }

   private static List<string> GetCourierUserPermissions()
   {
      return
      [
         CourierPermission.UserPreferences.Read,
         CourierPermission.UserPreferences.Write
      ];
   }
   #endregion
}
