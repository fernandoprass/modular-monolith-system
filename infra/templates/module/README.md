# Backend module generator

Edit the variables at the top of [dotnet.create-module.ps1](../../dotnet.create-module.ps1). Run `./infra/dotnet.create-module.ps1` from the repository root in PowerShell.

1. Choose an unused module number, name and ports. Keep the folder suffix identical to the module name, for example `05.CRM` and `CRM`.
2. Select `PostgreSQL`, `MongoDB` or `None` for the module's own storage. Shared services still use Shared configuration.
3. Set `$INCLUDE_CORE` to register the module in Core. Set `$INCLUDE_DOCKER` to generate the Dockerfile and update Compose, Docker environments and the security workflow.
4. Set `$WHAT_IF = $true` to preview file paths and check for collisions. Set it back to `$false` to generate the module.

Generation requires the SDK selected by `global.json`, NuGet packages and, when Docker is enabled, Docker Compose. The script restores dependencies, builds the solution, runs the new unit tests and validates changed Compose files in a temporary copy. Without `infra/.env`, Compose checks the unexpanded configuration. No containers are started.

Review the diff, including the application lock files. Follow the generated module readme to configure secrets and run the anonymous health request in Bruno. Add business entities, migrations, permissions, seed data and end-to-end scenarios as the module grows.
