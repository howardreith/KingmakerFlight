[CmdletBinding()]
param(
    # s00-make-fixture is the supervised fixture tool: it starts a new vanilla game in the isolated copy and saves it into
    # the run profile (no fixture is needed or loaded); the save is copied to the lab's fixtures only by hand.
    [ValidateSet('s17-walker-stop-open','s17-placement-open','s17-disable-open','s17-pad-passage','s17-attack-repeat-open','s17-lifecycle','s17-cost-open','s16-attack-indoor-cap','s16-attack-indoor-cap-spell','s16-attack-cells-open','s16-gather-open','s16-configs-open','s16-passage-turn','s16-passage-turn-off','s16-gather','s16-attack-indoor','s16-attack-indoor-spell','s16-orders-spell-open','s16-attack-spell-open','s16-indoor-spell','s16-teleport-spell-open','s16-realtime-spell-open','s16-bounce-open','s16-winghit-open','s16-teleport-open','s16-realtime-open','s16-attack-open','s16-indoor','s16-orders-open','s15-mass-pair-write','s15-mass-pair-read','s15-mass-one-write','s15-mass-one-read','s15-hover-write','s15-hover-read','s15-dust-open','s15-mass-baseline-open','s15-mass-open','s15-mass-formation-open','s15-mass-turn-open','s15-mass-dispel-open','s15-pad-open','s15-pose-open','s15-turn-wings-open','s15-turn-wings-pilot-open','s15-turn-spell-open','s15-turn-spell-pilot-open','s15-formation-open','s15-direct-open','s13-learn-absent-reload','s13-learn-added','s13-learn-pair-off-write','s13-learn-pair-on-write','s13-learn-pair-off-read','s13-learn-pair-on-read','s13-learn-upgrade','s14-fly-saved-open','s14-fly-delayed-open','s14-fly-ordinary-open','s13-air-practice','s13-fly-unrequested-open','s13-fly-play-open','s13-fly-landing-open','s13-fly-wrong-icon-open','s13-fly-controls-open','s13-fly-controls-pilot-open','s13-fly-pad-open','s13-fly-realtime-open','s13-fly-crossing','s13-fly-budget-open','s13-fly-budget-pilot-open','s13-spell-inventory','s13-learn-write','s13-learn-read','s13-learn-absent','s13-learn-absent-write','s13-learn-return','s13-spell-cast','s13-spell-survey','s12-practice','s12-late-write','s12-quick-write','s12-quick-read','s12-exit-write','s12-exit-read','s12-slots','s12-indoor-write','s12-indoor-read','s12-absent-write','s12-return-read','s12-open-write','s12-open-read','s12-ground-write','s12-ground-read','s12-party-write','s12-party-read','s01a-elevation','s01a-teardown','s01a-deadline','s01a-unload-interrupt','s00-make-fixture','s01b-controls','s02-survey','s02-reach','s02-movement','s02-open-survey','s02-reach-open','s02-movement-open','s02-encounter','s02-encounter-open','s03-source-survey','s03-source-play','s03-hover','s03-hover-open','s03-hover-unload','s04-ui-panel-open','s04-gamepad-probe','s04-gamepad-open','s05-source-diagnose','s05-source-stack','s05-toolbar-open','s05-aim-open','s05-transition-open','s06-pose-bodies-open','s06-takeoff-open','s06-aim-marker-open','s06-exact-budget-open','s06-aim-handover-open','s06-panel-hidden-open','s06-key-cost-open','r01-floor-pairs','r01-floor-guard','r01-carpet-track','r01-aisle-track','r01-walk-replay','r01-throne-crossing','r01-throne-survey','r01-world-practice','r01-watchtower','r01-crossing','r01-gallery-input','r01-other-rooms','r01-galleries','r01-arch-audit','r01-opening-survey','r01-room-baseline','r01-room-survey','r01-ceiling-survey','r01-ceiling-points','r01-mesh-points','r01-airborne-floor','s07-rules-open','s07-travel-open','s07-checks-open','s07-review-open','s07-pad-open','s07-budget-open','s07-budget-off-open','s07-pilot-open','s08-aim-steady-open','s08-diagonal-open','s08-combat-open','s08-combat-off-open','s09-destinations-open','s09-destinations-pilot-open','s09-pad-probe-open','s09-pad-flight-open','s09-pad-floor-open','s09-pad-pilot-open','s09-pad-edges-open','s09-pad-supersede-open','s09-pad-fee-open','s09-pad-preview-open','s09-destinations-preview-open','s09-destinations-reach-open','s09-destinations-corner-open','s09-destinations-loss-open','s10-floor-turn-open','s09-destinations-corner-pilot-open','s09-pad-step-open','s13-fly-descent-open','s13-fly-descent-turn-open','s13-air-write','s13-air-read','s13-air-retry-write','s13-air-absent-write','s13-air-return-read')][string] $Scenario = 's01a-elevation',
    [string] $Fixture = 'FLIGHT_FIXTURE_NO_MODS_SEED.master.zks',
    [int] $TimeoutMinutes = 25,
    [ValidateSet('Release', 'Debug')][string] $Configuration = 'Release',
    # Third-party mods to load beside Flight, copied read-only from the owner's installation into the copy's Mods (their
    # identity is recorded in the run summary; restoration empties the copy's Mods as for Flight's own files).
    [string] $WriterRunId = '',
    [ValidateSet('CallOfTheWild')][string[]] $WithMods = @(),
    # Only restore an interrupted run (no launch).
    [switch] $RecoverOnly,
    # With -RecoverOnly: re-prepare a missing loader-settings baseline from the copy before restoring (supervised).
    [switch] $ReestablishParamsBaseline,
    # With -RecoverOnly: after a supervisor has inspected a preserved owner difference, let recovery remove the journal
    # anyway (recorded; the owner's files are still never written and the leak verdict remains).
    [switch] $AcceptOwnerDifference
)

# One native scenario in the disposable, profile-isolated game copy, as an owned transaction:
#   neutral Kingmaker native-test reservation -> Flight lock (held open) -> contention (game processes; sibling lock
#   files when present) and interrupted runs checked under both ->
#   journal -> inventory of everything of the owner's a Kingmaker process could write (+ byte copies of small profile
#   files) -> stage the clean build's product and test-only harness into the COPY's Mods (verified against the receipt) ->
#   fresh fixture copy in a run-owned profile -> runtime identity measured -> contention rechecked -> launch the copy
#   directly -> only Flight's game process may exist while it runs -> restore (Mods, loader settings, exact owner
#   re-inventory) -> verdict -> release (lock, then the reservation once nothing is unresolved). The owner's installation, profile, Steam remote-storage mirrors and registry
#   settings are never written.
. (Join-Path $PSScriptRoot 'FlightLab.Common.ps1')
$lab = Get-LabPaths
$root = Get-RepositoryRoot

if ($RecoverOnly) {
    Write-Host (Invoke-Recovery $lab -ReestablishParamsBaseline:$ReestablishParamsBaseline -AcceptOwnerDifference:$AcceptOwnerDifference)
    return
}

[void] (Get-ScenarioDeadline (Get-Date).ToUniversalTime() $TimeoutMinutes)  # refuses an unusable timeout before anything
Assert-TransferPair $Scenario $WriterRunId $Fixture
Assert-FixtureName $Fixture  # a file name in the lab's fixtures folder, never a path
# The fixture tool makes the mod-free fixture: no third-party mod may be loaded for it.
if ($Scenario -eq 's00-make-fixture' -and $WithMods.Count -gt 0) { throw 'The fixture tool runs without third-party mods; -WithMods is refused for s00-make-fixture.' }
$runId = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssZ') + '-' + $Scenario
$held = Enter-RuntimeTransaction $lab "scenario $Scenario" -RunId $runId
$journal = $null
$process = $null
$exit = [ordered]@{ launched = $false; terminated = $false; exit_code = $null; contention = $null }
$summary = $null
$pendingVerdict = $null
$evidence = $null
try {
    try {
        if ((Get-OptionalValue $lab @('SelfTestOverrides')) -and $true) { throw 'Self-test overrides are active for this disposable lab; no game is launched from it.' }
        Assert-CopyIdentity $lab
        Assert-ParamsBaseline $lab  # restoration needs it: refuse before anything is declared staged
        $build = Get-Content -LiteralPath (Join-Path $root 'artifacts\qualification\build.json') -Raw | ConvertFrom-Json
        $git = Get-GitMetadata
        if ($build.commit -ne $git.Commit -or $git.Dirty) { throw "The build receipt ($($build.commit)) is not the clean current commit ($($git.Commit), dirty=$($git.Dirty)); rebuild." }
        $dll = Join-Path $root "artifacts\bin\$Configuration\KingmakerFlight\KingmakerFlight.dll"
        $harnessDll = Join-Path $root "artifacts\bin\$Configuration\RuntimeHarness\KingmakerFlightHarness.dll"
        $makingFixture = $Scenario -eq 's00-make-fixture'
        # The master is a file of the lab's own fixtures folder, physically (refused otherwise, before it is read).
        $fixturePath = if ($makingFixture) { $null } else { Resolve-FixtureMaster $lab $Fixture }
        $evidence = Join-Path $lab.Evidence $runId
        $profile = Join-Path $lab.Profiles $runId
        $backup = Join-Path $lab.Backups $runId
        New-RunDirectory $lab $evidence 'Run evidence'
        New-RunDirectory $lab $profile 'Run profile' @('Saved Games')
        New-RunDirectory $lab $backup 'Run backup'
        Assert-RunDirectory $lab $profile 'Run profile' @('Saved Games', 'Areas')
        $journal = [ordered]@{ runId = $runId; evidence = $evidence; profile = $profile; backup = $backup; phase = 'inventory'; launcherPid = $PID
            launcherStartUtc = (Get-Process -Id $PID).StartTime.ToUniversalTime().ToString('o'); startedUtc = (Get-Date).ToUniversalTime().ToString('o') }
        Write-JournalAtomic $lab $journal
        $summary = [ordered]@{ runId = $runId; scenario = $Scenario; commit = $git.Commit; dirty = $git.Dirty; build_commit = $build.commit
            dll_sha256 = $build.dll_sha256; dll_mvid = $build.dll_mvid; harness_sha256 = $build.harness_sha256
            fixture = $(if ($makingFixture) { $null } else { $Fixture }); fixture_sha256 = $(if ($makingFixture) { $null } else { Get-Sha256 $fixturePath }) }

        $trial = $Scenario -cin $script:SaveTrials
        $removed = $Scenario -cin $script:FlightAbsentTrials
        # The fast-start fixture's bytes are pinned for every trial and every Sprint 13 and 14 scenario (a file under the approved name is not enough).
        if (($trial -or $Scenario -clike 's13-*' -or $Scenario -clike 's14-*' -or $Scenario -clike 's15-*') -and $summary.fixture_sha256 -ne $script:SeedHash) { throw 'The fast-start fixture changed.' }
        if ($WriterRunId) { $transfer = Get-VerifiedTransfer $lab $Scenario $WriterRunId $build $WithMods }
        $before = Get-OwnerStateInventory $lab
        Write-JsonFile (Join-Path $evidence 'owner-inventory-before.json') $before
        # An unreadable owner observation makes the baseline inconclusive: refuse before anything is staged.
        $unreadable = @($before.Keys | Where-Object { @($before[$_] | Where-Object { $_.EndsWith('<unreadable>') }).Count -gt 0 })
        if ($unreadable.Count -gt 0) { throw "The owner baseline is inconclusive (unreadable: $($unreadable -join ', ')); nothing was staged." }
        # Byte copies of the owner's small profile files a Unity process could touch, so a leak is restorable.
        Get-ChildItem -LiteralPath $lab.OwnerData -File -Force | Where-Object { $_.Length -le 16MB -and $_.Extension -in @('.txt', '.json', '.log') } | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $backup }

        # Stage into the copy only.
        $journal.phase = 'staged'; Write-JournalAtomic $lab $journal
        Clear-CopyMods $lab
        [void] (Restore-CopyParams $lab)
        $mods = Join-Path $lab.GameCopy 'Mods'
        New-Item -ItemType Directory -Path (Join-Path $mods 'KingmakerFlightHarness') | Out-Null
        if (-not $removed) {
            New-Item -ItemType Directory -Path (Join-Path $mods 'KingmakerFlight') | Out-Null
            Copy-Item -LiteralPath $dll -Destination (Join-Path $mods 'KingmakerFlight')
            Copy-Item -LiteralPath (Join-Path $root 'Info.json') -Destination (Join-Path $mods 'KingmakerFlight')
            # Simulate a previous session's opt-in on the disposable copy only. The normal trials still start with no file.
            if ($Scenario -in 's14-fly-saved-open','s14-fly-delayed-open') {
                $settings = Join-Path $mods 'KingmakerFlight\Settings.xml'
                [IO.File]::WriteAllText($settings, '<FlightSettings><SpellFlight>true</SpellFlight></FlightSettings>')
            }
        }
        Copy-Item -LiteralPath $harnessDll -Destination (Join-Path $mods 'KingmakerFlightHarness')
        $manifest = if ($removed) { 'Info.absent.json' } else { 'Info.json' }
        $origin = Join-Path $root "tools\RuntimeHarness\$manifest"
        $stagedManifest = Join-Path $mods 'KingmakerFlightHarness\Info.json'
        Copy-Item -LiteralPath $origin -Destination $stagedManifest
        if ((Get-Sha256 $origin) -ne (Get-Sha256 $stagedManifest)) { throw 'Staged harness manifest changed.' }
        $summary.third_party_mods = @(foreach ($name in $WithMods) { Copy-ThirdPartyMod $lab $name })
        $saveName = if ($makingFixture) { $null } else { 'Manual_1_FLIGHT_FIXTURE.zks' }
        if ($trial) { Assert-SaveRoster @($summary.third_party_mods) $WithMods }
        elseif ($Scenario -like 's13-*' -or $Scenario -like 's14-*') { Assert-SpellRun $Scenario $Fixture @($summary.third_party_mods) $WithMods $summary.fixture_sha256 }
        if ($WriterRunId) {
            $saveName = 'Manual_1_FLIGHT_TRANSFER.zks'
            $summary.fixture_staged_sha256 = Copy-FixtureVerified $fixturePath (Join-Path $profile 'seed.zks') $summary.fixture_sha256
            $summary.writer = $WriterRunId
            $summary.saved = $transfer.observation
            $summary.other = $transfer.other
            $summary.third = $transfer.third
            $summary.unrelated = $transfer.unrelated
            $summary.producerStart = $transfer.process
            $summary.transfer_sha256 = Copy-FixtureVerified $transfer.path (Join-Path $profile "Saved Games\$saveName") $transfer.sha256
        }
        elseif (-not $makingFixture) {
            $summary.fixture_staged_sha256 = Copy-FixtureVerified $fixturePath (Join-Path $profile "Saved Games\$saveName") $summary.fixture_sha256
        }

        # Identity measured now, from the files this launch uses.
        $runtime = Measure-RuntimeIdentity $lab
        if ($removed) {
            if (Test-Path -LiteralPath (Join-Path $mods 'KingmakerFlight')) { throw 'Flight present on removal run.' }
            Assert-RunIdentity $runtime $build (Get-GameIdentityDefinition) @{
                harness_sha256 = (Join-Path $mods 'KingmakerFlightHarness\KingmakerFlightHarness.dll') }
            $summary.product_absent = $true
        }
        else { Assert-RunIdentity $runtime $build (Get-GameIdentityDefinition) @{
            dll_sha256 = (Join-Path $mods 'KingmakerFlight\KingmakerFlight.dll')
            harness_sha256 = (Join-Path $mods 'KingmakerFlightHarness\KingmakerFlightHarness.dll')
            info_json_sha256 = (Join-Path $mods 'KingmakerFlight\Info.json') } }
        $summary.runtime_identity = $runtime

        # Unity's own startup profile must physically be the test company's, then contention again immediately before
        # launch (a sibling may have started since entry).
        $summary.unity_test_profile = Assert-TestProfileDestination $lab
        Assert-NoContention $lab 0 'immediately before launch' $held.Reservation
        $launchUtc = (Get-Date).ToUniversalTime()
        $requestPath = Join-Path $evidence 'request.json'
        Write-JsonFile $requestPath ([ordered]@{ runId = $runId; scenario = $Scenario; evidenceDir = $evidence; profileDir = $profile; save = $saveName
            writer = $WriterRunId; inputSha256 = $(if ($WriterRunId) { $summary.transfer_sha256 } else { $summary.fixture_staged_sha256 })
            withMods = @($WithMods); stagedMods = @($summary.third_party_mods | ForEach-Object { [ordered]@{ id = $_.id; version = $_.version; assembly = $_.assembly; assemblySha256 = $_.assembly_sha256 } }); timeoutSeconds = $TimeoutMinutes * 60; scenarioDeadlineUtc = (Get-ScenarioDeadline $launchUtc $TimeoutMinutes).ToString('o'); exitAfterCompletion = $true; recordEveryFrames = 2 })

        $journal.phase = 'running'; Write-JournalAtomic $lab $journal
        $exe = Join-Path $lab.GameCopy 'Kingmaker.exe'
        $process = Start-Process -FilePath $exe -WorkingDirectory $lab.GameCopy -PassThru -ArgumentList (Get-GameLaunchArguments $evidence $requestPath)
        $exit.launched = $true
        $summary.pid = $process.Id
        $journal.pid = $process.Id
        $journal.gameStartUtc = $(try { $process.StartTime.ToUniversalTime().ToString('o') } catch { $null })
        Write-JournalAtomic $lab $journal
        Write-Host "Launched game copy pid $($process.Id); run $runId"
        $resultPath = Join-Path $evidence 'runtime-result.json'
        $deadline = $launchUtc.AddMinutes($TimeoutMinutes)
        while ((Get-Date).ToUniversalTime() -lt $deadline -and -not $process.HasExited -and -not (Test-Path -LiteralPath $resultPath)) {
            # Only Flight's own game process may exist while it runs; anything else is contention and ends the run.
            $conflicts = Get-Contention $lab $process.Id $held.Reservation
            if ($conflicts.Count -gt 0) { $exit.contention = $conflicts -join '; '; break }
            Start-Sleep -Seconds 2
        }
        if (Test-Path -LiteralPath $resultPath) { Wait-GameExit $lab $process $held.Reservation $exit 60 }
    }
    finally {
        if ($process -and -not $process.HasExited) {
            $exit.terminated = $true
            $process.CloseMainWindow() | Out-Null
            if (-not $process.WaitForExit(20000)) { $process.Kill(); [void] $process.WaitForExit(20000) }
        }
        if ($process -and $process.HasExited) { $exit.exit_code = $process.ExitCode }
        if ($journal -and $journal.phase -ne 'inventory') {
            $journal.phase = 'restoring'; Write-JournalAtomic $lab $journal
            # Optional log collection never blocks restoration.
            try {
                foreach ($log in @(@{ from = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Log.txt'; to = 'umm-log.txt' }, @{ from = Join-Path $lab.TestData 'output_log.txt'; to = 'test-profile-output-log.txt' })) {
                    if (Test-Path -LiteralPath $log.from) { Copy-Item -LiteralPath $log.from -Destination (Join-Path $evidence $log.to) -Force }
                }
            }
            catch { Write-Warning "Log collection failed: $($_.Exception.Message)" }
            $restoration = Complete-Restoration $lab $journal -Reservation $held.Reservation
            $result = $null
            try {
                $resultFile = Join-Path $evidence 'runtime-result.json'
                if (Test-Path -LiteralPath $resultFile) { $result = Get-Content -LiteralPath $resultFile -Raw | ConvertFrom-Json }
            }
            catch { Write-Warning "The runtime result could not be read: $($_.Exception.Message)" }
            $verdict = Get-RunVerdict $Scenario $result ([pscustomobject]$exit) ([pscustomobject]$restoration) $build.dll_sha256 @{ TestData = $lab.TestData; Evidence = $evidence; Profile = [string] $journal.profile } -StagedMods @($summary.third_party_mods)
            if ($trial) {
                try {
                    Assert-SaveResult $lab $summary $result $profile $saveName $WriterRunId
                }
                catch {
                    $verdict.problems = @($verdict.problems) + @("save trial: $($_.Exception.Message)")
                    $verdict.passed = $false
                }
            }
            $summary.exit = $exit
            $summary.restoration = $restoration
            # Durable record before release: never a final pass. The final verdict is published only after this
            # transaction has confirmed its own release (below).
            $pendingVerdict = $verdict
            $summary.outcome = 'pending_release'
            $summary.verdict = [ordered]@{ passed = $false; problems = @($verdict.problems) + @('release not yet confirmed'); status = $verdict.status; window_input = $verdict.window_input; pending_release = $true }
            $summary.result = $verdict.status
            $summary.window_input = $verdict.window_input
            $summary.profile_saves_after = @(Get-ChildItem -LiteralPath (Join-Path $journal.profile 'Saved Games') -File | ForEach-Object { [string] $_.Name })
            $summary.finishedUtc = (Get-Date).ToUniversalTime().ToString('o')
            Write-JsonFile (Join-Path $evidence 'run-summary.json') $summary
            if ($restoration.leak) { Write-Warning "Owner state differed during this run (leak; the changed owner bytes were preserved, not overwritten; snapshot: $($restoration.owner_snapshot)); the journal stays for supervised -RecoverOnly: $($restoration.initial_differences -join '; ')" }
            elseif ($restoration.owner_matches_baseline -and $restoration.copy_mods_empty -and $restoration.copy_params_restored) { Remove-Journal $lab }
            else { Write-Warning "Restoration NOT confirmed; the journal stays for -RecoverOnly. Differences: $($restoration.remaining_differences -join '; ')" }
        }
        elseif ($journal) {
            # Nothing was staged or launched. R29, the owner's choice (b), 2026-12-26: the launcher writes the same "never
            # staged" receipt the recovery shortcut writes, after the same checks (this lab's copy shows nothing staged, no
            # launch is recorded, owner state equals its baseline where one was recorded), so the preflight can require a
            # summary or a receipt for every run folder. Without those checks the journal stays for supervised -RecoverOnly.
            # Inside the launcher's cleanup: a failed check leaves the journal (the run's own error is the one reported).
            try {
            Assert-GameCopy $lab
            $baselineFile = Join-Path $evidence 'owner-inventory-before.json'
            $baselineRecorded = [bool] ($evidence -and (Test-Path -LiteralPath $baselineFile))
            $ownerUnchanged = if ($baselineRecorded) { (Compare-Inventory (ConvertTo-Inventory (Get-Content -LiteralPath $baselineFile -Raw | ConvertFrom-Json)) (Get-OwnerStateInventory $lab)).Count -eq 0 } else { $null }
            $launched = Test-LaunchRecorded $journal
            if ((Test-CopyUnstaged $lab) -and -not $launched -and (-not $baselineRecorded -or $ownerUnchanged)) {
                $receiptRecord = [ordered]@{ runId = [string] $journal.runId; phase = 'inventory'; journal_source = 'launcher'; copy_verified_unstaged = $true; launch_recorded = $false
                    baseline_recorded = $baselineRecorded; owner_unchanged = $ownerUnchanged
                    owner_comparison = $(if ($baselineRecorded) { 'measured: owner state equals the recorded baseline' } else { 'unmeasured: no owner baseline was recorded before the launcher stopped' })
                    recordedUtc = (Get-Date).ToUniversalTime().ToString('o') }
                [void] (Write-RecoveryReceiptOnce $lab.State (Join-Path $lab.State ('recovered-' + [string] $journal.runId + '.json')) $receiptRecord @('runId', 'phase', 'copy_verified_unstaged', 'launch_recorded', 'baseline_recorded', 'owner_unchanged'))
                Remove-Journal $lab
            }
            else { Write-Warning "Run $($journal.runId) stopped before staging, but the copy, a launch record or the owner state contradicts that; the journal stays for supervised -RecoverOnly." }
            }
            catch { Write-Warning "Run $($journal.runId) stopped before staging; its never-staged receipt was not written ($($_.Exception.Message)); the journal stays for supervised -RecoverOnly." }
        }
    }
}
finally {
    # Whether this transaction released everything it owned is part of its record (a retained reservation marks an
    # unresolved run; a failed release is reported and fails the gate).
    $releaseError = $null
    $released = $null
    try { $released = Exit-RuntimeLock $lab $held } catch { $releaseError = $_.Exception.Message }
    if ($summary -and $evidence -and (Test-Path -LiteralPath (Join-Path $evidence 'run-summary.json'))) {
        # Decided at release time by this transaction itself (a successor's lock or reservation is never counted).
        $summary.release = [ordered]@{
            flight_lock_released = [bool] ($released -and $released.flight_lock_released)
            reservation = $(if ($releaseError) { "release failed: $releaseError" } elseif ($released) { $released.reservation } else { 'unknown' })
        }
        if ($pendingVerdict) { $summary.verdict = Add-ReleaseToVerdict ([pscustomobject] $pendingVerdict) ([pscustomobject] $summary.release) }
        $summary.outcome = 'final'
        Write-JsonFile (Join-Path $evidence 'run-summary.json') $summary
    }
    if ($releaseError) { throw "Release after the run failed: $releaseError" }
}

# Recording: assemble the transition frames into short videos when ffmpeg is available.
$ffmpeg = Get-Command ffmpeg -ErrorAction SilentlyContinue
if ($ffmpeg) {
    foreach ($segment in @('takeoff', 'landing')) {
        $frames = @(Get-ChildItem -LiteralPath (Join-Path $evidence 'frames') -Filter "${segment}_*.png" -ErrorAction SilentlyContinue | Sort-Object Name)
        if ($frames.Count -lt 2) { continue }
        $list = Join-Path $evidence "frames\$segment.txt"
        Set-Content -LiteralPath $list -Encoding ASCII -Value ($frames | ForEach-Object { "file '$($_.FullName.Replace('\', '/'))'`nduration 0.05" })
        & $ffmpeg.Source -hide_banner -loglevel error -y -f concat -safe 0 -i $list -vf 'scale=1280:-2,format=yuv420p' -c:v libx264 (Join-Path $evidence "$segment.mp4") 2>&1 | Out-Null
    }
}
Get-Content -LiteralPath (Join-Path $evidence 'run-summary.json') -Raw
# The command's own result follows the transaction verdict (the raw harness outcome stays in the summary's 'result').
$final = Get-Content -LiteralPath (Join-Path $evidence 'run-summary.json') -Raw | ConvertFrom-Json
if (-not $final.verdict.passed -or $final.restoration.leak -or $final.outcome -ne 'final') { exit 1 }
