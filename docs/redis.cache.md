# Redis Cache

This document explains Redis cache usage.

Redis messaging is documented in `redis.messaging-system.md`.

Redis caches parameters. IAM checks role permissions directly in PostgreSQL.

---

## Cache Overview

Redis is shared by all running API instances.

That means one instance can write a cache value and another instance can read it.

```text
┌─────────────────┐        ┌─────────────────┐
│ IAM API #1      │        │ IAM API #2      │
│ Parameter reads │        │ Parameter reads │
└────────┬────────┘        └────────┬────────┘
         │                          │
         │ read/write cache          │ read/write cache
         ↓                          ↓
┌────────────────────────────────────────────┐
│ Redis                                      │
│ - param:System.MaxRetry                    │
│ - param:UI.Theme                           │
└────────────────────────────────────────────┘
         │
         │ cache miss
         ↓
┌────────────────────────────────────────────┐
│ Database                                   │
│ - parameters                               │
│ - parameter overrides                      │
└────────────────────────────────────────────┘
```

Cache should make reads faster.

Database is still the source of truth.

---

## Why Cache Exists

Some data is read many times and changes rarely.

Examples:
- A system parameter value.

Without cache, every request may hit the database.

With Redis, all API instances share the same cached data.

This matters when the system runs more than one container or server.

---

## Redis Registration

Shared Infrastructure configures Redis cache.

File:
- `back/src/01.Shared/Shared.Infrastructure/SharedDependencyInjection.cs`

The parameter cache uses `IConnectionMultiplexer` and the Redis connection string.
It reads Redis hashes directly for parameters that support overrides.

## Role Permission Cache

IAM no longer caches grants. One PostgreSQL `EXISTS` query checks active roles, organization
scope and the active permission code together. A database failure denies role-based access.
The standalone HTTP client has a five-second timeout. There is no Redis read or Redis-backed
logging step in the decision path. Login, audit publication and business operations can
still depend on Redis. An audit failure after a commit cannot roll back that commit.

### Why use a single query?

A local Docker comparison used PostgreSQL 16, Redis 7, 20 distinct grants per role and
400 checks per path per role count after 40 warmups. Checks alternated between a grant
on the last role and a missing code. Both paths returned the same decisions.
The previous warm path queried PostgreSQL for role versions, then read Redis sequentially.

| Roles | PostgreSQL p95 / p99 (ms) | Warm versioned cache p95 / p99 (ms) |
| ---: | ---: | ---: |
| 1 | 4.71 / 5.26 | 5.61 / 7.41 |
| 4 | 5.00 / 5.82 | 12.09 / 14.34 |
| 8 | 4.72 / 6.16 | 18.40 / 22.81 |

These are single-client decision timings. Both warm paths used one SQL statement per
decision. The comparison did not measure production throughput or database CPU.
See [permission checks](service-architecture.md#permission-checks) for JWT rules and
[deployment modes](deployment-modes.md#permission-authorization) for upgrade and rollback.

---

## Parameter Cache

Class:
- `ParameterRedisCacheRepository`

Contract:
- `IParameterCacheRespository`

Location:
- `back/src/01.Shared/Shared.Infrastructure/Repositories`

Purpose:
- Cache resolved parameter values.
- Support static parameters.
- Support overridable parameters.
- Avoid creating one Redis key per user when no override exists.

Two Redis data structures are used:

| Parameter Type | Redis Type | Why |
| :--- | :--- | :--- |
| Static | String | One global value for everyone. |
| Overridable | Hash | One default value plus only existing overrides. |

Key prefix:

```text
param:
```

Example key:

```text
param:UI.Theme
```

---

## Static Parameters

Static parameters cannot be overridden.

They are stored as Redis strings.

Example:

```text
key   = param:System.MaxRetry
value = 3
```

Operations:
- Read with `StringGetAsync`.
- Write with `StringSetAsync`.
- Delete with `KeyDeleteAsync`.

Flow:

```text
ParameterService.GetValueAsync("System.MaxRetry")
        │
        ↓
ParameterRedisCacheRepository.GetAsync
        │
        ├── Redis string exists
        │       ↓
        │    return cached value
        │
        └── Redis key missing
                ↓
             query database
                ↓
             SetAsync writes Redis string
                ↓
             return value
```

---

## Overridable Parameters

Overridable parameters are stored as Redis hashes.

One hash is used per parameter.

Example:

```text
key = param:UI.Theme

fields:
default = Blue
{ownerId} = Black
{userId} = Green
```

Diagram:

```text
Redis Hash: param:UI.Theme
┌──────────────────────────────────────┐
│ field              │ value           │
├────────────────────┼─────────────────┤
│ default            │ Blue            │
│ owner-organization │ Black           │
│ user-123           │ Green           │
└──────────────────────────────────────┘
```

This is a value-pointer strategy.

The default value is stored once.

Only real overrides are stored as extra fields.

No user field is created when the user uses the default value.

This saves memory.

---

## Override Lookup

`ParameterRedisCacheRepository.GetAsync` reads fields in one Redis call.

Current fields:

```csharp
var values = await _database.HashGetAsync(
   redisKey,
   [DefaultField, organizationId.ToString(), userId.ToString()]);
```

Current priority:

1. User override field.
2. Owner override field.
3. Cache miss.

The method intentionally returns `null` when no override field exists.

Then `ParameterService` queries the database.

That lets the service decide if the correct result is:
- A specific override.
- The default parameter value.
- Not found.

Lookup flow:

```text
Request UI.Theme for user-123
        │
        ↓
HMGET param:UI.Theme default ownerId userId
        │
        ├── userId field exists
        │       ↓
        │    return user override
        │
        ├── ownerId field exists
        │       ↓
        │    return owner override
        │
        └── no override field
                ↓
             return null
                ↓
             ParameterService queries DB
```

Why return null instead of default here?

Because the cache does not know if the user has an override missing from Redis.

The service checks the database and then returns the correct value.

---

## Writing Parameters

`SetAsync` receives `ParameterValueDto`.

Important flags:
- `CanBeOverride`
- `IsOverride`

If `CanBeOverride` is false:
- Store as string.

If `CanBeOverride` is true:
- Store `default`.
- Store owner field only when `IsOverride` is true.

Example:

```csharp
await _database.HashSetAsync(redisKey, "default", parameter.DefaultValue);

if (parameter.IsOverride)
{
   await _database.HashSetAsync(redisKey, ownerId.ToString(), parameter.Value);
}
```

---

## Invalidation

Default parameter changed:
- Remove the whole parameter key.

```csharp
await _parameterCache.RemoveAsync(parameter.Key, cancellationToken);
```

Override changed:
- Remove only the override field.

```csharp
await _parameterCache.RemoveOverrideAsync(parameter.Key, ownerId, cancellationToken);
```

This keeps other cached values warm.

Invalidation diagram:

```text
Default value changed
        ↓
Delete whole key: param:UI.Theme

Override changed
        ↓
Delete one hash field: param:UI.Theme[{ownerId or userId}]
```

---

## Null Cache Repository

Class:
- `ParameterNullCacheRepository`

Purpose:
- Allows the application to run when Redis cache is disabled.
- Keeps `ParameterService` independent of Redis availability.
- Implements the same interface but does not store values.

Use it when Redis is not configured.

---

## Testing Rules

Parameter cache tests should verify:
- Static string cache hit.
- Static cache miss.
- Hash lookup with user override.
- Hash lookup with owner override.
- Missing override returns null.
- Override removal deletes only one hash field.
