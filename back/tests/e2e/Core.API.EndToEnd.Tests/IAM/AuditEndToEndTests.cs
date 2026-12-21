using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain;
using Shared.Domain.Enums;
using Shared.Domain.Events;
using StackExchange.Redis;
using System.Text.Json;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class AuditEndToEndTests(IamFixture fixture)
{
   // Scenario: Registration publishes a sanitized audit event and a welcome request
   // Given a unique organization registration
   // When the API creates the organization
   // Then Redis contains one matching welcome request addressed to its administrator
   // And the creation audit has the expected description and privacy level
   // And neither event contains the submitted password
   [Fact]
   public async Task Registration_ShouldPublishSafeAuditAndWelcomeEvents()
   {
      var ct = TestContext.Current.CancellationToken;
      var request = ScenarioDataFactory.CreateOrganization();
      var organization = await fixture.Core.Api.CreateOrganizationAsync(request, ct);
      var redis = fixture.Core.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();
      var messages = await ReadEventsAsync<UserMessageEvent>(redis, SharedConst.Redis.UserMessageEventsStream, ct);
      var welcome = Assert.Single(messages, e => e.Payload.OrganizationId == organization.Id);
      Assert.Equal(SharedConst.Event.Name.UserMessageRequested, welcome.EventName);
      Assert.Equal(IamConst.Templates.OrganizationWelcome, welcome.Payload.TemplateKey);
      Assert.Equal(request.User.Email, welcome.Payload.Recipient);
      var audits = await ReadEventsAsync<AuditLogEvent>(redis, SharedConst.Redis.AuditLogEventsStream, ct);
      var audit = Assert.Single(audits, e => e.Payload.TargetId == organization.Id);
      Assert.Equal(SharedConst.Event.Name.AuditLogRequested, audit.EventName);
      Assert.Equal(IamConst.Logger.Feature.Organizations, audit.Payload.Feature);
      Assert.Equal(IamConst.Logger.Action.Create, audit.Payload.Action);
      // Avoid printing event bodies or credentials in assertion diagnostics.
      Assert.False(JsonSerializer.Serialize(welcome).Contains(request.User.Password, StringComparison.Ordinal));
      Assert.False(JsonSerializer.Serialize(audit).Contains(request.User.Password, StringComparison.Ordinal));
      Assert.DoesNotContain("password", audit.Payload.Metadata, StringComparison.OrdinalIgnoreCase);
      Assert.Equal(AuditPrivacyLevel.Medium, audit.Payload.PrivacyLevel);
      Assert.Equal($"Created organization {organization.Name}", audit.Payload.Description);
   }

   private static async Task<IntegrationEvent<T>[]> ReadEventsAsync<T>(
      IDatabase redis, string stream, CancellationToken cancellationToken = default)
   {
      var entries = await redis.StreamRangeAsync(stream).WaitAsync(cancellationToken);
      return entries.Select(entry => JsonSerializer.Deserialize<IntegrationEvent<T>>(
         entry[SharedConst.Redis.EventFieldName].ToString(), JsonSerializerOptions.Web)!).ToArray();
   }
}
