# Contacts module

Contacts manages people and their addresses.

## Run locally

Set `Jwt__Secret`, `ConnectionStrings__SharedDb` and `ConnectionStrings__Redis` in your environment. Use the same JWT secret as IAM. Keep secrets out of source control.

For standalone authorization, set `Iam__BaseUrl` to IAM's direct listener (locally
`https://localhost:4055/`) and `Iam__InternalApiKey` to the same secret as IAM's
`InternalApi__Key`. Both are required at startup. Compose uses `http://iam-api:8080/`
and maps `INTERNAL_API_KEY` to both services. Core uses its local IAM evaluator.
Keep the remote registration in the standalone `Program.cs`. This host calls
`AddSharedAuthentication` with raw claims, `AddSharedApiVersioning` and
`AddSharedExceptionHandling` with the Contacts module name. Core configures
these services once for its own host. Keep `AddContactsModule` limited to module services.

The module uses PostgreSQL schema contacts in SharedDb. Set ConnectionStrings__ContactsDb to select another database.

From the repository root, run `dotnet run --project back/src/10.Contacts/Contacts.API`. Open [the health endpoint](https://localhost:4058/api/v1/contacts/health). This checks HTTP availability only.

Core exposes the same controller at /api/v1/contacts/health. Docker Compose maps port 5058 to the standalone API.

## Design

- `Contacts.API` owns controllers and `AddContactsModule`. Inherit `Shared.Infrastructure.Controllers.BaseController` and pass the current `IUserContext`.
- `Contacts.Application` coordinates services and validators. Enforce organization ownership and use `IEventLogger` for audit and system events. Inject `TimeProvider` for time-sensitive rules and pass UTC timestamps to entities.
- `Contacts.Domain` owns entities, repository contracts and translated messages. Use `LanguageOptions` and the shared message helpers.
- `Contacts.Infrastructure` implements persistence and external integrations.

When adding a feature, document its entities, services and request flow here. Register permissions in the seeder and add a Bruno request for each endpoint. Unit tests live under `back/tests/unit/10.Contacts`. Use the existing Core end-to-end project for cross-module scenarios.

## People and addresses

Use the same form for POST /api/v1/contacts/people and PUT /api/v1/contacts/people/{id}.
Both require contacts.people.write and a nested address. The server takes the organization
from the current user and resolves the address from the person. Send no IDs for the relationship.
See the [Bruno example](../../tests/bruno/10.contacts/People/create.bru) for all fields.
Set countryLkpId, countrySubdivisionLkpId and cityLkpId to lookup IDs before running it.

PersonOrchestrator combines validation from PersonService and AddressService before changing
either record. One SaveChangesAsync commits both records. Audit events follow a successful save.
POST and PUT return the saved PersonDto in data. GET /api/v1/contacts/people/{id} requires
contacts.people.read and returns the same DTO in data. A person created before addresses were
available can have a null address. PUT adds the missing address. List results stay lightweight.

Person.Addresses remains a collection. A unique index on addresses.person_id currently allows
one address per person. DELETE removes the address and person in one save.

Apply the PersonAddress migration before using the form. The original migration created
document_type_id as a UUID. If that is the only document type column and people already exist,
the migration stops. Map the legacy IDs to the DocumentType enum in a non-null smallint
document_type column before retrying. The migration preserves legacy UUIDs.

## Document types

GET /api/v1/contacts/people/document-types requires the People.Read permission. PersonService returns the shared list of document types from DocumentTypeCatalog without a database query. Use the lowercase code as the identifier and the name for display. Country codes follow ISO alpha-3.

DisplayMask uses 0 for digits and A for alphanumeric positions. InputRegex describes the normalized uppercase value without formatting. DocumentValidator checks person eligibility and applies country-specific number rules, including check digits. These checks do not verify that a document was issued.
