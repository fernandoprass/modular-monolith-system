namespace Shared.Domain;

public static class SharedPermission
{
   private const string Module = "shared";

   public static class Lookups
   {
      private const string Resource = "lookups";
      public const string Read = $"{Module}.{Resource}.read";
      public const string Write = $"{Module}.{Resource}.write";
   }

   public static class Parameters
   {
      private const string Resource = "parameters";
      public const string Read = $"{Module}.{Resource}.read";
      public const string Write = $"{Module}.{Resource}.write";
      public const string Override = $"{Module}.{Resource}.override";
      public const string Me = $"{Module}.{Resource}.me";
      public const string MyOrganization = $"{Module}.{Resource}.myorganization";
   }
}
