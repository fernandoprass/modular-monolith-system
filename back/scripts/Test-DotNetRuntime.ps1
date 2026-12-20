[CmdletBinding(DefaultParameterSetName = 'Host')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Image')]
    [string] $Image,
    [Parameter(Mandatory, ParameterSetName = 'Container')]
    [string] $Container
)

$ErrorActionPreference = 'Stop'
$minimum = [version]'10.0.16'
$runtimes = switch ($PSCmdlet.ParameterSetName) {
    'Image' { docker run --rm --network none --entrypoint dotnet $Image --list-runtimes }
    'Container' { docker exec $Container dotnet --list-runtimes }
    'Host' { dotnet --list-runtimes }
}
if ($LASTEXITCODE -ne 0) { throw 'Could not list installed .NET runtimes.' }

$missing = foreach ($framework in 'Microsoft.NETCore.App', 'Microsoft.AspNetCore.App') {
    $pattern = '^' + [regex]::Escape($framework) + '\s+(10\.0\.\d+)\s'
    $versions = foreach ($line in $runtimes) {
        if ($line -match $pattern) { [version]$Matches[1] }
    }
    $latest = $versions | Sort-Object -Descending | Select-Object -First 1
    Write-Host "$framework latest stable 10.0 patch installed: $latest"
    if (!$latest -or $latest -lt $minimum) { $framework }
}
if ($missing) {
    throw "Requires .NET $minimum or a newer 10.0 patch for $($missing -join ', ')."
}
