using Shared.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class SharedPermissions
{
   internal static List<PermissionDefinition> Get()
   {
      List<PermissionDefinition> permissions =
      [
         new (SharedPermission.Parameters.MyOrganization, "Organization Settings", "Allows viewing and updating own organization settings."),
         new (SharedPermission.Parameters.Read, "Read Parameters", "Allows reading parameters."),
         new (SharedPermission.Parameters.Write, "Edit Parameters", "Allows updating parameters."),
         new (SharedPermission.Parameters.Override, "Override Parameters", "Allows overriding parameters."),
         new (SharedPermission.Parameters.Me, "User Settings", "Allows users to view and update their own settings."),

         new (SharedPermission.Lookups.Read, "Read Lookups", "Allows reading shared and own organization lookups."),
         new (SharedPermission.Lookups.Write, "Create Lookups", "Allows creating, updating, and deleting own organization lookups."),
      ]; 

      return permissions;
   }
}
