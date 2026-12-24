# GitHub Actions workflows

The existing merge checks are both CI jobs and Dependency Review. GitHub rulesets determine which additional jobs must pass for a merge. Adding a workflow does not change those rulesets.

## [ci.yml](../.github/workflows/ci.yml) — Build and test

On pull requests and merge queue runs, two jobs run in parallel.

- **Backend** checks [action pins](../.github/scripts/check-action-pins.rb), verifies .NET 10 shared frameworks and builds a temporary Release solution with application locks enforced. Unit tests cover project references, event publishing and translation registrations. A separate step builds the E2E project and uses Docker to check API host composition, controller conventions, tenant isolation and lookup visibility. The job summary lists missing Bruno requests for review. Coverage gaps are informational.
- **Frontend** runs `npm ci`, `npm test`, `npm run lint` and `npm run build` in order from `front/apps`. The build also validates translations.

## [security.yml](../.github/workflows/security.yml) — Review dependencies and scan code and images

- **Dependency Review** compares dependency changes on pull requests and merge queue runs. It blocks merges that introduce high or critical vulnerabilities, including in development dependencies.
- **CodeQL** scans pull requests, pushes to `main` and the default branch every Monday at 04:17 UTC. It builds the C# production projects for analysis and scans JavaScript and TypeScript directly.

The following checks run on pull requests, merge queues, pushes to `main` and the same Monday schedule.

- **NuGet audit** checks the full solution, including E2E dependencies. High and critical findings and failures to obtain advisory data fail the job. Low and moderate findings remain visible as warnings.
- **npm audit** checks production packages and the full tree including development tools. Both commands fail on high or critical findings and registry errors.
- **Verify runtime** builds Core, Sentinel, IAM and Courier images independently, records their image IDs and checks the installed frameworks without starting the APIs.

Each successful build also runs [Trivy](https://trivy.dev/docs/latest/target/container_image/) against a read-only archive of that same image, even if the framework check fails. The scanner has no Docker socket access. High and critical OS or application package findings fail the job with exit code 2, including findings without a published fix. Scanner errors and database download failures also fail the job. See the scan step in each module's log for details.

### Downloading an image inventory

Open the Security run in GitHub Actions and download the module's artifact under **Artifacts**. For example, `sbom-Core.API-1` contains `Core.API.cdx.json` for the first run attempt. Each software bill of materials (SBOM) lists packages in the built image in CycloneDX JSON format. Artifacts expire after 14 days. Save a copy with release records if you need it longer.

The inventory and vulnerability scan use the same exported image. The inventory runs offline before the scan, so findings or an advisory database outage do not prevent the upload. Check the scan log for vulnerabilities.

## Updating dependencies

Both workflows pin GitHub Actions to full commit SHAs. Verify each SHA against the upstream release and update the version comment alongside it. The Trivy container is pinned separately in `security.yml`. When upgrading it, pull the official `aquasec/trivy` release, verify its digest and version, and update both the digest and comment in `TRIVY_IMAGE`.

Maintainers update NuGet packages, npm packages, GitHub Actions and Docker base images manually. Review the weekly security reports and include any affected lockfiles or image digests in the update PR. Scheduled audits and scans continue to run. GitHub manages Dependabot security update PRs separately in repository settings.

Run `ruby .github/scripts/check-action-pins.rb` from the repository root to check workflow files locally. Remote actions and reusable workflows require full commit SHAs. Docker action references require SHA256 digests. Local references beginning with `./` use the checked-out repository. This check runs during CI and does not change repository-level Actions permissions.

All four API Dockerfiles use a .NET 10 tag and a multi-platform digest for both build and runtime images. A rebuild keeps the same base image until the digest changes. Review digest updates even when a tag stays the same. Use `docker buildx imagetools inspect mcr.microsoft.com/dotnet/aspnet:10.0.16` with the proposed runtime tag and repeat for the SDK. Compare the top-level digest with the proposed pin, update all four Dockerfiles together and review the runtime checks and image scans.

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
