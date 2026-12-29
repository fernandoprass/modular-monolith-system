using IAM.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class IamPermissions
{
   internal static IEnumerable<PermissionDefinition> Get()
   {
      List<PermissionDefinition> permissions =
      [
         new(IamPermission.Organizations.Read, "Read Organizations", "Allows reading organizations."),
         new(IamPermission.Organizations.Write, "Edit Organizations", "Allows creating, updating, and deleting organizations."),

         new(IamPermission.OrganizationProfile.Read, "Read Own Organization Profile", "Allows viewing own organization profile."),
         new(IamPermission.OrganizationProfile.Write, "Update Own Organization Profile", "Allows updating own organization profile."),
         new(IamPermission.OrganizationProfile.Delete, "Delete Own Organization Profile", "Allows deleting own organization profile."),

         new(IamPermission.Permissions.Read, "Read Permissions", "Allows reading permissions."),
         new(IamPermission.Permissions.Write, "Edit Permissions", "Allows updating permissions."),
         new(IamPermission.Permissions.Assign, "Assign Permissions", "Allows assigning permissions to roles."),

         new(IamPermission.Roles.Read, "List Roles", "Allows reading roles."),
         new(IamPermission.Roles.Write, "Edit Roles", "Allows creating, updating, and deleting roles."),
         new(IamPermission.Roles.Assign, "Assign Roles", "Allows assigning roles to users."),

         new(IamPermission.Users.Read, "Read Users", "Allows reading users."),
         new(IamPermission.Users.Write, "Edit Users", "Allows creating, updating, and deleting users."),
         new(IamPermission.Users.UpdateOrganizationAdmin, "Update User Organization Admin", "Allows updating the user organization admin flag."),
         new(IamPermission.Users.UpdateSupportUser, "Update Support User", "Allows updating the support user flag."),

         new(IamPermission.UserProfile.Read, "View Own Profile", "Allows users to view their own profile."),
         new(IamPermission.UserProfile.Write, "Update Own Profile", "Allows users to update their own profile."),
         new(IamPermission.UserProfile.Delete, "Delete Own Profile", "Allows users to delete their own profile."),
         new(IamPermission.UserProfile.ViewAccess, "View Own Roles and Permissions", "Allows users to view their own roles and permissions."),
      ];

      return permissions;
   }
}
