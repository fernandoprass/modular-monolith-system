using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain.DTOs.Responses;

namespace Core.API.EndToEnd.Tests.Iam;

public sealed class IamFixture(CoreApiTestFixture core)
{
   // xUnit runs members of this collection sequentially. Cache only successful setup.
   private Tenant? _primary;
   private Tenant? _secondary;
   private UserDto? _regularUser;

   public CoreApiTestFixture Core => core;

   public async Task<Tenant> GetPrimaryAsync(CancellationToken cancellationToken = default)
      => _primary ??= await CreateTenantAsync(cancellationToken);

   public async Task<Tenant> GetSecondaryAsync(CancellationToken cancellationToken = default)
      => _secondary ??= await CreateTenantAsync(cancellationToken);

   public async Task<UserDto> GetRegularUserAsync(CancellationToken cancellationToken = default)
   {
      var (organization, admin) = await GetPrimaryAsync(cancellationToken);
      return _regularUser ??= await admin.CreateUserAsync(ScenarioDataFactory.CreateUser(organization.Id), cancellationToken);
   }

   public async Task<Tenant> CreateTenantAsync(CancellationToken cancellationToken = default)
   {
      var request = ScenarioDataFactory.CreateOrganization();
      var organization = await core.Api.CreateOrganizationAsync(request, cancellationToken);
      var admin = await core.Api.LoginAsync(request.User.Email, request.User.Password, cancellationToken);
      return new Tenant(organization, admin);
   }

   public sealed record Tenant(OrganizationDto Organization, AuthenticatedCoreApiClient Admin);
}
