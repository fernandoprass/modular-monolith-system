using Contacts.Domain.ValueObjects;

namespace Contacts.Domain;

public static class ContactsConst
{
   public static class Logger
   {
      public static class Feature
      {
         public const string People = "people";
         public const string Addresses = "addresses";
      }
   }
   public static class System
   {
      public const string ModuleName = "Contacts";
      public const string Route = "contacts";
   }
   public static class Database
   {
      public const string ConnectionString = "ContactsDb";
      public const string Schema = "contacts";
   }

   public static class Entity
   {
      public const string Address = nameof(Entities.Address);
      public const string Person = nameof(Entities.Person);
   }

   public static class Message
   {
      public static class Variable
      {
         public const string Address = "address";
         public const string DocumentType = "documentType";
         public const string DocumentNumber = "documentNumber";
         public const string Person = "person";

      }
   }
}
