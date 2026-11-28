[CmdletBinding()]
param([ValidateSet('Debug', 'Release')][string] $Configuration = 'Release')

# The required gate: repository hygiene, manifest/loader consistency, pinned loader references, qualified game
# references, product + harness build, and the offline behavior tests. Native scenarios are separate (docs/VALIDATION.md).
. (Join-Path $PSScriptRoot 'Common.ps1')
$root = Get-RepositoryRoot
& (Join-Path $PSScriptRoot 'Build.ps1') -Configuration $Configuration
Invoke-MSBuildChecked (Join-Path $root 'tests\KingmakerFlight.Tests\KingmakerFlight.Tests.csproj') $Configuration
$runner = Join-Path $root "artifacts\tests\$Configuration\KingmakerFlight.Tests.exe"
Assert-FileExists $runner 'Test runner'
$output = & $runner 2>&1
$exitCode = $LASTEXITCODE
$output | ForEach-Object { Write-Host $_ }
$summary = @($output | Where-Object { "$_" -match '^RESULT total=(\d+) passed=(\d+) failed=(\d+)$' }) | Select-Object -Last 1
if (-not $summary) { throw 'Test runner did not emit its RESULT line.' }
$match = [regex]::Match([string] $summary, '^RESULT total=(\d+) passed=(\d+) failed=(\d+)$')
Write-JsonFile (Join-Path $root 'artifacts\qualification\tests.json') ([ordered]@{
    status = $(if ($exitCode -eq 0) { 'passed' } else { 'failed' })
    total = [int] $match.Groups[1].Value
    passed = [int] $match.Groups[2].Value
    failed = [int] $match.Groups[3].Value
})
if ($exitCode -ne 0) { throw "Tests failed (exit=$exitCode)." }
Write-Host 'Gate passed.'
