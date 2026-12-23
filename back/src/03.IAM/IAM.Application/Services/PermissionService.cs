using IAM.Application.Contracts;
using IAM.Domain;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using IAM.Domain.Entities;
using IAM.Domain.Interfaces;
using IAM.Domain.Mappers;
using IAM.Domain.Messages;
using IAM.Domain.QueryRepositories;
using Myce.Response;
using Shared.Application.Contracts;
using Shared.Application.Services;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Enums;
using Shared.Domain.Messages;

namespace IAM.Application.Services;

public class PermissionService(
   IIamUnitOfWork iamUnitOfWork,
   IUserContext userContext,
   IPermissionValidator permissionValidator,
   IPermissionQueryRepository permissionQueryRepository,
   IEventLogger eventLogger) : BaseService(userContext, eventLogger), IPermissionService
{
   private readonly IIamUnitOfWork _iamUnitOfWork = iamUnitOfWork;
   private readonly IPermissionValidator _permissionValidator = permissionValidator;
   private readonly IPermissionQueryRepository _permissionQueryRepository = permissionQueryRepository;

   public async Task<Result<PermissionDto>> CreateAsync(PermissionCreateRequest request, CancellationToken cancellationToken = default)
   {
      bool codeExists = await GetCodeExistsAsync(request.Module, request.Resource, request.Action, cancellationToken);
      var validation = _permissionValidator.ValidateCreate(request, codeExists);

      if (!validation.IsSuccess)
         return Result<PermissionDto>.Failure(validation.Messages);

      var permission = Permission.Create(request.Module, request.Resource, request.Action, request.Title, request.Description, request.IsActive);

      await _iamUnitOfWork.Permissions.AddAsync(permission, cancellationToken);
      await _iamUnitOfWork.SaveChangesAsync(cancellationToken);

      return new Result<PermissionDto>(
         permission.ToPermissionDto(),
         [IamTranslatedMessagesProvider.Instance.CreatedSuccess(IamConst.Message.Variable.Permission)]);
   }

   public async Task<Result> UpdateAsync(Guid id, PermissionUpdateRequest request, CancellationToken cancellationToken = default)
   {
      var permission = await _iamUnitOfWork.Permissions.GetByIdAsync(id, cancellationToken);
      bool codeExists = await GetCodeExistsAsync(request.Module, request.Resource, request.Action, id, cancellationToken);
      var validation = _permissionValidator.ValidateUpdate(request, codeExists, permissionExists: permission != null);

      if (!validation.IsSuccess)
         return validation;

      permission!.Update(request.Module, request.Resource, request.Action, request.Title, request.Description, request.IsActive);
      _iamUnitOfWork.Permissions.Update(permission);
      await _iamUnitOfWork.SaveChangesAsync(cancellationToken);

      return Result.Success(IamTranslatedMessagesProvider.Instance.UpdatedSuccess(IamConst.Message.Variable.Permission));
   }

   public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var permission = await _iamUnitOfWork.Permissions.GetByIdAsync(id, cancellationToken);
      if (permission == null)
         return Result.Failure(new NotFoundError(IamConst.Entity.Permission));

      await _iamUnitOfWork.Permissions.DeleteAsync(id, cancellationToken);
      await _iamUnitOfWork.SaveChangesAsync(cancellationToken);

      return Result.Success(IamTranslatedMessagesProvider.Instance.DeletedSuccess(IamConst.Message.Variable.Permission));
   }

   public async Task<PagedResultDto<PermissionDto>> GetByParams(PermissionSearchRequest request, CancellationToken cancellationToken = default)
   {
      return await _permissionQueryRepository.GetByParams(request, cancellationToken);
   }

   public async Task<Result<IEnumerable<PermissionDto>>> GetByRoleId(Guid roleId, RolePermissionRequest request, CancellationToken cancellationToken = default)
   {
      var permissions = await _permissionQueryRepository.GetByRoleIdAsync(roleId, request, cancellationToken);
      return Result<IEnumerable<PermissionDto>>.Success(permissions);
   }

   public async Task<Result<IEnumerable<PermissionDto>>> GetAvailablePermissionByRoleIdAsync(Guid roleId, RolePermissionRequest request, CancellationToken cancellationToken = default)
   {
      var permissions = await _permissionQueryRepository.GetByAvailablePermissionsRoleIdAsync(roleId, request, cancellationToken);
      return Result<IEnumerable<PermissionDto>>.Success(permissions);
   }

   public Task<Result> AssignToRoleAsync(RolePermissionAssignRequest request, CancellationToken cancellationToken = default)
      => ChangeGrantsAsync(request.RoleId, request.PermissionIds, request, IamConst.Logger.Action.Assign,
         async (role, ids, ct) =>
         {
            var count = await _iamUnitOfWork.Permissions.CountByIdsAsync(ids, ct);
            var validation = _permissionValidator.ValidateAssign(request, role != null, count == ids.Length);
            if (validation.IsSuccess)
               foreach (var id in ids)
                  role!.AddPermission(id);

            return validation.IsSuccess ? Result.Success(new PermissionAssignedInfo()) : validation;
         }, cancellationToken);

   public Task<Result> UnassignFromRoleAsync(RolePermissionUnassignRequest request, CancellationToken cancellationToken = default)
      => ChangeGrantsAsync(request.RoleId, request.PermissionIds, request, IamConst.Logger.Action.Unassign,
         (role, ids, _) =>
         {
            var assigned = role?.RolePermissions.Select(link => link.PermissionId).ToHashSet();
            var validation = _permissionValidator.ValidateUnassign(request, role != null,
               assigned != null && ids.All(assigned.Contains));
            if (validation.IsSuccess)
               foreach (var id in ids)
                  role!.RemovePermission(id);

            return Task.FromResult(validation.IsSuccess ? Result.Success(new PermissionUnassignedInfo()) : validation);
         }, cancellationToken);

   private async Task<Result> ChangeGrantsAsync(Guid roleId, IEnumerable<Guid>? permissionIds, object request,
      string action, Func<Role?, Guid[], CancellationToken, Task<Result>> change, CancellationToken cancellationToken)
   {
      var snapshot = await _iamUnitOfWork.Roles.GetWithoutPermissionsAsync(roleId, cancellationToken);
      var result = await ExecuteIfUserOwnsAsync(snapshot?.OrganizationId, async ct =>
      {
         if (snapshot == null)
            return Result.Failure(new NotFoundError(IamConst.Entity.Role));

         var ids = permissionIds?.Distinct().ToArray() ?? [];
         return await _iamUnitOfWork.ExecuteGrantChangeAsync(roleId, snapshot.OrganizationId, ids, async token =>
         {
            var role = await _iamUnitOfWork.Roles.GetByIdAsync(roleId, token);
            var validation = await change(role, ids, token);
            if (validation.IsSuccess)
               await _iamUnitOfWork.SaveChangesAsync(token);
            return validation;
         }, ct);
      }, cancellationToken);

      if (result.IsSuccess)
         await PublishPermissionAuditLogAsync(action, $"Permission {action} for role {roleId}", roleId, request, cancellationToken);

      return result;
   }

   public async Task<Result<PermissionDto>> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
   {
      var permission = await _permissionQueryRepository.GetByCodeAsync(code, cancellationToken);
      if (permission == null)
         return Result<PermissionDto>.Failure(new NotFoundError(IamConst.Entity.Permission));

      return Result<PermissionDto>.Success(permission);
   }

   private async Task<bool> GetCodeExistsAsync(string module, string resource, string action, CancellationToken cancellationToken)
   {
      var code = Permission.BuildCode(module, resource, action);
      return await _permissionQueryRepository.CodeExistsAsync(code, cancellationToken);
   }

   private async Task<bool> GetCodeExistsAsync(string module, string resource, string action, Guid excludedId, CancellationToken cancellationToken)
   {
      var code = Permission.BuildCode(module, resource, action);
      return await _permissionQueryRepository.CodeExistsAsync(code, excludedId, cancellationToken);
   }

   private Task PublishPermissionAuditLogAsync(
      string action, string description,
      Guid targetId, object metadata, CancellationToken cancellationToken = default) =>
      _eventLogger.LogAuditAsync(
         IamConst.System.ModuleName, IamConst.Logger.Feature.Permissions, action,
         AuditPrivacyLevel.High, RetentionPolicy.Extended,
         description, targetId, metadata, cancellationToken: cancellationToken);
}
