using Contacts.Domain;
using Shared.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class SharedRolePermissions
{
   internal static List<string> GetSystemAdminPermissions()
   {
      List<string> sysAdminPermissions =
      [
         SharedPermission.Parameters.Read,
         SharedPermission.Parameters.Write,
         SharedPermission.Parameters.Override         
      ];

      sysAdminPermissions.AddRange(GetOrganizationAdminPermissions());
      sysAdminPermissions.AddRange(GetUserPermissions());

      return sysAdminPermissions;
   }

   internal static List<string> GetOrganizationAdminPermissions()
   {
      List<string> organizationPermissions =
      [
         SharedPermission.Lookups.Read,
         SharedPermission.Lookups.Write,

         SharedPermission.Parameters.Override,
         SharedPermission.Parameters.MyOrganization
      ];

      organizationPermissions.AddRange(GetUserPermissions());

      return organizationPermissions;
   }

   internal static IEnumerable<string> GetUserPermissions()
   {
      return
      [
         SharedPermission.Parameters.Me
      ];
   }
}
