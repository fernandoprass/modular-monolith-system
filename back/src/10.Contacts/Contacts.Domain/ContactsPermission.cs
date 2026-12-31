namespace Contacts.Domain;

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
