using IAM.Application.Contracts;
using IAM.Domain;
using IAM.Domain.DTOs;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using IAM.Domain.Entities;
using IAM.Domain.Interfaces;
using IAM.Domain.Mappers;
using IAM.Domain.Messages;
using IAM.Domain.QueryRepositories;
using Isopoh.Cryptography.Argon2;
using Myce.Extensions;
using Myce.Response;
using Shared.Application.Contracts;
using Shared.Application.Services;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Enums;
using Shared.Domain.Messages;

namespace IAM.Application.Services;

public class UserService(
    IIamUnitOfWork iamUnitOfWork,
    IParameterService parameterService,
    IRoleService roleService,
    IUserContext userContext,
    IUserValidator userValidator,
    IUserQueryRepository userQueryRepository,
    IIamEventPublisher eventPublisher,
    IEventLogger eventLogger) : BaseService(userContext, eventLogger), IUserService
{
   private readonly IIamUnitOfWork _iamUnitOfWork = iamUnitOfWork;
   private readonly IParameterService _parameterService = parameterService;
   private readonly IRoleService _roleService = roleService;
   private readonly IUserValidator _userValidator = userValidator;
   private readonly IUserQueryRepository _userQueryRepository = userQueryRepository;
   private readonly IIamEventPublisher _eventPublisher = eventPublisher;

   public async Task<UserDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var user = await _userQueryRepository.GetByIdAsync(id, cancellationToken);

      return await ExecuteIfUserOwnSingleObjectAsync(user?.OrganizationId, _ => Task.FromResult(user), cancellationToken);
   }

   public async Task<UserPasswordDto?> GetByEmailWithPasswordAsync(string email, CancellationToken cancellationToken = default)
   {
      return await _userQueryRepository.GetByEmailWithPasswordAsync(email, cancellationToken);
   }

   public async Task<PagedResultDto<UserLiteDto>> GetAsync(UserSearchRequest request, CancellationToken cancellationToken = default)
   {
      return await _userQueryRepository.GetAsync(request, cancellationToken);
   }

   public async Task<IEnumerable<UserLookupDto>> GetLookupAsync(UserLookupRequest request, CancellationToken cancellationToken = default)
   {
      return await _userQueryRepository.GetLookupAsync(request, cancellationToken);
   }

   public async Task<Result<UserDto>> CreateUserAsync(UserCreateRequest request,
                                                      bool organizationExists, CancellationToken cancellationToken = default)
   {
      return await ExecuteIfUserOwnsAsync(request.OrganizationId, async (ct) =>
      {
         bool emailExists = await EmailExistsAsync(request.Email, ct);

         var validation = _userValidator.ValidateCreate(request, organizationExists, emailExists);
         if (validation.HasError)
         {
            return Result<UserDto>.Failure(validation.Messages);
         }

         var defaultRoleId = await DefaultRoleResolver.ResolveAsync(
            _parameterService, _iamUnitOfWork.Roles, IamParam.Role.DefaultRoleIdForNewUser, ct);
         if (defaultRoleId == null)
         {
            return Result<UserDto>.Failure(new NotFoundError(IamConst.Entity.Role));
         }

         var passwordExpiresAt = await GetPasswordExpiresAt(ct);

         var user = User.Create(
             request.Name,
             request.Email,
             Argon2.Hash(request.Password),
             passwordExpiresAt,
             request.Language,
             request.OrganizationId
             );

         await AddDefaultRolesAsync(user, defaultRoleId.Value, ct);

         await _iamUnitOfWork.Users.AddAsync(user, ct);
         await _iamUnitOfWork.SaveChangesAsync(ct);

         await _eventPublisher.NotifyUserAsync(
            IamConst.Templates.UserWelcome,
            user.OrganizationId,
            user.Id,
            user.Email,
            IamConst.Logger.Feature.Users,
            BuildUserTemplateValues(user),
            ct);

         return new Result<UserDto>(
            user.ToUserDto(),
            [IamTranslatedMessagesProvider.Instance.CreatedSuccess(IamConst.Message.Variable.User)]);
      }, cancellationToken);
   }

   private async Task AddDefaultRolesAsync(User user, Guid defaultRoleId, CancellationToken ct)
   {
      user.AddRole(defaultRoleId, DateTime.UtcNow, null);

      var rolesIdForOrganizations = await _roleService.GetDefaultRolesByOrganizationIdAsync(user.OrganizationId, ct);
      if (rolesIdForOrganizations != null)
      {
         foreach (var id in rolesIdForOrganizations)
         {
            user.AddRole(id, DateTime.UtcNow, null);
         }
      }
   }

   public async Task<Result> UpdateAsync(Guid id, UserUpdateRequest request, CancellationToken cancellationToken = default)
   {
      var user = await _iamUnitOfWork.Users.GetByIdWithRolesAsync(id, cancellationToken);
      return await ExecuteIfUserOwnsAsync(user?.OrganizationId, async (ct) =>
      {
         var validator = _userValidator.ValidateUpdate(user?.Id, request);
         if (validator.HasError)
         {
            return Result.Failure(validator.Messages);
         }

         user!.Update(request.Name, request.IsActive, request.Language);

         var result = await CommitUpdateAsync(user, IamConst.Message.Variable.User, ct);

         if (result.IsSuccess)
         {
            await _eventLogger.LogAuditAsync(
               IamConst.System.ModuleName,
               IamConst.Logger.Feature.Users,
               IamConst.Logger.Action.Update,
               AuditPrivacyLevel.Medium,
               RetentionPolicy.Extended,
               description: $"Updated user {user.Name}",
               targetId: user.Id,
               metadata: request,
               cancellationToken: ct);
         }

         return result;
      }, cancellationToken);
   }

   public async Task<Result> UpdateMeAsync(UserUpdateRequest request, CancellationToken cancellationToken = default)
   {
      return await UpdateAsync(_userContext.UserId, request, cancellationToken);
   }

   public async Task<Result> UpdatePasswordAsync(UserUpdatePasswordRequest request, CancellationToken cancellationToken = default)
   {
      var user = await _iamUnitOfWork.Users.GetByIdAsync(_userContext.UserId, cancellationToken);

      var validator = _userValidator.ValidateUpdatePassword(user, request);
      if (validator.HasError)
      {
         return Result.Failure(validator.Messages);
      }

      var passwordExpiresAt = await GetPasswordExpiresAt(cancellationToken);

      user!.UpdatePassword(Argon2.Hash(request.PasswordNew), passwordExpiresAt);

      var result = await CommitUpdateAsync(user, IamConst.Message.Variable.Password, cancellationToken);

      if (result.IsSuccess)
      {
         await _eventLogger.LogAuditAsync(
            IamConst.System.ModuleName,
            IamConst.Logger.Feature.Users,
            IamConst.Logger.Action.UpdatePassword,
            AuditPrivacyLevel.High,
            RetentionPolicy.Extended,
            description: $"Updated user password {user.Name}",
            targetId: user.Id,
            metadata: new { user.Id, user.Email },
            cancellationToken: cancellationToken);

         await _eventPublisher.NotifyUserAsync(
            IamConst.Templates.UserPasswordUpdated,
            user.OrganizationId,
            user.Id,
            user.Email,
            IamConst.Logger.Feature.Users,
            BuildUserTemplateValues(user),
            cancellationToken);
      }

      return result;
   }

   public async Task<Result> UpdateOrganizationAdminAsync(Guid id, UserUpdateOrganizationAdminRequest request, CancellationToken cancellationToken = default)
   {
      var user = await _iamUnitOfWork.Users.GetByIdAsync(id, cancellationToken);

      var validator = _userValidator.ValidateUpdateOrganizationAdmin(user, _userContext, request);
      if (validator.HasError)
      {
         return Result.Failure(validator.Messages);
      }

      user!.UpdateOrganizationAdmin(request.IsOrganizationAdmin);

      var result = await CommitUpdateAsync(user, IamConst.Message.Variable.User, cancellationToken);

      if (result.IsSuccess)
      {
         await _eventLogger.LogAuditAsync(
            IamConst.System.ModuleName,
            IamConst.Logger.Feature.Users,
            IamConst.Logger.Action.UpdateOrganizationAdmin,
            AuditPrivacyLevel.High,
            RetentionPolicy.Compliance,
            description: $"Updated user {user.Name} organization admin flag",
            targetId: user.Id,
            metadata: new { user.Id, user.Email, request.IsOrganizationAdmin },
            cancellationToken: cancellationToken);
      }

      return result;
   }

   public async Task<Result> UpdateSupportUserAsync(Guid id, UserUpdateSupportUserRequest request, CancellationToken cancellationToken = default)
   {
      var user = await _iamUnitOfWork.Users.GetByIdAsync(id, cancellationToken);

      var validator = _userValidator.ValidateUpdateSupportUser(user, _userContext, request);
      if (validator.HasError)
      {
         return Result.Failure(validator.Messages);
      }

      user!.UpdateSupportUser(request.IsSupportUser);

      var result = await CommitUpdateAsync(user, IamConst.Message.Variable.User, cancellationToken);

      if (result.IsSuccess)
      {
         await _eventLogger.LogAuditAsync(
            IamConst.System.ModuleName,
            IamConst.Logger.Feature.Users,
            IamConst.Logger.Action.UpdateSupportUser,
            AuditPrivacyLevel.High,
            RetentionPolicy.Compliance,
            description: $"Updated user {user.Name} support user flag",
            targetId: user.Id,
            metadata: new { user.Id, user.Email, request.IsSupportUser },
            cancellationToken: cancellationToken);
      }

      return result;
   }

   private async Task<DateTime> GetPasswordExpiresAt(CancellationToken cancellationToken)
   {
      short numberOfDay = await _parameterService.GetShortIntAsync(IamParam.Security.MaxPasswordAgeInDays, cancellationToken);

      var passwordExpiresAt = DateTime.UtcNow.AddDays(numberOfDay);
      return passwordExpiresAt;
   }

   public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var user = await _iamUnitOfWork.Users.GetByIdAsync(id, cancellationToken);

      return await ExecuteIfUserOwnsAsync(user?.OrganizationId, async (ct) =>
      {
         if (user == null)
         {
            return Result.Failure(new NotFoundError(IamConst.Entity.User));
         }

         await _iamUnitOfWork.Users.DeleteAsync(id, ct);
         await _iamUnitOfWork.SaveChangesAsync(ct);

         await _eventLogger.LogAuditAsync(
            IamConst.System.ModuleName,
            IamConst.Logger.Feature.Users,
            IamConst.Logger.Action.Delete,
            AuditPrivacyLevel.High,
            RetentionPolicy.Compliance,
            description: $"Deleted user {user.Name}",
            targetId: user.Id,
            metadata: new { user.Id, user.Email },
            cancellationToken: ct);

         await _eventPublisher.NotifyUserAsync(
            IamConst.Templates.UserDelete,
            user.OrganizationId,
            user.Id,
            user.Email,
            IamConst.Logger.Feature.Users,
            BuildUserTemplateValues(user),
            ct);

         return Result.Success(IamTranslatedMessagesProvider.Instance.DeletedSuccess(IamConst.Message.Variable.User));
      }, cancellationToken);
   }

   public async Task<Result> DeleteMeAsync(CancellationToken cancellationToken = default)
   {
      return await DeleteAsync(_userContext.UserId, cancellationToken);
   }

   public async Task<Result> UpdateLastLoginAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var user = await _iamUnitOfWork.Users.GetByIdAsync(id, cancellationToken);

      if (user == null) return Result.Failure(new NotFoundError(IamConst.Entity.User));

      user.RegisterLastSuccessfullyLogin();

      return await CommitUpdateAsync(user, string.Empty, cancellationToken);
   }

   public async Task<Result> UpdateFailedLoginAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var user = await _iamUnitOfWork.Users.GetByIdAsync(id, cancellationToken);

      if (user == null) return Result.Failure(new NotFoundError(IamConst.Entity.User));

      var wasLocked = user.LockedOutUntil.HasValue;

      int maxFailedAttempts = await _parameterService.GetIntAsync(IamParam.Security.MaxFailedLoginAttempts, cancellationToken);
     
      int lockedOutMinutes = await _parameterService.GetIntAsync(IamParam.Security.LockoutDurationInMins, cancellationToken);
      
      user.RegisterFailedLoginAttempt(maxFailedAttempts, lockedOutMinutes);

      var result = await CommitUpdateAsync(user, string.Empty, cancellationToken);

      if (result.IsSuccess && !wasLocked && user.LockedOutUntil.HasValue)
      {
         await _eventPublisher.NotifyUserAsync(
            IamConst.Templates.UserMaxFailedLoginAttempts,
            user.OrganizationId,
            user.Id,
            user.Email,
            IamConst.Logger.Feature.Users,
            BuildUserTemplateValues(user),
            cancellationToken);
      }

      return result;
   }



   public async Task<Result> ValidateUserForNewOrganizationAsync(OrganizationUserCreateRequest request, CancellationToken cancellationToken = default)
   {
      bool emailExists = await EmailExistsAsync(request.Email, cancellationToken);

      return _userValidator.ValidateCreateForNewOrganization(request, emailExists);
   }

   private async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken)
   {
      var userId = await _userQueryRepository.GetIdByEmailAsync(email, cancellationToken);

      var emailExists = userId != Guid.Empty;
      return emailExists;
   }

   private async Task<Result> CommitUpdateAsync(
      User user,
      string entityForMessage,
      CancellationToken cancellationToken)
   {
      _iamUnitOfWork.Users.Update(user);
      await _iamUnitOfWork.SaveChangesAsync(cancellationToken);

      return !entityForMessage.IsNullOrEmpty()
         ? Result.Success(IamTranslatedMessagesProvider.Instance.UpdatedSuccess(entityForMessage))
         : Result.Success();
   }

   private static Dictionary<string, string> BuildUserTemplateValues(User user)
   {
      return new Dictionary<string, string>
      {
         ["user.name"] = user.Name,
         ["user.email"] = user.Email
      };
   }
}
