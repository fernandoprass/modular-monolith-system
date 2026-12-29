using CRM.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class CrmPermissions
{
   internal static IEnumerable<PermissionDefinition> Get()
   {
      List<PermissionDefinition> permissions =
      [
         new(CrmPermission.People.Read, "Read People", "Allows reading people."),
         new(CrmPermission.People.Write, "Edit People", "Allows creating, updating, and deleting people.")
      ];

      return permissions;
   }
}
