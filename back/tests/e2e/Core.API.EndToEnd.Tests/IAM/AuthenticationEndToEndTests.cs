using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using IAM.Domain.Messages;
using IAM.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Application.Contracts;
using Shared.Domain;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class AuthenticationEndToEndTests(IamFixture fixture)
{
   // Scenario: Protected reads and writes require a session
   // Given a valid administrator and a new user request
   // When an anonymous client requests the profile and submits the user
   // Then both requests return 401 and no user is saved
   // And the administrator can still read their profile
   [Fact]
   public async Task AnonymousRequests_ShouldNotReadOrCreateUsers()
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = await fixture.GetPrimaryAsync(ct);
      var request = ScenarioDataFactory.CreateUser(organization.Id);
      using var client = fixture.Core.CreateClient();
      using var read = await client.GetAsync("/api/v1/iam/users/profile", ct);
      using var create = await client.PostAsJsonAsync("/api/v1/iam/users", request, ct);
      Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
      Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
      using var scope = fixture.Core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      Assert.False(await db.Users.AnyAsync(u => u.Email == request.Email, ct));
      Assert.Equal(organization.Id, (await admin.GetCurrentUserAsync(ct)).OrganizationId);
   }

   // Scenario: A failed login uses the requested language
   // Given an existing regular user
   // When login fails with an English or Brazilian Portuguese language preference
   // Then the API returns 401 with the translated message
   // And the error code stays the same
   [Fact]
   public async Task Login_ShouldTranslateInvalidCredentials()
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = await fixture.GetPrimaryAsync(ct);
      var user = await admin.CreateUserAsync(ScenarioDataFactory.CreateUser(organization.Id), ct);
      foreach (var (language, message) in new[]
      {
         (LanguageOptions.English, "Invalid email or password."),
         (LanguageOptions.PortugueseBrazil, "E-mail ou senha inválidos.")
      })
      {
         using var response = await fixture.Core.Api.RequestLoginAsync(user.Email, ScenarioDataFactory.UpdatedPassword, language, ct);
         Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
         using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
         var error = Assert.Single(body.RootElement.GetProperty("messages").EnumerateArray());
         Assert.Contains(IamTranslatedMessagesProvider.InvalidEmailPasswordError, error.GetRawText());
         Assert.Contains(error.EnumerateObject(), field => field.Value.ValueKind == JsonValueKind.String && field.Value.GetString() == message);
      }
   }

   // Scenario: Lockout follows the configured threshold and expires
   // Given a dedicated active user and the configured failure limit and duration
   // When incorrect passwords reach the limit
   // Then PostgreSQL records the failures and locks the account only at the limit
   // And a correct password is rejected during lockout
   // When the stored deadline is moved into the past and the user logs in
   // Then the failure count and lockout are cleared
   [Fact]
   public async Task Login_ShouldEnforceLockoutAndResetAfterExpiry()
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = await fixture.GetPrimaryAsync(ct);
      var user = await admin.CreateUserAsync(ScenarioDataFactory.CreateUser(organization.Id), ct);
      using var scope = fixture.Core.Services.CreateScope();
      var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
      var parameters = scope.ServiceProvider.GetRequiredService<IParameterService>();
      var limit = await parameters.GetIntAsync(IamParam.Security.MaxFailedLoginAttempts, ct);
      var minutes = await parameters.GetIntAsync(IamParam.Security.LockoutDurationInMins, ct);
      var account = await db.Users.SingleAsync(u => u.Id == user.Id, ct);
      for (var attempt = 1; attempt <= limit; attempt++)
      {
         var before = DateTime.UtcNow;
         using var failed = await fixture.Core.Api.RequestLoginAsync(user.Email, ScenarioDataFactory.UpdatedPassword, cancellationToken: ct);
         Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
         await db.Entry(account).ReloadAsync(ct);
         Assert.Equal(attempt, account.NumFailedLoginAttempts);
         if (attempt < limit)
            Assert.Null(account.LockedOutUntil);
         else
            Assert.InRange(account.LockedOutUntil!.Value, before.AddMinutes(minutes).AddSeconds(-1), DateTime.UtcNow.AddMinutes(minutes));
      }

      using var locked = await fixture.Core.Api.RequestLoginAsync(user.Email, ScenarioDataFactory.Password, cancellationToken: ct);
      Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
      Assert.Contains(IamTranslatedMessagesProvider.AccountLockedError, await locked.Content.ReadAsStringAsync(ct));
      account.LockedOutUntil = DateTime.UtcNow.AddMinutes(-1);
      await db.SaveChangesAsync(ct);
      await fixture.Core.Api.LoginAsync(user.Email, ScenarioDataFactory.Password, ct);
      await db.Entry(account).ReloadAsync(ct);
      Assert.Equal(0, account.NumFailedLoginAttempts);
      Assert.Null(account.LockedOutUntil);
   }

   // Scenario: Inactive accounts cannot start a session
   // Given a dedicated user who can log in
   // When the user or their organization is deactivated
   // Then the same credentials return 401
   // And no token is issued
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public async Task Login_ShouldRejectInactiveUserOrOrganization(bool disableOrganization)
   {
      var ct = TestContext.Current.CancellationToken;
      var (organization, admin) = disableOrganization ? await fixture.CreateTenantAsync(ct) : await fixture.GetPrimaryAsync(ct);
      var user = await admin.CreateUserAsync(ScenarioDataFactory.CreateUser(organization.Id), ct);
      await fixture.Core.Api.LoginAsync(user.Email, ScenarioDataFactory.Password, ct);
      if (disableOrganization)
         await admin.UpdateOrganizationProfileAsync(ScenarioDataFactory.UpdateOrganization() with { IsActive = false }, ct);
      else
      {
         using var update = await admin.SendAsync(HttpMethod.Put, $"/api/v1/iam/users/{user.Id}",
            ScenarioDataFactory.UpdateUser() with { IsActive = false }, ct);
         await update.EnsureSuccessStatusCodeAsync(ct);
      }

      using var response = await fixture.Core.Api.RequestLoginAsync(user.Email, ScenarioDataFactory.Password, cancellationToken: ct);
      Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
      Assert.DoesNotContain("\"token\"", await response.Content.ReadAsStringAsync(ct), StringComparison.OrdinalIgnoreCase);
   }
}
