namespace Contacts.Domain;

// Add approved permission codes here and register them in the database seeder.
public static class ContactsPermission
{
   private const string Module = "contacts";

   public static class People
   {
      private const string Resource = "people";
      public const string Read = $"{Module}.{Resource}.read";
      public const string Write = $"{Module}.{Resource}.write";
   }
}
