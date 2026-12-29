using Sentinel.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class SentinelPermissions
{
   internal static List<PermissionDefinition> Get()
   {
      List<PermissionDefinition> permissions =
      [
         new (SentinelPermission.AuditLogs.Read, "Read Audit Logs", "Allows reading Sentinel audit logs."),
         new (SentinelPermission.SystemLogs.Read, "Read System Logs", "Allows reading Sentinel system logs.")
      ];

      return permissions;
   }
}
