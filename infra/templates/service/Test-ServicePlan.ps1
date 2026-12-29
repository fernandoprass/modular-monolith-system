# Validate a disposable copy before touching the destination. Do not copy secrets or build output.
function Copy-ServiceInputs([string]$Relative) {
    foreach ($item in Get-ChildItem -LiteralPath (Join-Path $root $Relative)) {
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
        $path = "$Relative/$($item.Name)"
        if ($item.PSIsContainer) {
            if ($item.Name -notin 'bin','obj','TestResults','node_modules','bruno') { Copy-ServiceInputs $path }
        } elseif ($item.Extension -in '.cs','.csproj','.props','.targets','.resx','.slnx','.json','.xml') {
            $destination = Join-Path $stage $path
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination)) | Out-Null
            if ($item.Name -like 'appsettings*.json') {
                [IO.File]::WriteAllText($destination, '{}', $utf8)
            } else {
                [IO.File]::Copy($item.FullName, $destination)
            }
        }
    }
}

function Invoke-ServiceCheck([string[]]$Arguments) {
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($Arguments -join ' ') failed. No service files written." }
}

$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$stageName = 'service-build-' + [guid]::NewGuid().ToString('N')
$stage = Join-Path $temp $stageName
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    Copy-ServiceInputs 'back'
    Copy-Item -LiteralPath (Join-Path $root 'global.json') -Destination $stage
    foreach ($entry in $plan.GetEnumerator()) {
        $file = Join-Path $stage $entry.Key
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file)) | Out-Null
        [IO.File]::WriteAllText($file, $entry.Value, $utf8)
    }
    Push-Location $stage
    try {
        $projects = @("$baseSource/$moduleName.API")
        if ($createController -and $PERMISSIONS -eq 'Y') { $projects += 'back/src/99.Seeder/DatabaseSeeder' }
        if ($plan.Contains('back/src/00.Core/Core.API/Program.cs') -or $plan.Contains('back/tests/e2e/Core.API.EndToEnd.Tests/CrossModule/ApiHostCharacterizationTests.cs')) {
            $projects += 'back/tests/e2e/Core.API.EndToEnd.Tests'
        }
        Invoke-ServiceCheck @('test', '--project', $testsBase, '-p:FluentAssertionsSkill=false')
        foreach ($project in $projects) {
            Write-Host "Building $project..."
            # Core and standalone builds can target the same module output path.
            Invoke-ServiceCheck @('build', $project, '-m:1', '-p:FluentAssertionsSkill=false', '-clp:ErrorsOnly')
        }
    } finally { Pop-Location }
} finally {
    $resolved = (Resolve-Path -LiteralPath $stage).Path
    if ($resolved -eq (Join-Path $temp $stageName) -and $stageName -match '^service-build-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
