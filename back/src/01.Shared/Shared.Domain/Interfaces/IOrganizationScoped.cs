namespace Shared.Domain.Interfaces;

/// <summary>Records with no organization are shared across organizations.</summary>
public interface IOrganizationScoped
{
   Guid? OrganizationId { get; }
}
