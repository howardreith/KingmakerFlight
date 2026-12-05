[CmdletBinding()]
param()

# Self-tests of the build's game-reference identity: a GamePath.props that overrides the managed directory is refused,
# and a compile whose game references resolve to bytes other than references\game-identity.json fails before
# compilation (KMFGAME). Uses a temporary directory; the repository's artifacts are not written by the failing build.
. (Join-Path $PSScriptRoot '..\..\scripts\Common.ps1')
$ErrorActionPreference = 'Stop'
$results = New-Object System.Collections.Generic.List[string]
$temp = Join-Path ([IO.Path]::GetTempPath()) ('kmf-buildtest-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $temp | Out-Null
try {
    # 1. A conflicting managed-directory override in GamePath.props.
    $props = Join-Path $temp 'GamePath.props'
    Set-Content -LiteralPath $props -Value '<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003"><PropertyGroup><KingmakerInstallDir>C:\Games\Kingmaker</KingmakerInstallDir><KingmakerManagedDir>C:\Elsewhere</KingmakerManagedDir></PropertyGroup></Project>'
    try {
        Get-KingmakerConfiguration $props | Out-Null
        $results.Add('FAIL a GamePath.props managed-directory override is refused: accepted')
    }
    catch {
        if ($_.Exception.Message -like '*only KingmakerInstallDir*') { $results.Add('PASS a GamePath.props managed-directory override is refused') }
        else { $results.Add("FAIL a GamePath.props managed-directory override is refused: $($_.Exception.Message)") }
    }

    # 1b. An override with an extra compiler setting, an import or a condition is refused before any compilation.
    foreach ($case in @(
            @{ name = 'an extra compiler-setting property'; xml = '<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003"><PropertyGroup><KingmakerInstallDir>C:\Games\Kingmaker</KingmakerInstallDir><LangVersion>latest</LangVersion></PropertyGroup></Project>' }
            @{ name = 'an import'; xml = '<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003"><PropertyGroup><KingmakerInstallDir>C:\Games\Kingmaker</KingmakerInstallDir></PropertyGroup><Import Project="x.props" /></Project>' }
            @{ name = 'a condition'; xml = '<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003"><PropertyGroup Condition="true"><KingmakerInstallDir>C:\Games\Kingmaker</KingmakerInstallDir></PropertyGroup></Project>' })) {
        Set-Content -LiteralPath $props -Value $case.xml
        try {
            Get-KingmakerConfiguration $props | Out-Null
            $results.Add("FAIL a GamePath.props with $($case.name) is refused: accepted")
        }
        catch {
            if ($_.Exception.Message -like '*only KingmakerInstallDir*') { $results.Add("PASS a GamePath.props with $($case.name) is refused before compilation") }
            else { $results.Add("FAIL a GamePath.props with $($case.name) is refused: $($_.Exception.Message)") }
        }
    }
    # The supported install-directory-only override still resolves (it is what the build receives).
    $supported = Join-Path $temp 'Supported.props'
    $install = (Get-KingmakerConfiguration).InstallDir
    Set-Content -LiteralPath $supported -Value ('<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003"><PropertyGroup><KingmakerInstallDir>' + [Security.SecurityElement]::Escape($install) + '</KingmakerInstallDir></PropertyGroup></Project>')
    if ((Get-KingmakerConfiguration $supported).InstallDir -eq $install) { $results.Add('PASS the supported install-directory override resolves to that install') }
    else { $results.Add('FAIL the supported install-directory override resolves to that install') }

    # 2. A compile whose game references are not the qualified bytes.
    $game = Get-KingmakerConfiguration
    $managed = Join-Path $temp 'Managed'
    New-Item -ItemType Directory -Force -Path $managed | Out-Null
    foreach ($assembly in @((Get-GameIdentityDefinition).assemblies)) { Copy-Item -LiteralPath (Join-Path $game.ManagedDir $assembly.file) -Destination $managed }
    $stream = [IO.File]::Open((Join-Path $managed 'Assembly-CSharp.dll'), [IO.FileMode]::Append)
    try { $stream.WriteByte(0) } finally { $stream.Dispose() }
    $project = Join-Path (Get-RepositoryRoot) 'src\KingmakerFlight\KingmakerFlight.csproj'
    $output = & dotnet msbuild $project /nologo /t:Rebuild /p:Configuration=Release "/p:KingmakerManagedDir=$managed" "/p:OutputPath=$temp\bin\" "/p:IntermediateOutputPath=$temp\obj\" 2>&1 | ForEach-Object { "$_" }
    $failedOnIdentity = ($LASTEXITCODE -ne 0) -and (@($output | Where-Object { $_ -match 'KMFGAME' -and $_ -match 'Assembly-CSharp' }).Count -gt 0)
    if ($failedOnIdentity) { $results.Add('PASS a compile against non-qualified game references fails before compilation (KMFGAME)') }
    else { $results.Add("FAIL a compile against non-qualified game references fails before compilation: exit $LASTEXITCODE; $(@($output | Select-Object -Last 5) -join ' | ')") }
    if (Test-Path -LiteralPath (Join-Path $temp 'bin\KingmakerFlight.dll')) { $results.Add('FAIL no product DLL is produced from non-qualified references') }
    else { $results.Add('PASS no product DLL is produced from non-qualified references') }
}
finally {
    Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue
}

$results | ForEach-Object { Write-Host $_ }
$failed = @($results | Where-Object { $_ -like 'FAIL*' }).Count
Write-Host "RESULT total=$($results.Count) passed=$($results.Count - $failed) failed=$failed"
if ($failed -gt 0) { exit 1 }
