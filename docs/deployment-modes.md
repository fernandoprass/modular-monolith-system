# Deployment Modes

The system supports two API deployment modes.

Both modes use the same module code.

The difference is the host process.

---

## 1. Modular Monolith Mode

Modular monolith mode runs all module APIs from Core API.

Host project:

```text
back/src/00.Core/Core.API
```

Core API loads module controllers with Application Parts.

It starts:
- IAM endpoints
- Sentinel endpoints
- Courier endpoints

All endpoints use one HTTP port.

Current URLs:

| Environment | URL |
| :--- | :--- |
| Local HTTPS | `https://localhost:4050` |
| Docker | `http://localhost:5050` |

Use this mode when you want one application process.

### Core Docker Publish Notes

Core API references the module API projects.

Those module API projects have their own `appsettings*.json` files.

When Core API is published, only Core API configuration files should be copied to the publish folder.

Module `appsettings*.json` files are excluded during Core publish.

This avoids duplicate publish output files.

Standalone module publish still keeps each module's own configuration files.

Core Docker publish also runs MSBuild with one process:

```text
/p:BuildInParallel=false
/m:1
```

This avoids Linux container file copy races during publish.

---

## 2. Standalone Module API Mode

Standalone mode runs each module API separately.

Host projects:

```text
back/src/03.IAM/IAM.API
back/src/01.Shared/Shared.API
back/src/02.Sentinel/Sentinel.API
back/src/04.Courier/Courier.API
```

Each API keeps its own:
- Controllers
- Startup
- Configuration
- Dockerfile
- Port

Current URLs:

| API | Docker URL | Local HTTPS URL |
| :--- | :--- | :--- |
| IAM API | `http://localhost:5055` | `https://localhost:4055` |
| Sentinel API | `http://localhost:5056` | `https://localhost:4056` |
| Courier API | `http://localhost:5057` | `https://localhost:4057` |

Use this mode when you want module-by-module deployment.

---

## 3. Shared Registration

Both modes use the same module registration methods.

Examples:

```csharp
builder.Services.AddIamModule(builder.Configuration);
builder.Services.AddSentinelModule(builder.Configuration);
builder.Services.AddCourierModule(builder.Configuration);
```

Core API calls all module methods.

Standalone APIs call only their own module method.

### API host baseline

| Host | Controllers | Permission evaluator | Configured API version readers | Exception log destination |
| --- | --- | --- | --- | --- |
| Core | Core, Shared, IAM, Sentinel, Courier | Local IAM evaluator | URL and `X-Api-Version` | Redis, labeled Core |
| Shared | Shared | Remote IAM evaluator | URL | Redis, labeled Shared |
| IAM | IAM | Local IAM evaluator | URL and `X-Api-Version` | Redis, labeled IAM |
| Sentinel | Sentinel | Remote IAM evaluator | URL and `X-Api-Version` | Direct write through the Sentinel unit of work |
| Courier | Courier | Remote IAM evaluator | URL and `X-Api-Version` | Redis, labeled Courier |

All five hosts configure Bearer as the default authentication scheme and validate
the issuer, audience, signature and lifetime against Shared's security configuration.
They require a JWT secret, use the library's default clock skew, and configure no
custom Bearer events. Core and IAM preserve raw claims and explicitly select
`sub` as the name claim and `role` as the role claim. The other hosts use the
library's default inbound mapping and name and role claim types.

All hosts configure version 1 as the default and enable version reporting.
The versioned controller routes still require the URL segment. The hosts omit
`AddApiVersioning().AddMvc()`. In all five hosts, the Phase 1 MVC test route
returns 200 for a declared v1 request, an undeclared v2 request, and a v1 request
with a conflicting `X-Api-Version: 2` header. It returns 404 when the URL segment
is missing and omits `api-supported-versions`. Phase 2 needs to decide whether to
enforce the declared versions and version headers as part of centralizing
configuration. Core enables Swagger in Development. Shared, Sentinel and Courier
map OpenAPI there. IAM registers the endpoint explorer.

Each host registers its own exception handler and uses the Shared response writer.
The response carries a server request ID and a generic message from the Shared
exception response factory. Business response translation runs through the
module's translation provider. The handler captures the original route template
before handing off to its log destination. Sentinel writes directly to avoid
feeding its own failures back into the stream it consumes.

| Host | Persistence configuration | Module workers enabled by default |
| --- | --- | --- |
| Core | IAM and Shared PostgreSQL, Sentinel and Courier MongoDB, Redis | Sentinel and Courier workers |
| Shared | Shared PostgreSQL, Redis for event publication and parameter caching | None |
| IAM | IAM PostgreSQL, also used by its Shared registrations, Redis for event publication and parameter caching | None |
| Sentinel | Sentinel MongoDB and Redis | Audit and system log consumers |
| Courier | Courier MongoDB, Shared PostgreSQL and Redis | Index initializer, message request consumer and email delivery worker |

All hosts resolve `IUserContext` per request through `AspNetUserContext`.
Core composes the IAM, Sentinel and Courier registration methods. IAM and Courier
each call `AddSharedInfrastructure`, so Core receives overlapping Shared service
registrations. Sentinel uses Shared authorization and user context and has no
Shared PostgreSQL dependency.

---

## 4. Controller Ownership

Controllers belong to module API projects.

Core API must not copy them.

Example:

```text
IAM.API/Controllers/UserController.cs
```

Core API loads that controller assembly.

It does not create another `UserController`.

---

## 5. Choosing A Mode

Use Core API when:
- You want one running API.
- You want one Swagger page.
- You want one port for all modules.
- You want modular monolith deployment.

Use standalone APIs when:
- You want separate processes.
- You want separate ports.
- You want to deploy one module without the others.
- You want to test a module host in isolation.

Both modes are valid.

Do not remove standalone APIs.

## Permission authorization

Core and standalone IAM register the local evaluator. Other standalone APIs call
`POST /api/v1/iam/authorization/check` with the original bearer token and
`X-Internal-Api-Key`. Configure `Iam__BaseUrl` and `Iam__InternalApiKey` on each caller.
The key must match IAM's `InternalApi__Key`. Use a trusted internal address and protect
the connection with TLS outside isolated development networks. Redirects are disabled.

The internal endpoint requires authentication and the internal key. It has no additional
permission requirement, which prevents recursion. Standalone callers reject missing keys
and invalid base URLs at startup. Use a URL ending in a slash. A failed request, wrong
key or five-second timeout denies access.

| Caller environment | IAM base URL |
| --- | --- |
| Local IAM HTTPS launch profile | `https://localhost:4055/` |
| Module Compose network | `http://iam-api:8080/` |

Use the HTTPS listener directly. The checked-in Kestrel endpoints take precedence
over launch profile URLs. For example, Courier specifies HTTPS port 4057 in appsettings
and 7271 in its launch profile. Check the startup log when overriding those settings.
For an HTTP-only development host set `Kestrel__Endpoints__Http__Url` explicitly
and use that exact listener as the caller's base URL. Supply the key through a secret manager or local environment. Compose maps
`INTERNAL_API_KEY` to both sides. The Bruno request under `03.iam/Auth/check permission`
reads the same process variable and the collection's bearer token.

### Upgrade and rollback

1. Pause grant changes and drain all legacy Core, IAM and standalone instances, including
   in-flight requests and seed jobs. Mixed versions are unsupported. An older reader can
   keep accepting a revoked grant from `role:{id}` or `role:v2:{id}`.
2. Deploy IAM and its callers together. Check health, a known grant and a known denial.
   Revoke a test grant and repeat with the same token before reopening traffic. The new
   hosts ignore both old key formats. Existing keys may expire after every old host stops.
3. For rollback, pause writes and drain every new instance. Remove both legacy role-key
   formats for this deployment only. Preserve parameter keys, streams and other tenants'
   data. If Redis is shared without a deployment prefix, use the deployment's role IDs.
   Restore the compatible hosts together. Require fresh logins for login-populated caches,
   verify revocation and organization isolation, then reopen traffic.

See [membership and token lifetime](service-architecture.md#membership-and-token-lifetime).
