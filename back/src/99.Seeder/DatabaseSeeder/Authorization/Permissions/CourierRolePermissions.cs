using Courier.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class CourierRolePermissions
{
   internal static List<string> GetSystemAdminPermissions()
   {
      List<string> courierSystemAdminPermissions = 
      [
         CourierPermission.Emails.Read,
         CourierPermission.Emails.Write,
         CourierPermission.Notifications.Read,
         CourierPermission.Notifications.Write,
         CourierPermission.Templates.Read,
         CourierPermission.Templates.Write,
         CourierPermission.UserPreferences.Read,
         CourierPermission.UserPreferences.Write
      ];

      courierSystemAdminPermissions.AddRange(GetOrganizationAdminPermissions());

      return courierSystemAdminPermissions;
   }

   internal static List<string> GetOrganizationAdminPermissions()
   {
      List<string> courierOrgPermissions = [];

      courierOrgPermissions.AddRange(GetUserPermissions());

      return courierOrgPermissions;
   }

   internal static List<string> GetUserPermissions()
   {
      return
      [
         CourierPermission.UserPreferences.Read,
         CourierPermission.UserPreferences.Write
      ];
   }
}
