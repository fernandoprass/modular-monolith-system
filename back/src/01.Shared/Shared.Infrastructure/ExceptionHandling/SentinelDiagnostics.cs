using Npgsql;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Shared.Infrastructure.ExceptionHandling;

internal static class SentinelDiagnostics
{
   private const int MaxDepth = 5;
   private const int MaxFrames = 32;

   public static string? Capture(Exception exception, Dictionary<string, object> properties)
   {
      var causes = new List<object>();
      var frames = new List<string>();
      Exception? current = exception;
      for (var depth = 0; current != null && depth < MaxDepth; depth++, current = current.InnerException)
      {
         var type = current.GetType().Name;
         causes.Add(new { type, message = DiagnosticMessage(current) });

         if (current is PostgresException postgres)
         {
            if (Regex.IsMatch(postgres.SqlState, @"\A[A-Z0-9]{5}\z"))
            {
               properties["sqlState"] = postgres.SqlState;
            }

            if (postgres.ConstraintName is { } constraint &&
                Regex.IsMatch(constraint, @"\A[a-zA-Z_][a-zA-Z0-9_]{0,62}\z"))
            {
               properties["constraintName"] = constraint;
            }
         }

         // Reconstruct frames without arguments, source paths or exception text.
         foreach (var frame in new StackTrace(current, false).GetFrames().Take(MaxFrames))
         {
            var method = frame.GetMethod();
            if (method?.DeclaringType is { } owner)
            {
               frames.Add($"{type} at {owner.FullName}.{method.Name}");
            }
         }
      }

      properties["causes"] = causes;
      return frames.Count == 0 ? null : string.Join(Environment.NewLine, frames);
   }

   private static string DiagnosticMessage(Exception exception)
   {
      // Driver messages may include row data, SQL and connection details.
      if (exception is PostgresException postgres)
      {
         return postgres.SqlState switch
         {
            PostgresErrorCodes.ForeignKeyViolation => "Foreign key violation.",
            PostgresErrorCodes.UniqueViolation => "Unique constraint violation.",
            PostgresErrorCodes.NotNullViolation => "Required column was null.",
            PostgresErrorCodes.CheckViolation => "Check constraint violation.",
            _ => "PostgreSQL operation failed."
         };
      }

      if (exception is System.Data.Common.DbException)
      {
         return "Database operation failed.";
      }

      // Only reviewed constant text may pass through. Arbitrary values can be
      // credentials even when there is no label, URL or recognizable token format.
      return exception.Message switch
      {
         "Invalid override type" or
         "JWT secret is required." or
         "Shared database connection string is required." or
         "Sentinel MongoDB connection string is required." or
         "Courier MongoDB connection string is required." or
         "Redis connection string is required for distributed cache." or
         "Redis connection string is required for Sentinel consumers." or
         "Redis connection string is required for Courier." or
         "The parameter Key must follow the format 'Module.Group.Key'" or
         "Sequence contains no matching element" or
         "Sequence contains no elements" or
         "Sequence contains more than one element" or
         "Object reference not set to an instance of an object." or
         "An error occurred while saving the entity changes. See the inner exception for details."
            => exception.Message,
         _ when exception is InvalidDataException => "Invalid data. Value omitted.",
         _ when exception is KeyNotFoundException => "Key not found. Value omitted.",
         _ => "[redacted]"
      };
   }
}
