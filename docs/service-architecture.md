# Building a backend service

Use the IAM User feature as a model for a new HTTP service. Start with one operation. Define its request, response, permission and organization scope before choosing repositories.

## Starting a module

Use the [module generator](../infra/templates/module/README.md) to create the projects, health endpoint and tests. The [standalone startup template](../infra/templates/module/API/Program.cs.template) registers shared JWT authentication, API versioning and exception handling. Keep module services in the module registration extension. Core calls that extension and discovers the module's controllers while retaining its own authentication, permission evaluator and exception handler.

## Which components do I need?

| Component | When to use it | IAM example |
| --- | --- | --- |
| Controller | Expose an HTTP operation. Bind inputs, require permission and translate the result into an HTTP response. | [UserController](../back/src/03.IAM/IAM.API/Controllers/UserController.cs) |
| Service | Coordinate the use case, including ownership, validation, domain behavior, persistence and events. | [IUserService](../back/src/03.IAM/IAM.Application/Contracts/IUserService.cs) and [UserService](../back/src/03.IAM/IAM.Application/Services/UserService.cs) |
| Validator | Check request fields and facts supplied by the service. A simple read may need no custom validator. | [IUserValidator](../back/src/03.IAM/IAM.Application/Contracts/IUserValidator.cs) and [UserValidator](../back/src/03.IAM/IAM.Application/Validators/UserValidator.cs) |
| Query repository | Read a projection, search a list or check a fact without tracking changes. | [IUserQueryRepository](../back/src/03.IAM/IAM.Domain/QueryRepositories/IUserQueryRepository.cs) and [UserQueryRepository](../back/src/03.IAM/IAM.Infrastructure/QueryRepositories/UserQueryRepository.cs) |
| Repository | Load an entity for modification, add it or delete it. Access it through the module's unit of work. | [IUserRepository](../back/src/03.IAM/IAM.Domain/Repositories/IUserRepository.cs) and [UserRepository](../back/src/03.IAM/IAM.Infrastructure/Repositories/UserRepository.cs) |
| Orchestrator | Coordinate a workflow that spans multiple resources or services. | [RegisterOrchestrator](../back/src/03.IAM/IAM.Application/Orchestrators/RegisterOrchestrator.cs) combines organization lookup and user creation. |

**Choose repositories by what the operation needs.** A search needs only a query repository. An update can load the entity through the write repository and reuse it for validation. Creation may need both when it checks uniqueness before inserting. A service that delegates all data access to existing services may need neither.

## Where files belong

The following paths are relative to [back/src/03.IAM](../back/src/03.IAM/). For a new feature, replace `User` with the entity name and use the owning module's existing folders.

```text
IAM.API/
  Controllers/UserController.cs
  Configure/IamModule.cs
IAM.Application/
  Contracts/IUserService.cs
  Contracts/IUserValidator.cs
  Services/UserService.cs
  Validators/UserValidator.cs
  Orchestrators/RegisterOrchestrator.cs
IAM.Domain/
  DTOs/Requests/UserCreateRequest.cs
  DTOs/Requests/UserUpdateRequest.cs
  DTOs/Requests/UserSearchRequest.cs
  DTOs/Responses/UserDto.cs
  Entities/User.cs
  Mappers/UserMappers.cs
  QueryRepositories/IUserQueryRepository.cs
  Repositories/IUserRepository.cs
  Interfaces/IIamUnitOfWork.cs
IAM.Infrastructure/
  QueryRepositories/UserQueryRepository.cs
  Repositories/UserRepository.cs
  UoW/IamUnitOfWork.cs
```

Application depends on Domain contracts. Infrastructure implements the data access contracts. The API connects interfaces to implementations in [IamModule](../back/src/03.IAM/IAM.API/Configure/IamModule.cs). Keep EF Core queries in Infrastructure.

## Follow a request through IAM

The routes below use `/api/v1/iam/users`. The controller requires authentication and checks `IamPermission.Users.Read` for these reads or `IamPermission.Users.Write` for these writes. Organization ownership is a separate check.

### GET /users/{id} — read one user

```text
UserController.GetById
  -> UserService.GetByIdAsync
     -> UserQueryRepository.GetByIdAsync
        -> AsNoTracking() -> ToUserDto()
     -> ExecuteIfUserOwnSingleObjectAsync
  -> OkOrNotFound(user)
```

The query returns a nullable DTO. The service checks its organization before returning it. A missing or inaccessible user produces a null value and HTTP 404.

For **GET /users**, the repository uses the requested organization only for system administrators. Other callers are restricted to their own organization. Search returns `PagedResultDto<UserLiteDto>`.

For **GET /users/lookup**, the repository always uses the caller's organization and returns a smaller set of fields in `UserLookupDto`.

### POST /users — create a user

```text
UserController.Create
  -> RegisterOrchestrator.RegisterUserAsync
     -> OrganizationQueryRepository.GetByIdAsync
     -> UserService.CreateUserAsync
        -> Check ownership and look up the email
        -> UserValidator.ValidateCreate
        -> User.Create -> AddDefaultRolesAsync
        -> Users.AddAsync -> SaveChangesAsync
        -> Request a welcome message and return Result<UserDto>
     -> Add the organization name and publish the creation audit on success
```

The orchestrator supplies `organizationExists`. The service obtains `emailExists` through `GetIdByEmailAsync`. The validator receives both facts, so it can check the request without database access.

```csharp
var validation = _userValidator.ValidateCreate(request, organizationExists, emailExists);
if (validation.HasError)
{
    return Result<UserDto>.Failure(validation.Messages);
}
```

The validator applies shared name, email and password rules and checks language support. After validation, the service obtains the password expiry and hashes the password before calling [User.Create](../back/src/03.IAM/IAM.Domain/Entities/User.cs). Keep credentials out of response DTOs, audit metadata and notification values.

### PUT /users/{id} — update a user

```text
UserController.Update
  -> UserService.UpdateAsync
     -> IIamUnitOfWork.Users.GetByIdWithRolesAsync
     -> ExecuteIfUserOwnsAsync -> UserValidator.ValidateUpdate
     -> User.Update
     -> CommitUpdateAsync -> Users.Update -> SaveChangesAsync
     -> Publish the update audit on success
```

The repository loads a tracked entity with its roles. The validator checks the user ID, name and language. The [entity](../back/src/03.IAM/IAM.Domain/Entities/User.cs) applies the change. The service controls when to save. This flow needs no separate DTO query.

### DELETE /users/{id} — delete a user

```text
UserController.Delete
  -> UserService.DeleteAsync
     -> IIamUnitOfWork.Users.GetByIdAsync
     -> ExecuteIfUserOwnsAsync -> Check that the user exists
     -> Users.DeleteAsync -> SaveChangesAsync
     -> Publish the deletion audit and request a user notification
```

Delete uses the loaded user for ownership, audit information and notification values. There is no request body or dedicated delete validator. Add validation when deletion has additional business rules.

## Ownership, errors and persistence

> **Always check organization ownership.** Whenever a service operation involves an `OrganizationId`, use the appropriate `BaseService` helper before returning or changing data. Endpoint permissions alone cannot prevent cross-organization data leaks.
>
> - Use `ExecuteIfUserOwnsAsync()` for operations that return `Result` or `Result<T>`.
> - Use `ExecuteIfUserOwnSingleObjectAsync()` for reads that return a single object.
> - Use `ExecuteIfUserOwnsCollectionAsync()` for reads that return a collection.
>
> For existing records, check the `OrganizationId` stored on the resource. Never trust a client-supplied ID as proof of ownership. For searches and lookups, also restrict the query to the organizations the caller can access.

- **Ownership.** [BaseService](../back/src/01.Shared/Shared.Application/Services/BaseService.cs) allows system administrators or callers whose organization matches the resource. On update and delete, the ownership check runs before the missing-user check. A missing ID can therefore produce an ownership failure for a non-admin.
- **HTTP responses.** The shared [BaseController](../back/src/01.Shared/Shared.Infrastructure/Controllers/BaseController.cs) maps null to 404, a non-null `Result` with errors to 400, and success to 200. A `NotFoundError` inside a failed result defaults to 400. Keep endpoint-specific mappings in the owning controller. For example, [LookupController.Update](../back/src/01.Shared/Shared.API/Controllers/LookupController.cs) returns 409 for a stale revision.
- **Persistence.** [IamUnitOfWork](../back/src/03.IAM/IAM.Infrastructure/UoW/IamUnitOfWork.cs) exposes repositories that share one `IamDbContext`. Reuse inherited repository methods for ordinary operations. Add a custom method when the operation needs a specific load shape, such as a user with roles.
- **Events.** These writes save before publishing. A later publishing failure does not undo the database commit. See [Redis messaging](redis.messaging-system.md#streams) for the current Courier delivery limitation.

## Automated architecture checks

Core unit tests inspect production project references, including unused references.
Business Domain projects can reference Shared.Domain. Application and Infrastructure
can use their own lower layers and the corresponding Shared layers. Core composes
API projects. The database seeder has an explicit list of permitted dependencies.
Business Application assemblies can publish integration events directly. Use
`IEventLogger` for audit and system logs.

The Core host tests check registered controller routes and authorization metadata.
Health, login and organization registration allow anonymous access. The IAM
authorization check uses authentication and its internal key. Courier retains
its existing resource paths. Other business endpoints require a module permission.
The Bruno report compares method, route and access mode. Review missing requests
in the CI summary when adding endpoints.

## Translation rules

For API business messages, **return message objects from the service and translate them once in the shared base controller**. Import `Shared.Infrastructure.Controllers` and pass `IUserContext` to `BaseController(userContext)`. Keep concrete controllers in the module API. The module needs no reference to the `Shared.API` host.

### Choose the response language

[LanguageOptions](../back/src/01.Shared/Shared.Domain/LanguageOptions.cs) is the source of truth for supported languages. Use its constants when registering translations. Do not maintain a separate list in a module.

Read `IUserContext.Language`. [AspNetUserContext](../back/src/01.Shared/Shared.Infrastructure/Security/AspNetUserContext.cs) selects the highest-priority supported entry in `Accept-Language` with a positive quality value. If none matches, it uses the JWT language claim, then `SharedConst.System.DefaultLanguage` if the claim is missing or empty. Do not repeat this selection in services or controllers.

### Define and return messages

- Shared owns generic sentences. The owning module registers entity names with `AddVariableTranslation` in its `Domain/Messages` provider. Use module constants for the keys.
- For CRUD success, call the provider's inherited `CreatedSuccess`, `UpdatedSuccess` or `DeletedSuccess` helper. Do not duplicate the sentences or create module-specific CRUD message classes.
- For a distinct business action or validation error, reuse an existing message or register its code and wording with `AddTranslation` in the owning provider. Cover every language in `LanguageOptions.AllowedLanguages`.
- Pass validation messages through `Result.Failure(validation.Messages)` or `Result<T>.Failure(validation.Messages)`. Calling `Show()` in the service selects text too early.

```csharp
// Correct. The provider supplies the entity translations and the shared sentence.
return Result.Success(
   IamTranslatedMessagesProvider.Instance.UpdatedSuccess(IamConst.Message.Variable.User));
```

### Translate the HTTP response

Use `OkOrNotFound(result)` for standard responses. The base controller applies `result.Messages.WithLanguage(_userContext.Language)` to success and error messages and preserves `Result<T>.Data`. For a custom status such as `201 Created`, use `Translate(result)` for the response body.

```csharp
// Incorrect. Both branches bypass translation.
// return result.HasError ? BadRequest(result) : Created(string.Empty, result);

// Correct. Preserve the endpoint's success status and translate both branches.
return result.HasError ? OkOrNotFound(result) : Created(string.Empty, Translate(result));
```

The frontend displays the returned text. See [Translated Response Messages](01.shared.messages.md) for provider examples and the response format.

## Audit and system logs

Use the scoped [IEventLogger](../back/src/01.Shared/Shared.Application/Contracts/IEventLogger.cs) in every module. Pass it to `BaseService(userContext, eventLogger)` and reuse the protected `_eventLogger` field. Services that do not inherit from `BaseService` inject the same interface directly.

- Call `LogAuditAsync` for business and security actions. For a successful write, log after the commit. The ownership helpers already audit denied access.
- When several actions log the same feature, use a private `Publish{Entity}AuditLogAsync` helper. Keep common arguments in the helper and pass policies that vary by action explicitly. For example, `PublishRoleAuditLogAsync` fixes retention at `Extended`, while each caller chooses the privacy level.
- Call `LogSystemAsync` for technical events such as worker failures. Supply the user and organization IDs from the job when available. Leave unhandled HTTP exceptions to the [exception handler](01.shared.exception-handling.md).
- Select safe metadata fields. Avoid whole requests, parameter values, credentials and raw exception text. Keep user notifications separate from logs.

See [Redis messaging](redis.messaging-system.md#publishing-an-audit-event) for both calls and the path to Sentinel.

## Checklist for a new service

1. Define the route, permission, tenant scope, request and response. Use a search request for related filters and a [mapper](../back/src/03.IAM/IAM.Domain/Mappers/UserMappers.cs) for response DTOs.
2. Add the service contract and implementation. Whenever an `OrganizationId` is involved, [check ownership](#ownership-errors-and-persistence) before returning or changing data. Pass `CancellationToken` through every asynchronous call. Keep state changes in entity methods.
3. Add validator methods for input rules. Supply any required database facts from the service. Follow the [translation rules](#translation-rules) for success and failure messages.
4. Reuse existing [repositories](01.shared.repositories.md) where possible. Expose a new write repository through the module's [unit of work](01.shared.uow.md) when needed.
5. Add the controller action and register new services, validators, repositories and orchestrators with scoped lifetimes in the module registration method.
6. For new permissions, update permission constants, seed data and role mappings.
7. **Every new API endpoint requires a Bruno request file** (`.bru`) in [back/tests/bruno](../back/tests/bruno/). Update the existing file whenever the endpoint contract changes. Internal service methods without an HTTP endpoint do not need a Bruno request.
8. Test successful operations, invalid input, missing records and cross-organization access. Verify failed validation prevents writes and successful writes publish the expected events. See [UserValidatorTests](../back/tests/unit/03.IAM/IAM.Application.Tests/Validators/UserValidatorTests.cs), [UserServiceTests](../back/tests/unit/03.IAM/IAM.Application.Tests/Services/UserServiceTests.cs) and the [User end-to-end scenarios](../back/tests/e2e/Core.API.EndToEnd.Tests/IAM/UserEndToEndTests.cs).
9. Test success and error messages for each entry in `LanguageOptions.AllowedLanguages`. Verify header precedence, JWT and default fallback, and that translation preserves response data and status codes.

## Permission checks

Use `RequirePermission` on protected actions. The handler and IAM's internal check use
`IPermissionEvaluator`. Authentication and a nonblank permission are required before
the system administrator bypass. Other users need a matching grant from an active role.
Keep ownership checks in the service. Permission checks alone do not establish ownership.

IAM checks the lowercased permission code against active grants on global roles and
roles in the caller's organization. A single PostgreSQL query evaluates every valid,
distinct role ID from the token. An authorization check that begins after a committed
grant change sees the new state. An overlapping check can finish with its older snapshot.

IAM checks role ownership before opening a grant transaction. A denied request publishes
its audit without holding database locks. Grant writers lock permissions in ID order,
then lock the role only if it still belongs to the checked organization. They read the
links after acquiring that lock. Deletion targets the owned role directly. PostgreSQL
cascades its grants and prevents deletion while users are assigned to it.
Existing assignments are idempotent. Removal requires every requested
link to exist. Missing roles and permissions follow the existing ownership and validation
rules. Editing links on an inactive role does not reactivate it. The seeder also saves
tracked link changes without rewriting the role. Run seeding before opening traffic.

### Membership and token lifetime

At login IAM includes active roles whose membership has started and has no end date
or ends at or after the login time. Future memberships require a new token once they start.
A membership that expires after login can still grant access until the token expires.
Removing a membership, demoting an administrator or disabling a user also leaves issued
claims intact. A fresh login re-evaluates eligibility. Disabling a role or permission
takes effect on the next role-based check even for existing tokens.
