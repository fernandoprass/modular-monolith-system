# Edits are staged in the same plan as new files. Never infer class names from legacy filenames.
function Find-ServiceType([string]$Folder, [string]$TypeName) {
    $files = @(Get-ChildItem -LiteralPath (Join-Path $root $Folder) -Filter '*.cs' -File |
        Where-Object { [IO.File]::ReadAllText($_.FullName) -cmatch "(?m)^\s*(?:public|internal)\s+(?:sealed |static |partial )*(?:class|interface) $TypeName\b" })
    if ($files.Count -ne 1) { throw "Expected one $TypeName declaration in $Folder." }
    return "$Folder/$($files[0].Name)"
}

function Read-ServiceFile([string]$Path) {
    if (!$plan.Contains($Path)) {
        $originals[$Path] = [IO.File]::ReadAllText((Join-Path $root $Path))
        $plan[$Path] = $originals[$Path]
    }
    return $plan[$Path]
}

function Insert-ServiceMember([string]$Path, [string]$Anchor, [string]$Text) {
    $content = Read-ServiceFile $Path
    $hits = [regex]::Matches($content, $Anchor)
    if ($hits.Count -ne 1) { throw "Expected one match for $Anchor in $Path." }
    $newline = if ($content.Contains("`r`n")) { "`r`n" } else { "`n" }
    $insert = $newline + ($Text.TrimEnd() -replace '\r?\n', $newline)
    $plan[$Path] = $content.Insert($hits[0].Index + $hits[0].Length, $insert)
}

function Add-ServiceConstant([string]$Group, [string]$Name, [string]$Value) {
    $parent = "class $($prefix)Const\s*\{"
    $indent = '   '
    foreach ($section in $Group.Split('.')) {
        $anchor = "(?m)^$indent" + "public static class $section\s*\{"
        if ((Read-ServiceFile $constants) -cnotmatch $anchor) {
            Insert-ServiceMember $constants $parent "$($indent)public static class $section`n$indent{`n$indent}"
        }
        $parent = $anchor
        $indent += '   '
    }
    Insert-ServiceMember $constants $parent "$($indent)public const string $Name = $Value;"
}

$domain = "$baseSource/$moduleName.Domain"
$infrastructure = "$baseSource/$moduleName.Infrastructure"
$context = Find-ServiceType $infrastructure "$($prefix)DbContext"
if ((Read-ServiceFile $context) -notmatch 'ApplyConfigurationsFromAssembly\(') {
    throw "Expected EF Core assembly configuration discovery in $context."
}
Insert-ServiceMember $context "class $($prefix)DbContext[^{]+\{" "   public DbSet<$moduleName.Domain.Entities.$CLASS_NAME> $classPlural { get; set; }"
Add-ServiceFile "$infrastructure/Configurations/$($CLASS_NAME)Configuration.cs" 'Infrastructure/Configurations/Configuration.cs'

if ($createRepository) {
    $contractPath = Find-ServiceType "$domain/Interfaces" "I$($prefix)UnitOfWork"
    $implementationPath = Find-ServiceType "$infrastructure/UoW" "$($prefix)UnitOfWork"
    $repositoryType = "$moduleName.Domain.Repositories.I$($CLASS_NAME)Repository"
    Insert-ServiceMember $contractPath "interface I$($prefix)UnitOfWork[^{]+\{" "   $repositoryType $classPlural { get; }"
    Insert-ServiceMember $implementationPath "class $($prefix)UnitOfWork\([^)]*\bdbContext\b[^)]*\)[^{]+\{" "   public $repositoryType $classPlural { get; } = new $moduleName.Infrastructure.Repositories.$($CLASS_NAME)Repository(dbContext);"

    $constants = Find-ServiceType $domain "$($prefix)Const"
    Add-ServiceConstant 'Entity' $CLASS_NAME "nameof(Entities.$CLASS_NAME)"
    Add-ServiceConstant 'Message.Variable' $CLASS_NAME "`"$classCamel`""
    if ($audit) { Add-ServiceConstant 'Logger.Feature' $classPlural "`"$classPluralLower`"" }
    $provider = Find-ServiceType "$domain/Messages" "$($prefix)TranslatedMessagesProvider"
    $translations = foreach ($language in 'English','Spanish','PortugueseBrazil') {
        "      AddVariableTranslation($($prefix)Const.Message.Variable.$CLASS_NAME, Shared.Domain.LanguageOptions.$language, `"$CLASS_NAME`");"
    }
    Insert-ServiceMember $provider 'private void AddVariableTranslations\(\)\s*\{' ($translations -join "`n")
}

if ($createController -and $PERMISSIONS -eq 'Y') {
    $permissionPath = Find-ServiceType $domain "$($prefix)Permission"
    if ((Read-ServiceFile $permissionPath) -cmatch "class $classPlural\b") { throw "Permission group $classPlural already exists." }
    Insert-ServiceMember $permissionPath "class $($prefix)Permission\s*\{" (Expand-ServiceTemplate 'Domain/Permission.cs')
    $seedPath = Find-ServiceType 'back/src/99.Seeder/DatabaseSeeder/Authorization/Permissions' "$($prefix)Permissions"
    if ((Read-ServiceFile $seedPath) -match "Permission\.$classPlural\.") { throw "Permissions already seeded for $classPlural." }
    Insert-ServiceMember $seedPath '(?:Get\(\)\s*=>|List<PermissionDefinition>\s+permissions\s*=)\s*\[' (Expand-ServiceTemplate 'Seeder/Permissions.cs')
}

# Older modules may define the registration class without invoking it.
$hostsToCheck = @("$baseSource/$moduleName.API/Program.cs", 'back/src/00.Core/Core.API/Program.cs')
foreach ($hostPath in $hostsToCheck) {
    $hostCode = [IO.File]::ReadAllText((Join-Path $root $hostPath))
    if ($hostCode -notmatch "\.Add$($prefix)Module\(") { continue }
    $qualifier = if ($hostPath -like '*/Core.API/*') { "$moduleName.API.Configure." } else { '' }
    $call = "$($qualifier)DependencyInjection.Configure(builder);"
    if (!$hostCode.Contains($call)) {
        Insert-ServiceMember $hostPath "(?m)^[^\r\n]*\.Add$($prefix)Module\([^\r\n]*\);" $call
    }
}
