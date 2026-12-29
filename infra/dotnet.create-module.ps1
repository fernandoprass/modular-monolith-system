# Edit these values before running the script from any directory.
$DOTNET_VERSION    = "net10.0"
$FOLDER_NAME       = "10.Contacts"
$MODULE_NAME       = "Contacts"
$EXISTING_SLN_NAME = "CoreModularSystem.slnx"
$DATABASE          = "PostgreSQL" # PostgreSQL, MongoDB or None
$LOCAL_PORT        = 4058
$DOCKER_PORT       = 5058
$INCLUDE_CORE      = $true
$INCLUDE_DOCKER    = $true
$WHAT_IF           = $false      # Print the proposed changes without writing files.

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$templateRoot = Join-Path $PSScriptRoot 'templates/module'
$utf8 = [Text.UTF8Encoding]::new($false)
$plan = [ordered]@{}
$originals = @{}
$solution = "back/$EXISTING_SLN_NAME"
$core = 'back/src/00.Core/Core.API'
$source = "back/src/$FOLDER_NAME"
$tests = "back/tests/unit/$FOLDER_NAME"
$slug = $MODULE_NAME.ToLowerInvariant()
$prefix = if ($MODULE_NAME -ceq $MODULE_NAME.ToUpperInvariant()) {
    $MODULE_NAME.Substring(0,1) + $slug.Substring(1)
} else { $MODULE_NAME }
$bruno = "back/tests/bruno/$($FOLDER_NAME.ToLowerInvariant())"
$api = "$source/$MODULE_NAME.API"

function Read-InputFile([string]$Path) {
    $file = Join-Path $root $Path
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Required file missing: $Path" }
    return [IO.File]::ReadAllText($file)
}

function Add-OutputFile([string]$Path, [string]$Content) {
    if ($plan.Contains($Path)) { throw "Duplicate output: $Path" }
    if ((Test-Path -LiteralPath (Join-Path $root $Path)) -and !$originals.ContainsKey($Path)) {
        throw "Refusing to overwrite $Path"
    }
    $plan[$Path] = $Content
}

function Edit-Integration([string]$Path, [string]$Pattern, [scriptblock]$Replacement) {
    if (!$originals.ContainsKey($Path)) {
        $originals[$Path] = Read-InputFile $Path
        $plan[$Path] = $originals[$Path]
    }
    $content = $plan[$Path]
    $hits = [regex]::Matches($content, $Pattern)
    if ($hits.Count -ne 1) { throw "Expected one integration point in $Path for $Pattern. Found $($hits.Count)." }
    $hit = $hits[0]
    $insert = & $Replacement $hit.Value
    if ($content.Contains("`r`n")) { $insert = $insert -replace '\r?\n', "`r`n" }
    $plan[$Path] = $content.Remove($hit.Index, $hit.Length).Insert($hit.Index, $insert)
}

function Expand-ModuleTemplate([string]$Name) {
    $content = [IO.File]::ReadAllText((Join-Path $templateRoot "$Name.template"))
    foreach ($key in $values.Keys) {
        $content = $content.Replace("{{$key}}", [string]$values[$key])
    }
    if ($content -cmatch '\{\{[A-Z]\w*\}\}') { throw "Unresolved placeholder $($Matches[0]) in $Name" }
    return $content.TrimEnd() + "`n"
}

function Invoke-Checked([string]$Command, [string[]]$Arguments) {
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Command $($Arguments -join ' ') failed with exit code $LASTEXITCODE." }
}

# Check every destination before creating even the temporary build.
if ($MODULE_NAME -cnotmatch '^[A-Z][A-Za-z0-9]*$' -or
    $FOLDER_NAME -cnotmatch ('^\d{2}\.' + [regex]::Escape($MODULE_NAME) + '$')) {
    throw 'Use an identifier such as Contacts or SalesOrder and a matching folder such as 05.Contacts.'
}
if ($DOTNET_VERSION -cnotmatch '^net\d+\.\d+$' -or $EXISTING_SLN_NAME -notmatch '^[\w.-]+\.slnx$') {
    throw 'Check the target framework and solution filename.'
}
if ($DATABASE -notin @('PostgreSQL','MongoDB','None')) { throw "Unsupported database: $DATABASE" }
$number = $FOLDER_NAME.Substring(0,2)
foreach ($parent in 'back/src','back/tests/unit','back/tests/bruno') {
    $existing = Get-ChildItem -LiteralPath (Join-Path $root $parent) -Directory |
        Where-Object { $_.Name -like "$number.*" -or $_.Name -like "*.$MODULE_NAME" }
    if ($existing) { throw "Module number or name already in use under $parent." }
}
foreach ($path in $source,$tests,$bruno) {
    if (Test-Path -LiteralPath (Join-Path $root $path)) { throw "Already exists: $path" }
}
$slnText = Read-InputFile $solution
if ($slnText -match "(?i)[/\\]$MODULE_NAME\.(Domain|Application|Infrastructure|API)[/\\]") {
    throw "$MODULE_NAME already appears in the solution."
}
$ports = @($LOCAL_PORT)
if ($INCLUDE_DOCKER) { $ports += $DOCKER_PORT }
if (($ports | Select-Object -Unique | Measure-Object).Count -ne $ports.Count) { throw 'Local and Docker ports must differ.' }
$portFiles = @(Get-ChildItem "$root/back/src/*/*.API/Properties/launchSettings.json","$root/back/tests/bruno/environments/*.bru","$root/infra/docker-compose*.yaml" -File)
$used = foreach ($file in $portFiles) {
    foreach ($hit in [regex]::Matches([IO.File]::ReadAllText($file.FullName), '(?:localhost:|:-|["''])(\d{2,5})(?=[:/};"''\s]|$)')) {
        [int]$hit.Groups[1].Value
    }
}
$envFile = Join-Path $root 'infra/.env'
if (Test-Path -LiteralPath $envFile) {
    foreach ($line in [IO.File]::ReadLines($envFile)) {
        if ($line -match '^\s*(\w+_PORT)\s*=\s*["'']?(\d+)') {
            if ($Matches[1] -eq "$($slug)_API_PORT" -and $INCLUDE_DOCKER) {
                if ([int]$Matches[2] -ne $DOCKER_PORT) { throw "Docker port conflicts with $($Matches[1]) in infra/.env." }
            } else { $used = @($used) + [int]$Matches[2] }
        }
    }
}
foreach ($port in $ports) {
    if ($port -isnot [int] -or $port -lt 1 -or $port -gt 65535 -or $port -in $used) {
        throw "Invalid or occupied project port: $port"
    }
}

$values = @{
    HealthEndpoint = "app.MapGet(`"api/v{version:apiVersion}/$slug/health`", () => Results.Ok(new { Status = `"Ok`", Module = $MODULE_NAME.Domain.$($prefix)Const.System.ModuleName }));"
    Module = $MODULE_NAME; Folder = $FOLDER_NAME; Prefix = $prefix; Slug = $slug
    Upper = $MODULE_NAME.ToUpperInvariant(); Framework = $DOTNET_VERSION
    LocalPort = $LOCAL_PORT; DockerPort = $DOCKER_PORT
    DatabaseConstants = ''; DatabaseImports = ''; DatabaseRegistration = ''
    DockerDb = ''; TestConnection = ''; DatabaseNotes = 'This module has no dedicated data store.'
    RegistrationAssertion = '      services.Should().NotContain(d => d.ServiceType.Name.EndsWith("DbContext"));'
    TestSettings = ''; TestDatabase = ''
}
$dbPackages = @()
$folders = @('Domain/DTOs/Requests','Domain/DTOs/Responses','Domain/Entities','Domain/Enums','Domain/Interfaces',
    'Domain/Mappers','Domain/Repositories','Domain/QueryRepositories','Application/Contracts','Application/Services',
    'Application/Orchestrators','Application/Validators','Infrastructure/QueryRepositories','Infrastructure/Repositories')
switch ($DATABASE) {
    PostgreSQL {
        $folders += 'Infrastructure/Configurations','Infrastructure/Migrations'
        $dbPackages = @('Microsoft.EntityFrameworkCore','Npgsql.EntityFrameworkCore.PostgreSQL')
        $values.DatabaseConstants = @"
   public static class Database
   {
      public const string ConnectionString = "$($prefix)Db";
      public const string Schema = "$slug";
   }
"@
        $values.DatabaseImports = "using $MODULE_NAME.Domain;`nusing $MODULE_NAME.Domain.Interfaces;`nusing $MODULE_NAME.Infrastructure.UoW;`nusing Shared.Domain;`nusing Shared.Infrastructure;"
        $values.DatabaseRegistration = @"
      var connection = configuration.GetConnectionString($($prefix)Const.Database.ConnectionString)
         ?? configuration.GetConnectionString(SharedConst.Database.ConnectionString)
         ?? throw new InvalidOperationException("$MODULE_NAME database connection string is required.");
      services.AddDbContext<$($prefix)DbContext>(options => options.ConfigureApiDatabase(connection));
      services.AddScoped<I$($prefix)UnitOfWork, $($prefix)UnitOfWork>();
"@
        $values.DatabaseNotes = "The module uses PostgreSQL schema $slug in SharedDb. Set ConnectionStrings__$($prefix)Db to select another database. Add a migration after defining the first entity."
        $values.TestConnection = "Host=localhost;Database=$($slug)_test"
        $values.RegistrationAssertion = "      scope.ServiceProvider.GetRequiredService<$($prefix)DbContext>().Model.GetDefaultSchema().Should().Be(`"$slug`");"
        Add-OutputFile "$source/$MODULE_NAME.Domain/Interfaces/I$($prefix)UnitOfWork.cs" (Expand-ModuleTemplate 'PostgreSQL/IUnitOfWork.cs')
        Add-OutputFile "$source/$MODULE_NAME.Infrastructure/UoW/$($prefix)UnitOfWork.cs" (Expand-ModuleTemplate 'PostgreSQL/UnitOfWork.cs')
    }
    MongoDB {
        $dbPackages = @('MongoDB.Driver')
        $values.DatabaseConstants = @"
   public static class Database
   {
      public const string ConnectionString = "$($prefix)Db";
      public const string DefaultName = "$slug";
   }
"@
        $values.DatabaseRegistration = "      services.AddSingleton<$($prefix)DbContext>();"
        $values.TestConnection = 'mongodb://localhost:27017'
        $values.RegistrationAssertion = "      scope.ServiceProvider.GetRequiredService<$($prefix)DbContext>().Database.DatabaseNamespace.DatabaseName.Should().Be(`"$slug`");"
        $values.DockerDb = '      ConnectionStrings__' + $prefix + 'Db: "mongodb://$' + '{MONGO_ROOT_USER}:$' + '{MONGO_ROOT_PASSWORD}@$' + '{MONGO_SERVICE_NAME}:27017/?authSource=admin"'
        $values.DatabaseNotes = "Set ConnectionStrings__$($prefix)Db on every host that uses the MongoDB context. The database defaults to $slug. Override it with $($MODULE_NAME)__DatabaseName."
    }
}
if ($DATABASE -ne 'None') {
    $values.TestSettings = "            builder.UseSetting(`"ConnectionStrings:$($prefix)Db`", `"$($values.TestConnection)`");"
    $values.TestDatabase = ".AddInMemoryCollection(`n         new Dictionary<string, string?> { [`"ConnectionStrings:$($prefix)Db`"] = `"$($values.TestConnection)`" })"
    Add-OutputFile "$source/$MODULE_NAME.Infrastructure/$($prefix)DbContext.cs" (Expand-ModuleTemplate "$DATABASE/DbContext.cs")
}

# Render projects directly so new SDK templates cannot introduce package versions or sample files.
$layers = @('Domain','Application','Infrastructure','API')
$projectRefs = @{
    Domain = @('Shared.Domain')
    Application = @("$MODULE_NAME.Domain",'Shared.Application')
    Infrastructure = @("$MODULE_NAME.Domain","$MODULE_NAME.Application",'Shared.Infrastructure')
    API = @("$MODULE_NAME.Domain","$MODULE_NAME.Application","$MODULE_NAME.Infrastructure",'Shared.Domain','Shared.Application','Shared.Infrastructure')
}
$packages = @{
    Domain = @('Myce.Response')
    Application = @('Myce.FluentValidator','Myce.Response')
    Infrastructure = $dbPackages
    API = @('Asp.Versioning.Mvc','Microsoft.AspNetCore.OpenApi','Microsoft.Bcl.Cryptography','Myce.Response')
}
$srcProjects = @()
$testProjects = @()
foreach ($layer in $layers) {
    $assembly = "$MODULE_NAME.$layer"
    $values.Layer = $layer
    $values.Sdk = ''
    $values.PublishSettings = ''
    $values.TestExtras = ''
    $refs = foreach ($dependency in $projectRefs[$layer]) {
        $base = if ($dependency.StartsWith('Shared.')) { '../../01.Shared' } else { '..' }
        "    <ProjectReference Include=`"$base/$dependency/$dependency.csproj`" />"
    }
    foreach ($package in $packages[$layer]) {
        $refs = @($refs) + "    <PackageReference Include=`"$package`" />"
    }
    if ($layer -eq 'Infrastructure' -and $DATABASE -eq 'PostgreSQL') {
        $refs += '    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" PrivateAssets="all" />'
    }
    if ($layer -eq 'API') {
        $values.Sdk = '.Web'
        $values.PublishSettings = @'
  <ItemGroup Condition="'$(IsCoreHostPublish)' == 'true'">
    <Content Update="appsettings*.json" CopyToPublishDirectory="Never" />
  </ItemGroup>
'@
        $values.TestExtras = @'
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" />
    <PackageReference Include="System.IdentityModel.Tokens.Jwt" />
'@
    }
    $values.References = $refs -join "`n"
    $srcProjects += "    <Project Path=`"src/$FOLDER_NAME/$assembly/$assembly.csproj`" />"
    $testProjects += "    <Project Path=`"tests/unit/$FOLDER_NAME/$assembly.Tests/$assembly.Tests.csproj`" />"
    Add-OutputFile "$source/$assembly/$assembly.csproj" (Expand-ModuleTemplate 'Project.csproj')
    $testPath = "$tests/$assembly.Tests"
    $values.TestExtras += "`n    <None Include=`"../../../../src/$FOLDER_NAME/$assembly/$assembly.csproj`" Link=`"Layer.csproj.xml`" CopyToOutputDirectory=`"PreserveNewest`" />"
    $values.AllowedReferences = ($projectRefs[$layer] | ForEach-Object { "`"$_`"" }) -join ', '
    Add-OutputFile "$testPath/LayerTests.cs" (Expand-ModuleTemplate 'Tests/LayerTests.cs')
    if ($layer -in 'Infrastructure','API') {
        $test = Expand-ModuleTemplate "Tests/$layer.Tests.cs"
        if ($layer -eq 'Infrastructure' -and $DATABASE -eq 'PostgreSQL') {
            $test = "using Microsoft.EntityFrameworkCore;`n" + $test
        }
        Add-OutputFile "$testPath/$($layer)Tests.cs" $test
    }
    Add-OutputFile "$testPath/$assembly.Tests.csproj" (Expand-ModuleTemplate 'Tests/Project.csproj')
}
foreach ($file in 'Const','Param','Permission','Messages/TranslatedMessagesProvider') {
    $name = $file -replace '([^/]+)$', ($prefix + '$1')
    Add-OutputFile "$source/$MODULE_NAME.Domain/$name.cs" (Expand-ModuleTemplate "Domain/$file.cs")
}
Add-OutputFile "$source/$MODULE_NAME.Infrastructure/$($prefix)DependencyInjection.cs" (Expand-ModuleTemplate 'Infrastructure/DependencyInjection.cs')
Add-OutputFile "$api/Configure/$($prefix)Module.cs" (Expand-ModuleTemplate 'API/Configure/Module.cs')
Add-OutputFile "$api/Configure/DependencyInjection.cs" (Expand-ModuleTemplate 'API/Configure/DependencyInjection.cs')
foreach ($file in 'Program.cs','appsettings.json','Properties/launchSettings.json') {
    Add-OutputFile "$api/$file" (Expand-ModuleTemplate "API/$file")
}
Add-OutputFile "$bruno/Health.bru" (Expand-ModuleTemplate 'Health.bru')

$seeder = 'back/src/99.Seeder/DatabaseSeeder'
$seederLock = "$seeder/packages.lock.json"
$originals[$seederLock] = Read-InputFile $seederLock
foreach ($kind in 'Permissions','RolePermissions') {
    Add-OutputFile "$seeder/Authorization/Permissions/$prefix$kind.cs" (Expand-ModuleTemplate "Seeder/$kind.cs")
}
Edit-Integration "$seeder/DatabaseSeeder.csproj" '(?m)^ +<ProjectReference [^\r\n]*Shared\.Infrastructure\.csproj[^\r\n]*' {
    param($match)
    "$match`n    <ProjectReference Include=`"..\..\$FOLDER_NAME\$MODULE_NAME.Domain\$MODULE_NAME.Domain.csproj`" />"
}
Edit-Integration "$seeder/Authorization/SeederPermissions.cs" '(?m)^ +List<PermissionDefinition> permissionsToAdd = SharedPermissions\.Get\(\);' {
    param($match) "$match`n      permissionsToAdd.AddRange($($prefix)Permissions.Get());"
}
foreach ($role in 'SystemAdmin','OrganizationAdmin','User') {
    $pattern = "(?m)^ +var (\w+) = SharedRolePermissions\.Get$($role)Permissions\(\)(?:\.ToList\(\))?;"
    Edit-Integration "$seeder/Authorization/SeederRolePermissions.cs" $pattern {
        param($match)
        $list = [regex]::Match($match, $pattern).Groups[1].Value
        "$match`n      $list.AddRange($($prefix)RolePermissions.Get$($role)Permissions());"
    }
}

$solutionFolders = @"
  <Folder Name="/src/$FOLDER_NAME/">
    <File Path="src/$FOLDER_NAME/readme.md" />
$($srcProjects -join "`n")
  </Folder>
  <Folder Name="/tests/unit/$FOLDER_NAME/">
$($testProjects -join "`n")
  </Folder>
"@
Edit-Integration $solution '</Solution>' { param($match) "$solutionFolders`n$match" }
Edit-Integration 'docs/readme.md' '\z' { "`n## $MODULE_NAME Docs`n`n[Module overview](../$source/readme.md)`n" }

$hosts = @{ 'local-modules' = "https://localhost:$LOCAL_PORT" }
$notes = @()
if ($INCLUDE_CORE) {
    $hosts['local-core'] = 'https://localhost:4050'
    if ($INCLUDE_DOCKER) { $hosts['docker-core'] = 'http://localhost:5050' }
    $notes += "Core exposes the same endpoint at /api/v1/$slug/health."
    $reference = "    <ProjectReference Include=`"../../$FOLDER_NAME/$MODULE_NAME.API/$MODULE_NAME.API.csproj`" AdditionalProperties=`"IsCoreHostPublish=true`" />"
    Edit-Integration "$core/Core.API.csproj" '(?m)^ +<ProjectReference [^\r\n]*Shared\.API\.csproj[^\r\n]*' { param($match) "$match`n$reference" }
    Edit-Integration "$core/Program.cs" '(?m)^ +\.AddApplicationPart\(typeof\(Shared\.API\.' {
        param($match) "   .AddApplicationPart(typeof($MODULE_NAME.API.Configure.$($prefix)Module).Assembly)`n$match"
    }
    Edit-Integration "$core/Program.cs" '(?m)^builder\.Services\.AddSharedApiVersioning\(\);' {
        param($match) "$MODULE_NAME.API.Configure.$($prefix)Module.Add$($prefix)Module(builder.Services, builder.Configuration);`n$MODULE_NAME.API.Configure.DependencyInjection.Configure(builder);`n`n$match"
    }
    Edit-Integration "$core/Program.cs" '(?m)^app\.MapControllers\(\);' {
        param($match) "$match`n$($values.HealthEndpoint)"
    }
    $hostTests = 'back/tests/e2e/Core.API.EndToEnd.Tests/CrossModule/ApiHostCharacterizationTests.cs'
    Edit-Integration $hostTests '(?m)^ +if \(host != "Shared"\)' {
        param($match)
        @"
         if (host == "Core")
         {
            using var health = await client.GetAsync("/api/v1/$slug/health", ct);
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
         }

$match
"@
    }
    if ($INCLUDE_DOCKER -and $DATABASE -eq 'MongoDB') {
        Edit-Integration 'infra/docker-compose.core.yaml' '(?m)^ +ConnectionStrings__SharedDb:[^\r\n]+' { param($match) "$match`n$($values.DockerDb)" }
    }
}
if ($INCLUDE_DOCKER) {
    $hosts['docker-modules'] = "http://localhost:$DOCKER_PORT"
    $notes += "Docker Compose maps port $DOCKER_PORT to the standalone API."
    $docker = Read-InputFile 'back/src/04.Courier/Courier.API/Dockerfile'
    Add-OutputFile "$api/Dockerfile" ($docker.Replace('04.Courier',$FOLDER_NAME).Replace('Courier.API',"$MODULE_NAME.API"))
    $service = Expand-ModuleTemplate 'compose.yaml'
    Edit-Integration 'infra/docker-compose.modules.yaml' '(?m)^networks:' { param($match) "$service`n$match" }
    Edit-Integration '.github/workflows/security.yml' '(?m)^ +module: \[[^\r\n]+\]' {
        param($match) $match.TrimEnd(']') + ", $FOLDER_NAME/$MODULE_NAME.API]"
    }
}
foreach ($environment in $hosts.Keys) {
    $bru = "back/tests/bruno/environments/$environment.bru"
    if ((Read-InputFile $bru) -match "(?m)^\s*host\.$slug\s*:") { throw "Duplicate host in $bru" }
    Edit-Integration $bru '(?m)^  version:' { param($match) "  host.$($slug): $($hosts[$environment])`n$match" }
}
$values.HostingNotes = $notes -join ' '
Add-OutputFile "$source/readme.md" (Expand-ModuleTemplate 'readme.md')

Write-Host "Module $MODULE_NAME ($DATABASE) in $FOLDER_NAME"
$plan.Keys | ForEach-Object { Write-Host "  $_" }
Write-Host "  $api/packages.lock.json"
Write-Host "  $seederLock"
if ($INCLUDE_CORE) { Write-Host "  $core/packages.lock.json" }
if ($WHAT_IF) { Write-Host 'Preview only. No files written.'; return }

# Build a disposable copy. No repository file changes until all checks pass.
function Write-ModuleFile([string]$Path, [string]$Content) {
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path)) | Out-Null
    $encoding = $utf8
    if ([IO.File]::Exists($Path)) {
        $reader = [IO.StreamReader]::new($Path, $utf8, $true)
        try {
            [void]$reader.Peek()
            $encoding = $reader.CurrentEncoding
        } finally { $reader.Dispose() }
    }
    [IO.File]::WriteAllText($Path, $Content, $encoding)
}

function Copy-BuildInputs([string]$Relative) {
    foreach ($item in Get-ChildItem -LiteralPath (Join-Path $root $Relative)) {
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
        $path = "$Relative/$($item.Name)"
        if ($item.PSIsContainer) {
            if ($item.Name -notin 'bin','obj','TestResults','node_modules','bruno') { Copy-BuildInputs $path }
        } elseif ($item.Extension -in '.cs','.csproj','.props','.targets','.resx','.slnx','.json','.xml') {
            $destination = Join-Path $stage $path
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination)) | Out-Null
            if ($item.Name -like 'appsettings*.json') {
                Write-ModuleFile $destination '{}'
            } else {
                [IO.File]::Copy($item.FullName, $destination)
            }
        }
    }
}

$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$stageName = 'module-build-' + [guid]::NewGuid().ToString('N')
$stage = Join-Path $temp $stageName
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    Copy-BuildInputs 'back'
    Copy-Item -LiteralPath (Join-Path $root 'global.json') -Destination $stage
    foreach ($path in $plan.Keys) { Write-ModuleFile (Join-Path $stage $path) $plan[$path] }
    $coreLock = "$core/packages.lock.json"
    if ($INCLUDE_CORE) { $originals[$coreLock] = Read-InputFile $coreLock }

    Push-Location $stage
    try {
        Write-Host 'Restoring packages and checking application locks...'
        Invoke-Checked dotnet @('restore', "$api/$MODULE_NAME.API.csproj", '--verbosity', 'quiet')
        Invoke-Checked dotnet @('restore', "$seeder/DatabaseSeeder.csproj", '--force-evaluate', '--verbosity', 'quiet')
        if ($INCLUDE_CORE) {
            Invoke-Checked dotnet @('restore', "$core/Core.API.csproj", '--force-evaluate', '--verbosity', 'quiet')
        }
        Invoke-Checked dotnet @('restore', $solution, '-p:EnforceApplicationLocks=true', '--verbosity', 'quiet')
        # The disposable copy has no Git root for the Fluent Assertions skill installer.
        Invoke-Checked dotnet @('build', $solution, '--no-restore', '-m:1', '-p:FluentAssertionsSkill=false', '-clp:ErrorsOnly')
        Invoke-Checked dotnet @('test', '--test-modules', "**/bin/Debug/$DOTNET_VERSION/*.Tests.dll", '--root-directory', $tests)
        # Core's architecture guard evaluates all production projects, including standalone modules.
        Invoke-Checked dotnet @('test', '--test-modules', "**/bin/Debug/$DOTNET_VERSION/Core.API.Tests.dll", '--root-directory', 'back/tests/unit/00.Core')
        if ($INCLUDE_CORE) {
            Invoke-Checked dotnet @('test', '--test-modules', "**/bin/Debug/$DOTNET_VERSION/Core.API.EndToEnd.Tests.dll", '--root-directory', 'back/tests/e2e', '--', '--filter-class', '*ApiHostCharacterizationTests')
        }
        if ($INCLUDE_DOCKER) {
            $composeFiles = @('modules')
            if ($INCLUDE_CORE -and $DATABASE -eq 'MongoDB') { $composeFiles += 'core' }
            foreach ($kind in $composeFiles) {
                $options = @('compose')
                if (Test-Path -LiteralPath $envFile) { $options += @('--env-file', $envFile) }
                $options += @('-f', "infra/docker-compose.$kind.yaml", 'config', '--no-env-resolution', '--quiet')
                if (!(Test-Path -LiteralPath $envFile)) { $options += '--no-interpolate' }
                Invoke-Checked docker $options
            }
        }
    } finally { Pop-Location }

    Add-OutputFile "$api/packages.lock.json" ([IO.File]::ReadAllText((Join-Path $stage "$api/packages.lock.json")))
    Add-OutputFile $seederLock ([IO.File]::ReadAllText((Join-Path $stage $seederLock)))
    if ($INCLUDE_CORE) { Add-OutputFile $coreLock ([IO.File]::ReadAllText((Join-Path $stage $coreLock))) }

    # Refuse to overwrite edits made while the build was running.
    foreach ($path in $plan.Keys) {
        if ($originals.ContainsKey($path)) {
            if ((Read-InputFile $path) -cne $originals[$path]) { throw "File changed during validation: $path" }
        } elseif (Test-Path -LiteralPath (Join-Path $root $path)) { throw "New file conflict: $path" }
    }
    foreach ($path in $plan.Keys) { Write-ModuleFile (Join-Path $root $path) $plan[$path] }
    foreach ($folder in $folders) {
        [IO.Directory]::CreateDirectory((Join-Path $root "$source/$MODULE_NAME.$folder")) | Out-Null
    }
    Write-Host "Created $MODULE_NAME. Configure secrets as described in $source/readme.md."
    Write-Host 'Next: define business entities, permissions and seed data. Add Bruno requests and Core E2E scenarios for new endpoints.'
} finally {
    $resolved = (Resolve-Path -LiteralPath $stage).Path
    if ($resolved -eq (Join-Path $temp $stageName) -and $stageName -match '^module-build-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
