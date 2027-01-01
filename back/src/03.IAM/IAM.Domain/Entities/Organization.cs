using Shared.Domain;
using Shared.Domain.Entities;

namespace IAM.Domain.Entities;

public class Organization : EntityAudited
{
   public required string Code { get; set; }
   public required string Name { get; set; }
   public string? Description { get; set; }
   public string DefaultLanguage { get; set; } = LanguageOptions.English;
   public bool IsActive { get; set; } = true;
   public required Guid CountryLkpId { get; set; }


   // Navigation property
   public ICollection<User> Users { get; set; } = new List<User>();

   public ICollection<Role> Roles { get; set; } = new List<Role>();

   public static Organization Create(string code, string name, string? description, string defaultLanguage, Guid countryLkpId)
   {
      return new Organization
      {
         Id = Guid.CreateVersion7(),
         Code = code,
         Name = name,
         Description = description,
         DefaultLanguage = LanguageOptions.Normalize(defaultLanguage),
         CountryLkpId = countryLkpId,
         IsActive = true,
      };
   }

   public void Update(string code)
   {
      Code = code;
   }

   public void Update(string name, string? description, bool isActive, string defaultLanguage, Guid countryLkpId)
   {
      Name = name;
      Description = description;
      IsActive = isActive;
      DefaultLanguage = LanguageOptions.Normalize(defaultLanguage);
      CountryLkpId = countryLkpId;
   }
}