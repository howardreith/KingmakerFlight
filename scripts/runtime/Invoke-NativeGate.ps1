[CmdletBinding()]
param([Parameter(Mandatory = $true)][ValidateSet('s01a-elevation', 's01a-teardown', 's01a-deadline', 's01a-unload-interrupt', 's01b-controls')][string] $Scenario)

# Controller gate `native`: builds the committed candidate, runs the requested native scenario in the isolated game copy
# and prints a compact review-evidence record (checks, problems, stage observations, writer trace, hold, reach sweep,
# stills, input, teardown, runtime identity, restoration) into the gate log. `s01a-elevation` also runs `s01a-teardown`, `s01a-deadline` and `s01a-unload-interrupt`
# afterwards (the harness teardown and deadline proofs belong to the same item), but never after a failed run or an owner-state leak.
# Passes only when every run's verdict passed.
. (Join-Path $PSScriptRoot 'FlightLab.Common.ps1')
& (Join-Path $PSScriptRoot '..\Build.ps1') -Configuration Release
$scenarios = if ($Scenario -eq 's01a-elevation') { @('s01a-elevation', 's01a-teardown', 's01a-deadline', 's01a-unload-interrupt') } else { @($Scenario) }

$failures = @()
foreach ($run in $scenarios) {
    $output = & (Join-Path $PSScriptRoot 'Invoke-NativeScenario.ps1') -Scenario $run
    $summary = ($output | Out-String) | ConvertFrom-Json
    $resultPath = Join-Path (Join-Path (Get-LabPaths).Evidence $summary.runId) 'runtime-result.json'
    $result = if (Test-Path -LiteralPath $resultPath) { Get-Content -LiteralPath $resultPath -Raw | ConvertFrom-Json } else { $null }
    Write-GateRecord $run $summary $result
    Write-Host "native gate: run=$($summary.runId) scenario=$run verdict=$($summary.verdict.passed) status=$($summary.result) window_input=$($summary.window_input) leak=$($summary.restoration.leak) reservation=$(Get-OptionalValue $summary @('release', 'reservation')) commit=$($summary.commit) dll=$($summary.dll_sha256)"
    if ($summary.commit -ne (Get-GitMetadata).Commit -or $summary.dirty) { $failures += "$run is not bound to the clean current candidate" }
    elseif (-not $summary.verdict.passed) { $failures += "$run did not pass: $($summary.verdict.problems -join '; ')" }
    elseif ((Get-OptionalValue $summary @('release', 'reservation')) -ne 'released' -or -not (Get-OptionalValue $summary @('release', 'flight_lock_released'))) { $failures += "$run did not release what it owned: reservation=$(Get-OptionalValue $summary @('release', 'reservation')) lock_released=$(Get-OptionalValue $summary @('release', 'flight_lock_released'))" }
    if ($failures.Count -gt 0 -or $summary.restoration.leak) {
        if ($summary.restoration.leak) { $failures += "$run recorded an owner-state leak; no further native run starts" }
        break
    }
}
if ($failures.Count -gt 0) { throw ($failures -join ' | ') }
Write-Host "Native gate passed ($($scenarios -join ', '))."
