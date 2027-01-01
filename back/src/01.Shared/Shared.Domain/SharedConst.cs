namespace Shared.Domain;

public static partial class SharedConst
{
   public static class Database
   {
      public const string ConnectionString = "SharedDb";
      public const string Schema = "shared";

      public static class PostgreSQL
      {
         public const string TextType = "text";
         public const string UuidType = "uuid";
         public const string CurrentTimeStamp = "CURRENT_TIMESTAMP";
      }
   }

   public static class Entity
   {
      public const string LookupType = nameof(LookupType);
      public const string Lookup = nameof(Entities.Lookup);
      public const string Parameter = nameof(Entities.Parameter);
      public const string ParameterOverride = nameof(Entities.ParameterOverride);
   }

   public static class Event
   {
      public const int Version = 1;

      public static class Name
      {
         public const string AuditLogRequested = "sentinel.audit-log.requested";
         public const string SystemLogRequested = "sentinel.system-log.requested";
         public const string UserMessageRequested = "courier.message.requested";
         public const string NotificationRequested = "courier.notification.requested";
      }
   }

   public static class Message
   {
      public static class Variable
      {
         public const string Entity = "entity";
         public const string Group = "group";
         public const string Language = "language";
         public const string Module = "module";
         public const string Name = "name";
         public const string Number = "number";
         public const string TypeName = "typeName";
         public const string Parameter = "parameter";
      }
   }

   public static class HtmlSanitizer
   {
      // Stricter than the HtmlSanitizer package defaults.
      // Used for email templates and user-visible HTML.
      public static readonly IReadOnlyCollection<string> AllowedTags =
      [
         "a",
         "b",
         "blockquote",
         "br",
         "div",
         "em",
         "h1",
         "h2",
         "h3",
         "h4",
         "h5",
         "h6",
         "hr",
         "i",
         "img",
         "li",
         "ol",
         "p",
         "span",
         "strong",
         "table",
         "tbody",
         "td",
         "th",
         "thead",
         "tr",
         "u",
         "ul"
      ];

      public static readonly IReadOnlyCollection<string> AllowedAttributes =
      [
         "alt",
         "colspan",
         "height",
         "href",
         "rel",
         "rowspan",
         "src",
         "style",
         "target",
         "title",
         "width"
      ];

      public static readonly IReadOnlyCollection<string> AllowedSchemes =
      [
         "http",
         "https",
         "mailto",
         "tel",
         "cid"
      ];

      public static readonly IReadOnlyCollection<string> UriAttributes =
      [
         "href",
         "src"
      ];
   }

   public static class Logger
   {
      public static class Feature
      {
         public const string Lookups = "lookups";
         public const string Parameters = "parameters";
         public const string Security = "security";
      }

      public static class Action
      {
         public const string Create = "create";
         public const string Delete = "delete";
         public const string DeleteOverride = "delete-override";
         public const string SaveOverride = "save-override";
         public const string Update = "update";
         public const string UnauthorizedResourceAccess = "unauthorized-resource-access";
      }
   }

   public static class Pagination
   {
      public const int DefaultPageNumber = 1;
      public const int DefaultPageSize = 25;
      public const int MaxPageSize = 200;
   }

   public static class Lookup
   {
      public const string Country = "country";
      public const string CountrySubdivision = "country-subdivision";

      public const int TypeMaxLength = 100;
      public const int CodeMaxLength = 100;
      public const int ValueMaxLength = 500;
      public const int LanguageMaxLength = 35;
   }

   public static class Redis
   {
      public const string ConnectionString = "Redis";
      public const string EventFieldName = "event";

      public const string AuditLogEventsStream = "audit-log-events";
      public const string SystemLogEventsStream = "system-log-events";
      public const string UserMessageEventsStream = "courier-message-requests";
      public const string CacheKeyPrefixForParameter = "param:";
   }

   public class Security
   {
      public static class Claim
      {
         public const string OrganizationId = "organizationId";
         public const string IsSystemAdmin = "isSystemAdmin";
         public const string IsSupportUser = "isSupportUser";
         public const string IsOrganizationAdmin = "isOrganizationAdmin";
         public const string Issuer = "IAM.API";
         public const string Audience = "IAM.Client";
         public const string Language = "language";
         public const string Role = "role";
      }
   }

   public static class System
   {
      public const string ModuleName = "Shared";
      public const string DefaultLanguage = "en-US";
   }
}
