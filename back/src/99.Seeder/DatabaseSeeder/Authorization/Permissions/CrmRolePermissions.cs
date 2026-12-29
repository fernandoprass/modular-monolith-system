using Contacts.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class ContactsRolePermissions
{
   internal static IEnumerable<string> GetSystemAdminPermissions()
   {
      List<string> sysAdminPermissions = 
      [
      ];

      sysAdminPermissions.AddRange(GetOrganizationAdminPermissions());
      sysAdminPermissions.AddRange(GetUserPermissions());

      return sysAdminPermissions;
   }

   internal static IEnumerable<string> GetOrganizationAdminPermissions()
   {
      List<string> organizationPermissions =
      [
      ];

      organizationPermissions.AddRange(GetUserPermissions());

      return organizationPermissions;
   }

   internal static IEnumerable<string> GetUserPermissions()
   {
      return
      [
         ContactsPermission.People.Read,
         ContactsPermission.People.Write
      ];
   }
}
