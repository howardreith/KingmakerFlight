[CmdletBinding()]
param(
    [ValidateSet('s01a-elevation', 's01a-teardown')][string] $Scenario = 's01a-elevation',
    [string] $Fixture = 'FLIGHT_FIXTURE_NO_MODS_SEED.master.zks',
    [int] $TimeoutMinutes = 25,
    [ValidateSet('Release', 'Debug')][string] $Configuration = 'Release',
    # Only restore an interrupted run (no launch).
    [switch] $RecoverOnly
)

# One native scenario in the disposable, profile-isolated game copy, as an owned transaction:
#   Flight lock (held open) -> sibling-lab locks, game processes and interrupted runs checked under it -> journal ->
#   inventory of everything of the owner's a Kingmaker process could write (+ byte copies of small profile files) ->
#   stage the clean build's product and test-only harness into the COPY's Mods (verified against the build receipt) ->
#   fresh fixture copy in a run-owned profile -> runtime identity measured -> launch the copy directly -> collect
#   evidence -> remove the staged mods -> exact re-inventory -> verdict -> release.
# The owner's installation, profile, Steam remote-storage mirror and registry settings are never written.
. (Join-Path $PSScriptRoot 'FlightLab.Common.ps1')
$lab = Get-LabPaths
$root = Get-RepositoryRoot

if ($RecoverOnly) {
    Write-Host (Invoke-Recovery $lab)
    return
}

$held = Enter-RuntimeTransaction $lab "scenario $Scenario"
$journal = $null
$process = $null
$exit = [ordered]@{ launched = $false; terminated = $false; exit_code = $null }
$summary = $null
try {
    Assert-CopyIdentity $lab
    $build = Get-Content -LiteralPath (Join-Path $root 'artifacts\qualification\build.json') -Raw | ConvertFrom-Json
    $git = Get-GitMetadata
    if ($build.commit -ne $git.Commit -or $git.Dirty) { throw "The build receipt ($($build.commit)) is not the clean current commit ($($git.Commit), dirty=$($git.Dirty)); rebuild." }
    $dll = Join-Path $root "artifacts\bin\$Configuration\KingmakerFlight\KingmakerFlight.dll"
    $harnessDll = Join-Path $root "artifacts\bin\$Configuration\RuntimeHarness\KingmakerFlightHarness.dll"
    $fixturePath = Join-Path $lab.Fixtures $Fixture
    Assert-FileExists $fixturePath 'Fixture master'
    $runId = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssZ') + '-' + $Scenario
    $evidence = Join-Path $lab.Evidence $runId
    $profile = Join-Path $lab.Profiles $runId
    $backup = Join-Path $lab.Backups $runId
    foreach ($directory in @($evidence, $profile, $backup)) { Assert-RunDirectory $lab $directory 'Run directory' }
    New-Item -ItemType Directory -Force -Path $evidence, (Join-Path $profile 'Saved Games'), $backup | Out-Null
    $journal = [ordered]@{ runId = $runId; evidence = $evidence; profile = $profile; backup = $backup; phase = 'inventory'; launcherPid = $PID; startedUtc = (Get-Date).ToUniversalTime().ToString('o') }
    Write-JournalAtomic $lab $journal
    $summary = [ordered]@{ runId = $runId; scenario = $Scenario; commit = $git.Commit; dirty = $git.Dirty; build_commit = $build.commit
        dll_sha256 = $build.dll_sha256; dll_mvid = $build.dll_mvid; harness_sha256 = $build.harness_sha256
        fixture = $Fixture; fixture_sha256 = Get-Sha256 $fixturePath }

    $before = Get-OwnerStateInventory $lab
    Write-JsonFile (Join-Path $evidence 'owner-inventory-before.json') $before
    # Byte copies of the owner's small profile files a Unity process could touch, so a leak is restorable.
    Get-ChildItem -LiteralPath $lab.OwnerData -File -Force | Where-Object { $_.Length -le 16MB -and $_.Extension -in @('.txt', '.json', '.log') } | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $backup }

    # Stage into the copy only.
    $journal.phase = 'staged'; Write-JournalAtomic $lab $journal
    Clear-CopyMods $lab
    $mods = Join-Path $lab.GameCopy 'Mods'
    New-Item -ItemType Directory -Force -Path (Join-Path $mods 'KingmakerFlight'), (Join-Path $mods 'KingmakerFlightHarness') | Out-Null
    Copy-Item -LiteralPath $dll -Destination (Join-Path $mods 'KingmakerFlight')
    Copy-Item -LiteralPath (Join-Path $root 'Info.json') -Destination (Join-Path $mods 'KingmakerFlight')
    Copy-Item -LiteralPath $harnessDll -Destination (Join-Path $mods 'KingmakerFlightHarness')
    Copy-Item -LiteralPath (Join-Path $root 'tools\RuntimeHarness\Info.json') -Destination (Join-Path $mods 'KingmakerFlightHarness')
    $params = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml'
    if (Test-Path -LiteralPath $params) {
        [xml] $xml = Get-Content -LiteralPath $params -Raw
        $modParams = $xml.Param.SelectSingleNode('ModParams')
        if ($modParams) { $modParams.RemoveAll(); $xml.Save($params) }
    }
    $saveName = 'Manual_1_FLIGHT_FIXTURE.zks'
    Copy-Item -LiteralPath $fixturePath -Destination (Join-Path $profile "Saved Games\$saveName")
    Set-ItemProperty -LiteralPath (Join-Path $profile "Saved Games\$saveName") -Name IsReadOnly -Value $false

    # Identity measured now, from the files this launch uses.
    $runtime = Measure-RuntimeIdentity $lab
    Assert-RunIdentity $runtime $build (Get-GameIdentityDefinition) @{
        dll_sha256 = (Join-Path $mods 'KingmakerFlight\KingmakerFlight.dll')
        harness_sha256 = (Join-Path $mods 'KingmakerFlightHarness\KingmakerFlightHarness.dll')
        info_json_sha256 = (Join-Path $mods 'KingmakerFlight\Info.json') }
    $summary.runtime_identity = $runtime

    $requestPath = Join-Path $evidence 'request.json'
    Write-JsonFile $requestPath ([ordered]@{ runId = $runId; scenario = $Scenario; evidenceDir = $evidence; profileDir = $profile; save = $saveName; timeoutSeconds = $TimeoutMinutes * 60; exitAfterCompletion = $true; recordEveryFrames = 2 })

    $journal.phase = 'running'; Write-JournalAtomic $lab $journal
    $exe = Join-Path $lab.GameCopy 'Kingmaker.exe'
    $process = Start-Process -FilePath $exe -WorkingDirectory $lab.GameCopy -PassThru -ArgumentList @('-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900', '-logFile', ('"' + (Join-Path $evidence 'player.log') + '"'), "-kmfRequest=$requestPath")
    $exit.launched = $true
    $journal.pid = $process.Id; Write-JournalAtomic $lab $journal
    Write-Host "Launched game copy pid $($process.Id); run $runId"
    $resultPath = Join-Path $evidence 'runtime-result.json'
    $deadline = (Get-Date).AddMinutes($TimeoutMinutes)
    while ((Get-Date) -lt $deadline -and -not $process.HasExited -and -not (Test-Path -LiteralPath $resultPath)) { Start-Sleep -Seconds 2 }
    if (Test-Path -LiteralPath $resultPath) { [void] $process.WaitForExit(60000) }
}
finally {
    if ($process -and -not $process.HasExited) {
        $exit.terminated = $true
        $process.CloseMainWindow() | Out-Null
        if (-not $process.WaitForExit(20000)) { $process.Kill(); [void] $process.WaitForExit(20000) }
    }
    if ($process -and $process.HasExited) { $exit.exit_code = $process.ExitCode }
    if ($journal -and $journal.phase -ne 'inventory') {
        # Cleanup never depends on the result file: restore first, then judge.
        $journal.phase = 'restoring'; Write-JournalAtomic $lab $journal
        foreach ($log in @(@{ from = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Log.txt'; to = 'umm-log.txt' }, @{ from = Join-Path $lab.TestData 'output_log.txt'; to = 'test-profile-output-log.txt' })) {
            if (Test-Path -LiteralPath $log.from) { Copy-Item -LiteralPath $log.from -Destination (Join-Path $journal.evidence $log.to) -Force }
        }
        $restoration = Complete-Restoration $lab $journal.evidence $journal.backup
        $resultFile = Join-Path $journal.evidence 'runtime-result.json'
        $result = if (Test-Path -LiteralPath $resultFile) { Get-Content -LiteralPath $resultFile -Raw | ConvertFrom-Json } else { $null }
        $verdict = Get-RunVerdict $Scenario $result ([pscustomobject]$exit) ([pscustomobject]$restoration)
        $summary.exit = $exit
        $summary.restoration = $restoration
        $summary.verdict = $verdict
        $summary.result = $verdict.status
        $summary.real_input = $verdict.real_input
        $summary.profile_saves_after = @(Get-ChildItem -LiteralPath (Join-Path $journal.profile 'Saved Games') -File | ForEach-Object { [string] $_.Name })
        $summary.finishedUtc = (Get-Date).ToUniversalTime().ToString('o')
        Write-JsonFile (Join-Path $journal.evidence 'run-summary.json') $summary
        if ($restoration.owner_restored -and $restoration.copy_mods_empty) { Remove-Item -LiteralPath $lab.Journal -Force }
        else { Write-Warning "Restoration NOT confirmed; the journal stays for -RecoverOnly. Differences: $($restoration.remaining_differences -join '; ')" }
    }
    elseif ($journal) {
        Remove-Item -LiteralPath $lab.Journal -Force  # nothing was staged or launched
    }
    Exit-RuntimeLock $lab $held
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
