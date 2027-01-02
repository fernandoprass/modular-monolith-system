namespace Shared.Domain.Interfaces;

/// <summary>Records that always belong to exactly one organization.</summary>
public interface IOrganizationOwned
{
   Guid OrganizationId { get; }
}
