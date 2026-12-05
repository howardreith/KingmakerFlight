[CmdletBinding()]
param([ValidateSet('Debug', 'Release')][string] $Configuration = 'Release')

# Builds the product (and the test-only runtime harness) against the pinned loader references and the qualified game
# build, then writes a receipt binding the DLL hash to the commit and reference identities.
. (Join-Path $PSScriptRoot 'Common.ps1')
$root = Get-RepositoryRoot
Assert-RepositoryHygiene
Assert-ProductManifest
$game = Get-KingmakerConfiguration
Assert-GameReferences $game
Initialize-PinnedReferences | Out-Null
Invoke-MSBuildChecked (Join-Path $root 'src\KingmakerFlight\KingmakerFlight.csproj') $Configuration
Invoke-MSBuildChecked (Join-Path $root 'tools\RuntimeHarness\KingmakerFlight.RuntimeHarness.csproj') $Configuration
$dll = Join-Path $root "artifacts\bin\$Configuration\KingmakerFlight\KingmakerFlight.dll"
$harness = Join-Path $root "artifacts\bin\$Configuration\RuntimeHarness\KingmakerFlightHarness.dll"
Assert-FileExists $dll 'Built mod DLL'
Assert-FileExists $harness 'Built runtime harness DLL'
$git = Get-GitMetadata
$result = [ordered]@{
    status = 'passed'
    configuration = $Configuration
    commit = $git.Commit
    dirty = $git.Dirty
    dll = $dll
    dll_sha256 = Get-Sha256 $dll
    dll_mvid = [Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes($dll)).ManifestModule.ModuleVersionId.ToString()
    info_json_sha256 = Get-Sha256 (Join-Path $root 'Info.json')
    harness_sha256 = Get-Sha256 $harness
    references = @(Get-BuildReferenceIdentities $game)
    # The game assemblies the compiler actually received, verified before compilation (LoaderReferences.Final.targets).
    compiler_game_inputs = [ordered]@{
        product = (Get-Content -LiteralPath (Join-Path $root 'artifacts\qualification\compiler-inputs-KingmakerFlight.json') -Raw | ConvertFrom-Json).inputs
        harness = (Get-Content -LiteralPath (Join-Path $root 'artifacts\qualification\compiler-inputs-KingmakerFlight.RuntimeHarness.json') -Raw | ConvertFrom-Json).inputs
    }
    built_utc = (Get-Date).ToUniversalTime().ToString('o')
}
Write-JsonFile (Join-Path $root 'artifacts\qualification\build.json') $result
Write-Host "Build passed: $dll"
Write-Host "DLL SHA-256: $($result.dll_sha256)  MVID: $($result.dll_mvid)  commit: $($git.Commit) dirty: $($git.Dirty)"
