# Edit these values before running the script from any directory.
$PROJECT_NAME      = "10.Contacts"    # "01.Shared", "02.Sentinel", "03.IAM", ...
$CLASS_NAME        = "DocumentType"     # "Person", "Address", "Type", ...
$CLASS_NAME_PLURAL = "DocumentTypes"     # Optional override (e.g. "People"); leave blank to auto-pluralize.
$CONTROLLER        = "N"          # Y or N
$REPOSITORY        = "Y"          # Y or N
$PERMISSIONS       = "Y"          # N reuses existing permission constants for controllers.
$AUDIT_LOG         = "Y"          # Successful writes only. Review these policies per feature.
$AUDIT_PRIVACY     = "High"
$AUDIT_RETENTION   = "Standard"
$WHAT_IF           = $false       # Print proposed files without writing.

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root         = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$templateRoot = Join-Path $PSScriptRoot 'templates/service'
$utf8         = [Text.UTF8Encoding]::new($false)
$plan         = [ordered]@{}
$originals    = @{}

# Validate inputs
if ($PROJECT_NAME -notmatch '^\d{2}\.[A-Za-z0-9]+$') {
    throw "Invalid PROJECT_NAME '$PROJECT_NAME'. Expected format like '03.IAM' or '01.Shared'."
}
if ($CLASS_NAME -cnotmatch '^[A-Z][A-Za-z0-9]*$') {
    throw "Invalid CLASS_NAME '$CLASS_NAME'. Expected PascalCase like 'Person'."
}

$controllerFlag = $CONTROLLER.Trim().ToUpperInvariant()
$repositoryFlag = $REPOSITORY.Trim().ToUpperInvariant()
if ($controllerFlag -notin @('Y', 'N')) { throw "CONTROLLER must be Y or N." }
if ($repositoryFlag -notin @('Y', 'N')) { throw "REPOSITORY must be Y or N." }

$createController = $controllerFlag -eq 'Y'
$createRepository = $repositoryFlag -eq 'Y'

if ($PERMISSIONS -notin 'Y','N' -or $AUDIT_LOG -notin 'Y','N') { throw 'PERMISSIONS and AUDIT_LOG must be Y or N.' }
$audit = $createRepository -and $AUDIT_LOG -eq 'Y'
if ($audit -and ($AUDIT_PRIVACY -cnotin 'Low','Medium','High','Confidential' -or
                 $AUDIT_RETENTION -cnotin 'Operational','Standard','Extended','Compliance','LongTerm')) {
    throw 'Check AUDIT_PRIVACY and AUDIT_RETENTION against Shared.Domain.Enums.'
}

# Resolve module & class naming tokens
$moduleName = ($PROJECT_NAME -split '\.', 2)[1]
$slug       = $moduleName.ToLowerInvariant()
$prefix     = if ($moduleName -ceq $moduleName.ToUpperInvariant()) {
    $moduleName.Substring(0, 1) + $slug.Substring(1)
} else { $moduleName }

if ([string]::IsNullOrWhiteSpace($CLASS_NAME_PLURAL)) {
    $classPlural = if ($CLASS_NAME.EndsWith('y') -and $CLASS_NAME.Length -gt 1 -and $CLASS_NAME[-2] -notin @('a','e','i','o','u')) {
        $CLASS_NAME.Substring(0, $CLASS_NAME.Length - 1) + 'ies'
    } elseif ($CLASS_NAME.EndsWith('s')) {
        $CLASS_NAME + 'es'
    } else {
        $CLASS_NAME + 's'
    }
} else {
    if ($CLASS_NAME_PLURAL -cnotmatch '^[A-Z][A-Za-z0-9]*$') {
        throw "Invalid CLASS_NAME_PLURAL '$CLASS_NAME_PLURAL'. Expected PascalCase like 'People'."
    }
    $classPlural = $CLASS_NAME_PLURAL
}

$classCamel       = $CLASS_NAME.Substring(0, 1).ToLowerInvariant() + $CLASS_NAME.Substring(1)
$classPluralLower = $classPlural.ToLowerInvariant()

$baseSource = "back/src/$PROJECT_NAME"
$testsBase  = "back/tests/unit/$PROJECT_NAME/$moduleName.Application.Tests"
$brunoBase  = "back/tests/bruno/$($PROJECT_NAME.ToLowerInvariant())/$classPlural"

if (!(Test-Path -LiteralPath (Join-Path $root "$baseSource/$moduleName.Domain") -PathType Container)) {
    throw "Module projects not found under $baseSource."
}

$values = @{
    Privacy          = $AUDIT_PRIVACY
    Retention        = $AUDIT_RETENTION
    ProjectName      = $PROJECT_NAME
    Module           = $moduleName
    Prefix           = $prefix
    Slug             = $slug
    ClassName        = $CLASS_NAME
    ClassCamel       = $classCamel
    ClassLower       = $CLASS_NAME.ToLowerInvariant()
    ClassPlural      = $classPlural
    ClassPluralLower = $classPluralLower
}

function Expand-ServiceTemplate([string]$TemplateName) {
    $templatePath = Join-Path $templateRoot "$TemplateName.template"
    if (!(Test-Path -LiteralPath $templatePath -PathType Leaf)) {
        throw "Missing template: $templatePath"
    }
    $content = [IO.File]::ReadAllText($templatePath)
    # Resolve optional C# sections, innermost first.
    $sections = [ordered]@{ Audit = $audit; Write = $createRepository }
    foreach ($section in $sections.Keys) {
        $pattern = "(?ms)^// <$section>\r?\n(.*?)^// </$section>\r?\n?"
        $replacement = if ($sections[$section]) { '$1' } else { '' }
        $content = [regex]::Replace($content, $pattern, $replacement)
    }
    foreach ($key in $values.Keys) {
        $content = $content.Replace("{{$key}}", [string]$values[$key])
    }
    # Bruno also uses double braces for runtime variables such as {{token}}.
    if ($content -cmatch '\{\{[A-Z]\w*\}\}' -or ($TemplateName.EndsWith('.cs') -and $content -match '\{\{\w+\}\}')) {
        throw "Unresolved placeholder $($Matches[0]) in $TemplateName"
    }
    return $content.TrimEnd() + "`n"
}

function Add-ServiceFile([string]$RelativePath, [string]$TemplateName) {
    if ($plan.Contains($RelativePath)) { throw "Duplicate output: $RelativePath" }
    $fullPath = Join-Path $root $RelativePath
    if (Test-Path -LiteralPath $fullPath -PathType Leaf) {
        throw "Refusing to overwrite existing file: $RelativePath"
    }
    $plan[$RelativePath] = Expand-ServiceTemplate $TemplateName
}

# Domain: Entity, DTOs, Mapper, QueryRepository interface
Add-ServiceFile "$baseSource/$moduleName.Domain/Entities/$CLASS_NAME.cs"                              'Domain/Entities/Entity.cs'
if ($createRepository) {
    Add-ServiceFile "$baseSource/$moduleName.Domain/DTOs/Requests/${CLASS_NAME}CreateRequest.cs"          'Domain/DTOs/Requests/CreateRequest.cs'
    Add-ServiceFile "$baseSource/$moduleName.Domain/DTOs/Requests/${CLASS_NAME}UpdateRequest.cs"          'Domain/DTOs/Requests/UpdateRequest.cs'
}
Add-ServiceFile "$baseSource/$moduleName.Domain/DTOs/Requests/${CLASS_NAME}SearchRequest.cs"          'Domain/DTOs/Requests/SearchRequest.cs'
Add-ServiceFile "$baseSource/$moduleName.Domain/DTOs/Responses/${CLASS_NAME}Dto.cs"                   'Domain/DTOs/Responses/Dto.cs'
Add-ServiceFile "$baseSource/$moduleName.Domain/DTOs/Responses/${CLASS_NAME}LiteDto.cs"               'Domain/DTOs/Responses/LiteDto.cs'
Add-ServiceFile "$baseSource/$moduleName.Domain/Mappers/${CLASS_NAME}Mappers.cs"                      'Domain/Mappers/Mappers.cs'
Add-ServiceFile "$baseSource/$moduleName.Domain/QueryRepositories/I${CLASS_NAME}QueryRepository.cs"   'Domain/QueryRepositories/IQueryRepository.cs'

# Application: Contracts, Validator, Service
Add-ServiceFile "$baseSource/$moduleName.Application/Contracts/I${CLASS_NAME}Service.cs"            'Application/Contracts/IService.cs'
if ($createRepository) {
    Add-ServiceFile "$baseSource/$moduleName.Application/Contracts/I${CLASS_NAME}Validator.cs"          'Application/Contracts/IValidator.cs'
    Add-ServiceFile "$baseSource/$moduleName.Application/Validators/${CLASS_NAME}Validator.cs"            'Application/Validators/Validator.cs'
}
Add-ServiceFile "$baseSource/$moduleName.Application/Services/${CLASS_NAME}Service.cs"                'Application/Services/Service.cs'

# Infrastructure: QueryRepository (always), Repository (optional)
Add-ServiceFile "$baseSource/$moduleName.Infrastructure/QueryRepositories/${CLASS_NAME}QueryRepository.cs" 'Infrastructure/QueryRepositories/QueryRepository.cs'

if ($createRepository) {
    Add-ServiceFile "$baseSource/$moduleName.Domain/Repositories/I${CLASS_NAME}Repository.cs"         'Domain/Repositories/IRepository.cs'
    Add-ServiceFile "$baseSource/$moduleName.Infrastructure/Repositories/${CLASS_NAME}Repository.cs" 'Infrastructure/Repositories/Repository.cs'
}

# Unit tests: Service & Validator
Add-ServiceFile "$testsBase/Services/${CLASS_NAME}ServiceTests.cs"     'Tests/ServiceTests.cs'
if ($createRepository) { Add-ServiceFile "$testsBase/Validators/${CLASS_NAME}ValidatorTests.cs" 'Tests/ValidatorTests.cs' }

# Controller & Bruno files (Bruno only created when CONTROLLER = Y)
if ($createController) {
    Add-ServiceFile "$baseSource/$moduleName.API/Controllers/${CLASS_NAME}Controller.cs" 'API/Controllers/Controller.cs'
    $requests = @('list','get','exists')
    if ($createRepository) { $requests += 'create','update','delete' }
    foreach ($request in $requests) {
        Add-ServiceFile "$brunoBase/$request.bru" "Bruno/$request.bru"
    }
}

# Register only the types emitted for this service.
$diPath = "$baseSource/$moduleName.API/Configure/DependencyInjection.cs"
$diFile = Join-Path $root $diPath
if (!(Test-Path -LiteralPath $diFile -PathType Leaf)) { throw "Missing $diPath. This generator requires the module DI registration methods." }
$di = [IO.File]::ReadAllText($diFile)
$originals[$diPath] = $di
$newline = if ($di.Contains("`r`n")) { "`r`n" } else { "`n" }
$registrations = [ordered]@{
    Service = @('Services','Application.Contracts','Application.Services')
    QueryRepository = @('Repositories','Domain.QueryRepositories','Infrastructure.QueryRepositories')
}
if ($createRepository) {
    $registrations.Validator = @('Validators','Application.Contracts','Application.Validators')
    $registrations.Repository = @('Repositories','Domain.Repositories','Infrastructure.Repositories')
}
foreach ($suffix in $registrations.Keys) {
    $group, $contract, $implementation = $registrations[$suffix]
    $type = "$CLASS_NAME$suffix"
    if ($di -cmatch "\bAdd(?:Scoped|Singleton|Transient)\s*<\s*(?:[\w.]+\.)?I$type\s*[,>]") {
        throw "I$type is already registered in $diPath."
    }
    foreach ($namespace in $contract, $implementation) {
        $import = "using $moduleName.$namespace;"
        if (!$di.Contains($import)) {
            if ($di.StartsWith('namespace ')) { $di = "$newline$di" }
            $di = "$import$newline$di"
        }
    }
    $methods = [regex]::Matches($di, "private\s+static\s+void\s+Register$group\(\s*WebApplicationBuilder\s+builder\s*\)\s*\{")
    if ($methods.Count -ne 1) { throw "Expected one Register$group method in $diPath." }
    $di = $di.Insert($methods[0].Index + $methods[0].Length, "$newline      builder.Services.AddScoped<I$type, $type>();")
}
$plan[$diPath] = $di

. (Join-Path $templateRoot 'Integrate-Service.ps1')

# Core's host test lists only modules that expose MVC actions.
if ($createController) {
    $core = [IO.File]::ReadAllText((Join-Path $root 'back/src/00.Core/Core.API/Program.cs'))
    if ($core.Contains("typeof($moduleName.API.Configure.$($prefix)Module).Assembly")) {
        $hostPath = 'back/tests/e2e/Core.API.EndToEnd.Tests/CrossModule/ApiHostCharacterizationTests.cs'
        $tests = [IO.File]::ReadAllText((Join-Path $root $hostPath))
        $modules = [regex]::Match($tests, '\[InlineData\("Core", "(Core,[^"]+)"').Groups[1]
        if (!$modules.Success) { throw "Missing Core controller list in $hostPath." }
        if ($moduleName -notin $modules.Value.Split(',')) {
            $originals[$hostPath] = $tests
            $plan[$hostPath] = $tests.Insert($modules.Index + $modules.Length, ",$moduleName")
        }
    }
}

Write-Host "Service scaffold for $moduleName.$CLASS_NAME ($classPlural) in $baseSource (Controller=$controllerFlag, Repository=$repositoryFlag)"
foreach ($path in $plan.Keys) { Write-Host "  $path" }

if ($WHAT_IF) {
    Write-Host "Preview only. No files written."
    return
}

. (Join-Path $templateRoot 'Test-ServicePlan.ps1')

foreach ($path in $plan.Keys) {
    if (!$originals.ContainsKey($path) -and (Test-Path -LiteralPath (Join-Path $root $path))) {
        throw "New file conflict: $path"
    }
}
foreach ($path in $originals.Keys) {
    if ([IO.File]::ReadAllText((Join-Path $root $path)) -cne $originals[$path]) {
        throw "File changed during generation: $path"
    }
}
foreach ($entry in $plan.GetEnumerator()) {
    $fullPath = Join-Path $root $entry.Key
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($fullPath)) | Out-Null
    [IO.File]::WriteAllText($fullPath, $entry.Value, $utf8)
}

Write-Host ""
Write-Host "Created $($plan.Count - $originals.Count) files and updated $($originals.Count). Manual steps remaining:"
Write-Host "  Review domain fields, validation, translations and EF mapping. Generate a migration when ready."
if ($audit) { Write-Host "  Review audit policies ($AUDIT_PRIVACY, $AUDIT_RETENTION)." }
if ($createController) { Write-Host "  Review role grants and $brunoBase/*.bru." }
