using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using IAM.Domain.Entities;
using IAM.Domain.Mappers;
using IAM.Domain.QueryRepositories;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;
using Shared.Infrastructure.QueryRepositories;

namespace IAM.Infrastructure.QueryRepositories;

public class RoleQueryRepository(IamDbContext dbContext, IUserContext userContext)
   : OrganizationScopedQueryRepository<Role>(dbContext, userContext), IRoleQueryRepository
{
   public Task<bool> HasPermissionAsync(Guid[] roleIds, string code, CancellationToken cancellationToken = default)
   {
      var organizationId = UserContext.OrganizationId;
      return Context.Set<RolePermission>().AnyAsync(link =>
         roleIds.Contains(link.RoleId) && link.Role.IsActive &&
         (link.Role.OrganizationId == null || link.Role.OrganizationId == organizationId) &&
         link.Permission.IsActive && link.Permission.Code == code, cancellationToken);
   }

   public async Task<int> CountRolesByRoleIdsAsync(
    IEnumerable<Guid> ids,
    Guid organizationId,
    CancellationToken cancellationToken = default)
   {
      var query = CreateQueryWithSecurityContextFilter();

      return await query.CountAsync(r => ids.Contains(r.Id) && r.IsActive, cancellationToken);
   }

   public async Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
   {
      return await GetUnrestrictedQuery()
         .Include(r => r.RolePermissions)
            .ThenInclude(rf => rf.Permission)
         .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
   }

   public async Task<IEnumerable<RoleDto>> GetAsync(RoleSearchRequest request, CancellationToken cancellationToken = default)
   {
      var query = CreateQueryWithSecurityContextFilter();

      if (!string.IsNullOrWhiteSpace(request.Name))
      {
         var pattern = SearchPattern.Contains(request.Name);
         query = query.Where(r => EF.Functions.ILike(r.Name, pattern, SearchPattern.EscapeCharacter));
      }

      if (request.UserId.HasValue)
      {
         query = query.Where(role => role.UserRoles.Any(userRole => userRole.UserId == request.UserId.Value));
      }

      if (request.IsActive.HasValue)
      {
         query = query.Where(r => r.IsActive == request.IsActive.Value);
      }

      return await query
          .OrderBy(r => r.Name)
          .Select(r => r.ToRoleDto())
          .ToListAsync(cancellationToken);
   }

   public async Task<IEnumerable<Guid>> GetDefaultRolesByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default)
   {
      return await GetQueryForSpecificOrganization(organizationId)
         .Where(r => r.IsDefault && r.IsActive)
         .Select(r => r.Id)
         .ToListAsync(cancellationToken);
   }

   public async Task<IEnumerable<UserRoleDto>> GetRolesByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
   {
      string systemUserName = "System";

      userId = GetUserIdWithSecurityContext(userId);

      var query = Context.Set<UserRole>().AsNoTracking()
          .OrderBy(ur => ur.Role.Name)
          .Where(ur => ur.UserId == userId)
          .Select(ur => new UserRoleDto(
              ur.Id,
              ur.RoleId,
              ur.Role.Name,
              ur.Role.IsActive,
              ur.Role.IsDefault,
              ur.StartsAt,
              ur.ExpiresAt,
              AssignedBy: ur.CreatedBy != Guid.Empty
                   ? Context.Set<User>().Where(u => u.Id == ur.CreatedBy).Select(u => u.Name).FirstOrDefault() ?? systemUserName
                   : systemUserName,
              AssignedAt: ur.Role.CreatedAt
          ));

      return await query.ToListAsync(cancellationToken);
   }

   public async Task<IEnumerable<RoleDto>> GetAvailableRolesByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
   {
      userId = GetUserIdWithSecurityContext(userId);

      var assignedRoleIds = Context.Set<UserRole>()
          .Where(ur => ur.UserId == userId)
          .Select(ur => ur.RoleId);

      var availableRoles = UserContext.IsSystemAdmin
         ? GetQueryForCurrentAndGlobalOrganization()
         : GetUnrestrictedQuery().Where(r => r.OrganizationId == UserContext.OrganizationId);

      var query = availableRoles
          .Where(r => r.IsActive && !assignedRoleIds.Contains(r.Id))
          .OrderBy(r => r.Name)
          .Select(r => new RoleDto(
              r.Id,          
              r.Name,
              r.Description,
              r.IsActive,
              r.IsDefault,
              r.OrganizationId
          ));

      return await query.ToListAsync(cancellationToken);
   }

   public async Task<IEnumerable<Permission>> GetRolePermissionsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
   {
      var now = DateTime.UtcNow;

      userId = GetUserIdWithSecurityContext(userId);

      return await Context.Set<UserRole>()
          .AsNoTracking()
          .Where(ur => ur.UserId == userId &&
                       ur.Role.IsActive &&
                       ur.StartsAt <= now &&
                       (ur.ExpiresAt == null || ur.ExpiresAt >= now))
          .SelectMany(ur => ur.Role.RolePermissions.Select(rf => rf.Permission))
          .Where(permission => permission.IsActive)
          .Distinct()
          .OrderBy(permission => permission.Module)
          .ThenBy(permission => permission.Resource)
          .ThenBy(permission => permission.Action)
          .ToListAsync(cancellationToken);
   }

   public async Task<IEnumerable<PermissionDto>> GetPermissionsByRoleIdAsync(
      Guid roleId,
      CancellationToken cancellationToken = default)
   {
      return await Context.Set<RolePermission>()
         .AsNoTracking()
         .Where(rp => rp.RoleId == roleId && rp.Role.IsActive && rp.Permission.IsActive)
         .Select(rp => rp.Permission.ToPermissionDto())
         .ToListAsync(cancellationToken);
   }

   public async Task<IEnumerable<string>> GetPermissionCodesByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
   {
      var now = DateTime.UtcNow;

      userId = GetUserIdWithSecurityContext(userId);

      return await Context.Set<UserRole>()
          .AsNoTracking()
          .Where(ur => ur.UserId == userId &&
                       ur.Role.IsActive &&
                       ur.StartsAt <= now &&
                       (ur.ExpiresAt == null || ur.ExpiresAt >= now))
          .SelectMany(ur => ur.Role.RolePermissions.Where(rp => rp.Permission.IsActive).Select(rp => rp.Permission.Code))
          .Distinct()
          .ToListAsync(cancellationToken);
   }

   public async Task<bool> NameExistsAsync(
      string name,
      Guid? organizationId,
      CancellationToken cancellationToken = default)
   {
      return await GetUnrestrictedQuery()
         .AnyAsync(r => r.Name == name && r.OrganizationId == organizationId, cancellationToken);
   }

   private IQueryable<Role> CreateQueryWithSecurityContextFilter()
   {
      if (UserContext.IsSystemAdmin)
         return GetQueryForCurrentAndGlobalOrganization();

      // Organization admins also see their organization's roles without an explicit assignment.
      return GetUnrestrictedQuery().Where(role =>
          Context.Set<UserRole>().Any(ru => ru.RoleId == role.Id && ru.UserId == UserContext.UserId) ||
          (UserContext.IsOrganizationAdmin && role.OrganizationId == UserContext.OrganizationId));
   }
}
