using Contacts.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class ContactsPermissions
{
   internal static IEnumerable<PermissionDefinition> Get()
   {
      List<PermissionDefinition> permissions =
      [
         new(ContactsPermission.People.Read, "Read People", "Allows reading people."),
         new(ContactsPermission.People.Write, "Edit People", "Allows creating, updating, and deleting people.")
      ];

      return permissions;
   }
}
