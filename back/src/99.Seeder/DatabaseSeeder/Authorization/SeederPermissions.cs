using DatabaseSeeder.Authorization.Permissions;
using IAM.Domain.Entities;
using IAM.Domain.Interfaces;
using IAM.Domain.Repositories;

namespace DatabaseSeeder.Authorization;

public class SeederPermissions(
   IPermissionRepository permissionRepository,
   IIamUnitOfWork iamUnitOfWork)
{
   private IEnumerable<Permission> _existingPermissions = [];

   public async Task SeedAsync(CancellationToken cancellationToken = default)
   {
      Console.WriteLine("Starting to add permissions...");

      _existingPermissions = await permissionRepository.GetAll(cancellationToken);

      List<PermissionDefinition> permissionsToAdd = SharedPermissions.Get();

      permissionsToAdd.AddRange(SentinelPermissions.Get());
      permissionsToAdd.AddRange(CourierPermissions.Get());
      permissionsToAdd.AddRange(IamPermissions.Get());
      permissionsToAdd.AddRange(ContactsPermissions.Get());

      foreach(var permission in permissionsToAdd)
      {
         await AddPermissionAsync(permission.Code, permission.Title, permission.Description, cancellationToken);
      }

      await iamUnitOfWork.SaveChangesAsync(cancellationToken);

      Console.WriteLine("Finished adding permissions...");
      Console.WriteLine();
   }

   private async Task AddPermissionAsync(string code, string title, string description, CancellationToken cancellationToken)
   {
      if (_existingPermissions.Any(permission => permission.Code.Equals(code, StringComparison.OrdinalIgnoreCase))) return;

      Console.WriteLine($"Permission: {code}");

      var parts = code.Split('.');
      var permission = Permission.Create(parts[0], parts[1], parts[2], title, description, isActive: true);

      await iamUnitOfWork.Permissions.AddAsync(permission, cancellationToken);
   }
}
