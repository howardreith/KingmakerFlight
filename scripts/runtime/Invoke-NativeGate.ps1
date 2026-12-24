[CmdletBinding()]
param(
    # Any scenario the verdict knows except the supervised fixture tool (checked below, against the verdict's own list).
    [Parameter(Mandatory = $true)][string] $Scenario,
    # The fixture master to load: a file name in the lab's fixtures folder. Omitted: the scenario runner's default.
    [string] $Fixture = '',
    # Third-party mods to load beside Flight; the scenario runner stages them into the copy and verifies them.
    [string] $WriterRunId = '',
    [ValidateSet('CallOfTheWild')][string[]] $WithMods = @()
)

# Controller gate `native`: builds the committed candidate, runs the requested native scenario in the isolated game copy
# and prints a compact review-evidence record (checks, problems, stage observations, writer trace, hold, reach sweep,
# stills, input, teardown, runtime identity, restoration) into the gate log. `s01a-elevation` also runs `s01a-teardown`, `s01a-deadline` and `s01a-unload-interrupt`
# afterwards (the harness teardown and deadline proofs belong to the same item), but never after a failed run or an owner-state leak.
# Passes only when every run's verdict passed on the fixture and the third-party mods that were asked for.
. (Join-Path $PSScriptRoot 'FlightLab.Common.ps1')
if (-not (Test-GateScenario $Scenario)) { throw "The native gate does not run '$Scenario' (an unknown scenario, or the supervised fixture tool)." }
if ($Fixture) { Assert-FixtureName $Fixture }
Assert-TransferPair $Scenario $WriterRunId $Fixture
& (Join-Path $PSScriptRoot '..\Build.ps1') -Configuration Release
$scenarios = if ($Scenario -eq 's01a-elevation') { @('s01a-elevation', 's01a-teardown', 's01a-deadline', 's01a-unload-interrupt') } else { @($Scenario) }
$selection = @{}
if ($WriterRunId) { $selection.WriterRunId = $WriterRunId }
if ($Fixture) { $selection.Fixture = $Fixture }
if ($WithMods.Count -gt 0) { $selection.WithMods = $WithMods }

$failures = @()
foreach ($run in $scenarios) {
    $output = & (Join-Path $PSScriptRoot 'Invoke-NativeScenario.ps1') -Scenario $run @selection
    $summary = ($output | Out-String) | ConvertFrom-Json
    $resultPath = Join-Path (Join-Path (Get-LabPaths).Evidence $summary.runId) 'runtime-result.json'
    $result = if (Test-Path -LiteralPath $resultPath) { Get-Content -LiteralPath $resultPath -Raw | ConvertFrom-Json } else { $null }
    Write-GateRecord $run $summary $result
    $staged = @(Get-OptionalValue $summary @('third_party_mods') | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id) $($_.version)" })
    Write-Host "native gate: run=$($summary.runId) scenario=$run verdict=$($summary.verdict.passed) outcome=$(([string](Get-OptionalValue $summary @('verdict', 'outcome'))) -replace ' ', '-') status=$($summary.result) window_input=$($summary.window_input) leak=$($summary.restoration.leak) reservation=$(Get-OptionalValue $summary @('release', 'reservation')) commit=$($summary.commit) dll=$($summary.dll_sha256) fixture=$(Get-OptionalValue $summary @('fixture')) fixture_sha256=$(Get-OptionalValue $summary @('fixture_sha256')) third_party_mods=[$($staged -join ', ')]"
    if ($summary.commit -ne (Get-GitMetadata).Commit -or $summary.dirty) { $failures += "$run is not bound to the clean current candidate" }
    elseif (-not $summary.verdict.passed) { $failures += "$run did not pass: $(@(@($summary.verdict.problems) + @(Get-OptionalValue $summary @('verdict', 'not_shown'))) -join '; ')" }
    elseif ((Get-OptionalValue $summary @('release', 'reservation')) -ne 'released' -or -not (Get-OptionalValue $summary @('release', 'flight_lock_released'))) { $failures += "$run did not release what it owned: reservation=$(Get-OptionalValue $summary @('release', 'reservation')) lock_released=$(Get-OptionalValue $summary @('release', 'flight_lock_released'))" }
    else {
        # The run is the one that was asked for: its fixture and exactly the requested third-party mods, as recorded.
        $stagedIds = @(Get-OptionalValue $summary @('third_party_mods') | Where-Object { $null -ne $_ } | ForEach-Object { [string] $_.id })
        if ($Fixture -and [string] (Get-OptionalValue $summary @('fixture')) -cne $Fixture) { $failures += "$run did not load the requested fixture $Fixture" }
        if (($stagedIds -join ',') -cne (@($WithMods) -join ',')) { $failures += "$run staged [$($stagedIds -join ', ')], not the requested third-party mods [$(@($WithMods) -join ', ')]" }
    }
    if ($failures.Count -gt 0 -or $summary.restoration.leak) {
        if ($summary.restoration.leak) { $failures += "$run recorded an owner-state leak; no further native run starts" }
        break
    }
}
if ($failures.Count -gt 0) { throw ($failures -join ' | ') }
if ($Scenario -cin $script:SaveWriters) {
    $lab = Get-LabPaths
    $dir = Join-Path $lab.Evidence $summary.runId
    Write-JsonFileOnce $lab.Evidence (Join-Path $dir 'writer-receipt.json') ([ordered]@{
        runId = $summary.runId
        summary = Get-Sha256 (Join-Path $dir 'run-summary.json')
        result = Get-Sha256 $resultPath
        request = Get-Sha256 (Join-Path $dir 'request.json')
        sha256 = $summary.archive.sha256
    })
}
Write-Host "Native gate passed ($($scenarios -join ', '))."
