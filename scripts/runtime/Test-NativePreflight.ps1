[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string] $Scenario,
    [Parameter(Mandatory=$true)][string] $GateLog,
    [string] $Fixture = 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks',
    [ValidateSet('CallOfTheWild')][string[]] $WithMods = @(),
    [string] $WriterRunId = '',
    # Records the owner's current saves as the new continuity baseline, with the owner's confirmation in their words.
    [string] $OwnerSnapshot = '',
    [Parameter(Mandatory=$true)][switch] $WhatIf
)

# No-launch protected preflight, run before a native session (docs/VALIDATION.md). Deliberately no launch or staging path.
# The only transaction writes are the reservation and lock, and with -OwnerSnapshot the snapshot in the runtime state.
if (-not $WhatIf) { throw 'Use -WhatIf. This probe cannot launch a game.' }
. (Join-Path $PSScriptRoot 'FlightLab.Common.ps1')
$lab = Get-LabPaths
$root = Get-RepositoryRoot
if (-not (Test-GateScenario $Scenario)) { throw 'Unknown or supervised scenario' }
Assert-TransferPair $Scenario $WriterRunId $Fixture
Assert-FixtureName $Fixture
$git = Get-GitMetadata
$b = Get-Content -Raw (Join-Path $root 'artifacts/qualification/build.json') | ConvertFrom-Json
if ($git.Dirty -or $b.dirty -or $b.status -ne 'passed' -or $git.Commit -ne $b.commit -or $b.configuration -ne 'Release') { throw 'Unverified build' }
$log = Get-Item -LiteralPath $GateLog
$lines = [IO.File]::ReadAllLines($log.FullName)
if ($log.Name -ne ('gate-' + $git.Commit.Substring(0,7) + '.txt') -or
    @($lines | Where-Object { $_ -match '^RESULT total=(\d+) passed=\1 failed=0$' }).Count -ne 3 -or
    $lines[-1] -ne 'Gate passed.') { throw 'Missing successful source gate' }
Assert-RepositoryHygiene
Assert-ProductManifest
Write-Host "Source PASS $($git.Commit) $(Get-Sha256 $log.FullName)"
$dll = Join-Path $root 'artifacts/bin/Release/KingmakerFlight/KingmakerFlight.dll'
$harness = Join-Path $root 'artifacts/bin/Release/RuntimeHarness/KingmakerFlightHarness.dll'
if ((Get-Sha256 $dll) -ne $b.dll_sha256 -or (Get-Sha256 $harness) -ne $b.harness_sha256 -or
    (Get-Sha256 (Join-Path $root 'Info.json')) -ne $b.info_json_sha256) { throw 'Package mismatch' }
if ($WithMods.Count) {
    $provider = Join-Path $lab.Root 'third-party-mods/CallOfTheWild'
    Assert-NoLinksBelow $provider 'Provider'
    $info = Get-Content -Raw (Join-Path $provider 'Info.json') | ConvertFrom-Json
    Assert-SaveRoster @([pscustomobject]@{ id=$info.Id; version=$info.Version
        assembly_sha256=Get-Sha256 (Join-Path $provider 'CallOfTheWild.dll')
        settings_sha256=Get-Sha256 (Join-Path $provider 'settings.json') }) $WithMods
}
Write-Host "Package PASS product=$($b.dll_sha256) harness=$($b.harness_sha256) manifest=$($b.info_json_sha256)"
$held = Enter-RuntimeTransaction $lab "Flight preflight $Scenario"
try {
    Assert-CopyIdentity $lab
    Assert-ParamsBaseline $lab
    if (-not (Test-CopyUnstaged $lab)) { throw 'Copy not restored' }
    $seed = Resolve-FixtureMaster $lab $Fixture
    if ((Get-Sha256 $seed) -ne $script:SeedHash) { throw 'Fixture mismatch' }
    if ($WriterRunId) { [void](Get-VerifiedTransfer $lab $Scenario $WriterRunId $b $WithMods) }
    # The newest run that finished (a run interrupted before it wrote a summary is named, with its recovery record).
    $runs = @(Get-ChildItem -LiteralPath $lab.Evidence -Directory | Where-Object { $_.Name -match '^\d{8}T\d{6}Z-' } | Sort-Object Name -Descending)
    $latest = $runs | Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'run-summary.json') } | Select-Object -First 1
    foreach ($skipped in @($runs | Where-Object { $_.Name -gt $latest.Name })) {
        $recovered = Join-Path $lab.State ('recovered-' + $skipped.Name + '.json')
        # R29 (b), the owner's choice of 2026-12-26: a summary or a receipt, nothing else. A launcher that stops before staging
        # writes the recovery shortcut's own receipt (Invoke-NativeScenario); an empty folder is no longer accepted by name.
        if (Test-Path -LiteralPath $recovered) { Write-Host "Interrupted run $($skipped.Name) recovered: $(Get-Sha256 $recovered)"; continue }
        throw "Run $($skipped.Name) has neither a summary nor a recovery record"
    }
    $prior = Get-Content -Raw (Join-Path $latest.FullName 'run-summary.json') | ConvertFrom-Json
    if ($prior.outcome -ne 'final' -or $prior.release.reservation -ne 'released' -or !$prior.release.flight_lock_released -or
        $prior.restoration.leak -or !$prior.restoration.owner_matches_baseline -or !$prior.restoration.copy_mods_empty -or !$prior.restoration.copy_params_restored) { throw 'Prior transaction unresolved' }
    $old = ConvertTo-Inventory (Get-Content -Raw (Join-Path $latest.FullName 'owner-inventory-before.json') | ConvertFrom-Json)
    $end = ConvertTo-Inventory (Get-Content -Raw (Join-Path $latest.FullName 'owner-inventory-after.json') | ConvertFrom-Json)
    if (-not (Test-InventoryUnchanged $old $end)) { throw 'Prior protected inventory changed during transaction' }
    $a = Get-OwnerStateInventory $lab
    Assert-NoContention $lab 0 'during dry run' $held.Reservation
    $z = Get-OwnerStateInventory $lab
    if (-not (Test-InventoryUnchanged $a $z)) { throw 'Protected inventory changed in dry run' }
    $snapshotPath = Join-Path $lab.State 'owner-save-snapshot.json'
    $snapshot = if (Test-Path -LiteralPath $snapshotPath) { Get-Content -Raw -LiteralPath $snapshotPath | ConvertFrom-Json } else { $null }
    $baseline = Resolve-SaveBaseline $prior.runId $end $snapshot
    $nowSaves = Get-SaveLines $z
    $changes = Compare-Inventory ([ordered]@{ saves = [string[]] @($baseline.Saves) }) ([ordered]@{ saves = $nowSaves })
    foreach ($change in $changes) { Write-Host "Save change since $($baseline.Source): $change" }
    $continuous = $changes.Count -eq 0
    Write-Host "Protected inventory stable across both transaction checks. Prior run=$($prior.runId) unchanged saves since $($baseline.Source)=$continuous"
    if ($OwnerSnapshot) {
        Assert-WritableDestination $lab.State $snapshotPath 'Owner snapshot'
        $record = [ordered]@{ taken_utc = [DateTime]::UtcNow.ToString('o'); after_run = $prior.runId; owner_confirmation = $OwnerSnapshot
            replaced = $baseline.Source; changes = @($changes); saves = $nowSaves }
        [IO.File]::WriteAllText($snapshotPath, ($record | ConvertTo-Json -Depth 4), [Text.UTF8Encoding]::new($false))
        Write-Host "Owner snapshot recorded after run $($prior.runId): $($nowSaves.Count) saves, $(Get-Sha256 $snapshotPath)"
        $continuous = $true
    }
    if (!$continuous) { throw 'Protected saves differ between sessions. No staging.' }
    Write-Host "Protected continuity PASS. WhatIf $Scenario [$WithMods] copy identity, loader baseline and immutable fixture verified. No game started."
}
finally {
    $released = Exit-RuntimeLock $lab $held
    if (!$released.flight_lock_released -or $released.reservation -ne 'released') { throw 'Preflight did not release' }
    Write-Host 'Preflight lock and reservation released.'
}
Write-Host 'WhatIf PASS'
