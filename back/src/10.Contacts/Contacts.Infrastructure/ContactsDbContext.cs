using Contacts.Domain;
using Contacts.Domain.Entities;
using Contacts.Infrastructure.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Contacts.Infrastructure;

public sealed class ContactsDbContext(DbContextOptions<ContactsDbContext> options) : DbContext(options)
{
   public DbSet<Contacts.Domain.Entities.Address> Addresses { get; set; }
   public DbSet<Person> People { get; set; }
   protected override void OnModelCreating(ModelBuilder modelBuilder)
   {
      base.OnModelCreating(modelBuilder);
      modelBuilder.HasDefaultSchema(ContactsConst.Database.Schema);

      modelBuilder.ApplyConfiguration(new PersonConfiguration());
      modelBuilder.ApplyConfigurationsFromAssembly(typeof(ContactsDbContext).Assembly);
   }
}
