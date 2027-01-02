using Shared.Domain;
using Shared.Domain.Entities;
using Shared.Domain.Interfaces;

namespace IAM.Domain.Entities;
public class User : EntityAudited, IOrganizationOwned
{
   public string Name { get; set; } = string.Empty;
   public string Email { get; set; } = string.Empty;
   public string PasswordHash { get; set; } = string.Empty;
   public bool IsActive { get; set; } = true;
   public bool IsSystemAdmin { get; set; } = false;
   public bool IsSupportUser { get; set; } = false;
   public bool IsOrganizationAdmin { get; set; } = false;
   public int NumFailedLoginAttempts { get; set; } = 0;
   public DateTime? EmailVerifiedAt { get; set; }
   public DateTime? LastLoginAt { get; set; }
   public DateTime? PasswordExpiresAt { get; set; }
   public DateTime? LockedOutUntil { get; set; }
   public string Language { get; set; } = LanguageOptions.English;
   public Guid OrganizationId { get; set; }
   public Organization Organization { get; set; } = null!;

   private readonly List<UserRole> _userRoles = new();
   public IReadOnlyCollection<UserRole> UserRoles => _userRoles.AsReadOnly();

   private User() { }

   public static User Create(string name, string email, string passwordHash, DateTime passwordExpiresAt, string language, Guid organizationId)
   {
      return new User
      {
         Id = Guid.CreateVersion7(),
         Name = name,
         Email = email.ToLower().Trim(),
         PasswordHash = passwordHash,
         PasswordExpiresAt = passwordExpiresAt,
         IsActive = true,
         IsSystemAdmin = false,
         IsOrganizationAdmin = false,
         NumFailedLoginAttempts = 0,
         Language = LanguageOptions.Normalize(language),
         OrganizationId = organizationId
      };
   }

   public static User CreateOrganizationAdmin(string name, string email, string passwordHash, DateTime passwordExpiresAt, bool isOrganizationAdmin, string language, Guid organizationId)
   {
      var user = User.Create(name, email, passwordHash, passwordExpiresAt, language, organizationId);

      user.IsOrganizationAdmin = isOrganizationAdmin;

      return user;
   }

   public void Update(string name, bool isActive, string language)
   {
      Name = name;
      IsActive = isActive;
      Language = LanguageOptions.Normalize(language);
   }

   public void UpdatePassword(string newPasswordHash, DateTime expiresAt)
   {
      PasswordHash = newPasswordHash;
      PasswordExpiresAt = expiresAt;
   }

   public void UpdateOrganizationAdmin(bool isOrganizationAdmin)
   {
      IsOrganizationAdmin = isOrganizationAdmin;
   }

   public void UpdateSupportUser(bool isSupportUser)
   {
      IsSupportUser = isSupportUser;
   }

   public void RegisterLastSuccessfullyLogin(DateTime utcNow)
   {
      LastLoginAt = utcNow;
      NumFailedLoginAttempts = 0;
      LockedOutUntil = null;
   }

   public void RegisterFailedLoginAttempt(int maxFailedAttempts, int lockoutMinutes, DateTime utcNow)
   {
      NumFailedLoginAttempts++;

      if (NumFailedLoginAttempts >= maxFailedAttempts)
      {
         LockedOutUntil = utcNow.AddMinutes(lockoutMinutes);
      }
   }

   public void AddRole(Guid roleId, DateTime startsAt, DateTime? expiresAt)
   {
      if (!_userRoles.Any(ur => ur.RoleId == roleId))
      {
         _userRoles.Add(UserRole.Create(Id, roleId, startsAt, expiresAt));
      }
   }

   public void RemoveRole(Guid roleId)
   {
      var role = _userRoles.FirstOrDefault(ur => ur.RoleId == roleId);
      if (role != null)
      {
         _userRoles.Remove(role);
      }
   }

   public void ClearRoles() => _userRoles.Clear();
}
