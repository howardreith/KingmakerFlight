[CmdletBinding()]
param([Parameter(Mandatory = $true)][ValidateSet('s01a-elevation', 's01a-teardown')][string] $Scenario)

# Controller gate `native`: builds the committed candidate, runs the requested native scenario in the isolated game copy
# and prints a compact review-evidence record (stage observations, writer trace, hold, reach sweep, stills, input,
# teardown, runtime identity, restoration) into the gate log. `s01a-elevation` also runs `s01a-teardown` afterwards (the
# harness teardown proof belongs to the same item). Passes only when every run's verdict passed (expected scenario
# outcome, game exited by itself with code 0, clean restoration with no owner-state difference).
. (Join-Path $PSScriptRoot 'FlightLab.Common.ps1')
& (Join-Path $PSScriptRoot '..\Build.ps1') -Configuration Release
$scenarios = if ($Scenario -eq 's01a-elevation') { @('s01a-elevation', 's01a-teardown') } else { @($Scenario) }

function Show([string] $Title, $Value) {
    Write-Host "===== $Title"
    Write-Host ($Value | ConvertTo-Json -Depth 12 -Compress)
}

$failures = @()
foreach ($run in $scenarios) {
    $output = & (Join-Path $PSScriptRoot 'Invoke-NativeScenario.ps1') -Scenario $run
    $summary = ($output | Out-String) | ConvertFrom-Json
    $evidence = Join-Path (Get-LabPaths).Evidence $summary.runId
    $resultPath = Join-Path $evidence 'runtime-result.json'
    $result = if (Test-Path -LiteralPath $resultPath) { Get-Content -LiteralPath $resultPath -Raw | ConvertFrom-Json } else { $null }
    Write-Host "########## scenario $run"
    Show 'run summary' $summary
    if ($result) {
        Show 'checks' @($result.checks | ForEach-Object { [ordered]@{ passed = $_.passed; name = $_.name } })
        foreach ($name in @('environment', 'isolation', 'product', 'realInput', 'teardown', 'stills', 'writerTrace')) {
            if ($result.PSObject.Properties[$name]) { Show $name $result.$name }
        }
        if ($result.PSObject.Properties['stages']) {
            # One record per stage: flyer and reference unit observations, reach queries and the writer trace so far.
            foreach ($stage in @($result.stages)) { Show "stage $($stage.label)" $stage }
        }
        if ($result.PSObject.Properties['failure']) { Show 'failure' $result.failure }
    }
    Write-Host "native gate: run=$($summary.runId) scenario=$run verdict=$($summary.verdict.passed) status=$($summary.result) real_input=$($summary.real_input) leak=$($summary.restoration.leak) commit=$($summary.commit) dll=$($summary.dll_sha256)"
    if ($summary.commit -ne (Get-GitMetadata).Commit -or $summary.dirty) { $failures += "$run is not bound to the clean current candidate" }
    elseif (-not $summary.verdict.passed) { $failures += "$run did not pass: $($summary.verdict.problems -join '; ')" }
}
if ($failures.Count -gt 0) { throw ($failures -join ' | ') }
Write-Host "Native gate passed ($($scenarios -join ', '))."
