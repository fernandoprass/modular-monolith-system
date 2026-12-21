using DatabaseSeeder.Interfaces;
using DatabaseSeeder.Parameters;
using IAM.Domain.Repositories;
using Shared.Infrastructure;

namespace DatabaseSeeder;

public class SeederParameters(ISeederData seederData, SharedDbContext dbContext, IRoleRepository roleRepository)
{
   public async Task SeedAsync(CancellationToken cancellationToken = default)
   {
      Console.WriteLine("Starting to add parameters...");

      await new SeederParametersIam(seederData, dbContext, roleRepository).SeedAsync(cancellationToken);
      await new SeederParametersCourier(dbContext).SeedAsync(cancellationToken);

      await dbContext.SaveChangesAsync(cancellationToken);

      Console.WriteLine("Finished adding parameters...");
      Console.WriteLine();
   }
}
