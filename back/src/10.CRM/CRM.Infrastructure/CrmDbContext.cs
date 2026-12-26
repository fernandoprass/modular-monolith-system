using CRM.Domain;
using Microsoft.EntityFrameworkCore;

namespace CRM.Infrastructure;

public sealed class CrmDbContext(DbContextOptions<CrmDbContext> options) : DbContext(options)
{
   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
      base.OnModelCreating(modelBuilder);
      modelBuilder.HasDefaultSchema(CrmConst.Database.Schema);
      modelBuilder.ApplyConfigurationsFromAssembly(typeof(CrmDbContext).Assembly);
   }
}
