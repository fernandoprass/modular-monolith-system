namespace Shared.Application.Contracts;

public interface IRolePermissionResolver
{
   Task<IReadOnlyCollection<string>> ResolveAsync(Guid[] roleIds, CancellationToken cancellationToken = default);
}
