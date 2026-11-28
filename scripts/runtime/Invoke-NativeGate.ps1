[CmdletBinding()]
param([Parameter(Mandatory = $true)][ValidateSet('s01a-elevation')][string] $Scenario)

# Controller gate `native`: builds the committed candidate and runs one native scenario in the isolated game copy.
# Passes only when every scenario check passed AND the owner's state was confirmed unchanged and the copy restored.
. (Join-Path $PSScriptRoot 'FlightLab.Common.ps1')
& (Join-Path $PSScriptRoot '..\Build.ps1') -Configuration Release
$output = & (Join-Path $PSScriptRoot 'Invoke-NativeScenario.ps1') -Scenario $Scenario
$text = ($output | Out-String)
Write-Host $text
$summary = $text | ConvertFrom-Json
$build = Get-Content -LiteralPath (Join-Path (Get-RepositoryRoot) 'artifacts\qualification\build.json') -Raw | ConvertFrom-Json
Write-Host "native gate: run=$($summary.runId) result=$($summary.result) real_input=$($summary.real_input) restored=$($summary.restoration.restored) commit=$($summary.commit) dll=$($summary.dll_sha256)"
if ($summary.commit -ne $build.commit -or $summary.dirty) { throw 'The native run is not bound to the clean built candidate.' }
if (-not $summary.restoration.restored) { throw "Restoration not confirmed: $($summary.restoration.owner_changes -join '; ')" }
if (-not $summary.restoration.owner_unchanged_without_intervention) { throw "Isolation leak: owner files had to be restored from backup ($($summary.restoration.restored_from_backup -join ', '))." }
if ($summary.result -ne 'passed') { throw "Native scenario $Scenario did not pass (result: $($summary.result))." }
Write-Host 'Native gate passed.'
