# GitHub Actions workflows

Pull requests targeting `main` must pass three checks before merging. The repository ruleset requires both CI jobs and Dependency Review. CodeQL is informational.

## [ci.yml](../.github/workflows/ci.yml) — Build and test

On pull requests and merge queue runs, two jobs run in parallel.

- **Backend** builds a temporary .NET solution in Release mode, then runs the unit tests. The solution includes only `back/src` and `back/tests/unit`, so E2E projects are neither built nor tested.
- **Frontend** runs `npm ci`, `npm test`, `npm run lint` and `npm run build` in order from `front/apps`. The build also validates translations.

## [security.yml](../.github/workflows/security.yml) — Review dependencies and scan code

- **Dependency Review** compares dependency changes on pull requests and merge queue runs. It blocks merges that introduce high or critical vulnerabilities, including in development dependencies.
- **CodeQL** scans pull requests, pushes to `main` and the default branch every Monday at 04:17 UTC. It builds the C# production projects for analysis and scans JavaScript and TypeScript directly.
