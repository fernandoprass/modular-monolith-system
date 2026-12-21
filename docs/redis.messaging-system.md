# Redis Messaging System

For cache keys and invalidation, see [Redis cache](redis.cache.md).

## Architecture Overview

Modules publish events through Shared. The destination module owns persistence. For example, IAM can record a login without accessing Sentinel collections.

```text
Producer -> Redis stream       -> Consumer         -> Storage
IAM      -> audit-log-events   -> AuditLogConsumer -> Sentinel MongoDB
API      -> system-log-events  -> SystemLogConsumer -> Sentinel MongoDB
IAM      -> courier-message-requests -> MessageRequestConsumer -> Courier MongoDB
```

## Streams

Redis Streams work like an append-only message log.

A producer appends events to a stream.

A consumer group reads entries from the stream.

The consumer acknowledges the entry after processing.

Unexpected failures can leave entries pending. Courier also acknowledges invalid messages that it discards.

That makes it possible to inspect or retry pending messages.

Current streams:

| Stream | Event | Consumer |
| --- | --- | --- |
| `audit-log-events` | `AuditLogEvent` | `AuditLogConsumer` |
| `system-log-events` | `SystemLogEvent` | `SystemLogConsumer` |
| `courier-message-requests` | `UserMessageEvent` | `MessageRequestConsumer` reads the payload as `CourierMessageRequest` |

Courier's stream constant references `SharedConst.Redis.UserMessageEventsStream`. New messages go to `courier-message-requests`. Entries previously published to `user-message-events` stay there and are not replayed. Rebuild and deploy publishers with the updated Shared library to switch them to the new destination.

Sentinel-specific consumer group names are centralized in `SentinelConst.Redis`.

---

## File Structure

The messaging contract starts in Shared.

Sentinel and Courier own their respective consumers.

### Shared

```text
back/src/01.Shared/
├── Shared.Domain/
│   ├── Events/
│   │   ├── AuditLogEvent.cs
│   │   ├── SystemLogEvent.cs
│   │   └── UserMessageEvent.cs
│   ├── Enums/
│   │   ├── AuditPrivacyLevel.cs
│   │   ├── SystemLogLevel.cs
│   │   └── SystemLogStatus.cs
│   ├── Interfaces/
│   │   └── IEventPublisher.cs
│   └── SharedConst.cs
└── Shared.Infrastructure/
    └── Messaging/
        └── RedisEventPublisher.cs
```

Notes:
- Event contracts are in Domain because modules can reference them.
- Redis implementation is in Infrastructure because Redis is an external dependency.
- Constants like stream names are in `SharedConst.Redis`.

### Sentinel

```text
back/src/02.Sentinel/
├── Sentinel.Domain/
│   ├── Entities/
│   │   ├── AuditLog.cs
│   │   └── SystemLog.cs
│   ├── Interfaces/
│   │   ├── ISentinelUnitOfWork.cs
│   │   └── Repositories/
│   │       ├── IAuditLogRepository.cs
│   │       └── ISystemLogRepository.cs
│   ├── QueryRepositories/
│   │   └── ISentinelLogQueryRepository.cs
│   └── SentinelConst.cs
├── Sentinel.Infrastructure/
│   ├── BackgroundServices/
│   │   ├── RedisStreamConsumer.cs
│   │   ├── AuditLogConsumer.cs
│   │   └── SystemLogConsumer.cs
│   ├── Repositories/
│   │   ├── AuditLogRepository.cs
│   │   └── SystemLogRepository.cs
│   ├── UoW/
│   │   └── SentinelUnitOfWork.cs
│   └── SentinelDbContext.cs
└── Sentinel.API/
    ├── Controllers/
    │   └── LogController.cs
    └── Program.cs
```

Notes:
- Consumers are background services.
- Consumers persist data through `ISentinelUnitOfWork`.
- API controllers read logs through application/query services.

---

## Shared Publisher

The publisher contract lives in Shared Domain.

File:
- `back/src/01.Shared/Shared.Domain/Interfaces/IEventPublisher.cs`

Methods:

```csharp
Task PublishAuditLogEventAsync(AuditLogEvent auditEvent, CancellationToken cancellationToken = default);
Task PublishSystemLogEventAsync(SystemLogEvent systemLog, CancellationToken cancellationToken = default);
Task PublishUserMessageEventAsync(UserMessageEvent messageRequest, CancellationToken cancellationToken = default);
```

Implementation:
- `back/src/01.Shared/Shared.Infrastructure/Messaging/RedisEventPublisher.cs`

The implementation uses:
- `IConnectionMultiplexer`
- `IDatabase.StreamAddAsync` for streams

Important behavior:
- Events are serialized as JSON.
- The Redis stream field name is `event`.
- The publisher checks `CancellationToken`.
- The publisher does not know Sentinel.

---

## Publishing an Audit Event

Use audit events for business actions.

Examples:
- Login success or failure.
- User updated.
- Role assigned.
- Parameter override deleted.

Most services should not manually build the whole event every time.

Prefer module helpers.

Example:
- IAM uses `IamEventPublisher.NotifyAuditLogAsync`.

Small direct example:

```csharp
await _eventPublisher.PublishAuditLogEventAsync(new AuditLogEvent
{
   Module = "iam",
   Feature = "users",
   Action = "update",
   PrivacyLevel = AuditPrivacyLevel.Medium,
   Description = "Updated user",
   UserId = _userContext.UserId,
   OrganizationId = _userContext.OrganizationId,
   TargetId = user.Id,
   IpAddress = _userContext.IpAddress,
   UserAgent = _userContext.UserAgent,
   Metadata = JsonSerializer.Serialize(new { user.Id })
}, cancellationToken);
```

Rules:
- `Module` is the module name in lowercase.
- `Feature` is the domain area, like `users`, `roles`, `permissions`.
- `Action` is generic, like `create`, `update`, `assign`, `unassign`.
- `Metadata` must be valid JSON.
- Do not put passwords or secrets in metadata.

---

## Publishing a System Log Event

Use system logs for technical errors.

Examples:
- Unhandled exception.
- Background worker failure.
- Infrastructure failure.

IAM and other modules publish system logs through Shared exception handling.

Sentinel persists its own API exceptions directly.

That avoids losing Sentinel errors if Redis is unavailable.

Small example:

```csharp
await _eventPublisher.PublishSystemLogEventAsync(new SystemLogEvent
{
   Level = SystemLogLevel.Error,
   Status = SystemLogStatus.Error,
   Module = "IAM.API",
   Message = exception.Message,
   Exception = exception.GetType().Name,
   StackTrace = exception.StackTrace,
   RequestId = httpContext.TraceIdentifier,
   UserId = _userContext.UserId,
   OrganizationId = _userContext.OrganizationId
}, cancellationToken);
```

---

## Publishing a User Message Event

Use user message events when a module wants Courier to notify a user.

Courier decides which channels to create by reading the template.

The selected template language can create:
- an email
- a notification
- both

Small example:

```csharp
await _eventPublisher.PublishUserMessageEventAsync(new UserMessageEvent(
   organizationId,
   userId,
   "iam",
   "users",
   "user-welcome",
   "en-US",
   "person@example.com",
   new Dictionary<string, string>
   {
      ["user.name"] = "Ana"
   }), cancellationToken);
```

Rules:
- `Module` is the source module, like `iam`.
- `Feature` is the source feature, like `users`.
- `TemplateKey` identifies the Courier template.
- `Recipient` can be null when only notification is needed.
- Do not put secrets in template values.

---

## Consumers

Consumers live in the module that owns the destination behavior.

Sentinel consumes audit and system logs.

Courier consumes user message requests.

Files:
- `back/src/02.Sentinel/Sentinel.Infrastructure/BackgroundServices/RedisStreamConsumer.cs`
- `back/src/02.Sentinel/Sentinel.Infrastructure/BackgroundServices/AuditLogConsumer.cs`
- `back/src/02.Sentinel/Sentinel.Infrastructure/BackgroundServices/SystemLogConsumer.cs`
- `back/src/04.Courier/Courier.Infrastructure/BackgroundServices/MessageRequestConsumer.cs`

`RedisStreamConsumer<TEvent>` contains the generic stream loop.

It handles:
- Creating the consumer group.
- Reading entries with `StreamReadGroupAsync`.
- Deserializing JSON.
- Calling `ProcessEventAsync`.
- Acknowledging successful entries.
- Logging failures.
- Delaying when the stream is empty.
- Backoff after errors.

Concrete consumers only define:
- Stream name.
- Consumer group.
- Consumer name prefix.
- Display name.
- Error message.
- How to map the event to Sentinel entities.

Courier has its own consumer because it creates emails and notifications from templates.

---

## Consumer Scope Rule

Hosted services are singletons.

Repositories and unit of work are scoped.

So consumers must create a scope before resolving scoped services.

Example:

```csharp
using var scope = _serviceProvider.CreateScope();
var unitOfWork = scope.ServiceProvider.GetRequiredService<ISentinelUnitOfWork>();
```

Do not inject scoped repositories directly into a hosted service constructor.

That will fail service validation.

---

## Sentinel consumer flow

1. Read the audit or system log event and resolve `ISentinelUnitOfWork` inside a scope.
2. Map the event using the [Sentinel factories](02.sentinel.entities.md#4-event-mapping). System log properties are serialized to JSON.
3. The repository writes to MongoDB. `SaveChangesAsync` is a no-op in this unit of work.
4. Acknowledge the stream entry after successful processing.

---

## How To Add a New Stream Consumer

Use this when a future module needs durable message processing.

Steps:

1. Create an event contract in Shared Domain if multiple modules use it.
2. Add stream constants.
3. Add a publisher method if needed.
4. In Sentinel, inherit `RedisStreamConsumer<TEvent>`. Other modules can own a separate consumer, as Courier does.
5. Implement `ProcessEventAsync`.
6. Register it as hosted service.
7. Add tests for processing and bad payload behavior.

Skeleton:

```csharp
public class MyEventConsumer(
   IConnectionMultiplexer redis,
   IServiceProvider serviceProvider,
   ILogger<MyEventConsumer> logger)
   : RedisStreamConsumer<MyEvent>(redis, logger)
{
   protected override string ExpectedEventName => "my-event";
   protected override string StreamName => "my-events";
   protected override string ConsumerGroup => "my-consumer-group";
   protected override string ConsumerNamePrefix => "my-consumer";
   protected override string ConsumerDisplayName => "My event consumer";
   protected override string ProcessingErrorMessage => "Error processing my event";

   protected override async Task ProcessEventAsync(MyEvent eventData, CancellationToken cancellationToken)
   {
      using var scope = serviceProvider.CreateScope();

      // Resolve scoped dependencies here.
      // Map event to module behavior here.
   }
}
```

---

## Troubleshooting

Open the Redis CLI from the repository root.

```bash
docker compose --env-file infra/.env -f infra/docker-compose.redis.yaml exec redis redis-cli
```

Useful commands:

```bash
XLEN audit-log-events
XINFO STREAM audit-log-events
XINFO GROUPS audit-log-events
XPENDING audit-log-events sentinel-audit-consumer
XREAD STREAMS audit-log-events 0
```

Common problems:

| Problem | Check |
| --- | --- |
| Consumer does not process events | Is Sentinel running? Is the consumer group created? |
| Events are stuck pending | Consumer failed after reading. Check Sentinel logs. |
| Event cannot deserialize | Check event contract and JSON shape. |
| App cannot connect to Redis | Check connection string and Docker network. |

---

## Design Rules

- Publishers must not reference Sentinel entities.
- Consumers must not contain business logic from source modules.
- Events should contain enough context to persist the log.
- Events should not contain secrets.
- Use streams for durable processing.
