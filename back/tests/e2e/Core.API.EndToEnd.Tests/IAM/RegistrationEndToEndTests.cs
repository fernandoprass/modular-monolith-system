using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class RegistrationEndToEndTests(IamFixture fixture)
{
   // Scenario: Duplicate registration is atomic
   // Given an existing organization and administrator
   // When a new registration reuses the organization code or administrator email
   // Then the API returns 400
   // And no organization, user or role assignment is added
   // And the existing administrator can still read the original organization
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public async Task Registration_ShouldRejectDuplicateWithoutPartialWrites(bool duplicateCode)
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = await fixture.GetPrimaryAsync(ct);
      var owner = await admin.GetCurrentUserAsync(ct);
      var request = ScenarioDataFactory.CreateOrganization();
      request = duplicateCode ? request with { Code = organization.Code }
         : request with { User = request.User with { Email = owner.Email } };
      using var scope = fixture.Core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var before = await CountsAsync();
      using var client = fixture.Core.CreateClient();
      using var response = await client.PostAsJsonAsync("/api/v1/iam/organizations", request, ct);
      Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
      Assert.Equal(before, await CountsAsync());
      Assert.Equal(organization.Id, (await admin.GetOrganizationProfileAsync(ct)).Id);

      async Task<(int Organizations, int Users, int Assignments)> CountsAsync() =>
         (await db.Organizations.CountAsync(ct), await db.Users.CountAsync(ct), await db.UserRoles.CountAsync(ct));
   }
}
