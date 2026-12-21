using Core.API.EndToEnd.Tests.Infrastructure;
using Courier.Domain.DTOs.Responses;
using Courier.Domain.Enums;
using IAM.Domain;
using MongoDB.Driver;
using Shared.Domain.DTOs.Responses;
using System.Text.Json;

namespace Core.API.EndToEnd.Tests.CrossModule;

[Collection<MessagingCollection>]
public class CourierEndToEndTests(MessagingFixture fixture)
{
   private const string Notifications = "/api/v1/notifications";

   // Scenario: IAM registration queues a welcome email and a personal notification
   // Given an English welcome template and an administrator with notification access
   // When IAM registers the organization and Courier consumes its welcome event
   // Then the rendered email is pending and the administrator has one unread notification
   // When the administrator marks it as read
   // Then it has a read timestamp and the unread count drops to zero
   // And deleting it removes it from the notification list
   [Fact]
   public async Task Registration_ShouldQueueEmailAndSupportNotificationLifecycle()
   {
      var ct = TestContext.Current.CancellationToken;
      var today = DateTime.UtcNow.Date;
      var path = $"{Notifications}?DateFrom={today.AddDays(-1):yyyy-MM-dd}&DateTo={today.AddDays(1):yyyy-MM-dd}";
      var notification = await fixture.WaitForItemAsync<NotificationLiteDto>(path, ct);
      var welcome = $"Welcome {fixture.OrganizationName}.";
      Assert.Equal("Welcome", notification.Title);
      Assert.Equal(welcome, notification.Message);
      Assert.Equal(NotificationStatus.Unread, notification.Status);
      Assert.Null(notification.ReadAt);
      Assert.Equal(1, await UnreadAsync(ct));

      var email = await fixture.Courier.Emails.Find(e => e.UserId == fixture.UserId &&
         e.TemplateKey == IamConst.Templates.OrganizationWelcome).SingleAsync(ct);
      Assert.Equal(fixture.OrganizationId, email.OrganizationId);
      Assert.Equal(fixture.Email, email.Recipient);
      Assert.Equal(welcome, email.Subject);
      Assert.Equal($"<p>{welcome}</p>", email.Body);
      Assert.Equal(EmailStatus.Pending, email.Status);
      Assert.Null(email.SentAt);

      var itemPath = $"{Notifications}/{notification.Id}";
      using var mark = await fixture.Admin.SendAsync(HttpMethod.Patch, $"{itemPath}/read", cancellationToken: ct);
      await mark.EnsureSuccessStatusCodeAsync(ct);
      var read = await fixture.WaitForItemAsync<NotificationLiteDto>(path, ct);
      Assert.Equal(notification.Id, read.Id);
      Assert.Equal(NotificationStatus.Read, read.Status);
      Assert.NotNull(read.ReadAt);
      Assert.Equal(0, await UnreadAsync(ct));

      using var delete = await fixture.Admin.SendAsync(HttpMethod.Delete, itemPath, cancellationToken: ct);
      await delete.EnsureSuccessStatusCodeAsync(ct);
      using var list = await fixture.Admin.SendAsync(HttpMethod.Get, path, cancellationToken: ct);
      await list.EnsureSuccessStatusCodeAsync(ct);
      var page = await list.ReadResultDataAsync<PagedResultDto<NotificationLiteDto>>(ct);
      Assert.Empty(page.Items);
      Assert.Equal(0, page.TotalCount);
   }

   private async Task<int> UnreadAsync(CancellationToken cancellationToken = default)
   {
      using var response = await fixture.Admin.SendAsync(HttpMethod.Get, $"{Notifications}/unread-count", cancellationToken: cancellationToken);
      await response.EnsureSuccessStatusCodeAsync(cancellationToken);
      using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
      return body.RootElement.GetProperty("data").GetInt32();
   }
}
