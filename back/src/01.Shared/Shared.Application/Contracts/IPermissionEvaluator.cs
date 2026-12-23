namespace Shared.Application.Contracts;

public interface IPermissionEvaluator
{
   Task<bool> HasPermissionAsync(string permission, CancellationToken cancellationToken = default);
}
