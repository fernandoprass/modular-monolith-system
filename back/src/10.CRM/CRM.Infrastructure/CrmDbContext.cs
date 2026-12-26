using CRM.Domain;
using CRM.Domain.Entities;
using CRM.Infrastructure.Configurations;
using Microsoft.EntityFrameworkCore;

namespace CRM.Infrastructure;

public sealed class CrmDbContext(DbContextOptions<CrmDbContext> options) : DbContext(options)
{
   public DbSet<Person> People { get; set; }
   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
      base.OnModelCreating(modelBuilder);
      modelBuilder.HasDefaultSchema(CrmConst.Database.Schema);

      modelBuilder.ApplyConfiguration(new PersonConfiguration());
      modelBuilder.ApplyConfigurationsFromAssembly(typeof(CrmDbContext).Assembly);
   }
}
