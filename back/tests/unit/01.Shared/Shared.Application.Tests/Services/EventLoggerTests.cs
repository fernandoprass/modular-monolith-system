using FluentAssertions;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Application.Services;
using Shared.Domain;
using Shared.Domain.Enums;
using Shared.Domain.Events;
using Shared.Domain.Interfaces;

namespace Shared.Application.Tests.Services;

public class EventLoggerTests
{
   private readonly IEventPublisher _publisher = Substitute.For<IEventPublisher>();
   private readonly IUserContext _user = Substitute.For<IUserContext>();
   private static CancellationToken Token => TestContext.Current.CancellationToken;

   [Fact]
   public async Task AuditIncludesCallerPolicyAndSerializedMetadata()
   {
      _user.OrganizationId.Returns(Guid.NewGuid());
      _user.UserId.Returns(Guid.NewGuid());
      _user.IpAddress.Returns("127.0.0.1");
      _user.UserAgent.Returns("agent");
      var target = Guid.NewGuid();
      var logger = new EventLogger(_publisher, _user);

      await logger.LogAuditAsync(SharedConst.System.ModuleName, SharedConst.Logger.Feature.Security,
         SharedConst.Logger.Action.Update, AuditPrivacyLevel.High, RetentionPolicy.Compliance,
         "Updated parameter", target, new { Key = "Example" }, cancellationToken: Token);

      await _publisher.Received(1).PublishAuditLogEventAsync(Arg.Is<AuditLogEvent>(e =>
         e.Module == "shared" && e.UserId == _user.UserId && e.OrganizationId == _user.OrganizationId &&
         e.IpAddress == _user.IpAddress && e.UserAgent == _user.UserAgent && e.TargetId == target &&
         e.PrivacyLevel == AuditPrivacyLevel.High && e.RetentionPolicy == RetentionPolicy.Compliance &&
         e.Metadata == "{\"Key\":\"Example\"}"), Token);
   }

   [Fact]
   public async Task WorkerIdentityOverridesContextAndExceptionTextIsOmitted()
   {
      _user.OrganizationId.Returns(Guid.NewGuid());
      _user.UserId.Returns(Guid.NewGuid());
      var organizationId = Guid.NewGuid();
      var userId = Guid.NewGuid();
      var logger = new EventLogger(_publisher, _user);
      var properties = new Dictionary<string, object> { ["retryCount"] = 2 };

      await logger.LogSystemAsync(SharedConst.System.ModuleName, SystemLogLevel.Error, SystemLogStatus.Failure,
         "Delivery failed", new InvalidOperationException("private value"), organizationId, userId, properties, Token);

      await _publisher.Received(1).PublishSystemLogEventAsync(Arg.Is<SystemLogEvent>(e =>
         e.OrganizationId == organizationId && e.UserId == userId && e.Properties == properties &&
         e.Exception == nameof(InvalidOperationException) && e.StackTrace == null &&
         e.Message == "Delivery failed" && e.Status == SystemLogStatus.Failure && e.Level == SystemLogLevel.Error), Token);
   }

   [Fact]
   public async Task MissingWorkerIdentityRemainsNull()
   {
      var logger = new EventLogger(_publisher, _user);
      SystemLogEvent? published = null;
      _publisher.PublishSystemLogEventAsync(Arg.Do<SystemLogEvent>(e => published = e), Token).Returns(Task.CompletedTask);

      await logger.LogSystemAsync(SharedConst.System.ModuleName, SystemLogLevel.Warning,
         SystemLogStatus.Failure, "Invalid message", cancellationToken: Token);

      published.Should().NotBeNull();
      published!.OrganizationId.Should().BeNull();
      published.UserId.Should().BeNull();
   }
}
