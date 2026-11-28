[CmdletBinding()]
param()

# Self-tests of the native-run transaction rules (scripts/runtime/FlightLab.Common.ps1) against disposable stand-ins:
# a temporary lab, owner profile, owner installation, Steam remote mirror, sibling-lab lock and HKCU registry key. Never
# touches the real lab, game copy, owner state or registry settings. Emits PASS/FAIL lines and a RESULT line.
. (Join-Path $PSScriptRoot '..\..\scripts\runtime\FlightLab.Common.ps1')
$ErrorActionPreference = 'Stop'

$root = Join-Path ([IO.Path]::GetTempPath()) ('kmf-selftest-' + [guid]::NewGuid().ToString('N'))
$registryName = 'KMFlightSelfTest\' + [guid]::NewGuid().ToString('N')
$results = New-Object System.Collections.Generic.List[string]

function New-FakeLab {
    $lab = [pscustomobject]@{
        Root = Join-Path $root 'lab'
        GameCopy = Join-Path $root 'lab\game-copy\PathfinderKingmaker'
        State = Join-Path $root 'lab\runtime-state'
        Lock = Join-Path $root 'lab\runtime-state\flight-runtime.lock'
        Journal = Join-Path $root 'lab\runtime-state\active-run.json'
        Evidence = Join-Path $root 'lab\evidence\native'
        Profiles = Join-Path $root 'lab\runtime-profiles'
        Backups = Join-Path $root 'lab\runtime-backups'
        Fixtures = Join-Path $root 'lab\fixtures'
        OwnerInstall = Join-Path $root 'owner\install\Pathfinder Kingmaker'
        OwnerData = Join-Path $root 'owner\LocalLow\Owlcat Games\Pathfinder Kingmaker'
        OwnerRegistry = 'HKCU\Software\' + $registryName
        TestData = Join-Path $root 'owner\LocalLow\KMFlightTest\Pathfinder Kingmaker'
        SteamRemotes = @(Join-Path $root 'owner\steam\640820\remote')
        ForeignLocks = @(Join-Path $root 'sibling\runtime-state\active-transaction.lock')
        ProcessName = 'KmfSelfTestNoSuchProcess'
    }
    foreach ($directory in @($lab.State, $lab.Evidence, $lab.Profiles, $lab.Backups, (Join-Path $lab.GameCopy 'Kingmaker_Data\Managed'), (Join-Path $lab.GameCopy 'Mods'),
            (Join-Path $lab.OwnerInstall 'Mods\OwnerMod'), (Join-Path $lab.OwnerInstall 'Kingmaker_Data\Managed\UnityModManager'), (Join-Path $lab.OwnerData 'Saved Games'), $lab.SteamRemotes[0], (Join-Path $root 'sibling\runtime-state'))) {
        New-Item -ItemType Directory -Force -Path $directory | Out-Null
    }
    Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker.exe') -Value 'copy exe'
    Set-Content -LiteralPath (Join-Path $lab.OwnerInstall 'Kingmaker.exe') -Value 'owner exe'
    Set-Content -LiteralPath (Join-Path $lab.OwnerInstall 'Mods\OwnerMod\Info.json') -Value '{}'
    Set-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Value 'owner player log'
    Set-Content -LiteralPath (Join-Path $lab.OwnerData 'Saved Games\Manual_1.zks') -Value 'owner save'
    Set-Content -LiteralPath (Join-Path $lab.SteamRemotes[0] 'Auto_1.zks') -Value 'remote save'
    New-Item -Path ('HKCU:\Software\' + $registryName) -Force | Out-Null
    Set-ItemProperty -Path ('HKCU:\Software\' + $registryName) -Name 'Screenmanager Resolution Width' -Value 1920
    return $lab
}

function Remove-FakeLab {
    # Remove junctions without following them, then the tree.
    if (Test-Path -LiteralPath $root) {
        Get-ChildItem -LiteralPath $root -Recurse -Force -Attributes ReparsePoint -ErrorAction SilentlyContinue | ForEach-Object { [IO.Directory]::Delete($_.FullName) }
        Remove-Item -LiteralPath $root -Recurse -Force
    }
    Remove-Item -Path ('HKCU:\Software\' + $registryName) -Recurse -Force -ErrorAction SilentlyContinue
    if (-not (Get-ChildItem -Path 'HKCU:\Software\KMFlightSelfTest' -ErrorAction SilentlyContinue)) { Remove-Item -Path 'HKCU:\Software\KMFlightSelfTest' -Force -ErrorAction SilentlyContinue }
}

function Test-Case([string] $Name, [scriptblock] $Body) {
    Remove-FakeLab
    $lab = New-FakeLab
    try {
        & $Body $lab
        $results.Add("PASS $Name")
    }
    catch {
        $results.Add("FAIL ${Name}: $($_.Exception.Message)")
    }
}

function Assert-Throws([scriptblock] $Body, [string] $Fragment, [string] $Message) {
    try { & $Body }
    catch {
        if ($_.Exception.Message -notlike "*$Fragment*") { throw "$Message threw '$($_.Exception.Message)', expected '*$Fragment*'" }
        return
    }
    throw "$Message did not throw"
}

function Assert-That([bool] $Condition, [string] $Message) { if (-not $Condition) { throw $Message } }

function Write-Baseline($lab, [string] $Evidence) {
    New-Item -ItemType Directory -Force -Path $Evidence | Out-Null
    Write-JsonFile (Join-Path $Evidence 'owner-inventory-before.json') (Get-OwnerStateInventory $lab)
}

try {
    Test-Case 'a contending lab lock stops the run before its first mutation' {
        param($lab)
        Set-Content -LiteralPath $lab.ForeignLocks[0] -Value 'sibling'
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt') -Value 'untouched'
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'Another lab holds' 'entry with a sibling lock'
        Assert-That (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt')) 'the copy was changed'
        Assert-That (-not (Test-Path -LiteralPath $lab.Lock)) 'the Flight lock was left behind'
    }

    Test-Case 'a concurrent initializer cannot enter while a run holds the lock' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario'
        try { Assert-Throws { Enter-RuntimeTransaction $lab 'initialize-copy' } 'Another Flight transaction' 'second entry' }
        finally { Exit-RuntimeLock $lab $held }
        $again = Enter-RuntimeTransaction $lab 'scenario'
        Exit-RuntimeLock $lab $again
    }

    Test-Case 'recovery refuses a live launcher' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario'
        try {
            Write-JournalAtomic $lab ([ordered]@{ runId = 'live'; phase = 'running'; evidence = $lab.Evidence; backup = $null })
            Assert-Throws { Invoke-Recovery $lab } 'live Flight launcher' 'recovery while held'
            Assert-That (Test-Path -LiteralPath $lab.Journal) 'the journal was removed'
        }
        finally { Exit-RuntimeLock $lab $held }
    }

    Test-Case 'recovery of an interrupted inventory needs no baseline and changes nothing' {
        param($lab)
        Set-Content -LiteralPath $lab.Lock -Value 'stale lock from a dead launcher'
        Write-JournalAtomic $lab ([ordered]@{ runId = 'dead'; phase = 'inventory'; evidence = (Join-Path $lab.Evidence 'dead'); backup = $null })
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt') -Value 'untouched'
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*interrupted before staging*') "unexpected recovery result: $message"
        Assert-That (-not (Test-Path -LiteralPath $lab.Journal)) 'journal kept'
        Assert-That (-not (Test-Path -LiteralPath $lab.Lock)) 'lock kept'
        Assert-That (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt')) 'the copy was changed'
    }

    Test-Case 'a linked Mods directory is refused before anything is deleted' {
        param($lab)
        $standIn = Join-Path $root 'owner-mods-standin'
        New-Item -ItemType Directory -Force -Path $standIn | Out-Null
        Set-Content -LiteralPath (Join-Path $standIn 'precious.txt') -Value 'owner file'
        Remove-Item -LiteralPath (Join-Path $lab.GameCopy 'Mods') -Force
        New-Item -ItemType Junction -Path (Join-Path $lab.GameCopy 'Mods') -Target $standIn | Out-Null
        Assert-Throws { Clear-CopyMods $lab } 'link or junction' 'clearing a linked Mods'
        Assert-That (Test-Path -LiteralPath (Join-Path $standIn 'precious.txt')) 'the stand-in owner file was deleted'
    }

    Test-Case 'a link inside Mods is refused before anything is deleted' {
        param($lab)
        $standIn = Join-Path $root 'owner-mods-standin'
        New-Item -ItemType Directory -Force -Path $standIn | Out-Null
        Set-Content -LiteralPath (Join-Path $standIn 'precious.txt') -Value 'owner file'
        New-Item -ItemType Junction -Path (Join-Path $lab.GameCopy 'Mods\Linked') -Target $standIn | Out-Null
        Assert-Throws { Clear-CopyMods $lab } 'link or junction' 'clearing Mods with a link inside'
        Assert-That (Test-Path -LiteralPath (Join-Path $standIn 'precious.txt')) 'the stand-in owner file was deleted'
    }

    Test-Case 'misdirected or linked run profiles are refused' {
        param($lab)
        Assert-Throws { Assert-RunDirectory $lab (Join-Path $lab.OwnerData 'run') 'Profile' } 'inside the lab' 'a profile in the owner data'
        Assert-Throws { Assert-RunDirectory $lab (Join-Path $root 'elsewhere\run') 'Profile' } 'inside the lab' 'a profile outside the lab'
        New-Item -ItemType Junction -Path (Join-Path $lab.Profiles 'redirected') -Target $lab.OwnerData | Out-Null
        Assert-Throws { Assert-RunDirectory $lab (Join-Path $lab.Profiles 'redirected\run') 'Profile' } 'link or junction' 'a profile through a junction'
        Assert-RunDirectory $lab (Join-Path $lab.Profiles 'run-1') 'Profile'
    }

    Test-Case 'a hard-linked copy file is refused' {
        param($lab)
        $exe = Join-Path $lab.GameCopy 'Kingmaker.exe'
        Remove-Item -LiteralPath $exe -Force
        New-Item -ItemType HardLink -Path $exe -Target (Join-Path $lab.OwnerInstall 'Kingmaker.exe') | Out-Null
        Assert-Throws { Assert-GameCopy $lab } 'hard-linked' 'a hard-linked exe'
    }

    Test-Case 'a registry value difference is detected exactly' {
        param($lab)
        $before = Get-OwnerStateInventory $lab
        Set-ItemProperty -Path ('HKCU:\Software\' + $registryName) -Name 'Screenmanager Resolution Width' -Value 1600
        $differences = Compare-Inventory $before (Get-OwnerStateInventory $lab)
        Assert-That ($differences.Count -eq 1 -and $differences[0] -like 'owner_registry:*') "unexpected differences: $($differences -join '; ')"
    }

    Test-Case 'reordered or duplicated lines are differences' {
        param($lab)
        $a = [ordered]@{ k = [string[]] @('x', 'y') }
        Assert-That ((Compare-Inventory $a ([ordered]@{ k = [string[]] @('y', 'x') })).Count -eq 1) 'reordering missed'
        Assert-That ((Compare-Inventory $a ([ordered]@{ k = [string[]] @('x', 'y', 'y') })).Count -eq 1) 'duplicate missed'
        Assert-That ((Compare-Inventory $a ([ordered]@{ k = [string[]] @('x', 'y') })).Count -eq 0) 'identical lists differed'
    }

    Test-Case 'a repaired owner file keeps its leak verdict and incident record' {
        param($lab)
        $evidence = Join-Path $lab.Evidence 'leak'
        $backup = Join-Path $lab.Backups 'leak'
        Write-Baseline $lab $evidence
        New-Item -ItemType Directory -Force -Path $backup | Out-Null
        $log = Join-Path $lab.OwnerData 'output_log.txt'
        Copy-Item -LiteralPath $log -Destination $backup
        Set-Content -LiteralPath $log -Value 'overwritten by a test process'
        $record = Complete-Restoration $lab $evidence $backup
        Assert-That ($record.leak -and -not $record.clean) 'leak not reported'
        Assert-That ($record.owner_restored) "owner file not restored: $($record.remaining_differences -join '; ')"
        Assert-That (@($record.restored_from_backup) -contains 'output_log.txt') 'repair not recorded'
        Assert-That (@($record.initial_differences).Count -gt 0) 'initial difference lost'
        Assert-That (Test-Path -LiteralPath (Join-Path $evidence 'restoration-incident.json')) 'no incident record'
        Assert-That ((Get-Content -LiteralPath $log -Raw).Trim() -eq 'owner player log') 'content not restored'
    }

    Test-Case 'an unrepairable difference keeps the run unrestored' {
        param($lab)
        $evidence = Join-Path $lab.Evidence 'unrepaired'
        Write-Baseline $lab $evidence
        Set-Content -LiteralPath (Join-Path $lab.OwnerData 'Saved Games\Manual_2.zks') -Value 'a new save'
        $record = Complete-Restoration $lab $evidence $null
        Assert-That ($record.leak -and -not $record.owner_restored -and @($record.remaining_differences).Count -gt 0) 'difference not retained'
    }

    Test-Case 'a clean run restores cleanly and empties the copy Mods' {
        param($lab)
        $evidence = Join-Path $lab.Evidence 'clean'
        Write-Baseline $lab $evidence
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.GameCopy 'Mods\KingmakerFlight') | Out-Null
        $record = Complete-Restoration $lab $evidence $null
        Assert-That ($record.clean -and $record.owner_restored -and $record.copy_mods_empty -and -not $record.leak) "clean run not clean: $($record.initial_differences -join '; ') mods_empty=$($record.copy_mods_empty)"
    }

    Test-Case 'stale runtime identity or mismatched staged files are refused' {
        param($lab)
        $game = [pscustomobject]@{ assemblies = @([pscustomobject]@{ file = 'Assembly-CSharp.dll'; sha256 = 'aa' }) }
        $staged = Join-Path $root 'staged.dll'
        Set-Content -LiteralPath $staged -Value 'built bytes'
        $hash = Get-Sha256 $staged
        $good = [pscustomobject]@{ assembly_csharp_sha256 = 'aa'; steam_appid = '640820'; app_info_company = 'KMFlightTest' }
        $build = [pscustomobject]@{ dirty = $false; harness_sha256 = $hash }
        Assert-RunIdentity $good $build $game @{ harness_sha256 = $staged }
        Assert-Throws { Assert-RunIdentity ([pscustomobject]@{ assembly_csharp_sha256 = 'bb'; steam_appid = '640820'; app_info_company = 'KMFlightTest' }) $build $game @{} } 'not the qualified build' 'another game build'
        Assert-Throws { Assert-RunIdentity ([pscustomobject]@{ assembly_csharp_sha256 = 'aa'; steam_appid = '640820'; app_info_company = 'Owlcat Games' }) $build $game @{} } 'app.info' 'owner identity'
        Assert-Throws { Assert-RunIdentity $good ([pscustomobject]@{ dirty = $false; harness_sha256 = 'other' }) $game @{ harness_sha256 = $staged } } 'does not match the build receipt' 'mismatched harness'
        Assert-Throws { Assert-RunIdentity $good ([pscustomobject]@{ dirty = $true; harness_sha256 = $hash }) $game @{} } 'dirty' 'dirty build'
    }

    Test-Case 'verdicts handle early errors and forced termination' {
        param($lab)
        $clean = [pscustomobject]@{ clean = $true }
        $ok = [pscustomobject]@{ terminated = $false; exit_code = 0 }
        $early = Get-RunVerdict 's01a-elevation' ([pscustomobject]@{ status = 'error'; failure = 'isolation: refused' }) $ok $clean
        Assert-That (-not $early.passed -and $early.real_input -eq 'not_run') 'an early error passed or failed to parse'
        $passed = [pscustomobject]@{ status = 'passed'; realInput = [pscustomobject]@{ status = 'pass' } }
        Assert-That ((Get-RunVerdict 's01a-elevation' $passed $ok $clean).passed) 'a clean pass failed'
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $passed ([pscustomobject]@{ terminated = $true; exit_code = 0 }) $clean).passed) 'a forced termination passed'
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $passed ([pscustomobject]@{ terminated = $false; exit_code = 1 }) $clean).passed) 'an abnormal exit passed'
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $passed $ok ([pscustomobject]@{ clean = $false })).passed) 'an unclean restoration passed'
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $null $ok $clean).passed) 'a missing result passed'
        $abort = [pscustomobject]@{ status = 'error'; failure = 'InvalidOperationException: harness controlled abort after a confirmed takeoff'
            teardown = [pscustomobject]@{ grounded = $true }; checks = @([pscustomobject]@{ name = 'teardown setup: takeoff confirmed airborne before the abort'; passed = $true }) }
        Assert-That ((Get-RunVerdict 's01a-teardown' $abort $ok $clean).passed) 'the controlled abort did not pass'
        $abort.teardown.grounded = $false
        Assert-That (-not (Get-RunVerdict 's01a-teardown' $abort $ok $clean).passed) 'an ungrounded teardown passed'
    }

    Test-Case 'journal updates are atomic' {
        param($lab)
        Write-JournalAtomic $lab ([ordered]@{ runId = 'r'; phase = 'inventory' })
        Write-JournalAtomic $lab ([ordered]@{ runId = 'r'; phase = 'staged' })
        Assert-That ((Read-Journal $lab).phase -eq 'staged') 'journal not updated'
        Assert-That (-not (Test-Path -LiteralPath ($lab.Journal + '.tmp'))) 'temporary journal left'
    }
}
finally {
    Remove-FakeLab
}

$results | ForEach-Object { Write-Host $_ }
$failed = @($results | Where-Object { $_ -like 'FAIL*' }).Count
Write-Host "RESULT total=$($results.Count) passed=$($results.Count - $failed) failed=$failed"
if ($failed -gt 0 -or $results.Count -eq 0) { exit 1 }
