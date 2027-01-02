namespace Shared.Infrastructure.QueryRepositories;

/// <summary>Builds literal search patterns for PostgreSQL ILIKE with an explicit escape character.</summary>
public static class SearchPattern
{
   public const string EscapeCharacter = "\\";

   public static string Contains(string value) => "%" + Escape(value) + "%";
   public static string StartsWith(string value) => Escape(value) + "%";
   public static string EndsWith(string value) => "%" + Escape(value);

   private static string Escape(string value) =>
      value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
