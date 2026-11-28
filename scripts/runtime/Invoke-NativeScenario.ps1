[CmdletBinding()]
param(
    [ValidateSet('s01a-elevation')][string] $Scenario = 's01a-elevation',
    [string] $Fixture = 'FLIGHT_FIXTURE_NO_MODS_SEED.master.zks',
    [int] $TimeoutMinutes = 25,
    [ValidateSet('Release', 'Debug')][string] $Configuration = 'Release',
    # Only restore an interrupted run (no launch).
    [switch] $RecoverOnly
)

# One native scenario in the disposable, profile-isolated game copy, as an owned transaction:
#   preflight (no sibling-lab lock, no Kingmaker process, no interrupted Flight run) -> Flight lock + journal ->
#   inventory of everything of the owner's a Kingmaker process could write -> stage the built product and the test-only
#   harness into the COPY's Mods -> fresh fixture copy in a run-owned profile -> launch the copy directly -> collect
#   evidence -> remove the staged mods -> re-inventory: the owner's state must be byte-for-byte unchanged -> release.
# The owner's installation, profile, Steam remote-storage mirror and registry settings are never written.
. (Join-Path $PSScriptRoot 'FlightLab.Common.ps1')
$lab = Get-LabPaths
$root = Get-RepositoryRoot

function Restore-Copy {
    Clear-CopyMods $lab
    $params = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml'
    if (Test-Path -LiteralPath $params) {
        [xml] $xml = Get-Content -LiteralPath $params -Raw
        $mods = $xml.Param.SelectSingleNode('ModParams')
        if ($mods) { $mods.RemoveAll(); $xml.Save($params) }
    }
}

function Complete-Restoration($journal, [string] $evidence) {
    $wait = (Get-Date).AddSeconds(30)
    while ((Get-KingmakerProcesses) -and (Get-Date) -lt $wait) { Start-Sleep -Milliseconds 500 }
    if (Get-KingmakerProcesses) { throw 'A Kingmaker process is still running; restoration waits for it to exit.' }
    Restore-Copy
    $after = Get-OwnerStateInventory $lab
    $before = Get-Content -LiteralPath (Join-Path $evidence 'owner-inventory-before.json') -Raw | ConvertFrom-Json
    $beforeTable = [ordered]@{}
    foreach ($p in $before.PSObject.Properties) { $beforeTable[$p.Name] = @($p.Value) }
    $changes = Compare-Inventory $beforeTable $after
    $restoredFromBackup = @()
    if ($changes.Count -gt 0 -and $journal.backup -and (Test-Path -LiteralPath $journal.backup)) {
        # Put back any changed owner file that has a byte copy, with its original timestamp, then measure again.
        foreach ($copy in @(Get-ChildItem -LiteralPath $journal.backup -File)) {
            $target = Join-Path $lab.OwnerData $copy.Name
            if (-not (Test-Path -LiteralPath $target) -or (Get-Sha256 $target) -ne (Get-Sha256 $copy.FullName)) {
                Copy-Item -LiteralPath $copy.FullName -Destination $target -Force
                (Get-Item -LiteralPath $target).LastWriteTimeUtc = $copy.LastWriteTimeUtc
                $restoredFromBackup += $copy.Name
            }
        }
        if ($restoredFromBackup.Count -gt 0) {
            $after = Get-OwnerStateInventory $lab
            $changes = Compare-Inventory $beforeTable $after
        }
    }
    Write-JsonFile (Join-Path $evidence 'owner-inventory-after.json') $after
    $staged = @(Get-ChildItem -LiteralPath (Join-Path $lab.GameCopy 'Mods') -Force)
    return [ordered]@{
        owner_digest_before = Get-InventoryDigest $beforeTable
        owner_digest_after = Get-InventoryDigest $after
        owner_changes = @($changes)
        restored_from_backup = @($restoredFromBackup)
        owner_unchanged_without_intervention = ($restoredFromBackup.Count -eq 0 -and $changes.Count -eq 0)
        owner_unchanged = ($changes.Count -eq 0)
        copy_mods_empty = ($staged.Count -eq 0)
        restored = ($changes.Count -eq 0 -and $staged.Count -eq 0)
    }
}

if ($RecoverOnly) {
    if (-not (Test-Path -LiteralPath $lab.Journal)) { Write-Host 'No interrupted run.'; Exit-RuntimeLock $lab; return }
    $journal = Get-Content -LiteralPath $lab.Journal -Raw | ConvertFrom-Json
    if ($journal.phase -eq 'inventory') {
        # Interrupted before anything was staged or launched: nothing of the owner's or the copy's was changed.
        if (Get-KingmakerProcesses) { throw 'A Kingmaker process is running; recovery waits for it to exit.' }
        if (@(Get-ChildItem -LiteralPath (Join-Path $lab.GameCopy 'Mods') -Force).Count -ne 0) { throw 'The copy has staged mods although the run never staged; inspect before recovering.' }
        Remove-Item -LiteralPath $lab.Journal -Force
        Exit-RuntimeLock $lab
        Write-Host "Recovered run $($journal.runId) (interrupted before staging; nothing to restore)."
        return
    }
    $restoration = Complete-Restoration $journal $journal.evidence
    Write-JsonFile (Join-Path $journal.evidence 'restoration-recovered.json') $restoration
    if (-not $restoration.restored) { throw "Recovery could not confirm restoration: $($restoration.owner_changes -join '; ')" }
    Remove-Item -LiteralPath $lab.Journal -Force
    Exit-RuntimeLock $lab
    Write-Host "Recovered run $($journal.runId); owner state unchanged."
    return
}

Assert-CopyIdentity $lab
Assert-RuntimePreflight $lab
$build = Get-Content -LiteralPath (Join-Path $root 'artifacts\qualification\build.json') -Raw | ConvertFrom-Json
$dll = Join-Path $root "artifacts\bin\$Configuration\KingmakerFlight\KingmakerFlight.dll"
$harnessDll = Join-Path $root "artifacts\bin\$Configuration\RuntimeHarness\KingmakerFlightHarness.dll"
if ((Get-Sha256 $dll) -ne $build.dll_sha256) { throw 'The product DLL differs from the build receipt; rebuild with scripts\Build.ps1.' }
$git = Get-GitMetadata
$fixturePath = Join-Path $lab.Fixtures $Fixture
Assert-FileExists $fixturePath 'Fixture master'
$runId = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssZ') + '-' + $Scenario
$evidence = Join-Path $lab.Evidence $runId
$profile = Join-Path $lab.Profiles $runId
New-Item -ItemType Directory -Force -Path $evidence, (Join-Path $profile 'Saved Games') | Out-Null

Enter-RuntimeLock $lab $runId
$journal = [ordered]@{ runId = $runId; evidence = $evidence; profile = $profile; phase = 'inventory'; startedUtc = (Get-Date).ToUniversalTime().ToString('o') }
Write-JsonFile $lab.Journal $journal
$process = $null
$summary = [ordered]@{ runId = $runId; scenario = $Scenario; commit = $git.Commit; dirty = $git.Dirty; build_commit = $build.commit
    dll_sha256 = $build.dll_sha256; dll_mvid = $build.dll_mvid; harness_sha256 = Get-Sha256 $harnessDll
    fixture = $Fixture; fixture_sha256 = Get-Sha256 $fixturePath
    game_copy_identity = (Get-Content -LiteralPath (Join-Path $lab.State 'game-copy-identity.json') -Raw | ConvertFrom-Json) }
try {
    $before = Get-OwnerStateInventory $lab
    Write-JsonFile (Join-Path $evidence 'owner-inventory-before.json') $before
    # Byte copies of the owner's small profile files a Unity process could touch, so a leak is restorable.
    $backup = Join-Path $lab.Root "runtime-backups\$runId"
    New-Item -ItemType Directory -Force -Path $backup | Out-Null
    Get-ChildItem -LiteralPath $lab.OwnerData -File -Force | Where-Object { $_.Length -le 16MB -and $_.Extension -in @('.txt', '.json', '.log') } | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $backup }
    $journal.backup = $backup; Write-JsonFile $lab.Journal $journal
    $summary.test_profile_before = @(Get-TreeManifest $lab.TestData).Count

    # Stage into the copy only.
    $journal.phase = 'staged'; Write-JsonFile $lab.Journal $journal
    Restore-Copy
    $mods = Join-Path $lab.GameCopy 'Mods'
    New-Item -ItemType Directory -Force -Path (Join-Path $mods 'KingmakerFlight'), (Join-Path $mods 'KingmakerFlightHarness') | Out-Null
    Copy-Item -LiteralPath $dll -Destination (Join-Path $mods 'KingmakerFlight')
    Copy-Item -LiteralPath (Join-Path $root 'Info.json') -Destination (Join-Path $mods 'KingmakerFlight')
    Copy-Item -LiteralPath $harnessDll -Destination (Join-Path $mods 'KingmakerFlightHarness')
    Copy-Item -LiteralPath (Join-Path $root 'tools\RuntimeHarness\Info.json') -Destination (Join-Path $mods 'KingmakerFlightHarness')
    $saveName = 'Manual_1_FLIGHT_FIXTURE.zks'
    Copy-Item -LiteralPath $fixturePath -Destination (Join-Path $profile "Saved Games\$saveName")
    Set-ItemProperty -LiteralPath (Join-Path $profile "Saved Games\$saveName") -Name IsReadOnly -Value $false

    $requestPath = Join-Path $evidence 'request.json'
    Write-JsonFile $requestPath ([ordered]@{ runId = $runId; scenario = $Scenario; evidenceDir = $evidence; profileDir = $profile; save = $saveName; timeoutSeconds = $TimeoutMinutes * 60; exitAfterCompletion = $true; recordEveryFrames = 2 })

    $journal.phase = 'running'; Write-JsonFile $lab.Journal $journal
    $exe = Join-Path $lab.GameCopy 'Kingmaker.exe'
    $process = Start-Process -FilePath $exe -WorkingDirectory $lab.GameCopy -PassThru -ArgumentList @('-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900', '-logFile', ('"' + (Join-Path $evidence 'player.log') + '"'), "-kmfRequest=$requestPath")
    $journal.pid = $process.Id; Write-JsonFile $lab.Journal $journal
    Write-Host "Launched game copy pid $($process.Id); run $runId"
    $resultPath = Join-Path $evidence 'runtime-result.json'
    $deadline = (Get-Date).AddMinutes($TimeoutMinutes)
    while ((Get-Date) -lt $deadline -and -not $process.HasExited -and -not (Test-Path -LiteralPath $resultPath)) { Start-Sleep -Seconds 2 }
    if (Test-Path -LiteralPath $resultPath) { [void] $process.WaitForExit(60000) }
}
finally {
    if ($process -and -not $process.HasExited) {
        $process.CloseMainWindow() | Out-Null
        if (-not $process.WaitForExit(20000)) { $process.Kill(); [void] $process.WaitForExit(20000) }
    }
    $journal.phase = 'restoring'; Write-JsonFile $lab.Journal $journal
    foreach ($log in @(@{ from = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Log.txt'; to = 'umm-log.txt' }, @{ from = Join-Path $lab.TestData 'output_log.txt'; to = 'test-profile-output-log.txt' })) {
        if (Test-Path -LiteralPath $log.from) { Copy-Item -LiteralPath $log.from -Destination (Join-Path $evidence $log.to) -Force }
    }
    $restoration = Complete-Restoration $journal $evidence
    $summary.restoration = $restoration
    $summary.test_profile_after = @(Get-TreeManifest $lab.TestData).Count
    $summary.profile_saves_after = @(Get-ChildItem -LiteralPath (Join-Path $profile 'Saved Games') -File | ForEach-Object { $_.Name })
    $resultFile = Join-Path $evidence 'runtime-result.json'
    $summary.result = if (Test-Path -LiteralPath $resultFile) { (Get-Content -LiteralPath $resultFile -Raw | ConvertFrom-Json).status } else { 'no-result' }
    $summary.real_input = if (Test-Path -LiteralPath $resultFile) { [string] (Get-Content -LiteralPath $resultFile -Raw | ConvertFrom-Json).realInput.status } else { 'not_run' }
    $summary.exit_code = if ($process -and $process.HasExited) { $process.ExitCode } else { $null }
    $summary.finishedUtc = (Get-Date).ToUniversalTime().ToString('o')
    Write-JsonFile (Join-Path $evidence 'run-summary.json') $summary
    if ($restoration.restored) {
        Remove-Item -LiteralPath $lab.Journal -Force
        Exit-RuntimeLock $lab
    }
    else { Write-Warning "Restoration NOT confirmed; lock and journal kept. Changes: $($restoration.owner_changes -join '; ')" }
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
