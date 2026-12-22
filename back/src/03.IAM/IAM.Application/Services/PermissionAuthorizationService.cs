using IAM.Application.Contracts;
using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using Shared.Application.Contracts;

namespace IAM.Application.Services;

public class PermissionAuthorizationService(IPermissionEvaluator evaluator) : IPermissionAuthorizationService
{
   public async Task<PermissionCheckResponse> CheckPermissionAsync(
      PermissionCheckRequest request, CancellationToken cancellationToken = default)
      => new(await evaluator.HasPermissionAsync(request.Permission, cancellationToken));
}
