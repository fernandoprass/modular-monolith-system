using IAM.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class IamRolePermissions
{
   internal static IEnumerable<string> GetSystemAdminPermissions()
   {
      List<string> sysAdminPermissions = [
         IamPermission.Organizations.Read,
         IamPermission.Organizations.Write,

         IamPermission.Permissions.Write,

         IamPermission.Users.UpdateSupportUser,
   ];

      sysAdminPermissions.AddRange(GetOrganizationAdminPermissions());
      sysAdminPermissions.AddRange(GetUserPermissions());

      return sysAdminPermissions;
   }

   internal static IEnumerable<string> GetOrganizationAdminPermissions()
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

      organizationPermissions.AddRange(GetUserPermissions());

      return organizationPermissions;
   }

   internal static IEnumerable<string> GetUserPermissions()
   {
      return
      [
         IamPermission.UserProfile.Read,
         IamPermission.UserProfile.Write,
         IamPermission.UserProfile.Delete,
         IamPermission.UserProfile.ViewAccess,
      ];
   }
}
