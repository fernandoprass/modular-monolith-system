using IAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shared.Domain;
using Shared.Infrastructure.Configurations;

namespace IAM.Infrastructure.Configurations;

public class OrganizationConfiguration : BaseAuditedConfiguration<Organization>
{
   public override void Configure(EntityTypeBuilder<Organization> builder)
   {
      base.Configure(builder);
      
      builder.Property(c => c.Code).IsRequired().HasMaxLength(25);
      builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
      builder.Property(c => c.Description).HasMaxLength(1000);
      builder.Property(c => c.DefaultLanguage).IsRequired().HasDefaultValue(LanguageOptions.English).HasMaxLength(10);
      builder.Property(c => c.IsActive).IsRequired().HasDefaultValue(true);
      builder.Property(c => c.CountryLkpId).IsRequired();
   }
}