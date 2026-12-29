namespace CRM.Domain;

// Add approved permission codes here and register them in the database seeder.
public static class CrmPermission
{
   private const string Module = "crm";

   public static class People
   {
      private const string Resource = "people";
      public const string Read = $"{Module}.{Resource}.read";
      public const string Write = $"{Module}.{Resource}.write";
   }
}
