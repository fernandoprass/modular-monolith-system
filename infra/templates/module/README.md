# Backend module generator

Edit the variables at the top of [dotnet.create-module.ps1](../../dotnet.create-module.ps1). Run `./infra/dotnet.create-module.ps1` from the repository root in PowerShell.

1. Choose an unused module number, name and ports. Keep the folder suffix identical to the module name, for example `05.CRM` and `CRM`.
2. Select `PostgreSQL`, `MongoDB` or `None` for the module's own storage. Shared services still use Shared configuration.
3. Set `$INCLUDE_CORE` to register the module in Core. Set `$INCLUDE_DOCKER` to generate the Dockerfile and update Compose, Docker environments and the security workflow.
4. Set `$WHAT_IF = $true` to preview file paths and check for collisions. Set it back to `$false` to generate the module.

The standalone host calls `AddSharedAuthentication`, `AddSharedApiVersioning` and `AddSharedExceptionHandling` directly. Keep module-specific registrations in the generated module extension so Core can load the same services without registering host middleware twice.

Generation requires the SDK selected by `global.json` and NuGet packages. In a temporary copy, the script restores dependencies, checks application locks, builds the solution and runs the generated tests and Core unit tests. The generated tests check direct references in all four layers, storage registration, anonymous health, shared exception handling, JWT settings and remote IAM permissions. Core's architecture tests also check references added through MSBuild imports, even for standalone modules.

With `$INCLUDE_CORE` enabled, verification also runs API host characterization tests. These tests require a running Docker engine for temporary PostgreSQL, Redis and MongoDB containers, even when `$INCLUDE_DOCKER` is disabled.

With `$INCLUDE_DOCKER` enabled, the script uses Docker Compose to validate changed Compose files. Without `infra/.env`, Compose checks the unexpanded configuration.

Review the diff, including the application lock files. Follow the generated module readme to configure secrets and run the anonymous health request in Bruno. Add business entities, migrations, permissions, seed data and end-to-end scenarios as the module grows.
