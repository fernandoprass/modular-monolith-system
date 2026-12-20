# GitHub Actions workflows

The existing merge checks are both CI jobs and Dependency Review. GitHub rulesets determine which additional jobs must pass for a merge. Adding a workflow does not change those rulesets.

## [ci.yml](../.github/workflows/ci.yml) — Build and test

On pull requests and merge queue runs, two jobs run in parallel.

- **Backend** checks the .NET 10 shared frameworks, restores a temporary solution with application locks enforced, builds Release without restoring again and runs unit tests. The temporary solution includes only `back/src` and `back/tests/unit`.
- **Frontend** runs `npm ci`, `npm test`, `npm run lint` and `npm run build` in order from `front/apps`. The build also validates translations.

## [security.yml](../.github/workflows/security.yml) — Review dependencies and scan code and images

- **Dependency Review** compares dependency changes on pull requests and merge queue runs. It blocks merges that introduce high or critical vulnerabilities, including in development dependencies.
- **CodeQL** scans pull requests, pushes to `main` and the default branch every Monday at 04:17 UTC. It builds the C# production projects for analysis and scans JavaScript and TypeScript directly.

The following checks run on pull requests, merge queues, pushes to `main` and the same Monday schedule.

- **NuGet audit** checks the full solution, including E2E dependencies. High and critical findings and failures to obtain advisory data fail the job. Low and moderate findings remain visible as warnings.
- **npm audit** checks production packages and the full tree including development tools. Both commands fail on high or critical findings and registry errors.
- **Verify runtime** builds Core, Sentinel, IAM and Courier images independently, records their image IDs and checks the installed frameworks without starting the APIs.

Each successful build also runs [Trivy](https://trivy.dev/docs/latest/target/container_image/) against a read-only archive of that same image, even if the framework check fails. The scanner has no Docker socket access. High and critical OS or application package findings fail the job with exit code 2, including findings without a published fix. Scanner errors and database download failures also fail the job. See the scan step in each module's log for details.

## Updating dependencies

Both workflows pin GitHub Actions to full commit SHAs. Verify each SHA against the upstream release and update the version comment alongside it. The Trivy container is pinned separately in `security.yml`. When upgrading it, pull the official `aquasec/trivy` release, verify its digest and version, and update both the digest and comment in `TRIVY_IMAGE`.

[Dependabot](../.github/dependabot.yml) checks NuGet, npm, GitHub Actions and the four Dockerfiles weekly after the configuration reaches the default branch. Review generated pull requests and lockfile diffs before merging. GitHub security update settings and required checks are managed separately.

Only Core.API, Shared.API, Sentinel.API, IAM.API, Courier.API and DatabaseSeeder own `packages.lock.json` files. CI and Docker pass `-p:EnforceApplicationLocks=true` to enforce those six dependency graphs. Libraries and tests restore without their own lockfiles. The full audit still covers every project.

Edit NuGet versions in [Directory.Packages.props](../back/Directory.Packages.props). Keep package references and project-specific metadata in the project files. For an intentional upgrade, run the following from the repository root and commit the affected `packages.lock.json` files alongside the central version changes.

```powershell
dotnet restore back/CoreModularSystem.slnx --force-evaluate
dotnet restore back/CoreModularSystem.slnx -p:EnforceApplicationLocks=true --force --no-http-cache -p:SecurityAudit=true
dotnet build back/CoreModularSystem.slnx --configuration Release --no-restore -m:1
```

For frontend updates, commit both npm manifests and run `npm ci`, `npm audit --omit=dev --audit-level=high` and `npm audit --include=dev --audit-level=high` in `front/apps`. Investigate advisory feed errors before accepting an audit result.

## Checking runtime versions

[global.json](../global.json) allows stable .NET 10 SDK feature bands from 10.0.201 onward. CI selects the latest stable 10.0 SDK. The [runtime check](../back/scripts/Test-DotNetRuntime.ps1) requires Microsoft.NETCore.App and Microsoft.AspNetCore.App 10.0.16 or later in the 10.0 series. Increase the minimum when adopting a new security baseline.

```powershell
./back/scripts/Test-DotNetRuntime.ps1
./back/scripts/Test-DotNetRuntime.ps1 -Container core_api
./back/scripts/Test-DotNetRuntime.ps1 -Image infra-core-api:latest
```

Use the actual container name or image tag for each deployment. An image check runs only `dotnet --list-runtimes` with networking disabled. Record the deployed image digest separately.
