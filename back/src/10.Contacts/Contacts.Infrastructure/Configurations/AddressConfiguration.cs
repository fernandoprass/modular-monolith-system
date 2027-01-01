using Contacts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Infrastructure.Configurations;

namespace Contacts.Infrastructure.Configurations;

public sealed class AddressConfiguration : BaseAuditedConfiguration<Address>
{
   public override void Configure(EntityTypeBuilder<Address> builder)
   {
      base.Configure(builder);
      builder.Property(item => item.Street).HasMaxLength(200).IsRequired();
      builder.Property(item => item.Number).HasMaxLength(20).IsRequired();
      builder.Property(item => item.Complement).HasMaxLength(200);
      builder.Property(item => item.PostalCode).HasMaxLength(20).IsRequired();
      builder.Property(item => item.CountryLkpId).IsRequired();
      builder.Property(item => item.CountrySubdivisionLkpId).IsRequired();
      builder.Property(item => item.CityLkpId).IsRequired();

      builder.HasIndex(p => p.PersonId).IsUnique();

      builder.HasOne(p => p.Person)
       .WithMany(c => c.Addresses)
       .HasForeignKey(u => u.PersonId)
       .OnDelete(DeleteBehavior.NoAction);
   }
}
