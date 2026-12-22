# Backend Context For Frontend Agents

This file explains the backend at a practical level for frontend work.

See the [documentation index](../docs/readme.md) for module guides.

## Big Picture

The backend is a modular .NET system.

It uses Clean Architecture.

Business modules live under `back/src/`.

Important modules:
- `00.Core`
- `01.Shared`
- `02.Sentinel`
- `03.IAM`
- `04.Courier`

The admin frontend should call the Core API.

Core API hosts module endpoints in one process.

Core API is the main target for frontend development.

---

## Core API

Core API lives in:

```text
back/src/00.Core/Core.API
```

It loads module controllers through ASP.NET Core Application Parts.

Current local URL:

```text
https://localhost:4050
```

Use this when Core API is running from Visual Studio or the local .NET profile.

Current Docker URL:

```text
http://localhost:5050
```

Use this when Core API is running from Docker.

Swagger:

```text
https://localhost:4050/swagger/index.html
http://localhost:5050/swagger/index.html
```

Core health endpoint:

```text
GET /api/v1/core/health
```

---

## API Versioning

Most module endpoints use this shape:

```text
/api/v1/{module}/{resource}
```

Examples:

```text
/api/v1/iam/users
/api/v1/iam/organizations
/api/v1/iam/roles
/api/v1/iam/permissions
/api/v1/shared/parameters
```

Keep API path strings in frontend constants.

Do not duplicate paths across pages.

---

## Result Response Shape

The backend wraps many responses in a Result object.

Example:

```json
{
  "data": {
    "id": "00000000-0000-0000-0000-000000000000"
  },
  "messages": [],
  "isSuccess": true,
  "title": null
}
```

Unwrap Result responses in shared API helpers. Preserve pagination metadata when present. Pages consume the returned data and use the app notification provider for messages.

---

## Authentication

IAM owns authentication.

Login endpoint:

```text
POST /api/v1/iam/authentication/login
```

Login body:

```json
{
  "email": "admin@example.com",
  "password": "Password123!"
}
```

Login returns a JWT in the response data.

Authenticated requests must use:

```text
Authorization: Bearer {token}
```

Use the app auth provider in `front/apps/src/auth/AuthProvider.tsx`.

Store token access behind a helper.

Do not log tokens.

Do not store passwords.

---

## Authorization

The backend uses permission-based authorization.

Permission codes follow:

```text
module.resource.action
```

Examples:

```text
iam.users.read
iam.users.write
iam.roles.assign
iam.permissions.assign
```

Backend permission constants live in:

```text
back/src/03.IAM/IAM.Domain/IamPermission.cs
```

The frontend may mirror these constants for UI behavior.

Keep frontend permission constants in one file.

Frontend permission checks are for UX only.

The backend remains the source of truth.

---

## IAM Module

IAM means Identity and Access Management.

IAM owns:
- organizations
- users
- roles
- permissions
- login
- authorization data
- IAM audit events

IAM module path:

```text
back/src/03.IAM
```

Main frontend resources should likely start with:
- organizations
- users
- roles
- permissions

---

## Important IAM and Shared Endpoints

These examples follow the [Shared controllers](../back/src/01.Shared/Shared.API/Controllers) and [IAM controllers](../back/src/03.IAM/IAM.API/Controllers). Check action signatures for query parameters and request bodies.

### Authentication

```text
POST   /api/v1/iam/authentication/login
```

### Authorization

```text
POST   /api/v1/iam/authorization/check
```

### Organizations

```text
GET    /api/v1/iam/organizations/{id}
GET    /api/v1/iam/organizations
GET    /api/v1/iam/organizations/lookup
POST   /api/v1/iam/organizations
PUT    /api/v1/iam/organizations/{id}
PATCH  /api/v1/iam/organizations/{id}/code
DELETE /api/v1/iam/organizations/{id}
GET    /api/v1/iam/organizations/profile
PUT    /api/v1/iam/organizations/profile
DELETE /api/v1/iam/organizations/profile
```

### Shared parameters

```text
GET    /api/v1/shared/parameters/{id}
GET    /api/v1/shared/parameters
GET    /api/v1/shared/parameters/my-organization
GET    /api/v1/shared/parameters/me
GET    /api/v1/shared/parameters/value
PUT    /api/v1/shared/parameters/{id}
PUT    /api/v1/shared/parameters/{id}/override
DELETE /api/v1/shared/parameters/{id}/override
```

### Permissions

```text
GET    /api/v1/iam/permissions
PUT    /api/v1/iam/permissions/{id}
```

### Roles

```text
GET    /api/v1/iam/roles
GET    /api/v1/iam/roles/{id}
POST   /api/v1/iam/roles
PUT    /api/v1/iam/roles/{id}
DELETE /api/v1/iam/roles/{id}
GET    /api/v1/iam/roles/{id}/permissions
GET    /api/v1/iam/roles/{id}/available-permissions
POST   /api/v1/iam/roles/permissions/assign
DELETE /api/v1/iam/roles/permissions/unassign
```

### User access

```text
POST   /api/v1/iam/user-access/roles/assign
DELETE /api/v1/iam/user-access/roles/unassign
GET    /api/v1/iam/user-access/users/{userId}/available-roles
GET    /api/v1/iam/user-access/users/{userId}/permissions
GET    /api/v1/iam/user-access/users/{userId}/permission-codes
GET    /api/v1/iam/user-access/users/{userId}/roles
```

### Users

```text
GET    /api/v1/iam/users/{id}
GET    /api/v1/iam/users
GET    /api/v1/iam/users/lookup
POST   /api/v1/iam/users
PUT    /api/v1/iam/users/{id}
PATCH  /api/v1/iam/users/{id}/organization-admin
PATCH  /api/v1/iam/users/{id}/support-user
DELETE /api/v1/iam/users/{id}
GET    /api/v1/iam/users/profile
PUT    /api/v1/iam/users/profile
PATCH  /api/v1/iam/users/profile/password
DELETE /api/v1/iam/users/profile
```

---

## DTO Naming

Backend DTOs use names like:
- `UserDto`
- `UserCreateRequest`
- `UserUpdateRequest`
- `OrganizationDto`
- `OrganizationCreateRequest`
- `RoleDto`
- `RoleCreateRequest`
- `PermissionDto`
- `ParameterDto`
- `ParameterValueDto`

Use matching TypeScript names when possible.

This makes frontend and backend easier to compare.

---

## Search Requests

Backend search endpoints often use query request objects.

Examples:
- `RoleSearchRequest`
- `PermissionSearchRequest`
- `ParameterSearchRequest`
- `OrganizationSearchRequest`

Frontend filters should map to these query parameters.

Keep query parameter names as constants when reused.

---

## Multi-Tenancy

Organizations own users and organization-specific roles.

The backend enforces ownership.

Frontend must still pass the correct organization id when creating users or organization roles.

Do not rely on frontend filtering for security.

Backend authorization and ownership checks are the source of truth.

---

## Parameters

Shared.API exposes parameters through the Shared and Core hosts.

Parameters can have default values and override values.

Example parameter:

```text
IAM.Security.MaxPasswordAgeInDays
```

The value endpoint can return:
- `value`
- `defaultValue`
- `isOverride`
- `parameterOverrideId`
- `overrideType`

Use the parameter ID for PUT and the override ID for DELETE on `/api/v1/shared/parameters/{id}/override`.

---

## E2E Tests As Flow Documentation

The Core E2E tests are useful examples of real API flows.

Path:

```text
back/tests/e2e/Core.API.EndToEnd.Tests
```

Read scenario files when building frontend workflows.

Important files:

```text
IAM/OrganizationEndToEndTests.cs
IAM/UserEndToEndTests.cs
IAM/RoleEndToEndTests.cs
IAM/PermissionEndToEndTests.cs
Shared/ParameterEndToEndTests.cs
Infrastructure/AuthenticatedCoreApiClient.cs
```

The authenticated test client shows working endpoint calls.

Use it as a backend integration reference.

---

## Local Development

Recommended local backend for frontend work:

```text
https://localhost:4050
```

Use this for Visual Studio or local .NET runs.

If using Docker:

```text
http://localhost:5050
```

Use this for `docker-compose.core.yaml`.

Keep frontend API base URL in environment configuration.

Do not hardcode it in pages.

Suggested frontend env variable:

```text
VITE_CORE_API_URL=https://localhost:4050
```

Docker example:

```text
VITE_CORE_API_URL=http://localhost:5050
```

---

## When More Detail Is Needed

Read these docs:

```text
back/src/00.Core/00.core.md
docs/00.core.e2e-tests.md
docs/deployment-modes.md
docs/docker.md
docs/redis.cache.md
docs/03.iam.entities.md
back/src/03.IAM/readme.md
back/src/01.Shared/readme.md
```

Read backend source when docs are not enough.

Do not guess endpoint contracts.
