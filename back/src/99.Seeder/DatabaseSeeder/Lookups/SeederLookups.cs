using Shared.Domain.Catalogs;
using DatabaseSeeder.Lookups.Definitions;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;
using Shared.Infrastructure;
using Shared.Infrastructure.Repositories;
using Shared.Infrastructure.UoW;

namespace DatabaseSeeder.Lookups;

internal class SeederLookups(SharedDbContext dbContext, IUserContext userContext)
{
   public async Task SeedAsync(CancellationToken cancellationToken = default)
   {
      Console.WriteLine("Starting to add lookup items...");

      // Share the API's transaction lock so simultaneous runs cannot add duplicates.
      var repository = new LookupRepository(dbContext, LookupTypeCatalog.Default);
      await using var transaction = await repository.BeginWriteAsync(cancellationToken);
      var unitOfWork = new UnitOfWork<SharedDbContext>(dbContext, userContext);

      var itemSeeder = new SeederLookupItems(dbContext);
      var definitions = LookupDefinitions.CreateAll();
      foreach (var definition in definitions)
      {
         var parentDetails = definition.ParentType == null
            ? string.Empty
            : $" (parent: {definition.ParentType}/{definition.ParentCode})";
         Console.WriteLine($"Seeding lookup '{definition.Type}'{parentDetails}: {definition.Items.Count} items...");

         var type = LookupTypeCatalog.Default.Find(definition.Type);
         if (type == null || type.ParentType != definition.ParentType)
            throw new InvalidOperationException($"Invalid lookup seed type or parent for '{definition.Type}'.");

         var parentId = await ResolveParentIdAsync(definition, cancellationToken);
         await itemSeeder.SeedAsync(type, parentId, definition.Items, cancellationToken);

         // Persist parents before resolving them for subsequent definitions.
         await unitOfWork.SaveChangesAsync(cancellationToken);
         Console.WriteLine($"Finished lookup '{definition.Type}'{parentDetails}: {definition.Items.Count} items.");
      }
      await transaction.CommitAsync(cancellationToken);

      Console.WriteLine($"Finished seeding {definitions.Sum(x => x.Items.Count)} lookup items.");
      Console.WriteLine();
   }

   private async Task<Guid?> ResolveParentIdAsync(
      LookupSeedDefinition definition, CancellationToken cancellationToken = default)
   {
      if (definition.ParentType == null && definition.ParentCode == null) return null;

      if (string.IsNullOrWhiteSpace(definition.ParentType) || string.IsNullOrWhiteSpace(definition.ParentCode))
         throw new InvalidOperationException($"Lookup seed '{definition.Type}' requires both parent type and code.");

      var parentId = await dbContext.Lookups
         .Where(x => x.Type == definition.ParentType && x.Code == definition.ParentCode && x.OrganizationId == null)
         .Select(x => (Guid?)x.Id)
         .SingleOrDefaultAsync(cancellationToken);

      return parentId ?? throw new InvalidOperationException(
         $"Lookup seed '{definition.Type}' requires parent '{definition.ParentType}/{definition.ParentCode}' to be seeded first.");
   }
}
