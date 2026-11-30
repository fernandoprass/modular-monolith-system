using DatabaseSeeder.Lookups.Definitions;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Infrastructure;

namespace DatabaseSeeder.Lookups;

internal class SeederLookupTypes(SharedDbContext dbContext)
{
   public async Task SeedAsync(CancellationToken cancellationToken = default)
   {
      foreach (var definition in LookupTypeDefinitions.CreateAll())
      {
         await SaveAsync(definition, cancellationToken);
      }
   }

   private async Task SaveAsync(LookupType definition, CancellationToken cancellationToken = default)
   {
      var existing = await dbContext.LookupTypes.SingleOrDefaultAsync(x => x.Type == definition.Type, cancellationToken);
      if (existing == null)
         await dbContext.LookupTypes.AddAsync(definition, cancellationToken);
      else
         dbContext.Entry(existing).CurrentValues.SetValues(definition);

      // Definitions are maintained by seed data. Save the parent before its child.
      await dbContext.SaveChangesAsync(cancellationToken);
   }
}
