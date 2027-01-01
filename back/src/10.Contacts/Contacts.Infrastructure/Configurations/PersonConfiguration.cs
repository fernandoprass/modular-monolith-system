using Contacts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Infrastructure.Configurations;

namespace Contacts.Infrastructure.Configurations;

public class PersonConfiguration : BaseAuditedConfiguration<Person>
{
   public override void Configure(EntityTypeBuilder<Person> builder)
   {
      base.Configure(builder);
      builder.Property(p => p.Type).IsRequired();
      builder.Property(p => p.Name).IsRequired().HasMaxLength(100);
      builder.Property(p => p.DocumentType).IsRequired();
      builder.Property(p => p.DocumentNumber).IsRequired().HasMaxLength(20);
      builder.Property(p => p.Phone).HasMaxLength(20);
      builder.Property(p => p.Email).HasMaxLength(256);
      builder.Property(p => p.OrganizationId).IsRequired();

      builder.HasIndex(p => new { p.OrganizationId, p.DocumentType });
      builder.HasIndex(p => new { p.OrganizationId, p.Name });
   }
}