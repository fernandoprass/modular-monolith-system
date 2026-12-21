using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using Sentinel.Domain.DTOs.Responses;
using Shared.Domain.Enums;

namespace Core.API.EndToEnd.Tests.CrossModule;

[Collection<MessagingCollection>]
public class SentinelEndToEndTests(MessagingFixture fixture)
{
   private const string Audits = "/api/v1/sentinel/logs/audit";

   // Scenario: IAM user creation appears in Sentinel
   // Given an organization administrator with audit read access
   // When the administrator creates a user through IAM
   // Then Sentinel returns the creation audit when filtered by the new user ID
   // And reading the audit by ID confirms the actor, organization, target and privacy level
   // And its metadata contains no password
   [Fact]
   public async Task UserCreation_ShouldBeSearchableAndReadableInSentinel()
   {
      var ct = TestContext.Current.CancellationToken;
      var request = ScenarioDataFactory.CreateUser(fixture.OrganizationId);
      var user = await fixture.Admin.CreateUserAsync(request, ct);
      var path = $"{Audits}?TargetId={user.Id}&Feature={IamConst.Logger.Feature.Users}&Action={IamConst.Logger.Action.Create}";
      var item = await fixture.WaitForItemAsync<AuditLogLiteDto>(path, ct);
      Assert.Equal(IamConst.System.ModuleName.ToLowerInvariant(), item.Module);
      Assert.Equal(IamConst.Logger.Feature.Users, item.Feature);
      Assert.Equal(IamConst.Logger.Action.Create, item.Action);

      using var response = await fixture.Admin.SendAsync(HttpMethod.Get, $"{Audits}/{item.Id}", cancellationToken: ct);
      await response.EnsureSuccessStatusCodeAsync(ct);
      var audit = await response.ReadResultDataAsync<AuditLogDto>(ct);
      Assert.Equal(item.Id, audit.Id);
      Assert.Equal(item.Description, audit.Description);
      Assert.Equal(fixture.UserId, audit.UserId);
      Assert.Equal(fixture.OrganizationId, audit.OrganizationId);
      Assert.Equal(user.Id, audit.TargetId);
      Assert.Equal(AuditPrivacyLevel.High, audit.PrivacyLevel);
      Assert.False(audit.Metadata.Contains(request.Password, StringComparison.Ordinal));
      Assert.DoesNotContain("password", audit.Metadata, StringComparison.OrdinalIgnoreCase);
   }
}
