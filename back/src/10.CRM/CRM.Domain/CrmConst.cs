namespace CRM.Domain;

public static class CrmConst
{
   public static class System
   {
      public const string ModuleName = "CRM";
      public const string Route = "crm";
   }
   public static class Database
   {
      public const string ConnectionString = "CrmDb";
      public const string Schema = "crm";
   }

   public static class Entity
   {
      //public const string Address = nameof(Entities.Address);
      //public const string DocumentType = nameof(Entities.DocumentType);
      public const string Person = nameof(Entities.Person);
   }

   public static class Message
   {
      public static class Variable
      {
         public const string DocumentNumber = "documentNumber";
         public const string Person = "person";

      }
   }
}