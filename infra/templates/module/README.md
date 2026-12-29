# Backend module generator

Edit the variables at the top of [dotnet.create-module.ps1](../../dotnet.create-module.ps1). Run `./infra/dotnet.create-module.ps1` from the repository root in PowerShell.

1. Choose an unused module number, name and ports. Keep the folder suffix identical to the module name, for example `01.IAM` and `IAM`.
2. Select `PostgreSQL`, `MongoDB` or `None` for the module's own storage. Shared services still use Shared configuration.
3. Set `$INCLUDE_CORE` to register the module in Core. Set `$INCLUDE_DOCKER` to generate the Dockerfile and update Compose, Docker environments and the security workflow.
4. Set `$WHAT_IF = $true` to preview file paths and check for collisions. Set it back to `$false` to generate the module.

The standalone host calls `AddSharedAuthentication`, `AddSharedApiVersioning` and `AddSharedExceptionHandling` directly. Both hosts call the module extension for infrastructure and `API/Configure/DependencyInjection.Configure(builder)` for application registrations. Each host maps the anonymous health endpoint in its own `Program.cs`.

The generator adds a Domain reference to DatabaseSeeder and updates its lock file. It connects two empty lists under `Authorization/Permissions` to the permission and role seeders. Add permission definitions before assigning their codes to roles. Organization admins inherit user permissions and system admins inherit both.

Generation requires the SDK selected by `global.json` and NuGet packages. In a temporary copy, the script restores dependencies, checks application locks, builds the solution and runs the generated tests and Core unit tests. The generated tests check direct references in all four layers, storage registration, anonymous health, shared exception handling, JWT settings and remote IAM permissions. Core's architecture tests also check references added through MSBuild imports, even for standalone modules.

With `$INCLUDE_CORE` enabled, verification also runs API host characterization tests. These tests require a running Docker engine for temporary PostgreSQL, Redis and MongoDB containers, even when `$INCLUDE_DOCKER` is disabled.

With `$INCLUDE_DOCKER` enabled, the script uses Docker Compose to validate changed Compose files. Without `infra/.env`, Compose checks the unexpanded configuration.

Review the diff, including the application lock files. Follow the generated module readme to configure secrets and run the anonymous health request in Bruno. Add business entities, migrations, permissions, seed data and end-to-end scenarios as the module grows.

## Generate a service

Use [dotnet.create-service.ps1](../../dotnet.create-service.ps1) for PostgreSQL modules that follow the generated structure. Set the module folder, entity name and plural, for example `10.Contacts`, `Person` and `People`. Choose a new entity when trying this in Contacts. The generator refuses to replace existing files.

| Setting | Effect |
| --- | --- |
| `$WHAT_IF = $true` | Preview new and modified files without writing or building. |
| `$REPOSITORY = "N"` | Generate only reads, including search and existence checks. No write repository, validator, write permission or unit-of-work edits. |
| `$CONTROLLER = "N"` | Skip HTTP endpoints, Bruno requests and permissions. |
| `$PERMISSIONS = "N"` | Reuse existing permission constants for the controller. Otherwise the generator adds definitions to the module and DatabaseSeeder. It never grants permissions to roles. |
| `$AUDIT_LOG = "Y"` | Log successful writes after saving. Review `$AUDIT_PRIVACY` and `$AUDIT_RETENTION` before generating. Defaults are High and Standard. |

The generator adds a DbSet and an audited EF configuration. For writes it adds the unit-of-work property, entity constants and translation entries. Creation uses the authenticated user's organization. English, Spanish and Brazilian Portuguese labels initially use the entity name. Replace them with reviewed translations.

The API needs the registration methods in `Configure/DependencyInjection.cs`. The generator registers the types and checks the standalone and Core startup calls. The first MVC controller adds the module to Core's expected controller list.

With preview disabled, the script builds the API and affected integration projects and runs the module's application tests in a temporary copy. It writes the planned files only after these checks pass. Finish the domain fields, validation, search filters, indexes and role grants. Review the Bruno examples and generate the migration separately.
