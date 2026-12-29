using Sentinel.Domain;

namespace DatabaseSeeder.Authorization.Permissions;

internal static class SentinelRolePermissions
{
   internal static IEnumerable<string> GetSystemAdminPermissions()
   {
      var sentinelSytemAdminPermissions = new List<string>
      {
         SentinelPermission.AuditLogs.Read,
         SentinelPermission.SystemLogs.Read
      };

      sentinelSytemAdminPermissions.AddRange(GetOrganizationAdminPermissions());

      return sentinelSytemAdminPermissions;
   }

   internal static IEnumerable<string> GetOrganizationAdminPermissions()
   {
      List<string> sentinelOrgPermissions = [];

      sentinelOrgPermissions.AddRange(GetUserPermissions());

      return sentinelOrgPermissions;
   }

   internal static IEnumerable<string> GetUserPermissions()
   {
      return [];
   }
}
