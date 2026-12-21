using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain.DTOs.Responses;
using IAM.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Messages;
using System.Net;

namespace Core.API.EndToEnd.Tests.Scenarios;

public class TenantIsolationEndToEndTests(CoreApiTestFixture fixture) : IClassFixture<CoreApiTestFixture>
{
   private const string Users = "/api/v1/iam/users";

   // Scenario: Organization administrators can only read and update their own users
   // Given two organizations with separate administrators and users
   // When the first administrator requests the second organization's users
   // Then the page, total and lookup expose only the first organization's records
   // And a direct read of the other user returns 404
   // When the administrator updates both users
   // Then only the local update succeeds and the other user's stored data is unchanged
   [Fact]
   public async Task Users_ShouldIsolateListsLookupsReadsAndUpdates()
   {
      var ct = TestContext.Current.CancellationToken;
      var (admin, local) = await CreateTenantAsync(ct);
      var (_, other) = await CreateTenantAsync(ct);
      var me = await admin.GetCurrentUserAsync(ct);

      using var list = await admin.SendAsync(HttpMethod.Get, $"{Users}?OrganizationId={other.OrganizationId}", cancellationToken: ct);
      await list.EnsureSuccessStatusCodeAsync(ct);
      var page = await list.ReadResultDataAsync<PagedResultDto<UserLiteDto>>(ct);
      Assert.Equal(2, page.TotalCount);
      Assert.Equal(new[] { me.Id, local.Id }.Order(), page.Items.Select(item => item.Id).Order());

      using var lookup = await admin.SendAsync(HttpMethod.Get, $"{Users}/lookup", cancellationToken: ct);
      await lookup.EnsureSuccessStatusCodeAsync(ct);
      var items = await lookup.ReadResultDataAsync<UserLookupDto[]>(ct);
      Assert.Contains(items, item => item.Id == local.Id);
      Assert.All(items, item => Assert.Equal(local.OrganizationId, item.OrganizationId));

      using var read = await admin.SendAsync(HttpMethod.Get, $"{Users}/{other.Id}", cancellationToken: ct);
      Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
      Assert.DoesNotContain(other.Email, await read.Content.ReadAsStringAsync(ct));

      var update = ScenarioDataFactory.UpdateUser();
      using var allowed = await admin.SendAsync(HttpMethod.Put, $"{Users}/{local.Id}", update, ct);
      await allowed.EnsureSuccessStatusCodeAsync(ct);
      using var denied = await admin.SendAsync(HttpMethod.Put, $"{Users}/{other.Id}", update, ct);
      Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
      Assert.Contains(SharedTranslatedMessagesProvider.UnauthorizedAccessError, await denied.Content.ReadAsStringAsync(ct));

      using var scope = fixture.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var saved = await db.Users.AsNoTracking().SingleAsync(user => user.Id == other.Id, ct);
      Assert.Equal(other.Name, saved.Name);
      Assert.Equal(other.Language, saved.Language);
      Assert.Equal(other.OrganizationId, saved.OrganizationId);
      Assert.Equal(update.Name, (await db.Users.SingleAsync(user => user.Id == local.Id, ct)).Name);
   }

   private async Task<(AuthenticatedCoreApiClient Admin, UserDto User)> CreateTenantAsync(CancellationToken ct)
   {
      var request = ScenarioDataFactory.CreateOrganization();
      var organization = await fixture.Api.CreateOrganizationAsync(request, ct);
      var admin = await fixture.Api.LoginAsync(request.User.Email, request.User.Password, ct);
      var user = await admin.CreateUserAsync(ScenarioDataFactory.CreateUser(organization.Id), ct);
      return (admin, user);
   }
}
