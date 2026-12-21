using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace Core.API.EndToEnd.Tests.Scenarios;

public class OrganizationEndToEndTests(CoreApiTestFixture fixture) : IClassFixture<CoreApiTestFixture>
{
   private readonly CoreApiTestFixture _fixture = fixture;

   // Scenario: Create, update, and delete an organization
   // Given a new organization and its administrator are registered
   // And the administrator logs in
   // When the administrator updates the organization profile
   // And a system administrator updates the code
   // And reads the organization back
   // Then its name, description, language, active status, and code match the updates
   // And deleting the organization succeeds
   [Fact]
   public async Task OrganizationFlow_ShouldCreateLoginUpdateVerifyAndDeleteOrganization()
   {
      var createRequest = ScenarioDataFactory.CreateOrganization();
      var updateRequest = ScenarioDataFactory.UpdateOrganization();
      var updateCodeRequest = ScenarioDataFactory.UpdateOrganizationCode();

      var organization = await _fixture.Api.CreateOrganizationAsync(createRequest, TestContext.Current.CancellationToken);
      var authenticatedApi = await _fixture.Api.LoginAsync(
         createRequest.User.Email,
         createRequest.User.Password,
         TestContext.Current.CancellationToken);

      var ct = TestContext.Current.CancellationToken;
      await authenticatedApi.UpdateOrganizationProfileAsync(updateRequest, ct);
      using var denied = await authenticatedApi.SendAsync(HttpMethod.Patch, $"/api/v1/iam/organizations/{organization.Id}/code", updateCodeRequest, ct);
      Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
      Assert.Equal(organization.Code, (await authenticatedApi.GetOrganizationProfileAsync(ct)).Code);

      var systemApi = await LoginSystemAdministratorAsync(ct);
      await systemApi.UpdateOrganizationCodeAsync(organization.Id, updateCodeRequest, ct);
      var updatedOrganization = await authenticatedApi.GetOrganizationProfileAsync(ct);
      await authenticatedApi.DeleteOrganizationProfileAsync(ct);

      Assert.Equal(organization.Id, updatedOrganization.Id);
      Assert.Equal(updateRequest.Name, updatedOrganization.Name);
      Assert.Equal(updateRequest.Description, updatedOrganization.Description);
      Assert.Equal(updateRequest.DefaultLanguage, updatedOrganization.DefaultLanguage);
      Assert.Equal(updateRequest.IsActive, updatedOrganization.IsActive);
      Assert.Equal(updateCodeRequest.Code, updatedOrganization.Code);
   }

   // Scenario: A regular user cannot change the organization profile
   // Given a registered organization and a user with only default grants
   // When the user attempts to update the profile
   // Then the API returns forbidden
   // And the administrator still sees the original name
   [Fact]
   public async Task OrganizationProfile_ShouldRejectRegularUser()
   {
      var ct = TestContext.Current.CancellationToken;
      var request = ScenarioDataFactory.CreateOrganization();
      var organization = await _fixture.Api.CreateOrganizationAsync(request, ct);
      var admin = await _fixture.Api.LoginAsync(request.User.Email, request.User.Password, ct);
      var user = ScenarioDataFactory.CreateUser(organization.Id);
      await admin.CreateUserAsync(user, ct);
      var regular = await _fixture.Api.LoginAsync(user.Email, user.Password, ct);

      using var response = await regular.SendAsync(HttpMethod.Put, "/api/v1/iam/organizations/profile",
         ScenarioDataFactory.UpdateOrganization(), ct);

      Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
      Assert.Equal(organization.Name, (await admin.GetOrganizationProfileAsync(ct)).Name);
   }

   private async Task<AuthenticatedCoreApiClient> LoginSystemAdministratorAsync(CancellationToken cancellationToken)
   {
      // Use a separate identity and issue a real token after setting the fixture-only system flag.
      var request = ScenarioDataFactory.CreateOrganization();
      var organization = await _fixture.Api.CreateOrganizationAsync(request, cancellationToken);
      using var scope = _fixture.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var admin = await db.Users.SingleAsync(user => user.OrganizationId == organization.Id, cancellationToken);
      admin.IsSystemAdmin = true;
      await db.SaveChangesAsync(cancellationToken);
      return await _fixture.Api.LoginAsync(request.User.Email, request.User.Password, cancellationToken);
   }
}
