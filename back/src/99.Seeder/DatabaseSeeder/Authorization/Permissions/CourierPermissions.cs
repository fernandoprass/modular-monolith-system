using Courier.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class CourierPermissions
{
   internal static IEnumerable<PermissionDefinition> Get()
   {
      List<PermissionDefinition> permissions =
      [
         new(CourierPermission.Emails.Read, "Read Emails", "Allows reading Courier emails."),
         new(CourierPermission.Emails.Write, "Create Emails", "Allows creating Courier emails."),

         new(CourierPermission.Notifications.Read, "Read Notifications", "Allows reading Courier notifications."),
         new(CourierPermission.Notifications.Write, "Update Notifications", "Allows updating Courier notification status."),

         new(CourierPermission.Templates.Read, "Read Templates", "Allows reading templates."),
         new(CourierPermission.Templates.Write, "Edit Templates", "Allows creating, updating, and deleting templates."),

         new(CourierPermission.UserPreferences.Read, "Read User Preferences", "Allows reading own Courier user preferences."),
         new(CourierPermission.UserPreferences.Write, "Edit User Preferences", "Allows updating own Courier user preferences.")
      ];

      return permissions;
   }
}
