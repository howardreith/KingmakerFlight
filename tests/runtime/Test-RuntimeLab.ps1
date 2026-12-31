[CmdletBinding()]
param()

# Self-tests of the native-run transaction rules (scripts/runtime/FlightLab.Common.ps1) against disposable stand-ins:
# a temporary lab, owner profile, owner installation, Steam userdata, sibling-lab lock, contender process (a uniquely named copy of PING.EXE)
# and HKCU registry key. Never touches the real lab, game copy, owner state or registry settings. Emits PASS/FAIL lines
# and a RESULT line.
. (Join-Path $PSScriptRoot '..\..\scripts\runtime\FlightLab.Common.ps1')
$ErrorActionPreference = 'Stop'

$root = Join-Path ([IO.Path]::GetTempPath()) ('kmf-selftest-' + [guid]::NewGuid().ToString('N'))
$registryName = 'KMFlightSelfTest\' + [guid]::NewGuid().ToString('N')
$reservationMutex = 'Global\KingmakerNativeTest.SelfTest.' + [guid]::NewGuid().ToString('N')
# The stand-in contender is PING.EXE under a name private to this run, so other processes on the machine (another
# suite's PING, for instance) never count as contention here.
$standInName = 'kmfcontender' + [guid]::NewGuid().ToString('N').Substring(0, 8)
$standInDirectory = Join-Path ([IO.Path]::GetTempPath()) ('kmf-standin-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $standInDirectory | Out-Null
$standIn = Join-Path $standInDirectory ($standInName + '.exe')
Copy-Item -LiteralPath (Join-Path $env:WINDIR 'System32\PING.EXE') -Destination $standIn
$results = New-Object System.Collections.Generic.List[string]
$contenders = New-Object System.Collections.Generic.List[System.Diagnostics.Process]

function New-FakeLab([string] $Name = 'lab') {
    $lab = [pscustomobject]@{
        Root = Join-Path $root "$Name"
        GameCopy = Join-Path $root "$Name\game-copy\PathfinderKingmaker"
        State = Join-Path $root "$Name\runtime-state"
        Lock = Join-Path $root "$Name\runtime-state\flight-runtime.lock"
        Journal = Join-Path $root "$Name\runtime-state\active-run.json"
        ParamsBaseline = Join-Path $root "$Name\runtime-state\copy-params.baseline.xml"
        CopyComplete = Join-Path $root "$Name\runtime-state\game-copy-complete.json"
        Evidence = Join-Path $root "$Name\evidence\native"
        Profiles = Join-Path $root "$Name\runtime-profiles"
        Backups = Join-Path $root "$Name\runtime-backups"
        Fixtures = Join-Path $root "$Name\fixtures"
        ThirdPartyMods = Join-Path $root "$Name\third-party-mods"
        OwnerInstall = Join-Path $root 'owner\install\Pathfinder Kingmaker'
        OwnerData = Join-Path $root 'owner\LocalLow\Owlcat Games\Pathfinder Kingmaker'
        OwnerRegistry = 'HKCU\Software\' + $registryName
        TestData = Join-Path $root 'owner\LocalLow\KMFlightTest\Pathfinder Kingmaker'
        SteamUserdata = Join-Path $root 'owner\steam\userdata'
        ForeignLocks = @(Join-Path $root 'sibling\runtime-state\active-transaction.lock')
        ProcessNames = @($standInName)
        # The same convention as production, under a name and path private to this self-test run.
        Reservation = [pscustomobject]@{ MutexName = $reservationMutex; RecordPath = Join-Path $root 'programdata\KingmakerNativeTest\reservation.v1.json' }
    }
    $loader = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager'
    foreach ($directory in @($lab.State, $lab.Evidence, $lab.Profiles, $lab.Backups, $loader, (Join-Path $lab.GameCopy 'Mods'),
            (Join-Path $lab.OwnerInstall 'Mods\OwnerMod'), (Join-Path $lab.OwnerInstall 'Kingmaker_Data\Managed\UnityModManager'), (Join-Path $lab.OwnerData 'Saved Games'),
            (Join-Path $lab.SteamUserdata '111\640820\remote'), (Join-Path $lab.SteamUserdata '222'), (Join-Path $root 'sibling\runtime-state'))) {
        New-Item -ItemType Directory -Force -Path $directory | Out-Null
    }
    Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker.exe') -Value 'copy exe'
    [IO.File]::WriteAllText((Join-Path $lab.GameCopy 'Kingmaker_Data\app.info'), "KMFlightTest`nPathfinder Kingmaker")
    Set-Content -LiteralPath (Join-Path $loader 'Params.xml') -Value '<Param><ModParams /></Param>'
    Copy-Item -LiteralPath (Join-Path $loader 'Params.xml') -Destination $lab.ParamsBaseline
    Write-JsonFile $lab.CopyComplete ([ordered]@{ how = 'stand-in'; copy = [IO.Path]::GetFullPath($lab.GameCopy); copy_identity = (Get-CopyIdentityFingerprint $lab) })
    Set-Content -LiteralPath (Join-Path $lab.OwnerInstall 'Kingmaker.exe') -Value 'owner exe'
    Set-Content -LiteralPath (Join-Path $lab.OwnerInstall 'Mods\OwnerMod\Info.json') -Value '{}'
    Set-Content -LiteralPath (Join-Path $lab.OwnerInstall 'Kingmaker_Data\Managed\UnityModManager\Params.xml') -Value '<owner params/>'
    Set-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Value 'owner player log'
    Set-Content -LiteralPath (Join-Path $lab.OwnerData 'Saved Games\Manual_1.zks') -Value 'owner save'
    Set-Content -LiteralPath (Join-Path $lab.SteamUserdata '111\640820\remote\Auto_1.zks') -Value 'remote save'
    New-Item -Path ('HKCU:\Software\' + $registryName) -Force | Out-Null
    Set-ItemProperty -Path ('HKCU:\Software\' + $registryName) -Name 'Screenmanager Resolution Width' -Value 1920
    return $lab
}

function Stop-Contenders {
    foreach ($process in $contenders) { if (-not $process.HasExited) { $process.Kill(); [void] $process.WaitForExit(5000) } }
    $contenders.Clear()
}

function Start-Contender {
    $process = Start-Process -FilePath $standIn -ArgumentList @('-n', '60', '127.0.0.1') -WindowStyle Hidden -PassThru
    $contenders.Add($process)
    Start-Sleep -Milliseconds 300
    return $process
}

function Remove-FakeLab {
    Stop-Contenders
    if (Test-Path -LiteralPath $root) {
        # Remove junctions and links without following them, then the tree.
        Get-ChildItem -LiteralPath $root -Recurse -Force -Attributes ReparsePoint -ErrorAction SilentlyContinue | ForEach-Object { [IO.Directory]::Delete($_.FullName) }
        Remove-Item -LiteralPath $root -Recurse -Force
    }
    Remove-Item -Path ('HKCU:\Software\' + $registryName) -Recurse -Force -ErrorAction SilentlyContinue
    if (-not (Get-ChildItem -Path 'HKCU:\Software\KMFlightSelfTest' -ErrorAction SilentlyContinue)) { Remove-Item -Path 'HKCU:\Software\KMFlightSelfTest' -Force -ErrorAction SilentlyContinue }
}

function Test-Case([string] $Name, [scriptblock] $Body) {
    Remove-FakeLab
    $lab = New-FakeLab
    $watch = [Diagnostics.Stopwatch]::StartNew()
    try {
        & $Body $lab
        $line = "PASS $Name"
    }
    catch {
        $where = @(($_.ScriptStackTrace -split "`n") | Select-Object -First 2) -join ' <- '
        $line = "FAIL ${Name}: $($_.Exception.Message) (at $where)"
    }
    $results.Add($line)
    Write-Host ("{0} [{1:0.0} s]" -f $line, $watch.Elapsed.TotalSeconds)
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

# A staged run's journal and baseline, as the launcher leaves them before launching.
function New-StagedRun($lab, [string] $Name, [switch] $WithBackup) {
    $evidence = Join-Path $lab.Evidence $Name
    $backup = Join-Path $lab.Backups $Name
    New-Item -ItemType Directory -Force -Path $evidence, $backup | Out-Null
    Write-JsonFile (Join-Path $evidence 'owner-inventory-before.json') (Get-OwnerStateInventory $lab)
    if ($WithBackup) { Copy-Item -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Destination $backup }
    $journal = [ordered]@{ runId = $Name; evidence = $evidence; profile = (Join-Path $lab.Profiles $Name); backup = $backup; phase = 'staged' }
    Write-JournalAtomic $lab $journal
    return $journal
}

# Reservation contenders: separate processes running Flight's actual admission (tests/runtime/ReservationContender.ps1).
function Start-ReservationContender($lab, [string] $Name, [string] $Signals, [switch] $Barrier) {
    $labFile = Join-Path $Signals "$Name.lab.json"
    $lab | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $labFile -Encoding UTF8
    $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', ('"' + (Join-Path $PSScriptRoot 'ReservationContender.ps1') + '"'),
        '-LabFile', ('"' + $labFile + '"'), '-Name', $Name, '-Signals', ('"' + $Signals + '"'))
    if ($Barrier) { $arguments += '-Barrier' }
    $process = Start-Process -FilePath 'powershell.exe' -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $contenders.Add($process)
    return $process
}

function Wait-Signal([string] $Signals, [string] $Name, [string[]] $What, [int] $Seconds = 60) {
    $until = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $until) {
        foreach ($candidate in $What) {
            $path = Join-Path $Signals "$Name.$candidate"
            if (Test-Path -LiteralPath $path) {
                # The contender may still be writing its signal: a sharing violation is retried, not a failure.
                try { return [pscustomobject]@{ What = $candidate; Text = [IO.File]::ReadAllText($path) } } catch [IO.IOException] { }
            }
        }
        Start-Sleep -Milliseconds 50
    }
    throw "contender $Name reached none of: $($What -join ', ')"
}

function Send-Go([string] $Signals, [string] $Name, [string] $Phase) { Set-Content -LiteralPath (Join-Path $Signals "$Name.$Phase.go") -Value 'go' }

# A loser that arrives while the winner is inside a mutation section: refused by the reservation, with nothing of its
# own lab touched (no lock, no journal, no mutation marker) and the winner's record unchanged.
function Assert-LoserRefused($loserLab, [string] $Name, [string] $Signals, [string] $WinnerRunId) {
    [void] (Start-ReservationContender $loserLab $Name $Signals)
    $outcome = Wait-Signal $Signals $Name @('refused', 'prepare')
    if ($outcome.What -ne 'refused') { throw "loser $Name entered its mutation section while the winner held the reservation" }
    Assert-That ($outcome.Text -like "*reserved by KingmakerFlight run $WinnerRunId*") "loser $Name was refused for another reason: $($outcome.Text)"
    Assert-That (-not (Test-Path -LiteralPath $loserLab.Lock)) "loser $Name left its lab lock"
    Assert-That (-not (Test-JournalPresent $loserLab)) "loser $Name wrote a journal"
    Assert-That (@(Get-ChildItem -LiteralPath (Join-Path $loserLab.GameCopy 'Mods') -Filter "$Name.*").Count -eq 0) "loser $Name mutated its copy"
    $record = Read-ReservationRecord $loserLab.Reservation
    Assert-That ($record.runId -eq $WinnerRunId) "the winner's reservation changed while $Name was refused"
}

# The winner holds the reservation through prepare, run and restore; a loser is refused in each; after the winner's
# release the loser enters.
function Invoke-ArrivalOrder($winnerLab, [string] $Winner, $loserLab, [string] $Loser, [string] $Signals) {
    [void] (Start-ReservationContender $winnerLab $Winner $Signals)
    $phases = @('prepare', 'run', 'restore')
    for ($i = 0; $i -lt $phases.Count; $i++) {
        $outcome = Wait-Signal $Signals $Winner @($phases[$i], 'refused')
        if ($outcome.What -eq 'refused') { throw "winner $Winner was refused: $($outcome.Text)" }
        Assert-LoserRefused $loserLab "$Loser-during-$($phases[$i])" $Signals "contender-$Winner"
        Send-Go $Signals $Winner $phases[$i]
    }
    [void] (Wait-Signal $Signals $Winner @('released'))
    Assert-That (-not (Test-Path -LiteralPath $winnerLab.Reservation.RecordPath)) "winner $Winner left its reservation"
    $after = "$Loser-after"
    [void] (Start-ReservationContender $loserLab $after $Signals)
    foreach ($phase in $phases) {
        $outcome = Wait-Signal $Signals $after @($phase, 'refused')
        if ($outcome.What -eq 'refused') { throw "$after was refused after the winner released: $($outcome.Text)" }
        Send-Go $Signals $after $phase
    }
    [void] (Wait-Signal $Signals $after @('released'))
}

# A record as another writer would leave it (a dead or live holder, another lab, or the owner's own file).
function Set-ReservationRecord($lab, [string] $Holder, [int] $HolderProcessId, [string] $HolderStartUtc, [string] $RunId = 'elsewhere', [string] $LabRoot = $lab.Root, [string] $Purpose = 'stand-in', [string] $TransactionRunId = '') {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $lab.Reservation.RecordPath) | Out-Null
    Write-JsonFile $lab.Reservation.RecordPath ([ordered]@{ protocol = 'kingmaker-native-test-reservation/1'; lab = $Holder; labRoot = $LabRoot; runId = $RunId; purpose = $Purpose; transactionRunId = $(if ($TransactionRunId) { $TransactionRunId } else { $RunId })
        token = [guid]::NewGuid().ToString('N'); holderProcessId = $HolderProcessId; holderStartUtc = $HolderStartUtc; host = $env:COMPUTERNAME; createdUtc = (Get-Date).ToUniversalTime().ToString('o') })
}

function Get-DeadProcessId {
    $process = Start-Process -FilePath $standIn -ArgumentList @('-n', '1', '127.0.0.1') -WindowStyle Hidden -PassThru
    [void] $process.WaitForExit(10000)
    return $process.Id
}

# Runs a real entry script in a separate Windows PowerShell; returns its combined output and exit code as text (native
# stderr must not become a terminating error in this suite).
function Invoke-EntryScript([string[]] $Arguments) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = & powershell.exe -NoProfile -ExecutionPolicy Bypass @Arguments 2>&1 | ForEach-Object { "$_" } | Out-String
        return $output + "`nexit=" + $LASTEXITCODE
    }
    finally { $ErrorActionPreference = $previous }
}

function New-Junction([string] $Path, [string] $Target) {
    New-Item -ItemType Directory -Force -Path $Target | Out-Null
    if (Test-Path -LiteralPath $Path) { Remove-Item -LiteralPath $Path -Recurse -Force }
    New-Item -ItemType Junction -Path $Path -Target $Target | Out-Null
}

try {
    # --- exclusion -------------------------------------------------------------------------------------------------
    Test-Case 'a contending lab lock stops the run before its first mutation' {
        param($lab)
        Set-Content -LiteralPath $lab.ForeignLocks[0] -Value 'sibling'
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt') -Value 'untouched'
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'sibling lock' 'entry with a sibling lock'
        Assert-That (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt')) 'the copy was changed'
        Assert-That (-not (Test-Path -LiteralPath $lab.Lock)) 'the Flight lock was left behind'
    }

    Test-Case 'a contender already running stops Flight at entry' {
        param($lab)
        [void] (Start-Contender)
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } "process $standInName" 'entry with a running contender'
    }

    Test-Case 'a contender arriving after Flight passed preflight is caught before launch' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario'
        try {
            [void] (Start-Contender)
            Assert-Throws { Assert-NoContention $lab 0 'immediately before launch' } "process $standInName" 'pre-launch recheck'
        }
        finally { [void] (Exit-RuntimeLock $lab $held) }
    }

    Test-Case 'a sibling lock appearing after preflight is caught before launch' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario'
        try {
            Set-Content -LiteralPath $lab.ForeignLocks[0] -Value 'sibling started late'
            Assert-Throws { Assert-NoContention $lab 0 'immediately before launch' } 'sibling lock' 'pre-launch recheck'
        }
        finally { [void] (Exit-RuntimeLock $lab $held) }
    }

    Test-Case 'while running, only the launched process is allowed' {
        param($lab)
        $own = Start-Contender
        Assert-That ((Get-Contention $lab $own.Id).Count -eq 0) 'the own process counted as contention'
        $other = Start-Contender
        $conflicts = Get-Contention $lab $own.Id
        Assert-That ($conflicts.Count -eq 1 -and $conflicts[0] -like "*($($other.Id))*") "unexpected contention: $($conflicts -join '; ')"
    }

    Test-Case 'a concurrent initializer cannot enter while a run holds the lock' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario'
        try { Assert-Throws { Enter-RuntimeTransaction $lab 'initialize-copy' } 'reserved by KingmakerFlight' 'second entry' }
        finally { [void] (Exit-RuntimeLock $lab $held) }
        [void] (Exit-RuntimeLock $lab (Enter-RuntimeTransaction $lab 'scenario'))
    }

    # --- neutral reservation ---------------------------------------------------------------------------------------
    Test-Case 'the reservation convention is neutral and machine-wide' {
        param($lab)
        $convention = Get-ReservationConvention
        Assert-That ($convention.MutexName -ceq 'Global\KingmakerNativeTest.Reservation.v1') "mutex name $($convention.MutexName)"
        Assert-That ($convention.RecordPath -eq (Join-Path $env:ProgramData 'KingmakerNativeTest\reservation.v1.json')) "record path $($convention.RecordPath)"
        Assert-That (-not (Test-PathInside $convention.RecordPath (Get-LabPaths).Root)) 'the record lives in the Flight lab'
        Assert-That ((Get-LabPaths).Reservation.MutexName -ceq $convention.MutexName) 'the lab does not use the convention'
    }

    Test-Case 'a lab alone (no peer lab, no reservation folder yet) is admitted and releases' {
        param($lab)
        $lab.ForeignLocks = @(Join-Path $root 'absent-peer\runtime-state\transaction.lock')
        Assert-That (-not (Test-Path -LiteralPath (Split-Path -Parent $lab.Reservation.RecordPath))) 'stand-in reservation folder pre-exists'
        $held = Enter-RuntimeTransaction $lab 'scenario' -RunId 'alone'
        try {
            $record = Read-ReservationRecord $lab.Reservation
            Assert-That ($record.lab -eq 'KingmakerFlight' -and $record.runId -eq 'alone' -and $record.token -eq $held.Reservation.token -and [int] $record.holderProcessId -eq $PID) 'unexpected reservation record'
            Assert-That (Test-NativeReservationHeld $lab $held.Reservation) 'not held'
        }
        finally { [void] (Exit-RuntimeLock $lab $held) }
        Assert-That (-not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) 'reservation left behind'
        Assert-That (-not (Test-Path -LiteralPath $lab.Lock)) 'lock left behind'
    }

    Test-Case 'another lab''s reservation refuses entry before the Flight lock or any mutation' {
        param($lab)
        Set-ReservationRecord $lab 'KingmakerWakingRune' 4 '2020-01-01T00:00:00.0000000Z' 'wr-run'
        $bytes = Get-Sha256 $lab.Reservation.RecordPath
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt') -Value 'untouched'
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'reserved by KingmakerWakingRune run wr-run' 'entry under a foreign reservation'
        Assert-That (-not (Test-Path -LiteralPath $lab.Lock)) 'the Flight lock was taken'
        Assert-That (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt')) 'the copy was changed'
        Assert-That ((Get-Sha256 $lab.Reservation.RecordPath) -eq $bytes) 'the foreign record was changed'
    }

    Test-Case 'malformed or case-changed reservation records refuse and keep their bytes' {
        param($lab)
        $base = [ordered]@{ protocol = 'kingmaker-native-test-reservation/1'; lab = 'KingmakerFlight'; labRoot = $lab.Root; runId = 'm'; purpose = 'stand-in'
            token = ('a' * 32); holderProcessId = 4; holderStartUtc = '2020-01-01T00:00:00.0000000Z'; host = 'x'; createdUtc = 'x' }
        $variants = @(@{ protocol = 'Kingmaker-Native-Test-Reservation/1' }, @{ holderProcessId = 'not a number' }, @{ holderProcessId = -1 }, @{ token = 'short' }, @{ lab = 42 })
        foreach ($variant in $variants) {
            $record = [ordered]@{}
            foreach ($key in $base.Keys) { $record[$key] = $base[$key] }
            foreach ($key in $variant.Keys) { $record[$key] = $variant[$key] }
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $lab.Reservation.RecordPath) | Out-Null
            Write-JsonFile $lab.Reservation.RecordPath $record
            $bytes = Get-Sha256 $lab.Reservation.RecordPath
            $label = @($variant.Keys) -join ','
            Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'malformed' "entry over a bad $label"
            Assert-Throws { Invoke-Recovery $lab } 'malformed' "recovery over a bad $label"
            Assert-That ((Get-Sha256 $lab.Reservation.RecordPath) -eq $bytes) "the record with a bad $label was changed"
        }
        # A live PID whose recorded start time cannot be parsed counts as alive: never adopted.
        Set-ReservationRecord $lab 'KingmakerFlight' $PID 'not a time' 'live-garbled'
        Assert-Throws { Invoke-Recovery $lab } 'reserved by KingmakerFlight run live-garbled' 'recovery over a live PID with an unparsable start time'
    }

    Test-Case 'an unreadable reservation record refuses and is left for the owner' {
        param($lab)
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $lab.Reservation.RecordPath) | Out-Null
        Set-Content -LiteralPath $lab.Reservation.RecordPath -Value 'not json'
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'unreadable, malformed or of an unknown protocol' 'entry over an unreadable record'
        Assert-Throws { Invoke-Recovery $lab } 'unreadable, malformed or of an unknown protocol' 'recovery over an unreadable record'
        Assert-That ((Get-Content -LiteralPath $lab.Reservation.RecordPath -Raw).Trim() -eq 'not json') 'the record was changed'
    }

    Test-Case 'two labs exclude each other through the reservation alone, in either arrival order' {
        param($lab)
        $peer = New-FakeLab 'peer'
        $signals = Join-Path $root 'signals'
        New-Item -ItemType Directory -Force -Path $signals | Out-Null
        Invoke-ArrivalOrder $lab 'A' $peer 'B' $signals
        Invoke-ArrivalOrder $peer 'B2' $lab 'A2' $signals
    }

    Test-Case 'simultaneous arrivals admit exactly one contender' {
        param($lab)
        $peer = New-FakeLab 'peer'
        $signals = Join-Path $root 'signals'
        New-Item -ItemType Directory -Force -Path $signals | Out-Null
        foreach ($round in 1..3) {
            # Both contenders are started and ready before a shared barrier releases them together.
            Remove-Item -LiteralPath (Join-Path $signals 'start') -Force -ErrorAction SilentlyContinue
            [void] (Start-ReservationContender $lab "X$round" $signals -Barrier)
            [void] (Start-ReservationContender $peer "Y$round" $signals -Barrier)
            [void] (Wait-Signal $signals "X$round" @('ready'))
            [void] (Wait-Signal $signals "Y$round" @('ready'))
            Set-Content -LiteralPath (Join-Path $signals 'start') -Value 'go'
            $x = Wait-Signal $signals "X$round" @('prepare', 'refused')
            $y = Wait-Signal $signals "Y$round" @('prepare', 'refused')
            Assert-That (@(@($x.What, $y.What) | Where-Object { $_ -eq 'prepare' }).Count -eq 1) "round ${round}: $($x.What) / $($y.What)"
            $winner = if ($x.What -eq 'prepare') { "X$round" } else { "Y$round" }
            $loser = if ($x.What -eq 'prepare') { $y } else { $x }
            $loserName = if ($x.What -eq 'prepare') { "Y$round" } else { "X$round" }
            $loserLab = if ($x.What -eq 'prepare') { $peer } else { $lab }
            Assert-That ($loser.Text -like "*reserved by KingmakerFlight run contender-$winner*") "round ${round}: the loser was refused for another reason: $($loser.Text)"
            Assert-That (@(Get-ChildItem -LiteralPath (Join-Path $loserLab.GameCopy 'Mods') -Filter "$loserName.*").Count -eq 0 -and -not (Test-Path -LiteralPath $loserLab.Lock)) "round ${round}: the loser mutated its lab"

            foreach ($phase in @('prepare', 'run', 'restore')) {
                [void] (Wait-Signal $signals $winner @($phase))
                Send-Go $signals $winner $phase
            }
            [void] (Wait-Signal $signals $winner @('released'))
        }
    }

    Test-Case 'recovery adopts only Flight''s own abandoned reservation, restores, then releases' {
        param($lab)
        [void] (New-StagedRun $lab 'abandoned')
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'abandoned'
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'reserved by KingmakerFlight run abandoned' 'a new run over the abandoned reservation'
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*Recovered run abandoned*') "unexpected recovery result: $message"
        Assert-That (-not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) 'the adopted reservation was not released after restoration'
    }

    Test-Case 'recovery never adopts another lab''s, another Flight root''s or a live holder''s reservation' {
        param($lab)
        Set-ReservationRecord $lab 'KingmakerMountedCombat' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'kmc-run'
        $bytes = Get-Sha256 $lab.Reservation.RecordPath
        Assert-Throws { Invoke-Recovery $lab } 'reserved by KingmakerMountedCombat' 'recovery over a foreign record'
        Assert-That ((Get-Sha256 $lab.Reservation.RecordPath) -eq $bytes) 'the foreign record was changed'
        Set-ReservationRecord $lab 'KingmakerFlight' $PID ((Get-Process -Id $PID).StartTime.ToUniversalTime().ToString('o')) 'live'
        Assert-Throws { Invoke-Recovery $lab } 'reserved by KingmakerFlight run live' 'recovery over a live holder'
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'other-root' (Join-Path $root 'another-flight-lab')
        Assert-Throws { Invoke-Recovery $lab } 'reserved by KingmakerFlight run other-root' 'recovery over another Flight lab root''s record'
    }

    Test-Case 'an unresolved run keeps the reservation until recovery confirms restoration' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario' -RunId 'unresolved'
        [void] (New-StagedRun $lab 'unresolved')
        [void] (Exit-RuntimeLock $lab $held)
        $record = Read-ReservationRecord $lab.Reservation
        Assert-That ($record -and $record.token -eq $held.Reservation.token) 'the reservation was released over an unresolved run'
        # Stand-in for the launcher having exited: its process is gone.
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) $record.holderStartUtc 'unresolved'
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'reserved by KingmakerFlight run unresolved' 'a new run before recovery'
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*Recovered run unresolved*') "unexpected recovery result: $message"
        Assert-That (-not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) 'reservation kept after confirmed restoration'
    }

    Test-Case 'a lost reservation is contention and the new holder''s record is left alone' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario'
        Set-ReservationRecord $lab 'KingmakerBuffPlanner' 4 '2020-01-01T00:00:00.0000000Z' 'kbp-run'
        $conflicts = Get-Contention $lab 0 $held.Reservation
        Assert-That (@($conflicts | Where-Object { $_ -like 'lost the Kingmaker native-test reservation*' }).Count -eq 1) "unexpected contention: $($conflicts -join '; ')"
        Assert-Throws { Assert-NoContention $lab 0 'immediately before launch' $held.Reservation } 'lost the Kingmaker native-test reservation' 'pre-launch recheck'
        Assert-Throws { Exit-RuntimeLock $lab $held } 'no longer this transaction' 'release of a lost reservation'
        Assert-That ((Read-ReservationRecord $lab.Reservation).lab -eq 'KingmakerBuffPlanner') 'the new holder''s record was removed'
        Assert-That (-not (Test-Path -LiteralPath $lab.Lock)) 'the Flight lock was kept'
    }

    Test-Case 'a reservation lost before restoration leaves the new writer''s owner bytes alone' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario' -RunId 'lost-before-repair'
        $journal = New-StagedRun $lab 'lost-before-repair' -WithBackup
        Set-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Value 'written by another writer'
        $original = Get-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Raw
        Set-ReservationRecord $lab 'KingmakerMountedCombat' 4 '2020-01-01T00:00:00.0000000Z' 'kmc-run'
        # The contention wait refuses first (the lost reservation is contention); owner files are never written in any case.
        Assert-Throws { Complete-Restoration $lab $journal -Reservation $held.Reservation } 'lost the Kingmaker native-test reservation' 'restoration with a lost reservation'
        Assert-That ((Get-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Raw) -eq $original) 'an owner file was written over the new writer'
        Assert-That (Test-JournalPresent $lab) 'the journal was removed'
        try { [void] (Exit-RuntimeLock $lab $held) } catch { }
        Assert-That ((Read-ReservationRecord $lab.Reservation).lab -eq 'KingmakerMountedCombat') 'the new holder''s record was touched'
    }

    Test-Case 'a stale Flight lock refuses a new run and releases the reservation it took' {
        param($lab)
        Set-Content -LiteralPath $lab.Lock -Value 'stale lock from a dead launcher'
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'Another Flight transaction' 'entry over a stale lock'
        Assert-That (-not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) 'the refused entry kept the reservation'
    }

    # --- recovery and journal --------------------------------------------------------------------------------------
    Test-Case 'recovery refuses a live launcher' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario'
        try {
            [void] (New-StagedRun $lab 'live')
            Assert-Throws { Invoke-Recovery $lab } 'live Flight launcher holds' 'recovery while held'
            Assert-That ((Read-ReservationRecord $lab.Reservation).token -ceq $held.Reservation.token) 'the live run''s reservation was replaced'
            Assert-That (Test-Path -LiteralPath $lab.Journal) 'the journal was removed'
        }
        finally { [void] (Exit-RuntimeLock $lab $held) }
    }

    Test-Case 'recovery of an interrupted inventory needs no baseline and changes nothing' {
        param($lab)
        Set-Content -LiteralPath $lab.Lock -Value (@{ purpose = 'scenario'; runId = 'dead'; pid = (Get-DeadProcessId); reservation = 'gone' } | ConvertTo-Json -Compress)
        Write-JournalAtomic $lab ([ordered]@{ runId = 'dead'; phase = 'inventory'; evidence = (Join-Path $lab.Evidence 'dead'); backup = $null })
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'marker.txt') -Value 'untouched'
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*interrupted before staging*') "unexpected recovery result: $message"
        Assert-That (-not (Test-JournalPresent $lab)) 'journal kept'
        Assert-That (-not (Test-Path -LiteralPath $lab.Lock)) 'lock kept'
        Assert-That (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'marker.txt')) 'the copy was changed'
    }

    Test-Case 'an interrupted journal replacement is still recovered' {
        param($lab)
        $journal = New-StagedRun $lab 'swap'
        # The launcher stopped mid-replacement: only the new state's temporary file remains.
        Move-Item -LiteralPath $lab.Journal -Destination ($lab.Journal + '.tmp') -Force
        Assert-That (Test-JournalPresent $lab) 'leftover not seen'
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'interrupted or leaked' 'a new run over the leftover'
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*Recovered run swap*') "unexpected recovery result: $message"
        Assert-That (-not (Test-JournalPresent $lab)) 'leftovers kept'
    }

    Test-Case 'journal updates replace the file and leave no temporary' {
        param($lab)
        Write-JournalAtomic $lab ([ordered]@{ runId = 'r'; phase = 'inventory' })
        Write-JournalAtomic $lab ([ordered]@{ runId = 'r'; phase = 'staged' })
        Assert-That ((Read-Journal $lab).phase -eq 'staged') 'journal not updated'
        Assert-That (-not (Test-Path -LiteralPath ($lab.Journal + '.tmp'))) 'temporary journal left'
    }

    # --- physical isolation ----------------------------------------------------------------------------------------
    Test-Case 'a linked data directory is refused before a write reaches the owner' {
        param($lab)
        $standIn = Join-Path $root 'owner-data-standin'
        New-Item -ItemType Directory -Force -Path $standIn | Out-Null
        Set-Content -LiteralPath (Join-Path $standIn 'app.info') -Value 'Owlcat Games'
        Remove-Item -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker_Data') -Recurse -Force
        New-Junction (Join-Path $lab.GameCopy 'Kingmaker_Data') $standIn
        Assert-Throws { Assert-GameCopy $lab } 'Kingmaker_Data' 'a linked Kingmaker_Data'
        Assert-That ((Get-Content -LiteralPath (Join-Path $standIn 'app.info') -Raw).Trim() -eq 'Owlcat Games') 'stand-in owner file changed'
    }

    Test-Case 'a linked loader directory is refused before staging or restoring' {
        param($lab)
        $standIn = Join-Path $root 'owner-loader-standin'
        New-Item -ItemType Directory -Force -Path $standIn | Out-Null
        Set-Content -LiteralPath (Join-Path $standIn 'Params.xml') -Value '<owner params/>'
        New-Junction (Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager') $standIn
        Assert-Throws { Clear-CopyMods $lab } 'UnityModManager' 'staging with a linked loader'
        Assert-Throws { Restore-CopyParams $lab } 'UnityModManager' 'restoring through a linked loader'
        Assert-That ((Get-Content -LiteralPath (Join-Path $standIn 'Params.xml') -Raw).Trim() -eq '<owner params/>') 'stand-in owner file changed'
    }

    Test-Case 'a hard-linked loader settings file is refused' {
        param($lab)
        $params = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml'
        Remove-Item -LiteralPath $params -Force
        New-Item -ItemType HardLink -Path $params -Target (Join-Path $lab.OwnerInstall 'Kingmaker_Data\Managed\UnityModManager\Params.xml') | Out-Null
        Assert-Throws { Restore-CopyParams $lab } 'hard-linked' 'restoring into a shared file'
        Assert-That ((Get-Content -LiteralPath (Join-Path $lab.OwnerInstall 'Kingmaker_Data\Managed\UnityModManager\Params.xml') -Raw).Trim() -eq '<owner params/>') 'owner file changed'
    }

    Test-Case 'a linked Mods directory or a link inside Mods is refused before anything is deleted' {
        param($lab)
        $standIn = Join-Path $root 'owner-mods-standin'
        New-Item -ItemType Directory -Force -Path $standIn | Out-Null
        Set-Content -LiteralPath (Join-Path $standIn 'precious.txt') -Value 'owner file'
        New-Item -ItemType Junction -Path (Join-Path $lab.GameCopy 'Mods\Linked') -Target $standIn | Out-Null
        Assert-Throws { Clear-CopyMods $lab } 'link or junction' 'clearing Mods with a link inside'
        [IO.Directory]::Delete((Join-Path $lab.GameCopy 'Mods\Linked'))
        New-Junction (Join-Path $lab.GameCopy 'Mods') $standIn
        Assert-Throws { Clear-CopyMods $lab } 'link or junction' 'clearing a linked Mods'
        Assert-That (Test-Path -LiteralPath (Join-Path $standIn 'precious.txt')) 'the stand-in owner file was deleted'
    }

    Test-Case 'a new copy is never created behind a link' {
        param($lab)
        $standIn = Join-Path $root 'owner-install-standin'
        Remove-Item -LiteralPath (Join-Path $lab.Root 'game-copy') -Recurse -Force
        New-Junction (Join-Path $lab.Root 'game-copy') $standIn
        Assert-Throws { Assert-CopyDestination $lab } 'link or junction' 'creating a copy through a junction'
        Assert-That (@(Get-ChildItem -LiteralPath $standIn -Force).Count -eq 0) 'something was written to the stand-in'
    }

    Test-Case 'misdirected or linked run profiles and profile children are refused' {
        param($lab)
        Assert-Throws { Assert-RunDirectory $lab (Join-Path $lab.OwnerData 'run') 'Profile' } 'inside the lab' 'a profile in the owner data'
        Assert-Throws { Assert-RunDirectory $lab (Join-Path $root 'elsewhere\run') 'Profile' } 'inside the lab' 'a profile outside the lab'
        $profile = Join-Path $lab.Profiles 'run-1'
        New-Item -ItemType Directory -Force -Path $profile | Out-Null
        Assert-RunDirectory $lab $profile 'Profile' @('Saved Games', 'Areas')
        New-Item -ItemType Junction -Path (Join-Path $profile 'Saved Games') -Target (Join-Path $lab.OwnerData 'Saved Games') | Out-Null
        Assert-Throws { Assert-RunDirectory $lab $profile 'Profile' @('Saved Games', 'Areas') } 'Saved Games' 'a linked Saved Games child'
    }

    Test-Case 'a partial copy (missing executable, linked descendant) is refused before any byte is copied' {
        param($lab)
        $standIn = Join-Path $root 'owner-partial-standin'
        New-Item -ItemType Directory -Force -Path $standIn | Out-Null
        Set-Content -LiteralPath (Join-Path $standIn 'precious.txt') -Value 'owner file'
        Remove-Item -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker.exe') -Force
        New-Item -ItemType Junction -Path (Join-Path $lab.GameCopy 'Kingmaker_Data\Linked') -Target $standIn | Out-Null
        Assert-Throws { New-GameCopy $lab } 'partial game copy' 'creating over a partial copy'
        Assert-That (@(Get-ChildItem -LiteralPath $standIn -Force).Count -eq 1 -and (Get-Content -LiteralPath (Join-Path $standIn 'precious.txt') -Raw).Trim() -eq 'owner file') 'the stand-in changed'
        Assert-That (-not (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker.exe'))) 'something was copied'
    }

    Test-Case 'a fresh copy is created only into a new directory and contains no link' {
        param($lab)
        Remove-Item -LiteralPath $lab.GameCopy -Recurse -Force
        Remove-Item -LiteralPath $lab.CopyComplete -Force  # a record without its copy refuses (tested elsewhere)
        New-GameCopy $lab
        Assert-That ((Get-Content -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker.exe') -Raw).Trim() -eq 'owner exe') 'the copy was not made'
        Assert-GameCopy $lab  # the new copy's own completion record qualifies it
        Assert-That (-not (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\OwnerMod'))) 'the owner Mods were copied'
    }

    Test-Case 'run directories are never reused; a pre-existing shared fixture file is never written' {
        param($lab)
        $profile = Join-Path $lab.Profiles 'reused-run'
        New-Item -ItemType Directory -Force -Path (Join-Path $profile 'Saved Games') | Out-Null
        $shared = Join-Path $profile 'Saved Games\Manual_1_FLIGHT_FIXTURE.zks'
        New-Item -ItemType HardLink -Path $shared -Target (Join-Path $lab.OwnerData 'Saved Games\Manual_1.zks') | Out-Null
        Assert-Throws { New-RunDirectory $lab $profile 'Run profile' @('Saved Games') } 'never reused' 'a reused profile'
        Assert-That ((Get-Content -LiteralPath (Join-Path $lab.OwnerData 'Saved Games\Manual_1.zks') -Raw).Trim() -eq 'owner save') 'the owner stand-in changed'
        $fresh = Join-Path $lab.Profiles 'fresh-run'
        New-RunDirectory $lab $fresh 'Run profile' @('Saved Games')
        Assert-That (Test-Path -LiteralPath (Join-Path $fresh 'Saved Games')) 'a fresh profile was not created'
        Assert-Throws { New-RunDirectory $lab (Join-Path $root 'elsewhere\run') 'Run profile' } 'inside the lab' 'a run directory outside the lab'
    }

    Test-Case 'the launcher checks the loader baseline before it declares anything staged' {
        param($lab)
        $launcher = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\..\scripts\runtime\Invoke-NativeScenario.ps1') -Raw
        $check = $launcher.IndexOf('Assert-ParamsBaseline $lab')
        $journal = $launcher.IndexOf('Write-JournalAtomic $lab $journal')
        $staged = $launcher.IndexOf("`$journal.phase = 'staged'")
        Assert-That ($check -gt 0 -and $check -lt $journal -and $check -lt $staged) 'the baseline check does not precede the journal and staging'
        Remove-Item -LiteralPath $lab.ParamsBaseline -Force
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt') -Value 'untouched'
        Assert-Throws { Assert-ParamsBaseline $lab } 'No loader-settings baseline' 'a missing baseline'
        Assert-That (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt')) 'the copy changed'
        Assert-That (-not (Test-JournalPresent $lab)) 'a journal was written'
    }

    Test-Case 'a run stranded without its loader baseline is recovered under supervision and the next run restores settings' {
        param($lab)
        $journal = New-StagedRun $lab 'stranded'
        Remove-Item -LiteralPath $lab.ParamsBaseline -Force
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml') -Value '<Param><CheckUpdates>1</CheckUpdates><ModParams><Mod Id="X" /></ModParams></Param>'
        Assert-Throws { Invoke-Recovery $lab } 'No loader-settings baseline' 'recovery without the baseline'
        Assert-That (Test-JournalPresent $lab) 'the journal was lost'
        $record = Read-ReservationRecord $lab.Reservation
        Assert-That ($record -and $record.runId -like '*-recovery') 'the failed recovery released the reservation over the unresolved run'
        # Stand-in for the failed recovery's process having exited before the supervised retry.
        Assert-That ((Get-ReservationTransaction $record) -eq 'stranded') 'the failed recovery did not carry the original transaction'
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) $record.holderStartUtc $record.runId $lab.Root 'recovery' 'stranded'
        $message = Invoke-Recovery $lab -ReestablishParamsBaseline
        Assert-That ($message -like '*Recovered run stranded*') "unexpected recovery result: $message"
        Assert-That (-not (Test-JournalPresent $lab) -and -not (Test-Path -LiteralPath $lab.Lock)) 'journal or lock kept'
        [xml] $baseline = Get-Content -LiteralPath $lab.ParamsBaseline -Raw
        Assert-That ($baseline.Param.CheckUpdates -eq '0' -and $baseline.Param.ShowOnStart -eq '0' -and -not $baseline.Param.SelectSingleNode('ModParams').HasChildNodes) 'the re-established baseline is not prepared'
        $next = New-StagedRun $lab 'next'
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml') -Value '<Param><ModParams><Mod Id="KingmakerFlight" /></ModParams></Param>'
        $record = Complete-Restoration $lab $next
        Assert-That ($record.clean -and $record.copy_params_restored) 'the next run did not restore the settings'
    }

    Test-Case 'a hard-linked copy executable is refused' {
        param($lab)
        $exe = Join-Path $lab.GameCopy 'Kingmaker.exe'
        Remove-Item -LiteralPath $exe -Force
        New-Item -ItemType HardLink -Path $exe -Target (Join-Path $lab.OwnerInstall 'Kingmaker.exe') | Out-Null
        Assert-Throws { Assert-GameCopy $lab } 'hard-linked' 'a hard-linked exe'
    }

    # --- inventories and restoration -------------------------------------------------------------------------------
    Test-Case 'a registry value difference is detected exactly' {
        param($lab)
        $before = Get-OwnerStateInventory $lab
        Set-ItemProperty -Path ('HKCU:\Software\' + $registryName) -Name 'Screenmanager Resolution Width' -Value 1600
        $differences = Compare-Inventory $before (Get-OwnerStateInventory $lab)
        Assert-That ($differences.Count -eq 2 -and @($differences | Where-Object { $_ -like 'owner_registry: removed *dword:00000780*' }).Count -eq 1 -and @($differences | Where-Object { $_ -like 'owner_registry: added *dword:00000640*' }).Count -eq 1) "unexpected differences: $($differences -join '; ')"
    }

    Test-Case 'reordered or duplicated lines are differences' {
        param($lab)
        $a = [ordered]@{ k = [string[]] @('x', 'y') }
        Assert-That ((Compare-Inventory $a ([ordered]@{ k = [string[]] @('y', 'x') })).Count -eq 1) 'reordering missed'
        Assert-That ((Compare-Inventory $a ([ordered]@{ k = [string[]] @('x', 'y', 'y') })).Count -eq 1) 'duplicate missed'
        Assert-That ((Compare-Inventory $a ([ordered]@{ k = [string[]] @('x', 'y') })).Count -eq 0) 'identical lists differed'
    }

    Test-Case 'a retired scenario is not run by the gate' {
        param($lab)
        Assert-That (-not (Test-GateScenario 's13-fly-realtime-open')) 'the retired forced-grounding real-time scenario is still admitted'
        Assert-That (Test-GateScenario 's16-realtime-spell-open') 'its replacement is not admitted'
    }

    Test-Case 'the preflight counts inventory differences correctly' {
        param($lab)
        $a = [ordered]@{ k = [string[]] @('x', 'y') }
        Assert-That (Test-InventoryUnchanged $a ([ordered]@{ k = [string[]] @('x', 'y') })) 'identical inventories reported as changed'
        Assert-That (-not (Test-InventoryUnchanged $a ([ordered]@{ k = [string[]] @('x') }))) 'a removed line was missed'
        $preflight = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '..\..\scripts\runtime\Test-NativePreflight.ps1')
        Assert-That ($preflight -notmatch '@\(Compare-Inventory') 'the preflight wraps Compare-Inventory in @(), which always counts one'
        Assert-That ($preflight -match 'Test-InventoryUnchanged \$old \$end' -and $preflight -match 'Test-InventoryUnchanged \$a \$z') 'the preflight no longer compares both inventories'
        # R29 (b), the owner's choice of 2026-12-26: the preflight accepts a summary or a receipt only, never an empty folder by
        # name; a launcher that stops before staging writes the recovery shortcut's own receipt after the same checks.
        Assert-That ($preflight -notmatch 'Test-RunNeverStaged') 'the preflight still accepts an empty run folder by name'
        Assert-That ($preflight -match 'neither a summary nor a recovery record') 'the preflight no longer refuses a run without a summary or a receipt'
        $launcher = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '..\..\scripts\runtime\Invoke-NativeScenario.ps1')
        Assert-That ($launcher -match '\$journal = New-RunJournal \$lab \$runId' -and $launcher -match 'New-RunDirectories \$lab \$journal' -and $launcher -match 'Complete-UnstagedRun \$lab \$journal') 'the launcher does not write its journal before its directories, or does not close a pre-staging stop with the checked receipt'
        Assert-That ($launcher.IndexOf('New-RunJournal $lab $runId') -lt $launcher.IndexOf('New-RunDirectories $lab $journal')) 'the launcher creates its directories before its journal'
    }

    Test-Case 'round 3 (R3-F4): a launcher stopping after its evidence folder and before its profile and backup leaves a checked receipt or a journal' {
        param($lab)
        # Profile creation fails after the evidence folder exists (its path taken by a file after the journal was written).
        $journal = New-RunJournal $lab 'r29-profile-fails'
        Assert-That ((Read-JournalWithSource $lab).Journal.runId -eq 'r29-profile-fails') 'the journal was not written before the directories'
        Set-Content -LiteralPath $journal.profile -Value 'in the way'
        Assert-Throws { New-RunDirectories $lab $journal } 'already exists' 'profile creation over an existing path'
        Assert-That ((Test-Path -LiteralPath $journal.evidence) -and -not (Test-Path -LiteralPath $journal.backup)) 'the failure did not come after the evidence folder'
        Assert-That ((Complete-UnstagedRun $lab $journal) -eq 'receipt') 'a stop between the evidence folder and the profile left no receipt'
        $receipt = Get-Content -LiteralPath (Join-Path $lab.State 'recovered-r29-profile-fails.json') -Raw | ConvertFrom-Json
        Assert-That ($receipt.journal_source -eq 'launcher' -and $receipt.copy_verified_unstaged -and -not $receipt.launch_recorded -and -not $receipt.baseline_recorded -and $receipt.owner_comparison -like 'unmeasured*') 'the receipt does not record its checks'
        Assert-That (-not (Test-JournalPresent $lab)) 'the journal was kept after its receipt'
        Remove-Item -LiteralPath $journal.profile -Force
        # Backup creation fails: the same.
        $journal = New-RunJournal $lab 'r29-backup-fails'
        Set-Content -LiteralPath $journal.backup -Value 'in the way'
        Assert-Throws { New-RunDirectories $lab $journal } 'already exists' 'backup creation over an existing path'
        Assert-That ((Complete-UnstagedRun $lab $journal) -eq 'receipt') 'a stop before the backup left no receipt'
        Remove-Item -LiteralPath $journal.backup -Force
        # Contradictory evidence is never certified: a launch record, or a staged copy, keeps the journal.
        $journal = New-RunJournal $lab 'r29-launched'
        New-RunDirectories $lab $journal
        Set-Content -LiteralPath (Join-Path $journal.evidence 'request.json') -Value '{}'
        Assert-That ((Complete-UnstagedRun $lab $journal) -eq 'journal kept' -and (Test-JournalPresent $lab)) 'a run with a launch record was certified never staged'
        Assert-That (-not (Test-Path -LiteralPath (Join-Path $lab.State 'recovered-r29-launched.json'))) 'a receipt was written for a launched run'
        Remove-Journal $lab
        $journal = New-RunJournal $lab 'r29-staged'
        New-RunDirectories $lab $journal
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.GameCopy 'Mods\KingmakerFlight') | Out-Null
        Assert-That ((Complete-UnstagedRun $lab $journal) -eq 'journal kept' -and (Test-JournalPresent $lab)) 'a staged copy was certified never staged'
        Remove-Item -LiteralPath (Join-Path $lab.GameCopy 'Mods\KingmakerFlight') -Recurse -Force
        Remove-Journal $lab
        # A run directory that already exists refuses before any journal is written (existing directories are never adopted).
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.Evidence 'r29-existing') | Out-Null
        Assert-Throws { New-RunJournal $lab 'r29-existing' } 'already exists' 'a journal over an existing evidence folder'
        Assert-That (-not (Test-JournalPresent $lab)) 'a journal was written for an existing run folder'
    }

    Test-Case 'save continuity starts from the newest run or a later owner snapshot' {
        param($lab)
        $runEnd = [ordered]@{ owner_profile = [string[]] @('Saved Games\\a.zks|1|1|h1', 'Settings\\x.json|1|1|h2') }
        $baseline = Resolve-SaveBaseline 'run-2' $runEnd $null
        Assert-That ($baseline.Source -eq 'run run-2' -and @($baseline.Saves).Count -eq 1 -and $baseline.Saves[0] -like '*a.zks*') "run baseline wrong: $($baseline.Source) $($baseline.Saves -join ';')"
        $snapshot = [pscustomobject]@{ taken_utc = 't'; after_run = 'run-2'; saves = @('Saved Games\\a.zks|1|1|h1', 'Saved Games\\b.zks|2|2|h3') }
        $baseline = Resolve-SaveBaseline 'run-2' $runEnd $snapshot
        Assert-That ($baseline.Source -eq 'owner snapshot t' -and @($baseline.Saves).Count -eq 2) 'a snapshot taken after the newest run was ignored'
        $baseline = Resolve-SaveBaseline 'run-3' $runEnd $snapshot
        Assert-That ($baseline.Source -eq 'run run-3' -and @($baseline.Saves).Count -eq 1) 'a snapshot older than the newest run was used'
    }

    Test-Case 'a Steam mirror created during the run is a leak' {
        param($lab)
        $journal = New-StagedRun $lab 'mirror'
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.SteamUserdata '222\640820\remote') | Out-Null
        Set-Content -LiteralPath (Join-Path $lab.SteamUserdata '222\640820\remote\Manual_9.zks') -Value 'new'
        $record = Complete-Restoration $lab $journal
        Assert-That ($record.leak -and -not $record.clean) 'the new mirror was not detected'
        Assert-That (@($record.initial_differences | Where-Object { $_ -like 'steam_remote_222: added *Manual_9.zks*' }).Count -eq 1) "unexpected differences: $($record.initial_differences -join '; ')"
    }

    Test-Case 'an unrelated Steam account appearing is not a leak; a new app mirror (even empty) is' {
        param($lab)
        $journal = New-StagedRun $lab 'account'
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.SteamUserdata '333\7\remote') | Out-Null
        $record = Complete-Restoration $lab $journal
        Assert-That ($record.clean -and -not $record.leak) "an unrelated account produced a leak: $($record.initial_differences -join '; ')"
        $journal = New-StagedRun $lab 'empty-mirror'
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.SteamUserdata '444\640820\remote') | Out-Null
        $record = Complete-Restoration $lab $journal
        Assert-That ($record.leak -and @($record.initial_differences | Where-Object { $_ -like 'steam_remote_444: added*' }).Count -eq 1) 'a new empty app mirror was not a leak'
    }

    Test-Case 'an owner file changed while Flight holds a valid reservation is preserved, snapshotted and fails the run' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario' -RunId 'owner-change'
        try {
            $journal = New-StagedRun $lab 'owner-change' -WithBackup
            New-Item -ItemType Directory -Force -Path (Join-Path $lab.GameCopy 'Mods\KingmakerFlight') | Out-Null
            Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml') -Value '<Param><ModParams><Mod Id="KingmakerFlight" Enabled="true" /></ModParams></Param>'
            $ownerLog = Join-Path $lab.OwnerData 'output_log.txt'
            Set-Content -LiteralPath $ownerLog -Value "owner player log`nline written by the owner during the run"
            $changed = Get-Sha256 $ownerLog
            Assert-That (Test-NativeReservationHeld $lab $held.Reservation) 'the reservation is not valid during the test'
            $record = Complete-Restoration $lab $journal -Reservation $held.Reservation
            # The owner's changed bytes survive: Flight wrote nothing over them despite holding the reservation.
            Assert-That ((Get-Sha256 $ownerLog) -eq $changed) 'the changed owner bytes were overwritten'
            Assert-That ($record.leak -and -not $record.clean -and -not $record.owner_matches_baseline -and $record.owner_files_written -eq $false) 'leak or preservation not reported'
            Assert-That (@($record.initial_differences | Where-Object { $_ -like '*output_log.txt*' }).Count -ge 1) "difference not recorded: $($record.initial_differences -join '; ')"
            # The incident and the journal's leak persist.
            $incidentPath = Join-Path $journal.evidence 'restoration-incident.json'
            Assert-That (Test-Path -LiteralPath $incidentPath) 'no incident record'
            Assert-That ((Get-Content -LiteralPath $incidentPath -Raw | ConvertFrom-Json).owner_files_written_by_flight -eq $false) 'incident does not record preservation'
            Assert-That ((Read-Journal $lab).phase -eq 'leak') 'the journal does not record the leak'
            # Snapshot of the changed bytes, the pre-run backup and the difference record are all evidence.
            $difference = Get-Content -LiteralPath (Join-Path $record.owner_snapshot 'owner-difference.json') -Raw | ConvertFrom-Json
            $entry = @($difference.files | Where-Object { $_.file -eq 'output_log.txt' })
            Assert-That ($entry.Count -eq 1 -and $entry[0].after_sha256 -eq $changed -and (Get-Sha256 $entry[0].snapshot) -eq $changed) 'snapshot of the changed bytes missing'
            Assert-That ((@($entry[0].changed_lines) -join "`n") -like '*line written by the owner during the run*') 'changed lines not recorded'
            Assert-That ((Get-Content -LiteralPath (Join-Path $journal.backup 'output_log.txt') -Raw).Trim() -eq 'owner player log') 'the pre-run backup was not kept'
            # Flight-owned cleanup still ran.
            Assert-That ($record.copy_mods_empty -and $record.copy_params_restored) 'Flight-owned cleanup did not complete'
            # The run fails on the owner difference even with otherwise passing scenario results.
            $verdict = Get-RunVerdict 's01a-elevation' $null ([pscustomobject]@{ exit_code = 0 }) ([pscustomobject]$record)
            Assert-That (-not $verdict.passed -and @($verdict.problems) -contains 'restoration was not clean') 'the verdict did not fail on the owner difference'
        }
        finally { try { [void] (Exit-RuntimeLock $lab $held) } catch { } }
        # The unresolved run keeps its reservation; recovery adopts it only once the launcher is gone.
        Assert-That ((Read-ReservationRecord $lab.Reservation).runId -eq 'owner-change') 'the unresolved run released its reservation'
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'owner-change'
        # Unattended recovery preserves the bytes too and keeps the journal; only supervised acceptance removes it.
        Assert-Throws { Invoke-Recovery $lab } 'preserved (not overwritten)' 'unattended recovery of a preserved difference'
        Assert-That ((Get-Sha256 $ownerLog) -eq $changed) 'recovery overwrote the changed owner bytes'
        Assert-That (Test-JournalPresent $lab) 'the journal was removed without acceptance'
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'owner-change'
        $message = Invoke-Recovery $lab -AcceptOwnerDifference
        Assert-That ($message -like '*leak=True*' -and $message -like '*owner_difference_accepted=True*') "accepted recovery: $message"
        Assert-That ((Get-Sha256 $ownerLog) -eq $changed) 'accepted recovery overwrote the changed owner bytes'
        Assert-That (-not (Test-JournalPresent $lab) -and (Test-Path -LiteralPath $incidentPath)) 'journal or incident wrong after acceptance'
    }

    Test-Case 'clean control: an unchanged owner profile under a valid reservation passes restoration' {
        param($lab)
        $held = Enter-RuntimeTransaction $lab 'scenario' -RunId 'owner-clean'
        try {
            $journal = New-StagedRun $lab 'owner-clean' -WithBackup
            $ownerLog = Join-Path $lab.OwnerData 'output_log.txt'
            $original = Get-Sha256 $ownerLog
            $record = Complete-Restoration $lab $journal -Reservation $held.Reservation
            Assert-That ($record.clean -and -not $record.leak -and $record.owner_matches_baseline -and $null -eq $record.owner_snapshot) "clean control not clean: $($record.initial_differences -join '; ')"
            Assert-That ((Get-Sha256 $ownerLog) -eq $original) 'the owner file changed'
            Assert-That (-not (Test-Path -LiteralPath (Join-Path $journal.evidence 'restoration-incident.json'))) 'an incident was recorded for a clean run'
            $verdict = Get-RunVerdict 's01a-elevation' $null ([pscustomobject]@{ exit_code = 0 }) ([pscustomobject]$record)
            Assert-That (@($verdict.problems) -notcontains 'restoration was not clean') 'the clean control failed restoration'
        }
        finally { try { [void] (Exit-RuntimeLock $lab $held) } catch { } }
    }

    Test-Case 'an interrupted journal removal after a leak still recovers the leak and its first incident' {
        param($lab)
        $journal = New-StagedRun $lab 'removal' -WithBackup
        $journal.phase = 'restoring'; Write-JournalAtomic $lab $journal  # the pre-leak generation becomes .bak below
        $ownerLog = Join-Path $lab.OwnerData 'output_log.txt'
        Set-Content -LiteralPath $ownerLog -Value 'written by a test process'
        $changed = Get-Sha256 $ownerLog
        $first = Complete-Restoration $lab $journal
        Assert-That ($first.leak -and -not $first.owner_matches_baseline) 'leak not recorded'
        $incident = Get-Content -LiteralPath (Join-Path $journal.evidence 'restoration-incident.json') -Raw
        # Interrupted removal: only the stale pre-leak generation survives.
        Remove-Item -LiteralPath $lab.Journal -Force
        Assert-That ((Read-Journal $lab).phase -eq 'restoring') 'the surviving generation is not the pre-leak one'
        $message = Invoke-Recovery $lab -AcceptOwnerDifference
        Assert-That ($message -like '*leak=True*') "recovery from the stale generation lost the leak: $message"
        $recovered = Get-Content -LiteralPath (Join-Path $journal.evidence 'restoration-recovered.json') -Raw | ConvertFrom-Json
        Assert-That ($recovered.leak -and (@($recovered.initial_differences) -join ';') -like '*output_log.txt*') 'the recovered record dropped the original difference'
        Assert-That ((Get-Content -LiteralPath (Join-Path $journal.evidence 'restoration-incident.json') -Raw) -eq $incident) 'the first incident was replaced'
        Assert-That ((Get-Sha256 $ownerLog) -eq $changed) 'the changed owner bytes were overwritten'
    }

    Test-Case 'two differences stay in the first incident; later comparisons are recorded separately' {
        param($lab)
        $journal = New-StagedRun $lab 'partial' -WithBackup
        Set-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Value 'written by a test process'
        Set-ItemProperty -Path ('HKCU:\Software\' + $registryName) -Name 'Screenmanager Resolution Width' -Value 1600
        $first = Complete-Restoration $lab $journal
        $keys = { param($list) @(@($list) | ForEach-Object { ($_ -split ':')[0] } | Sort-Object -Unique) }
        Assert-That ($first.leak -and -not $first.owner_matches_baseline -and @(& $keys $first.initial_differences).Count -eq 2 -and @($first.initial_differences).Count -eq 4) "unexpected first record: $($first.initial_differences -join '; ')"
        # The owner (not Flight) puts one value back; the other difference remains.
        Set-ItemProperty -Path ('HKCU:\Software\' + $registryName) -Name 'Screenmanager Resolution Width' -Value 1920
        Assert-Throws { Invoke-Recovery $lab } 'preserved (not overwritten)' 'recovery with a remaining difference'
        $incident = Get-Content -LiteralPath (Join-Path $journal.evidence 'restoration-incident.json') -Raw | ConvertFrom-Json
        Assert-That (@($incident.initial_differences).Count -eq 4 -and @(& $keys $incident.initial_differences).Count -eq 2) 'the first incident lost a difference'
        $remainders = @(Get-ChildItem -LiteralPath $journal.evidence -Filter 'restoration-differences-*.json')
        Assert-That ($remainders.Count -ge 2) 'later comparisons were not recorded separately'
        $recovered = Get-Content -LiteralPath (Join-Path $journal.evidence 'restoration-recovered.json') -Raw | ConvertFrom-Json
        Assert-That (@(& $keys $recovered.remaining_differences).Count -eq 1 -and @($recovered.initial_differences).Count -eq 4) 'the remainder was not recorded separately from the first incident'
        Assert-That ((Read-Journal $lab).leak.initial_differences.Count -eq 4) 'the journal replaced the first incident'
    }

    Test-Case 'an interruption after the snapshot keeps the leak and the owner bytes for recovery' {
        param($lab)
        $journal = New-StagedRun $lab 'interrupted' -WithBackup
        $ownerLog = Join-Path $lab.OwnerData 'output_log.txt'
        Set-Content -LiteralPath $ownerLog -Value 'written by a test process'
        $changed = Get-Sha256 $ownerLog
        Assert-Throws { Complete-Restoration $lab $journal -FailAfterSnapshot } 'interrupted after the owner snapshot' 'the interrupted restoration'
        Assert-That ((Read-Journal $lab).phase -eq 'leak') 'the leak was not persisted before the interruption'
        # The owner later puts the exact file back themselves: a fresh comparison is clean, the first incident still counts.
        $saved = Get-Item -LiteralPath (Join-Path $journal.backup 'output_log.txt')
        Copy-Item -LiteralPath $saved.FullName -Destination $ownerLog -Force
        (Get-Item -LiteralPath $ownerLog).LastWriteTimeUtc = $saved.LastWriteTimeUtc
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*leak=True*') "recovery lost the leak: $message"
        $recovered = Get-Content -LiteralPath (Join-Path $journal.evidence 'restoration-recovered.json') -Raw | ConvertFrom-Json
        Assert-That ($recovered.leak -and @($recovered.initial_differences).Count -gt 0 -and $recovered.owner_matches_baseline) 'the recovered record dropped the original difference'
        Assert-That (@(Get-ChildItem -LiteralPath $journal.evidence -Directory -Filter 'owner-snapshot-*').Count -ge 1) 'the snapshot was lost'
    }

    Test-Case 'a new owner save is preserved and keeps the run unresolved' {
        param($lab)
        $journal = New-StagedRun $lab 'unrepaired'
        $save = Join-Path $lab.OwnerData 'Saved Games\Manual_2.zks'
        Set-Content -LiteralPath $save -Value 'a new save'
        $record = Complete-Restoration $lab $journal
        Assert-That ($record.leak -and -not $record.owner_matches_baseline -and @($record.remaining_differences).Count -gt 0) 'difference not retained'
        Assert-That ((Get-Content -LiteralPath $save -Raw).Trim() -eq 'a new save') 'the new owner save was touched'
    }

    Test-Case 'a clean run empties Mods and restores the loader settings' {
        param($lab)
        $journal = New-StagedRun $lab 'clean'
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.GameCopy 'Mods\KingmakerFlight') | Out-Null
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml') -Value '<Param><ModParams><Mod Id="KingmakerFlight" Enabled="false" /></ModParams></Param>'
        $record = Complete-Restoration $lab $journal
        Assert-That ($record.clean -and $record.owner_matches_baseline -and $record.copy_mods_empty -and $record.copy_params_restored -and -not $record.leak) "clean run not clean: $($record.initial_differences -join '; ')"
        Assert-That ((Get-Sha256 (Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml')) -eq (Get-Sha256 $lab.ParamsBaseline)) 'loader settings not restored'
    }

    # --- round-1 (DATA) evidence -----------------------------------------------------------------------------------
    Test-Case 'recovery leaves an unrecognized lock, a mismatched run and a live launcher untouched; a corroborated abandoned run recovers' {
        param($lab)
        [void] (New-StagedRun $lab 'abandoned1')
        Set-Content -LiteralPath $lab.Lock -Value 'not a flight lock'
        $bytes = Get-Sha256 $lab.Lock
        Assert-Throws { Invoke-Recovery $lab } 'not a recognizable Flight transaction lock' 'an unrecognized lock'
        Assert-That ((Get-Sha256 $lab.Lock) -eq $bytes -and (Test-JournalPresent $lab) -and -not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) 'an unrecognized lock was adopted or changed'

        Set-Content -LiteralPath $lab.Lock -Value (@{ purpose = 'scenario'; runId = 'someone-else'; pid = (Get-DeadProcessId); reservation = 'x' } | ConvertTo-Json -Compress)
        $bytes = Get-Sha256 $lab.Lock
        Assert-Throws { Invoke-Recovery $lab } 'the journal names run abandoned1' 'a lock of another run'
        Assert-That ((Get-Sha256 $lab.Lock) -eq $bytes -and (Test-JournalPresent $lab)) 'a mismatched lock or its journal changed'
        Remove-Item -LiteralPath $lab.Lock -Force

        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'another-run'
        $record = Get-Sha256 $lab.Reservation.RecordPath
        Assert-Throws { Invoke-Recovery $lab } 'the journal names run abandoned1' 'a reservation of another run'
        Assert-That ((Get-Sha256 $lab.Reservation.RecordPath) -eq $record) 'a mismatched reservation was changed'

        $journal = Read-Journal $lab
        Set-JournalValue $journal 'launcherPid' $PID; Write-JournalAtomic $lab $journal
        Remove-Item -LiteralPath $lab.Reservation.RecordPath -Force
        Assert-Throws { Invoke-Recovery $lab } 'still runs' 'a live launcher'
        Assert-That (Test-JournalPresent $lab) 'the live run''s journal was removed'

        # Corroborated: lock, journal and reservation name the same abandoned run, and its launcher is gone.
        $dead = Get-DeadProcessId
        Set-JournalValue $journal 'launcherPid' $dead; Write-JournalAtomic $lab $journal
        Set-ReservationRecord $lab 'KingmakerFlight' $dead '2020-01-01T00:00:00.0000000Z' 'abandoned1'
        $token = (Read-ReservationRecord $lab.Reservation).token
        Set-Content -LiteralPath $lab.Lock -Value (@{ purpose = 'scenario abandoned1'; runId = 'abandoned1'; pid = $dead; reservation = $token } | ConvertTo-Json -Compress)
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*Recovered run abandoned1*') "a corroborated abandoned run did not recover: $message"
        Assert-That (-not (Test-JournalPresent $lab) -and -not (Test-Path -LiteralPath $lab.Lock) -and -not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) 'the recovered run left state behind'
    }

    Test-Case 'recovery refuses a journal naming another evidence directory or a hard-linked output leaf' {
        param($lab)
        $owner = Join-Path $lab.OwnerData 'output_log.txt'
        $ownerHash = Get-Sha256 $owner
        $journal = New-StagedRun $lab 'misdirected'
        Set-JournalValue $journal 'evidence' (Join-Path $lab.Evidence 'some-other-run'); Write-JournalAtomic $lab $journal
        Assert-Throws { Invoke-Recovery $lab } 'is not this lab''s directory for run misdirected' 'a misdirected evidence directory'
        Assert-That ((Test-JournalPresent $lab) -and (Get-Sha256 $owner) -eq $ownerHash) 'the journal or owner bytes changed'
        Remove-Journal $lab

        $journal = New-StagedRun $lab 'shared-leaf'
        $outside = Join-Path $root 'outside-target.json'
        Set-Content -LiteralPath $outside -Value 'not evidence'
        $outsideHash = Get-Sha256 $outside
        New-Item -ItemType HardLink -Path (Join-Path $journal.evidence 'owner-inventory-after.json') -Target $outside | Out-Null
        Assert-Throws { Invoke-Recovery $lab } 'hard-linked' 'a hard-linked evidence leaf'
        Assert-That ((Get-Sha256 $outside) -eq $outsideHash -and (Test-JournalPresent $lab) -and (Test-Path -LiteralPath (Join-Path $journal.evidence 'owner-inventory-before.json'))) 'the shared leaf, prior evidence or journal changed'
    }

    Test-Case 'byte changes that keep size and timestamp are differences in large profile files and installation-root files' {
        param($lab)
        $big = Join-Path $lab.OwnerData 'big.dat'
        [IO.File]::WriteAllBytes($big, (New-Object byte[] (2MB)))
        $root2 = Join-Path $lab.OwnerInstall 'UnityPlayer.dll'
        Set-Content -LiteralPath $root2 -Value 'player bytes A'
        $control = New-StagedRun $lab 'unchanged-control'
        Assert-That ((Complete-Restoration $lab $control).clean) 'an unchanged control was not clean'
        Remove-Journal $lab
        $journal = New-StagedRun $lab 'same-size'
        foreach ($file in @($big, $root2)) {
            $stamp = (Get-Item -LiteralPath $file).LastWriteTimeUtc
            $bytes = [IO.File]::ReadAllBytes($file); $bytes[1] = $bytes[1] -bxor 0x55; [IO.File]::WriteAllBytes($file, $bytes)
            (Get-Item -LiteralPath $file).LastWriteTimeUtc = $stamp
        }
        $changedBig = Get-Sha256 $big; $changedRoot = Get-Sha256 $root2
        $record = Complete-Restoration $lab $journal
        Assert-That ($record.leak -and -not $record.clean) 'a same-size, same-timestamp change was not a leak'
        Assert-That (@($record.initial_differences | Where-Object { $_ -like 'owner_profile: added ''big.dat*' }).Count -eq 1 -and @($record.initial_differences | Where-Object { $_ -like 'owner_install_root: added ''UnityPlayer.dll*' }).Count -eq 1) "differences: $($record.initial_differences -join '; ')"
        Assert-That ((Get-Sha256 $big) -eq $changedBig -and (Get-Sha256 $root2) -eq $changedRoot) 'changed owner bytes were not preserved'
        Assert-That (Test-Path -LiteralPath (Join-Path $journal.evidence 'restoration-incident.json')) 'no incident evidence'
    }

    Test-Case 'every original difference stays inspectable: two changed files with one reverted, a same-named owner file, an inventory-phase incident' {
        param($lab)
        $journal = New-StagedRun $lab 'two-files' -WithBackup
        $log = Join-Path $lab.OwnerData 'output_log.txt'
        $named = Join-Path $lab.OwnerData 'owner-difference.json'
        Set-Content -LiteralPath $log -Value 'changed log'
        Set-Content -LiteralPath $named -Value '{"owner":"file with the metadata name"}'
        $first = Complete-Restoration $lab $journal
        $snapshot = $first.owner_snapshot
        Assert-That ((Get-Sha256 (Join-Path $snapshot 'files\owner-difference.json')) -eq (Get-Sha256 $named)) 'the same-named owner file was not snapshotted byte-exact'
        Assert-That ((Get-Content -LiteralPath (Join-Path $snapshot 'owner-difference.json') -Raw | ConvertFrom-Json).owner_files_written -eq $false) 'the snapshot metadata was overwritten by the owner file'
        # The owner restores one file exactly; recovery must still show both original differences.
        $saved = Get-Item -LiteralPath (Join-Path $journal.backup 'output_log.txt')
        Copy-Item -LiteralPath $saved.FullName -Destination $log -Force; (Get-Item -LiteralPath $log).LastWriteTimeUtc = $saved.LastWriteTimeUtc
        Assert-Throws { Invoke-Recovery $lab } 'preserved (not overwritten)' 'recovery with one difference left'
        $incident = Get-Content -LiteralPath (Join-Path $journal.evidence 'restoration-incident.json') -Raw | ConvertFrom-Json
        Assert-That (@($incident.initial_differences | Where-Object { $_ -like '*output_log.txt*' }).Count -eq 2 -and @($incident.initial_differences | Where-Object { $_ -like '*owner-difference.json*' }).Count -ge 1) 'an original difference was lost'
        Remove-Journal $lab
        if (Test-Path -LiteralPath $lab.Reservation.RecordPath) { Remove-Item -LiteralPath $lab.Reservation.RecordPath -Force }

        # An inventory-phase journal whose run recorded an incident is never shortcut.
        $evidence = Join-Path $lab.Evidence 'inventory-incident'
        New-Item -ItemType Directory -Force -Path $evidence | Out-Null
        Write-JsonFile (Join-Path $evidence 'restoration-incident.json') ([ordered]@{ kind = 'stand-in'; initial_differences = @('owner_profile: added ''x''') })
        Write-JournalAtomic $lab ([ordered]@{ runId = 'inventory-incident'; phase = 'inventory'; evidence = $evidence; backup = $null })
        Assert-Throws { Invoke-Recovery $lab } 'recorded owner-state incident' 'an inventory-phase shortcut over an incident'
        Assert-That (Test-JournalPresent $lab) 'the journal was removed'
        if (Test-Path -LiteralPath $lab.Reservation.RecordPath) { Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'x' $lab.Root 'recovery' 'inventory-incident' }
        $message = Invoke-Recovery $lab -AcceptOwnerDifference
        Assert-That ($message -like '*leak=True*') "the accepted recovery lost the incident: $message"
    }

    Test-Case 'a copy without a completion record is refused before mutation; only a validated complete copy is reusable' {
        param($lab)
        Remove-Item -LiteralPath $lab.CopyComplete -Force
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt') -Value 'untouched'
        Assert-Throws { Clear-CopyMods $lab } 'no completion record' 'clearing Mods of an unrecorded copy'
        Assert-That (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt')) 'an unrecorded copy was changed'
        # The executable and identity files exist, but a later asset is missing: an interrupted copy.
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker.exe') -Value 'owner exe'
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.OwnerInstall 'Kingmaker_Data') | Out-Null
        Set-Content -LiteralPath (Join-Path $lab.OwnerInstall 'Kingmaker_Data\resources.assets') -Value 'asset'
        Assert-Throws { Approve-ExistingCopy $lab } 'incomplete' 'validating an interrupted copy'
        Assert-That (-not (Test-Path -LiteralPath $lab.CopyComplete)) 'an interrupted copy was recorded complete'
        Copy-Item -LiteralPath (Join-Path $lab.OwnerInstall 'Kingmaker_Data\resources.assets') -Destination (Join-Path $lab.GameCopy 'Kingmaker_Data')
        Assert-That ((Approve-ExistingCopy $lab) -like 'Existing copy validated*') 'a complete copy was not validated'
        Assert-GameCopy $lab
        Clear-CopyMods $lab
        Assert-That (-not (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt'))) 'the validated copy was not usable'
    }

    Test-Case 'a Unity test profile redirected into the owner profile is refused before launch and the owner tree is unchanged' {
        param($lab)
        [void] (Assert-TestProfileDestination $lab)  # absent test profile: allowed
        $before = Get-TreeManifest $lab.OwnerData
        New-Junction (Split-Path -Parent $lab.TestData) (Split-Path -Parent $lab.OwnerData)
        Assert-Throws { Assert-TestProfileDestination $lab } 'link or junction' 'a junctioned test company directory'
        [IO.Directory]::Delete((Split-Path -Parent $lab.TestData), $false)  # removes the junction itself, never its target
        $changes = Compare-Inventory ([ordered]@{ p = $before }) ([ordered]@{ p = (Get-TreeManifest $lab.OwnerData) })
        Assert-That ($changes.Count -eq 0) "the owner tree changed: $($changes -join '; ')"
    }

    Test-Case 'contention that clears during the restoration wait still fails the run; release is recorded at release time' {
        param($lab)
        $journal = New-StagedRun $lab 'late-contender'
        $process = Start-Process -FilePath $standIn -ArgumentList @('-n', '3', '127.0.0.1') -WindowStyle Hidden -PassThru
        $contenders.Add($process)
        Start-Sleep -Milliseconds 300
        $record = Complete-Restoration $lab $journal
        Assert-That ($process.HasExited -and @($record.contention_during_restoration).Count -ge 1 -and -not $record.clean) 'contention during the wait was not recorded'
        $verdict = Get-RunVerdict 's01a-teardown' $null ([pscustomobject]@{ exit_code = 0 }) ([pscustomobject]$record)
        Assert-That (-not $verdict.passed) 'a run with contention during restoration passed'
        Remove-Journal $lab
        # Flight's own launched game still exiting is waited for, not counted as contention.
        $journal = New-StagedRun $lab 'own-game-exiting'
        $ownGame = Start-Process -FilePath $standIn -ArgumentList @('-n', '3', '127.0.0.1') -WindowStyle Hidden -PassThru
        $contenders.Add($ownGame)
        $journal.pid = $ownGame.Id; $journal.gameStartUtc = $ownGame.StartTime.ToUniversalTime().ToString('o'); Write-JournalAtomic $lab $journal
        $record = Complete-Restoration $lab $journal
        Assert-That ($ownGame.HasExited -and @($record.contention_during_restoration).Count -eq 0 -and $record.clean) "the run's own exiting game counted as contention: $($record.contention_during_restoration -join '; ')"
        Remove-Journal $lab
        $first = Enter-RuntimeTransaction $lab 'scenario' -RunId 'first'
        $released = Exit-RuntimeLock $lab $first
        $second = Enter-RuntimeTransaction $lab 'scenario' -RunId 'second'
        try { Assert-That ($released.flight_lock_released -and $released.reservation -eq 'released' -and (Test-Path -LiteralPath $lab.Lock)) 'the release record was not decided at release time' }
        finally { [void] (Exit-RuntimeLock $lab $second) }
    }

    Test-Case 'launch arguments keep a lab path with spaces as one request argument' {
        param($lab)
        $spaced = Join-Path $root 'lab with space\evidence\native\run 1'
        New-Item -ItemType Directory -Force -Path $spaced | Out-Null
        $request = Join-Path $spaced 'request.json'
        $echo = Join-Path $root 'echo-args.ps1'
        $out = Join-Path $root 'received.txt'
        Set-Content -LiteralPath $echo -Value ('$args | Set-Content -LiteralPath ''' + $out + '''')
        $process = Start-Process -FilePath 'powershell.exe' -ArgumentList (@('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', ('"' + $echo + '"')) + (Get-GameLaunchArguments $spaced $request)) -WindowStyle Hidden -PassThru -Wait
        $received = @(Get-Content -LiteralPath $out)
        Assert-That ($received -contains ('-kmfRequest=' + $request)) "the request argument was split: $($received -join ' | ')"
        $i = [array]::IndexOf($received, '-logFile')
        Assert-That ($i -ge 0 -and $received[$i + 1] -eq (Join-Path $spaced 'player.log')) "the log argument was split: $($received -join ' | ')"
    }

    Test-Case 'the real entry scripts refuse while a separate-process contender holds the reservation, then admit and release' {
        param($lab)
        # A disposable Flight checkout (path with a space, inside the temporary folder) whose scripts are the real ones,
        # given a disposable reservation and contention set through the self-test overrides that Get-LabPaths honours only
        # for lab roots inside the temporary folder. A separate-process contender holds that reservation.
        $entryLab = Join-Path $root 'entry lab'
        $repo = Join-Path $entryLab 'repo\KingmakerFlight'
        New-Item -ItemType Directory -Force -Path $repo | Out-Null
        foreach ($item in @('scripts', 'references', 'Info.json')) { Copy-Item -LiteralPath (Join-Path (Get-RepositoryRoot) $item) -Destination $repo -Recurse }
        $convention = [pscustomobject]@{ MutexName = 'Global\KingmakerNativeTest.EntrySelfTest.' + [guid]::NewGuid().ToString('N'); RecordPath = Join-Path $root 'entry-programdata\KingmakerNativeTest\reservation.v1.json' }
        $signals = Join-Path $root 'entry-signals'
        New-Item -ItemType Directory -Force -Path $signals | Out-Null
        $contenderLab = New-FakeLab 'entry-contender'
        $contenderLab.Reservation = $convention
        $saved = @{}
        foreach ($name in @('KMF_SELFTEST_RESERVATION_MUTEX', 'KMF_SELFTEST_RESERVATION_RECORD', 'KMF_SELFTEST_PROCESS_NAMES', 'KMF_SELFTEST_FOREIGN_LOCKS', 'KMF_SELFTEST_TOKEN')) { $saved[$name] = [Environment]::GetEnvironmentVariable($name) }
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_RESERVATION_MUTEX', $convention.MutexName)
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_RESERVATION_RECORD', $convention.RecordPath)
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_PROCESS_NAMES', $standInName)
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_FOREIGN_LOCKS', '')
        $token = [guid]::NewGuid().ToString('N')
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_TOKEN', $token)
        Set-Content -LiteralPath (Join-Path $entryLab 'selftest-overrides.token') -Value $token
        try {
            $contender = Start-ReservationContender $contenderLab 'holder' $signals
            $until = (Get-Date).AddSeconds(60)
            while (-not (Test-Path -LiteralPath (Join-Path $signals 'holder.prepare')) -and (Get-Date) -lt $until) { Start-Sleep -Milliseconds 100 }
            try {
                Assert-That (Test-Path -LiteralPath (Join-Path $signals 'holder.prepare')) 'the contender did not take the reservation'
                $entries = @(
                    @{ name = 'Initialize-GameCopy'; args = @('-File', (Join-Path $repo 'scripts\runtime\Initialize-GameCopy.ps1')) },
                    @{ name = 'recovery'; args = @('-File', (Join-Path $repo 'scripts\runtime\Invoke-NativeScenario.ps1'), '-RecoverOnly') },
                    @{ name = 'scenario'; args = @('-File', (Join-Path $repo 'scripts\runtime\Invoke-NativeScenario.ps1'), '-Scenario', 's01a-elevation') })
                foreach ($entry in $entries) {
                    $output = Invoke-EntryScript $entry.args
                    Assert-That ($output -notlike '*exit=0' -and $output -like '*reserved by KingmakerFlight run contender-holder*') "$($entry.name) was not refused by the holder: $output"
                }
                Assert-That (-not (Test-Path -LiteralPath (Join-Path $entryLab 'runtime-state\flight-runtime.lock')) -and -not (Test-Path -LiteralPath (Join-Path $entryLab 'evidence')) -and -not (Test-Path -LiteralPath (Join-Path $entryLab 'game-copy'))) 'a refused entry script mutated its lab'
                Assert-That (Test-Path -LiteralPath (Join-Path $contenderLab.GameCopy 'Mods\holder.prepare')) 'the holder''s mutation section was disturbed'
            }
            finally {
                foreach ($phase in @('prepare', 'run', 'restore')) { Set-Content -LiteralPath (Join-Path $signals "holder.$phase.go") -Value go }
                [void] $contender.WaitForExit(60000)
            }
            Assert-That ((Test-Path -LiteralPath (Join-Path $signals 'holder.released')) -and -not (Test-Path -LiteralPath $convention.RecordPath)) 'the contender did not release'
            # Admission and release through the same scripts once the reservation is free.
            $initialize = Invoke-EntryScript @('-File', (Join-Path $repo 'scripts\runtime\Initialize-GameCopy.ps1'))
            $recovery = Invoke-EntryScript @('-File', (Join-Path $repo 'scripts\runtime\Invoke-NativeScenario.ps1'), '-RecoverOnly')
            $scenario = Invoke-EntryScript @('-File', (Join-Path $repo 'scripts\runtime\Invoke-NativeScenario.ps1'), '-Scenario', 's01a-elevation')
            Assert-That ($initialize -like '*No game copy at*') "Initialize-GameCopy was not admitted: $initialize"
            Assert-That ($recovery -like '*No interrupted run.*') "recovery was not admitted: $recovery"
            Assert-That ($scenario -like '*Self-test overrides are active*' -and $scenario -notlike '*reserved by*') "the scenario entry was not admitted (or would have launched): $scenario"
            # Under the private convention every owner resource is a stand-in inside the disposable lab (R3-F4).
            $ownerProbe = Join-Path $root 'probe-owner.ps1'
            $probeBody = @'
. '{0}'
$p = Get-LabPaths
"selftest=$([bool] (Get-OptionalValue $p @('SelfTestOverrides')))"
foreach ($n in @('OwnerInstall', 'OwnerData', 'TestData', 'SteamUserdata')) {{ "$n=$($p.$n)" }}
"OwnerRegistry=$($p.OwnerRegistry)"
'@ -f (Join-Path $repo 'scripts\runtime\FlightLab.Common.ps1')
            Set-Content -LiteralPath $ownerProbe -Value $probeBody
            $owners = Invoke-EntryScript @('-File', $ownerProbe)
            Assert-That ($owners -like '*selftest=True*') "the token-bearing checkout did not take the private convention: $owners"
            $ownerLines = @($owners -split "`r?`n" | Where-Object { $_ -match '^(OwnerInstall|OwnerData|TestData|SteamUserdata)=' })
            Assert-That ($ownerLines.Count -eq 4) "the owner probe did not report every resource: $owners"
            foreach ($line in $ownerLines) {
                Assert-That ((Test-PathInside ($line -replace '^[^=]+=', '') $entryLab)) "an owner resource is outside the disposable lab under the private convention: $line"
            }
            Assert-That ($owners -like '*OwnerRegistry=HKCU\Software\KMFlightSelfTest\*') "the owner registry key is not a stand-in under the private convention: $owners"
            # A launch-capable temporary checkout without the token keeps the production convention, overrides set or not.
            $plainLab = Join-Path $root 'plain lab'; $plainRepo = Join-Path $plainLab 'repo\KingmakerFlight'
            New-Item -ItemType Directory -Force -Path $plainRepo | Out-Null
            Copy-Item -LiteralPath (Join-Path (Get-RepositoryRoot) 'scripts') -Destination $plainRepo -Recurse
            $probe = Join-Path $root 'probe-convention.ps1'
            Set-Content -LiteralPath $probe -Value ('. ''' + (Join-Path $plainRepo 'scripts\runtime\FlightLab.Common.ps1') + '''; (Get-LabPaths).Reservation.MutexName')
            $plain = Invoke-EntryScript @('-File', $probe)
            Assert-That ($plain -like '*Global\KingmakerNativeTest.Reservation.v1*') "a temporary checkout without the token did not keep production admission: $plain"
            Assert-That (-not (Test-Path -LiteralPath $convention.RecordPath) -and -not (Test-Path -LiteralPath (Join-Path $entryLab 'runtime-state\flight-runtime.lock')) -and -not (Test-Path -LiteralPath (Join-Path $entryLab 'runtime-state\active-run.json'))) 'an entry script kept the reservation, lock or a journal'
            # The overrides are ignored for a lab outside the temporary folder (production checkouts).
            Assert-That ((Get-LabPaths).Reservation.MutexName -eq 'Global\KingmakerNativeTest.Reservation.v1') 'the production checkout honoured a self-test override'
        }
        finally { foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) } }
    }

    Test-Case 'a completion record never qualifies a replaced copy; a reservation of another transaction is never adopted' {
        param($lab)
        Assert-GameCopy $lab
        $record = Get-Content -LiteralPath $lab.CopyComplete -Raw
        # A replacement copy (new directory object, new executable) under the same path inherits nothing.
        Remove-Item -LiteralPath $lab.GameCopy -Recurse -Force
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager'), (Join-Path $lab.GameCopy 'Mods') | Out-Null
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker.exe') -Value 'copy exe'
        Set-Content -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt') -Value 'untouched'
        Assert-Throws { Clear-CopyMods $lab } 'stale, unreadable or describes another copy' 'a stale completion record'
        Assert-That ((Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\marker.txt')) -and (Get-Content -LiteralPath $lab.CopyComplete -Raw) -eq $record) 'the stale record or the copy changed'
        Set-Content -LiteralPath $lab.CopyComplete -Value 'not json'
        Assert-Throws { Assert-GameCopy $lab } 'stale, unreadable' 'an unreadable completion record'

        # Reservation adoption is bound to the transaction being recovered.
        [void] (New-StagedRun $lab 'journal-run')
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'recovery-of-other' $lab.Root 'recovery' 'some-other-run'
        $bytes = Get-Sha256 $lab.Reservation.RecordPath
        Assert-Throws { Invoke-Recovery $lab } 'the journal names run journal-run' 'a recovery record of another transaction'
        Assert-That ((Get-Sha256 $lab.Reservation.RecordPath) -eq $bytes -and (Test-JournalPresent $lab)) 'the unrelated record or the journal changed'
        Assert-Throws { Enter-NativeReservation $lab 'r' 'recovery' -Recovery -TransactionRunId 'journal-run' } 'belongs to transaction some-other-run' 'adoption under the mutex'
        Assert-That ((Get-Sha256 $lab.Reservation.RecordPath) -eq $bytes) 'adoption under the mutex replaced the record'
    }

    Test-Case 'an unexplained journal generation is preserved; unreadable observations are differences; contention during the exit wait is kept' {
        param($lab)
        $journal = New-StagedRun $lab 'tmp-left'
        Set-Content -LiteralPath ($lab.Journal + '.tmp') -Value 'unexplained'
        Assert-Throws { Write-JournalAtomic $lab $journal } 'unexplained journal generation' 'a write over an unexplained temporary journal'
        Assert-That ((Get-Content -LiteralPath ($lab.Journal + '.tmp') -Raw).Trim() -eq 'unexplained') 'the unexplained generation was overwritten'
        Remove-Item -LiteralPath ($lab.Journal + '.tmp') -Force
        $d = Compare-Inventory ([ordered]@{ owner_registry = [string[]] @('<unreadable>') }) ([ordered]@{ owner_registry = [string[]] @('<unreadable>') })
        Assert-That ($d.Count -ge 1 -and $d[0] -like '*unreadable*') 'an unreadable observation compared equal to itself'
        Assert-That ((Get-RegistryExport ('HKCU\Software\KMFlightSelfTest\absent-' + [guid]::NewGuid().ToString('N')))[0] -eq '<absent>') 'a missing key is not <absent>'
        $game = Start-Process -FilePath $standIn -ArgumentList @('-n', '4', '127.0.0.1') -WindowStyle Hidden -PassThru
        $contenders.Add($game)
        Start-Sleep -Milliseconds 300
        $other = Start-Contender
        $exit = [ordered]@{ contention = $null }
        Wait-GameExit $lab $game $null $exit 20
        Assert-That ($game.HasExited -and $exit.contention -like "*process $standInName ($($other.Id))*") "contention during the exit wait was not kept: $($exit.contention)"
    }

    Test-Case 'the first incident keeps the complete first inventory and the snapshot describes the captured bytes' {
        param($lab)
        $journal = New-StagedRun $lab 'first-inventory' -WithBackup
        Set-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Value 'owner change one'
        $first = Complete-Restoration $lab $journal
        $inventory = Join-Path $journal.evidence 'restoration-incident.json'
        Assert-That ($null -ne (Get-Content -LiteralPath $inventory -Raw | ConvertFrom-Json).first_inventory) 'no first inventory in the incident'
        $firstBytes = Get-Sha256 $inventory
        $entry = @((Get-Content -LiteralPath (Join-Path $first.owner_snapshot 'owner-difference.json') -Raw | ConvertFrom-Json).files | Where-Object { $_.file -eq 'output_log.txt' })[0]
        Assert-That ($entry.after_sha256 -eq (Get-Sha256 $entry.snapshot) -and $entry.owner_changed_during_capture -eq $false) 'snapshot metadata does not describe the captured copy'
        Set-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Value 'owner change two'
        [void] (Complete-Restoration $lab $journal)
        Assert-That ((Get-Sha256 $inventory) -eq $firstBytes) 'the first inventory was replaced'
    }

    Test-Case 'recovery refuses an unreadable journal before adopting anything and finishes a transaction whose recovery was interrupted' {
        param($lab)
        [void] (New-StagedRun $lab 'interrupted-recovery')
        $journalBytes = Get-Sha256 $lab.Journal
        Set-Content -LiteralPath $lab.Journal -Value '{ not json'
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'interrupted-recovery'
        $reservationBytes = Get-Sha256 $lab.Reservation.RecordPath
        $unreadableBytes = Get-Sha256 $lab.Journal
        Assert-Throws { Invoke-Recovery $lab } 'none is readable' 'recovery over an unreadable journal'
        Assert-That ((Get-Sha256 $lab.Reservation.RecordPath) -eq $reservationBytes -and (Get-Sha256 $lab.Journal) -eq $unreadableBytes -and -not (Test-Path -LiteralPath $lab.Lock)) 'an unreadable journal led to adoption or change'
        Remove-Item -LiteralPath $lab.Journal -Force; Remove-Item -LiteralPath $lab.Reservation.RecordPath -Force
        # A recovery of run X that stopped after taking its lock and lease (its process gone): both name transaction X.
        $journal = New-StagedRun $lab 'interrupted-recovery'
        $dead = Get-DeadProcessId
        Set-ReservationRecord $lab 'KingmakerFlight' $dead '2020-01-01T00:00:00.0000000Z' 'rec-1' $lab.Root 'recovery' 'interrupted-recovery'
        $token = (Read-ReservationRecord $lab.Reservation).token
        Set-Content -LiteralPath $lab.Lock -Value (@{ purpose = 'recovery'; runId = 'rec-1'; transactionRunId = 'interrupted-recovery'; pid = $dead; reservation = $token } | ConvertTo-Json -Compress)
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*Recovered run interrupted-recovery*') "the interrupted recovery was not finished: $message"
        Assert-That (-not (Test-JournalPresent $lab) -and -not (Test-Path -LiteralPath $lab.Lock) -and -not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) 'the finished recovery left state behind'
    }

    Test-Case 'a first incident with more than 500 changed lines keeps every original difference after a partial revert' {
        param($lab)
        $journal = New-StagedRun $lab 'large-incident'
        $saves = Join-Path $lab.OwnerData 'Saved Games'
        1..600 | ForEach-Object { Set-Content -LiteralPath (Join-Path $saves ('Auto_{0:D4}.zks' -f $_)) -Value "save $_" }
        $late = Join-Path $saves 'Auto_0590.zks'
        $lateHash = Get-Sha256 $late
        [void] (Complete-Restoration $lab $journal)
        Remove-Item -LiteralPath $late -Force   # the owner reverts one change beyond any display limit
        Assert-Throws { Invoke-Recovery $lab } 'preserved (not overwritten)' 'recovery with remaining differences'
        $incident = Get-Content -LiteralPath (Join-Path $journal.evidence 'restoration-incident.json') -Raw | ConvertFrom-Json
        Assert-That (@($incident.initial_differences).Count -ge 600 -and @($incident.initial_differences | Where-Object { $_ -like "*Auto_0590.zks*$lateHash*" }).Count -eq 1) 'the first incident lost a difference beyond 500 lines'
        $first = (Get-Content -LiteralPath (Join-Path $journal.evidence 'restoration-incident.json') -Raw | ConvertFrom-Json).first_inventory | ConvertTo-Json -Depth 6
        Assert-That ($first -like "*Auto_0590.zks*$lateHash*") 'the first inventory lost the reverted file'
    }

    Test-Case 'a refused entry leaves no runtime-state folder; shared journal leaves and staged fixture mismatches refuse' {
        param($lab)
        Remove-Item -LiteralPath $lab.State -Recurse -Force
        Set-ReservationRecord $lab 'KingmakerBuffPlanner' 4 '2020-01-01T00:00:00.0000000Z' 'kbp-run'
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } 'reserved by KingmakerBuffPlanner' 'entry under another lab''s reservation'
        Assert-That (-not (Test-Path -LiteralPath $lab.State)) 'a refused entry created the runtime-state folder'
        Remove-Item -LiteralPath $lab.Reservation.RecordPath -Force
        New-Item -ItemType Directory -Force -Path $lab.State | Out-Null
        $outside = Join-Path $root 'outside-journal-target.json'
        Set-Content -LiteralPath $outside -Value 'outside bytes'
        $outsideHash = Get-Sha256 $outside
        New-Item -ItemType HardLink -Path ($lab.Journal + '.tmp') -Target $outside | Out-Null
        Assert-Throws { Write-JournalAtomic $lab ([ordered]@{ runId = 'x'; phase = 'inventory' }) } 'hard-linked' 'a journal write through a shared temporary leaf'
        Assert-That ((Get-Sha256 $outside) -eq $outsideHash) 'the shared leaf''s outside bytes changed'
        Remove-Item -LiteralPath ($lab.Journal + '.tmp') -Force
        $master = Join-Path $root 'fixture-master.zks'; Set-Content -LiteralPath $master -Value 'master'
        Assert-Throws { Copy-FixtureVerified $master (Join-Path $root 'staged.zks') ('0' * 64) } 'is not the recorded master' 'a staged fixture that differs from the master'
        Assert-That ((Copy-FixtureVerified $master (Join-Path $root 'staged-ok.zks') (Get-Sha256 $master)) -eq (Get-Sha256 $master)) 'a matching staged fixture was refused'
    }

    Test-Case 'an older inventory generation never releases a staged copy; a genuine pre-staging run still recovers' {
        param($lab)
        $journal = New-StagedRun $lab 'staged-behind-bak'
        $journal.phase = 'inventory'; Write-JournalAtomic $lab $journal       # becomes the .bak below
        $journal.phase = 'staged'; Write-JournalAtomic $lab $journal
        New-Item -ItemType Directory -Force -Path (Join-Path $lab.GameCopy 'Mods\KingmakerFlight') | Out-Null
        Set-Content -LiteralPath $lab.Journal -Value '{ unreadable'
        Assert-Throws { Invoke-Recovery $lab } 'none is readable' 'recovery with an unreadable current journal and an inventory backup'
        Assert-That (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\KingmakerFlight')) 'the staged copy was released'
        Remove-Journal $lab
        # An inventory-phase journal contradicted by a staged copy (baseline present): full restoration, not the shortcut.
        $journal = New-StagedRun $lab 'contradicted'
        $journal.phase = 'inventory'; Remove-Journal $lab; Write-JournalAtomic $lab $journal
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*Recovered run contradicted*' -and -not (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\KingmakerFlight'))) "a contradicted inventory phase was not restored: $message"
        # A genuine pre-staging run: copy unstaged, shortcut with its verification recorded.
        Write-JournalAtomic $lab ([ordered]@{ runId = 'pre-staging'; phase = 'inventory'; evidence = (Join-Path $lab.Evidence 'pre-staging'); backup = $null })
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*copy verified unstaged*' -and (Test-Path -LiteralPath (Join-Path $lab.State 'recovered-pre-staging.json'))) "the pre-staging control did not recover: $message"
    }

    Test-Case 'registry export failure of an existing key is inconclusive; only a verified absent key is absent' {
        param($lab)
        $existing = 'HKCU\Software\' + $registryName
        $failing = { param($k, $f) 5 }
        Assert-That ((Get-RegistryExport $existing $failing)[0] -eq '<unreadable>') 'a failed export of an existing key was not inconclusive'
        Assert-That ((Get-RegistryExport ('HKCU\Software\KMFlightSelfTest\absent-' + [guid]::NewGuid().ToString('N')) $failing)[0] -eq '<absent>') 'a verified absent key was not <absent>'
        Assert-That ((Get-RegistryExport $existing)[0] -ne '<unreadable>') 'a readable key was inconclusive'
    }

    Test-Case 'round 3: shared recovery receipt refused; contended entry leaves no state folder; lone lock preserved; lease-to-lock handoff finished' {
        param($lab)
        $journal = New-StagedRun $lab 'receipt'
        $outside = Join-Path $root 'outside-receipt.json'; Set-Content -LiteralPath $outside -Value 'outside'
        $outsideHash = Get-Sha256 $outside
        New-Item -ItemType HardLink -Path (Join-Path $journal.evidence 'restoration-recovered.json') -Target $outside | Out-Null
        Assert-Throws { Invoke-Recovery $lab } 'hard-linked' 'a shared recovery receipt'
        Assert-That ((Get-Sha256 $outside) -eq $outsideHash -and (Test-JournalPresent $lab)) 'the shared receipt or the journal changed'
        Remove-Item -LiteralPath (Join-Path $journal.evidence 'restoration-recovered.json') -Force; Remove-Journal $lab
        if (Test-Path -LiteralPath $lab.Reservation.RecordPath) { Remove-Item -LiteralPath $lab.Reservation.RecordPath -Force }
        $completion = [IO.File]::ReadAllText($lab.CopyComplete); $baselineText = [IO.File]::ReadAllText($lab.ParamsBaseline)
        Remove-Item -LiteralPath $lab.State -Recurse -Force
        [void] (Start-Contender)
        Assert-Throws { Enter-RuntimeTransaction $lab 'scenario' } "process $standInName" 'a process-contended entry'
        Assert-That (-not (Test-Path -LiteralPath $lab.State)) 'a contended entry created the runtime-state folder'
        Stop-Contenders
        New-Item -ItemType Directory -Force -Path $lab.State | Out-Null
        [IO.File]::WriteAllText($lab.CopyComplete, $completion); [IO.File]::WriteAllText($lab.ParamsBaseline, $baselineText)
        # A recognizable lock with no journal and no corroborating lease is preserved.
        Set-Content -LiteralPath $lab.Lock -Value (@{ purpose = 'scenario'; runId = 'lone'; transactionRunId = 'lone'; pid = (Get-DeadProcessId); reservation = 'nobody' } | ConvertTo-Json -Compress)
        $lockBytes = Get-Sha256 $lab.Lock
        Assert-Throws { Invoke-Recovery $lab } 'no journal and no corroborating reservation' 'an uncorroborated lone lock'
        Assert-That ((Get-Sha256 $lab.Lock) -eq $lockBytes) 'the lone lock changed'
        Remove-Item -LiteralPath $lab.Lock -Force
        # A recovery interrupted after replacing the lease but before replacing the original launcher's lock.
        [void] (New-StagedRun $lab 'handoff')
        $dead = Get-DeadProcessId
        Write-JsonFile $lab.Reservation.RecordPath ([ordered]@{ protocol = 'kingmaker-native-test-reservation/1'; lab = 'KingmakerFlight'; labRoot = $lab.Root; runId = 'rec-2'; purpose = 'recovery'; transactionRunId = 'handoff'
            token = ('a' * 32); holderProcessId = $dead; holderStartUtc = '2020-01-01T00:00:00.0000000Z'; host = $env:COMPUTERNAME; createdUtc = '2020-01-01T00:00:00.0000000Z'; adopted = [ordered]@{ runId = 'handoff'; token = ('b' * 32); holderProcessId = $dead } })
        Set-Content -LiteralPath $lab.Lock -Value (@{ purpose = 'scenario handoff'; runId = 'handoff'; transactionRunId = 'handoff'; pid = $dead; reservation = ('b' * 32) } | ConvertTo-Json -Compress)
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*Recovered run handoff*' -and -not (Test-Path -LiteralPath $lab.Lock) -and -not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) "the handed-off recovery was not finished: $message"
    }

    Test-Case 'round 3: a clean-looking copy behind a recorded launch keeps the owner difference; journal leftovers are classified' {
        param($lab)
        $journal = New-StagedRun $lab 'launched-inventory' -WithBackup
        Set-Content -LiteralPath (Join-Path $journal.evidence 'request.json') -Value '{}'
        Set-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Value 'changed by the launched game'
        $journal.phase = 'inventory'; Remove-Journal $lab; Write-JournalAtomic $lab $journal
        Assert-Throws { Invoke-Recovery $lab } 'preserved (not overwritten)' 'the pre-staging shortcut over a recorded launch and changed owner data'
        Assert-That ((Get-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Raw).Trim() -eq 'changed by the launched game' -and (Test-JournalPresent $lab)) 'the difference or the transaction was not kept'
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'r' $lab.Root 'recovery' 'launched-inventory'
        $null = Invoke-Recovery $lab -AcceptOwnerDifference
        # A valid current journal with an unrelated temporary generation: the leftover is preserved byte for byte.
        $journal = New-StagedRun $lab 'current-run'
        Set-Content -LiteralPath ($lab.Journal + '.tmp') -Value (@{ runId = 'someone-else'; phase = 'staged' } | ConvertTo-Json -Compress)
        $leftover = Get-Sha256 ($lab.Journal + '.tmp')
        Assert-Throws { Invoke-Recovery $lab } 'Unexplained journal generations are preserved' 'recovery with an unrelated leftover'
        Assert-That ((Get-Sha256 ($lab.Journal + '.tmp')) -eq $leftover) 'the unrelated leftover changed'
        Remove-Item -LiteralPath ($lab.Journal + '.tmp') -Force; Remove-Journal $lab
        # A same-run newer temporary generation is reconciled: its later phase governs and the owner change is kept.
        $journal = New-StagedRun $lab 'same-run' -WithBackup
        $journal.phase = 'inventory'; Remove-Journal $lab; Write-JournalAtomic $lab $journal
        Set-Content -LiteralPath ($lab.Journal + '.tmp') -Value (@{ runId = 'same-run'; phase = 'running'; evidence = $journal.evidence; backup = $journal.backup; profile = $journal.profile } | ConvertTo-Json -Compress)
        Set-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Value 'changed during the run'
        Assert-Throws { Invoke-Recovery $lab } 'preserved (not overwritten)' 'recovery of a same-run newer generation with an owner change'
        Assert-That (@(Get-ChildItem -LiteralPath $journal.evidence -Directory -Filter 'owner-snapshot-*').Count -ge 1) 'no snapshot of the owner change'
        Set-ReservationRecord $lab 'KingmakerFlight' (Get-DeadProcessId) '2020-01-01T00:00:00.0000000Z' 'r' $lab.Root 'recovery' 'same-run'
        $message = Invoke-Recovery $lab -AcceptOwnerDifference
        Assert-That ($message -like '*leak=True*owner_difference_accepted=True*' -and -not (Test-JournalPresent $lab)) "supervised resolution failed: $message"
    }

    Test-Case 'round 3: an interrupted incident publication still counts; a reused pid is contention; release and identity enter the verdict' {
        param($lab)
        $journal = New-StagedRun $lab 'interrupted-incident'
        Write-JsonFile (Join-Path $journal.evidence 'restoration-incident.json.0123.tmp') ([ordered]@{ kind = 'owner state differed after the run'; initial_differences = @('owner_profile: added ''x''') })
        $record = Complete-Restoration $lab $journal
        Assert-That ($record.leak -and @($record.initial_differences) -contains 'owner_profile: added ''x''') 'an interrupted incident was lost'
        Remove-Journal $lab
        # The journal's pid belongs to a different, short-lived process: no exemption; its conflict is kept.
        $journal = New-StagedRun $lab 'reused-pid'
        $other = Start-Process -FilePath $standIn -ArgumentList @('-n', '3', '127.0.0.1') -WindowStyle Hidden -PassThru
        $contenders.Add($other)
        $journal.pid = $other.Id; $journal.gameStartUtc = '2020-01-01T00:00:00.0000000Z'; Write-JournalAtomic $lab $journal
        $record = Complete-Restoration $lab $journal
        Assert-That (@($record.contention_during_restoration).Count -ge 1 -and -not $record.clean) 'a reused pid was exempted'
        Remove-Journal $lab
        # Release enters the verdict.
        $passing = [pscustomobject]@{ passed = $true; problems = @() }
        Assert-That (-not (Add-ReleaseToVerdict $passing ([pscustomobject]@{ flight_lock_released = $false; reservation = 'released' })).passed) 'an unconfirmed lock release passed'
        Assert-That ((Add-ReleaseToVerdict ([pscustomobject]@{ passed = $true; problems = @() }) ([pscustomobject]@{ flight_lock_released = $true; reservation = 'released' })).passed) 'a confirmed release failed'
        # R13-F7: from a passing preliminary verdict (Get-RunVerdict's shape), a failed save transfer and an unconfirmed
        # release each end passed=false and outcome=fail; a clean pass and an otherwise clean unshown case keep theirs.
        function New-Preliminary([string] $Outcome) { [ordered]@{ passed = ($Outcome -eq 'pass'); outcome = $Outcome; problems = @(); not_shown = @(); status = 'passed' } }
        $saved = Add-VerdictProblem (New-Preliminary 'pass') 'save trial: the archive was not transferred'
        Assert-That (-not $saved.passed -and $saved.outcome -ceq 'fail' -and @($saved.problems).Count -eq 1) 'a failed save transfer kept outcome=pass'
        $unreleased = Add-ReleaseToVerdict ([pscustomobject] (New-Preliminary 'pass')) ([pscustomobject]@{ flight_lock_released = $true; reservation = 'held' })
        Assert-That (-not $unreleased.passed -and $unreleased.outcome -ceq 'fail') 'an unconfirmed release kept outcome=pass'
        $clean = Add-ReleaseToVerdict ([pscustomobject] (New-Preliminary 'pass')) ([pscustomobject]@{ flight_lock_released = $true; reservation = 'released' })
        Assert-That ($clean.passed -and $clean.outcome -ceq 'pass') 'a clean pass changed'
        $unshown = Add-ReleaseToVerdict ([pscustomobject] (New-Preliminary 'not shown')) ([pscustomobject]@{ flight_lock_released = $true; reservation = 'released' })
        Assert-That (-not $unshown.passed -and $unshown.outcome -ceq 'not shown') 'a clean unshown case changed'
        # The exit wait: a contender that appears and clears while the game is still alive is kept; the verdict fails.
        $game = Start-Process -FilePath $standIn -ArgumentList @('-n', '7', '127.0.0.1') -WindowStyle Hidden -PassThru
        $contenders.Add($game)
        $job = Start-Job -ScriptBlock { param($exe) Start-Sleep -Seconds 2; $p = Start-Process -FilePath $exe -ArgumentList @('-n', '2', '127.0.0.1') -WindowStyle Hidden -PassThru; $p.WaitForExit(); [pscustomobject]@{ started = $p.StartTime.ToUniversalTime(); exited = $p.ExitTime.ToUniversalTime() } } -ArgumentList $standIn
        $exit = [ordered]@{ contention = $null; exit_code = 0; terminated = $false }
        Wait-GameExit $lab $game $null $exit 20
        $contenderRecord = Receive-Job -Job $job -Wait -AutoRemoveJob | Select-Object -Last 1
        Assert-That ($game.HasExited -and $exit.contention -like "*process $standInName*") "a transient contender during the exit wait was lost: $($exit.contention)"
        # R1-F8: the contender arrived and left while the game was alive (retained exit record), and a complete, otherwise
        # passing scenario result fails for exactly that conflict; the same result without it passes.
        Assert-That ($contenderRecord -and $contenderRecord.exited -lt $game.ExitTime.ToUniversalTime()) "the contender did not come and go while the game was alive: $($contenderRecord | ConvertTo-Json -Compress) vs game exit $($game.ExitTime.ToUniversalTime().ToString('o'))"
        $completeIsolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        $teardownResult = [pscustomobject]@{ status = 'error'; failure = 'InvalidOperationException: harness controlled abort after a confirmed takeoff'; isolation = $completeIsolation
            checks = @($script:RequiredChecks['s01a-teardown'].Keys | ForEach-Object { [pscustomobject]@{ name = "$_ 1"; passed = $true } })
            teardown = [pscustomobject]@{ grounded = $true; preObservation = $script:InjectedReadFailure; countReadFailures = @($script:InjectedCountFailure); productLanded = $true } }
        $uncontended = Get-RunVerdict 's01a-teardown' $teardownResult ([pscustomobject]@{ contention = $null; exit_code = 0; terminated = $false }) ([pscustomobject]@{ clean = $true })
        Assert-That ($uncontended.passed) "the uncontended complete result failed: $($uncontended.problems -join '; ')"
        $contended = Get-RunVerdict 's01a-teardown' $teardownResult ([pscustomobject]$exit) ([pscustomobject]@{ clean = $true })
        Assert-That (-not $contended.passed -and @($contended.problems).Count -eq 1 -and $contended.problems[0] -like "contention: *process $standInName*") "the transient contender's verdict was not attributed to it: $($contended.problems -join '; ')"
    }

    Test-Case 'R40: a check whose precondition was not reached is not shown: neither a pass nor a fail, listed, and the run does not pass' {
        param($lab)
        $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        $names = @($script:RequiredChecks['s01a-teardown'].Keys)
        function Result($checks) {
            [pscustomobject]@{ status = 'error'; failure = 'InvalidOperationException: harness controlled abort after a confirmed takeoff'; isolation = $isolation; checks = $checks
                teardown = [pscustomobject]@{ grounded = $true; preObservation = $script:InjectedReadFailure; countReadFailures = @($script:InjectedCountFailure); productLanded = $true } }
        }
        $exit = [pscustomobject]@{ contention = $null; exit_code = 0; terminated = $false }
        $clean = [pscustomobject]@{ clean = $true }
        $passing = Get-RunVerdict 's01a-teardown' (Result @($names | ForEach-Object { [pscustomobject]@{ name = "$_ 1"; passed = $true } })) $exit $clean
        Assert-That ($passing.passed -and $passing.outcome -eq 'pass' -and @($passing.not_shown).Count -eq 0) "every check passing did not pass: $($passing.problems -join '; ')"
        $first = $names[0]
        $unshown = @($names | ForEach-Object {
            if ($_ -eq $first) { [pscustomobject]@{ name = "$_ 1"; passed = $false; notShown = 'the precondition' } }
            else { [pscustomobject]@{ name = "$_ 1"; passed = $true } } })
        $verdict = Get-RunVerdict 's01a-teardown' (Result $unshown) $exit $clean
        Assert-That (-not $verdict.passed -and $verdict.outcome -eq 'not shown' -and @($verdict.problems).Count -eq 0 -and @($verdict.not_shown).Count -eq 1 -and
            $verdict.not_shown[0] -eq "$first 1 not shown: the precondition") "a not-shown check was not listed apart: problems=$($verdict.problems -join '; ') notShown=$($verdict.not_shown -join '; ')"
        $failing = @($unshown) + @([pscustomobject]@{ name = 'extra check: y'; passed = $false })
        $both = Get-RunVerdict 's01a-teardown' (Result $failing) $exit $clean
        Assert-That (-not $both.passed -and $both.outcome -eq 'fail' -and @($both.problems).Count -eq 1 -and @($both.not_shown).Count -eq 1) "a failure beside a not-shown check did not read as a failure: $($both.problems -join '; ')"
    }

    # --- identity, deadlines and verdicts --------------------------------------------------------------------------
    Test-Case 'round 4: identity-less and cross-transaction leases are never adopted; repeated adoption keeps the original lock linked' {
        param($lab)
        $dead = Get-DeadProcessId
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $lab.Reservation.RecordPath) | Out-Null
        # R4-F6: a Flight lease of a dead holder with an empty transaction identity, no journal: refused, bytes kept.
        Write-JsonFile $lab.Reservation.RecordPath ([ordered]@{ protocol = 'kingmaker-native-test-reservation/1'; lab = 'KingmakerFlight'; labRoot = $lab.Root; runId = 'no-tx'; purpose = 'scenario'; transactionRunId = ''
            token = ('c' * 32); holderProcessId = $dead; holderStartUtc = '2020-01-01T00:00:00.0000000Z'; host = $env:COMPUTERNAME; createdUtc = '2020-01-01T00:00:00.0000000Z' })
        $leaseBytes = Get-Sha256 $lab.Reservation.RecordPath
        Assert-Throws { Invoke-Recovery $lab } 'no transaction identity' 'a lease with an empty transaction identity'
        Assert-That ((Get-Sha256 $lab.Reservation.RecordPath) -eq $leaseBytes) 'the identity-less lease changed'
        # Control: a valid abandoned pre-journal acquisition is adopted and released.
        Set-ReservationRecord $lab 'KingmakerFlight' $dead '2020-01-01T00:00:00.0000000Z' 'prejournal'
        $message = Invoke-Recovery $lab
        Assert-That (-not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) "the valid pre-journal lease was not released: $message"
        # R1-F2: matching tokens but conflicting transactions (no journal): preserved.
        Write-JsonFile $lab.Reservation.RecordPath ([ordered]@{ protocol = 'kingmaker-native-test-reservation/1'; lab = 'KingmakerFlight'; labRoot = $lab.Root; runId = 'tx-y'; purpose = 'scenario'; transactionRunId = 'tx-y'
            token = ('d' * 32); holderProcessId = $dead; holderStartUtc = '2020-01-01T00:00:00.0000000Z'; host = $env:COMPUTERNAME; createdUtc = '2020-01-01T00:00:00.0000000Z' })
        Set-Content -LiteralPath $lab.Lock -Value (@{ purpose = 'scenario'; runId = 'tx-x'; transactionRunId = 'tx-x'; pid = $dead; reservation = ('d' * 32) } | ConvertTo-Json -Compress)
        $leaseBytes = Get-Sha256 $lab.Reservation.RecordPath; $lockBytes = Get-Sha256 $lab.Lock
        Assert-Throws { Invoke-Recovery $lab } 'no corroborating reservation' 'a lock and lease of different transactions'
        Assert-That ((Get-Sha256 $lab.Reservation.RecordPath) -eq $leaseBytes -and (Get-Sha256 $lab.Lock) -eq $lockBytes) 'the conflicting lock or lease changed'
        Remove-Item -LiteralPath $lab.Lock, $lab.Reservation.RecordPath -Force
        # R1-F2: two recoveries refused (contention) after adopting the lease but before replacing the lock; then the
        # original run is finished. Each refused recovery's process is gone before the next (its holder is rewritten dead).
        [void] (New-StagedRun $lab 'chain')
        Write-JsonFile $lab.Reservation.RecordPath ([ordered]@{ protocol = 'kingmaker-native-test-reservation/1'; lab = 'KingmakerFlight'; labRoot = $lab.Root; runId = 'chain'; purpose = 'scenario'; transactionRunId = 'chain'
            token = ('e' * 32); holderProcessId = $dead; holderStartUtc = '2020-01-01T00:00:00.0000000Z'; host = $env:COMPUTERNAME; createdUtc = '2020-01-01T00:00:00.0000000Z' })
        Set-Content -LiteralPath $lab.Lock -Value (@{ purpose = 'scenario chain'; runId = 'chain'; transactionRunId = 'chain'; pid = $dead; reservation = ('e' * 32) } | ConvertTo-Json -Compress)
        [void] (Start-Contender)
        foreach ($attempt in 1..2) {
            Assert-Throws { Invoke-Recovery $lab } "process $standInName" "refused recovery attempt $attempt"
            $lease = Get-Content -LiteralPath $lab.Reservation.RecordPath -Raw | ConvertFrom-Json
            Assert-That ($lease.transactionRunId -ceq 'chain' -and @($lease.adoptedTokens) -ccontains ('e' * 32)) "attempt $attempt lost the original lock's token"
            $lease.holderProcessId = $dead; $lease.holderStartUtc = '2020-01-01T00:00:00.0000000Z'
            Write-JsonFile $lab.Reservation.RecordPath $lease
            Assert-That ((Get-Content -LiteralPath $lab.Lock -Raw | ConvertFrom-Json).reservation -ceq ('e' * 32)) "attempt $attempt replaced the original lock"
        }
        Stop-Contenders
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*Recovered run chain*' -and -not (Test-Path -LiteralPath $lab.Lock) -and -not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) "the twice-adopted run was not finished: $message"
    }

    Test-Case 'round 4: a recovery interrupted after publishing its receipt resumes; an unrelated receipt is preserved' {
        param($lab)
        Write-JournalAtomic $lab ([ordered]@{ runId = 'receipted'; phase = 'inventory'; evidence = (Join-Path $lab.Evidence 'receipted'); backup = $null })
        $receipt = Join-Path $lab.State 'recovered-receipted.json'
        # The interrupted recovery's own receipt: published, then the process stopped before removing the journal.
        Write-JsonFile $receipt ([ordered]@{ runId = 'receipted'; phase = 'inventory'; journal_source = 'current'; copy_verified_unstaged = $true; launch_recorded = $false; baseline_recorded = $false; owner_unchanged = $null; owner_comparison = 'unmeasured: no owner baseline was recorded before the interruption'; recordedUtc = '2020-01-01T00:00:00.0000000Z' })
        $receiptBytes = Get-Sha256 $receipt
        $message = Invoke-Recovery $lab
        Assert-That ($message -like '*interrupted before staging*' -and -not (Test-JournalPresent $lab) -and -not (Test-Path -LiteralPath $lab.Reservation.RecordPath) -and -not (Test-Path -LiteralPath $lab.Lock)) "the resumed recovery did not finish: $message"
        Assert-That ((Get-Sha256 $receipt) -eq $receiptBytes) 'the published receipt was rewritten'
        # Control: a receipt of another outcome at that path is preserved and refuses.
        Write-JournalAtomic $lab ([ordered]@{ runId = 'receipted'; phase = 'inventory'; evidence = (Join-Path $lab.Evidence 'receipted'); backup = $null })
        Write-JsonFile $receipt ([ordered]@{ runId = 'someone-else'; phase = 'inventory'; copy_verified_unstaged = $true; launch_recorded = $false; owner_unchanged = $true })
        $receiptBytes = Get-Sha256 $receipt
        Assert-Throws { Invoke-Recovery $lab } 'A different record already exists' 'an unrelated receipt'
        Assert-That ((Get-Sha256 $receipt) -eq $receiptBytes -and (Test-JournalPresent $lab)) 'the unrelated receipt or the journal changed'
    }

    Test-Case 'round 5 (R2-F2): the pre-staging receipt records owner equality as unmeasured without a baseline and measured with one' {
        param($lab)
        # A fresh pre-baseline interruption: no evidence, no owner baseline. The verified unstaged copy is released; the
        # receipt says no baseline was recorded and owner equality was not measured.
        Write-JournalAtomic $lab ([ordered]@{ runId = 'pre-baseline'; phase = 'inventory'; evidence = (Join-Path $lab.Evidence 'pre-baseline'); backup = $null })
        $message = Invoke-Recovery $lab
        $receipt = Get-Content -LiteralPath (Join-Path $lab.State 'recovered-pre-baseline.json') -Raw | ConvertFrom-Json
        Assert-That ($message -like '*copy verified unstaged*unmeasured*' -and -not (Test-JournalPresent $lab)) "the pre-baseline run was not released: $message"
        Assert-That ($receipt.baseline_recorded -eq $false -and $null -eq $receipt.owner_unchanged -and @($receipt.PSObject.Properties.Name) -contains 'owner_unchanged' -and $receipt.owner_comparison -like 'unmeasured*') "the pre-baseline receipt claimed an owner comparison: $($receipt | ConvertTo-Json -Compress)"
        # An interruption after the baseline, owner state unchanged: equality measured and recorded true.
        $evidence = Join-Path $lab.Evidence 'baseline-match'
        New-Item -ItemType Directory -Force -Path $evidence | Out-Null
        Write-JsonFile (Join-Path $evidence 'owner-inventory-before.json') (Get-OwnerStateInventory $lab)
        Write-JournalAtomic $lab ([ordered]@{ runId = 'baseline-match'; phase = 'inventory'; evidence = $evidence; backup = $null })
        $message = Invoke-Recovery $lab
        $receipt = Get-Content -LiteralPath (Join-Path $lab.State 'recovered-baseline-match.json') -Raw | ConvertFrom-Json
        Assert-That ($message -like '*copy verified unstaged*measured: equal to the baseline*' -and -not (Test-JournalPresent $lab)) "the baseline match was not released: $message"
        Assert-That ($receipt.baseline_recorded -eq $true -and $receipt.owner_unchanged -eq $true -and $receipt.owner_comparison -like 'measured*') "the baseline-match receipt is wrong: $($receipt | ConvertTo-Json -Compress)"
    }

    Test-Case 'round 4: a pending incident or the predecessor first-inventory record outranks the inventory shortcut' {
        param($lab)
        $dead = Get-DeadProcessId
        foreach ($format in @('pending', 'predecessor')) {
            $name = "incident-$format"
            $evidence = Join-Path $lab.Evidence $name
            New-Item -ItemType Directory -Force -Path $evidence | Out-Null
            Write-JsonFile (Join-Path $evidence 'owner-inventory-before.json') (Get-OwnerStateInventory $lab)
            $log = Join-Path $lab.OwnerData 'output_log.txt'
            $original = [IO.File]::ReadAllText($log)
            Set-Content -LiteralPath $log -Value "changed during $format"
            $changed = Get-OwnerStateInventory $lab
            $differences = @(Compare-Inventory (ConvertTo-Inventory (Get-Content -LiteralPath (Join-Path $evidence 'owner-inventory-before.json') -Raw | ConvertFrom-Json)) $changed)
            if ($format -eq 'pending') {
                # A fully written incident whose publication (the move) was interrupted.
                Write-JsonFile (Join-Path $evidence ('restoration-incident.json.' + [guid]::NewGuid().ToString('N') + '.tmp')) ([ordered]@{ kind = 'owner state differed after the run'; initial_differences = $differences; first_inventory = $changed })
            }
            else {
                # The predecessor's separate first-inventory record, written before its incident record.
                Write-JsonFile (Join-Path $evidence 'restoration-incident-inventory.json') $changed
            }
            [IO.File]::WriteAllText($log, $original)  # the owner reverted the change
            Write-JournalAtomic $lab ([ordered]@{ runId = $name; phase = 'inventory'; evidence = $evidence; backup = $null })
            Assert-Throws { Invoke-Recovery $lab } 'recorded owner-state incident' "an inventory journal with a $format incident took the shortcut"
            Assert-That (Test-JournalPresent $lab) "the $format incident's journal was removed"
            # The refused recovery's process is gone before the supervised one (its retained lease names a dead holder).
            $lease = Get-Content -LiteralPath $lab.Reservation.RecordPath -Raw | ConvertFrom-Json
            $lease.holderProcessId = $dead; $lease.holderStartUtc = '2020-01-01T00:00:00.0000000Z'
            Write-JsonFile $lab.Reservation.RecordPath $lease
            $message = Invoke-Recovery $lab -AcceptOwnerDifference
            $receipt = Get-Content -LiteralPath (Join-Path $evidence 'restoration-recovered.json') -Raw | ConvertFrom-Json
            Assert-That ($message -like '*leak=True*' -and $receipt.leak -eq $true -and @($receipt.initial_differences).Count -gt 0 -and @($receipt.initial_differences | Where-Object { $_ -like '*output_log.txt*' }).Count -gt 0) "the $format incident's original difference was not kept: $message / $($receipt.initial_differences -join '; ')"
            Assert-That (-not (Test-JournalPresent $lab)) "the supervised $format recovery did not finish"
        }
        # An unreadable predecessor record is ambiguous: preserved, and the shortcut refused.
        $evidence = Join-Path $lab.Evidence 'incident-ambiguous'
        New-Item -ItemType Directory -Force -Path $evidence | Out-Null
        Write-JsonFile (Join-Path $evidence 'owner-inventory-before.json') (Get-OwnerStateInventory $lab)
        Set-Content -LiteralPath (Join-Path $evidence 'restoration-incident-inventory.json') -Value '{ truncated'
        $bytes = Get-Sha256 (Join-Path $evidence 'restoration-incident-inventory.json')
        Write-JournalAtomic $lab ([ordered]@{ runId = 'incident-ambiguous'; phase = 'inventory'; evidence = $evidence; backup = $null })
        Assert-Throws { Invoke-Recovery $lab } 'Ambiguous incident evidence' 'an unreadable predecessor record'
        Assert-That ((Get-Sha256 (Join-Path $evidence 'restoration-incident-inventory.json')) -eq $bytes -and (Test-JournalPresent $lab)) 'the ambiguous record or the journal changed'
    }

    Test-Case 'round 4: a same-phase journal update is reconciled before the leak journal; an unreadable newer generation is never passed over' {
        param($lab)
        $dead = Get-DeadProcessId
        # The second running-phase write was interrupted after its temporary generation: the owner changed meanwhile.
        $journal = New-StagedRun $lab 'samephase'
        $journal.phase = 'running'; Write-JournalAtomic $lab $journal
        $update = [ordered]@{}; foreach ($key in $journal.Keys) { $update[$key] = $journal[$key] }
        $update.pid = 0; $update.gameStartUtc = '2020-01-01T00:00:00.0000000Z'
        [IO.File]::WriteAllText($lab.Journal + '.tmp', ($update | ConvertTo-Json -Depth 12))
        Set-Content -LiteralPath (Join-Path $lab.OwnerData 'output_log.txt') -Value 'changed by the owner during the run'
        $state = Read-JournalWithSource $lab
        Assert-That ($state.Source -eq 'tmp-newer' -and $state.Unexplained.Count -eq 0 -and [string] $state.Journal.gameStartUtc -ne '') "the same-phase update was not taken: $($state.Source) / $($state.Unexplained -join ', ')"
        Assert-Throws { Invoke-Recovery $lab } 'Owner state differs' 'recovery over the reconciled same-phase update'
        $leakJournal = Read-Journal $lab
        Assert-That ($leakJournal.phase -eq 'leak' -and [string] $leakJournal.gameStartUtc -ne '' -and -not (Test-Path -LiteralPath ($lab.Journal + '.tmp'))) 'the leak journal did not carry the reconciled update'
        Assert-That (@(Get-ChildItem -LiteralPath $journal.evidence -Directory -Filter 'owner-snapshot-*').Count -ge 1) 'no owner snapshot was taken'
        $lease = Get-Content -LiteralPath $lab.Reservation.RecordPath -Raw | ConvertFrom-Json
        $lease.holderProcessId = $dead; $lease.holderStartUtc = '2020-01-01T00:00:00.0000000Z'
        Write-JsonFile $lab.Reservation.RecordPath $lease
        $message = Invoke-Recovery $lab -AcceptOwnerDifference
        Assert-That ($message -like '*Recovered run samephase*' -and -not (Test-JournalPresent $lab)) "the supervised resolution did not finish: $message"
        # Only an unreadable temporary generation and a valid backup: refused, both preserved byte for byte.
        Write-JsonFile ($lab.Journal + '.bak') ([ordered]@{ runId = 'older'; phase = 'staged'; evidence = (Join-Path $lab.Evidence 'older'); backup = $null })
        Set-Content -LiteralPath ($lab.Journal + '.tmp') -Value '{ "runId": "older", "pha'
        $tmpBytes = Get-Sha256 ($lab.Journal + '.tmp'); $bakBytes = Get-Sha256 ($lab.Journal + '.bak')
        Assert-Throws { Invoke-Recovery $lab } 'none is readable' 'recovery past an unreadable newer generation'
        Assert-That ((Get-Sha256 ($lab.Journal + '.tmp')) -eq $tmpBytes -and (Get-Sha256 ($lab.Journal + '.bak')) -eq $bakBytes) 'an unreadable or backup generation changed'
        Assert-That (-not (Test-Path -LiteralPath $lab.Reservation.RecordPath)) 'the refused recovery took the reservation'
    }

    Test-Case 'round 4: supervised inventory acceptance keeps a transaction whose launch or journal generation contradicts the phase' {
        param($lab)
        $dead = Get-DeadProcessId
        $evidence = Join-Path $lab.Evidence 'contradicted'
        New-Item -ItemType Directory -Force -Path $evidence | Out-Null
        Write-JsonFile (Join-Path $evidence 'owner-inventory-before.json') (Get-OwnerStateInventory $lab)
        Write-JsonFile (Join-Path $evidence 'restoration-incident.json') ([ordered]@{ kind = 'owner state differed after the run'; initial_differences = @('owner_profile: output_log.txt changed') })
        Set-Content -LiteralPath (Join-Path $evidence 'request.json') -Value '{}'  # a recorded launch
        Write-JournalAtomic $lab ([ordered]@{ runId = 'contradicted'; phase = 'inventory'; evidence = $evidence; backup = $null })
        $journalBytes = Get-Sha256 $lab.Journal
        Assert-Throws { Invoke-Recovery $lab -AcceptOwnerDifference } 'contradicts that' 'supervised acceptance over a recorded launch'
        Assert-That ((Get-Sha256 $lab.Journal) -eq $journalBytes -and (Test-Path -LiteralPath (Join-Path $evidence 'restoration-incident.json')) -and -not (Test-Path -LiteralPath (Join-Path $evidence 'restoration-recovered.json'))) 'the contradicted transaction was not preserved'
        # The same run surviving only as a fallback generation (no current journal), launch evidence removed.
        $lease = Get-Content -LiteralPath $lab.Reservation.RecordPath -Raw | ConvertFrom-Json
        $lease.holderProcessId = $dead; $lease.holderStartUtc = '2020-01-01T00:00:00.0000000Z'
        Write-JsonFile $lab.Reservation.RecordPath $lease
        Remove-Item -LiteralPath (Join-Path $evidence 'request.json') -Force
        Move-Item -LiteralPath $lab.Journal -Destination ($lab.Journal + '.bak')
        Assert-Throws { Invoke-Recovery $lab -AcceptOwnerDifference } 'contradicts that' 'supervised acceptance over a fallback generation'
        Assert-That ((Test-JournalPresent $lab) -and -not (Test-Path -LiteralPath (Join-Path $evidence 'restoration-recovered.json'))) 'the fallback transaction was not preserved'
    }

    Test-Case 'round 4: the own-game exemption ends with its identity; the genuine exiting game stays exempt' {
        param($lab)
        # Control: Flight's own game (pid and start time recorded) exits during the wait; it is never contention.
        $game = Start-Process -FilePath $standIn -ArgumentList @('-n', '3', '127.0.0.1') -WindowStyle Hidden -PassThru
        $contenders.Add($game)
        $journal = New-StagedRun $lab 'own-exiting'
        $journal.pid = $game.Id; $journal.gameStartUtc = $game.StartTime.ToUniversalTime().ToString('o'); Write-JournalAtomic $lab $journal
        $record = Complete-Restoration $lab $journal
        Assert-That ($record.clean -and @($record.contention_during_restoration).Count -eq 0) "the genuine exiting game was counted: $($record.contention_during_restoration -join '; ')"
        Remove-Journal $lab
        # Controlled observations: the recorded pid is absent at the first poll (identity unverifiable), then a process
        # with that pid is present: the exemption must not come back, and the conflict survives.
        $other = Start-Process -FilePath $standIn -ArgumentList @('-n', '4', '127.0.0.1') -WindowStyle Hidden -PassThru
        $contenders.Add($other)
        $journal = New-StagedRun $lab 'stale-pid'
        $journal.pid = $other.Id; $journal.gameStartUtc = $other.StartTime.ToUniversalTime().ToString('o'); Write-JournalAtomic $lab $journal
        $saved = $script:OwnGameIdentityProbe
        $script:ProbeCalls = 0
        $script:OwnGameIdentityProbe = { param([int] $ProcessId, [string] $StartUtc) $script:ProbeCalls++; if ($script:ProbeCalls -eq 1) { $false } else { Test-ProcessStartMatches $ProcessId $StartUtc } }
        try { $record = Complete-Restoration $lab $journal }
        finally { $script:OwnGameIdentityProbe = $saved }
        Assert-That (-not $record.clean -and @($record.contention_during_restoration | Where-Object { $_ -like "*process $standInName ($($other.Id))*" }).Count -ge 1) "a pid whose identity once failed was exempted again: $($record.contention_during_restoration -join '; ')"
        Remove-Journal $lab
    }

    Test-Case 'round 4: isolation values are compared with the run destinations; elevation input evidence must be a recognized outcome' {
        param($lab)
        $isolation = [ordered]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        $expected = @{ TestData = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; Evidence = 'D:\Lab\evidence\native\r'; Profile = 'D:\Lab\runtime-profiles\r' }
        Assert-That (@(Get-IsolationProblems ([pscustomobject] $isolation) $expected).Count -eq 0) "a complete isolation record failed: $(@(Get-IsolationProblems ([pscustomobject] $isolation) $expected) -join '; ')"
        $variants = @(
            @{ field = 'unityConsoleLogPath'; value = $null; expect = 'isolation observation missing: unityConsoleLogPath' },
            @{ field = 'areaCache'; value = $null; expect = 'isolation observation missing: areaCache' },
            @{ field = 'savePath'; value = 'D:\Profile\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games'; expect = 'isolation: savePath*' },
            @{ field = 'unityPersistentDataPath'; value = 'D:\Profile\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker'; expect = "isolation: Unity's profile*" },
            @{ field = 'unityConsoleLogPath'; value = 'D:\Lab\evidence\native\other\player.log'; expect = 'isolation: the player log*' },
            @{ field = 'savesStorageUploadEnabled'; value = $true; expect = 'isolation: the saves-storage upload*' })
        foreach ($variant in $variants) {
            $changed = [ordered]@{}; foreach ($key in $isolation.Keys) { $changed[$key] = $isolation[$key] }
            if ($null -eq $variant.value) { $changed.Remove($variant.field) } else { $changed[$variant.field] = $variant.value }
            $problems = @(Get-IsolationProblems ([pscustomobject] $changed) $expected)
            Assert-That (@($problems | Where-Object { $_ -like $variant.expect }).Count -eq 1) "isolation variant $($variant.field)=$($variant.value) gave: $($problems -join '; ')"
        }
        Assert-That ((Get-WindowInputProblem ([pscustomobject]@{ status = 'passed' })) -eq 'window-message input evidence missing') 'a missing input record passed'
        Assert-That ((Get-WindowInputProblem ([pscustomobject]@{ windowInput = [pscustomobject]@{ status = 'maybe' } })) -like '*not a recognized outcome') 'an unknown input status passed'
        Assert-That ((Get-WindowInputProblem ([pscustomobject]@{ windowInput = [pscustomobject]@{ status = 'not_run' } })) -like '*without the recorded zero-event reason') 'a reasonless not_run passed'
        Assert-That ($null -eq (Get-WindowInputProblem ([pscustomobject]@{ windowInput = [pscustomobject]@{ status = 'not_run'; reason = 'no key was sent' } }))) 'the documented zero-event skip failed'
        Assert-That ($null -eq (Get-WindowInputProblem ([pscustomobject]@{ windowInput = [pscustomobject]@{ status = 'pass' } }))) 'a passing input record failed'
        # S01-B round 5: the persisted control-key record is re-checked against the one per-press rule.
        function New-KeyStep([string] $Key) { [pscustomobject]@{ key = $Key; route = 'window-message'; eventsPosted = 2; sent = $true; recipientWindowIsGameWindow = $true; recipientProcess = 42; gameProcess = 42; foregroundAtDispatch = $true; keysHandled = 1; expectedStateReached = $true; status = 'pass' } }
        function New-KeyRecord { [pscustomobject]@{ windowInput = [pscustomobject]@{ status = 'pass'; keys = @('PageUp', 'PageUp', 'PageDown', 'End'); steps = @((New-KeyStep 'PageUp'), (New-KeyStep 'PageUp'), (New-KeyStep 'PageDown'), (New-KeyStep 'End')) } } }
        $keys = New-KeyRecord
        Assert-That (@(Get-ControlKeyProblems $keys).Count -eq 0) "a consistent four-key pass was refused: $((Get-ControlKeyProblems $keys) -join '; ')"
        $keys = New-KeyRecord; $keys.windowInput.steps[3].eventsPosted = 1; $keys.windowInput.steps[3].sent = $false   # End key-down only, the unit landed anyway
        Assert-That (@(Get-ControlKeyProblems $keys) -contains 'control keys: End was not a complete key-down/key-up pair') 'a partial End pass was accepted'
        $keys = New-KeyRecord; $keys.windowInput.steps[1].foregroundAtDispatch = $false
        Assert-That (@(Get-ControlKeyProblems $keys) -contains 'control keys: PageUp was dispatched without the foreground observed') 'a press after focus loss was accepted'
        $keys = New-KeyRecord; $keys.windowInput.steps = @($keys.windowInput.steps[0..2])
        Assert-That (@(Get-ControlKeyProblems $keys | Where-Object { $_ -like 'control keys: a pass needs PageUp, PageUp, PageDown, End*' }).Count -eq 1) 'a pass without End by key was accepted'
        $keys = New-KeyRecord; $keys.windowInput.steps[2].keysHandled = 2
        Assert-That (@(Get-ControlKeyProblems $keys) -contains 'control keys: PageDown was not handled exactly once') 'a double handling was accepted'
        $apiOnly = [pscustomobject]@{ windowInput = [pscustomobject]@{ status = 'not_run'; reason = 'no key was sent'; route = 'api'; steps = @([pscustomobject]@{ key = 'PageUp'; route = 'api'; api = 'ascended to 3.0 m' }) } }
        Assert-That (@(Get-ControlKeyProblems $apiOnly).Count -eq 0) 'an accurately labelled API-only run was refused'
        # A withheld first PageUp whose takeoff was skipped: API coverage claimed for a command that never ran.
        $skipped = [pscustomobject]@{ windowInput = [pscustomobject]@{ status = 'not_run'; reason = 'x'; route = 'api'; steps = @([pscustomobject]@{ key = 'PageUp'; route = 'window-message withheld (no event dispatched)'; eventsPosted = 0 }, [pscustomobject]@{ key = 'PageUp'; route = 'api'; api = 'ok' }) } }
        Assert-That (@(Get-ControlKeyProblems $skipped) -contains 'control keys: not_run claims API coverage but PageUp did not run through the API') 'API coverage was accepted for a skipped takeoff'
        $apiOnly.windowInput.route = $null
        Assert-That (@(Get-ControlKeyProblems $apiOnly) -contains 'control keys: an API-only run is not labelled as the api route') 'an unlabelled API-only run was accepted'
        $mislabelled = [pscustomobject]@{ windowInput = [pscustomobject]@{ status = 'not_run'; reason = 'x'; route = 'api'; steps = @((New-KeyStep 'PageUp')) } }
        Assert-That (@(Get-ControlKeyProblems $mislabelled) -contains 'control keys: not_run recorded although a key event was dispatched') 'not_run after a dispatched key was accepted'
        Assert-That (Test-ReleaseConfirmed ([pscustomobject]@{ flight_lock_released = $true; reservation = 'released' })) 'a confirmed release was not recognized'
        Assert-That (-not (Test-ReleaseConfirmed ([pscustomobject]@{ flight_lock_released = $false; reservation = 'released' }))) 'an unreleased lock was confirmed'
        Assert-That (-not (Test-ReleaseConfirmed ([pscustomobject]@{ flight_lock_released = $true; reservation = 'unknown' }))) 'an unknown reservation release was confirmed'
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

    Test-Case 'the harness deadline leaves the teardown reserve and short timeouts are refused' {
        param($lab)
        $launch = [datetime]::new(2026, 11, 28, 6, 0, 0, [DateTimeKind]::Utc)
        Assert-That ((Get-ScenarioDeadline $launch 25) -eq $launch.AddMinutes(25).AddSeconds(-120)) 'wrong deadline'
        Assert-Throws { Get-ScenarioDeadline $launch 2 } 'at least' 'a two-minute timeout'
    }

    Test-Case 'verdicts handle early errors, missing evidence, cleanup failures and forced termination' {
        param($lab)
        $clean = [pscustomobject]@{ clean = $true }
        $ok = [pscustomobject]@{ terminated = $false; exit_code = 0; contention = $null }
        $early = [pscustomobject]@{ status = 'error'; failure = 'isolation: refused' }  # before the scenario existed: no checks, no teardown
        foreach ($scenario in @('s01a-elevation', 's01a-teardown', 's01a-deadline', 's01a-unload-interrupt')) {
            $verdict = Get-RunVerdict $scenario $early $ok $clean
            Assert-That (-not $verdict.passed -and $verdict.window_input -eq 'missing') "an early error passed for $scenario"
        }
        $printed = & { Write-GateRecord 's01a-teardown' ([pscustomobject]@{ runId = 'x' }) $early } 6>&1 | Out-String
        Assert-That ($printed -like '*isolation: refused*') 'the gate printer failed on an early error'
        $stills = @('01-before.png', '02-elevated.png', '03-elevated-6m.png', '04-restored.png') | ForEach-Object { [pscustomobject]@{ name = $_; bytes = 100 } }
        $elevationRequired = $script:RequiredChecks['s01a-elevation']
        $required = @($elevationRequired.Keys | ForEach-Object { $prefix = $_; foreach ($i in 1..$elevationRequired[$prefix]) { [pscustomobject]@{ name = "$prefix $i"; passed = $true } } })
        $writers = [pscustomobject]@{ takeoff = [pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 1 }; landing = [pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 1 }
            sweep = [pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 9 }; 'pre-landing' = [pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 1 } }
        $isolationRecord = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        function New-Elevation($checks, $trace = $writers, $isolation = $isolationRecord) { [pscustomobject]@{ status = 'passed'; windowInput = [pscustomobject]@{ status = 'pass' }; checks = @($checks); teardown = [pscustomobject]@{ grounded = $true }; stills = $stills; writerTrace = $trace; isolation = $isolation; product = [pscustomobject]@{ assemblySha256 = 'abc' } } }
        $passed = New-Elevation $required
        Assert-That ((Get-RunVerdict 's01a-elevation' $passed $ok $clean).passed) "a clean pass failed: $((Get-RunVerdict 's01a-elevation' $passed $ok $clean).problems -join '; ')"
        $dummyOnly = New-Elevation @([pscustomobject]@{ name = 'c'; passed = $true })
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $dummyOnly $ok $clean).passed) 'a record with only a dummy check passed'
        $missingSweep = New-Elevation @($required | Where-Object { -not $_.name.StartsWith('sweep:') })
        Assert-That ((Get-RunVerdict 's01a-elevation' $missingSweep $ok $clean).problems -contains 'required check missing: sweep: every labelled altitude') 'an omitted required observation passed'
        # R1-F10: duplicated stages cannot stand in for a missing one; interruption setups and writer evidence are required.
        $duplicatedMove = New-Elevation @(@($required | Where-Object { -not $_.name.StartsWith('grounded move (after-landing)') }) + [pscustomobject]@{ name = 'grounded move (before-flight) 2'; passed = $true })
        Assert-That ((Get-RunVerdict 's01a-elevation' $duplicatedMove $ok $clean).problems -contains 'required check missing: grounded move (after-landing)') 'a duplicated before-flight move stood in for the after-landing move'
        $noSetup = New-Elevation @($required | Where-Object { -not $_.name.StartsWith('interruption precondition (fault)') })
        Assert-That ((Get-RunVerdict 's01a-elevation' $noSetup $ok $clean).problems -contains 'required check missing: interruption precondition (fault)') 'an omitted interruption setup passed'
        $contradicting = New-Elevation $required ([pscustomobject]@{ takeoff = [pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 1; 'UnitMovementAgentBase.Move <- Kingmaker.View.UnitMovementAgent.TickMovement' = 3 }; landing = $writers.landing })
        Assert-That (@((Get-RunVerdict 's01a-elevation' $contradicting $ok $clean).problems | Where-Object { $_ -like 'writer evidence contradicts the claim: takeoff*' }).Count -eq 1) 'a contradicting takeoff writer passed'
        $zeroCount = New-Elevation $required ([pscustomobject]@{ takeoff = [pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 0 }; landing = $writers.landing })
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $zeroCount $ok $clean).passed) 'a zero placement count passed'
        $noWriters = New-Elevation $required ([pscustomobject]@{ takeoff = [pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 1 } })
        Assert-That ((Get-RunVerdict 's01a-elevation' $noWriters $ok $clean).problems -contains 'writer evidence missing: landing placement by UnitFlightBody.Place') 'missing writer evidence passed'
        Assert-That ((Get-RunVerdict 's01a-elevation' $passed $ok $clean 'abc').passed) 'the matching loaded product failed'
        Assert-That (@((Get-RunVerdict 's01a-elevation' $passed $ok $clean 'def').problems | Where-Object { $_ -like 'loaded product abc is not the built candidate def*' }).Count -eq 1) 'a mismatched loaded product passed'
        # R3-F7: a competing placement before landing, a contradictory sweep trace or any writer in the idle hold fails the
        # verdict even when every check passed.
        foreach ($variant in @(
                @{ stage = 'pre-landing'; trace = [pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 1; 'ForcePlaceAboveGround <- Kingmaker.View.UnitEntityView.Teleport' = 1 } },
                @{ stage = 'sweep'; trace = [pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 9; 'UnitMovementAgentBase.Move <- Kingmaker.View.UnitMovementAgent.TickMovement' = 2 } },
                @{ stage = 'hold'; trace = [pscustomobject]@{ 'UnitMovementAgentBase.Move <- Kingmaker.View.UnitMovementAgent.TickMovement' = 1 } })) {
            $trace = [pscustomobject]@{}; foreach ($property in $writers.PSObject.Properties) { $trace | Add-Member -NotePropertyName $property.Name -NotePropertyValue $property.Value }
            $trace | Add-Member -NotePropertyName $variant.stage -NotePropertyValue $variant.trace -Force
            $problems = @((Get-RunVerdict 's01a-elevation' (New-Elevation $required $trace) $ok $clean).problems)
            Assert-That (@($problems | Where-Object { $_ -like "writer evidence contradicts the claim: $($variant.stage)*" }).Count -eq 1) "a contradictory $($variant.stage) trace passed: $($problems -join '; ')"
        }
        $noIsolation = New-Elevation $required $writers $null
        Assert-That ((Get-RunVerdict 's01a-elevation' $noIsolation $ok $clean).problems -contains 'in-process isolation record missing or failed') 'a missing isolation record passed'
        $noAlly = New-Elevation @($required | Where-Object { -not $_.name.StartsWith('raised: grounded ally unaffected') })
        Assert-That ((Get-RunVerdict 's01a-elevation' $noAlly $ok $clean).problems -contains 'required check missing: raised: grounded ally unaffected') 'an omitted ally observation passed'
        $contended = [pscustomobject]@{ clean = $false; contention_during_restoration = @('process Kingmaker (1)') }
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $passed $ok $contended).passed) 'contention seen during the restoration wait passed'
        $inputFailed = New-Elevation $required; $inputFailed.windowInput.status = 'fail'
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $inputFailed $ok $clean).passed) 'an explicit window-input failure passed'
        $inputNotRun = New-Elevation $required; $inputNotRun.windowInput = [pscustomobject]@{ status = 'not_run'; reason = 'Windows did not give the game window the foreground; no key was sent' }
        Assert-That ((Get-RunVerdict 's01a-elevation' $inputNotRun $ok $clean).passed) 'window input not_run (nothing sent) must not fail the run by itself'
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $passed ([pscustomobject]@{ terminated = $true; exit_code = 0 }) $clean).passed) 'a forced termination passed'
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $passed ([pscustomobject]@{ terminated = $false; exit_code = 1 }) $clean).passed) 'an abnormal exit passed'
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $passed ([pscustomobject]@{ terminated = $false; exit_code = 0; contention = 'process Kingmaker (9)' }) $clean).passed) 'contention passed'
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $passed $ok ([pscustomobject]@{ clean = $false })).passed) 'an unclean restoration passed'
        $noRestored = New-Elevation $required; $noRestored.stills = @($stills | Where-Object { $_.name -ne '04-restored.png' })
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $noRestored $ok $clean).passed) 'a missing restored frame passed'
        $teardownError = New-Elevation $required; $teardownError.teardown = [pscustomobject]@{ grounded = $true; error = 'productLanding: boom; ' }
        Assert-That (-not (Get-RunVerdict 's01a-elevation' $teardownError $ok $clean).passed) 'a teardown error passed'
        # Round 5: the persisted verdict enforces what the harness used. From the passing fixture, a sweep trace with one
        # product placement for the nine accepted changes fails, and so does removing only the handoff-acquisition
        # precondition (or only the unmarked same-value handoff); a recorded accepted-change count above the trace fails.
        $oneSweepPlacement = [pscustomobject]@{}; foreach ($property in $writers.PSObject.Properties) { $oneSweepPlacement | Add-Member -NotePropertyName $property.Name -NotePropertyValue $property.Value }
        $oneSweepPlacement | Add-Member -NotePropertyName 'sweep' -NotePropertyValue ([pscustomobject]@{ 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place' = 1 }) -Force
        $problems = @((Get-RunVerdict 's01a-elevation' (New-Elevation $required $oneSweepPlacement) $ok $clean).problems)
        Assert-That ($problems -contains 'writer evidence insufficient: sweep has 1 placement(s) by UnitFlightBody.Place for 9 accepted change(s)') "one sweep placement for nine changes passed: $($problems -join '; ')"
        $noAcquisition = New-Elevation @($required | Where-Object { -not $_.name.StartsWith('interruption precondition (handoff acquisition)') })
        Assert-That ($noAcquisition.checks.Count -eq $required.Count - 1) 'the fixture did not remove exactly the acquisition precondition'
        $problems = @((Get-RunVerdict 's01a-elevation' $noAcquisition $ok $clean).problems)
        Assert-That ($problems.Count -eq 1 -and $problems -contains 'required check missing: interruption precondition (handoff acquisition)') "a run without the handoff-acquisition precondition passed: $($problems -join '; ')"
        $noSameValue = New-Elevation @($required | Where-Object { -not $_.name.StartsWith('interruption: an unmarked writer assigning exactly') })
        Assert-That ((Get-RunVerdict 's01a-elevation' $noSameValue $ok $clean).problems -contains 'required check missing: interruption: an unmarked writer assigning exactly the product''s 3 m') 'a run without the unmarked same-value handoff passed'
        $moreAccepted = New-Elevation @(@($required | Where-Object { -not $_.name.StartsWith('sweep: the writer trace shows only the product') }) + [pscustomobject]@{ name = 'sweep: the writer trace shows only the product''s placement'; passed = $true; data = [pscustomobject]@{ acceptedChanges = 10 } })
        Assert-That (@((Get-RunVerdict 's01a-elevation' $moreAccepted $ok $clean).problems | Where-Object { $_ -like 'writer evidence insufficient: sweep has 9 placement(s)*for 10 accepted*' }).Count -eq 1) 'nine placements for ten recorded accepted changes passed'
        function New-Abort {
            [pscustomobject]@{ status = 'error'; failure = 'InvalidOperationException: harness controlled abort after a confirmed takeoff'; isolation = $isolationRecord; 
                checks = @([pscustomobject]@{ name = 'product loaded and enabled'; passed = $true }, [pscustomobject]@{ name = 'fixture is inside the isolated profile'; passed = $true }, [pscustomobject]@{ name = 'teardown setup: takeoff confirmed airborne before the abort'; passed = $true })
                teardown = [pscustomobject]@{ grounded = $true; productLanded = $true; preObservation = 'failed: harness injected diagnostic read failure'; countReadFailures = @('harness injected ownership-count read failure') } }
        }
        $abort = New-Abort
        Assert-That ((Get-RunVerdict 's01a-teardown' $abort $ok $clean).passed) "the controlled abort did not pass: $((Get-RunVerdict 's01a-teardown' $abort $ok $clean).problems -join '; ')"
        $abort.checks[1].passed = $false
        Assert-That (-not (Get-RunVerdict 's01a-teardown' $abort $ok $clean).passed) 'an abort after a failed isolation check passed'
        $abort = New-Abort; $abort.checks = @($abort.checks | Where-Object { $_.name -notlike 'fixture*' })
        Assert-That (-not (Get-RunVerdict 's01a-teardown' $abort $ok $clean).passed) 'an abort record without the fixture prerequisite passed'
        $abort = New-Abort; $abort.teardown.preObservation = 'failed: NullReferenceException'
        Assert-That (-not (Get-RunVerdict 's01a-teardown' $abort $ok $clean).passed) 'an unrelated diagnostic failure passed as the injected one'
        $abort = New-Abort; $abort.teardown.countReadFailures = @()
        Assert-That (-not (Get-RunVerdict 's01a-teardown' $abort $ok $clean).passed) 'an abort without the injected count failure passed'
        $abort = New-Abort; $abort.teardown.productLanded = $false
        Assert-That (-not (Get-RunVerdict 's01a-teardown' $abort $ok $clean).passed) 'an abort whose product landing did not run passed'
        $abort = New-Abort; $abort.teardown.grounded = $false
        Assert-That (-not (Get-RunVerdict 's01a-teardown' $abort $ok $clean).passed) 'an ungrounded teardown passed'
        function New-Deadline {
            [pscustomobject]@{ status = 'error'; failure = 'System.TimeoutException: scenario reached its deadline'; isolation = $isolationRecord
                checks = @([pscustomobject]@{ name = 'product loaded and enabled'; passed = $true }, [pscustomobject]@{ name = 'fixture is inside the isolated profile'; passed = $true }, [pscustomobject]@{ name = 'deadline setup: takeoff confirmed airborne before the deadline'; passed = $true })
                atInterruption = [pscustomobject]@{ why = 'deadline'; productRecords = 1; carrier = 3.0 }; teardown = [pscustomobject]@{ grounded = $true; productLanded = $true } }
        }
        $deadline = New-Deadline
        Assert-That ((Get-RunVerdict 's01a-deadline' $deadline $ok $clean).passed) "the deadline proof did not pass: $((Get-RunVerdict 's01a-deadline' $deadline $ok $clean).problems -join '; ')"
        $deadline = New-Deadline; $deadline.atInterruption.productRecords = 0
        Assert-That (-not (Get-RunVerdict 's01a-deadline' $deadline $ok $clean).passed) 'a deadline with nothing airborne passed'
        $deadline = New-Deadline; $deadline.atInterruption.productRecords = 'failed: boom'
        Assert-That (-not (Get-RunVerdict 's01a-deadline' $deadline $ok $clean).passed) 'an unread expiry state passed'
        $deadline = New-Deadline; $deadline.failure = 'System.Exception: other'
        Assert-That (-not (Get-RunVerdict 's01a-deadline' $deadline $ok $clean).passed) 'another failure passed as the deadline'
        $deadline = New-Deadline
        Assert-That (-not (Get-RunVerdict 's01a-deadline' $deadline ([pscustomobject]@{ terminated = $true; exit_code = 0 }) $clean).passed) 'a forced termination at the deadline passed'
        # R1-F1: the abort immediately after a refused unload. Teardown must preserve the refusal, classify the inactive
        # product with a live host as a pending unload, let the pending landing finish, settle the unload with a second
        # callback and verify the product inactive with its host stopped.
        function New-UnloadInterrupt {
            [pscustomobject]@{ status = 'error'; failure = 'InvalidOperationException: harness controlled abort immediately after a refused unload'; isolation = $isolationRecord
                checks = @(@($script:RequiredChecks['s01a-unload-interrupt'].Keys) | ForEach-Object { [pscustomobject]@{ name = "$_ (fixture)"; passed = $true } })
                teardown = [pscustomobject]@{ grounded = $true; productLanded = $false; unloadAttempted = $true; unloadFirstCallback = 'refused'; unloadStateAfterAttempt = 'refused-pending: inactive with the host still running'
                    restoreProductActivation = 'skipped: a refused unload is pending; it is settled after the pending release'; productRecordsBeforeSettling = 0; pendingReleaseCompletedByHost = $true
                    secondUnloadReturned = $true; finalProductActive = $false; finalHostRunning = $false; unloadSettled = $true } }
        }
        $interrupt = New-UnloadInterrupt
        Assert-That ((Get-RunVerdict 's01a-unload-interrupt' $interrupt $ok $clean).passed) "the interrupted unload did not pass: $((Get-RunVerdict 's01a-unload-interrupt' $interrupt $ok $clean).problems -join '; ')"
        foreach ($variant in @(
                @{ field = 'unloadFirstCallback'; value = 'unknown (threw or not observed)'; problem = 'teardown did not preserve the refused first unload callback' },
                @{ field = 'unloadStateAfterAttempt'; value = 'shut-down: inactive with the host stopped'; problem = 'teardown did not recognise the inactive product with a live host as a pending unload' },
                @{ field = 'pendingReleaseCompletedByHost'; value = $false; problem = 'the pending landing did not finish on the product''s host before the unload was settled' },
                @{ field = 'secondUnloadReturned'; value = $null; problem = 'teardown did not settle the unload with a second callback' },
                @{ field = 'finalHostRunning'; value = $true; problem = 'the final product state is not inactive with its host stopped' },
                @{ field = 'finalProductActive'; value = $true; problem = 'the final product state is not inactive with its host stopped' },
                @{ field = 'unloadSettled'; value = $false; problem = 'teardown did not record the unload as settled' })) {
            $interrupt = New-UnloadInterrupt; $interrupt.teardown.($variant.field) = $variant.value
            Assert-That ((Get-RunVerdict 's01a-unload-interrupt' $interrupt $ok $clean).problems -contains $variant.problem) "an interrupted unload with $($variant.field)=$($variant.value) passed"
        }
        $interrupt = New-UnloadInterrupt; $interrupt.failure = 'InvalidOperationException: harness controlled abort after a confirmed takeoff'
        Assert-That (-not (Get-RunVerdict 's01a-unload-interrupt' $interrupt $ok $clean).passed) 'another abort passed as the interrupted unload'
        $interrupt = New-UnloadInterrupt; $interrupt.checks = @($interrupt.checks | Where-Object { $_.name -notlike 'unload-interrupt setup: the registered unload callback refused*' })
        Assert-That (-not (Get-RunVerdict 's01a-unload-interrupt' $interrupt $ok $clean).passed) 'an interrupted unload without the observed refusal passed'
    }

    Test-Case 'the source-survey verdict needs the structured observation of all 14 Wings sources' {
        param($lab)
        $clean = [pscustomobject]@{ clean = $true }
        $ok = [pscustomobject]@{ terminated = $false; exit_code = 0; contention = $null }
        $req = $script:RequiredChecks['s03-source-survey']
        $checks = @($req.Keys | ForEach-Object { [pscustomobject]@{ name = "$_ (detail)"; passed = $true } })
        function New-Sources([int] $skip = -1) {
            $list = @()
            for ($i = 0; $i -lt $script:WingsSourceGuids.Count; $i++) {
                if ($i -eq $skip) { continue }
                $g = $script:WingsSourceGuids[$i]
                $list += [pscustomobject]@{ guid = $g; name = $script:WingsSourceNames[$g]; surveyName = $script:WingsSourceNames[$g]; surveyType = 'BlueprintBuff'; surveyExactType = $true; toggle = $(if ($g -ceq $script:MutagenGuid) { 'none' } else { 'ok' }); toggleAbility = $(if ($g -ceq $script:MutagenGuid) { $null } else { $pin = $script:WingsToggles[$g] -split '\|'; [pscustomobject]@{ name = $pin[0]; guid = $pin[1]; applies = $g } }); abilitiesApplyingBuff = $(if ($g -ceq $script:MutagenGuid) { 0 } else { 1 }); verdict = 'ok'; independentMatch = $true
                    signatures = @($script:WingsGraph); independentSignatures = @($script:WingsGraph); objectsWithGuid = 1; canonicalObject = $true }
            }
            return $list
        }
        function New-Survey($sources, $scanned = 81301) {
            $graphComponents = @(
                [pscustomobject]@{ type = 'ACBonusAgainstAttacks'; exactVanillaType = $true; fields = [pscustomobject]@{ ArmorClassBonus = 3; AgainstMeleeOnly = $true; AgainstRangedOnly = $false; Descriptor = 'Dodge'; Value = [pscustomobject]@{ ValueType = 'Simple'; Value = 0 }; NotTouch = $false; OnlyAttacksOfOpportunity = $false; CheckArmorCategory = $false; NoShield = $false } },
                [pscustomobject]@{ type = 'AddConditionImmunity'; exactVanillaType = $true; fields = [pscustomobject]@{ Condition = 'DifficultTerrain' } },
                [pscustomobject]@{ type = 'BuffDescriptorImmunity'; exactVanillaType = $true; fields = [pscustomobject]@{ Descriptor = 'Ground'; CheckFact = $false; IgnoreFeature = $null } })
            # 56 candidates: the 14 Wings and 42 other facts.
            $candidateList = @($script:WingsSourceGuids | ForEach-Object { [pscustomobject]@{ name = $script:WingsSourceNames[$_]; guid = $_; type = 'BlueprintBuff'; wings = $true } })
            # The 13 toggles, with the activation settings the ledger cites, then 29 other facts.
            foreach ($bg in @($script:WingsToggles.Keys)) {
                $tp = $script:WingsToggles[$bg] -split '\|'
                $candidateList += [pscustomobject]@{ name = $tp[0]; guid = $tp[1]; type = 'BlueprintActivatableAbility'; wings = $false
                    components = @([pscustomobject]@{ type = 'RestrictionHasFact'; exactVanillaType = $false; fields = [pscustomobject]@{ Feature = [pscustomobject]@{ guid = $script:MutagenGuid }; Not = $true } })
                    fields = [pscustomobject]@{ Group = 'Wings'; ActivationType = 'Immediately'; IsOnByDefault = $true; DeactivateImmediately = $true; OnlyInCombat = $false
                        DeactivateIfCombatEnded = $false; DeactivateIfOwnerDisabled = $false; DeactivateIfOwnerUnconscious = $false; Buff = [pscustomobject]@{ guid = $bg } } }
            }
            for ($k = 0; $k -lt 29; $k++) { $candidateList += [pscustomobject]@{ name = "OtherFact$k"; guid = ('{0:x32}' -f $k); type = 'BlueprintFeature'; wings = $false } }
            $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
                savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
            [pscustomobject]@{ status = 'passed'; checks = $checks; teardown = [pscustomobject]@{ grounded = $true }; isolation = $isolation
                sourceSurvey = [pscustomobject]@{ blueprintsScanned = $scanned; candidateFacts = 56; candidateNames = @($candidateList | ForEach-Object { $_.name })
                    candidateRows = @($candidateList | ForEach-Object { [pscustomobject]@{ name = $_.name; guid = $_.guid; type = $_.type } })
                    candidateDetails = @($candidateList | ForEach-Object { [pscustomobject]@{ name = $_.name; guid = $_.guid; type = $_.type; fields = $(if ($null -ne $_.PSObject.Properties['fields']) { $_.fields } else { [pscustomobject]@{} }); components = $(if ($_.wings) { ,$graphComponents } elseif ($null -ne $_.PSObject.Properties['components']) { ,$_.components } else { ,([object[]]::new(0)) }) } })
                    toggleScanReadFailures = 0
                    ruledOutNamesFound = @()
                    flyer = [pscustomobject]@{ name = 'Flight Tester'; race = 'HumanRace'; classes = @('FighterClass 1'); features = @(); buffs = @(); activatable = @() }
                    registry = [pscustomobject]@{ ready = $true; crossChecked = 14; flyerActiveSource = 'none'; sources = @($sources) }
                    airborne = [pscustomobject]@{ guid = '70cffb448c132fa409e49156d013b175'; units = 67; complete = $true }; abilitiesNamedFly = @('FlyTest', 'FlyTrampleTest') } }
        }
        $good = Get-RunVerdict 's03-source-survey' (New-Survey (New-Sources)) $ok $clean
        Assert-That $good.passed "the complete observation failed: $($good.problems -join '; ')"
        $labelsOnly = New-Survey (New-Sources); $labelsOnly.PSObject.Properties.Remove('sourceSurvey')
        Assert-That ((Get-RunVerdict 's03-source-survey' $labelsOnly $ok $clean).problems -contains 'source survey observation missing') 'passing labels without the observation passed'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey (New-Sources 3)) $ok $clean).passed) 'a missing source passed'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey (New-Sources) 1000) $ok $clean).passed) 'a tiny scan passed'
        $wrongGraph = New-Sources; $wrongGraph[0].signatures = @($script:WingsGraph[0], $script:WingsGraph[1])
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $wrongGraph) $ok $clean).passed) 'a different graph passed'
        $ownDiffers = New-Sources; $ownDiffers[1].independentSignatures = @($script:WingsGraph[0].Replace(':+3:', ':+2:'), $script:WingsGraph[1], $script:WingsGraph[2])
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $ownDiffers) $ok $clean).passed) 'a graph the survey saw differently passed'
        $wrongName = New-Sources; $wrongName[6].surveyName = 'BuffWingsCopy'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $wrongName) $ok $clean).passed) 'a renamed object passed'
        $noName = New-Sources; $noName[7].PSObject.Properties.Remove('name')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $noName) $ok $clean).passed) 'a source row without a name passed'
        $coerced = New-Sources; $coerced[8].objectsWithGuid = '1'; $coerced[8].canonicalObject = 'True'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $coerced) $ok $clean).passed) 'string-typed count and flag passed'
        $joined = New-Sources; $joined[9].signatures = ($script:WingsGraph -join '|')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $joined) $ok $clean).passed) 'one joined string passed as the graph'
        $wrapped = New-Sources; $wrapped[10].canonicalObject = @($true); $wrapped[11].objectsWithGuid = @(1)
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $wrapped) $ok $clean).passed) 'one-element arrays passed as a flag and a count'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey (New-Sources) 49999.9) $ok $clean).passed) 'a fractional scan count passed'
        $extraEmpty = New-Survey (New-Sources); $extraEmpty.sourceSurvey.registry.sources = @($extraEmpty.sourceSurvey.registry.sources) + ,@()
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $extraEmpty $ok $clean).passed) '14 rows plus an empty array passed'
        $nested = New-Survey (New-Sources); $nested.sourceSurvey.registry.sources = ,@($nested.sourceSurvey.registry.sources)
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $nested $ok $clean).passed) 'all 14 rows nested in one array passed'
        $noCandidates = New-Survey (New-Sources); $noCandidates.sourceSurvey.PSObject.Properties.Remove('candidateFacts')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $noCandidates $ok $clean).passed) 'a survey without its candidate observation passed'
        $noFlyer = New-Survey (New-Sources); $noFlyer.sourceSurvey.PSObject.Properties.Remove('flyer')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $noFlyer $ok $clean).passed) 'a survey without its flyer observation passed'
        foreach ($observed in @($null, 'BuffWingsDraconicRed', 'lookup failed')) {
            $lookup = New-Survey (New-Sources); $lookup.sourceSurvey.registry.flyerActiveSource = $observed
            Assert-That (-not (Get-RunVerdict 's03-source-survey' $lookup $ok $clean).passed) "a flyer active-source observation of '$observed' passed"
        }
        $renamed = New-Sources; $renamed[3].toggleAbility = [pscustomobject]@{ name = 'AbilityWingsOther'; guid = $renamed[3].toggleAbility.guid; applies = $renamed[3].guid }
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $renamed) $ok $clean).passed) 'a toggle other than the pinned ability passed'
        $noField = New-Survey (New-Sources); $noField.sourceSurvey.candidateDetails[1].components = @($noField.sourceSurvey.candidateDetails[1].components | ForEach-Object { if ($_.type -eq 'AddConditionImmunity') { [pscustomobject]@{ type = $_.type; fields = [pscustomobject]@{} } } else { $_ } })
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $noField $ok $clean).passed) 'a Wings detail without a signature field passed'
        $contradiction = New-Survey (New-Sources); $c0 = $contradiction.sourceSurvey.candidateDetails[0]; $c0.components = @($c0.components | ForEach-Object { if ($_.type -eq 'ACBonusAgainstAttacks') { $nf = $_.fields.PSObject.Copy(); $nf.ArmorClassBonus = 2; [pscustomobject]@{ type = $_.type; fields = $nf } } else { $_ } })
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $contradiction $ok $clean).passed) 'a Wings detail contradicting the signatures (+2) passed'
        $offDefault = New-Survey (New-Sources); $ab = @($offDefault.sourceSurvey.candidateDetails | Where-Object { $_.type -eq 'BlueprintActivatableAbility' })[0]; $ab.fields = $ab.fields.PSObject.Copy(); $ab.fields.IsOnByDefault = $false
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $offDefault $ok $clean).passed) 'a toggle not on by default passed'
        $emptyIdentity = New-Sources; $emptyIdentity[2].toggleAbility = [pscustomobject]@{ name = @(); guid = @(); applies = @() }
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $emptyIdentity) $ok $clean).passed) 'an empty toggle identity passed'
        $nullFact = New-Survey (New-Sources); $c3 = $nullFact.sourceSurvey.candidateDetails[3]; $c3.components = @($c3.components | ForEach-Object { if ($_.type -eq 'BuffDescriptorImmunity') { $nf = $_.fields.PSObject.Copy(); $nf.CheckFact = $null; [pscustomobject]@{ type = $_.type; exactVanillaType = $true; fields = $nf } } else { $_ } })
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $nullFact $ok $clean).passed) 'a null CheckFact read as false passed'
        $foreignComp = New-Survey (New-Sources); $c4 = $foreignComp.sourceSurvey.candidateDetails[4]; $c4.components = @($c4.components | ForEach-Object { [pscustomobject]@{ type = $_.type; exactVanillaType = $false; fields = $_.fields } })
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $foreignComp $ok $clean).passed) 'components not of the game''s exact type passed'
        $stringFlag = New-Survey (New-Sources); $ab2 = @($stringFlag.sourceSurvey.candidateDetails | Where-Object { $_.type -eq 'BlueprintActivatableAbility' })[1]; $ab2.fields = $ab2.fields.PSObject.Copy(); $ab2.fields.IsOnByDefault = 'True'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $stringFlag $ok $clean).passed) 'a string IsOnByDefault passed'
        $noLockout = New-Survey (New-Sources); $ab3 = @($noLockout.sourceSurvey.candidateDetails | Where-Object { $_.type -eq 'BlueprintActivatableAbility' })[2]; $ab3.components = @()
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $noLockout $ok $clean).passed) 'a toggle without the mutagen restriction passed'
        $mutagenIdentity = New-Sources; $mutagenIdentity[13].toggleAbility = [pscustomobject]@{ name = 'AbilityWingsAngel'; guid = '13143852b74718144ac4267b949615f0'; applies = $mutagenIdentity[13].guid }
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $mutagenIdentity) $ok $clean).passed) 'a mutagen row with a toggle identity passed'
        $fewer = New-Survey (New-Sources); $fewer.sourceSurvey.candidateFacts = 55
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $fewer $ok $clean).passed) 'a candidate count other than the published 56 passed'
        $partial = New-Survey (New-Sources) 50000
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $partial $ok $clean).passed) 'a partial blueprint scan passed'
        $unreadToggles = New-Survey (New-Sources); $unreadToggles.sourceSurvey.toggleScanReadFailures = 1
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $unreadToggles $ok $clean).passed) 'a toggle scan with unreadable abilities passed'
        $emptyDetail = New-Survey (New-Sources); $emptyDetail.sourceSurvey.candidateDetails[2].components = @()
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $emptyDetail $ok $clean).passed) 'a Wings detail without its components passed'
        $swappedDetail = New-Survey (New-Sources); $swappedDetail.sourceSurvey.candidateDetails[4].guid = $swappedDetail.sourceSurvey.candidateDetails[5].guid
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $swappedDetail $ok $clean).passed) 'a detail not matching its row by GUID passed'
        foreach ($empty in @(@(), @('Flight Tester'))) {
            $arrName = New-Survey (New-Sources); $arrName.sourceSurvey.flyer.name = $empty
            Assert-That (-not (Get-RunVerdict 's03-source-survey' $arrName $ok $clean).passed) 'an array flyer name passed'
            $arrGuid = New-Survey (New-Sources); $arrGuid.sourceSurvey.airborne.guid = @($empty | ForEach-Object { '70cffb448c132fa409e49156d013b175' })
            Assert-That (-not (Get-RunVerdict 's03-source-survey' $arrGuid $ok $clean).passed) 'an array Airborne GUID passed'
        }
        $flightSpell = New-Survey (New-Sources); $flightSpell.sourceSurvey.ruledOutNamesFound = @('Flight (BlueprintAbility)')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $flightSpell $ok $clean).passed) 'a blueprint named Flight passed'
        $zeroAirborne = New-Survey (New-Sources); $zeroAirborne.sourceSurvey.airborne.units = 0
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $zeroAirborne $ok $clean).passed) 'an Airborne count other than the published 67 passed'
        $stringComplete = New-Survey (New-Sources); $stringComplete.sourceSurvey.airborne.complete = 'True'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $stringComplete $ok $clean).passed) 'a string completeness flag passed'
        $joinedFly = New-Survey (New-Sources); $joinedFly.sourceSurvey.abilitiesNamedFly = @('FlyTest,FlyTrampleTest')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $joinedFly $ok $clean).passed) 'one joined Fly string passed'
        $mutagenToggle = New-Sources; $mutagenToggle[13].abilitiesApplyingBuff = 1
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $mutagenToggle) $ok $clean).passed) 'an ability toggling the mutagen buff passed'
        $otherTester = New-Survey (New-Sources); $otherTester.sourceSurvey.flyer.name = 'Valerie'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $otherTester $ok $clean).passed) 'a flyer other than Flight Tester passed'
        $wingFeature = New-Survey (New-Sources); $wingFeature.sourceSurvey.flyer.features = @('FeatureWingsDraconicRed')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $wingFeature $ok $clean).passed) 'a flyer with a Wings feature passed'
        $dupGuid = New-Survey (New-Sources); $dupGuid.sourceSurvey.candidateRows[1].guid = $dupGuid.sourceSurvey.candidateRows[0].guid
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $dupGuid $ok $clean).passed) 'a duplicate candidate GUID passed'
        $noDetails = New-Survey (New-Sources); $noDetails.sourceSurvey.PSObject.Properties.Remove('candidateDetails')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $noDetails $ok $clean).passed) 'a survey without its detailed candidates passed'
        $swapped = New-Sources; $swapped[3].toggle = 'applies BuffWingsDraconicBlue'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $swapped) $ok $clean).passed) 'a toggle applying another row''s buff passed'
        $incomplete = New-Survey (New-Sources); $incomplete.sourceSurvey.airborne.complete = $false
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $incomplete $ok $clean).passed) 'an incomplete Airborne scan passed'
        $moreFly = New-Survey (New-Sources); $moreFly.sourceSurvey.abilitiesNamedFly = @('FlyTest', 'FlyTrampleTest', 'FeatheredFly')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $moreFly $ok $clean).passed) 'a Fly inventory beyond the published one passed'
        $levelled = New-Survey (New-Sources); $levelled.sourceSurvey.flyer.classes = @('FighterClass 5')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $levelled $ok $clean).passed) 'a flyer other than Fighter 1 passed'
        $winged = New-Survey (New-Sources); $winged.sourceSurvey.flyer.activatable = @('AbilityWingsDraconicRed')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $winged $ok $clean).passed) 'a fixture flyer with Wings passed'
        $noRows = New-Survey (New-Sources); $noRows.sourceSurvey.PSObject.Properties.Remove('candidateRows')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $noRows $ok $clean).passed) 'a survey without candidate rows passed'
        $fewRows = New-Survey (New-Sources); $fewRows.sourceSurvey.candidateFacts = 21
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $fewRows $ok $clean).passed) 'candidate rows not reconciling with the count passed'
        $otherFlyer = New-Survey (New-Sources); $otherFlyer.sourceSurvey.flyer.race = 'ElfRace'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $otherFlyer $ok $clean).passed) 'a flyer other than the fixture passed'
        $noFeatures = New-Survey (New-Sources); $noFeatures.sourceSurvey.flyer.PSObject.Properties.Remove('features')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $noFeatures $ok $clean).passed) 'a flyer observation without features passed'
        $missingName = New-Survey (New-Sources); $missingName.sourceSurvey.candidateNames = @($missingName.sourceSurvey.candidateNames | Select-Object -Skip 1)
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $missingName $ok $clean).passed) 'candidate names missing a Wings buff passed'
        $subclass = New-Sources; $subclass[5].surveyExactType = $false
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $subclass) $ok $clean).passed) 'a same-named subclass of BlueprintBuff passed'
        $nullRow = New-Survey (New-Sources); $nullRow.sourceSurvey.registry.sources = @($nullRow.sourceSurvey.registry.sources) + @($null)
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $nullRow $ok $clean).passed) 'an extra null source row passed'
        $wrongType = New-Sources; $wrongType[12].surveyType = 'BlueprintFeature'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $wrongType) $ok $clean).passed) 'a row the survey saw as another type passed'
        $notReady = New-Survey (New-Sources); $notReady.sourceSurvey.registry.ready = $false
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $notReady $ok $clean).passed) 'a receipt saying resolution failed passed'
        $noCross = New-Survey (New-Sources); $noCross.sourceSurvey.registry.crossChecked = 0
        Assert-That (-not (Get-RunVerdict 's03-source-survey' $noCross $ok $clean).passed) 'a receipt with nothing cross-checked passed'
        $wrappedGuid = New-Sources; $wrappedGuid[13].guid = @($wrappedGuid[13].guid); $wrappedGuid[2].verdict = @('ok')
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $wrappedGuid) $ok $clean).passed) 'one-element guid and verdict arrays passed'
        $duplicated = New-Sources; $duplicated[4].objectsWithGuid = 2
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $duplicated) $ok $clean).passed) 'a GUID held by two objects passed'
        $unconfirmed = New-Sources; $unconfirmed[5].independentMatch = $false
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $unconfirmed) $ok $clean).passed) 'a source the survey did not confirm passed'
        $refused = New-Sources; $refused[2].verdict = 'BuffWingsDevil: component graph differs'
        Assert-That (-not (Get-RunVerdict 's03-source-survey' (New-Survey $refused) $ok $clean).passed) 'a mismatched source passed'
    }

    Test-Case 'the takeoff verdict needs each of its own checks, named for 0.5 m, and no elevation evidence' {
        param($lab)
        $clean = [pscustomobject]@{ clean = $true }
        $ok = [pscustomobject]@{ terminated = $false; exit_code = 0; contention = $null }
        $req = $script:RequiredChecks['s06-takeoff-open']
        Assert-That ($null -ne $req -and @($req.Keys).Count -gt 4) 'the takeoff scenario has no required checks of its own'
        $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        function New-Takeoff($checks) { [pscustomobject]@{ status = 'passed'; checks = @($checks); teardown = [pscustomobject]@{ grounded = $true }; isolation = $isolation } }
        $all = @($req.Keys | ForEach-Object { [pscustomobject]@{ name = "$_ (detail)"; passed = $true } })
        # No stills, writer trace or window input: the scenario certifies its own observations by its checks.
        $good = Get-RunVerdict 's06-takeoff-open' (New-Takeoff $all) $ok $clean
        Assert-That $good.passed "the complete takeoff run failed: $($good.problems -join '; ')"
        foreach ($prefix in @($req.Keys)) {
            $without = @($all | Where-Object { -not $_.name.StartsWith($prefix) })
            Assert-That ((Get-RunVerdict 's06-takeoff-open' (New-Takeoff $without) $ok $clean).problems -contains "required check missing: $prefix") "a takeoff run without '$prefix' passed"
        }
        # The old default: checks named for a 3.0 m takeoff do not stand in for the 0.5 m ones.
        $old = @($all | ForEach-Object { [pscustomobject]@{ name = $_.name.Replace('0.5 m', '3.0 m'); passed = $true } })
        Assert-That (-not (Get-RunVerdict 's06-takeoff-open' (New-Takeoff $old) $ok $clean).passed) 'checks named for a 3.0 m takeoff passed as the 0.5 m ones'
        $oneFailed = @($all | ForEach-Object { [pscustomobject]@{ name = $_.name; passed = ($_.name -notlike 'takeoff combat: with less than 0.5 m of movement left the key command*') } })
        Assert-That (-not (Get-RunVerdict 's06-takeoff-open' (New-Takeoff $oneFailed) $ok $clean).passed) 'a failed atomic refusal passed'
    }

    # --- third-party mod sources, fixture selection and the gate's scenarios ----------------------------------------
    function New-StandInMod([string] $Directory, [string] $Id, [string] $Version, [string] $Body) {
        New-Item -ItemType Directory -Force -Path (Join-Path $Directory 'Data') | Out-Null
        Set-Content -LiteralPath (Join-Path $Directory 'Info.json') -Value (@{ Id = $Id; Version = $Version; AssemblyName = 'StandInMod.dll' } | ConvertTo-Json)
        Set-Content -LiteralPath (Join-Path $Directory 'StandInMod.dll') -Value $Body
        Set-Content -LiteralPath (Join-Path $Directory 'Data\table.txt') -Value "$Body data"
    }
    function Get-StagedCount($lab) { return @(Get-ChildItem -LiteralPath (Join-Path $lab.GameCopy 'Mods') -Force).Count }

    Test-Case 'a third-party mod is staged from the lab''s own folder when it keeps one, otherwise from the owner''s installation, and verified against that source' {
        param($lab)
        $installed = Join-Path $lab.OwnerInstall 'Mods\StandInMod'
        New-StandInMod $installed 'StandInMod' '1.0-owner' 'owner bytes'
        $ownerBefore = (Get-TreeManifest (Join-Path $lab.OwnerInstall 'Mods')) -join "`n"
        # No lab folder: the owner's installed mod, as before.
        $staged = Copy-ThirdPartyMod $lab 'StandInMod'
        Assert-That ($staged.source -eq 'owner installation, copied read-only' -and $staged.version -eq '1.0-owner' -and $staged.files -eq 3) "the owner's installed mod was not staged as such: $($staged | ConvertTo-Json -Compress)"
        Assert-That ($staged.assembly_sha256 -eq (Get-Sha256 (Join-Path $installed 'StandInMod.dll'))) 'the staged assembly is not the owner''s'
        Clear-CopyMods $lab
        # The lab's own folder is read in preference, and the receipt says where the mod came from.
        $own = Join-Path $lab.ThirdPartyMods 'StandInMod'
        New-StandInMod $own 'StandInMod' '2.0-lab' 'lab bytes'
        $labBefore = (Get-TreeManifest $lab.ThirdPartyMods) -join "`n"
        $staged = Copy-ThirdPartyMod $lab 'StandInMod'
        Assert-That ($staged.source -eq 'lab third-party-mods folder, copied read-only' -and $staged.version -eq '2.0-lab' -and $staged.files -eq 3) "the lab's own folder was not the source: $($staged | ConvertTo-Json -Compress)"
        Assert-That ((Get-Sha256 (Join-Path $lab.GameCopy 'Mods\StandInMod\StandInMod.dll')) -eq (Get-Sha256 (Join-Path $own 'StandInMod.dll')) -and $staged.assembly_sha256 -eq (Get-Sha256 (Join-Path $own 'StandInMod.dll'))) 'the staged assembly is not the lab folder''s'
        # Neither source was written.
        Assert-That (((Get-TreeManifest (Join-Path $lab.OwnerInstall 'Mods')) -join "`n") -ceq $ownerBefore) 'staging changed the owner''s Mods'
        Assert-That (((Get-TreeManifest $lab.ThirdPartyMods) -join "`n") -ceq $labBefore) 'staging changed the lab''s third-party-mods'
        # A mod neither place holds is refused and nothing is staged for it.
        Assert-Throws { Copy-ThirdPartyMod $lab 'AbsentMod' } 'Neither the lab''s third-party-mods nor the owner''s installation has Mods\AbsentMod' 'a mod that neither source holds'
        Assert-That (-not (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Mods\AbsentMod'))) 'an absent mod left a staged folder'
    }

    Test-Case 'a lab third-party folder that is linked, holds a link, is a file or names another mod is refused, never replaced by the owner''s installation' {
        param($lab)
        New-StandInMod (Join-Path $lab.OwnerInstall 'Mods\StandInMod') 'StandInMod' '1.0-owner' 'owner bytes'
        $elsewhere = Join-Path $root 'elsewhere\StandInMod'
        New-StandInMod $elsewhere 'StandInMod' '9.9-elsewhere' 'redirected bytes'
        New-Item -ItemType Directory -Force -Path $lab.ThirdPartyMods | Out-Null
        $own = Join-Path $lab.ThirdPartyMods 'StandInMod'
        # The folder itself is a junction to a mod elsewhere.
        New-Junction $own $elsewhere
        Assert-Throws { Copy-ThirdPartyMod $lab 'StandInMod' } 'contains a link or junction' 'a junction standing for the lab folder'
        Assert-That ((Get-StagedCount $lab) -eq 0) 'a linked lab folder staged something (or the owner''s installation stood in for it)'
        [IO.Directory]::Delete($own)
        # A junction below a real folder.
        New-StandInMod $own 'StandInMod' '2.0-lab' 'lab bytes'
        New-Junction (Join-Path $own 'Linked') $elsewhere
        Assert-Throws { Copy-ThirdPartyMod $lab 'StandInMod' } 'contains a link or junction' 'a junction below the lab folder'
        Assert-That ((Get-StagedCount $lab) -eq 0) 'a lab folder holding a link staged something'
        [IO.Directory]::Delete((Join-Path $own 'Linked'))
        # The folder's manifest names another mod: the staged copy is refused (restoration empties the copy's Mods).
        Set-Content -LiteralPath (Join-Path $own 'Info.json') -Value (@{ Id = 'OtherMod'; Version = '2.0-lab'; AssemblyName = 'StandInMod.dll' } | ConvertTo-Json)
        Assert-Throws { Copy-ThirdPartyMod $lab 'StandInMod' } "manifest names 'OtherMod'" 'a lab folder holding another mod'
        Clear-CopyMods $lab
        # A file where the folder should be.
        Remove-Item -LiteralPath $own -Recurse -Force
        Set-Content -LiteralPath $own -Value 'not a folder'
        Assert-Throws { Copy-ThirdPartyMod $lab 'StandInMod' } 'is not a folder' 'a file standing for the lab folder'
        Assert-That ((Get-StagedCount $lab) -eq 0) 'a file standing for the lab folder staged something'
    }

    Test-Case 'the Sprint 13 verdicts read the measurements, the stack and the fixture, not only the labels' {
        param($lab)
        # The positive fixtures are the round 4 native records of both stacks (tests/runtime/fixtures/s13), sanitized:
        # only what the verdict reads, unit ids mapped, no paths, engine log lines reduced to their type and load words.
        $dir = Join-Path $PSScriptRoot 'fixtures/s13'
        function Load([string] $Name) {
            # The historical one-list record remains with Sprint 13. The new
            # eight-list contract uses the native player-build survey (173305Z).
            if ($Name -eq 's13-spell-survey.solo') {
                return Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'fixtures/s14/survey.solo.json') | ConvertFrom-Json
            }
            return Get-Content -Raw -LiteralPath (Join-Path $dir "$Name.json") | ConvertFrom-Json
        }
        $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        # The normal verdict path with the record's own labels (all passing) and the run's isolation record added.
        function Verdict($Result) {
            $Result | Add-Member -NotePropertyName isolation -NotePropertyValue $isolation -Force
            return Get-RunVerdict ([string] $Result.scenario) $Result ([pscustomobject]@{ contention = $null; exit_code = 0; terminated = $false }) ([pscustomobject]@{ clean = $true })
        }
        function CheckOf($Result, [string] $Prefix) { @($Result.checks | Where-Object { ([string] $_.name).StartsWith($Prefix) })[0].data }
        function Fails([string] $Name, [scriptblock] $Change, [string] $What) {
            $r = Load $Name
            & $Change $r
            Assert-That (@($r.checks | Where-Object { $_.passed -ne $true }).Count -eq 0) "$What changed a label"
            $v = Verdict $r
            Assert-That (-not $v.passed -and @($v.problems | Where-Object { $_ -notlike 'check failed*' -and $_ -notlike 'required check missing*' }).Count -gt 0) "$What passed the verdict"
        }
        $names = @(Get-ChildItem -LiteralPath $dir -Filter '*.json' | ForEach-Object { $_.BaseName })
        # Stage B changes the cast's flight-source check: its two cast records are Stage B's own native runs.
        Assert-That ($names.Count -eq 14) "expected the 14 native records, found $($names.Count)"
        foreach ($name in $names) { $v = Verdict (Load $name); Assert-That ($v.passed) "the native record $name failed the verdict: $($v.problems -join '; ')" }

        # The cast: acquisition, controls, recipient, expenditure, dispel, stack.
        Fails 's13-spell-cast.solo' { param($r) (CheckOf $r 'fly cast: a Wizard learns').levels = $null } 'null level-up data'
        Fails 's13-spell-cast.solo' { param($r) @((CheckOf $r 'fly cast: a Wizard learns').levels)[-1].selected = $false } 'a level-up where Fly was not chosen'
        Fails 's13-spell-cast.cotw' { param($r) (CheckOf $r 'fly cast: a Sorcerer learns').PSObject.Properties.Remove('levels') } 'a Sorcerer level-up without its levels'
        Fails 's13-spell-cast.solo' { param($r) (CheckOf $r 'fly cast: the effect is a flight source').PSObject.Properties.Remove('activeSource') } 'a grounded control without its source measurement'
        Fails 's13-spell-cast.cotw' { param($r) (CheckOf $r 'fly cast: the effect is a flight source').activeSource = 'BuffWingsDraconicRed' } 'a grounded control naming another source'
        Fails 's13-spell-cast.solo' { param($r) (CheckOf $r 'fly cast: negative control').recognized = $true } 'an injected buff recognized'
        Fails 's13-spell-cast.solo' { param($r) (CheckOf $r 'fly cast: the Wizard''s cast').recipient = 'bystander' } 'a different non-caster recipient'
        Fails 's13-spell-cast.solo' { param($r) (CheckOf $r 'fly cast: the Wizard''s cast').availableAfter = 1 } 'a Wizard cast that spent nothing'
        Fails 's13-spell-cast.cotw' { param($r) (CheckOf $r 'fly cast: the Sorcerer''s self cast').usesAfter = (CheckOf $r 'fly cast: the Sorcerer''s self cast').usesBefore } 'a Sorcerer cast that spent nothing'
        Fails 's13-spell-cast.solo' { param($r) (CheckOf $r 'fly cast: a cancelled cast').PSObject.Properties.Remove('effects') } 'a cancelled cast with no effect measurement'
        Fails 's13-spell-cast.solo' { param($r) (CheckOf $r 'fly cast: a real Dispel Magic').grounded = $false } 'a dispel that left the target airborne'
        Fails 's13-spell-cast.solo' { param($r) (CheckOf $r 'fly cast: a real Dispel Magic').PSObject.Properties.Remove('grounded') } 'a dispel without its grounded result'
        Fails 's13-spell-cast.cotw' { param($r) (CheckOf $r 'fly cast: a real Dispel Magic').failedRolls = 7 } 'a dispel whose failed rolls contradict its rules'
        Fails 's13-spell-cast.cotw' { param($r) $r.modStack.requestedMods = @() } 'Call of the Wild''s effect on the Flight-alone stack'

        # The inventory and the survey: identities, graph, lists, spellbooks, jumps, hooks.
        Fails 's13-spell-inventory.cotw' { param($r) (CheckOf $r 'fly inventory: the spells that grant flight').PSObject.Properties.Remove('granting') } 'an inventory without its graph'
        Fails 's13-spell-inventory.cotw' { param($r) (CheckOf $r 'fly inventory: the Wings identity set').resolved = 0 } 'an empty Wings identity set'
        Fails 's13-spell-inventory.cotw' { param($r) (CheckOf $r 'fly inventory: the product''s verdict').facts = 'action Swift; standard False; duration rank is the caster level True' } 'a swift existing Fly'
        Fails 's13-spell-inventory.solo' { param($r) (CheckOf $r 'fly inventory: spellbooks').PSObject.Properties.Remove('spellbooks') } 'an inventory without its spellbooks'
        Fails 's13-spell-inventory.cotw' { param($r) (CheckOf $r 'fly inventory: spellbooks').spellbooks = @('WizardSpellbook') } 'an inventory missing spellbooks'
        Fails 's13-spell-inventory.cotw' { param($r) (CheckOf $r 'fly inventory: spellbooks').spellbooks = $script:VanillaWizardBooks } 'a Call of the Wild inventory reduced to the vanilla spellbooks'
        Fails 's13-spell-survey.cotw' { param($r) (CheckOf $r 'fly survey: wizard-list spellbooks').spellbooks = $script:VanillaWizardBooks } 'a Call of the Wild survey reduced to the vanilla spellbooks'
        Fails 's13-spell-inventory.solo' { param($r) (CheckOf $r 'fly inventory: spellbooks').spellbooks = $script:CotwWizardBooks } 'Call of the Wild''s spellbooks on Flight alone'
        Fails 's13-spell-inventory.solo' { param($r) (CheckOf $r 'fly inventory: the debug jumps').PSObject.Properties.Remove('jumps') } 'an inventory without its debug-jump observations'
        Fails 's13-spell-inventory.solo' { param($r) @((CheckOf $r 'fly inventory: the debug jumps').jumps)[0].listed = $true } 'a listed debug jump'
        Fails 's13-spell-inventory.solo' { param($r) (CheckOf $r 'fly inventory: Flight''s spell hooks').PSObject.Properties.Remove('after') } 'an inventory without its hook-after measurement'
        Fails 's13-spell-survey.solo' { param($r) $g0 = CheckOf $r 'fly survey: graph'; foreach ($p in @($g0.PSObject.Properties.Name)) { if ($p -ne 'matches') { $g0.PSObject.Properties.Remove($p) } } } 'a graph reduced to its verdict'
        Fails 's13-spell-survey.solo' { param($r) (CheckOf $r 'fly survey: Flight''s spell hooks').PSObject.Properties.Remove('after') } 'a survey without its hook-after measurement'
        Fails 's13-spell-survey.solo' { param($r) (CheckOf $r 'fly survey: one object per Flight GUID').PSObject.Properties.Remove('ability') } 'a survey without its GUID identity observation'
        Fails 's13-spell-survey.cotw' { param($r) (CheckOf $r 'fly survey: one object per Flight GUID').buff = @('KingmakerFlightFlyBuff|x', 'KingmakerFlightFlyBuff|y') } 'two objects for one Flight GUID'
        Fails 's13-spell-survey.cotw' { param($r) (CheckOf $r 'fly survey: genuine Fly').PSObject.Properties.Remove('wizardLevel3') } 'a survey without its level 3 Fly observation'
        Fails 's13-spell-survey.solo' { param($r) (CheckOf $r 'fly survey: lists').lists = @('WizardSpellList@3') } 'only the historical shared list'
        Fails 's13-spell-survey.solo' { param($r) (CheckOf $r 'fly survey: lists').lists += 'ArmagsBladeSpellList@3' } 'an item book'
        Fails 's13-spell-survey.solo' { param($r) (CheckOf $r 'fly survey: lists').duplicates = 1 } 'two entries on one list'
        Fails 's13-spell-survey.solo' { param($r) (CheckOf $r 'fly survey: lists').entries = 1 } 'a false library entry count'
        Fails 's13-spell-survey.solo' { param($r) (CheckOf $r 'fly survey: registration').listed = @('WizardSpellList') } 'a partial registration report'
        Fails 's13-spell-survey.cotw' { param($r) (CheckOf $r 'fly survey: lists').lists += 'WizardSpellList@3' } 'a second Fly beside the provider'

        # The missing-mod chain: baselines, diagnostics, comparisons, the absent writer's walked party, the refusal.
        Fails 's13-learn-write.solo' { param($r) @($r.checks | Where-Object { $_.name -like 'save: learned through level-up*' })[0].data = $null } 'a writer with null level-up data'
        Fails 's13-learn-write.solo' { param($r) $r.trial.state.party = @($r.trial.state.party | Select-Object -First 3) } 'a writer without one of its casters'
        Fails 's13-learn-write.cotw' { param($r) $w = @($r.trial.state.party | Where-Object { @($_.bar) -match 'MemorizedSpell' })[0]; $w.bar = @($w.bar | ForEach-Object { $_ -replace 'uses 1\|engine available', 'uses 0|engine unavailable:none' }) } 'a Wizard shortcut the engine offers no use'
        foreach ($sc in @('s13-learn-write.solo', 's13-learn-read.cotw', 's13-learn-absent.solo')) {
            Fails $sc { param($r) $r.trial.loadErrors = @() } "$sc with empty load lines for nonzero counts"
            Fails $sc { param($r) $r.trial.loadLogCounts.warnings = [int] $r.trial.loadLogCounts.warnings + 1 } "$sc with counts that contradict its lines"
            Fails $sc { param($r) $r.trial.PSObject.Properties.Remove('loadLogCounts') } "$sc without its load counts"
            Fails $sc { param($r) $r.trial.loadErrors = @($r.trial.loadErrors | ForEach-Object { $_ -replace '\A[A-Za-z]+\|', '' }) } "$sc with untyped load lines"
        }
        Fails 's13-learn-absent.solo' { param($r) $r.trial.loadErrors = @($r.trial.loadErrors | ForEach-Object { $_ -replace 'LoadGameException', 'Other' }) } 'a refusal whose retained lines contradict its exception claim'
        Fails 's13-learn-absent.solo' { param($r) $r.trial.loadProblem = 'Exception|something else' } 'a refusal whose load problem is not a retained line'
        Fails 's13-learn-absent.solo' { param($r) $r.trial.loadProblem = @($r.trial.loadErrors)[0] } 'a refusal naming an unrelated retained line as its problem'
        Fails 's13-learn-read.cotw' { param($r) $r.trial.loadErrors = @($r.trial.loadErrors) + @('Warning|Failed to find blueprint for an entry'); $r.trial.loadLogCounts.warnings = [int] $r.trial.loadLogCounts.warnings + 1 } 'a reader with a missing-blueprint warning and no load problem'
        Fails 's13-learn-read.solo' { param($r) $r.trial.loadErrors = @($r.trial.loadErrors | ForEach-Object { ($_ -split '\|', 2)[0] + '|' }) } 'diagnostic lines reduced to their type prefixes'
        Fails 's13-learn-absent-write.cotw' { param($r) $m = @($r.trial.afterWalk.party)[1]; $m.state.hp = [int] $m.state.hp - 1 } 'a post-walk member whose unrelated state changed'
        Fails 's13-learn-absent-write.cotw' { param($r) $m = @($r.trial.afterWalk.party)[0]; $m.state.grounded = $false } 'an ungrounded post-walk member'
        Fails 's13-learn-absent-write.cotw' { param($r) $a = @($r.trial.afterWalk.party); $s0 = $a[0].state; $a[0].state = $a[1].state; $a[1].state = $s0 } 'post-walk member states substituted between characters'
        Fails 's13-learn-read.cotw' { param($r) @($r.trial.state.party)[2].state.stats = [pscustomobject]@{} } 'a reader member without its ability scores'
        # The non-caster member of the Call of the Wild absent reader (empty bar, no effects): its identity, current HP and
        # action inventories are still required, and identities are unique.
        function Plain($r) { @($r.trial.state.party | Where-Object { @($_.bar).Count -eq 0 -and @($_.flyEffects).Count -eq 0 })[0] }
        Fails 's13-learn-absent.cotw' { param($r) (Plain $r).PSObject.Properties.Remove('unit') } 'a non-caster member without its identity'
        Fails 's13-learn-absent.cotw' { param($r) (Plain $r).state.PSObject.Properties.Remove('hp') } 'a non-caster member without its current HP'
        Fails 's13-learn-absent.cotw' { param($r) (Plain $r).state.PSObject.Properties.Remove('abilities') } 'a non-caster member without its abilities'
        Fails 's13-learn-absent.cotw' { param($r) (Plain $r).state.PSObject.Properties.Remove('toggles') } 'a non-caster member without its toggles'
        Fails 's13-learn-absent.cotw' { param($r) (Plain $r).unit = @($r.trial.state.party)[0].unit } 'a repeated member identity'
        Fails 's13-learn-read.solo' { param($r) $r.trial.loadGameException = $true } 'a load-failure claim on a clean load'
        Fails 's13-learn-read.solo' { param($r) foreach ($m in $r.trial.state.party) { $m.bar = @(); $m.flyEffects = @(); $m.books = @() } } 'four empty reader members'
        Fails 's13-learn-return.cotw' { param($r) $r.modStack.requestedMods = @() } 'a returning reader holding the other stack''s spell'
        Fails 's13-learn-read.cotw' { param($r) $r.trial.PSObject.Properties.Remove('difference') } 'a reader without its comparison'
        Fails 's13-learn-absent.cotw' { param($r) $r.trial.walk.ok = $false } 'an absent load without its walk'
        Fails 's13-learn-absent-write.cotw' { param($r) $r.trial.PSObject.Properties.Remove('afterWalk') } 'an absent writer without its party after the walk'
        Fails 's13-learn-absent-write.cotw' { param($r) $r.trial.afterWalk.party = @($r.trial.afterWalk.party | Select-Object -First 3) } 'an absent writer whose walked party lost a member'
        Fails 's13-learn-absent-write.cotw' { param($r) $w = @($r.trial.afterWalk.party | Where-Object { @($_.bar) -match 'MemorizedSpell' })[0]; $w.bar = @($w.bar | ForEach-Object { $_ -replace 'slot 3:0:available', 'slot 3:1:spent' }) } 'an absent writer whose walked Wizard shortcut holds the spent copy'
        Fails 's13-learn-absent-write.cotw' { param($r) $m = @($r.trial.afterWalk.party)[0]; Assert-That (@($m.bar).Count -ge 2) 'the main character has ordinary shortcuts'; $m.bar = @($m.bar | Select-Object -Skip 1) } 'an absent writer whose walked party lost an ordinary shortcut (the baseline still holds)'
        Fails 's13-learn-absent.solo' { param($r) $r.trial.PSObject.Properties.Remove('archiveUnchanged') } 'a refusal without its archive comparison'
        Fails 's13-learn-absent.solo' { param($r) $r.trial.archiveUnchanged = $false } 'a refusal whose archive comparison is false'
        Fails 's13-learn-absent.solo' { param($r) $r.trial.countedHash = ('c' * 64) } 'a refusal with a conflicting final hash'
        Fails 's13-learn-absent.solo' { param($r) $r.trial.archiveComparison = 'byte-identical' } 'a byte-identical claim with differing hashes'
        Fails 's13-learn-absent.solo' { param($r) $r.trial.unresolvedGuids = @($r.trial.unresolvedGuids) + @('c' * 32) } 'a refusal with another missing blueprint'
        Fails 's13-learn-absent.solo' { param($r) $r.trial.prepared = 1 } 'a refusal with a save prepared'
        Fails 's13-learn-absent.solo' { param($r) $r.modStack.requestedMods = @('CallOfTheWild') } 'a refused load on the Call of the Wild stack'

        # The fixture: its approved name and its own bytes, for every Sprint 13 scenario.
        $fixture = 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks'
        Assert-SpellRun 's13-spell-cast' $fixture @() @() $script:SeedHash
        Assert-Throws { Assert-SpellRun 's13-spell-cast' 'FLIGHT_FIXTURE_NO_MODS_SEED.master.zks' @() @() $script:SeedHash } 'fast-start' 'another fixture'
        Assert-Throws { Assert-SpellRun 's13-spell-inventory' $fixture @() @() ('0' * 64) } 'own bytes' 'other bytes under the approved name'
        Assert-Throws { Assert-SpellRun 's13-spell-cast' $fixture @([pscustomobject]@{ id = 'CallOfTheWild'; version = '1.14.4c-2.0'; assembly_sha256 = '0'; settings_sha256 = '0' }) @('CallOfTheWild') $script:SeedHash } 'Call of the Wild' 'another Call of the Wild build'
    }

    Test-Case 'the Stage C verdicts read each descent''s frame samples, its cause, the dispel rules, the casters and the settlement, not only the labels' {
        param($lab)
        # The positive fixtures are Stage C's native records of both stacks (tests/runtime/fixtures/s13c), sanitized as the
        # Stage A and B fixtures are (unit ids become u1, u2..., consistently within a record).
        $dir = Join-Path $PSScriptRoot 'fixtures/s13c'
        # The round-10 records include the unpaused toolbar presses and native effect maps.
        function Load([string] $Name) { return Get-Content -Raw -LiteralPath (Join-Path $dir "$Name.json") | ConvertFrom-Json }
        $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        function Verdict($Result) {
            $Result | Add-Member -NotePropertyName isolation -NotePropertyValue $isolation -Force
            return Get-RunVerdict ([string] $Result.scenario) $Result ([pscustomobject]@{ contention = $null; exit_code = 0; terminated = $false }) ([pscustomobject]@{ clean = $true })
        }
        function StageOf($Result) { @($Result.stages | Where-Object { $_.label -like 'fly-descent*' })[0].record }
        function Fails([string] $Name, [scriptblock] $Change, [string] $What) {
            $r = Load $Name
            & $Change $r
            Assert-That (@($r.checks | Where-Object { $_.passed -ne $true }).Count -eq 0) "$What changed a label"
            $v = Verdict $r
            Assert-That (-not $v.passed -and @($v.problems | Where-Object { $_ -notlike 'check failed*' -and $_ -notlike 'required check missing*' }).Count -gt 0) "$What passed the verdict"
        }
        function Field($Effect, [int] $Index, [string] $Value) { $f = $Effect -split '\|'; $f[$Index] = $Value; return ($f -join '|') }
        function Removal($Descent) { $rows = @($Descent.samples); for ($i = 0; $i -lt $rows.Count; $i++) { if ($rows[$i][9] -eq $true) { return $i } }; return -1 }
        $names = @(Get-ChildItem -LiteralPath $dir -Filter '*.json' | ForEach-Object { $_.BaseName })
        Assert-That ($names.Count -eq 4) "expected Stage C's 4 native records, found $($names.Count)"
        foreach ($name in $names) { $v = Verdict (Load $name); Assert-That ($v.passed) "the native record $name failed the verdict: $($v.problems -join '; ')" }

        Fails 's13-fly-descent-turn-open.solo' { param($r)
            (StageOf $r).order.atSettlement | Add-Member -NotePropertyName standardCooldown -NotePropertyValue 3 -Force
        } 'a standard action charged during the dispel'

        # The samples themselves.
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).expiry.samples = @() } 'a descent with no samples'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).low.PSObject.Properties.Remove('samples') } 'a descent with its samples removed'
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).dispel; $k = Removal $d; $d.samples = @($d.samples | Select-Object -Skip $k) } 'a descent not observed before its removal'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).expiry.derived.PSObject.Properties.Remove('maxDrift') } 'a descent without its drift'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).wings.derived.maxDrift = -0.1 } 'a negative drift'
        Fails 's13-fly-descent-open.cotw' { param($r) $d = (StageOf $r).expiry; $k = Removal $d; $d.samples[$k + 3][3] = [double] $d.samples[$k + 3][3] + 0.3 } 'a sideways move in the samples'
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).low; $rows = @($d.samples); $k = Removal $d
            for ($i = $k + 1; $i -lt $rows.Count; $i++) { if ([double] $rows[$i][6] -lt 0) { $rows[$i - 1][6] = 0.5; break } } } 'a stop at 0.5 m and a drop'
        Fails 's13-fly-descent-open.cotw' { param($r) $d = (StageOf $r).expiry; $rows = @($d.samples)
            for ($i = 1; $i -lt $rows.Count; $i++) { if ($rows[$i][10] -eq $true -and $rows[$i - 1][10] -eq $true) { $rows[$i][3] = [double] $rows[$i][3] + 0.2; break } } } 'a move while paused'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $d = (StageOf $r).dispelDescent; $k = Removal $d; foreach ($row in @($d.samples | Select-Object -Skip ($k + 1))) { $row[1] = [double] $row[1] * 2 } } 'twice the game time in the samples'
        # Actors, effects and reports.
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).expiry.boundEffect = 'KingmakerFlightFlyBuff#1' } 'a descent bound to an unrelated effect'
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $s.cast.effects = @(Field $s.cast.effects[0] 2 'u99') } 'the Fly cast by another caster'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) $s = StageOf $r; $s.cast.effects = @(Field $s.cast.effects[0] 2 'u99') } 'a mismatched first-turn cast'
        Fails 's13-fly-descent-turn-open.solo' { param($r) (StageOf $r).order.PSObject.Properties.Remove('probe') } 'a paid order without its probe'
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $s.expiry.last = $s.dispel.last } 'a stale descent report'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).expiry.orderDuringDescent.accepted = $true } 'an accepted command with a refusal flag'
        Fails 's13-fly-descent-open.cotw' { param($r) $r.modStack.requestedMods = @() } 'Call of the Wild''s record on Flight alone'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $r.modStack.requestedMods = @('CallOfTheWild') } 'Flight alone''s record on Call of the Wild'
        # The dispel rules.
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).dispel; $d.attempts = @($d.attempts[1]) } 'no failed dispel'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).dispel.attempts[0].boundRule = $null } 'a missing dispel rule'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).dispel.attempts[0].boundRule.buff = 'BuffWingsDraconicRed#1' } 'an unrelated buff in the dispel rule'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).dispel.attempts[1].boundRule.initiator = 'u99' } 'a dispel by another caster'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).dispel.attempts[0].boundRule.success = $true } 'contradictory dispel results'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) $o = (StageOf $r).order; foreach ($rule in @($o.rules)) { $rule.target = 'u99' } } 'a turn dispel on another target'
        # Casters and settlement.
        Fails 's13-fly-descent-open.cotw' { param($r) $c = (StageOf $r).secondCaster; $c.secondCaster = $c.firstCaster } 'a second caster who is the first'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).secondCaster.descendedAfter = $true } 'a replacement that descended'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $o = (StageOf $r).order; $o.afterLanding.settlements = [int] $o.afterLanding.settlements + 1 } 'a second settlement'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) $o = (StageOf $r).order; $o.afterLanding.remainingSeconds = [double] $o.afterLanding.remainingSeconds - 0.5 } 'a debit after the settlement'
        Fails 's13-fly-descent-turn-open.solo' { param($r) (StageOf $r).order.afterLanding.standard = $false } 'the standard action lost through the descent'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) (StageOf $r).order.movedAfterLoss = 0.24 } 'a move after the dispel'
        # Round 3 (Codex R1-F9, R1-F11 of stage C): the release, frame continuity, the cells' presence and fields, the cast
        # instance and the recipient, the probe and the settlement arithmetic, the controller's landing.
        function Release($Descent) { $rows = @($Descent.samples); $k = Removal $Descent; for ($i = $k + 1; $i -lt $rows.Count; $i++) { if ([double] $rows[$i][6] -lt 0) { return $i } }; return -1 }
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).expiry; $d.samples[(Release $d)][7] = -9.0 } 'no support found at the release'
        Fails 's13-fly-descent-open.cotw' { param($r) $d = (StageOf $r).low; $d.samples[(Release $d)][5] = 0.4 } 'a nonzero carrier at the release'
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).dispel; $k = Removal $d; $d.samples[$k + 2][0] = [long] $d.samples[$k + 2][0] + 5 } 'skipped frames'
        Fails 's13-fly-descent-open.solo' { param($r) $o = Load 's13-fly-descent-open.cotw'; (StageOf $r).low = (StageOf $o).low } 'the low cell substituted from the other stack'
        Fails 's13-fly-descent-open.cotw' { param($r) $e = (StageOf $r).expiry; $e.effectBefore = Field $e.effectBefore 9 '12345' } 'a mismatched cast instance'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).flyerName = 'Somebody Else' } 'a mismatched actor'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).PSObject.Properties.Remove('controls') } 'a missing controls record'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).PSObject.Properties.Remove('helpless') } 'a missing helpless record'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).PSObject.Properties.Remove('interrupted') } 'a missing interruption record'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).PSObject.Properties.Remove('aim') } 'a missing aim record'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).controls.PSObject.Properties.Remove('movedAfterRemoval') } 'a missing displacement'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).controls.movedAfterClick = -0.1 } 'a negative displacement'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) (StageOf $r).order.probe = [pscustomobject]@{} } 'an empty probe'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $o = (StageOf $r).order; $o.atSettlement.lastSettlement = ([string] $o.atSettlement.lastSettlement) -replace 'walked=[0-9.]+', 'walked=9.9999'
            $o.afterLanding.lastSettlement = $o.atSettlement.lastSettlement } 'inconsistent settlement amounts'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).wings.landingConfirmed = $false } 'a landing the controller did not confirm'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) (StageOf $r).dispelDescent.pendingReleases = 1 } 'a release still pending'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).interrupted.admitted = $false } 'an interruption without its admission'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).aim.committed = 1 } 'an aim carried out during the descent'
        # Round 4 (Codex R1-F9 of stage C): each drop is driven by the preceding sample's delta; the final partial step by
        # the last owned sample's; the harness's time summary agrees with the samples when it states that rule.
        function LastOwned($Descent) { return (Release $Descent) - 1 }
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).expiry; $k = Removal $d; $d.samples[$k + 10][1] = [double] $d.samples[$k + 10][1] * 2 } 'one frame''s delta not matching its drop'
        Fails 's13-fly-descent-open.cotw' { param($r) $d = (StageOf $r).dispel; $d.samples[(LastOwned $d)][1] = 0.001 } 'a final partial step longer than its own frame''s drop'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) $d = (StageOf $r).expiry; $d.derived.durationGameSeconds = [double] $d.derived.durationGameSeconds + 0.04 } 'a time summary that disagrees with its samples'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $d = (StageOf $r).dispelDescent; $d.derived.appliedSeconds = [double] $d.derived.appliedSeconds - 0.04 } 'an applied-time summary that disagrees with its samples'
        # (Codex R1-F11 of stage C) The support at the release within the ground-contact tolerance, and its summary.
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).low; $d.samples[(Release $d)][7] = 0.12; $d.derived.supportAtRelease = 0.12 } 'a positive release clearance'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).wings.derived.supportAtRelease = 0.03 } 'a support summary that disagrees with its samples'
        # The aim's click and refusal evidence.
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).aim.commit.message = 'Flight Tester: moving.' } 'an aim click without the descent''s reason'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).aim.movesRefused = 0 } 'an aim click not refused'
        Fails 's13-fly-descent-open.solo' { param($r) $a = (StageOf $r).aimSpellOnly; $a.commit.message = ([string] $a.commit.message) -replace 'the Fly spell has ended: the character is drifting down to the ground', 'no flight source'
        } 'a spell-only aim refused for a missing source, not the descent'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).aimSpellOnly.commit.aimActive = $true } 'a spell-only aim started during the descent'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).aimSpellOnly.commit.committed = 1 } 'a spell-only aim that committed an order'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).aimSpellOnly.settlementsAdded = 1 } 'a spell-only aim that spent movement'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).aimSpellOnly.activeSourceDuring = 'BuffWingsDraconicRed#3' } 'a spell-only aim with the Wings active'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).PSObject.Properties.Remove('aimSpellOnly') } 'a missing spell-only aim record'
        # The cells bound to their actor, stack and effect.
        Fails 's13-fly-descent-open.solo' { param($r) $c = (StageOf $r).controls; $c.effect = Field $c.effect 1 'FlyBuff' } 'controls on the other stack''s spell'
        Fails 's13-fly-descent-open.cotw' { param($r) $c = (StageOf $r).aim; $c.effect = Field $c.effect 1 'KingmakerFlightFlyBuff' } 'an aim on the other stack''s spell'
        Fails 's13-fly-descent-open.solo' { param($r) $c = (StageOf $r).controls; $c.effect = Field $c.effect 2 'u99' } 'controls on another caster''s effect'
        Fails 's13-fly-descent-open.cotw' { param($r) $c = (StageOf $r).controls; $c.last = ([string] $c.last) -replace '^[^|]*', 'Somebody Else' } 'controls reported for another recipient'
        Fails 's13-fly-descent-open.solo' { param($r) $c = (StageOf $r).interrupted; $c.takeoff = ([string] $c.takeoff) -replace '^[^|]*', 'Somebody Else' } 'an interruption taken off by another character'
        Fails 's13-fly-descent-open.cotw' { param($r) $o = Load 's13-fly-descent-open.solo'; (StageOf $r).aim = (StageOf $o).aim } 'the aim cell substituted from the other stack'
        # The recast's identities.
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).recast.PSObject.Properties.Remove('tokenBefore') } 'an absent old recast identity'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).recast.effectBefore = '' } 'a recast with no old effect'
        Fails 's13-fly-descent-open.solo' { param($r) $c = (StageOf $r).recast; $c.effectBefore = @($c.effects)[0] } 'a recast that kept its effect instance'
        # The paid order's approved terms, the click, the resolved rule and the receipt's components.
        Fails 's13-fly-descent-turn-open.cotw' { param($r) (StageOf $r).order.probe.allowed = $false } 'a contradictory paid probe'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $o = (StageOf $r).order; $o.probe.costMetres = [double] $o.quoted + 2 } 'a probe priced otherwise than the quote'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) $o = (StageOf $r).order; $o.commit.lastOrder = ([string] $o.commit.lastOrder) -replace '^[^|]*', 'Somebody Else' } 'a paid order by another actor'
        Fails 's13-fly-descent-turn-open.solo' { param($r) (StageOf $r).order.commit.moveOrders = 0 } 'a paid order without its move'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) foreach ($rule in @((StageOf $r).order.rules)) { $rule.resolved = $false } } 'an unresolved turn dispel rule'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $o = (StageOf $r).order; $rc = [string] $o.atSettlement.lastSettlement; $plain = [Globalization.CultureInfo]::InvariantCulture
            $w = [double] [regex]::Match($rc, 'walked=([0-9.]+)').Groups[1].Value; $c = [double] [regex]::Match($rc, ' charged=([0-9.]+)').Groups[1].Value
            $rc = ($rc -replace 'walked=[0-9.]+', ('walked=' + ($w + 0.5).ToString('0.0000', $plain))) -replace ' charged=[0-9.]+', (' charged=' + ($c - 0.5).ToString('0.0000', $plain))
            $o.atSettlement.lastSettlement = $rc; $o.afterLanding.lastSettlement = $rc } 'the right total with wrong components'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) $o = (StageOf $r).order; $rc = ([string] $o.atSettlement.lastSettlement) -replace ' route=[0-9.]+', ' route=9.0000'
            $o.atSettlement.lastSettlement = $rc; $o.afterLanding.lastSettlement = $rc } 'a receipt over another route'
        Fails 's13-fly-descent-turn-open.solo' { param($r) (StageOf $r).order.heightBeforeOrder = 2.5 } 'a climb that does not match the height reached'
        # (Codex R2-F1 of stage C) The interruption on the product's exact marked carrier, and the harness's own pauses.
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).interrupted.admission.carrierBits = '0x40555554' } 'an unmarked carrier at the interruption'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).interrupted.admission.paused = $true } 'an interruption while paused'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).interrupted.admission.refusal = 'not owned by the product' } 'an interruption with an admission refusal'
        Fails 's13-fly-descent-open.solo' { param($r) $c = (StageOf $r).interrupted; $c.last = ([string] $c.last) -replace 'ForeignWriter', 'Other' } 'an interruption released by another cause than the foreign writer'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).expiry.descentPauseUndo = 'kept for teardown: pause read back True after the undo; captured False' } 'a pause whose undo did not read back'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).aim.aimPausePausedBefore = $true } 'an aim pause the harness did not make'
        # (Codex R1-F11 of stage C, round 4) Stale and contradictory observations: another cell's trace, missing identities, the
        # aim's preview, the settlement counts.
        Fails 's13-fly-descent-open.solo' { param($r) $s = StageOf $r; foreach ($k in 'samples', 'derived', 'bound', 'boundEffect') { $s.wings.$k = $s.low.$k } } 'the earlier low trace substituted into the Wings cell'
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $s.wings.samples = $s.low.samples } 'the Wings cell carrying the low cell''s samples'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).secondCaster.PSObject.Properties.Remove('tokenAfterTakeoff') } 'a missing second-caster takeoff token'
        Fails 's13-fly-descent-open.cotw' { param($r) $c = (StageOf $r).secondCaster; $c.tokenBefore = (StageOf $r).recast.tokenBefore } 'a second caster replacing another flight than the recast''s'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).aim.PSObject.Properties.Remove('commit') } 'a missing aim click'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).aimSpellOnly.movesRefused = 0 } 'a spell-only click not refused'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $o = (StageOf $r).order; $o.beforeOrder.settlements = 0; $o.beforeRemoval.settlements = 1; $o.atSettlement.settlements = 2; $o.afterLanding.settlements = 2 } 'settlement counts 0, 1, 2, 2'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) (StageOf $r).order.beforeRemoval.PSObject.Properties.Remove('settlements') } 'a missing settlement count'
        # (Codex R5-F1 of stage C) The two Wings checks are separate requirements, and the round's evidence is required on every
        # record: no marker selects a weaker path.
        $r = Load 's13-fly-descent-open.solo'
        $r.checks = @($r.checks | Where-Object { -not ([string] $_.name).StartsWith('fly descent wings:') })
        $v = Verdict $r
        Assert-That (-not $v.passed -and @($v.problems | Where-Object { $_ -ceq 'required check missing: fly descent wings:' }).Count -eq 1) 'the Wings-expiry check omitted while the Wings-action check remains passed the verdict'
        $r = Load 's13-fly-descent-open.cotw'
        $r.checks = @($r.checks | Where-Object { -not ([string] $_.name).StartsWith('fly descent wings action:') })
        $v = Verdict $r
        Assert-That (-not $v.passed -and @($v.problems | Where-Object { $_ -ceq 'required check missing: fly descent wings action:' }).Count -eq 1) 'the Wings-action check omitted while the Wings-expiry check remains passed the verdict'
        Fails 's13-fly-descent-open.solo' { param($r) $s = StageOf $r; $s.PSObject.Properties.Remove('descentRound'); foreach ($k in 'expiry', 'low', 'dispel', 'wings') { $s.$k.PSObject.Properties.Remove('serialAtStart') }; $s.aim.PSObject.Properties.Remove('wingsAction') } 'a record without its round, serials or Wings action'
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $s.descentRound = 4; $s.aim.PSObject.Properties.Remove('wingsAction') } 'an earlier round without its Wings action'
        Fails 's13-fly-descent-open.solo' { param($r) $s = StageOf $r; $s.descentRound = 4 } 'an altered round'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).dispel.PSObject.Properties.Remove('serialAtStart') } 'a cell without its serial at start'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).wings.serialAtStart = [long] (StageOf $r).wings.serialAtStart + 1 } 'a trace of another flight than its cell began with'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).aim.wingsAction.click.wingsClick = 'Flight Tester|Land|landed.' } 'a Wings click that landed during the descent'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).aim.wingsAction.hint = 'Wings: refused: flying on the Fly spell; land with its own Fly command first.' } 'a Wings hint without the descent''s reason'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).aim.wingsAction.toggleAfter = $false } 'a Wings toggle changed during the descent'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).aim.wingsAction.height = [double] (StageOf $r).aim.heightAtPause - 0.5 } 'a height change during the paused Wings click'
        # (Codex R1-F11 of stage C, round 5) The flight's serial on the owned descent itself, and the replacement effects.
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).expiry; $k = [int] $d.derived.samplesBeforeRemoval
            foreach ($row in @($d.samples | Select-Object -Skip $k)) { if ([double] $row[6] -ge 0) { $row[8] = -1 } } } 'the no-flight sentinel throughout the owned descent, the serials valid before the removal'
        Fails 's13-fly-descent-open.cotw' { param($r) $d = (StageOf $r).low; $k = [int] $d.derived.samplesBeforeRemoval; $row = @($d.samples)[$k + 2]; $row[8] = [long] $row[8] + 7 } 'another serial within the owned descent'
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).dispel; $last = @($d.samples)[-1]; $last[8] = 3 } 'a serial after the release'
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $s.secondCaster.effectBefore = $s.recast.effectBefore } 'the earlier same-caster effect substituted before the replacement'
        Fails 's13-fly-descent-open.solo' { param($r) $w = (StageOf $r).wings; $w.effect = Field $w.effect 2 ((StageOf $r).secondCaster.firstCaster) } 'a contradictory Wings effect caster'
        # (Codex R1-F2 of stage C, round 5) Unpaused presses across descent steps on both toolbar actions.
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).PSObject.Properties.Remove('toolbarPress') } 'a missing toolbar press record'
        Fails 's13-fly-descent-open.solo' { param($r) $w = (StageOf $r).toolbarPress.wings; $w.step = 0.01; $w.heightAtRelease = [double] $w.heightAtPress - 0.01 } 'a press and release without a measured descent step'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).toolbarPress.wings.heldRefusals = 1 } 'a Wings press refused as changed during the descent'
        Fails 's13-fly-descent-open.solo' { param($r) $f = (StageOf $r).toolbarPress.fly; $f.click = ([string] $f.click) -replace 'the Fly spell has ended: the character is drifting down to the ground', 'what the Fly button would do changed while it was held' } 'a Fly command press without the descent''s reason'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).toolbarPress.paused = $true } 'presses made while paused'
        Fails 's13-fly-descent-open.solo' { param($r) $x = (StageOf $r).toolbarPress.acrossEnd; $x.heldRefusals = 0; $x.click = 'Flight Tester|TakeOff|flying at 0.5 m.' } 'a press across the descent''s end that took off'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).toolbarPress.toggleAfter = $false } 'a Wings toggle changed by the presses'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).toolbarPress.settlementsAdded = 1 } 'presses that spent movement'
        # (Codex R6-F1 of stage C) The toolbar cell's own cast, recipient, decisions, clicks and releases.
        Fails 's13-fly-descent-open.solo' { param($r) $o = Load 's13-fly-descent-open.cotw'; (StageOf $r).toolbarPress = (StageOf $o).toolbarPress } 'the toolbar cell from the other stack'
        Fails 's13-fly-descent-open.cotw' { param($r) $o = Load 's13-fly-descent-open.solo'; (StageOf $r).toolbarPress = (StageOf $o).toolbarPress } 'the toolbar cell from the other stack (the reverse)'
        Fails 's13-fly-descent-open.solo' { param($r) $t = (StageOf $r).toolbarPress; $t.fly = $t.wings } 'the Wings gesture substituted for the Fly gesture'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).toolbarPress.PSObject.Properties.Remove('effect') } 'a toolbar cell without its cast''s effect'
        Fails 's13-fly-descent-open.solo' { param($r) $t = (StageOf $r).toolbarPress; $t.effect = Field $t.effect 2 'u99' } 'a toolbar cell on another caster''s effect'
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $s.toolbarPress.effect = $s.aimSpellOnly.effect } 'a toolbar cell on an earlier cell''s effect'
        Fails 's13-fly-descent-open.solo' { param($r) $t = (StageOf $r).toolbarPress; $t.takeoff = ([string] $t.takeoff) -replace '^[^|]*', 'Somebody Else' } 'a toolbar cell taken off by another character'
        Fails 's13-fly-descent-open.cotw' { param($r) $x = (StageOf $r).toolbarPress.acrossEnd; $x.click = ([string] $x.click) -replace '^[^|]*', 'Somebody Else' } 'an across-end click by another character'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).toolbarPress.acrossEnd.released = $false } 'an across-end press never released'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).toolbarPress.fly.released = $false } 'a Fly press never released'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).aim.wingsAction.PSObject.Properties.Remove('clicksAdded') } 'the paused Wings click without its handled-click count'
        # (Codex R6-F1 of stage C, round 7) Every earlier observation, a well-formed instance, the cell's own landing report.
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $s.toolbarPress.effect = $s.expiry.effectBefore } 'the toolbar cell on the top expiry''s effect'
        Fails 's13-fly-descent-open.solo' { param($r) $s = StageOf $r; $t = $s.toolbarPress; $t.effect = Field $t.effect 9 (([string] $s.low.boundEffect) -split '#')[1] } 'the toolbar cell on the low expiry''s effect instance'
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $s.toolbarPress.effect = $s.recast.effectBefore } 'the toolbar cell on the recast''s replaced effect (the same Wizard)'
        Fails 's13-fly-descent-open.solo' { param($r) $s = StageOf $r; $t = $s.toolbarPress; $t.effect = Field $t.effect 9 (([string] $s.helpless.effectBefore) -split '#')[1] } 'the toolbar cell on the helpless cell''s effect instance'
        Fails 's13-fly-descent-open.cotw' { param($r) $t = (StageOf $r).toolbarPress; $t.effect = Field $t.effect 9 '' } 'a toolbar effect with an empty instance'
        # Effect instances are hash codes and may be negative: a fresh negative instance passes; '-' and '--5' are malformed.
        foreach ($name in 's13-fly-descent-open.solo', 's13-fly-descent-open.cotw') {
            $r = Load $name; $t = (StageOf $r).toolbarPress; $t.effect = Field $t.effect 9 '-424242'; $v = Verdict $r
            Assert-That ($v.passed) "$name with a fresh negative toolbar effect instance failed the verdict: $($v.problems -join '; ')"
        }
        Fails 's13-fly-descent-open.solo' { param($r) $t = (StageOf $r).toolbarPress; $t.effect = Field $t.effect 9 '-' } 'a toolbar effect instance of a bare sign'
        Fails 's13-fly-descent-open.cotw' { param($r) $t = (StageOf $r).toolbarPress; $t.effect = Field $t.effect 9 '--5' } 'a toolbar effect instance with two signs'
        # (Round 10) Effect serials: each cell maps the tokens it observed to run-unique serials; identity is by serial when both
        # observations carry one. Constructed serial-bearing forms of the records: one serial per distinct token across cells.
        function Serials($Result) {
            $s = StageOf $Result; $s.descentRound = 10
            $next = 0; $of = @{}
            foreach ($prop in @($s.PSObject.Properties)) {
                if ($prop.Value -isnot [pscustomobject]) { continue }
                $map = [pscustomobject]@{}
                foreach ($tok in @(Get-RecordEffectTokens $prop.Value '' | Select-Object -Unique)) {
                    if (-not $of.ContainsKey($tok)) { $next++; $of[$tok] = $next }
                    $map | Add-Member -NotePropertyName $tok -NotePropertyValue ([long] $of[$tok])
                }
                $prop.Value | Add-Member -NotePropertyName effectSerials -NotePropertyValue $map -Force
            }
            return $of
        }
        function SetSerial($Cell, [string] $Token, [long] $Serial) {
            if ($null -eq $Cell.PSObject.Properties['effectSerials']) { $Cell | Add-Member -NotePropertyName effectSerials -NotePropertyValue ([pscustomobject]@{}) }
            $Cell.effectSerials | Add-Member -NotePropertyName $Token -NotePropertyValue $Serial -Force
        }
        foreach ($name in 's13-fly-descent-open.solo', 's13-fly-descent-open.cotw') {
            $r = Load $name; $null = Serials $r; $v = Verdict $r
            Assert-That ($v.passed) "a serial-bearing form of $name failed the verdict: $($v.problems -join '; ')"
            # A recycled hash with a distinct serial: the toolbar cast's instance equals the helpless cell's earlier one.
            $r = Load $name; $null = Serials $r; $s = StageOf $r; $t = $s.toolbarPress
            $old = Get-EffectToken ([string] $t.effect)
            $t.effect = Field $t.effect 9 (([string] $s.helpless.effectBefore) -split '#')[1]
            $t.effectSerials.PSObject.Properties.Remove($old); SetSerial $t (Get-EffectToken ([string] $t.effect)) 9001
            $v = Verdict $r
            Assert-That ($v.passed) "a recycled toolbar hash with its own serial ($name) failed the verdict: $($v.problems -join '; ')"
        }
        Fails 's13-fly-descent-open.solo' { param($r) $of = Serials $r; $s = StageOf $r; $t = $s.toolbarPress
            $old = Get-EffectToken ([string] $t.effect); $t.effect = Field $t.effect 9 '-424242'; $t.effectSerials.PSObject.Properties.Remove($old)
            SetSerial $t (Get-EffectToken ([string] $t.effect)) $of[(Get-EffectToken ([string] $s.aimSpellOnly.effect))] } 'a toolbar effect whose serial is an earlier cell''s although its hash differs'
        Fails 's13-fly-descent-open.cotw' { param($r) $null = Serials $r; $s = StageOf $r
            SetSerial $s.secondCaster (Get-EffectToken ([string] $s.secondCaster.effectBefore)) 9002 } 'a replaced effect whose serial is not the recast''s new effect although its hash matches'
        # (Codex R10-F1 of stage C) A map is used only when it reconciles with its cell's own observations; otherwise the
        # stricter hash rule applies. The genuine round-10 records carry reconciled maps on every cell.
        foreach ($name in 's13-fly-descent-open.solo', 's13-fly-descent-open.cotw') {
            $r = Load $name; $s = StageOf $r
            Assert-That (Test-RecordEffectMapsComplete $s 'toolbarPress') "the genuine $name record's effect maps do not reconcile"
            Fails $name { param($r) $s = StageOf $r; $s.controls.effect = $s.toolbarPress.effect } "the controls cell's effect replaced by the toolbar's while its map remains ($name)"
        }
        foreach ($name in 's13-fly-descent-turn-open.solo', 's13-fly-descent-turn-open.cotw') {
            # A fresh recast can reuse the dispelled effect's raw hash. Move
            # all the expiry observations together, retaining its own serial.
            $r = Load $name; $s = StageOf $r
            $old = [string] $s.expiry.boundEffect; $shared = [string] $s.order.effectToken
            $serial = Get-EffectSerial $s.expiry $old
            Assert-That ($serial -and $serial -ne (Get-EffectSerial $s.order $shared)) "expected distinct effect serials on $name"
            $s.expiry.effects[0] = Field $s.expiry.effects[0] 9 ($shared.Split('#')[1])
            $s.expiry.boundEffect = $shared
            $s.expiry.effectSerials.PSObject.Properties.Remove($old)
            SetSerial $s.expiry $shared $serial
            $v = Verdict $r
            Assert-That ($v.passed) "a recycled turn hash with its own serial ($name) failed: $($v.problems -join '; ')"
            $s.expiry.PSObject.Properties.Remove('effectSerials')
            Assert-That (-not (Verdict $r).passed) "a repeated hash with no serial proof passed ($name)"
            Fails $name { param($r) $s = StageOf $r; $s.dispelDescent.boundEffect = $s.expiry.boundEffect } "a dispel detached from its paid order ($name)"
            Fails $name { param($r) $s = StageOf $r; $orderSerial = Get-EffectSerial $s.order ([string] $s.order.effectToken)
                $s.expiry.effectSerials | Add-Member -NotePropertyName ([string] $s.expiry.boundEffect) -NotePropertyValue ([long] $orderSerial) -Force } "the later effect claiming the paid order's serial under another hash ($name)"
        }
        # (Codex R6-F1 of stage C, round 8) Call of the Wild's recorded effect tokens (FlyBuff#instance) are observations too.
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $t = $s.toolbarPress; $t.effect = Field $t.effect 9 (([string] $s.dispel.boundEffect) -split '#')[1] } 'the toolbar cell on the dispel''s effect instance (Call of the Wild)'
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $t = $s.toolbarPress; $t.effect = Field $t.effect 9 (([string] $s.helpless.effectBefore) -split '#')[1] } 'the toolbar cell on the helpless cell''s effect instance (Call of the Wild)'
        Fails 's13-fly-descent-open.solo' { param($r) $s = StageOf $r; $t = $s.toolbarPress; $t.effect = Field $t.effect 9 (([string] $s.dispel.boundEffect) -split '#')[1] } 'the toolbar cell on the dispel''s effect instance'
        # (Codex R9-F2 of stage C) Real-time source tokens, the dispel's two attempts, the release reports' recipient.
        foreach ($name in 's13-fly-descent-open.solo', 's13-fly-descent-open.cotw') {
            Fails $name { param($r) $s = StageOf $r; $s.dispel.bound = $s.low.bound } "the low cell's token substituted into the dispel trace ($name)"
            Fails $name { param($r) $d = (StageOf $r).dispel; $d.bound = ([string] $d.bound -split '#')[0] + '#' } "an empty dispel token counter ($name)"
            Fails $name { param($r) $w = (StageOf $r).wings; $w.tokenBefore = ([string] $w.tokenBefore -split '#')[0] + '#x' } "a malformed Wings token ($name)"
            Fails $name { param($r) (StageOf $r).dispel.attempts[0].PSObject.Properties.Remove('heightAfter') } "a failed dispel without its measured height ($name)"
            Fails $name { param($r) $a = (StageOf $r).dispel.attempts[0]; $a.heightAfter = [double] $a.heightAfter - 1.5 } "a failed dispel whose flyer changed height ($name)"
            Fails $name { param($r) (StageOf $r).dispel.attempts[0].descendingAfter = $true } "a failed dispel that started a descent ($name)"
            Fails $name { param($r) $c = (StageOf $r).secondCaster; $c.last = ([string] $c.last) -replace '^[^|]*', 'Somebody Else' } "the replacement's release reported for another character ($name)"
            Fails $name { param($r) $c = (StageOf $r).helpless; $c.last = ([string] $c.last) -replace '^[^|]*', 'Somebody Else' } "the helpless release reported for another character ($name)"
        }
        # (Codex R9-F3 of stage C) The character's own height and the native carrier follow the owned descent.
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).low; foreach ($row in @($d.samples)) { if ([double] $row[6] -ge 0) { $row[7] = 0.5 } } } 'a low trace whose measured height stays at 0.5 m until the release'
        Fails 's13-fly-descent-open.cotw' { param($r) $d = (StageOf $r).expiry; $k = [int] $d.derived.samplesBeforeRemoval
            foreach ($row in @($d.samples | Select-Object -Skip $k)) { if ([double] $row[6] -ge 0) { $row[5] = 9.0 } } } 'a frozen native carrier during the descent'
        Fails 's13-fly-descent-open.solo' { param($r) $d = (StageOf $r).dispel; $k = [int] $d.derived.samplesBeforeRemoval; $row = @($d.samples)[$k + 5]; $row[5] = [double] $row[5] + 0.3 } 'a divergent native carrier sample'
        Fails 's13-fly-descent-open.cotw' { param($r) $d = (StageOf $r).wings; $k = [int] $d.derived.samplesBeforeRemoval; $row = @($d.samples)[$k + 3]; $row[7] = -9.0 } 'a missing support observation during the owned descent'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $d = (StageOf $r).expiry; foreach ($row in @($d.samples)) { if ([double] $row[6] -ge 0) { $row[7] = 3.0 } } } 'a turn expiry whose measured height stays at its start'
        # (Codex R9-F1 of stage C) The compulsory-move attempts are diagnostics: a record reporting no move passes; a record that
        # carries a real compulsory move is held to the full checks (complete: passes; stopped or not kept: fails).
        function Compulsory($Result, [bool] $Moving) {
            $s = StageOf $Result; $n = [string] $s.flyerName
            $e = ([string] @($s.cast.effects)[0]) -split '\|'; $e[9] = '1357924680'
            $c = [pscustomobject]@{ origin = 'the game''s turn-based AI acting for the frightened flyer on its own turn (no harness move)'; effect = ($e -join '|'); takeoff = "$n|TakeOff|flying at 0.5 m."
                onSpell = $true; movingBeforeRemoval = $Moving; panickedAtRemoval = $true; directlyControllableAtRemoval = $false; dispelled = $Moving; descending = $Moving
                movedAfterRemoval = $(if ($Moving) { 1.4 } else { 0.0 }); compulsoryKept = $(if ($Moving) { 1 } else { 0 }); movesRefused = 0; landed = $true
                last = "$n|Dispelled|from 3.00|landed|game seconds 0.990|frames 25|expected 0.984" }
            if (-not $Moving) { $c | Add-Member -NotePropertyName noCompulsoryMove -NotePropertyValue 'no compulsory move could be started: the game''s AI made no move for the frightened flyer on its turn' }
            $s | Add-Member -NotePropertyName compulsoryInTurn -NotePropertyValue $c -Force
        }
        foreach ($name in 's13-fly-descent-turn-open.solo', 's13-fly-descent-turn-open.cotw') {
            foreach ($moving in $false, $true) {
                $r = Load $name; Compulsory $r $moving; $v = Verdict $r
                Assert-That ($v.passed) "$name with a compulsory-move record (moving $moving) failed the verdict: $($v.problems -join '; ')"
            }
        }
        Fails 's13-fly-descent-turn-open.solo' { param($r) Compulsory $r $true; $c = (StageOf $r).compulsoryInTurn; $c.movedAfterRemoval = 0.02 } 'a real compulsory move stopped at the removal'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) Compulsory $r $true; (StageOf $r).compulsoryInTurn.compulsoryKept = 0 } 'a real compulsory move the product did not keep'
        Fails 's13-fly-descent-turn-open.solo' { param($r) Compulsory $r $true; $c = (StageOf $r).compulsoryInTurn; $c.panickedAtRemoval = $false; $c.directlyControllableAtRemoval = $true } 'a move under the player''s direct control taken for a compulsory one'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) Compulsory $r $true; (StageOf $r).compulsoryInTurn.origin = 'harness UnitMoveTo' } 'a compulsory move issued by the harness'
        Fails 's13-fly-descent-open.solo' { param($r) $t = (StageOf $r).toolbarPress; $t.effect = Field $t.effect 9 'abc' } 'a toolbar effect with a malformed instance'
        Fails 's13-fly-descent-open.cotw' { param($r) $s = StageOf $r; $s.toolbarPress.last = $s.wings.last } 'another descent''s landing report on the toolbar cell'
        Fails 's13-fly-descent-open.solo' { param($r) $t = (StageOf $r).toolbarPress; $t.last = ([string] $t.last) -replace '^[^|]*', 'Somebody Else' } 'the toolbar landing reported for another character'
        Fails 's13-fly-descent-open.cotw' { param($r) $t = (StageOf $r).toolbarPress; $t.last = ([string] $t.last) -replace '\|Expired\|', '|Dispelled|' } 'the toolbar landing reported for another cause'
        # (Codex R1-F11 of stage C, round 6) The turn traces' flight identities.
        Fails 's13-fly-descent-turn-open.solo' { param($r) $d = (StageOf $r).dispelDescent; $k = [int] $d.derived.samplesBeforeRemoval
            foreach ($row in @($d.samples | Select-Object -Skip $k)) { if ([double] $row[6] -ge 0) { $row[8] = -1 } } } 'the sentinel throughout the turn dispel''s owned interval, valid before the removal'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) $d = (StageOf $r).expiry; $k = [int] $d.derived.samplesBeforeRemoval
            foreach ($row in @($d.samples | Select-Object -Skip $k)) { if ([double] $row[6] -ge 0) { $row[8] = 9 } } } 'a different constant serial after the turn expiry''s removal'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $d = (StageOf $r).expiry; $last = @($d.samples)[-1]; $last[8] = 2 } 'a serial after the turn expiry''s release'
        Fails 's13-fly-descent-turn-open.cotw' { param($r) $s = StageOf $r; $s.dispelDescent.bound = $s.expiry.bound } 'the turn dispel trace carrying the subsequent flight''s source token'
        Fails 's13-fly-descent-turn-open.solo' { param($r) $s = StageOf $r; $s.order.bound = $s.expiry.bound } 'a paid order on the subsequent flight''s source token'
        # (Codex R7-F1 of stage C) The flight serial and the source token's counter are separate identities: a valid record
        # whose token counters differ from its serials passes; a mismatched order token and a changed owned serial still fail.
        foreach ($name in 's13-fly-descent-turn-open.solo', 's13-fly-descent-turn-open.cotw') {
            $r = Load $name; $s = StageOf $r
            $first = ([string] $s.order.bound -split '#')[0] + '#41'; $later = ([string] $s.expiry.bound -split '#')[0] + '#57'
            $s.order.bound = $first; $s.dispelDescent.bound = $first; $s.expiry.bound = $later
            $v = Verdict $r
            Assert-That ($v.passed) "a $name variant with token counters other than its serials failed the verdict: $($v.problems -join '; ')"
        }
        Fails 's13-fly-descent-turn-open.cotw' { param($r) $s = StageOf $r; $s.order.bound = ([string] $s.order.bound -split '#')[0] + '#41'; $s.dispelDescent.bound = ([string] $s.dispelDescent.bound -split '#')[0] + '#42' } 'a paid order token other than its dispel''s (renumbered)'
        # (Codex R8-F1 of stage C) Complete source tokens (name#positive integer) on both stacks.
        foreach ($name in 's13-fly-descent-turn-open.solo', 's13-fly-descent-turn-open.cotw') {
            Fails $name { param($r) $e = (StageOf $r).expiry; $e.bound = ([string] $e.bound -split '#')[0] + '#' } "an empty expiry token suffix ($name)"
            Fails $name { param($r) $e = (StageOf $r).expiry; $e.bound = ([string] $e.bound -split '#')[0] + '#x2' } "a malformed expiry token suffix ($name)"
            Fails $name { param($r) $s = StageOf $r; $t = ([string] $s.order.bound -split '#')[0] + '#'; $s.order.bound = $t; $s.dispelDescent.bound = $t } "matching incomplete order and dispel tokens ($name)"
            Fails $name { param($r) $s = StageOf $r; $t = ([string] $s.order.bound -split '#')[0] + '#0'; $s.order.bound = $t; $s.dispelDescent.bound = $t } "matching zero order and dispel token counters ($name)"
        }
        Fails 's13-fly-descent-turn-open.solo' { param($r) $d = (StageOf $r).dispelDescent; $k = [int] $d.derived.samplesBeforeRemoval
            foreach ($row in @($d.samples | Select-Object -Skip ($k + 1))) { if ([double] $row[6] -ge 0) { $row[8] = [long] $row[8] + 4 } } } 'an owned serial that changes after the removal'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).toolbarPress.fly.clicksAdded = 0 } 'a Fly command press that handled no click'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).toolbarPress.wings.clicksAdded = 2 } 'a Wings press that handled two clicks'
        Fails 's13-fly-descent-open.cotw' { param($r) (StageOf $r).toolbarPress.acrossEnd.clicksAdded = 0 } 'a press across the end that handled no click'
        Fails 's13-fly-descent-open.solo' { param($r) (StageOf $r).aim.wingsAction | Add-Member -NotePropertyName clicksAdded -NotePropertyValue 0 -Force } 'a paused Wings-action click counted as none'
    }

    Test-Case 'the Stage B verdicts read the command, the speeds, the prices, the terms and the boundary, not only the labels' {
        param($lab)
        # The positive fixtures are Stage B's native records of both stacks (tests/runtime/fixtures/s13b), sanitized as the
        # Stage A fixtures are.
        $dir = Join-Path $PSScriptRoot 'fixtures/s13b'
        function Load([string] $Name) { Get-Content -Raw -LiteralPath (Join-Path $dir "$Name.json") | ConvertFrom-Json }
        $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        function Verdict($Result, [string] $Scenario = '') {
            $Result | Add-Member -NotePropertyName isolation -NotePropertyValue $isolation -Force
            $name = if ($Scenario) { $Scenario } else { [string] $Result.scenario }
            return Get-RunVerdict $name $Result ([pscustomobject]@{ contention = $null; exit_code = 0; terminated = $false }) ([pscustomobject]@{ clean = $true })
        }
        function StageOf($Result) { @($Result.stages | Where-Object { $_.label -like 'fly-*' })[0].record }
        function Fails([string] $Name, [scriptblock] $Change, [string] $What, [string] $AsScenario = '') {
            $r = Load $Name
            & $Change $r
            Assert-That (@($r.checks | Where-Object { $_.passed -ne $true }).Count -eq 0) "$What changed a label"
            $v = Verdict $r $AsScenario
            Assert-That (-not $v.passed -and @($v.problems | Where-Object { $_ -notlike 'check failed*' -and $_ -notlike 'required check missing*' }).Count -gt 0) "$What passed the verdict"
        }
        $names = @(Get-ChildItem -LiteralPath $dir -Filter '*.json' | ForEach-Object { $_.BaseName })
        Assert-That ($names.Count -eq 7) "expected Stage B's 7 native records, found $($names.Count)"
        foreach ($name in $names) { $v = Verdict (Load $name); Assert-That ($v.passed) "the native record $name failed the verdict: $($v.problems -join '; ')" }

        # Removed or empty measurements.
        Fails 's13-fly-play-open.solo' { param($r) (StageOf $r).PSObject.Properties.Remove('ui') } 'a play record without its UI observations'
        Fails 's13-fly-play-open.cotw' { param($r) (StageOf $r).ui.hover.hint = '' } 'an empty hover text'
        Fails 's13-fly-budget-open.solo' { param($r) (StageOf $r).PSObject.Properties.Remove('round2') } 'a budget record without its round-2 cells'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) (StageOf $r).round2.PSObject.Properties.Remove('corner') } 'a pilot record without its corner'
        Fails 's13-fly-play-open.solo' { param($r) $r.stages = @() } 'a play result without its record'
        # Mismatched actor or effect.
        Fails 's13-fly-play-open.solo' { param($r) $s = (StageOf $r).second; $s.tokens = @($s.tokens[0], $s.tokens[0]) } 'two flyers on one effect'
        Fails 's13-fly-play-open.cotw' { param($r) (StageOf $r).both.commandSource = 'BuffWingsDraconicRed#1' } 'the Fly command on the Wings'
        Fails 's13-fly-play-open.solo' { param($r) (StageOf $r).wingsToolbar.source = 'KingmakerFlightFlyBuff#4' } 'the Wings action on the spell'
        # Exchanged pilot-mode payloads.
        Fails 's13-fly-budget-pilot-open.solo' { param($r) $r.scenario = 's13-fly-budget-open' } 'the pilot run as the pilot-off run' 's13-fly-budget-open'
        Fails 's13-fly-budget-open.cotw' { param($r) $r.scenario = 's13-fly-budget-pilot-open' } 'the pilot-off run as the pilot run' 's13-fly-budget-pilot-open'
        # Wrong-stack spell identity.
        Fails 's13-fly-play-open.cotw' { param($r) $r.modStack.requestedMods = @() } 'Call of the Wild''s record on Flight alone'
        Fails 's13-fly-budget-open.solo' { param($r) $r.modStack.requestedMods = @('CallOfTheWild') } 'Flight alone''s record on Call of the Wild'
        # Stale cycle state.
        Fails 's13-fly-budget-open.solo' { param($r) $c = (StageOf $r).cycle; $c.effectsAfter = @(($c.effectsAfter[0] -split '\|')[0..8] -join '|' | ForEach-Object { $_ + '|12345' }) } 'a second takeoff on another effect instance'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) (StageOf $r).cycle.wizardSlotsLeft = 1 } 'a second takeoff that spent a fresh slot'
        # Contradictory numerical results.
        Fails 's13-fly-budget-open.cotw' { param($r) (StageOf $r).keys.upSpent = 1.0 } '1 m up charged 1 m on the spell'
        Fails 's13-fly-budget-open.solo' { param($r) (StageOf $r).round2.takeoff.exactSpentSeconds = 0.164 } 'a takeoff charged at the ground speed'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) (StageOf $r).round2.takeoff.flightNormalMove = 9.144 } 'a ground-start turn judged at the ground''s speed'
        Fails 's13-fly-budget-open.solo' { param($r) (StageOf $r).round2.approval.stale.committed = 1 } 'a stale approval carried out'
        Fails 's13-fly-budget-open.cotw' { param($r) (StageOf $r).round2.takeoff.overloadGrounded = $false } 'an overloaded takeoff'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) (StageOf $r).round2.full60.travelled = 12.0 } 'a full move that stopped short'
        # Round 3 (Codex R1-F9): actors, the engine's speeds, budgets, arrival, drawn rolls and fresh readings after the
        # second takeoff, and the round-3 cells.
        Fails 's13-fly-play-open.solo' { param($r) (StageOf $r).ui.actor = 'Somebody Else' } 'the UI cells read for another actor'
        Fails 's13-fly-budget-open.solo' { param($r) (StageOf $r).load.PSObject.Properties.Remove('speedLoaded') } 'a load without the engine''s speed'
        Fails 's13-fly-budget-open.cotw' { param($r) (StageOf $r).load.speedLoaded = 6.096 } 'a 40 ft load moving at 60 ft'
        Fails 's13-fly-budget-open.solo' { param($r) $c = @((StageOf $r).cases | Where-Object { $_.kind -eq 'exact' -and $_.feet -eq 60 })[0]; $c.availableBeforeConfirmMetres = 4.5 } 'an exact order with more than its total available'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) $c = @((StageOf $r).cases | Where-Object { $_.kind -eq 'short' -and $_.feet -eq 40 })[0]; $c.availableBeforeConfirmMetres = $c.displayedTotalMetres } 'a short order with its whole total available'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) $c = @((StageOf $r).cases | Where-Object { $_.kind -eq 'exact' -and $_.feet -eq 40 })[0]; $c.atPoint = $false } 'an exact order that did not arrive'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) (StageOf $r).round2.corner.readout = @() } 'a corner roll never drawn'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) (StageOf $r).round2.takeoff.sustain.readout = @('something else') } 'a slow-flight roll never drawn'
        Fails 's13-fly-budget-open.cotw' { param($r) $c = (StageOf $r).cycle; $c.effectsAgain = @(($c.effectsAgain[0] -split '\|')[0..8] -join '|' | ForEach-Object { $_ + '|12345' }) } 'a different effect after the second takeoff'
        Fails 's13-fly-budget-open.solo' { param($r) (StageOf $r).cycle.wizardSlotsLeft = 1 } 'the caster''s uses changed after the second takeoff'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) (StageOf $r).keys.staleTerms.secondRolled = 1 } 'a climb key confirmation rolled on changed terms'
        Fails 's13-fly-budget-open.cotw' { param($r) (StageOf $r).round2.approval.freshSpentSeconds = 0.4921 } 'a fresh order charged at the unrestricted speed'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) (StageOf $r).round2.approval.restrictedTurnNormalMove = 18.288 } 'a restricted turn judged at the unrestricted speed'
        Fails 's13-fly-budget-open.solo' { param($r) (StageOf $r).round2.takeoff.afterHigh.restrictedSpentSeconds = 0.08202 } 'a restricted takeoff charged at the unrestricted speed'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) (StageOf $r).round2.takeoff.highRolled = 0 } 'a higher takeoff under the pilot without its check'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) (StageOf $r).round2.takeoff.afterHigh.retryRolled = 1 } 'a failed climb retried in the same turn'
        Fails 's13-fly-budget-open.cotw' { param($r) $m = (StageOf $r).round2.full60; $m.orderMetres = $m.budgetMetres - 0.4; $m.requestedMetres = $m.orderMetres; $m.travelled = $m.orderMetres } 'a shortened order presented as the full move'
        Fails 's13-fly-play-open.cotw' { param($r) (StageOf $r).ui.holds.panel.staleAction = 'confirm' } 'a panel press carried out across a recast'
        # Round 4 (Codex R1-F9 of round 3, R3-F1, R3-F2): the slot's own unit and drawn mark, the cast's effect through the
        # cycle, and the Wings after the spell in one turn.
        Fails 's13-fly-play-open.solo' { param($r) (StageOf $r).ui.slot.unit = 'Somebody Else' } 'the command drawn on another character''s slot'
        Fails 's13-fly-play-open.cotw' { param($r) (StageOf $r).ui.takeoff.after.PSObject.Properties.Remove('activeMarkShown') } 'no drawn mark read in flight'
        Fails 's13-fly-play-open.solo' { param($r) (StageOf $r).ui.takeoff.after.activeMarkShown = $false } 'the mark not drawn in flight'
        Fails 's13-fly-play-open.cotw' { param($r) (StageOf $r).wingsToolbar.flyStateOnSpell.activeMarkShown = $false } 'the Fly command''s mark not drawn beside the Wings'
        Fails 's13-fly-budget-open.solo' { param($r) (StageOf $r).cast.effects = @() } 'a cycle without the original cast'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) $c = (StageOf $r).cycle; $f = $c.effectsAgain[0] -split '\|'; $f[2] = '00000000-0000-0000-0000-000000000000'; $c.effectsAgain = @($f -join '|') } 'another caster''s effect after the second takeoff (same instance)'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) (StageOf $r).round2.mixedSources.takeoffRolled = 1 } 'a Wings takeoff rolled for its climb'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) (StageOf $r).round2.mixedSources.normalMove = 18.288 } 'the Wings judged at the spell''s threshold'
        # Round 5 (Codex R1-F9 of round 4, R4-F2): the cast and the cycle's effects live, the cycle's clicks the recipient's,
        # and the mixed-source turn begun on the spell.
        function Field($Effect, [int] $Index, [string] $Value) { $f = $Effect -split '\|'; $f[$Index] = $Value; return ($f -join '|') }
        Fails 's13-fly-budget-open.solo' { param($r) $c = (StageOf $r).cycle; $c.effectsAgain = @(Field $c.effectsAgain[0] 6 'True') } 'a suppressed effect after the second takeoff'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) $c = (StageOf $r).cycle; $c.effectsAgain = @(Field $c.effectsAgain[0] 4 '0') } 'no time left on the effect after the second takeoff'
        Fails 's13-fly-budget-open.cotw' { param($r) $c = (StageOf $r).cast; $c.effects = @(Field $c.effects[0] 5 'False') } 'an inactive original cast'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) $s = StageOf $r; $s.cast.effects = @(Field $s.cast.effects[0] 2 ''); $c = $s.cycle
            $c.effectsBefore = @(Field $c.effectsBefore[0] 2 ''); $c.effectsAfter = @(Field $c.effectsAfter[0] 2 ''); $c.effectsAgain = @(Field $c.effectsAgain[0] 2 '') } 'an empty caster, matching throughout'
        Fails 's13-fly-budget-open.cotw' { param($r) $c = (StageOf $r).cycle; $c.againClick = 'Somebody Else|TakeOff|flying at 0.5 m.' } 'a second takeoff clicked for another actor'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) (StageOf $r).cycle.landClick = 'Somebody Else|Land|landed.' } 'a landing clicked for another actor'
        Fails 's13-fly-budget-pilot-open.cotw' { param($r) (StageOf $r).round2.mixedSources.turnStartNormalMove = 9.144 } 'a mixed-source turn not begun at the spell''s threshold'
        Fails 's13-fly-budget-pilot-open.solo' { param($r) (StageOf $r).round2.mixedSources.freshTurn = $false } 'a mixed-source cell in a reused turn'
        # The boundary.
        Fails 's13-fly-unrequested-open.cotw' { param($r) (StageOf $r).admitted = $true } 'spell flight admitted without a request'
        Fails 's13-fly-unrequested-open.cotw' { param($r) (StageOf $r).command = '3|Fly|Click to take off|False' } 'a command drawn without a request'
        Fails 's13-fly-unrequested-open.cotw' { param($r) $r.modStack.requestedMods = @() } 'the negative control on Flight alone'
    }

    Test-Case 'the Stage D verdicts read the cast, the actors, the passage, the descent, the probe, the transfer and the teardown, not only the labels' {
        param($lab)
        # The positive fixtures are Stage D's native records on its final build (tests/runtime/fixtures/s13d), sanitized as
        # the Stage A fixtures are: the airborne writer and reader of each stack, the retry writer of each stack, the removal
        # and the return (Call of the Wild) and the practice (Flight alone).
        $dir = Join-Path $PSScriptRoot 'fixtures/s13d'
        # Round 4 includes archive readings, three named roles and teardown support.
        function Load([string] $Name) { return Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $dir "$Name.json") | ConvertFrom-Json }
        $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        function Verdict($Result) {
            $Result | Add-Member -NotePropertyName isolation -NotePropertyValue $isolation -Force
            return Get-RunVerdict ([string] $Result.scenario) $Result ([pscustomobject]@{ contention = $null; exit_code = 0; terminated = $false }) ([pscustomobject]@{ clean = $true })
        }
        function Fails([string] $Name, [scriptblock] $Change, [string] $What) {
            $r = Load $Name
            & $Change $r
            Assert-That (@($r.checks | Where-Object { $_.passed -ne $true }).Count -eq 0) "$What changed a label"
            $v = Verdict $r
            Assert-That (-not $v.passed -and @($v.problems | Where-Object { $_ -notlike 'check failed*' -and $_ -notlike 'required check missing*' }).Count -gt 0) "$What passed the verdict"
        }
        # One field of an effect line replaced (owner|buff|caster|level|seconds|active|suppressed|spell|dispellable|instance).
        function Effect([string] $Line, [int] $Field, [string] $Value) { $f = $Line -split '\|'; $f[$Field] = $Value; return $f -join '|' }
        $names = @(Get-ChildItem -LiteralPath $dir -Filter '*.json' | ForEach-Object { $_.BaseName })
        Assert-That ($names.Count -eq 9) "expected Stage D's 9 native records, found $($names.Count)"
        foreach ($name in $names) { $v = Verdict (Load $name); Assert-That ($v.passed) "the native record $name failed the verdict: $($v.problems -join '; ')" }

        # Include both sides of the Flight-absent writer.
        foreach ($name in $names) {
            Assert-That ([string] (Load $name).trial.stateRule -ceq 'archive-v1') "the native record $name carries no archive reading"
        }
        function ArchiveFails([string] $Name, [scriptblock] $Change, [string] $What) {
            $r = Load $Name
            & $Change $r
            Assert-That (@($r.checks | Where-Object { $_.passed -ne $true }).Count -eq 0) "$What changed a label"
            $v = Verdict $r
            Assert-That (-not $v.passed -and @($v.problems | Where-Object { $_ -like 'air archive:*' }).Count -gt 0) "$What passed the verdict"
        }
        ArchiveFails 's13-air-write.solo' { param($r) $r.trial.PSObject.Properties.Remove('savedState') } 'a writer without the archive''s record'
        ArchiveFails 's13-air-read.cotw' { param($r) $r.trial.inputState | Add-Member -NotePropertyName error -NotePropertyValue 'InvalidDataException: boom' -Force } 'an unreadable input archive'
        ArchiveFails 's13-air-write.cotw' { param($r) @($r.trial.savedState.units)[0].flyHeight = 2.5 } 'the main character saved with its carrier aloft'
        ArchiveFails 's13-air-write.solo' { param($r) @($r.trial.savedState.units)[1].flyHeight = 1.5 } 'the companion saved with its carrier aloft'
        ArchiveFails 's13-air-read.solo' { param($r) @($r.trial.inputState.units)[0].position.x = [double] @($r.trial.inputState.units)[0].position.x + 0.3 } 'a saved position shifted 0.3 m'
        ArchiveFails 's13-air-read.cotw' { param($r) @($r.trial.inputState.units)[1].position.y = [double] @($r.trial.inputState.units)[1].position.y + 1.5 } 'a companion saved in the air (position above its support)'
        ArchiveFails 's13-air-write.cotw' { param($r) @($r.trial.savedState.units)[0].previous.z = [double] @($r.trial.savedState.units)[0].previous.z + 0.2 } 'a previous position not the saved point'
        ArchiveFails 's13-air-retry-write.solo' { param($r) @($r.trial.savedState.units)[0].found = $false } 'a flyer missing from the archive'
        ArchiveFails 's13-air-read.solo' { param($r) @($r.trial.inputState.effects)[0].caster = $r.trial.companion.unit } 'a saved cast from another caster'
        ArchiveFails 's13-air-write.solo' { param($r) @($r.trial.savedState.effects)[0].caster = $r.trial.before.unit } 'a saved cast by its recipient'
        ArchiveFails 's13-air-read.cotw' { param($r) @($r.trial.inputState.effects)[0].casterLevel = 6 } 'a saved caster level not the loaded effect''s'
        ArchiveFails 's13-air-practice.solo' { param($r) @($r.trial.loadedAt.effects)[0].casterLevel = 0 } 'a loaded effect with no caster level'
        ArchiveFails 's13-air-read.solo' { param($r) @($r.trial.inputState.effects)[0].endTime = ([TimeSpan]::Parse(@($r.trial.inputState.effects)[0].endTime) + [TimeSpan]::FromSeconds(30)).ToString() } 'a saved end time not the loaded effect''s'
        ArchiveFails 's13-air-return-read.cotw' { param($r) @($r.trial.loadedAt.effects)[0].secondsLeft = [double] @($r.trial.loadedAt.effects)[0].secondsLeft + 20 } 'a remaining time that does not follow from the saved end and the clock'
        ArchiveFails 's13-air-read.cotw' { param($r) $r.trial.inputState.effects = @() } 'an archive without the Fly effect'
        ArchiveFails 's13-air-write.cotw' { param($r) @($r.trial.savedState.effects)[0].suppressed = $true } 'a saved effect suppressed'
        ArchiveFails 's13-air-retry-write.cotw' { param($r) $r.trial.savedState.effects = @([pscustomobject]@{ caster = 'x'; casterLevel = 5; endTime = '12:05:00'; active = $true; suppressed = $false }) } 'a grounded save still holding the ended spell'
        ArchiveFails 's13-air-read.solo' { param($r) $r.trial.inputState.spellbook = $null } 'a missing spellbook state'
        ArchiveFails 's13-air-write.solo' { param($r) $r.trial.liveAtSave.spellbook.available = 1 } 'a spent slot back in the archive (live and saved slots differ)'
        ArchiveFails 's13-air-read.cotw' { param($r) $r.trial.loadedAt.spellbook.known = 0; $r.trial.inputState.spellbook.known = 0 } 'a caster who no longer knows Fly'
        ArchiveFails 's13-air-write.cotw' { param($r) $r.trial.savedState.gameTime = ([TimeSpan]::FromSeconds(43300)).ToString() } 'a save clock not the clock at the request'

        # Missing, null and empty observations.
        Fails 's13-air-read.solo' { param($r) $r.trial.PSObject.Properties.Remove('passage') } 'a reader without its passage'
        Fails 's13-air-read.cotw' { param($r) $r.trial.PSObject.Properties.Remove('descent') } 'a reader without its descent'
        Fails 's13-air-read.solo' { param($r) $r.trial.descent = $null } 'a null descent'
        Fails 's13-air-read.solo' { param($r) $r.trial.effectAfterLoad = $null } 'a null resumed effect'
        Fails 's13-air-read.cotw' { param($r) $r.trial.effectAfterLoad = @() } 'no resumed effect'
        Fails 's13-air-read.solo' { param($r) $r.trial.passage.samples = @() } 'a passage without samples'
        Fails 's13-air-read.cotw' { param($r) $r.trial.passage.continuous = $false } 'a broken passage'
        Fails 's13-air-read.solo' { param($r) $r.trial.lit = $null } 'no lit command'
        Fails 's13-air-read.cotw' { param($r) $r.trial.unlit = '6|Fly|Click to take off|False' } 'a command left after the spell'
        Fails 's13-air-write.solo' { param($r) $r.trial.flyCast.cast.effects = @() } 'a cast without its effect'
        Fails 's13-air-write.cotw' { param($r) $r.trial.flyCast.cast.slotsLeft = 1 } 'a cast that spent no slot'
        Fails 's13-air-write.solo' { param($r) $r.trial.PSObject.Properties.Remove('third') } 'a writer without its Wizard'
        Fails 's13-air-retry-write.solo' { param($r) $r.trial.PSObject.Properties.Remove('descentProbe') } 'a retry without its probe'
        Fails 's13-air-retry-write.cotw' { param($r) $r.trial.descentProbe.descent.samples = $null } 'a probe descent without samples'
        Fails 's13-air-practice.solo' { param($r) $r.trial.practice.PSObject.Properties.Remove('beforeCleanup') } 'a practice without its state before cleanup'
        Fails 's13-air-practice.solo' { param($r) $r.trial.practice.hardwareAssessed = 'False' } 'a practice whose hardware flag is not a measured boolean'
        Fails 's13-air-absent-write.cotw' { param($r) $r.trial.effectAfterLoad = $null } 'a removal without its effect read'
        Fails 's13-air-return-read.cotw' { param($r) $r.trial.land = '' } 'a return without its landing'
        # Stale: a changed expiry (a fresh duration, or a clock the command does not show).
        Fails 's13-air-read.solo' { param($r) $r.trial.effectAfterLoad = @(Effect $r.trial.effectAfterLoad[0] 4 '300') } 'a fresh duration after the load'
        Fails 's13-air-read.cotw' { param($r) $r.trial.effectAfterLoad = @(Effect $r.trial.effectAfterLoad[0] 4 '250.5') } 'an expiry the command does not show'
        Fails 's13-air-practice.solo' { param($r) $r.trial.effect = @(Effect $r.trial.effect[0] 4 '280') } 'a practice effect on another clock'
        Fails 's13-air-return-read.cotw' { param($r) $r.trial.effectAfterLoad = @(Effect $r.trial.effectAfterLoad[0] 4 '299.9') } 'a fresh duration after the return'
        Fails 's13-air-read.solo' { param($r) $r.trial.effectAfterLoad = @(Effect $r.trial.effectAfterLoad[0] 3 '6') } 'another caster level after the load'
        # Wrong actors.
        Fails 's13-air-read.solo' { param($r) $r.trial.effectAfterLoad = @(Effect $r.trial.effectAfterLoad[0] 2 $r.trial.first.unit) } 'a resumed effect cast by its recipient'
        Fails 's13-air-write.cotw' { param($r) $r.trial.flyCast.cast.effects = @(Effect $r.trial.flyCast.cast.effects[0] 2 $r.trial.companion.unit) } 'a cast by the companion, not the Wizard'
        Fails 's13-air-retry-write.solo' { param($r) $r.trial.flyCast.cast.effects = @(Effect $r.trial.flyCast.cast.effects[0] 2 $r.trial.first.unit) } 'a retry cast by its recipient'
        Fails 's13-air-read.cotw' { param($r) $r.trial.beforeTravel.unit = $r.trial.companion.unit } 'the companion''s snapshot as the height change'
        Fails 's13-air-read.solo' { param($r) $r.trial.companionAfterDescent.unit = $r.trial.first.unit } 'the main character as the companion after the descent'
        Fails 's13-air-read.solo' { param($r) $r.trial.otherLanded.unit = $r.trial.third.unit } 'the Wizard as the landed companion'
        Fails 's13-air-write.solo' { param($r) $r.trial.third.unit = $r.trial.first.unit } 'the main character as the Wizard'
        Fails 's13-air-write.cotw' { param($r) $r.trial.other.active = 'FlyBuff'; $r.trial.other.source = 'FlyBuff#1' } 'the companion saved on the spell, not its Wings'
        Fails 's13-air-read.solo' { param($r) $r.trial.walk.unit = $r.trial.companion.unit } 'the companion''s walk'
        # Wrong stack.
        Fails 's13-air-read.cotw' { param($r) $r.modStack.requestedMods = @() } 'Call of the Wild''s effect on Flight alone'
        Fails 's13-air-write.solo' { param($r) $r.modStack.requestedMods = @('CallOfTheWild') } 'Flight''s effect credited to Call of the Wild'
        Fails 's13-air-absent-write.cotw' { param($r) $r.modStack.requestedMods = @() } 'the removal on Flight alone'
        Fails 's13-air-return-read.cotw' { param($r) $r.modStack.requestedMods = @() } 'the return on Flight alone'
        Fails 's13-air-read.solo' { param($r) $r.trial.first.active = 'BuffWingsDraconicRed'; $r.trial.first.source = 'BuffWingsDraconicRed#2' } 'a reader resumed on Wings'
        # The descent and the probe.
        Fails 's13-air-read.solo' { param($r) $r.trial.descent.boundEffect = 'KingmakerFlightFlyBuff#1' } 'a descent bound to another effect'
        Fails 's13-air-read.cotw' { param($r) $r.trial.descent.bound = 'FlyBuff#9' } 'a descent of another flight'
        Fails 's13-air-read.cotw' { param($r) $r.trial.descent.last = $r.trial.descent.last -replace '\|landed\|', '|released|' } 'a descent that did not land'
        Fails 's13-air-read.solo' { param($r) $r.trial.descent.orderRefused = $false } 'an order accepted during the descent'
        Fails 's13-air-retry-write.cotw' { param($r) $r.trial.descentProbe.stillDescending = $false } 'a probe after the descent'
        Fails 's13-air-retry-write.solo' { param($r) $r.trial.descentProbe.heightAtRequest = $null } 'a probe without its height'
        Fails 's13-air-retry-write.solo' { param($r) $r.trial.prepared = 2 } 'a prepared probe slot'
        Fails 's13-air-retry-write.cotw' { param($r) $r.trial.requests = 2 } 'a counted probe request'
        Fails 's13-air-read.solo' { param($r) $r.trial.requests = 1 } 'a reader that saved'
        Fails 's13-air-write.cotw' { param($r) $r.trial.archive.problem = 'not settled' } 'an archive with a problem'
        Fails 's13-air-write.solo' { param($r) $r.trial.settled = $false } 'an unsettled archive'
        # The transfer, in the verdict.
        Fails 's13-air-read.solo' { param($r) $r.trial.writer = '20261218T171140Z-s13-air-retry-write' } 'a reader of the retry writer''s save'
        Fails 's13-air-return-read.cotw' { param($r) $r.trial.writer = '20261218T171358Z-s13-air-write' } 'a return read of the airborne save'
        Fails 's13-air-retry-write.cotw' { param($r) $r.trial.writer = '20261218T171358Z-s13-air-write' } 'a writer that took another run''s save'
        # The teardown (Codex R1-F5): each member read, released where owned, verified; the actors among them; the pause.
        Fails 's13-air-read.solo' { param($r) $r.teardown.participants = @($r.teardown.participants | Where-Object { $_.unit -cne $r.trial.companion.unit }) } 'a teardown that did not verify the companion'
        Fails 's13-air-read.cotw' { param($r) @($r.teardown.participants)[1].grounded = $false } 'a companion left airborne'
        Fails 's13-air-write.solo' { param($r) $m = @($r.teardown.participants)[1]; $m.read = 'failed: boom'; $m | Add-Member -NotePropertyName error -NotePropertyValue 'read: boom; ' -Force } 'a member whose read failed'
        Fails 's13-air-write.cotw' { param($r) $m = @($r.teardown.participants)[0]; $m.ownedBefore = 2.5; $m | Add-Member -NotePropertyName release -NotePropertyValue 'failed: refused' -Force } 'a flight whose release failed'
        Fails 's13-air-practice.solo' { param($r) $m = @($r.teardown.participants)[0]; $m.ownedBefore = 2.5 } 'an owned flight with no release attempted'
        Fails 's13-air-read.solo' { param($r) $r.teardown.participants = @($r.teardown.participants) + @(@($r.teardown.participants)[0]) } 'a member verified twice'
        Fails 's13-air-retry-write.solo' { param($r) $r.teardown.verifyPause = 'failed: pause read back True after the undo; captured False' } 'a pause not restored'
        Fails 's13-air-return-read.cotw' { param($r) $r.teardown.waitedSeconds = 9.0 } 'a grounding wait past its bound'
        Fails 's13-air-absent-write.cotw' { param($r) $r.teardown.participants = @() } 'a teardown that verified no one'
        Fails 's13-air-read.cotw' { param($r) $r.teardown.PSObject.Properties.Remove('verifyProduct') } 'a teardown without its product check'
        # A mixed party: the main character's flight released, the companion's release failed but the Wizard still verified,
        # then the companion on the ground after the wait. The failure fails the gate; without it, the record passes.
        $mixed = Load 's13-air-read.solo'
        $m = @($mixed.teardown.participants)
        $m[0].ownedBefore = 0.5; $m[0].carrierBefore = 0.5; $m[0] | Add-Member -NotePropertyName release -NotePropertyValue 'done' -Force; $m[0] | Add-Member -NotePropertyName released -NotePropertyValue $true -Force
        $m[1].ownedBefore = 1.5; $m[1].carrierBefore = 1.5; $m[1] | Add-Member -NotePropertyName release -NotePropertyValue 'done' -Force
        $mixed.teardown.waitedSeconds = 0.5
        $v = Verdict $mixed
        Assert-That ($v.passed) "a mixed-party teardown with each member released and verified failed: $($v.problems -join '; ')"
        $m[1].release = 'failed: the product threw'
        $v = Verdict $mixed
        Assert-That (-not $v.passed -and @($v.problems | Where-Object { $_ -like 'teardown: the flight of*' }).Count -eq 1 -and @($v.problems | Where-Object { $_ -like "teardown: '*' was not verified*" }).Count -eq 0) 'a failed release in a mixed party was not the only teardown problem'

        # ---- Stage D round 4 (Codex D round 3: R1-F3, R1-F4, R1-F5) ----
        foreach ($name in $names) {
            Assert-That ((Get-DRoundMarker (Load $name).trial) -eq 4) "$name lacks the measured round-4 record"
        }
        # R1-F4: the archive rule is required (no marker-selected skip), on both sides of the absent writer.
        ArchiveFails 's13-air-read.solo' { param($r) $r.trial.PSObject.Properties.Remove('stateRule') } 'a reader whose archive marker was deleted'
        ArchiveFails 's13-air-write.cotw' { param($r) $r.trial.stateRule = 'archive-v0' } 'a writer whose archive marker was altered'
        ArchiveFails 's13-air-absent-write.cotw' { param($r) $r.trial.PSObject.Properties.Remove('stateRule') } 'an absent writer without its archive marker'
        Fails 's13-air-absent-write.cotw' { param($r) $r.trial.PSObject.Properties.Remove('inputState') } 'an absent writer without its input archive'
        Fails 's13-air-absent-write.cotw' { param($r) $r.trial.savedState | Add-Member -NotePropertyName error -NotePropertyValue 'InvalidDataException: boom' -Force } 'an absent writer whose own save is unreadable'
        Fails 's13-air-absent-write.cotw' { param($r) @($r.trial.inputState.units)[0].position.x = [double] @($r.trial.inputState.units)[0].position.x + 0.4 } 'an absent writer whose input holds the main character elsewhere'
        Fails 's13-air-absent-write.cotw' { param($r) @($r.trial.savedState.units)[1].flyHeight = 1.5 } 'an absent writer that saved the companion aloft'
        Fails 's13-air-absent-write.cotw' { param($r) @($r.trial.savedState.effects)[0].endTime = '12:09:00' ; @($r.trial.liveAtSave.effects)[0].endTime = '12:09:00' } 'an absent writer whose save changed the effect''s end'
        Fails 's13-air-absent-write.cotw' { param($r) $r.trial.savedState.spellbook.available = 1; $r.trial.liveAtSave.spellbook.available = 1 } 'an absent writer whose save gave a slot back'
        Fails 's13-air-absent-write.cotw' { param($r) @($r.trial.inputState.effects)[0].caster = $r.trial.first.unit; @($r.trial.loadedAt.effects)[0].caster = $r.trial.first.unit } 'an absent writer whose input cast is by its recipient'
        # R1-F4: the archived cast bound to the recorded Wizard (another caster agreeing live is still not the Wizard).
        ArchiveFails 's13-air-read.solo' { param($r) @($r.trial.inputState.effects)[0].caster = 'u99'; @($r.trial.loadedAt.effects)[0].caster = 'u99'; $r.trial.inputState.spellbook.owner = 'u99'; $r.trial.loadedAt.spellbook.owner = 'u99' } 'a saved cast from someone other than the recorded Wizard'
        # R1-F4: the source token and the flight serial are separate identities.
        Fails 's13-air-read.solo' { param($r) $r.trial.descent.bound = 'KingmakerFlightFlyBuff#3' } 'a descent token that is not the resumed flight''s'
        Fails 's13-air-read.cotw' { param($r) $r.trial.first.source = 'FlyBuff#'; $r.trial.beforeTravel.source = 'FlyBuff#'; $r.trial.descent.bound = 'FlyBuff#' } 'a token with an empty counter'
        Fails 's13-air-read.solo' { param($r) $r.trial.beforeTravel.source = 'KingmakerFlightFlyBuff#7' } 'a height change on another token'
        Fails 's13-air-read.cotw' { param($r) $r.trial.descent.serialAtStart = 9 } 'a descent whose serial at start is another flight''s'
        $renumbered = Load 's13-air-read.solo'
        foreach ($x in @($renumbered.trial.first, $renumbered.trial.beforeTravel)) { $x.source = 'KingmakerFlightFlyBuff#41' }
        $renumbered.trial.descent.bound = 'KingmakerFlightFlyBuff#41'
        $v = Verdict $renumbered
        Assert-That ($v.passed) "an independently numbered source token (#41) with its own serial failed: $($v.problems -join '; ')"
        # R1-F4: the trace contents.
        Fails 's13-air-read.solo' { param($r) $r.trial.descent.samples = @() } 'an empty descent trace'
        Fails 's13-air-read.cotw' { param($r) $s = @($r.trial.descent.samples); $s[40][8] = 7 } 'an owned sample of another flight in the trace'
        Fails 's13-air-read.solo' { param($r) $s = @($r.trial.descent.samples); foreach ($x in $s) { if ([double] $x[6] -ge 0 -and $x[9]) { $x[8] = -1 } } } 'the sentinel throughout the owned descent with valid samples before the removal'
        Fails 's13-air-retry-write.solo' { param($r) $s = @($r.trial.descentProbe.descent.samples); $s[5][0] = [long] $s[5][0] + 3 } 'a trace that skips frames'
        Fails 's13-air-retry-write.cotw' { param($r) $s = @($r.trial.descentProbe.descent.samples); $s[6][5] = [double] $s[3][5] + 0.5 } 'a carrier that rose in the trace'
        Fails 's13-air-read.solo' { param($r) $s = @($r.trial.descent.samples); $s[-1][6] = 1.0; $s[-1][8] = 2 } 'a flight owned again after its release'
        Fails 's13-air-read.cotw' { param($r) $r.trial.descent.derived.maxStepError = 0.02 } 'a trace off the 3.048 m/s steps'
        # Transfer stand-ins below exercise the cross-process comparison independently.
        function Unrelated([string[]] $Roles) {
            $spells = [pscustomobject]@{}; $bar = [pscustomobject]@{}; $fa = [pscustomobject]@{}
            foreach ($role in $Roles) {
                $spells | Add-Member -NotePropertyName $role -NotePropertyValue @('WizardSpellbook|1|magic-missile', 'WizardSpellbook|1|shield|available')
                $bar | Add-Member -NotePropertyName $role -NotePropertyValue @('0|MechanicActionBarSlotItem|potion|ok', '3|FlyCommandSlot|fly|ok')
                $fa | Add-Member -NotePropertyName $role -NotePropertyValue ([pscustomobject]@{ actions = @('3|FlyCommandSlot|fly'); count = 1 })
            }
            return [pscustomobject]@{ party = $Roles; spells = $spells; toolbar = $bar; flightActions = $fa }
        }
        Fails 's13-air-read.solo' { param($r) $r.trial.dRound = 5 } 'an altered round marker'
        Fails 's13-air-write.cotw' { param($r) $r.trial.dRound = '4' } 'a round marker that is not a number'
        Fails 's13-air-read.cotw' { param($r) $r.trial.PSObject.Properties.Remove('unrelatedAtLoad') } 'a round-4 reader without its unrelated state'
        Fails 's13-air-write.solo' { param($r) $r.trial.PSObject.Properties.Remove('unrelatedAtSave') } 'a round-4 writer without its unrelated state'
        Fails 's13-air-absent-write.cotw' { param($r) $r.trial.PSObject.Properties.Remove('unrelatedAtSave') } 'a removal without its state at the save'
        Fails 's13-air-write.solo' { param($r) $r.trial.unrelatedAtSave.party = @('recipient', 'companion') } 'a party without the Wizard'
        Fails 's13-air-practice.solo' { param($r) $r.trial.unrelatedAtLoad.flightActions.recipient = [pscustomobject]@{ actions = @('3|FlyCommandSlot|fly', '5|FlyCommandSlot|fly'); count = 2 } } 'a duplicated flight action'
        Fails 's13-air-return-read.cotw' { param($r) $r.trial.unrelatedAtLoad.flightActions.recipient.count = 3 } 'a flight-action count that does not match its actions'
        Fails 's13-air-retry-write.solo' { param($r) $r.trial.descentProbe.prepared = 1 } 'a prepared probe slot at the refusal'
        Fails 's13-air-retry-write.cotw' { param($r) $r.trial.descentProbe.PSObject.Properties.Remove('requests') } 'a probe without its request count'
        Fails 's13-air-read.solo' { param($r) @($r.teardown.participants)[1].supported = $false } 'a companion not verified on its support'
        Fails 's13-air-write.cotw' { param($r) @($r.teardown.participants)[1].aboveSupport = 1.5; @($r.teardown.participants)[1].viewAboveSupport = 1.5 } 'a companion whose view and entity agree 1.5 m above its support'
        Fails 's13-air-read.cotw' { param($r) $m = @($r.teardown.participants)[0]; $m.ownedRead = 'failed: boom'; $m.read = 'failed: boom'; $m | Add-Member -NotePropertyName error -NotePropertyValue 'read: boom; ' -Force } 'a failed diagnostic read that suppressed the release attempt'
        Fails 's13-air-write.solo' { param($r) $m = @($r.teardown.participants)[1]; $m | Add-Member -NotePropertyName foreign -NotePropertyValue 'airborne without a product flight: left as it is' -Force; $m | Add-Member -NotePropertyName release -NotePropertyValue 'done' -Force } 'a foreign flight released'
        # A run with Flight absent (product absent by design): no product read, release or foreign write, every member grounded.
        Fails 's13-air-absent-write.cotw' { param($r) @($r.teardown.participants)[0] | Add-Member -NotePropertyName release -NotePropertyValue 'done' -Force } 'a run without Flight that claims a release'
        Fails 's13-air-absent-write.cotw' { param($r) @($r.teardown.participants)[1] | Add-Member -NotePropertyName ownedRead -NotePropertyValue 'done' -Force } 'a run without Flight that read a product ownership'
        Fails 's13-air-absent-write.cotw' { param($r) @($r.teardown.participants)[2] | Add-Member -NotePropertyName foreign -NotePropertyValue 'airborne without a product flight: left as it is' -Force } 'a run without Flight with a foreign flight'
        Fails 's13-air-absent-write.cotw' { param($r) @($r.teardown.participants)[0].supported = $false } 'a run without Flight with a member off its support'
        Fails 's13-air-read.solo' { param($r) $r.product = [pscustomobject]@{ absent = $true } } 'a run that needs Flight recording the product absent'
        # Across the transfer: the reader's unrelated state against its writer's (Assert-UnrelatedTransfer in the save path).
        $roles = @('recipient', 'companion', 'wizard')
        Assert-UnrelatedTransfer 's13-air-read' (Unrelated $roles) (Unrelated $roles)
        $lost = Unrelated $roles; $lost.spells.companion = @('WizardSpellbook|1|magic-missile')
        Assert-Throws { Assert-UnrelatedTransfer 's13-air-read' (Unrelated $roles) $lost } 'spells changed' 'an unrelated spell lost through the save'
        $bad = Unrelated $roles; $bad.toolbar.wizard = @('0|MechanicActionBarSlotItem|potion|bad', '3|FlyCommandSlot|fly|ok')
        Assert-Throws { Assert-UnrelatedTransfer 's13-air-return-read' (Unrelated $roles) $bad } 'shortcuts changed' 'a shortcut no longer usable after the return'
        $covered = Unrelated $roles; $visible = Unrelated $roles
        $covered.toolbar.recipient = @('139|MechanicActionBarSlotItem|potion|ok')
        $covered.flightActions.recipient = [pscustomobject]@{ actions = @('139|Fly command|Fly command: Fly'); count = 1 }
        $visible.flightActions.recipient = [pscustomobject]@{ actions = @(); count = 0 }
        $visible.toolbar.recipient = @('139|MechanicActionBarSlotItem|potion|ok')
        Assert-UnrelatedTransfer 's13-air-absent-write' $covered $visible
        Assert-UnrelatedTransfer 's13-air-return-read' $visible $covered
        foreach ($row in '139|MechanicActionBarSlotItem|scroll|ok','') {
            $visible.toolbar.recipient = @(if ($row) { $row })
            Assert-Throws { Assert-UnrelatedTransfer 's13-air-absent-write' $covered $visible } 'shortcuts changed' 'lost or changed shortcut under departing overlay'
            Assert-Throws { Assert-UnrelatedTransfer 's13-air-return-read' $visible $covered } 'shortcuts changed' 'lost or changed shortcut under returning overlay'
        }
        $gone = Unrelated $roles; $gone.party = @('recipient', 'companion')
        Assert-Throws { Assert-UnrelatedTransfer 's13-air-practice' (Unrelated $roles) $gone } 'party roles' 'a member missing after the load'
        $flyGone = Unrelated $roles; $flyGone.toolbar.recipient = @('0|MechanicActionBarSlotItem|potion|ok'); $flyGone.flightActions.recipient = [pscustomobject]@{ actions = @(); count = 0 }
        Assert-UnrelatedTransfer 's13-air-absent-write' (Unrelated $roles) $flyGone
        Assert-Throws { Assert-UnrelatedTransfer 's13-air-read' (Unrelated $roles) $flyGone } 'flight actions' 'an ordinary reader that lost its Fly command'
        Assert-Throws { Assert-UnrelatedTransfer 's13-air-read' $null (Unrelated $roles) } 'missing' 'a reader whose writer recorded no unrelated state'
        Fails 's13-air-read.solo' { param($r) $r.trial.PSObject.Properties.Remove('dRound') } 'no trial marker'
        Fails 's13-air-write.solo' { param($r) $r.trial.PSObject.Properties.Remove('savedState'); $r.trial.PSObject.Properties.Remove('stateRule') } 'no marker or archive'
        Fails 's13-air-absent-write.cotw' { param($r) $r.trial.unrelatedAtSave.ids.wizard = $r.trial.first.unit } 'another character in place of the Wizard'
        Fails 's13-air-absent-write.cotw' { param($r) $r.trial.unrelatedAtLoad.spells.wizard = @() } 'missing unrelated selection at removal'
        Fails 's13-air-return-read.cotw' { param($r) $r.trial.unrelatedAtLoad.toolbar.wizard = @() } 'missing prepared shortcut at return'
        Fails 's13-air-return-read.cotw' { param($r) $r.trial.third.carrier = 1 } 'the grounded Wizard left aloft'
        Fails 's13-air-write.cotw' { param($r) $r.trial.savedState.spellbook.slots = 2; $r.trial.liveAtSave.spellbook.slots = 2 } 'matching incorrect slot counts'

        # The transfer path: each reader's producer, each writer alone; the input is its writer's archive, and the reader's
        # cold start holds the writer's saved snapshots of the same units.
        $seed = 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks'
        foreach ($name in $names) { $r = Load $name; Assert-TransferPair ([string] $r.scenario) ([string] $r.trial.writer) $seed }
        Assert-Throws { Assert-TransferPair 's13-air-return-read' '20261218T171358Z-s13-air-write' $seed } 'writer' 'a return read of the airborne writer'
        Assert-Throws { Assert-TransferPair 's13-air-read' '20261218T171140Z-s13-air-retry-write' $seed } 'writer' 'a reader of the retry writer'
        Assert-Throws { Assert-TransferPair 's13-air-practice' '20261218T171847Z-s13-air-absent-write' $seed } 'writer' 'a practice of the removal''s save'
        Assert-Throws { Assert-TransferPair 's13-air-retry-write' '20261218T170954Z-s13-air-write' $seed } 'cannot take' 'a retry writer given an input'
        foreach ($pair in @(@('s13-air-write.solo', 's13-air-read.solo'), @('s13-air-write.cotw', 's13-air-read.cotw'), @('s13-air-absent-write.cotw', 's13-air-return-read.cotw'))) {
            $w = Load $pair[0]; $rd = Load $pair[1]
            Assert-That ($w.trial.archive.sha256 -ceq $rd.trial.inputSha256) "$($pair[1]) did not read $($pair[0])'s archive"
            Assert-ColdPosition $w.trial.before $rd.trial.first
            Assert-ColdPosition $w.trial.other $rd.trial.companion
            Assert-ColdPosition $w.trial.third $rd.trial.third
            Assert-UnrelatedTransfer $rd.scenario $w.trial.unrelatedAtSave $rd.trial.unrelatedAtLoad
        }
        $w = Load 's13-air-write.solo'; $rd = Load 's13-air-read.solo'
        $rd.trial.unrelatedAtLoad.spells.wizard = @($rd.trial.unrelatedAtLoad.spells.wizard -cnotmatch '\|spent$')
        Assert-Throws { Assert-UnrelatedTransfer $rd.scenario $w.trial.unrelatedAtSave $rd.trial.unrelatedAtLoad } 'spells changed' 'a lost spent preparation'
        Assert-Throws { Assert-ColdPosition $w.trial.before $rd.trial.companion } 'identity' 'the companion as the saved main character'
        $rd.trial.first.x = [double] $rd.trial.first.x + 0.3
        Assert-Throws { Assert-ColdPosition $w.trial.before $rd.trial.first } 'position' 'a reader started away from the saved position'
    }

    Test-Case 'the Fly controls verdicts read the spell, its source, the prices, the pad orders and the real-time fallback, not only the labels' {
        param($lab)
        # The positive fixtures are the native records of s13-fly-controls-open, s13-fly-controls-pilot-open, s13-fly-pad-open
        # and s13-fly-realtime-open on each stack (tests/runtime/fixtures/s13d-controls), sanitized as the Stage A fixtures are.
        # (Set aside until those records exist: add them with sanitize_fixtures.py and insert this block after the Stage D one.)
        $dir = Join-Path $PSScriptRoot 'fixtures/s13d-controls'
        function Load([string] $Name) {
            return Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $dir "$Name.json") | ConvertFrom-Json
        }
        $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        function Verdict($Result) {
            $Result | Add-Member -NotePropertyName isolation -NotePropertyValue $isolation -Force
            return Get-RunVerdict ([string] $Result.scenario) $Result ([pscustomobject]@{ contention = $null; exit_code = 0; terminated = $false }) ([pscustomobject]@{ clean = $true })
        }
        function CheckData($Result, [string] $Prefix) { return @($Result.checks | Where-Object { ([string] $_.name).StartsWith($Prefix) })[0].data }
        function Fails([string] $Name, [scriptblock] $Change, [string] $What) {
            $r = Load $Name
            & $Change $r
            Assert-That (@($r.checks | Where-Object { $_.passed -ne $true }).Count -eq 0) "$What changed a label"
            $v = Verdict $r
            Assert-That (-not $v.passed -and @($v.problems | Where-Object { $_ -notlike 'check failed*' -and $_ -notlike 'required check missing*' }).Count -gt 0) "$What passed the verdict"
        }
        function Effect([string] $Line, [int] $Field, [string] $Value) { $f = $Line -split '\|'; $f[$Field] = $Value; return $f -join '|' }
        $names = @(Get-ChildItem -LiteralPath $dir -Filter '*.json' | ForEach-Object { $_.BaseName })
        Assert-That ($names.Count -eq 10) "expected the 10 native records, found $($names.Count)"
        foreach ($name in $names) { $v = Verdict (Load $name); Assert-That ($v.passed) "the native record $name failed the verdict: $($v.problems -join '; ')" }

        # The spell and its source.
        Fails 's13-fly-controls-open.solo' { param($r) $d = CheckData $r 'fly controls setup:'; $d.effects = @() } 'no Fly effect'
        Fails 's13-fly-controls-open.cotw' { param($r) $d = CheckData $r 'fly controls setup:'; $d.effects = @((Effect $d.effects[0] 2 $d.recipient)) } 'a Fly cast by its recipient'
        Fails 's13-fly-controls-open.solo' { param($r) $d = CheckData $r 'fly controls setup:'; $d.effects = @((Effect $d.effects[0] 3 '6')) } 'another caster level'
        Fails 's13-fly-controls-open.cotw' { param($r) $d = CheckData $r 'fly controls setup:'; $d.grantedWings = 1 } 'Wings granted'
        Fails 's13-fly-controls-pilot-open.solo' { param($r) $r.modStack.requestedMods = @('CallOfTheWild') } 'Flight alone''s record on Call of the Wild'
        Fails 's13-fly-pad-open.solo' { param($r) $r.flightSource.takeoffs[0].boundSource = 'BuffWingsDraconicRed' } 'a takeoff on the Wings'
        Fails 's13-fly-realtime-open.cotw' { param($r) $r.flightSource.spellBuff = 'KingmakerFlightFlyBuff' } 'the other stack''s buff'
        Fails 's13-fly-controls-open.solo' { param($r) $r.flightSource.takeoffs = @() } 'no takeoff observed'

        # The prices.
        Fails 's13-fly-controls-open.solo' { param($r) (CheckData $r 'destination vertical:').quote = 1.0 } 'the Wings'' vertical price on the spell'
        Fails 's13-fly-controls-open.cotw' { param($r) (CheckData $r 'destination combined:').quote = 7.0 } 'the Wings'' combined price with the pilot off'
        Fails 's13-fly-controls-pilot-open.solo' { param($r) (CheckData $r 'destination first wheel:').spent = 8.0 } 'the pilot-off price in the pilot run'
        Fails 's13-fly-controls-open.solo' { param($r) $t = CheckData $r 'fly price table:'; $t[1].quote = 6.0; $t[1].expected = 6.0 } 'the pilot''s climb price with the pilot off'
        Fails 's13-fly-controls-pilot-open.cotw' { param($r) $t = CheckData $r 'fly price table:'; $t[4].quote = 5.0; $t[4].expected = 5.0 } 'the pilot-off descent price with the pilot on'
        Fails 's13-fly-controls-open.solo' { param($r) $t = CheckData $r 'fly price table:'; $t[0].available = 36.576 } 'the stale native handover budget'
        Fails 's13-fly-controls-open.cotw' { param($r) $t = CheckData $r 'fly price table:'; $t[3].spent = 0.0 } 'a carried descent that spent nothing'
        Fails 's13-fly-controls-open.solo' { param($r) $t = CheckData $r 'fly price table:'; $t[2].committed = 1 } 'a cancelled preview carried out'
        Fails 's13-fly-controls-open.cotw' { param($r) $t = CheckData $r 'fly price table:'; $t[0].previewRolls = 1 } 'a preview that rolled'
        Fails 's13-fly-controls-pilot-open.solo' { param($r) $t = CheckData $r 'fly price table:'; $t[1].sequence = 'MoveOnly' } 'a climb shown as level'
        Fails 's13-fly-controls-pilot-open.cotw' { param($r) $t = CheckData $r 'fly price table:'; $t[0].label = [string] $t[0].label + ' (move 13.1 ft + 92° sharp 5 ft = 18.1 ft)' } 'a row priced with a sharp-turn fee'
        Fails 's13-fly-controls-open.solo' { param($r) $t = CheckData $r 'fly price table:'; $t[4].offHeadingDegrees = 92.0 } 'a row aimed off the incoming heading'
        Fails 's13-fly-controls-pilot-open.solo' { param($r) $t = CheckData $r 'fly price table:'; $t[0].routeMetres = 4.0964 } 'a row whose route bent round an obstacle'
        Fails 's13-fly-pad-open.cotw' { param($r) (CheckData $r 'pad order VerticalOnly:').quote = 1.0 } 'the Wings'' pad vertical price'
        Fails 's13-fly-pad-open.solo' { param($r) $d = CheckData $r 'pad order Diagonal:'; $d.quote = [double] $d.path + 1.0 } 'the Wings'' pad combined price'
        Fails 's13-fly-pad-open.cotw' { param($r) (CheckData $r 'pad landing:').landingSpent = 2.5 } 'the Wings'' landing price'
        Fails 's13-fly-pad-open.solo' { param($r) (CheckData $r 'pad landing:').flightSpeed = 3.048 } 'a landing measured at the ground speed'
        Fails 's13-fly-realtime-open.solo' { param($r) (CheckData $r 'fly realtime to turn-based:').sameTurn = $false } 'a takeoff debit read across turns'

        # The real-time fallback.
        Fails 's13-fly-realtime-open.solo' { param($r) (CheckData $r 'fly realtime start:').grounded = $false } 'a flyer left up in real-time combat'
        Fails 's13-fly-realtime-open.cotw' { param($r) $d = CheckData $r 'fly realtime start:'; $d.effectAfter = Effect $d.effectAfter 9 '1' } 'a new spell instance after the landing'
        Fails 's13-fly-realtime-open.solo' { param($r) (CheckData $r 'fly realtime start:').turnBasedCombat = $true } 'a turn-based start'
        Fails 's13-fly-realtime-open.cotw' { param($r) (CheckData $r 'fly realtime refusal:').click = 'Flight Tester|TakeOff|flying at 0.5 m.' } 'a takeoff in real-time combat'
        Fails 's13-fly-realtime-open.solo' { param($r) (CheckData $r 'fly realtime to turn-based:').spent = 0.0 } 'a free takeoff on the flyer''s turn'
        Fails 's13-fly-realtime-open.cotw' { param($r) (CheckData $r 'fly realtime from turn-based:').grounded = $false } 'no landing on the switch to real time'
        # ---- Stage D round 4 (Codex R2-F1): actors, instances and execution records ----
        Fails 's13-fly-controls-open.solo' { param($r) $d = CheckData $r 'destination combined:'; $d.committed = 0 } 'a combined order with no commit'
        Fails 's13-fly-controls-open.cotw' { param($r) $d = CheckData $r 'destination combined:'; $d.settled = 2 } 'a combined order settled twice'
        Fails 's13-fly-controls-pilot-open.solo' { param($r) $d = CheckData $r 'destination first wheel:'; $d.receipt = $null } 'a first wheel without its receipt'
        Fails 's13-fly-controls-open.solo' { param($r) $d = CheckData $r 'destination combined:'; $d.receipt = $d.receipt -replace 'outcome=reconciled', 'outcome=residual: the walk ran over' } 'a combined order that did not reconcile'
        Fails 's13-fly-controls-open.cotw' { param($r) $d = CheckData $r 'destination level:'; $d.moves = 0 } 'a level click that dispatched no move'
        Fails 's13-fly-pad-open.solo' { param($r) $d = CheckData $r 'pad order Diagonal:'; $d.receipt = $null } 'a gamepad combined order without its receipt'
        Fails 's13-fly-pad-open.cotw' { param($r) $d = CheckData $r 'pad order MoveOnly:'; $d.commands = 2 } 'a gamepad level order dispatched twice'
        Fails 's13-fly-pad-open.solo' { param($r) $d = CheckData $r 'pad order Diagonal:'; $d.settlements = 2 } 'a gamepad combined order settled twice'
        Fails 's13-fly-pad-open.cotw' { param($r) $d = CheckData $r 'pad order MoveOnly:'; $d.message = 'Flight Tester: the order was stopped.' } 'a gamepad order whose arrival was an interruption'
        Fails 's13-fly-realtime-open.solo' { param($r) $d = CheckData $r 'fly realtime start:'; $d.effectBefore = Effect $d.effectBefore 9 '123'; $d.effectAfter = Effect $d.effectAfter 9 '123' } 'a real-time order on another spell instance'
        Fails 's13-fly-controls-open.solo' { param($r) $r.flightSource.airborneSamples.foreign = 1 } 'a foreign flight in the source watch'
        Fails 's13-fly-pad-open.cotw' { param($r) @($r.flightSource.takeoffs)[0].activeIsBoundInstance = $false } 'a takeoff on another instance'
        Fails 's13-fly-realtime-open.cotw' { param($r) @($r.flightSource.takeoffs)[0].otherFlyerActiveSource = 'FlyBuff' } 'a takeoff while another flyer held the spell'
        foreach ($stack in 'solo','cotw') {
            $name = "s13-fly-controls-open.$stack"
            Fails $name { param($r) (CheckData $r 'fly controls setup:').PSObject.Properties.Remove('dRound') } 'missing control marker'
            Fails $name { param($r) (CheckData $r 'fly controls setup:').recipient = 'another-recipient' } 'recipient changed after cast'
            Fails $name { param($r) $r.flightSource.takeoffs[0].effectInstance = '0' } 'the observed takeoff used another effect'
            Fails $name { param($r) (CheckData $r 'destination level:').forecastMetres = 12 } 'incorrect forecast'
            Fails $name { param($r) (CheckData $r 'destination vertical:').label = 'no cost shown' } 'missing forecast'
            Fails $name { param($r) (CheckData $r 'destination combined:').remaining = 1 } 'wrong remainder'
            Fails $name { param($r) (CheckData $r 'destination combined:').approved = $false } 'unapproved order'
            Fails $name { param($r) (CheckData $r 'destination first wheel:').settled = 2 } 'duplicate wheel settlement'
            Fails $name { param($r) (CheckData $r 'destination first wheel:').lastOrder = 'interrupted' } 'wheel climb interrupted'
            Fails $name { param($r) $d = CheckData $r 'destination combined:'; $d.receipt = $d.receipt -replace 'walked=[0-9.]+','walked=0.0000' } 'empty walk despite reconciled label'
            Fails "s13-fly-crossing.$stack" { param($r) (CheckData $r 'passage: back refusal').extra = 1 } 'charged high refusal'
            Fails "s13-fly-crossing.$stack" { param($r) foreach ($s in (CheckData $r 'passage: out arrival').samples) { $s.entity[0] = 19 } } 'footprint missed the chandelier'
            Fails "s13-fly-crossing.$stack" { param($r) (CheckData $r 'passage: out refusal').orders = 1 } 'dispatched high order'
            Fails "s13-fly-crossing.$stack" { param($r) (CheckData $r 'passage: back arrival').target[0] += 4 } 'low crossing on another route'
            Fails "s13-fly-pad-open.$stack" { param($r) (CheckData $r 'pad landing:').after = 4.75 } 'air budget reported as ground movement'
            Fails "s13-fly-pad-open.$stack" { param($r) (CheckData $r 'pad order Diagonal:').allowed = $false } 'unapproved pad move'
            Fails "s13-fly-realtime-open.$stack" { param($r) (CheckData $r 'fly realtime walk:').miss = 7.58 } 'AI continued past the target'
        }
        Fails 's13-fly-controls-open.solo' { param($r) $d = CheckData $r 'destination level:'; $d.unit = (CheckData $r 'fly controls setup:').caster } 'a level click by the Wizard, not the recipient'
        Fails 's13-fly-controls-pilot-open.cotw' { param($r) $d = CheckData $r 'destination combined:'; $d.effectInstance = '42' } 'a combined order bound to another instance'
        Fails 's13-fly-pad-open.solo' { param($r) $d = CheckData $r 'pad order Diagonal:'; $d.PSObject.Properties.Remove('unit') } 'a gamepad order without its actor'
        Fails 's13-fly-realtime-open.cotw' { param($r) $d = CheckData $r 'fly realtime refusal:'; $d.unit = 'u9' } 'a real-time refusal for another character'
        Fails 's13-fly-controls-open.cotw' { param($r) (CheckData $r 'fly controls setup:').dRound = 3 } 'an altered controls marker'
        Fails 's13-fly-realtime-open.solo' { param($r) (CheckData $r 'fly realtime walk:').walked = 0.4 } 'no walk after the real-time fallback'
        Fails 's13-fly-realtime-open.cotw' { param($r) (CheckData $r 'fly realtime walk:').turnBasedCombat = $true } 'a walk measured after the combat turned turn-based'

    }


    Test-Case 'a fixture is chosen by file name only, and the native gate runs the verdict''s scenarios except the fixture tool' {
        param($lab)
        foreach ($name in @('FLIGHT_FIXTURE_NO_MODS_SEED.master.zks', 'a.zks', 'Fixture-2.desktop_1.zks')) { Assert-FixtureName $name }
        foreach ($name in @('', '.zks', '..\other.zks', 'sub\other.zks', 'sub/other.zks', 'C:\other.zks', '\\server\share\other.zks', '.hidden.zks', 'other.zks ', 'other.txt', 'other.zks.bak', 'other.ZKS')) {
            Assert-Throws { Assert-FixtureName $name } 'not a path' "the fixture name '$name'"
        }
        foreach ($scenario in @('s13-fly-descent-open', 's13-fly-descent-turn-open', 's13-fly-play-open', 's13-fly-budget-open', 's13-fly-budget-pilot-open', 's13-spell-inventory', 's13-spell-cast', 's13-spell-survey', 's08-aim-steady-open', 's07-budget-open', 's05-aim-open', 's04-gamepad-open', 's01a-elevation', 's01b-controls')) {
            Assert-That (Test-GateScenario $scenario) "the gate does not run $scenario"
        }
        foreach ($scenario in @('s00-make-fixture', 'S08-AIM-STEADY-OPEN', 's08-aim-steady', 's99-unknown', '')) {
            Assert-That (-not (Test-GateScenario $scenario)) "the gate runs '$scenario'"
        }
    }

    Test-Case 'persistence trials reject unrelated or unbound input and substitution' {
        $seed = 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks'
        $id = '20261217T010000Z-s12-indoor-write'
        Assert-TransferPair 's12-indoor-read' $id $seed
        Assert-TransferPair 's12-absent-write' $id $seed
        Assert-TransferPair 's12-slots' $id $seed
        Assert-TransferPair 's12-practice' $id $seed
        Assert-That ('s12-practice' -cnotin $script:SaveWriters) 'practice may never write'
        foreach ($type in 'exit','quick') {
            Assert-TransferPair "s12-$type-read" ($id -replace 'indoor',$type) $seed
            Assert-Throws { Assert-TransferPair "s12-$type-read" $id $seed } 'writer' 'wrong save path'
            $bad = [pscustomobject]@{ file = 'Manual_2_FLIGHT_S12.zks'; sha256 = ('a' * 64) }
            Assert-Throws { Assert-TrialArchive $root $bad "s12-$type-write" } 'unrecognized' 'manual mistaken for auto or quick'
        }
        $floor = [pscustomobject]@{ unit = 'a'; area = 'west'; scene = 'hall'; surface = 'tile'; support = 1.44; x = 1; z = 1 }
        $other = $floor.PSObject.Copy()
        $other.x = 1.04
        $other.z = 1.04
        Assert-Throws { Assert-ColdPosition $floor $other } 'position' 'combined drift exceeds tolerance'
        foreach ($bad in @('', $id.ToUpperInvariant(), "..\$id", "$id.zks", "$id\..", ($id -replace 'indoor','ground'))) {
            Assert-Throws { Assert-TransferPair 's12-indoor-read' $bad $seed } 'writer' 'different producer'
        }
        Assert-Throws { Assert-TransferPair 's12-indoor-write' $id $seed } 'cannot take' 'seed substitution'
        Assert-Throws { Assert-TransferPair 's12-open-write' '' 'other.zks' } 'fast-start' 'different master'
        Assert-Throws { Assert-TransferPair 's09-pad-floor-open' $id $seed } 'unsupported' 'ordinary scenario'
        Assert-Throws { Assert-TransferPair 's12-any-write' '' $seed } 'unsupported' 'general save'
        Assert-Throws { Assert-SaveRoster @() @('CallOfTheWild') } 'roster' 'missing mod'
        Assert-Throws { Assert-SaveRoster @([pscustomobject]@{ id = 'Test' }) @('CallOfTheWild') } 'unverified' 'wrong mod'
        $fake = [pscustomobject]@{ file = '..\Manual_2_FLIGHT_S12.zks'; sha256 = ('a' * 64); bytes = 20 }
        Assert-Throws { Assert-TrialArchive $root $fake 's12-indoor-write' } 'unrecognized' 'path input'
        $fake.file = 'Manual_2_FLIGHT_S12.zks'
        [IO.File]::WriteAllBytes((Join-Path $root $fake.file), [byte[]](1,2))
        Assert-Throws { Assert-TrialArchive $root $fake 's12-indoor-write' } 'bytes differ' 'substitution'
        $fake.bytes = 2
        $fake.sha256 = Get-Sha256 (Join-Path $root $fake.file)
        Assert-Throws { Assert-TrialArchive $root $fake 's12-indoor-write' } 'central directory' 'truncated save'
        foreach ($s in $script:SaveTrials) { Assert-That (Test-GateScenario $s) "missing gate for $s" }
        $removed = [pscustomobject]@{ loadedMods = @('KingmakerFlightHarness'); stagedModsMatch = @(); stackMatchesReceipt = $true }
        Assert-That (@(Get-ModStackProblems $removed @() 's12-absent-write').Count -eq 0) 'absent roster'
        Assert-That (@(Get-ModStackProblems $removed @() 's12-indoor-read').Count -gt 0) 'ordinary roster weakened'
        $removed.loadedMods += 'KingmakerFlight'
        Assert-That (@(Get-ModStackProblems $removed @() 's12-absent-write').Count -gt 0) 'disabled passed as absent'
    }

    Test-Case 'a fixture master is read only from inside the lab''s own fixtures folder: a linked master, a redirected folder and a missing master are refused before staging' {
        param($lab)
        New-Item -ItemType Directory -Force -Path $lab.Fixtures | Out-Null
        Set-Content -LiteralPath (Join-Path $lab.Fixtures 'ORDINARY.master.zks') -Value 'lab fixture bytes'
        # An ordinary master of the lab is found and stages with matching hashes.
        $master = Resolve-FixtureMaster $lab 'ORDINARY.master.zks'
        $saves = Join-Path $lab.Profiles 'fixture-run\Saved Games'
        New-Item -ItemType Directory -Force -Path $saves | Out-Null
        $staged = Copy-FixtureVerified $master (Join-Path $saves 'Manual_1_FLIGHT_FIXTURE.zks') (Get-Sha256 $master)
        Assert-That ($staged -eq (Get-Sha256 $master) -and (Get-Sha256 (Join-Path $saves 'Manual_1_FLIGHT_FIXTURE.zks')) -eq $staged) 'the ordinary master did not stage with matching hashes'
        # A master hard-linked to a save outside the lab (the owner's campaign save) has a valid name and matching hashes.
        $campaign = Join-Path $lab.OwnerData 'Saved Games\Manual_1.zks'
        New-Item -ItemType HardLink -Path (Join-Path $lab.Fixtures 'LINKED.master.zks') -Target $campaign | Out-Null
        Assert-Throws { Resolve-FixtureMaster $lab 'LINKED.master.zks' } 'hard-linked' 'a master hard-linked to a save outside the lab'
        Assert-Throws { Resolve-FixtureMaster $lab 'ABSENT.master.zks' } 'Fixture master' 'a master that does not exist'
        Assert-Throws { Resolve-FixtureMaster $lab '..\ORDINARY.master.zks' } 'not a path' 'a path instead of a file name'
        # The fixtures folder itself redirected to the owner's saves: the owner's save answers to a valid file name.
        Remove-Item -LiteralPath $lab.Fixtures -Recurse -Force
        New-Junction $lab.Fixtures (Join-Path $lab.OwnerData 'Saved Games')
        Assert-That (Test-Path -LiteralPath (Join-Path $lab.Fixtures 'Manual_1.zks') -PathType Leaf) 'the redirected folder does not show the owner''s save (test setup)'
        Assert-Throws { Resolve-FixtureMaster $lab 'Manual_1.zks' } 'link or junction' 'a fixtures folder redirected to the owner''s saves'
        Assert-That ((Get-Content -LiteralPath $campaign -Raw).Trim() -eq 'owner save') 'the owner''s save changed'
        Assert-That (@(Get-ChildItem -LiteralPath $saves -File).Count -eq 1) 'a refused master was staged'
    }

    Test-Case 'whole-mod activation preserves definitions, other spells and matching filtered rows' {
        param($lab)
        # Native measurements 20261221T001157Z and 20261221T001313Z. Equal sequences of other spells share a token.
        foreach ($stack in 'solo','cotw') {
            $provider = $stack -eq 'cotw'
            $json = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "fixtures/s14/lifecycle.$stack.json")
            # Extend the older lifecycle fixture with expected F4 ownership. The original had no selection hooks.
            $sample = $json | ConvertFrom-Json
            $sample.stages[0].record | Add-Member -NotePropertyMembers @{selectionHooks=3 * [int]$provider;selectionAfter=0}
            $json = $sample | ConvertTo-Json -Depth 30
            $good = @(Get-FlyLifecycleProblems ($json | ConvertFrom-Json) $provider $true)
            Assert-That ($good.Count -eq 0) "$stack activation failed: $good"
            foreach ($edit in @(
                { param($o) $o.stages[0].record.selectionAfter = 1 },
                { param($o) $o.inactiveAtMenu.admitted = $true },
                { param($o) $o.stages[0].record.off1.rows[0].filtered = 1 },
                { param($o) $o.stages[0].record.off2.rows[0].raw = 1 },
                { param($o) $o.stages[0].record.on2.rows[0].raw = 2 },
                { param($o) $o.stages[0].record.off1.rows[0].others = 'lost' },
                { param($o) $o.stages[0].record.on1.saved = $false },
                { param($o) $o.stages[0].record.unloaded.definitions = $false },
                { param($o) $o.stages[0].record.unloaded.rows[0].raw = 1 },
                { param($o) $o.stages[0].record.WizardClass.flyChoices = @('extra') },
                { param($o) $o.stages[0].record.SorcererClass.selected = !$provider }
            )) {
                $bad = $json | ConvertFrom-Json
                & $edit $bad
                Assert-That (@(Get-FlyLifecycleProblems $bad $provider $true).Count -gt 0) "$stack accepted $edit"
            }
        }
    }

    Test-Case 'landing replay distinguishes a real refused click, a drag-off and an affordable hold on each source' {
        param($lab)
        # Reduced native measurements, 20261221T002245Z and 20261221T002457Z.
        foreach ($stack in 'solo','cotw') {
            $provider = $stack -eq 'cotw'
            $json = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "fixtures/landing.$stack.json")
            $good = @(Get-FlyLandingProblems ($json | ConvertFrom-Json) $provider)
            Assert-That ($good.Count -eq 0) "$stack landing failed: $good"
            foreach ($source in 'spell','wings') {
                foreach ($edit in @(
                    { param($c) $c."$source-click".handled = 0 },
                    { param($c) $c."$source-click".supersessions = 1 },
                    { param($c) $c."$source-click".click = 'Other|Land|cannot land: not enough movement' },
                    { param($c) $c."$source-cancel".heightAtArrival = 8.0 },
                    { param($c) $c."$source-cancel".heightAfter = 0 },
                    { param($c) $c."$source-cancel".settlements = 2 },
                    { param($c) $c."$source-plain".spentMetres = 0 },
                    { param($c) $c."$source-hold".available = 0 },
                    { param($c) $c."$source-hold".heightAfter = 8.5 }
                )) {
                    $bad = $json | ConvertFrom-Json
                    & $edit $bad
                    Assert-That (@(Get-FlyLandingProblems $bad $provider).Count -gt 0) "$stack $source accepted $edit"
                }
            }
        }
    }

function New-OppositeEdits([bool] $Pad) {
    $length = if ($Pad) { 0 } else { 3 }
    $inputName = if ($Pad) { 'D-pad' } else { 'Ctrl' }
    foreach ($i in 0,1) {
        [pscustomobject]@{ input=$inputName; owner='RiseOrDescent'; turn=($i+1); from=@(2,4)[$i]; outTarget=@(4,2)[$i]
            frame=10; revisedFrame=12; readTime=.21; shown=3; held=@(3.1,2.9)[$i]; confirmed=@(3.1,2.9)[$i]
            first=($length+1+$i); approved=($length+1.1*($i+1)); paid=($length+1.1*($i+1)); route=$length; walk=$length
            request=[pscustomobject]@{delay=1};confirm=[pscustomobject]@{delay=1}; allowed=$true; revised=$true; sameFlight=$true
            sameTurn=$true; landed=$true; pilot=$false; destination=$Pad; partial=@(2.2,1.1)[$i]; heldDebit=0
            earlySettlements=0;handoffCount=1;settlements=2;orders=2;rolls=0;height=@(2,4)[$i];target=@(2,4)[$i];miss=0 }
    }
}

Test-Case 'Sprint 15 checks panel and destination controller motion, layer release and stick preview counts' {
    param($lab)
    function Pad-Samples($mid,$end) {
        @([pscustomobject]@{ frame=1; height=$mid; owner=$mid; entity=$mid; view=$mid; drift=0 },
          [pscustomobject]@{ frame=2; height=$end; owner=$end; entity=$end; view=$end; drift=0 })
    }
    $record = [pscustomobject]@{tier='injected-rewired-action-read'; hook=$null; bytes=123}
    foreach ($mode in 'off','on') {
        $enabled = $mode -eq 'on'
        $target = if ($enabled) { 2.47 } else { 2.37 }
        Add-Member -InputObject $record -NotePropertyName $mode -NotePropertyValue ([pscustomobject]@{
            destination=$enabled; open=$true; closed=$true; legs=0; orders=[int]$enabled; requests=0; verticalMoves=0
            planned=.5; risen=.5; initial=1.37; before=1.37; target=$target; arrived=$target; final=0
            rise=(Pad-Samples .25 .5); climb=(Pad-Samples 2 $target); landing=(Pad-Samples 1 0)
            sweep=0; stationary=1; reads=12; preview=$true; distance=3.5; allOrders=2; allRequests=2; miss=.1; travel=3.4; continuous=0; height=$target
        })
    }
        foreach ($name in 'upLand','downLand') {
            $at = if ($name -ceq 'upLand') { 3 } else { 2 }
            Add-Member -InputObject $record.on -NotePropertyName $name -NotePropertyValue ([pscustomobject]@{
                open=$true; launch=$true; command=$true; released=$true; from=2.5
                shown=[pscustomobject]@{frame=7; height=$at}; press=[pscustomobject]@{frame=8; height=$at; game=1}
                end=[pscustomobject]@{height=0; game=2}; path=(Pad-Samples 1 0)
            })
        }
    Add-Member -InputObject $record.on -NotePropertyName delayInstalled -NotePropertyValue $true
    Add-Member -InputObject $record.on -NotePropertyName cancel -NotePropertyValue ([pscustomobject]@{ padConfirms=1; orders=1; oldMiss=.2; inCombatAtEnd=$false
        charge=[pscustomobject]@{frames=140;readErrors=0;combatFrames=0;turnFrames=0;settlements=0;lastSettlement=$null;flightDebitSeconds=0;gameDebitSeconds=0}
        tickTrace=@('1|120|f1|-|-|tick-end cmd=UnitMoveTo#70 at=2.0000,1.0000 review=0 pending=0') })
    Add-Member -InputObject $record.on -NotePropertyName redirects -NotePropertyValue @(0..2 | ForEach-Object {
        [pscustomobject]@{action=@('reverse','column','stop')[$_];oldActive=$true;displayed=$true;finished=$true;seconds=@(.17,0,.17)[$_]
            firstGreen=[pscustomobject]@{seconds=@(.17,0,.17)[$_];shown=$true;oldActive=$true;moving=$true;oldMiss=4.5;advance=.4;requests=@(1,0,1)[$_];command=77;ownerId=5;selected=1;selectedId='f1'};observedAt=.25;oldCommand=77
            timing=[pscustomobject]@{seconds=.25;shown=$true;moving=$true;oldMiss=4.3;advance=.8;command=77;ownerId=5;selected=1;selectedId='f1'}
            press=[pscustomobject]@{seconds=.27;frame=90;shown=$true;moving=$true;oldMiss=4.2;advance=.85;command=77;ownerId=5;selected=1;selectedId='f1'}
            flyerId='f1';pressReadFrame=90;columnStepVector=@(0,-.1524);columnOffsetVector=@(0,-.1524)
            padConfirm=('90|f1|f1|77|5|1|' + @('2.470','3.470','2.470')[$_] + '|0.000|1|1');padConfirms=1;restFromStop=@(-1,-1,.05)[$_];oldEndMiss=@(4,4,3)[$_]
            charge=[pscustomobject]@{frames=150;readErrors=0;combatFrames=0;turnFrames=0;settlements=0;lastSettlement=$null;flightDebitSeconds=0;gameDebitSeconds=0}
            inCombatAtPress=$false;inCombatAtEnd=$false;finalAt=@(1.5,2.5);tickTrace=@('1|95|f1|-|-|tick-end cmd=UnitMoveTo#80 at=1.4800,2.4900 review=0 pending=0','2|96|f1|-|-|tick-end cmd=UnitMoveTo#80 at=1.5000,2.5000 review=0 pending=0')
            sweep=0;requests=@(1,0,1)[$_];advance=.75;oldMiss=4;owner='PendingLeg';movement=2;orders=@(2,2,1)[$_]
            target=@(2.47,3.47,2.47)[$_];height=@(2.47,3.47,2.47)[$_];column=@(0,.1524,0)[$_];columnStep=.1524;markDrift=0;miss=@(.1,.75,4)[$_]
            reply=[pscustomobject]@{delay=1;advance=.05;decidedHeld=$true}} })
    Add-Member -InputObject $record -NotePropertyName combat -NotePropertyValue @(0,1 | ForEach-Object {
        $at = @(2.5,1.5)[$_]
        [pscustomobject]@{turn=($_+2);launch=$true;key=$true;allowed=$true;next=$true;sameTurn=$true;released=$true
            paused=[bool]$_;pending=[bool]$_;pausedAtShown=[bool]$_;pausedAtPress=[bool]$_;owner='RiseOrDescent';originRadius=20;offset=0;column=0;movement=0
            start=.5;shown=1;press=@(1.05,1)[$_];top=2;target=2;drift=0;debit=0;spent=3;orders=1;settlements=2;rolls=0;path=(Pad-Samples 1.5 2)
            direction=@('up','down')[$_];shownLand=[pscustomobject]@{frame=10;height=$at};pressLand=[pscustomobject]@{frame=11;height=$at;game=10}
            preLandPaid=@(1,.5)[$_];totalPaid=@(3.5,2)[$_];landSettlements=2;end=[pscustomobject]@{height=0;game=11;frame=12};landing=(Pad-Samples 1 0)}
    })
    Add-Member -InputObject $record -NotePropertyName opposite -NotePropertyValue @(New-OppositeEdits $true)
    $valid = @(Get-DirectMovementProblems 's15-pad-open' $record)
    Assert-That ($valid.Count -eq 0) "synthetic controller control failed $valid"
    foreach ($change in @({ $bad.off.closed=$false }, { $bad.off.landing[0].height=0 }, { $bad.on.rise[0].entity=0 },
        { $bad.opposite[0].heldDebit=.01 }, { $bad.opposite[1].confirmed=2.8 }, { $bad.opposite[0].rolls=1 },
        { $bad.opposite[0].approved=1 }, { $bad.opposite[1].partial=0 }, { $bad.opposite[1].sameFlight=$false },
        { $bad.on.redirects[0].requests=0 }, { $bad.on.redirects[0].reply.delay=0 }, { $bad.on.redirects[1].columnOffsetVector=@(0,-.6) },
        { $bad.on.redirects[1].oldActive=$false }, { $bad.on.redirects[2].orders=2 }, { $bad.on.redirects[0].markDrift=.6 },
        { $bad.on.redirects[0].seconds=.1; $bad.on.redirects[0].firstGreen.seconds=.1 }, { $bad.on.redirects[2].seconds=0; $bad.on.redirects[2].firstGreen.seconds=0 },
        { $bad.on.redirects[1].seconds=.4; $bad.on.redirects[1].firstGreen.seconds=.4 }, { $bad.on.redirects[1].columnOffsetVector=@(0,-.2) },
        { $bad.on.redirects[1].columnStepVector=$null }, { $bad.on.redirects[1].columnStepVector=@(0,-.04) }, { $bad.on.redirects[0].firstGreen.moving=$false },
        { $bad.on.redirects[1].columnOffsetVector=@(.05,-.1) }, { $bad.on.redirects[1].columnOffsetVector=@(0,.05) },
        { $bad.on.redirects[0].observedAt=.32; $bad.on.redirects[0].timing.seconds=.32 }, { $bad.on.redirects[2].press.ownerId=6 },
        { $bad.on.redirects[0].firstGreen.ownerId=0; $bad.on.redirects[0].timing.ownerId=0; $bad.on.redirects[0].press.ownerId=0 },
        { $bad.on.redirects[0].timing.selectedId='f2' }, { $bad.on.redirects[2].pressReadFrame=89 }, { $bad.on.redirects[0].pressReadFrame=-1 },
        { $bad.on.redirects[0].padConfirm=$null }, { $bad.on.redirects[1].padConfirms=2 }, { $bad.on.redirects[0].padConfirm='90|f1|f1|78|5|1|2.470|4.000|1|1' },
        { $bad.on.redirects[1].padConfirm='90|f1|f1|77|5|1|2.470|4.000|1|1' }, { $bad.on.redirects[0].inCombatAtEnd=$true }, { $bad.on.redirects[2].finalAt=@(1.6,2.5) },
        { $bad.on.redirects[0].tickTrace=@() }, { $bad.on.redirects[2].padConfirm='90|f1|f1|77|5|1|2.570|0.000|1|1' },
        { $bad.on.redirects[0].padConfirm='90|f1|f1|77|5|1|2.470|4.000|1|1' }, { $bad.on.redirects[2].tickTrace[0]='1|95|f1|1.00000|4.00000|tick-end cmd=UnitMoveTo#80 at=1.4800,2.4900 review=0 pending=0' },
        { $bad.on.cancel.padConfirms=2 }, { $bad.on.cancel.orders=2 },
        { $bad.on.redirects[0].charge=$null }, { $bad.on.redirects[1].charge.settlements=1 }, { $bad.on.redirects[2].charge.turnFrames=3 },
        { $bad.on.redirects[0].charge.combatFrames=1 }, { $bad.on.redirects[2].charge.frames=5 }, { $bad.on.PSObject.Properties.Remove('cancel') },
        { $bad.on.cancel.charge=$null }, { $bad.on.cancel.charge.settlements=1 }, { $bad.on.cancel.charge.turnFrames=2 },
        { $bad.on.redirects[0].charge.flightDebitSeconds=.5 }, { $bad.on.redirects[2].charge.gameDebitSeconds=.3 }, { $bad.on.redirects[1].charge.readErrors=1 },
        { $bad.on.cancel.charge.flightDebitSeconds=.2 }, { $bad.on.cancel.charge.gameDebitSeconds=.1 }, { $bad.on.redirects[0].charge.PSObject.Properties.Remove('gameDebitSeconds') }, { $bad.on.cancel.inCombatAtEnd=$true }, { $bad.on.cancel.tickTrace=@() },
        { $bad.on.cancel.tickTrace=@('1|95|f1|0.50000|5.00000|tick-end cmd=UnitMoveTo#80 at=1.4800,2.4900 review=0 pending=0') },
        { $bad.on.redirects[2].padConfirm='90|f1|f1|77|6|1|2.470|4.000|1|1' }, { $bad.on.redirects[0].padConfirm='90|f1|f1|77|5|0|2.470|4.000|1|1' },
        { $bad.on.redirects[0].padConfirm='90|f1|f1+f2|77|5|1|2.470|4.000|1|1' }, { $bad.on.redirects[2].padConfirm='88|f1|f1|77|5|1|2.470|4.000|1|1' },
        { $bad.on.redirects[0].padConfirm='90|f1|f1|77|5|1|2.470|4.000|1|0' }, { $bad.on.redirects[0].reply.decidedHeld=$false },
        { $bad.on.redirects[2].restFromStop=.6 }, { $bad.on.redirects[2].oldEndMiss=.5 }, { $bad.on.redirects[2].restFromStop=-1 },
        { $bad.on.redirects[2].firstGreen.oldMiss=.3 }, { $bad.on.redirects[0].firstGreen.oldActive=$false }, { $bad.on.redirects[1].firstGreen=$null },
        { $bad.on.redirects[0].observedAt=1.2; $bad.on.redirects[0].timing.seconds=1.2 }, { $bad.on.redirects[0].timing.advance=.4 }, { $bad.on.redirects[0].firstGreen.seconds=.25 },
        { $bad.on.redirects[0].timing.shown=$false }, { $bad.on.redirects[2].press.moving=$false }, { $bad.on.redirects[0].press.command=78 },
        { $bad.on.redirects[1].timing.oldMiss=.4 }, { $bad.on.redirects[0].press=$null }, { $bad.on.redirects[2].timing.selected=2 },
        { $bad.combat[0].originRadius=0 }, { $bad.combat[1].debit=.2 }, { $bad.combat[1].pending=$false },
        { $bad.combat[1].pausedAtPress=$false }, { $bad.combat[1].pausedAtShown=$null }, { $bad.combat[0].pausedAtShown=$true },
        { $bad.combat[0].landSettlements=1 }, { $bad.combat[0].preLandPaid=0 }, { $bad.combat[1].totalPaid=3 },
            { $bad.on.upLand.press.height=3.1 }, { $bad.on.downLand.released=$false }, { $bad.on.upLand.shown.frame=8 },
        { $bad.on.target=2.37 }, { $bad.on.verticalMoves=1 }, { $bad.on.sweep=1 }, { $bad.on.stationary=2 }, { $bad.on.travel=0 },
        { $bad.on.allOrders=3 }, { $bad.on.continuous=1 }, { $bad.on.height=2 }, { $bad.tier='physical' })) {
        $bad = $record | ConvertTo-Json -Depth 8 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-DirectMovementProblems 's15-pad-open' $bad).Count -gt 0) "controller accepted $change"
    }
}

Test-Case 'Sprint 15 distinguishes Glitterdust inclusion from a successful save and requires baseline effects' {
    param($lab)
    $record = [pscustomobject]@{ name='Glitterdust'; guid='ce7dad2b25acf85429b6c9550787b2d9'; radius=3.048; subject='a'; control='b'; samples=@() }
    foreach ($k in 0..4) {
        $take = [pscustomobject]@{ case=@('floor','low','high','overhead','raised')[$k]; result='Success'; height=@(0,2,2.5,3.5,3.5)[$k]
            selections=1; anchorUnit=$false; appliedFrame=6; resolvedFrame=5; contextTarget=@(1,0,2)
            requested=@(1,0,2); chosen=@(1,0,2); resolved=@(1,0,2); attempted=@('a'); applied=@('a'); buffs=@('dust')
            saves=@([pscustomobject]@{ who='a'; passed=$true }); units=@() }
        foreach ($id in 'a','b') {
            $take.units += [pscustomobject]@{ id=$id; feet=@(3,0,2); eye=@(3,1,2); afterFeet=@(3,0,2); corpulence=.5
                space=2; mechanics=2; preview=$true; los=$true; beforeBlind=$false; afterBlind=$false; effects=@('dust') }
        }
        $record.samples += $take
    }
    $valid = @(Get-DirectMovementProblems 's15-dust-open' $record)
    Assert-That ($valid.Count -eq 0) "successful save was misclassified $valid"
    foreach ($change in @({ $bad.samples[0].units[0].effects=@() }, { $bad.samples[2].resolved=$null }, { $bad.samples[4].selections=0 },
        { $bad.samples[1].saves=$null }, { $bad.samples[4].units[0].preview=$null }, { $bad.samples[3].height=0 })) {
        $bad = $record | ConvertTo-Json -Depth 10 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-DirectMovementProblems 's15-dust-open' $bad).Count -gt 0) "accepted $change"
    }
}

Test-Case 'Sprint 26 Glitterdust spread requires the selection applied, dust and blindness by save, and the shape for judged bodies' {
    param($lab)
    # The s26-1 geometry: A the flyer at 0, 2, 2.5, 3.5 and 3.5 m; B grounded; centres beside A, under A, and at A's feet (raised).
    function Body($id, $x, $y, $airborne, $preview, $effects) {
        [pscustomobject]@{ id=$id; feet=@($x, $y, 0.0); eye=@($x, ($y + 1.0), 0.0); corpulence=0.5; airborne=$airborne; preview=$preview; effects=$effects; afterBlind=($effects -contains 'GlitterdustBlindnessBuff') }
    }
    function Take($case, $centre, $a, $b, $attempted, $saves) {
        $buffs = @()
        foreach ($u in @($a, $b)) { foreach ($n in $u.effects) { $buffs += [pscustomobject]@{ who=$u.id; name=$n; applied=$true } } }
        [pscustomobject]@{ case=$case; result='Success'; shapeAgrees=$true; resolved=$centre; attempted=$attempted; applied=$attempted; saves=$saves; buffs=$buffs; units=@($a, $b) }
    }
    $dust = @('GlitterdustBuff'); $blind = @('GlitterdustBuff','GlitterdustBlindnessBuff')
    $pass = { param($who) [pscustomobject]@{ who=$who; passed=$true } }
    $record = [pscustomobject]@{ subject='A'; control='B'; samples=@(
        (Take 'floor' @(0.0, 0.0, 0.0) (Body 'A' 2.0 0.0 $false $true $dust) (Body 'B' -0.5 0.0 $false $true $dust) @('A','B') @((& $pass 'A'), (& $pass 'B'))),
        (Take 'low' @(0.0, 0.0, 0.0) (Body 'A' 2.0 2.0 $true $true $dust) (Body 'B' -0.5 0.0 $false $true $blind) @('A','B') @((& $pass 'A'), [pscustomobject]@{ who='B'; passed=$false })),
        (Take 'high' @(0.0, 0.0, 0.0) (Body 'A' 2.0 2.5 $true $true $dust) (Body 'B' -0.5 0.0 $false $true $dust) @('A','B') @((& $pass 'A'), (& $pass 'B'))),
        (Take 'overhead' @(0.0, 0.0, 0.0) (Body 'A' 0.0 3.5 $true $false @()) (Body 'B' 1.5 0.0 $false $true $dust) @('B') @((& $pass 'B'))),
        (Take 'raised' @(0.0, 3.5, 0.0) (Body 'A' 0.0 3.5 $true $true $dust) (Body 'B' 1.5 0.0 $false $true $dust) @('A','B') @((& $pass 'A'), (& $pass 'B')))) }
    $valid = @(Get-SpreadProblems $record)
    Assert-That ($valid.Count -eq 0) "synthetic spread control failed $valid"
    Assert-That (@(Get-SpreadProblems $null).Count -gt 0) 'accepted a missing stage'
    foreach ($change in @({ $bad.samples[3].attempted=@('A','B'); $bad.samples[3].applied=@('A','B'); $bad.samples[3].units[0].preview=$true; $bad.samples[3].units[0].effects=@('GlitterdustBuff') },
        { $bad.samples[3].units[0].preview=$true }, { $bad.samples[0].applied=@('A') }, { $bad.samples[0].units[0].effects=@() },
        { $bad.samples[1].units[1].effects=@('GlitterdustBuff') }, { $bad.samples[0].units[1].effects=@('GlitterdustBuff','GlitterdustBlindnessBuff') },
        { $bad.samples[2].units=@($bad.samples[2].units[1], $bad.samples[2].units[0]) }, { $bad.samples[2].units=@() }, { $bad.samples[0].shapeAgrees=$false },
        { $bad.samples[4].units[1].feet=@(1.5, -1.0, 0.0); $bad.samples[4].units[1].eye=@(1.5, -0.6, 0.0) }, { $bad.samples=@($bad.samples[0..3]) },
        { $bad.samples[4].resolved=@(0.0, 0.0, 0.0) }, { $bad.samples[0].resolved=@(1.0, 0.0, 0.0) }, { $bad.samples[2].units[0].feet=@(2.0, 2.0, 0.0); $bad.samples[2].units[0].eye=@(2.0, 3.0, 0.0) },
        { $bad.samples[3].saves=@((& $pass 'B'), (& $pass 'A')) }, { $bad.samples[3].units[0].afterBlind=$true },
        { $bad.samples[3].buffs=@($bad.samples[3].buffs) + @([pscustomobject]@{ who='A'; name='GlitterdustBuff'; applied=$true }) },
        { $bad.samples[0].buffs=@($bad.samples[0].buffs) + @([pscustomobject]@{ who='A'; name='GlitterdustBlindnessBuff'; applied=$true }) })) {
        $bad = $record | ConvertTo-Json -Depth 8 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-SpreadProblems $bad).Count -gt 0) "accepted $change"
    }
}

Test-Case 'Sprint 28 pilot stage requires the creature''s own source, both participants, each phase''s measured state and one in-turn pilot step' {
    function Snap($active) {
        [pscustomobject]@{ enemyId='E'; aId='A'; bId='B'; enemyBrain=$true; flightActive=$active; aAirborne=$false; bAirborne=$false; enemyAirborne=$active; speedMps=3.048
            enemyCarrier=$(if ($active) { 5.0 } else { 0.0 }); aCarrier=0.0; bCarrier=0.0
            enemyFeet=$(if ($active) { @(0.0, 5.5, 8.4) } else { @(0.0, 0.5, 2.0) }); aFeet=@(0.0, 0.8, 0.0); bFeet=@(-1.5, 0.8, 0.0) }
    }
    function Rule($y) { [pscustomobject]@{ initiatorId='E'; targetId='A'; complete=$true; hit=$true; sightClear=$true; mechanicsDistance=1.9; reachRadius=2.0096; initiatorY=$y; targetY=0.85 } }
    function Row($active, $step, $endHeight, $endCarrier, $moved, $endFeet, $rules) {
        $row = [pscustomobject]@{ unit='Soul Eater'; flyerHeight=$null; allyHeight=$null; enemyHeight=$(if ($active) { 5.0 } else { $null }); enemyHeightEnd=$endHeight; enemyCarrierEnd=$endCarrier
            snapshot=(Snap $active); endedByItself=$true; commands=@(if ($rules.Count) { 'UnitAttack->A' }); attackRolls=@(if ($rules.Count) { 'Soul Eater->A (hit)' }); moved=$moved; endFeet=$endFeet
            attackRules=$rules; standardActionEnd=($rules.Count -eq 0); moveCooldownEnd=$(if ($null -ne $step) { 2.8 } else { 0.0 }) }
        if ($active) { foreach ($k in @('Start', 'End')) { $row | Add-Member "boundToken$k" 12345; $row | Add-Member "boundActive$k" $true } }
        if ($null -ne $step) { $row | Add-Member statusAtPilot 'Acting'; $row | Add-Member pilot $step }
        @([pscustomobject]@{ turnOrder=@('B', 'E'); enemies=@('E') }, $row)
    }
    function Step($b, $a, $mb, $ma) { [pscustomobject]@{ order='TrySetAltitude'; accepted=$true; altitudeBefore=$b; altitudeAfter=$a; movementBefore=$mb; movementAfter=$ma } }
    $step = [pscustomobject]@{ plan='ChangeHeightAndAttack A'; action='ChangeHeightAndAttack'; target='A'; executed='ordered'; eligibility='eligible'; altitudeBefore=5.0; altitudeOrdered=3.0
        playerKey=[pscustomobject]@{ key='descend'; accepted=$false; refusal='only controllable party members can fly in this build'; altitudeAfter=5.0; movementBefore=3.0; movementAfter=3.0 }
        snapshot=[pscustomobject]@{ standardAction=$true; moveMetres=9.1 }; steps=@((Step 5.0 4.0 3.0 2.671916), (Step 4.0 3.0 2.671916 2.343832)) }
    $record = [pscustomobject]@{ creatureId='E'; creatureGuid='2fa5425c75b55b5488bfc99d81538cca'; flyerId='A'; allyId='B'; takeoff=$null; creatureHeight=5.0; creatureHeldAtEnd=$false; flightRestored=$true
        creatureSource=[pscustomobject]@{ boundToken=12345; grantedAbility='b00344e4b4134bb42a374ad8971392fd'; bound='BuffWingsDraconicRed'; ownedByCreature=$true; active=$true; sourced=$true; allowUnsourcedFlight=$false }
        creature=[pscustomobject]@{ blueprint='CR7_SoulEaterStandart'; brain=$true; inParty=$false; hostile=$true; pilotOption=$false; heldByFlight=$true; carrier=5.0 }
        control=(Row $true $null 5.0 5.0 0.0 @(0.0, 5.5, 8.4) @()); piloted=(Row $true $step 3.0 3.0 6.4 @(0.0, 3.8, 2.0) @(Rule 3.85)); absent=(Row $false $null $null 0.0 0.0 @(0.0, 0.5, 2.0) @((Rule 0.5), (Rule 0.5))) }
    $valid = @(Get-PilotProblems $record)
    Assert-That ($valid.Count -eq 0) "synthetic pilot control failed $valid"
    Assert-That (@(Get-PilotProblems $null).Count -gt 0) 'accepted a missing stage'
    foreach ($change in @({ $bad.allyId='A' }, { $bad.creatureId='A' }, { $bad.takeoff='refused' }, { $bad.PSObject.Properties.Remove('takeoff') }, { $bad.creatureHeight=6.0 },
        { $bad.creatureSource.ownedByCreature=$false }, { $bad.creatureSource.allowUnsourcedFlight=$true }, { $bad.creatureSource.bound='Other' }, { $bad.creatureSource.grantedAbility='x' },
        { $bad.creature.inParty=$true }, { $bad.creature.hostile=$false }, { $bad.creature.blueprint='Other' }, { $bad.creature.pilotOption=$true }, { $bad.creature.carrier=0.0 },
        { $bad.creatureHeldAtEnd=$true }, { $bad.flightRestored=$false }, { $bad.control=@($bad.control[0]) },
        { $bad.piloted[1].snapshot.enemyId='X' }, { $bad.control[1].snapshot.bId='A' }, { $bad.absent[1].snapshot.flightActive=$true }, { $bad.absent[1].snapshot.enemyBrain=$false },
        { $bad.control[1].enemyHeight=4.0 }, { $bad.control[1].snapshot.enemyCarrier=0.0 }, { $bad.absent[1].enemyHeight=5.0 }, { $bad.absent[1].snapshot.enemyCarrier=5.0 },
        { $bad.control[1].flyerHeight=2.0 }, { $bad.piloted[1].snapshot.bAirborne=$true }, { $bad.piloted[1].snapshot.aCarrier=2.0 }, { $bad.control[1].PSObject.Properties.Remove('allyHeight') },
        { $bad.piloted[1].PSObject.Properties.Remove('enemyHeightEnd') }, { $bad.piloted[1].moved=1.0 }, { $bad.absent[1].endFeet=@() }, { $bad.control[1].attackRolls=$null },
        { $bad.control[1].enemyHeightEnd=3.0 }, { $bad.control[1].enemyCarrierEnd=3.0 }, { $bad.absent[1].enemyCarrierEnd=3.0 }, { $bad.piloted[1].enemyCarrierEnd=5.0 },
        { $bad.control[1].endedByItself=$false }, { $bad.absent[1] | Add-Member harnessEnded $true },
        { $bad.control[1] | Add-Member pilot $bad.piloted[1].pilot }, { $bad.piloted[1].PSObject.Properties.Remove('pilot') }, { $bad.piloted[1].statusAtPilot='Scrolling' },
        { $bad.piloted[1].pilot.eligibility='not hostile' }, { $bad.piloted[1].pilot.executed='refused' }, { $bad.piloted[1].pilot.snapshot.standardAction=$false },
        { $bad.piloted[1].pilot.altitudeOrdered=0.2 }, { $bad.piloted[1].enemyHeightEnd=5.0 }, { $bad.piloted[1].pilot.steps=@($bad.piloted[1].pilot.steps[0]) },
        { $bad.piloted[1].pilot.steps[1].accepted=$false }, { $bad.piloted[1].pilot.steps[1].movementAfter=2.67 }, { $bad.piloted[1].pilot.steps[0].altitudeAfter=5.5 },
        { $bad.piloted[1].pilot.PSObject.Properties.Remove('playerKey') }, { $bad.piloted[1].pilot.playerKey.accepted=$true }, { $bad.piloted[1].pilot.playerKey.refusal='other' },
        { $bad.piloted[1].pilot.playerKey.altitudeAfter=4.0 }, { $bad.piloted[1].pilot.playerKey.movementAfter=2.0 }, { $bad.piloted[1].pilot.steps[1].order='descend' },
        { $bad.creatureGuid='6a878d7e0440316468ff56bf65bc5ee5' }, { $bad.creatureSource.boundToken=$null }, { $bad.control[1].boundTokenEnd=999 }, { $bad.piloted[1].boundTokenStart=999 },
        { $bad.piloted[1].boundActiveEnd=$false }, { $bad.piloted[1].snapshot.aFeet=@(0.0, 0.8, 1.0) }, { $bad.control[1].snapshot.enemyFeet=@(0.0, 5.5, 9.4) },
        { $bad.piloted[1].attackRules=@() }, { $bad.piloted[1].PSObject.Properties.Remove('attackRules') }, { $bad.piloted[1].attackRules[0].targetId='B' },
        { $bad.piloted[1].attackRules[0].sightClear=$false }, { $bad.piloted[1].attackRules[0].mechanicsDistance=2.5 }, { $bad.piloted[1].attackRules[0].complete=$false },
        { $bad.piloted[1].attackRules[0].initiatorY=5.85 }, { $bad.control[1].attackRules=@([pscustomobject]@{ initiatorId='E'; targetId='A'; complete=$true; reachRadius=2.0096; initiatorY=5.85; targetY=0.85 }) },
        { $bad.piloted[1].pilot.target='X' }, { $bad.piloted[1].pilot.action='Attack' }, { $bad.piloted[1].pilot.steps[1]=$bad.piloted[1].pilot.steps[0] },
        { $bad.piloted[1].pilot.steps[1].movementAfter=2.2 }, { $bad.piloted[1].pilot.steps[0].movementBefore=2.9 }, { $bad.piloted[1].standardActionEnd=$true }, { $bad.piloted[1].moveCooldownEnd=3.5 },
        { $bad.piloted[1].attackRules=@($bad.piloted[1].attackRules[0], $bad.piloted[1].attackRules[0]) })) {
        $bad = $record | ConvertTo-Json -Depth 8 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-PilotProblems $bad).Count -gt 0) "accepted $change"
    }
}

Test-Case 'FINAL practice and interruption cells are each required, and the practice end is judged before cleanup' {
    # FINAL R1-F11: a calm end certified while Flight work remained, a wrong setup charge, or a duplicated ready in place of the clear fails.
    $state = [pscustomobject]@{ sameArea=$true; moving=$false; airborne=$false; altitude=$null; flightOrders=0; aim=$false; commitPending=$false; descentPending=$false
        releasePending=0; wingsPending=$false; gamepadMode=$false; inCombat=$true; t=400.0; draws=13000; casts=0 }
    $practice = [pscustomobject]@{ hardwareAssessed=$false; setupBalance=[pscustomobject]@{ before=12.192; after=11.192; charged=1.0 }; timerEnd=$state; end=$state }
    Assert-That (@(Get-PracticeProblems $practice).Count -eq 0) "a calm practice failed: $(Get-PracticeProblems $practice)"
    Assert-That (@(Get-PracticeProblems $null).Count -gt 0) 'accepted a missing practice stage'
    foreach ($change in @({ $bad.end.flightOrders=1 }, { $bad.end.aim=$true }, { $bad.end.descentPending=$true }, { $bad.end.commitPending=$true }, { $bad.end.moving=$true },
        { $bad.end.releasePending=1 }, { $bad.end.wingsPending=$true }, { $bad.end.gamepadMode=$true }, { $bad.end.sameArea=$false }, { $bad.end.draws=0 },
        { $bad.end.PSObject.Properties.Remove('flightOrders') }, { $bad.PSObject.Properties.Remove('end') }, { $bad.PSObject.Properties.Remove('timerEnd') },
        { $bad.setupBalance.charged=0.5 }, { $bad.setupBalance.charged=1.5 }, { $bad.PSObject.Properties.Remove('setupBalance') }, { $bad.hardwareAssessed=$true })) {
        $bad = $practice | ConvertTo-Json -Depth 6 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-PracticeProblems $bad).Count -gt 0) "accepted $change"
    }
    $clean = [pscustomobject]@{ clean = $true }
    $ok = [pscustomobject]@{ terminated = $false; exit_code = 0; contention = $null }
    $alone = [pscustomobject]@{ requestedMods = @(); loadedMods = @('KingmakerFlight', 'KingmakerFlightHarness'); stagedModsMatch = @(); stackMatchesReceipt = $true }
    $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
        savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
    function New-Final([string] $scenario, [string] $drop, [string] $extra, $stage) {
        $c = @($script:RequiredChecks[$scenario].Keys | Where-Object { $_ -cne $drop } | ForEach-Object { [pscustomobject]@{ name = "$_ (detail)"; passed = $true } })
        if ($extra) { $c += [pscustomobject]@{ name = "$extra (detail)"; passed = $true } }
        $stages = @(); if ($stage) { $stages = @([pscustomobject]@{ label = 'practice19'; record = $stage }) }
        [pscustomobject]@{ status = 'passed'; checks = $c; stages = $stages; teardown = [pscustomobject]@{ grounded = $true }; isolation = $isolation; modStack = $alone }
    }
    $full = Get-RunVerdict 's19-practice-open' (New-Final 's19-practice-open' '' '' $practice) $ok $clean -StagedMods @()
    Assert-That $full.passed "the complete practice run failed: $($full.problems -join '; ')"
    $twoReady = Get-RunVerdict 's19-practice-open' (New-Final 's19-practice-open' 'practice combat: clear' 'practice combat: ready' $practice) $ok $clean -StagedMods @()
    Assert-That ($twoReady.problems -contains 'required check missing: practice combat: clear') 'a duplicated practice ready stood in for the missing clear'
    $editing = $practice | ConvertTo-Json -Depth 6 | ConvertFrom-Json
    $editing.end.aim = $true
    Assert-That (-not (Get-RunVerdict 's19-practice-open' (New-Final 's19-practice-open' '' '' $editing) $ok $clean -StagedMods @()).passed) 'a practice ending during an aim edit passed'
    foreach ($scenario in @('final-confirm-open', 'final-lock-open')) {
        $whole = Get-RunVerdict $scenario (New-Final $scenario '' '' $null) $ok $clean -StagedMods @()
        Assert-That $whole.passed "the complete $scenario run failed: $($whole.problems -join '; ')"
        foreach ($prefix in @($script:RequiredChecks[$scenario].Keys | Where-Object { $_ -like 'confirm *' -or $_ -like 'lock *' })) {
            $missing = Get-RunVerdict $scenario (New-Final $scenario $prefix '' $null) $ok $clean -StagedMods @()
            Assert-That ($missing.problems -contains "required check missing: $prefix") "$scenario passed without $prefix"
        }
    }
}

Test-Case 'Sprint 27 census explains each record by its own mechanism and stack' {
    # Codex S27 R1-F1: the published census (docs/evidence/s27/CENSUS.csv). Direct abilities are not flight evidence; the flight casts,
    # toggles and effects are kept by identity; each class's sustained-flight explanation is its own (the base game trait's conditional
    # bonuses only where the base game carries the trait; Call of the Wild's graph where only it does; the effect where there is no trait).
    $rows = @(Import-Csv -LiteralPath (Join-Path $PSScriptRoot '..\..\docs\evidence\s27\CENSUS.csv'))
    $guid = '^[0-9a-f]{32}$'
    # Codex S27 R4-F1: by identity, not by count: unique GUIDs, and the Flight-alone records are exactly the tracked S15 survey's.
    Assert-That ($rows.Count -gt 0 -and @($rows | Where-Object { $_.guid -notmatch $guid }).Count -eq 0) 'a census row without a GUID'
    Assert-That (@($rows.guid | Sort-Object -Unique).Count -eq $rows.Count) 'a duplicated census row'
    $historic = @(Import-Csv -Delimiter "`t" -LiteralPath (Join-Path $PSScriptRoot '..\..\docs\evidence\s15\AIRBORNE.tsv') | ForEach-Object { $_.Guid })
    $marked = @($rows | Where-Object { $_.historic_s15 -ceq 'yes' } | ForEach-Object { $_.guid })
    Assert-That ($null -eq (Compare-Object ($historic | Sort-Object) ($marked | Sort-Object))) 'the historic marks differ from the S15 survey'
    Assert-That ($null -eq (Compare-Object ($historic | Sort-Object) (@($rows | Where-Object { $_.fa -ceq 'yes' } | ForEach-Object { $_.guid }) | Sort-Object))) 'the Flight-alone records differ from the S15 survey'
    foreach ($r in $rows) {
        foreach ($k in @('flight_casts', 'flight_toggles', 'flight_effects')) {
            foreach ($id in @($r.$k -split ';' | Where-Object { $_ })) { Assert-That ($id -match $guid) "$($r.unit) $k is not an identity: $id" }
        }
        $trait = $r.innate_fa -ceq 'yes' -or $r.innate_cotw -ceq 'yes'
        switch ($r.classification) {
            'airborne-trait' {
                Assert-That $trait "$($r.unit) classed by a trait it lacks"
                $expected = if ($r.innate_fa -ceq 'yes') { 'the base game Airborne feature grants conditional bonuses only' } else { 'Call of the Wild' }
                Assert-That ($r.sustained_flight -clike "*$expected*") "$($r.unit) explanation not its own: $($r.sustained_flight)"
            }
            'effect-only' {
                Assert-That (-not $trait -and $r.flight_effects -and -not $r.flight_casts -and -not $r.flight_toggles) "$($r.unit) effect-only without its evidence"
                Assert-That ($r.sustained_flight -notlike '*conditional bonuses*' -and $r.sustained_flight -clike '*effect*') "$($r.unit) effect-only explained by the trait"
            }
            'conditional-magical' { Assert-That (-not $trait -and ($r.flight_casts -or $r.flight_toggles)) "$($r.unit) conditional without a cast or toggle" }
            'unknown' { Assert-That (-not $trait -and -not $r.flight_casts -and -not $r.flight_toggles -and -not $r.flight_effects) "$($r.unit) unknown despite evidence" }
            default { Assert-That $false "$($r.unit) unexpected class $($r.classification)" }
        }
    }
}

Test-Case 'Sprint 27 observation stage requires the creature, both participants and each phase''s measured state' {
    function Snap($a, $high, $active) {
        [pscustomobject]@{ enemyId='E'; aId='A'; bId='B'; enemyBrain=$true; flightActive=$active; aAirborne=$high; bAirborne=$false
            aCarrier=$(if ($high) { 5.0 } else { 0.0 }); bCarrier=0.0; enemyFeet=@(0.0, 0.0, 9.0); aFeet=@(0.0, $(if ($high) { 5.0 } else { 0.0 }), 0.0); bFeet=@(-1.5, 0.0, 0.0) }
    }
    function Row($high, $active) {
        @([pscustomobject]@{ turnOrder=@('B', 'E'); enemies=@('E') },
          [pscustomobject]@{ unit='Soul Eater'; flyerHeight=$(if ($high) { 5.0 } else { $null }); allyHeight=$null; snapshot=(Snap 'A' $high $active)
            endedByItself=$true; commands=@('UnitAttack->B'); moved=0.5; endFeet=@(0.0, 0.0, 8.5) })
    }
    $record = [pscustomobject]@{ creatureId='E'; flyerId='A'; allyId='B'; creatureHeldByFlight=$false
        creature=[pscustomobject]@{ brain=$true; airborneTrait=$true; heldByFlight=$false; weapons=@('ClawLarge1d6') }
        ground=(Row $false $true); high=(Row $true $true); absent=(Row $false $false) }
    $source = [pscustomobject]@{ grants=@([pscustomobject]@{ tag='observe27'; failed=$false }); allowUnsourcedFlight=$false; probeFailure=$null
        takeoffs=@([pscustomobject]@{ recipientId='A'; bound=$true; activeOwnedByFlyer=$true; activeIsBoundInstance=$true }); faultSamples=@(); losses=@()
        airborneSamples=[pscustomobject]@{ bound=10; lost=0; foreign=0; substituted=0; unbound=0 } }
    $valid = @(Get-ObserveProblems $record $source)
    Assert-That ($valid.Count -eq 0) "synthetic observation control failed $valid"
    Assert-That (@(Get-ObserveProblems $null $source).Count -gt 0) 'accepted a missing stage'
    Assert-That (@(Get-ObserveProblems $record $null).Count -gt 0) 'accepted a missing source record'
    foreach ($change in @({ $badSource.grants=@() }, { $badSource.grants[0].failed=$true }, { $badSource.grants[0].tag='other' }, { $badSource.allowUnsourcedFlight=$true },
        { $badSource.takeoffs[0].bound=$false }, { $badSource.takeoffs[0].recipientId='B' }, { $badSource.takeoffs=@() }, { $badSource.losses=@('lost') },
        { $badSource.airborneSamples.foreign=1 }, { $badSource.airborneSamples.bound=0 }, { $badSource.faultSamples=$null })) {
        $badSource = $source | ConvertTo-Json -Depth 8 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-ObserveProblems $record $badSource).Count -gt 0) "accepted source $change"
    }
    foreach ($change in @({ $bad.flyerId=$null }, { $bad.allyId='A' }, { $bad.creature.brain=$false }, { $bad.creature.heldByFlight=$true }, { $bad.creature.weapons=@() },
        { $bad.creatureHeldByFlight=$true }, { $bad.high=@($bad.high[0]) }, { $bad.high[1].snapshot.enemyId='X' }, { $bad.ground[1].snapshot.aId='B' },
        { $bad.absent[1].snapshot.enemyBrain=$false }, { $bad.absent[1].snapshot.flightActive=$true }, { $bad.ground[1].snapshot.flightActive=$false },
        { $bad.high[1].snapshot.aCarrier=0.0 }, { $bad.high[1].flyerHeight=$null }, { $bad.high[1].snapshot.aAirborne=$false }, { $bad.ground[1].snapshot.aCarrier=5.0 },
        { $bad.ground[1].flyerHeight=5.0 }, { $bad.absent[1].snapshot.bCarrier=2.0 }, { $bad.high[1].allyHeight=3.0 }, { $bad.high[1].snapshot.bAirborne=$true },
        { $bad.ground[1].snapshot.aCarrier=$null }, { $bad.ground[1].endFeet=@() }, { $bad.high[1].commands=$null }, { $bad.absent[1].snapshot.enemyFeet=@(0.0) },
        { $bad.high=@($bad.high) + @($bad.high[1]) }, { $bad.ground[1].endFeet=@(0.0, 0.0, 2.0) }, { $bad.high[1].moved=3.0 },
        { $bad.ground[1].PSObject.Properties.Remove('allyHeight') }, { $bad.absent[1].PSObject.Properties.Remove('flyerHeight') })) {
        $bad = $record | ConvertTo-Json -Depth 8 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-ObserveProblems $bad $source).Count -gt 0) "accepted $change"
    }
}

Test-Case 'Sprint 25 Overland Flight stage requires the measured cast, the carrying effect, speeds, option learning and the dispel' {
    param($lab)
    foreach ($provider in $false, $true) {
        $guid = if ($provider) { '3433e2f772c647df9bf0ac09d0a483d9' } else { 'b1bb9cc01fdd442fb70d7c6c7b7d9cbf' }
        $wantProvider = if ($provider) { 1 } else { 0 }
        $wantOwn = if ($provider) { 0 } else { 1 }
        $record = [pscustomobject]@{
            provider=$provider; request=$null; guid=$guid; ability=$guid; range='Personal'; self=$true; friends=$false
            optionOff=[pscustomobject]@{ refusal=$null; option=$false; admitted=$false; counts=[pscustomobject]@{ own=0; provider=$wantProvider } }
            optionOn=[pscustomobject]@{ refusal=$null; option=$true; admitted=$true; counts=[pscustomobject]@{ own=$wantOwn; provider=$wantProvider } }
            level=9; before=1; after=0; result='Success'; casterLevel=9; seconds=32399.08; allyTargetable=$false; selfTargetable=$true
            caster=$true; onAlly=$false; recognized=$true; groundedAfterCast=$true; bar='0|Fly|...'; effectInstance=3; boundInstance=3; instanceAfterLanding=3
            takeoff='Baron|TakeOff|taking off...'; land='Baron|Land|landing...'; speed=4.064; nativeSpeed=4.064; effectAfterLanding=$true
            height=0.5; elevation=0.5; carrier=0.5; elevationAfterLanding=0.0
            knownWithOptionOff=$provider; knownAfterReenable=$true; sorcererLevel=11
            armoured=[pscustomobject]@{ speed=3.048; nativeSpeed=3.048 }
            dispel=[pscustomobject]@{ landed=$true; effectAfter=$false; hpChange=0; report='Baron|Dispelled|from 3.00|landed|game seconds 0.994'
                attempts=@([pscustomobject]@{ success=$false; descendingAfter=$false; heldAfterFailure=$true; boundRule=[pscustomobject]@{ resolved=$true; success=$false; target='w'; instance=1 } },
                    [pscustomobject]@{ success=$true; descendingAfter=$true; boundRule=[pscustomobject]@{ resolved=$true; success=$true; target='w'; instance=1 } }) }
            expiry=[pscustomobject]@{ result='Success'; usesBefore=5; usesAfter=4; seconds=39599; landed=$true; effectAfter=$false; hpChange=0; report='Baron|Expired|from 3.00|landed|game seconds 0.997' }
        }
        $valid = @(Get-OverlandProblems $record $provider)
        Assert-That ($valid.Count -eq 0) "synthetic Overland control failed (provider $provider) $valid"
        Assert-That (@(Get-OverlandProblems $null $provider).Count -gt 0) 'accepted a missing stage'
        foreach ($change in @({ $bad.request='requested' }, { $bad.guid='x' }, { $bad.range='Touch' }, { $bad.friends=$true }, { $bad.optionOff.admitted=$true },
            { $bad.optionOn.counts.own=2 }, { $bad.after=1 }, { $bad.seconds=600 }, { $bad.allyTargetable=$true }, { $bad.onAlly=$true },
            { $bad.groundedAfterCast=$false }, { $bad.boundInstance=4 }, { $bad.instanceAfterLanding=0 }, { $bad.takeoff='Baron|Refused|' },
            { $bad.speed=6.096 }, { $bad.nativeSpeed=6.096 }, { $bad.knownWithOptionOff=(-not $provider) }, { $bad.knownAfterReenable=$false },
            { $bad.armoured.speed=4.064 }, { $bad.dispel.hpChange=-3 }, { $bad.dispel.effectAfter=$true }, { $bad.dispel.attempts=@() },
            { $bad.dispel.attempts=@($bad.dispel.attempts[1], $bad.dispel.attempts[0]) }, { $bad.dispel.attempts[0].heldAfterFailure=$false },
            { $bad.takeoff='Baron|Refuse|taking off' }, { $bad.land='Baron|TakeOff|landing' }, { $bad.height=1.5 }, { $bad.elevation=0.0 },
            { $bad.elevationAfterLanding=0.5 }, { $bad.armoured.nativeSpeed=4.064 }, { $bad.expiry.usesAfter=5 }, { $bad.expiry.report='Baron|Dispelled|' },
            { $bad.expiry.hpChange=-2 }, { $bad.expiry.report='Baron|Expired|released' }, { $bad.dispel.report='Baron|Dispelled|released' },
            { $bad.dispel.attempts[1].boundRule=$null }, { $bad.dispel.attempts[1].boundRule.success=$false }, { $bad.dispel.attempts[0].boundRule.success=$true },
            { $bad.dispel.attempts[1].boundRule.instance=2 }, { $bad.dispel.attempts[1].boundRule.target='a' }, { $bad.dispel.attempts[0].boundRule.resolved=$false })) {
            $bad = $record | ConvertTo-Json -Depth 8 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-OverlandProblems $bad $provider).Count -gt 0) "accepted (provider $provider) $change"
        }
    }
}

Test-Case 'Sprint 24 ordinary Mass Fly rehearsal requires no request, the recorded option facts and both identities per stack' {
    param($lab)
    foreach ($provider in $false, $true) {
        $ability = if ($provider) { 'fc8b00640b5d409abce2f12678e9a9ac' } else { 'e0b0e5601bd3402fb2025ba9935c2fb6' }
        $buff = if ($provider) { 'bc91b41bb7ff4e7b886dc96c171dd5fb' } else { '4b06cfe9f2484ec0973658834ffd4a2c' }
        $learn = [pscustomobject]@{ selected=$true; listLevel=7; massChoices=@($ability) }
        $wantProvider = if ($provider) { 1 } else { 0 }
        $wantOwn = if ($provider) { 0 } else { 1 }
        $record = [pscustomobject]@{
            provider=$provider; baseline=$false; override=$false; prepared=$true; cancelActed=$false; request=$null; ordinary=$true
            optionOff=[pscustomobject]@{ refusal=$null; option=$false; admitted=$false; counts=[pscustomobject]@{ own=0; provider=$wantProvider } }
            optionOn=[pscustomobject]@{ refusal=$null; option=$true; admitted=$true; guid=$ability; counts=[pscustomobject]@{ own=$wantOwn; provider=$wantProvider } }
            ability=$ability; action='Standard'; targets='Ally'; radius=30; range='Close'; wizard=@($learn); sorcerer=@($learn)
            level=13; spontaneousLevel=14; spontaneousUses=2; before=1; afterCancel=1; after=0; result='Success'; initialEffects=0; cancelEffects=0
            actors=@('a','b'); caster='w'; excluded='c'; excludedMetres=15; recipients=@(); steps=@(); diceInstalled=$true; forced=2
            loss=@(@(1,1.5,3.5,$false,$false),@(2,1,3,$true,$true),@(3,0,0,$false,$false))
            afterA=0; afterB=0; barA=$null; barB=$null; shortened=$true
        }
        foreach ($i in 0,1) {
            $id = $record.actors[$i]
            $record.recipients += [pscustomobject]@{ id=$id; owner=$id; ability=$ability; caster='w'; level=13; instance=($i+1)
                seconds=7799; end=8000; stacking='Replace'; buff=$buff; active=$true; spell=$true
                dispel=$true; grounded=$true; recognized=$true; bar='Fly'; x=($i*2); y=0; z=0 }
        }
        foreach ($i in 0..3) {
            $record.steps += [pscustomobject]@{ id=@('a','b','a','a')[$i]; click=@('a|TakeOff|','b|TakeOff|','a|Land|','a|TakeOff|')[$i]
                a=@(1.5,1.5,0,1.5)[$i]; b=@(0,3.5,3.5,3.5)[$i]; bound0=@(1,1,0,1)[$i]; bound1=@(0,2,2,2)[$i]; bar0='Fly'; bar1='Fly' }
        }
        $valid = @(Get-SharedCastProblems 's24-mass-ordinary-open' $record $provider)
        Assert-That ($valid.Count -eq 0) "synthetic ordinary control failed (provider $provider) $valid"
        foreach ($change in @({ $bad.request='requested' }, { $bad.ordinary=$false }, { $bad.optionOff.admitted=$true }, { $bad.optionOff.option=$true },
            { $bad.optionOn.admitted=$false }, { $bad.optionOn.option=$false }, { $bad.optionOff.counts.own=1 }, { $bad.optionOn.counts.own=2 },
            { $bad.optionOn.counts.provider=2 }, { $bad.optionOn.guid='x' }, { $bad.optionOn.refusal='refused' }, { $bad.optionOn=$null })) {
            $bad = $record | ConvertTo-Json -Depth 8 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-SharedCastProblems 's24-mass-ordinary-open' $bad $provider).Count -gt 0) "accepted (provider $provider) $change"
        }
    }
}

Test-Case 'Sprint 15 checks each real cast receipt against its resources, sibling bindings and loss samples' {
    param($lab)
    $ability = 'e0b0e5601bd3402fb2025ba9935c2fb6'
    $learn = [pscustomobject]@{ selected=$true; listLevel=7; massChoices=@($ability) }
    $record = [pscustomobject]@{
        provider=$false; baseline=$false; override=$false; prepared=$true; cancelActed=$false; request='requested'
        ability=$ability; action='Standard'; targets='Ally'; radius=30; range='Close'; wizard=@($learn); sorcerer=@($learn)
        level=13; spontaneousLevel=14; spontaneousUses=2; before=1; afterCancel=1; after=0; result='Success'; initialEffects=0; cancelEffects=0
        actors=@('a','b'); caster='w'; excluded='c'; excludedMetres=15; recipients=@(); steps=@(); diceInstalled=$true; forced=2
        loss=@(@(1,1.5,3.5,$false,$false),@(2,1,3,$true,$true),@(3,0,0,$false,$false))
        afterA=0; afterB=0; barA=$null; barB=$null; shortened=$true
    }
    foreach ($i in 0,1) {
        $id = $record.actors[$i]
        $record.recipients += [pscustomobject]@{ id=$id; owner=$id; ability=$ability; caster='w'; level=13; instance=($i+1)
            seconds=7799; end=8000; stacking='Replace'; buff='4b06cfe9f2484ec0973658834ffd4a2c'; active=$true; spell=$true
            dispel=$true; grounded=$true; recognized=$true; bar='Fly'; x=($i*2); y=0; z=0 }
    }
    foreach ($i in 0..3) {
        $record.steps += [pscustomobject]@{ id=@('a','b','a','a')[$i]; click=@('a|TakeOff|','b|TakeOff|','a|Land|','a|TakeOff|')[$i]
            a=@(1.5,1.5,0,1.5)[$i]; b=@(0,3.5,3.5,3.5)[$i]; bound0=@(1,1,0,1)[$i]; bound1=@(0,2,2,2)[$i]; bar0='Fly'; bar1='Fly' }
    }
    $valid = @(Get-SharedCastProblems 's15-mass-open' $record $false)
    Assert-That ($valid.Count -eq 0) "synthetic control failed $valid"
    foreach ($change in @({ $bad.after=-1 }, { $bad.steps[1].b=1.5 }, { $bad.steps[2].a=1.5 }, { $bad.recipients[1].owner='a' },
        { $bad.recipients[1].seconds=0 }, { $bad.steps[3].bound0=9 }, { $bad.recipients=$bad.recipients[0..0] },
        { $bad.loss[1][4]=$false }, { $bad.recipients[0].x=-7.2 }, { $bad.afterCancel=0 }, { $bad.recipients[0].instance=2 })) {
        $bad = $record | ConvertTo-Json -Depth 8 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-SharedCastProblems 's15-mass-open' $bad $false).Count -gt 0) "accepted $change"
    }
    $group = $record | ConvertTo-Json -Depth 10 | ConvertFrom-Json
    foreach ($mode in 'off','on') {
        $cell = [pscustomobject]@{ destination=($mode -eq 'on'); bytes=100; stages=@(); slots=@() }
        Add-Member -InputObject $group -NotePropertyName $mode -NotePropertyValue $cell
        foreach ($j in 0..2) { $cell.slots += [pscustomobject]@{x=5; z=$j} }
        foreach ($i in 0..5) {
            $row = [pscustomobject]@{
                stage=@('ready','outbound','redirect','stop','still','recovered')[$i]; frame=$i+1
                orders=@(0,2,4,4,4,6)[$i]; legs=@(0,2,2,0,0,0)[$i]; waiting=$false; members=@(); selected=@('a','b','w')
            }
            if ($i -eq 2) { $row.selected=@('w') }
            foreach ($j in 0..2) {
                $row.members += [pscustomobject]@{
                    id=@('a','b','w')[$j]; x=@(0,2,1,1,1,5)[$i]; z=$j; height=@(1.5,3.5,0)[$j]
                    owner=@(1.5,3.5,$null)[$j]; binding=@(1,2,0)[$j]; bar='Fly'; walking=$false
                }
            }
            $cell.stages += $row
        }
    }
    $valid = @(Get-SharedCastProblems 's15-mass-formation-open' $group $false)
    Assert-That ($valid.Count -eq 0) "synthetic group control failed $valid"
    foreach ($change in @({ $bad.on.stages[2].members[1].x=3 }, { $bad.off.stages[1].members[2].x=0 },
        { $bad.off.stages[2].selected=@('a','b','w') }, { $bad.on.stages[4].members[1].binding=1 },
        { $bad.on.stages[5].members[1].height=1.5 }, { $bad.off.stages[4].members[0].x=2 },
        { $bad.on.stages[4].members[2].walking=$true }, { $bad.off.stages[3].legs=1 },
        { $bad.on.slots[2].z=1; $bad.on.stages[5].members[2].z=1 })) {
        $bad = $group | ConvertTo-Json -Depth 10 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-SharedCastProblems 's15-mass-formation-open' $bad $false).Count -gt 0) "accepted $change"
    }
    $priced = $record | ConvertTo-Json -Depth 9 | ConvertFrom-Json
    Add-Member -InputObject $priced -NotePropertyName bytes -NotePropertyValue 2000
    Add-Member -InputObject $priced -NotePropertyName turns -NotePropertyValue @()
    function Turn-State($turn,$spent,$count) {
        [pscustomobject]@{ turn=$turn; ownTurn=$true; sameTurn=$true; standard=$true
            settlements=$count; remainingSeconds=(6-$spent/3); moveCooldown=($spent/3); lastSettlement='movement' }
    }
    foreach ($i in 0..2) {
        $actor = @(1,0,1)[$i]
        $other = @(1.5,4.5,0)[$i]
        $from = @(3.5,1.5,4.5)[$i]
        $end = @(4.5,0,3.5)[$i]
        $r = [pscustomobject]@{
            id=$record.actors[$actor]; other=$record.actors[1-$actor]; from=$from; final=$end; peerBefore=$other; otherFinal=$other
            speed=3; effect=($actor+1); command=@('ascend','land','descend')[$i]; legs=0; afterB=2; accepted=$true
            before=(Turn-State ($i+1) 0 $i); after=(Turn-State ($i+1) @(2,.25,.5)[$i] ($i+1)); samples=@()
            barA=($i -eq 0); barB='Fly'; afterA=@(1,0,0)[$i]
        }
        $heights = if ($i -eq 0) { 4,4.5 } elseif ($i -eq 1) { 1.2,1,.5,0 } else { 4,3.5 }
        foreach ($h in $heights) {
            $spent = if ($i -eq 0) { ($h-$from)*2 } elseif ($i -eq 1) { [math]::Min(.25,($from-$h)*.5) } else { ($from-$h)*.5 }
            $r.samples += [pscustomobject]@{ frame=($r.samples.Count+1); delta=.02; height=$h; owner=$h; view=$h; entity=$h; drift=0
                other=$other; peerEffect=@(1,2,0)[$i]; remaining=(6-$spent/3); protected=($i -eq 1 -and $h -lt 1) }
        }
        $priced.turns += $r
    }
    Add-Member -InputObject $priced.turns[1] -NotePropertyMembers @{
        drifting=$true; orderRefused=$true; report='A|Dispelled|'; atLoss=1; lossFrame=2; sameFrame=1
        beforeLoss=(Turn-State 2 .25 1); atSettlement=(Turn-State 2 .25 2)
        rules=@([pscustomobject]@{ instance=1; initiator='w'; target='a'; frame=2; resolved=$true; success=$true })
    }
    $valid = @(Get-SharedCastProblems 's15-mass-turn-open' $priced $false)
    Assert-That ($valid.Count -eq 0) "shared turn control failed $valid"
    foreach ($change in @({ $bad.turns[0].after.settlements=2 }, { $bad.turns[2].before.turn=1 },
        { $bad.turns[1].after.remainingSeconds=4 }, { $bad.turns[1].rules[0].instance=2 }, { $bad.turns[1].sameFrame=0 },
        { $bad.turns[1].samples[2].protected=$false }, { $bad.turns[1].samples[1].other=0 }, { $bad.turns[1].afterB=1 },
        { $bad.turns[2].after.moveCooldown=0 }, { $bad.turns[0].samples[0].remaining=6 }, { $bad.turns[1].atSettlement.lastSettlement='' })) {
        $bad = $priced | ConvertTo-Json -Depth 9 | ConvertFrom-Json
        & $change
        Assert-That (@(Get-SharedCastProblems 's15-mass-turn-open' $bad $false).Count -gt 0) "turn verdict accepted $change"
    }
    $record.provider = $true
    $record.ability = 'fc8b00640b5d409abce2f12678e9a9ac'
    $learn.massChoices = @($record.ability)
    foreach ($u in $record.recipients) { $u.ability=$record.ability; $u.buff='bc91b41bb7ff4e7b886dc96c171dd5fb' }
    $record.loss = @(@(1,1.5,3.5,$false,$false),@(2,1,3.5,$true,$false),@(3,0,3.5,$false,$false))
    $record.afterB = 2
    $record.barB = 'Fly'
    $rule = [pscustomobject]@{ resolved=$true; success=$true; instance=1; target='a'; initiator='w' }
    Add-Member -InputObject $record -NotePropertyName attempts -NotePropertyValue @([pscustomobject]@{ boundRule=$rule })
    $valid = @(Get-SharedCastProblems 's15-mass-dispel-open' $record $true)
    Assert-That ($valid.Count -eq 0) "synthetic provider failed $valid"
    $rule.instance = 2
    Assert-That (@(Get-SharedCastProblems 's15-mass-dispel-open' $record $true).Count -gt 0) 'accepted a dispel of B'
    $record.request = $null
    $record.baseline = $true
    # Sprint 24 (Codex R1-F4): the baseline is the option-off control since the graduation.
    Add-Member -InputObject $record -NotePropertyName baselineOption -NotePropertyValue $false
    Add-Member -InputObject $record -NotePropertyName baselineAdmitted -NotePropertyValue $false
    foreach ($u in $record.recipients) { $u.bar=$null; $u.recognized=$false }
    $valid = @(Get-SharedCastProblems 's15-mass-baseline-open' $record $true)
    Assert-That ($valid.Count -eq 0) "synthetic baseline failed $valid"
    $record.baselineAdmitted = $true
    Assert-That (@(Get-SharedCastProblems 's15-mass-baseline-open' $record $true).Count -gt 0) 'credited a baseline that admits spell flight'
    $record.baselineAdmitted = $false
    $record.baselineOption = $true
    Assert-That (@(Get-SharedCastProblems 's15-mass-baseline-open' $record $true).Count -gt 0) 'credited a baseline with the option on'
    $record.baselineOption = $false
    $record.recipients[0].recognized = $true
    Assert-That (@(Get-SharedCastProblems 's15-mass-baseline-open' $record $true).Count -gt 0) 'credited a baseline that grants flight'
}

    Test-Case 'Sprint 15 reads different bodies and views and requires a rendered change of posture' {
        param($lab)
        $record = [pscustomobject]@{ takes = @(); castBytes = 555; sawCast = $true; castWhileAirborne = 'Success' }
        foreach ($body in 'melee','wizard') {
            foreach ($angle in 'side','oblique') {
                $frames = @(1..3 | ForEach-Object { [pscustomobject]@{ phase = 'travel'; step = .05; inclination = 62 } })
                $frames += [pscustomobject]@{ phase = 'stop'; step = 0; inclination = 6 }
                $record.takes += [pscustomobject]@{ body = $body; angle = $angle; samples = $frames; frames = 4; bytes = 100 }
            }
        }
        $problems = @(Get-DirectMovementProblems 's15-pose-open' $record)
        Assert-That ($problems.Count -eq 0) "valid synthetic views failed $problems"
        foreach ($change in @({ $bad.takes[0].angle = 'oblique' }, { $bad.takes[3].samples[0].inclination = 3 },
            { $bad.sawCast = $false }, { $bad.takes[1].samples[3].inclination = 68 })) {
            $bad = $record | ConvertTo-Json -Depth 8 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-DirectMovementProblems 's15-pose-open' $bad).Count -gt 0) "accepted $change"
        }
    }

    Test-Case 'Pro F1: a return replaces exactly the walk Flight tracks, after a second plain click and after the arch''s descent' {
        param($lab)
        function New-WalkOwnerSample([bool] $accept, [double] $before, [double] $target) {
            [pscustomobject]@{
                shown=$true;oldActive=$true;revised=$true;sameTurn=$true;heightAtStart=$before
                request=[pscustomobject]@{delay=1;advance=.05};confirm=[pscustomobject]@{delay=1;advance=0}
                first=4;approved=4.05;target=$target;earlyRolls=0;rolls=0;beforeConfirm=0;drift=0;heldDebit=0;heldTime=0;outboundLegs=0;outbound=2;shortOfOld=5.95
                orders=[int]$accept;settlements=[int]$accept;miss=.05;returnFees=0;returnWalk=2;charged=$(if ($accept) { 4.05 } else { 2 })
                deadline=1.5;answer=(1.51*[int](!$accept));resumed=.7;requests=1;refusals=1;resumeCommand=$true;height=$(if ($accept) { $target } else { $before })
                unitId='u1';outboundCommand='UnitMoveTo#11'
                handoffEvents=@('0|9|u1|0.97000|4.03000|tick-end cmd=UnitMoveTo#11 at=-0.1000,0.0000 review=0 pending=1','1|10|u1|1.00000|4.00000|tick-end cmd=UnitMoveTo#11 at=0.0000,0.0000 review=0 pending=0','2|11|u1|1.00000|4.00000|held cmd=UnitMoveTo#11 at=0.0000,0.0000 review=1 pending=0','3|12|u1|1.00000|4.00000|held cmd=UnitMoveTo#11 at=0.0000,0.0000 review=1 pending=1',
                    $(if ($accept) { '4|13|u1|1.00000|4.00000|retire native=1 kept=0 cmd=UnitMoveTo#11 stopped=1 moving=0' } else { '4|13|u1|1.00000|4.00000|aim drawn neutral' }),
                    $(if ($accept) { '5|13|u1|1.00000|4.00000|commit cost=4.0500|dc=none|frame=13|unit=u1|serial=1|speed=3.0480|move=UnitMoveTo#55' } else { '5|13|u1|1.00000|4.00000|expired' }),
                    ('5|14|u1|1.03000|3.97000|tick-end cmd=' + $(if ($accept) { 'UnitMoveTo#55 at=-0.1000,0.0000' } else { 'UnitMoveTo#11 at=0.1000,0.0000' }) + ' review=0 pending=0'))
                handoffFrames=@(@(0,'review',-.1,4.1,-.1,-.03,'outbound',$true,$true,$false),@(1,'review',0,4,0,0,'outbound',$false,$false,$true),@(2,'held',0,4,0,0,'outbound',$false,$true,$true),@(3,'held',0,4,0,0,'outbound',$false,$true,$false),
                    @(4,'decided',0,4,0,0,$(if ($accept) { 'new#1' } else { 'outbound' }),$true,$false,$false),@(5,'decided',$(if ($accept) { -.1 } else { .1 }),3.9,.1,.03,$(if ($accept) { 'new#1' } else { 'outbound' }),$true,$false,$false))
            }
        }
        $record = [pscustomobject]@{ second = [pscustomobject]@{}; descent = [pscustomobject]@{} }
        foreach ($name in 'inTime','late') {
            $s = New-WalkOwnerSample ($name -eq 'inTime') .5 1.5
            # s18-p1a: the game kept A on the second click; Flight still tracks A.
            Add-Member -InputObject $s -NotePropertyName secondClick -NotePropertyValue ([pscustomobject]@{ first='UnitMoveTo#11'; firstPlayer=$true; trackedBefore='UnitMoveTo#11 current'
                second='UnitMoveTo#11'; distinct=$false; secondPlayer=$true; secondForced=$false; firstFinished=$false; queue=0; aiCommand=$false; sameTurn=$true
                trackedAfter='UnitMoveTo#11 current'; trackedLater='UnitMoveTo#11 current' })
            Add-Member -InputObject $record.second -NotePropertyName $name -NotePropertyValue $s
            $d = New-WalkOwnerSample ($name -eq 'inTime') 1.5 1.0
            $d.heightAtStart = 2.5
            Add-Member -InputObject $d -NotePropertyName descentHold -NotePropertyValue ([pscustomobject]@{ walk='UnitMoveTo#11'; descents=1; landings=0; heightAtHold=2.5
                heightAfter=1.5; sameWalk=$true; sameTurn=$true; resumedBy=.2; trackedAfter='UnitMoveTo#11 current' })
            Add-Member -InputObject $record.descent -NotePropertyName $name -NotePropertyValue $d
        }
        $problems = @(Get-WalkOwnerProblems $record)
        Assert-That ($problems.Count -eq 0) "valid walk owner record failed $problems"
        # The game making B current: Flight tracks B and the return replaces B.
        $taken = $record | ConvertTo-Json -Depth 10 | ConvertFrom-Json
        foreach ($s in $taken.second.inTime, $taken.second.late) {
            $s.secondClick.second = 'UnitMoveTo#12'; $s.secondClick.distinct = $true; $s.secondClick.firstFinished = $true; $s.secondClick.trackedAfter = 'UnitMoveTo#12 current'
            $s.secondClick.trackedLater = 'UnitMoveTo#12 current'; $s.outboundCommand = 'UnitMoveTo#12'
            for ($k = 0; $k -lt $s.handoffEvents.Count; $k++) { $s.handoffEvents[$k] = $s.handoffEvents[$k].Replace('UnitMoveTo#11', 'UnitMoveTo#12') }
        }
        $takenProblems = @(Get-WalkOwnerProblems $taken)
        Assert-That ($takenProblems.Count -eq 0) "a second click the game made current, tracked and replaced, failed $takenProblems"
        # A descent sample whose fight never reached the flyer's turn is not shown; a missing one with its setup ready is not.
        $notShown = $record | ConvertTo-Json -Depth 10 | ConvertFrom-Json
        $notShown.descent.PSObject.Properties.Remove('late')
        Add-Member -InputObject $notShown.descent -NotePropertyName lateSetup -NotePropertyValue ([pscustomobject]@{ ready=$false })
        Assert-That (@(Get-WalkOwnerProblems $notShown).Count -eq 0) 'a descent sample not reached was judged'
        $notShown.descent.lateSetup.ready = $true
        Assert-That (@(Get-WalkOwnerProblems $notShown).Count -gt 0) 'a missing descent sample with its setup ready passed'
        foreach ($change in @(
            # The unfixed product's state after the descent: the walk no longer tracked.
            { $bad.descent.inTime.descentHold.trackedAfter='none' }, { $bad.descent.late.descentHold.trackedAfter='UnitMoveTo#11 not current' },
            { $bad.descent.inTime.descentHold.descents=0 }, { $bad.descent.inTime.descentHold.landings=1 }, { $bad.descent.late.descentHold.heightAfter=2.45 },
            { $bad.descent.inTime.descentHold.sameWalk=$false }, { $bad.descent.inTime.descentHold.resumedBy=.05 }, { $bad.descent.inTime.outboundCommand='UnitMoveTo#99' },
            # A click the game ignored must not change ownership; one it took must transfer it.
            { $bad.second.inTime.secondClick.trackedAfter='none' }, { $bad.second.late.secondClick.trackedLater='none' },
            { $bad.second.inTime.secondClick.distinct=$true; $bad.second.inTime.secondClick.second='UnitMoveTo#12'; $bad.second.inTime.secondClick.firstFinished=$true },
            { $bad.second.inTime.secondClick.queue=1 }, { $bad.second.inTime.secondClick.trackedBefore='none' }, { $bad.second.late.outboundCommand='UnitMoveTo#12' },
            { $bad.second.inTime.PSObject.Properties.Remove('secondClick') }, { $bad.second.PSObject.Properties.Remove('late') },
            # The returns themselves.
            { $bad.second.inTime.handoffEvents[5]=$bad.second.inTime.handoffEvents[5].Replace('cost=4.0500','cost=4.0000') },
            # Codex R9-F2: the climbing return's geometry (the walk alone changed: 2.52 m + 2 m against a 4.05 m quote), its height
            # change and its distances.
            { $bad.second.inTime.returnWalk=2.52 }, { $bad.second.inTime.target=1.0; $bad.second.inTime.height=1.0 }, { $bad.second.late.outbound=.5 },
            { $bad.second.inTime.shortOfOld=.4 }, { $bad.second.late.heightAtStart=1.0; $bad.second.late.height=1.0 },
            { $bad.descent.late.handoffEvents[4]='4|13|u1|1.00000|4.00000|commit cost=4.0500|dc=none|frame=13|unit=u1|serial=1|speed=3.0480|move=UnitMoveTo#55' },
            { $bad.descent.late.charged=2.3 }, { $bad.descent.late.height=1.0 }, { $bad.second.inTime.settlements=2 }, { $bad.descent.inTime.heldDebit=.03 },
            { $bad.second.inTime.handoffEvents[4]=$bad.second.inTime.handoffEvents[4].Replace('stopped=1','stopped=0') },
            { $bad.descent.inTime.handoffEvents[6]=$bad.descent.inTime.handoffEvents[6].Replace('at=-0.1000,0.0000','at=0.1000,0.0000') })) {
            $bad = $record | ConvertTo-Json -Depth 10 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-WalkOwnerProblems $bad).Count -gt 0) "accepted $change"
        }
    }

    Test-Case 'Sprint 15 compares a complete turn with the requested source prices and roll counts' {
        param($lab)
        function New-TurnHeight($index,$h) {
            [pscustomobject]@{ frame = $index; height = $h; owner = $h; view = $h; entity = $h; drift = 0 }
        }
        foreach ($source in 'wings','spell') {
            foreach ($pilot in $true,$false) {
                $scenario = 's15-turn-' + $source + $(if ($pilot) { '-pilot' }) + '-open'
                $spell = $source -eq 'spell'
                $row = [pscustomobject]@{ spell = $spell; pilot = $pilot; bytes = 500; charges = @() }
                $fees = 3.048 * [int]$pilot
                # Pro F2 (2026-12-28): the commit event names the order's own terms: the return's cost with the pilot's turn fees
                # and its one check (DC 20) when the pilot is on.
                $commitTerms = 'cost=' + (4.05 + $fees).ToString('0.0000', [Globalization.CultureInfo]::InvariantCulture) + '|dc=' + $(if ($pilot) { '20' } else { 'none' }) + '|frame=40|unit=u1|serial=2|speed=3.0480|move=UnitMoveTo#55'
                Add-Member -InputObject $row -NotePropertyName reverse -NotePropertyValue ([pscustomobject]@{
                    destination=$spell; pilot=$pilot; outboundAllowed=$true; shown=$true; oldActive=$true; revised=$true; sameTurn=$true; landed=$true
                    outbound=2; shortOfOld=3.95; first=(4+$fees); approved=(4.05+$fees); charged=(4+$fees); returnFees=$fees; returnWalk=4
                    request=[pscustomobject]@{delay=1;advance=.05}; confirm=[pscustomobject]@{delay=1;advance=0}
                    drift=0;heldTime=0;heldDebit=0;earlyRolls=0;rolls=[int]$pilot;forwardDc=-1;dc=(21*[int]$pilot-1);beforeConfirm=1;orders=2;miss=.05;bytes=345
                    speed=3.048;orderSpeed=3.048;stopAllowance=.1524;approvedTerms='3.048|wings|4|21';observedSpeed=3.02
                    unitId='u1';committed=$commitTerms
                    handoffEvents=@('1|39|u1|1.00000|4.00000|tick-end cmd=UnitMoveTo#11 at=0.0000,0.0000 review=0 pending=0',('2|40|u1|1.00000|4.00000|commit ' + $commitTerms),
                        '3|41|u1|1.00000|4.00000|tick-begin cmd=UnitMoveTo#55 at=0.0000,0.0000 review=0 pending=0','4|41|u1|1.03000|3.97000|tick-end cmd=UnitMoveTo#55 at=-0.1000,0.0000 review=0 pending=0')
                })
                if (!$spell -and !$pilot) {
                    Add-Member -InputObject $row -NotePropertyName opposite -NotePropertyValue @(New-OppositeEdits $false)
                    foreach ($sample in 'inTime','late','untaken') {
                        $accept = $sample -eq 'inTime'
                        Add-Member -InputObject $row -NotePropertyName $sample -NotePropertyValue ([pscustomobject]@{
                            owner='NativeWalk';destination=$false;pilot=$false;outboundCtrl=$false;outboundPlayer=$true;outboundLegs=0
                            shown=$true;oldActive=$true;revised=$true;sameTurn=$true;landed=$true;outbound=2;shortOfOld=5.95
                            waiting=$true; pending=$false;resumeCommand=$true;complete=($sample -eq 'late');retryEligible=$true
                            request=[pscustomobject]@{delay=1;advance=.05};confirm=[pscustomobject]@{delay=1;advance=0}
                            first=4;approved=4.05;target=1.5;earlyRolls=0;rolls=0;beforeConfirm=0;drift=0;heldDebit=0;heldTime=0
                            orders=[int]$accept;settlements=[int]$accept;miss=.05;bytes=190;returnFees=0;returnWalk=2;charged=(2+2.05*[int]$accept)
                            deadline=1.5;answer=(1.51*[int]($sample -eq 'late'));resumed=.7;requests=1;refusals=1;height=(.5+[int]$accept);stopAllowance=.1
                            unitId='u1';outboundCommand='UnitMoveTo#11';committed=$(if ($accept) { 'cost=4.0500|dc=none|frame=13|unit=u1|serial=1|speed=3.0480|move=UnitMoveTo#55' } else { $null })
                            handoffEvents=@('0|9|u1|0.97000|4.03000|tick-end cmd=UnitMoveTo#11 at=-0.1000,0.0000 review=0 pending=1','1|10|u1|1.00000|4.00000|tick-end cmd=UnitMoveTo#11 at=0.0000,0.0000 review=0 pending=0','2|11|u1|1.00000|4.00000|held cmd=UnitMoveTo#11 at=0.0000,0.0000 review=1 pending=0','3|12|u1|1.00000|4.00000|held cmd=UnitMoveTo#11 at=0.0000,0.0000 review=1 pending=1',
                                $(if ($accept) { '4|13|u1|1.00000|4.00000|retire native=1 kept=0 cmd=UnitMoveTo#11 stopped=1 moving=0' } else { '4|13|u1|1.00000|4.00000|aim drawn neutral' }),
                                $(if ($accept) { '5|13|u1|1.00000|4.00000|commit cost=4.0500|dc=none|frame=13|unit=u1|serial=1|speed=3.0480|move=UnitMoveTo#55' } else { '5|13|u1|1.00000|4.00000|expired' }),
                                ('5|14|u1|1.03000|3.97000|tick-end cmd=' + $(if ($accept) { 'UnitMoveTo#55' } else { 'UnitMoveTo#11' }) + $(if ($accept) { ' at=-0.1000,0.0000' } else { ' at=0.1000,0.0000' }) + ' review=0 pending=0'))
                            handoffFrames=@(@(0,'review',-.1,4.1,-.1,-.03,'outbound',$true,$true,$false),@(1,'review',0,4,0,0,'outbound',$false,$false,$true),@(2,'held',0,4,0,0,'outbound',$false,$true,$true),@(3,'held',0,4,0,0,'outbound',$false,$true,$false),
                                @(4,'decided',0,4,0,0,$(if ($accept) { 'new#1' } else { 'outbound' }),$true,$false,$false),@(5,'decided',$(if ($accept) { -.1 } else { .1 }),3.9,.1,.03,$(if ($accept) { 'new#1' } else { 'outbound' }),$true,$false,$false))
                        })
                    }
                }
                $start = 18
                $from = 1.25
                foreach ($target in 3.5,4,0) {
                    $cost = if ($target -gt 0) { 2 * ($target - $from) } elseif ($spell) { 2 } else { 4 }
                    $row.charges += [pscustomobject]@{ from = $from; final = $target; searches = 0; settlements = 1; sameTurn = $true
                        rolled = [int]($target -gt 0 -and $pilot); before = $start; after = $start - $cost; quote = $cost
                        samples = @((New-TurnHeight 1 (($from + $target) / 2)), (New-TurnHeight 2 $target)) }
                    $from = $target
                    $start -= $cost
                }
                if (!$spell) {
                    Add-Member -InputObject $row -NotePropertyName low -NotePropertyValue ([pscustomobject]@{
                        sameTurn=$true;land=$true;grounded=$true;changeSpeed=$pilot;inside=(New-TurnHeight 1 .25);partial=.25
                        before=(.5+5*[int]$pilot);left=(5*[int]$pilot);external=(.05*[int](!$pilot));speed=3;changed=(3+.5*[int]$pilot)
                        settlements=1;walk=0;path=@((New-TurnHeight 2 .25),(New-TurnHeight 3 0))
                    })
                }
                $external = .1 * [int]($spell -and !$pilot)
                $moving = [pscustomobject]@{
                    wings=$true; exact=$true; sameTurn=$true; sameSource=$true; delayInstalled=$true; shown=$true; land=$true; grounded=$true
                    speed=6; genericSpeed=3; spellFeet=60; first=.1; spell=$spell; bound='one'; click='a|TakeOff|OK'
                    takeoffTime=(.5/6); takeoffSettlements=1; height=.5; launch=@((New-TurnHeight 1 .1),(New-TurnHeight 2 .5))
                    handoff=2; shownHeight=(1.5+.5*[int](!$pilot)); releasedHeight=(1.8+.2*[int](!$pilot)); delayHeight=(1.6+.4*[int](!$pilot))
                    redirectRolls=0; withheld=1; quoted=3.4
                    previews=1; target=4.5; verticalPaid=3; settlements=1; orders=2; order='a|MoveOnly|moving'; miss=.1; final=2
                    budget=[pscustomobject]@{
                        external=$external;walkMetres=3.3;chargedMetres=(6.3+$external);expectedMetres=(6.3+$external)
                        start=[pscustomobject]@{frame=1;turn=21;flight=4;source='one';speed=6;balance=6;moved=0;bends=0;height=.5}
                        swap=[pscustomobject]@{frame=2;turn=21;flight=4;source='one';speed=6;balance=5.48;moved=.02;bends=0;height=2}
                        end=[pscustomobject]@{frame=8;turn=21;flight=4;source='one';speed=6;balance=(4.95-$external/6);moved=.55;bends=0;height=2}
                    }
                    travel=@()
                    keys=@()
                }
                $moving.travel = @($moving.budget.swap.PSObject.Copy(),$moving.budget.end.PSObject.Copy())
                $moving.travel[1].frame=7
                Add-Member -InputObject $moving.travel[0] -NotePropertyName miss -NotePropertyValue 3.4
                Add-Member -InputObject $moving.travel[1] -NotePropertyName miss -NotePropertyValue .1
                foreach ($case in 'complete','newer','stop') {
                    $delta = @{complete=1;newer=-1;stop=.5}[$case]
                    $message = if ($case -eq 'newer') { 'already on the way' } else { '6.6 ft of movement spent; 9.9 ft left this turn' }
                    $moving.keys += [pscustomobject]@{ case=$case; external=(.1 * [int]($case -eq 'stop')); from=2; end=(2+$delta); paid=[math]::Abs(2*$delta); left=3; sameTurn=$true
                        settlements=1; later=$message; message=$message }
                }
                if ($spell) {
                    $loss = if ($pilot) {
                        [pscustomobject]@{ sameTurn=$true; success=$true; released=$true; click='A|TakeOff|ok'; submitted=1; at=0; peak=0; paid=0 }
                    } else {
                        [pscustomobject]@{ sameTurn=$true; success=$true; released=$true; bound='one'; descending=$true; at=1.2; during=1; from=2
                            slot=[pscustomobject]@{iconIsSpells=$true;type='FlyCommandSlot'}; shown='drifting down'; click='A|Busy|drifting down'; after=$null
                            settlements=1; paid=.4; finalPaid=.4; path=@((New-TurnHeight 1 .5),(New-TurnHeight 2 0)) }
                    }
                    Add-Member -InputObject $moving -NotePropertyName loss -NotePropertyValue $loss
                }
                Add-Member -InputObject $row -NotePropertyName moving -NotePropertyValue $moving
                $problems = @(Get-DirectMovementProblems $scenario $row)
                Assert-That ($problems.Count -eq 0) "valid synthetic turn failed $problems"
                # Q4 (b), the owner's decision of 2026-12-26: a reversal charged over its quote by less than the recorded stopping
                # allowance is the game's stopping frame, not a fault.
                $over = $row | ConvertTo-Json -Depth 10 | ConvertFrom-Json
                $over.reverse.returnWalk += .08
                $over.reverse.charged += .08
                $overProblems = @(Get-DirectMovementProblems $scenario $over)
                Assert-That ($overProblems.Count -eq 0) "a reversal 0.08 m over its quote within the 0.1 m stopping allowance failed $overProblems"
                # Sprint 18 (D1): the allowance is derived from the order's speed (3.048 m/s: 0.1524 m). A 4.20 m return on a 4.05 m
                # quote is within it; the pilot-off sample charged 4.45 m with a reported 0.41 m allowance is not, nor an inflated
                # allowance whose spend happens to fit, nor a missing, invalid or foreign speed.
                $fit = $row | ConvertTo-Json -Depth 10 | ConvertFrom-Json
                $fit.reverse.returnWalk = 4.20
                $fit.reverse.charged = 4.20 + $fees
                $fitProblems = @(Get-DirectMovementProblems $scenario $fit)
                Assert-That ($fitProblems.Count -eq 0) "a 4.20 m return on a 4.05 m quote within the derived 0.1524 m allowance failed $fitProblems"
                # Pro F2 (2026-12-28): the price and the check are the committed order's own (its commit event), allowed by the last
                # offer; a lawful cheaper revalidation passes, the preview cannot stand in for the commitment.
                $cheaper = $row | ConvertTo-Json -Depth 10 | ConvertFrom-Json
                $cheaper.reverse.handoffEvents[1] = $cheaper.reverse.handoffEvents[1].Replace($commitTerms.Split('|')[0], 'cost=' + (4.02 + $fees).ToString('0.0000', [Globalization.CultureInfo]::InvariantCulture))
                $cheaperProblems = @(Get-DirectMovementProblems $scenario $cheaper)
                Assert-That ($cheaperProblems.Count -eq 0) "a commitment 0.03 m below its offer failed $cheaperProblems"
                $costPart = $commitTerms.Split('|')[0]
                $dcPart = $commitTerms.Split('|')[1]
                $f2 = @({ $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($costPart, 'cost=' + (4.55 + $fees).ToString('0.0000', [Globalization.CultureInfo]::InvariantCulture)) },
                    { $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($costPart, 'cost=' + (3.55 + $fees).ToString('0.0000', [Globalization.CultureInfo]::InvariantCulture)) },
                    { $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($costPart + '|', '') },
                    { $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($costPart, 'cost=NaN') },
                    { $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace('|' + $dcPart, '') },
                    { $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($dcPart, 'dc=hard') },
                    { $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($dcPart, $(if ($pilot) { 'dc=21' } else { 'dc=20' })) },
                    # Codex R9-F1: a lower DC than the offer's is not the reversal's check either.
                    { $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($dcPart, 'dc=19') },
                    # The pilot-off 4.20 m control (and each variant's) with a 4.00 m commitment while the preview reads 4.05 m.
                    { $f2r.reverse.returnWalk=4.20; $f2r.reverse.charged=4.20+$fees; $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($costPart, 'cost=' + (4.00 + $fees).ToString('0.0000', [Globalization.CultureInfo]::InvariantCulture)) })
                # The original fixture's contradiction: a pilot return committed at 4.050 m and no check, its preview 7.098 m and DC 20.
                if ($pilot) { $f2 += { $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($costPart, 'cost=4.0500').Replace($dcPart, 'dc=none') }, { $f2r.reverse.handoffEvents[1]=$f2r.reverse.handoffEvents[1].Replace($dcPart, 'dc=none') } }
                foreach ($change in $f2) {
                    $f2r = $row | ConvertTo-Json -Depth 10 | ConvertFrom-Json
                    & $change
                    Assert-That (@(Get-DirectMovementProblems $scenario $f2r).Count -gt 0) "F2 accepted $change"
                }
                foreach ($change in @({ $q4.reverse.returnWalk=4.45; $q4.reverse.charged=4.45+$fees; $q4.reverse.stopAllowance=.41 },
                    { $q4.reverse.stopAllowance=.41 }, { $q4.reverse.speed=$null }, { $q4.reverse.orderSpeed=$null }, { $q4.reverse.speed=0 },
                    { $q4.reverse.speed='NaN' }, { $q4.reverse.orderSpeed=6.096 }, { $q4.reverse.stopAllowance=.1 },
                    { $q4.reverse.speed=3.5; $q4.reverse.orderSpeed=3.5; $q4.reverse.approvedTerms='3.5|wings|4|21'; $q4.reverse.stopAllowance=.175; $q4.reverse.returnWalk=4.2; $q4.reverse.charged=4.2+$fees },
                    { $q4.reverse.handoffEvents=@($q4.reverse.handoffEvents[0],$q4.reverse.handoffEvents[2]) }, { $q4.reverse.handoffEvents[1]=$q4.reverse.handoffEvents[1].Replace('speed=3.0480','speed=fast') }, { $q4.reverse.observedSpeed=$null },
                    { $q4.reverse.handoffEvents[1]=$q4.reverse.handoffEvents[1].Replace('unit=u1','unit=u2') }, { $q4.reverse.handoffEvents[1]=$q4.reverse.handoffEvents[1].Replace('move=UnitMoveTo#55','move=UnitMoveTo#56') },
                    { $q4.reverse.speed=3.1; $q4.reverse.orderSpeed=3.1; $q4.reverse.stopAllowance=.155 }, { $q4.reverse.handoffEvents=@() },
                    { $q4.reverse.handoffEvents[3]=$q4.reverse.handoffEvents[3].Replace('UnitMoveTo#55','UnitMoveTo#11') },
                    { $q4.reverse.orderSpeed=2.5 })) {
                    $q4 = $row | ConvertTo-Json -Depth 10 | ConvertFrom-Json
                    & $change
                    Assert-That (@(Get-DirectMovementProblems $scenario $q4).Count -gt 0) "Q4 (b) accepted $change"
                }
                # Corrupt every corresponding balance coherently, including the overlap frame.
                foreach ($factor in 0,1,2) {
                    $bad = $row | ConvertTo-Json -Depth 10 | ConvertFrom-Json
                    $ledger=$bad.moving.budget
                    $cost=3+$external+$factor*3.3
                    $ledger.end.balance=6-$cost/6
                    $ledger.chargedMetres=$cost
                    $bad.moving.travel[1].balance=$ledger.end.balance
                    $ledger.swap.balance=5.5-$factor*.02
                    $bad.moving.travel[0].balance=$ledger.swap.balance
                    $result=@(Get-DirectMovementProblems $scenario $bad)
                    if (($result.Count -eq 0) -ne ($factor -eq 1)) {throw "factor $factor incorrectly verified"}
                }
                if (!$spell -and !$pilot) {
                    # Sprint 18 (R1-F11): an untaken click's drift read a frame after its expiry (the outbound resumed) with a clean sampled hold.
                    $late = $row | ConvertTo-Json -Depth 10 | ConvertFrom-Json
                    $late.untaken.drift = .1185; $late.untaken.heldTime = .0389; $late.untaken.heldDebit = .0389
                    $lateProblems = @(Get-DirectMovementProblems $scenario $late)
                    Assert-That ($lateProblems.Count -eq 0) "an untaken click's post-expiry drift with a clean hold failed $lateProblems"
                    foreach ($change in @({ $bad.opposite[0].request.delay=0 }, { $bad.opposite[1].confirm.delay=0 },
                        { $bad.inTime.outboundCtrl=$true }, { $bad.inTime.outboundLegs=1 }, { $bad.inTime.owner='PendingLeg' },
                        { $bad.inTime.charged+=.01 }, { $bad.inTime.height=.5 }, { $bad.late.orders=1 },
                        { $bad.late.complete=$false }, { $bad.late.answer=1.49 }, { $bad.late.rolls=1 },
                        { $bad.late.resumed=0 }, { $bad.untaken.requests=2 }, { $bad.untaken.retryEligible=$false },
                        { $bad.untaken.pending=$true }, { $bad.untaken.resumeCommand=$false },
                        { $bad.opposite[0].walk=0 }, { $bad.opposite[1].paid+=.01 }, { $bad.opposite[0].earlySettlements=1 },
                        { $bad.opposite[0].handoffCount=2 }, { $bad.opposite[1].settlements=1 }, { $bad.opposite[1].readTime=0 },
                        { $bad.late.handoffFrames[3][2]=.05 }, { $bad.untaken.handoffFrames[3][4]=.05 }, { $bad.late.handoffFrames[5][6]='new#9' },
                        { $bad.untaken.handoffFrames[4][6]='new#9'; $bad.untaken.handoffFrames[5][6]='new#9' }, { $bad.inTime.handoffFrames[5][6]='outbound'; $bad.inTime.handoffFrames[4][6]='outbound' },
                        { $bad.late.handoffFrames=@() }, { foreach ($f in $bad.untaken.handoffFrames) { $f[8]=$false; $f[9]=$false } }, { $bad.inTime.drift=.05 }, { $bad.inTime.heldDebit=.03 },
                        { foreach ($k in 2,3) { $bad.late.handoffFrames[$k][8]=$false; $bad.late.handoffFrames[$k][9]=$false } }, { $bad.late.handoffEvents=@() },
                        { $bad.untaken.handoffFrames[2][2]=.05 }, { $bad.inTime.handoffFrames[1][4]=.04 },
                        { $bad.untaken.handoffEvents[3]=$bad.untaken.handoffEvents[3].Replace('at=0.0000,0.0000','at=0.0500,0.0000') },
                        { $bad.late.handoffEvents[3]=$bad.late.handoffEvents[3].Replace('|1.00000|4.00000|','|1.02000|3.98000|') },
                        { $bad.late.handoffEvents[6]=$bad.late.handoffEvents[6].Replace('UnitMoveTo#11','UnitMoveTo#99') },
                        { $bad.inTime.handoffEvents[6]=$bad.inTime.handoffEvents[6].Replace('UnitMoveTo#55','UnitMoveTo#11') },
                        { $bad.inTime.handoffEvents[5]='5|13|u1|1.00000|4.00000|expired' }, { $bad.untaken.outboundCommand=$null },
                        { $bad.inTime.handoffEvents[4]='4|13|u1|1.00000|4.00000|aim drawn neutral' }, { $bad.late.handoffEvents[5]='5|13|u1|1.00000|4.00000|cancelled: stopped' },
                        { foreach ($k in 2,3) { $bad.untaken.handoffEvents[$k]=$bad.untaken.handoffEvents[$k].Replace('at=0.0000,0.0000','at=0.0400,0.0000') } },
                        { foreach ($k in 2,3) { $bad.late.handoffEvents[$k]=$bad.late.handoffEvents[$k].Replace('|1.00000|4.00000|','|1.03000|3.97000|') } },
                        { $bad.inTime.outboundCommand='UnitMoveTo#99' }, { $bad.inTime.handoffEvents[4]=$bad.inTime.handoffEvents[4].Replace('cmd=UnitMoveTo#11','cmd=UnitMoveTo#99') },
                        { $bad.inTime.handoffEvents[4]=$bad.inTime.handoffEvents[4].Replace('stopped=1','stopped=0') }, { $bad.untaken.handoffEvents[3]=$bad.untaken.handoffEvents[3].Replace('cmd=UnitMoveTo#11','cmd=UnitMoveTo#12') },
                        { $bad.late.handoffEvents[1]=$bad.late.handoffEvents[1].Replace('cmd=UnitMoveTo#11','cmd=UnitMoveTo#12') },
                        { $bad.inTime.handoffEvents[4]=$bad.inTime.handoffEvents[4].Replace('moving=0','moving=1') },
                        { $bad.inTime.handoffEvents[6]=$bad.inTime.handoffEvents[6].Replace('at=-0.1000,0.0000','at=0.1000,0.0000') },
                        { $bad.late.handoffEvents[6]=$bad.late.handoffEvents[6].Replace('at=0.1000,0.0000','at=-0.1000,0.0000') },
                        # Pro F2 (2026-12-28): the in-time climbing return is judged against its commit event: a 4.00 m commitment with a
                        # 4.05 m preview and a 4.05 m debit, a check committed with the pilot off, a missing or invalid cost; an expired click
                        # never commits a return.
                        { $bad.inTime.handoffEvents[5]=$bad.inTime.handoffEvents[5].Replace('cost=4.0500','cost=4.0000') },
                        { $bad.inTime.handoffEvents[5]=$bad.inTime.handoffEvents[5].Replace('dc=none','dc=20') },
                        { $bad.inTime.handoffEvents[5]=$bad.inTime.handoffEvents[5].Replace('|dc=none','') },
                        { $bad.inTime.handoffEvents[5]=$bad.inTime.handoffEvents[5].Replace('cost=4.0500|','') },
                        { $bad.inTime.handoffEvents[5]=$bad.inTime.handoffEvents[5].Replace('cost=4.0500','cost=-1.0000') },
                        { $bad.late.handoffEvents[4]='4|13|u1|1.00000|4.00000|commit cost=4.0500|dc=none|frame=13|unit=u1|serial=1|speed=3.0480|move=UnitMoveTo#55' },
                        { $bad.untaken.handoffEvents[4]='4|13|u1|1.00000|4.00000|commit cost=4.0500|dc=none|frame=13|unit=u1|serial=1|speed=3.0480|move=UnitMoveTo#55' })) {
                        $bad = $row | ConvertTo-Json -Depth 8 | ConvertFrom-Json
                        & $change
                        Assert-That (@(Get-DirectMovementProblems $scenario $bad).Count -gt 0) "accepted $change"
                    }
                }
                if ($pilot) {
                    $bent = $row | ConvertTo-Json -Depth 10 | ConvertFrom-Json
                    foreach ($frame in @($bent.moving.budget.swap,$bent.moving.budget.end) + $bent.moving.travel) {
                        $frame.bends=1.524
                        $frame.balance-=1.524/6
                    }
                    $bent.moving.quoted+=1.524
                    $bent.moving.budget.chargedMetres+=1.524
                    $bent.moving.budget.expectedMetres+=1.524
                    Assert-That (@(Get-DirectMovementProblems $scenario $bent).Count -eq 0) 'one bend at handoff counted twice'
                }
                foreach ($change in @({ $bad.charges[2].settlements = 2 }, { $bad.charges[0].rolled++ },
                    { $bad.reverse.oldActive=$false }, { $bad.reverse.shortOfOld=0 }, { $bad.reverse.earlyRolls=1 },
                    { $bad.reverse.request.delay=0 }, { $bad.reverse.confirm.advance=.05 }, { $bad.reverse.orders=3 },
                    { $bad.reverse.heldDebit=.02 }, { $bad.reverse.rolls++ }, { $bad.reverse.returnFees+=1.524 },
                    { if (!$spell) { $bad.low.left+=.2 } else { $bad.moving.budget.end=$null } },
                    { if (!$spell) { $bad.low.external=.2 } else { $bad.moving.budget.swap.turn++ } },
                    { if (!$spell) { $bad.low.path[1].height=.2 } else { $bad.moving.budget.end.speed++ } },
                    { $bad.reverse.approved=$bad.reverse.first }, { $bad.reverse.returnWalk+=.25; $bad.reverse.charged+=.25 }, { $bad.reverse.stopAllowance=0 },
                    { $bad.moving.first = 0 }, { $bad.moving.exact=$false }, { $bad.moving.handoff=4.5 },
                    { $bad.moving.verticalPaid=6 }, { $bad.moving.settlements=2 }, { $bad.moving.redirectRolls=2 },
                    { $bad.moving.budget.end.balance=5.5 }, { $bad.moving.budget.end.balance=4.4 },
                    { $bad.moving.budget.end=$null }, { $bad.moving.budget.end.turn++ }, { $bad.moving.budget.end.moved=0 },
                    { $bad.moving.budget.swap.source='two' }, { $bad.moving.travel[1].speed=3 }, { $bad.moving.travel[1].flight++ },
                    { $bad.moving.budget.swap.moved=0 }, { $bad.moving.budget.external=.2 }, { $bad.moving.budget.end.bends+=1.524 },
                    { $bad.moving.budget.start.frame=2 }, { $bad.moving.travel[1].balance=5.6 }, { $bad.moving.quoted=4 },
                    { $bad.moving.travel[1].height=4.5 }, { $bad.moving.sameSource=$false }, { $bad.moving.withheld=0 },
                    { if ($pilot) { $bad.moving.releasedHeight=$bad.moving.delayHeight } else { $bad.moving.releasedHeight=$bad.moving.delayHeight+.1 } },
                    { if (!$spell) { $bad.moving.orders=3 } elseif ($pilot) { $bad.moving.loss.paid=.01 } else { $bad.moving.loss.finalPaid=1 } },
                    { if (!$spell) { $bad.moving.settlements=0 } elseif ($pilot) { $bad.moving.loss.peak=.5 } else { $bad.moving.loss.click=$null } },
                    { if ($pilot) { $bad.moving.previews=0 } else { $bad.moving.keys[1].message='earlier' } },
                    { if ($pilot) { $bad.moving.miss=2 } else { $bad.moving.keys[2].paid=2 } },
                    { $bad.charges[1].before++ }, { $bad.charges[2].after-- }, { $bad.charges[0].sameTurn = $false })) {
                    $bad = $row | ConvertTo-Json -Depth 8 | ConvertFrom-Json
                    & $change
                    Assert-That (@(Get-DirectMovementProblems $scenario $bad).Count -gt 0) "accepted $change"
                }
            }
        }
    }

    Test-Case 'Sprint 15 replays the pointer, sweep, fractional orders, stop height and touchdown measurements' {
        param($lab)
        function New-DirectFrame($i,$h) {
            [pscustomobject]@{ frame = $i; height = $h; owner = $h; view = $h; entity = $h; drift = 0 }
        }
        $row = [pscustomobject]@{ red = 0; pendingCaptions = 0; sweepSearches = 0; afterPause = 0; ordersDuringDrag = 0
            pointerTicksSuppressed = 0; bytes = 600; sweepBytes = 400; verticalBytes = 100; pointerEntries = 10; pointerBodies = 10; downClaimed = $false
            orders = 2; legAtReversal = 1; outbound = 2; returnMiss = .3; rise = @((New-DirectFrame 1 .25),(New-DirectFrame 2 .5))
        nativeLevel = [pscustomobject]@{ optionsOff=$true; native=$true; held=$true; groundMoveMark=$false; groundClickMark=$false
            orders=0; searches=0; marks=1; bytes=44; pausedOrders=0; pausedSearches=0; returnOrders=1; returnSearches=1
            outbound=1.8; miss=.3; pauseDrift=0; before=.5; after=.5; lines=@(24,2,24,0,0,2,.05,4,2,.5,4,2,.05,4,2,.5,4) }
            previews = 0; executionSearches = 2
            below = [pscustomobject]@{ pixels = 3; pressed = $true; released = $true; drag = $false; box = $false; beforeRelease = 0; held = 0; orders = 1 }
            above = [pscustomobject]@{ pixels = 5; pressed = $true; released = $true; drag = $true; box = $false; beforeRelease = 0; held = 0; orders = 0; changedSelection = $true; pending = $false }
            recognition = @('stop','walk','acquire' | ForEach-Object { [pscustomobject]@{action=$_;before=$false;release=$true;hidden=3;activated=$true
                pending=$true;temporary=$true;restored=$true;elapsed=.2;clicks=1;submitted=0;height=0;settlements=0;miss=.1;distance=2.9
                launches=[int]($_ -eq 'acquire');peak=(.5*[int]($_ -eq 'acquire'));after=($_ -eq 'acquire');acquired=$true;grounded=$true;finished=$true} })
            wingsStop = @(0,1 | ForEach-Object { [pscustomobject]@{before=[bool]$_; after=[bool]$_; activationOwned=(!$_)
                grounded=$true; finished=$true; released=$true; submitted=1; clicks=1; height=0; settlements=0 } })
            redirects=[pscustomobject]@{hook=$true; continued=$true; waitingB=$true; waitingC=$true; settled=$true; paths=4; orders=2
                refused=1; progress=.45; generationB=3; generationC=4; miss=.2; height=.5; bytes=100; acceptedC='discarded=2'; afterReplay='discarded=4'}
            sweep = @(1..36 | ForEach-Object { [pscustomobject]@{ drawn = $true; label = ''; state = 'neutral'; searches = 0; guide = @(.28,1,.39,.5,.28,1,.39,.5,.018,.018) } }); vertical = @()
            landOn = @((New-DirectFrame 1 1.4),(New-DirectFrame 2 0)); landOff = @((New-DirectFrame 1 1.6),(New-DirectFrame 2 0)) }
        foreach ($option in $false,$true) {
            $from = .5
            foreach ($target in 1.37,2.65,4.2) {
                $endpoint = if ($target -gt 4) { 3.6 } else { $target }
                $row.vertical += [pscustomobject]@{ from = $from; destinations = $option; orders = 1; beforeClick = 0
                    plainFree = $true; ctrlFree = $true; pinned = $from; afterWheel = $from
                    searches = 0; ready = $target; final = $endpoint; atStop = $endpoint; pauseDrift = 0
                    samples = @((New-DirectFrame 1 ($from + .2)),(New-DirectFrame 2 $endpoint)) }
                $from = $endpoint
            }
        }
        $problems = @(Get-DirectMovementProblems 's15-direct-open' $row)
        Assert-That ($problems.Count -eq 0) "valid synthetic flight failed $problems"
        foreach ($change in @({ $bad.sweep[3].searches = 1 }, { $bad.pointerBodies = 0 }, { $bad.vertical[1].samples = @() },
            { $bad.recognition[0].peak=.1 }, { $bad.recognition[0].submitted=1 }, { $bad.recognition[1].after=$true },
            { $bad.recognition[1].distance=0 }, { $bad.recognition[2].launches=2 }, { $bad.recognition[2].restored=$false },
            { $bad.wingsStop[0].after=$true }, { $bad.wingsStop[1].after=$false }, { $bad.wingsStop[0].submitted=0 },
            { $bad.redirects.afterReplay='discarded=3' }, { $bad.redirects.progress=0 }, { $bad.redirects.generationC=3 },
            { $bad.redirects.orders=3 }, { $bad.redirects.continued=$false }, { $bad.redirects.miss=2 },
            { $bad.sweep[4].guide[0]=.86 }, { $bad.sweep[3].guide[9]=.06 }, { $bad.sweep[3].guide=$null },
            { $bad.vertical[4].plainFree=$false }, { $bad.vertical[2].ctrlFree=$false },
            { $bad.vertical[1].pinned=.5 }, { $bad.vertical[5].afterWheel=3.65 },
        { $bad.nativeLevel.groundMoveMark=$true }, { $bad.nativeLevel.held=$false }, { $bad.nativeLevel.pausedOrders=1 },
        { $bad.nativeLevel.lines[3]=4 }, { $bad.nativeLevel.lines[9]=.05 }, { $bad.nativeLevel.lines[14]=1 },
            { $bad.above.drag = $false }, { $bad.below.held = 1 }, { $bad.above.pending = $true }, { $bad.above.changedSelection = $false },
            { $bad.above.pixels = 3 }, { $bad.previews = 1 }, { $bad.executionSearches = 1 }, { $bad.sweep[3].state = 'allowed' },
            { $bad.vertical[2].pauseDrift = .02 }, { $bad.vertical[5].atStop = 4.2 }, { $bad.vertical[3].orders = 2 },
            { $bad.vertical[1].samples[1].view = 7 }, { $bad.landOn[-1].height = .5 }, { $bad.landOff = $null })) {
            $bad = $row | ConvertTo-Json -Depth 8 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-DirectMovementProblems 's15-direct-open' $bad).Count -gt 0) "accepted $change"
        }
    }

    Test-Case 'Sprint 15 rejects missing, immobile, duplicated or incorrectly copied formation members' {
        param($lab)
        $sample = [pscustomobject]@{ travel = @(1,2,3); misses = @(.1,.1,.1); walker = 0; selected = 3; legs = 2; orders = 4
                queuedA = 1; heldA = 1; queuedB = 2; editedB = 2.65
        pausedPending = $true; pausedReplacements = 0; pausedOrders = 0; pausedSearches = 0; pausedDrift = 0
            wings = 2.65; spell = 2.65; edited = 2.65; outboundWings = 1.37; outboundSpell = 3.50; bytes = 100 }
        $names = 'moving','selected','level','reverse','diagonal','redirect','single','stop','hover','land'
        $trail = @(for ($i=0; $i -lt 10; $i++) {
            $a = @(1.37,1.37,1.37,1.37,1.50,1.60,1.60,3.6,3.6,0)[$i]
            $b = @(3.5,3.5,3.5,3.5,3.4,3.3,3.3,3.3,3.3,3.3)[$i]
            $owned = if ($i -lt 9) { $a } else { $null }
            $selected = if ($i -ge 1 -and $i -le 5) { 'a','b','c' } else { 'a' }
            [pscustomobject]@{ stage=$names[$i]; frame=10*$i; clip=$i; legs=2; selected=@($selected)
                orders=@(0,0,2,4,6,8,8,9,9,9)[$i]
                positions=@([pscustomobject]@{id='a';height=$a;owner=$owned;x=$i;z=0},
                    [pscustomobject]@{id='b';height=$b;owner=$b;x=$i;z=1},
                    [pscustomobject]@{id='c';height=0;owner=$null;x=$i;z=2}) }
        })
        $row = [pscustomobject]@{ wings = 'a'; recipient = 'b'; caster = 'c'; wingSource = 'w'; spellSource = 'f'
            take=[pscustomobject]@{ box=$true; movingAtPress=$true; pressOrders=0; heldOrders=0; pendingAfterDrag=$false; dragOrders=0; bytes=100; frames=10; trail=$trail }
            effects = @('test|buff|c|5|290|True|False|True|True|instance'); off = $sample; on = $sample }
        $problems = @(Get-DirectMovementProblems 's15-formation-open' $row)
        Assert-That ($problems.Count -eq 0) "valid synthetic formation failed $problems"
        foreach ($change in @({ $bad.on.travel = @(1,2) }, { $bad.on.travel[2] = 0 }, { $bad.off.orders = 5 },
            { $bad.take.heldOrders=1 }, { $bad.take.pressOrders=1 }, { $bad.take.pendingAfterDrag=$true }, { $bad.take.movingAtPress=$false },
            { $bad.take.trail[2].positions[2].x=1 }, { $bad.take.trail[1].selected=@('a') }, { $bad.take.trail[3].orders=5 },
            { $bad.take.trail[0].positions[1].id='a' }, { $bad.take.box=$false }, { $bad.take.dragOrders=1 },
            { $bad.take.trail[8].positions[0].height=4 }, { $bad.take.trail[5].clip=1 }, { $bad.take.trail[9].positions[1].owner=$null },
            { $bad.off.heldA = 2 }, { $bad.on.queuedB = 1 }, { $bad.off.queuedA = 0 }, { $bad.on.editedB = 1.37 },
        { $bad.off.pausedReplacements = 1 }, { $bad.on.pausedPending = $false }, { $bad.on.pausedDrift = .002 },
        { $bad.on.pausedSearches = 1 }, { $bad.off.pausedOrders = 1 },
            { $bad.on.outboundSpell = 1.37 }, { $bad.wings = 'b' }, { $bad.off.spell = $null }, { $bad.effects = @() })) {
            $bad = $row | ConvertTo-Json -Depth 8 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-DirectMovementProblems 's15-formation-open' $bad).Count -gt 0) "accepted $change"
        }
    }

    Test-Case 'Sprint 15 verifies the fractional writer, separate cold input, the chandelier course and same-aisle retry' {
        param($lab)
        $seed = 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks'
        $id = '20261221T000000Z-s15-hover-write'
        Assert-TransferPair 's15-hover-write' '' $seed
        Assert-TransferPair 's15-hover-read' $id $seed
        Assert-That ('s15-hover-read' -cnotin $script:SaveWriters) 'cold input allowed a save'
        Assert-Throws { Assert-TransferPair 's15-hover-read' '20261221T000000Z-s12-indoor-write' $seed } 'writer' 'older writer'
        Assert-Throws { Assert-TransferPair 's15-hover-write' $id $seed } 'cannot take' 'reused writer'
        function New-HoverStep($from,$to) {
            $mid = ($from + $to)/2
            [pscustomobject]@{ orders=1; searches=0; from=$from; target=$to; end=$to
                samples=@([pscustomobject]@{frame=1;height=$mid;owner=$mid;view=$mid;entity=$mid;drift=0},
                    [pscustomobject]@{frame=2;height=$to;owner=$to;view=$to;entity=$to;drift=0}) }
        }
        $at = [pscustomobject]@{ unit='a'; active='BuffWingsDraconicRed'; owned=1.37; carrier=1.37
            heightBits=[BitConverter]::ToInt32([BitConverter]::GetBytes([single]1.37),0) }
        $w = [pscustomobject]@{ requests=1; prepared=1; denied=0; before=$at; after=$at; fraction=(New-HoverStep .5 1.37)
            archive=[pscustomobject]@{ file='Manual_2_FLIGHT_S15_HOVER.zks'; sha256=('a'*64) } }
        $r = [pscustomobject]@{ requests=0; prepared=0; denied=0; first=$at; idle=$at; high=(New-HoverStep 1.37 5.5); low=(New-HoverStep 1.16 .5)
            blocked=[pscustomobject]@{red=$false;reason='Flight Tester|Diagonal|following the planned course.';notice='Flight Tester descends here to 1.16 m to pass the low passage.';orders=1;previews=0;rolls=0;paths=1;height=1.16;passageHeight=1.16;lowest=1.16;rest=.2;stage='done'}
            airMove=[pscustomobject]@{unit='a';distance=6;endError=.01;finished=$true;ordersSinceClick=1;owned=.5}
            passage=[pscustomobject]@{continuous=$true;nearLight=1;peak=.04;corrected=.02;offset=.1}
            landed=[pscustomobject]@{carrier=0}
            walk=[pscustomobject]@{unit='a';distance=1.5;endError=.02;finished=$true;carrier=0} }
        $problems = @(Get-DirectMovementProblems 's15-hover-write' $w) + @(Get-DirectMovementProblems 's15-hover-read' $r)
        Assert-That ($problems.Count -eq 0) "valid synthetic save chain failed $problems"
        $w.after = $null
        Assert-That (@(Get-DirectMovementProblems 's15-hover-write' $w).Count -gt 0) 'missing writer state'
        foreach ($change in @({ $bad.first.owned=1.5 }, { $bad.idle.heightBits++ }, { $bad.high.orders=2 }, { $bad.blocked.red=$true },
            { $bad.blocked.lowest=1.5 }, { $bad.blocked.stage='dropped: the flight was stopped' }, { $bad.airMove.distance=.1 },
            { $bad.low.samples=@() }, { $bad.passage.nearLight=0 }, { $bad.walk.carrier=.5 }, { $bad.requests=1 })) {
            $bad = $r | ConvertTo-Json -Depth 9 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-DirectMovementProblems 's15-hover-read' $bad).Count -gt 0) "accepted $change"
        }
    }

    Test-Case 'Sprint 17 save trials: fixed pairs, their archives and their own records' {
        param($lab)
        $seed = 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks'
        foreach ($kind in @('passage', 'teleport', 'fight')) {
            $id = "20261227T000000Z-s17-save-$kind-write"
            Assert-TransferPair "s17-save-$kind-write" '' $seed
            Assert-TransferPair "s17-save-$kind-read" $id $seed
            Assert-That ("s17-save-$kind-read" -cnotin $script:SaveWriters) 'cold input allowed a save'
            Assert-Throws { Assert-TransferPair "s17-save-$kind-read" '20261227T000000Z-s15-hover-write' $seed } 'writer' 'another writer'
            Assert-Throws { Assert-TransferPair "s17-save-$kind-write" $id $seed } 'cannot take' 'reused writer'
        }
        Assert-TransferPair 's17-save-motion-write' '' $seed
        Assert-That ('s17-save-motion-read' -cnotin $script:SaveTrials) 'the motion writer has no reader'
        function New-At([double] $h, [double] $support) {
            [pscustomobject]@{ unit='a'; ok=$true; owned=$h; x=1.0; z=2.0; support=$support; heightBits=[BitConverter]::ToInt32([BitConverter]::GetBytes([single]$h),0) }
        }
        $probes = @('climbing','travelling','descending','landing') | ForEach-Object { [pscustomobject]@{ state=$_; probes=1; message='Flight Tester is flying. Stop on clear ground and land before saving.' } }
        $writers = @{
            's17-save-motion-write' = [pscustomobject]@{ requests=1; prepared=1; denied=0; savedHeight=.5; before=(New-At .5 0); after=(New-At .5 0); probes=$probes
                archive=[pscustomobject]@{ file='Manual_2_FLIGHT_S17_REST.zks' } }
            's17-save-passage-write' = [pscustomobject]@{ requests=1; prepared=1; denied=0; savedHeight=1.344; before=(New-At 1.344 0); after=(New-At 1.344 0)
                passage=[pscustomobject]@{ committed=1; offStep=.156; lowest=1.08; rest=.1; final=1.344 }; archive=[pscustomobject]@{ file='Manual_2_FLIGHT_S17_PASSAGE.zks' } }
            's17-save-teleport-write' = [pscustomobject]@{ requests=1; prepared=1; denied=0; savedHeight=2.0; before=(New-At 2 3); after=(New-At 2 3)
                teleport=[pscustomobject]@{ casts=1; floorDelta=1.2; owned=2.0; fromFloor=1.8; toFloor=3.0; arrivalSupport=3.0 }; archive=[pscustomobject]@{ file='Manual_2_FLIGHT_S17_TELEPORT.zks' } }
            's17-save-fight-write' = [pscustomobject]@{ requests=1; prepared=1; denied=0; savedHeight=1.5; before=(New-At 1.5 0); after=(New-At 1.5 0)
                fight=[pscustomobject]@{ inCombat=$true; turnBased=$false; saveAllowed=$false; foes=1 }; archive=[pscustomobject]@{ file='Manual_2_FLIGHT_S17_FIGHT.zks' } }
        }
        foreach ($name in $writers.Keys) {
            $problems = @(Get-S17SaveProblems $name $writers[$name])
            Assert-That ($problems.Count -eq 0) "valid $name failed: $problems"
        }
        $reader = [pscustomobject]@{ requests=0; prepared=0; denied=0; first=(New-At 1.344 0); idle=(New-At 1.344 0); restored=[pscustomobject]@{ inCombat=$false }
            landed=[pscustomobject]@{ ok=$true; x=1.01; z=2.0; support=.01 } }
        Assert-That (@(Get-S17SaveProblems 's17-save-passage-read' $reader).Count -eq 0) 'valid reader failed'
        # A trial that stopped early (no counts, no snapshots) is a list of problems, never an exception (s17-s2a).
        Assert-That (@(Get-S17SaveProblems 's17-save-motion-write' ([pscustomobject]@{ writer=''; probes=@() })).Count -gt 0) 'accepted an early stop'
        Assert-That (@(Get-S17SaveProblems 's17-save-passage-read' ([pscustomobject]@{ writer='x' })).Count -gt 0) 'accepted an empty reader'
        foreach ($change in @({ $bad.probes = @($bad.probes[0..2]) }, { $bad.probes[1].message = 'Saved.' }, { $bad.probes[2].probes = 0 },
            { $bad.after.heightBits++ }, { $bad.savedHeight = 1.0 }, { $bad.archive.file = 'Manual_2_FLIGHT_S15_HOVER.zks' }, { $bad.requests = 0 })) {
            $bad = $writers['s17-save-motion-write'] | ConvertTo-Json -Depth 9 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-S17SaveProblems 's17-save-motion-write' $bad).Count -gt 0) "accepted $change"
        }
        foreach ($change in @({ $bad.passage.offStep = 0 }, { $bad.passage.committed = 0 })) {
            $bad = $writers['s17-save-passage-write'] | ConvertTo-Json -Depth 9 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-S17SaveProblems 's17-save-passage-write' $bad).Count -gt 0) "accepted $change"
        }
        $bad = $writers['s17-save-teleport-write'] | ConvertTo-Json -Depth 9 | ConvertFrom-Json; $bad.teleport.floorDelta = .2
        Assert-That (@(Get-S17SaveProblems 's17-save-teleport-write' $bad).Count -gt 0) 'accepted the same floor'
        # R13-F4: the target on another level, but the arrival and the save (and so a faithful reload) on the original level.
        $bad = $writers['s17-save-teleport-write'] | ConvertTo-Json -Depth 9 | ConvertFrom-Json
        $bad.before.support = 1.8; $bad.after.support = 1.8; $bad.teleport.arrivalSupport = 1.8
        Assert-That (@(Get-S17SaveProblems 's17-save-teleport-write' $bad).Count -gt 0) 'accepted a target floor never reached'
        $bad = $writers['s17-save-teleport-write'] | ConvertTo-Json -Depth 9 | ConvertFrom-Json; $bad.teleport.arrivalSupport = 1.8
        Assert-That (@(Get-S17SaveProblems 's17-save-teleport-write' $bad).Count -gt 0) 'accepted an arrival on the start floor'
        # A record before the arrival field: its arrival point and height above the floor are the witness (R13-F4, round 15).
        $old = $writers['s17-save-teleport-write'] | ConvertTo-Json -Depth 9 | ConvertFrom-Json; $old.teleport.PSObject.Properties.Remove('arrivalSupport')
        $old.teleport | Add-Member -NotePropertyName arrived -NotePropertyValue @(1.0, 5.0, 2.0); $old.teleport | Add-Member -NotePropertyName aboveFloor -NotePropertyValue 2.0
        Assert-That (@(Get-S17SaveProblems 's17-save-teleport-write' $old).Count -eq 0) 'a legacy record whose arrival point gives the reached floor failed'
        $old.teleport.arrived = @(1.0, 3.8, 2.0)
        Assert-That (@(Get-S17SaveProblems 's17-save-teleport-write' $old).Count -gt 0) 'a legacy arrival on the start floor earned arrival credit'
        $old.teleport.PSObject.Properties.Remove('arrived')
        Assert-That (@(Get-S17SaveProblems 's17-save-teleport-write' $old).Count -gt 0) 'a record with no arrival witness passed'
        $bad = $writers['s17-save-fight-write'] | ConvertTo-Json -Depth 9 | ConvertFrom-Json; $bad.fight.saveAllowed = $true
        Assert-That (@(Get-S17SaveProblems 's17-save-fight-write' $bad).Count -gt 0) 'accepted a save allowed in combat'
        foreach ($change in @({ $bad.landed.support = 3.0 }, { $bad.restored.inCombat = $true }, { $bad.idle.heightBits++ }, { $bad.landed.ok = $false }, { $bad.requests = 1 })) {
            $bad = $reader | ConvertTo-Json -Depth 9 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-S17SaveProblems 's17-save-passage-read' $bad).Count -gt 0) "accepted $change"
        }
    }

    Test-Case 'Sprint 20 walking save: its fixed pair, its own record and the walked-segment position' {
        param($lab)
        $seed = 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks'
        $id = '20261230T000000Z-s20-save-walk-write'
        Assert-TransferPair 's20-save-walk-write' '' $seed
        Assert-TransferPair 's20-save-walk-read' $id $seed
        Assert-That ('s20-save-walk-read' -cnotin $script:SaveWriters) 'cold input allowed a save'
        Assert-Throws { Assert-TransferPair 's20-save-walk-read' '20261227T000000Z-s17-save-passage-write' $seed } 'writer' 'another writer'
        Assert-Throws { Assert-TransferPair 's20-save-walk-write' $id $seed } 'cannot take' 'reused writer'
        function New-Walk([double] $x, [double] $z) {
            [pscustomobject]@{ unit='a'; area='t'; surface='floor'; scene='s'; ok=$false; groundedWalking=$true; owned=$null; carrier=0.0; x=$x; z=$z; support=0.0 }
        }
        $writer = [pscustomobject]@{ requests=1; prepared=1; denied=0; savedHeight=0.0; before=(New-Walk 1.0 2.0); after=(New-Walk 1.0 3.5)
            walk=[pscustomobject]@{ landings=1; sameMove=$true; moving=$true; owned=0 }; archive=[pscustomobject]@{ file='Manual_2_FLIGHT_S20_WALK.zks' } }
        $problems = @(Get-S20SaveProblems 's20-save-walk-write' $writer)
        Assert-That ($problems.Count -eq 0) "valid walking writer failed: $problems"
        foreach ($change in @({ $bad.walk.landings = 0 }, { $bad.walk.sameMove = $false }, { $bad.walk.owned = 1 }, { $bad.before.groundedWalking = $false },
            { $bad.before.owned = 1.1 }, { $bad | Add-Member -NotePropertyName airborneDuringSave -NotePropertyValue 900 }, { $bad.archive.file = 'Manual_2_FLIGHT_S17_PASSAGE.zks' },
            { $bad.requests = 0 })) {
            $bad = $writer | ConvertTo-Json -Depth 9 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-S20SaveProblems 's20-save-walk-write' $bad).Count -gt 0) "accepted $change"
        }
        $still = [pscustomobject]@{ ok=$true }
        $reader = [pscustomobject]@{ requests=0; prepared=0; denied=0; first=$still; idle=$still; still=$still
            restored=[pscustomobject]@{ owned=$null; ownedCount=0; legs=0; moving=$false; commands=@(); tracked='none'; heldNow='' }
            newMove=[pscustomobject]@{ moved=2.0; toTarget=.1 }; takeoff=[pscustomobject]@{ accepted=$true } }
        Assert-That (@(Get-S20SaveProblems 's20-save-walk-read' $reader).Count -eq 0) 'valid walking reader failed'
        Assert-That (@(Get-S20SaveProblems 's20-save-walk-read' ([pscustomobject]@{ writer='x' })).Count -gt 0) 'accepted an empty reader'
        foreach ($change in @({ $bad.restored.commands = @('UnitMoveTo') }, { $bad.restored.moving = $true }, { $bad.restored.tracked = 'UnitMoveTo#1 current' },
            { $bad.restored.heldNow = 'Flight Tester landing move UnitMoveTo#1' }, { $bad.restored.owned = .5 }, { $bad.still.ok = $false }, { $bad.newMove.moved = .2 },
            { $bad.takeoff.accepted = $false }, { $bad.requests = 1 })) {
            $bad = $reader | ConvertTo-Json -Depth 9 | ConvertFrom-Json
            & $change
            Assert-That (@(Get-S20SaveProblems 's20-save-walk-read' $bad).Count -gt 0) "accepted $change"
        }
        # The reader on the walked segment from the snapshot before the request to the one after the archive settled.
        Assert-WalkPosition (New-Walk 1.0 2.0) (New-Walk 1.0 3.5) (New-Walk 1.05 2.8)
        Assert-Throws { Assert-WalkPosition (New-Walk 1.0 2.0) (New-Walk 1.0 3.5) (New-Walk 1.2 2.8) } 'off the saved walk' 'off the segment'
        Assert-Throws { Assert-WalkPosition (New-Walk 1.0 2.0) (New-Walk 1.0 3.5) (New-Walk 1.0 4.0) } 'off the saved walk' 'past its end'
        $air = New-Walk 1.0 2.8; $air.owned = .5
        Assert-Throws { Assert-WalkPosition (New-Walk 1.0 2.0) (New-Walk 1.0 3.5) $air } 'grounded' 'airborne after the load'
        $other = New-Walk 1.0 2.8; $other.area = 'u'
        Assert-Throws { Assert-WalkPosition (New-Walk 1.0 2.0) (New-Walk 1.0 3.5) $other } 'identity' 'another area'
        Assert-Throws { Assert-WalkPosition (New-Walk 1.0 2.0) $null (New-Walk 1.0 2.0) } 'settled walk' 'no snapshot after'
    }

    Test-Case 'Sprint 15 shared saves keep recipient identity, spent slots and the right survivor across process boundaries' {
        param($lab)
        $seed = 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks'
        $pair = '20261221T000000Z-s15-mass-pair-write'
        $one = '20261221T000001Z-s15-mass-one-write'
        Assert-Throws { Assert-TransferPair 's15-mass-one-read' $pair $seed } 'writer' 'pre-dispel archive'
        Assert-Throws { Assert-TransferPair 's15-mass-pair-read' $one $seed } 'writer' 'post-dispel archive'
        Assert-That ('s15-mass-pair-read' -cnotin $script:SaveWriters -and 's15-mass-one-read' -cnotin $script:SaveWriters) 'unbounded save'
        function New-SharedRow($id,$height,$serial) {
            $bits = if ($height) { [BitConverter]::ToInt32([BitConverter]::GetBytes([single]$height),0) }
            $state = [pscustomobject]@{ unit=$id; heightBits=$bits; owned=$null; carrier=$height
                mass=[pscustomobject]@{instance=0;bound=0;owner=$null;caster=$null;level=$null;ability=$null;buff=$null;end=$null;admitted=$false;bar=$null}
                archive=[pscustomobject]@{ units=@([pscustomobject]@{unit=$id;flyHeight=0}); effects=@(); spellbook=$null } }
            if (!$height) { return $state }
            $state.owned = $height
            $book = [pscustomobject]@{owner='wizard';known=1;slots=1;available=0}
            $state.archive.spellbook = $book
            $state.archive.effects = @([pscustomobject]@{reference="ref-$id";ability=$ability;caster='wizard';casterLevel=13})
            $state.mass = [pscustomobject]@{ instance=$serial;bound=$serial;owner=$id;caster='wizard';level=13;ability=$ability;buff=$buff
                end=78001000000L;clock=1000000;seconds=7800;admitted=$true;bar='9|Fly|desc|True';book=$book }
            return $state
        }
        foreach ($provider in $false,$true) {
            $ability = if ($provider) { 'fc8b00640b5d409abce2f12678e9a9ac' } else { 'e0b0e5601bd3402fb2025ba9935c2fb6' }
            $buff = if ($provider) { 'bc91b41bb7ff4e7b886dc96c171dd5fb' } else { '4b06cfe9f2484ec0973658834ffd4a2c' }
            $a = New-SharedRow 'a' 1.5 17
            $b = New-SharedRow 'b' 3.5 18
            $ground = New-SharedRow 'a' 0 0
            $c = [pscustomobject]@{ actors=@('a','b'); recipients=@([pscustomobject]@{id='a';instance=17;end=$a.mass.end;caster='wizard'},
                [pscustomobject]@{id='b';instance=18;end=$b.mass.end;caster='wizard'}) }
            $w = [pscustomobject]@{ writer='';before=$a;after=$a;other=$b;afterOther=$b }
            Assert-SharedSave 's15-mass-pair-write' $w $provider $c
            $a2 = New-SharedRow 'a' 1.5 41
            $b2 = New-SharedRow 'b' 3.5 42
            Assert-SharedTransfer $a $a2
            Assert-SharedTransfer $b $b2
            $moves = @([pscustomobject]@{id='a';bound=41;from=1.5;arrival=1.5;other=3.5;metres=2;miss=.1;walk=1.5;land='0|Land|ok';bar='9|Fly|desc|False'},
                [pscustomobject]@{id='b';bound=42;from=3.5;arrival=3.5;other=0;metres=2;miss=.1;walk=1.5;land='0|Land|ok';bar='9|Fly|desc|False'})
            $r = [pscustomobject]@{ writer=$pair;first=$a2;companion=$b2;moves=$moves }
            Assert-SharedSave 's15-mass-pair-read' $r $provider $null
            $rule = [pscustomobject]@{success=$true;resolved=$true;target='a';initiator='wizard';instance=41}
            $cut = [pscustomobject]@{writer=$pair;first=$a2;companion=$b2;before=$ground;after=$ground;other=$b2;afterOther=$b2
                diceInstalled=$true; forced=2; attempts=@([pscustomobject]@{boundRule=$rule})}
            Assert-SharedSave 's15-mass-one-write' $cut $provider $null
            $last = [pscustomobject]@{writer=$one;first=$ground;companion=$b2;moves=@($moves[1])}
            Assert-SharedSave 's15-mass-one-read' $last $provider $null
            foreach ($change in @({ $bad.first.mass.owner='b' }, { $bad.first.mass.ability='wrong' }, { $bad.first.mass.book.available=1 },
                { $bad.first.mass.end++ ; $bad.first.mass.seconds=300 }, { $bad.companion.archive.effects[0].reference='ref-a' },
                { $bad.companion.owned=1.5 }, { $bad.moves[0].metres=0 }, { $bad.moves[0].other=0 }, { $bad.moves[1].bound=41 })) {
                $bad = $r | ConvertTo-Json -Depth 10 | ConvertFrom-Json
                & $change
                Assert-Throws { Assert-SharedSave 's15-mass-pair-read' $bad $provider $null } '.' "accepted $change"
            }
            $rule.target = 'b'
            Assert-Throws { Assert-SharedSave 's15-mass-one-write' $cut $provider $null } 'dispel' 'wrong dispel target'
            $last.first = $a2
            Assert-Throws { Assert-SharedSave 's15-mass-one-read' $last $provider $null } 'recipient' 'effect returned'
            $b2.archive.effects[0].reference = 'other-ref'
            Assert-Throws { Assert-SharedTransfer $b $b2 } 'references' 'reference changed'
        }
    }

    Test-Case 'the wrong-icon verdict (Pro''s W1) reads each climb''s heights, arrival, click and source, not only the labels' {
        param($lab)
        # The positive fixtures are the scenario's native records on Stage D's final build, both stacks
        # (tests/runtime/fixtures/s13d-w1), sanitized as the other Sprint 13 fixtures are.
        $dir = Join-Path $PSScriptRoot 'fixtures/s13d-w1'
        function Load([string] $Name) { return Get-Content -Raw -LiteralPath (Join-Path $dir "$Name.json") | ConvertFrom-Json }
        $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        $names = @(Get-ChildItem -LiteralPath $dir -Filter '*.json' | ForEach-Object { $_.BaseName })
        Assert-That ($names.Count -eq 2) "expected the wrong-icon records of both stacks, found $($names.Count)"
        foreach ($name in $names) {
            $r = Load $name
            $r | Add-Member -NotePropertyName isolation -NotePropertyValue $isolation -Force
            $v = Get-RunVerdict ([string] $r.scenario) $r ([pscustomobject]@{ contention = $null; exit_code = 0; terminated = $false }) ([pscustomobject]@{ clean = $true })
            Assert-That ($v.passed) "the native record $name failed the verdict: $($v.problems -join '; ')"
            $ok = @(Get-FlyWrongIconProblems (Get-StageRecord $r 'fly-wrong-icon') ($name -clike '*.cotw'))
            Assert-That ($ok.Count -eq 0) "the native record $name failed the wrong-icon verdict: $($ok -join '; ')"
        }
        function Good { Get-StageRecord (Load 's13-fly-wrong-icon-open.solo') 'fly-wrong-icon' }
        $mutations = @(
            @{ name = 'a wrong press that froze the climb'; edit = { param($r) $r.wingsPressedDuringSpellClimb.heightAtArrival = 2.5; $r.wingsPressedDuringSpellClimb.heightAfter = 2.5 } },
            @{ name = 'a wrong press whose arrival was the held one'; edit = { param($r) $r.flyPressedDuringWingsClimb.lastOrder = 'arrived while a press on the Wings action held the height' } },
            @{ name = 'a wrong click refused as a held change'; edit = { param($r) $r.flyPressedDuringWingsClimb.heldChangeRefusals = 1 } },
            @{ name = 'a wrong click that landed the flight'; edit = { param($r) $r.wingsPressedDuringSpellClimb.heightAfter = $null } },
            @{ name = 'a wrong click on the wrong source'; edit = { param($r) $r.flyPressedDuringWingsClimb.sourceAfter = 'KingmakerFlightFlyBuff#1' } },
            @{ name = 'no uninterrupted climb'; edit = { param($r) $r.spellUninterrupted.heightAtArrival = $null } },
            @{ name = 'a press never made'; edit = { param($r) $r.wingsPressedDuringSpellClimb.pressed = $false } },
            @{ name = 'a right press that did not hold'; edit = { param($r) $r.flyPressedDuringSpellClimb.heightAtArrival = 4.5 } },
            @{ name = 'a Fly command press reported as the Wings action''s'; edit = { param($r) $r.flyPressedDuringSpellClimb.lastOrder = 'Flight Tester|Diagonal|arrived while a press on the Wings action held the height; the height reached stands (2.5 m).' } },
            @{ name = 'a right press that did not land'; edit = { param($r) $r.flyPressedDuringSpellClimb.flyClick = 'Flight Tester|Refuse|x'; $r.flyPressedDuringSpellClimb.heightAfter = 2.5 } },
            # Round 4 (Codex R2-F1 of stage D): each climb's own commit, source token and arrival, never superseded.
            @{ name = 'an uninterrupted climb whose last order was an interruption'; edit = { param($r) $r.spellUninterrupted.lastOrder = 'Flight Tester|Diagonal|the order was stopped; the rest of the flight was not made (the height reached stands).' } },
            @{ name = 'a superseded climb'; edit = { param($r) $r.wingsUninterrupted.superseded = 1 } },
            @{ name = 'a climb with no commit'; edit = { param($r) $r.wingsPressedDuringSpellClimb.commit.committed = 0 } },
            @{ name = 'a climb on a malformed source token'; edit = { param($r) $r.spellUninterrupted.flightSource = 'KingmakerFlightFlyBuff#'; $r.spellUninterrupted.sourceAfter = 'KingmakerFlightFlyBuff#' } },
            @{ name = 'the other stack''s cast'; edit = { param($r) $r.cast.effects = @(($r.cast.effects[0] -replace '\AFlight\|KingmakerFlightFlyBuff', 'CallOfTheWild|FlyBuff')) } }
        )
        foreach ($m in $mutations) {
            $r = Good
            & $m.edit $r
            Assert-That (@(Get-FlyWrongIconProblems $r).Count -gt 0) "$($m.name) passed the verdict"
        }
        Assert-That (@(Get-FlyWrongIconProblems $null).Count -gt 0) 'a missing record passed the verdict'
        Assert-That (@(Get-FlyWrongIconProblems (Good) $true).Count -gt 0) 'Flight alone''s record judged as Call of the Wild''s passed the verdict'
        Assert-That (@(Get-FlyWrongIconProblems (Get-StageRecord (Load 's13-fly-wrong-icon-open.cotw') 'fly-wrong-icon') $false).Count -gt 0) 'Call of the Wild''s record judged as Flight alone''s passed the verdict'
    }

    Test-Case 'learned characters can only cross builds or gain a provider on the two designated read-only routes' {
        Assert-That ('s13-learn-absent-reload' -cin $script:FlightAbsentTrials -and 's13-learn-absent-reload' -cnotin $script:SaveWriters -and
            $script:SaveReaders['s13-learn-absent-reload'] -ceq 's13-learn-absent-write') 'cold provider-only reload received the wrong stack, save or permission'
        $id = '20261220T054015Z-s13-learn-write'
        $proof = @{ summary = '0fa4a593f2b629f72c62744bc80feaa056ff9da2902a47d9cecebe83c97a3656'; sha256 = 'dc2b85fbf3dd4cdcad105407f873b5be31e111cb289dbd322a48b74233de63ee' }
        $build = @{commit='current'}
        $prior = Get-LearningProducer 's13-learn-upgrade' $id $proof $build @()
        Assert-That ($prior.build.commit -ceq '0d76b141b146c1e495d6ebcd18fb7e5c774d0728') 'upgrade build not pinned'
        Assert-Throws { Get-LearningProducer 's13-learn-upgrade' $id $proof $build @('CallOfTheWild') } 'frozen' 'upgrade wrong stack'
        $proof.sha256 = 'wrong'
        Assert-Throws { Get-LearningProducer 's13-learn-upgrade' $id $proof $build @() } 'frozen' 'upgrade wrong archive'
        Assert-Throws { Get-LearningProducer 's13-learn-added' $id $proof $build @() } 'provider' 'added missing provider'
        $add = Get-LearningProducer 's13-learn-added' $id $proof $build @('CallOfTheWild')
        Assert-That ($add.roster.Count -eq 0 -and $add.build.commit -ceq 'current') 'added must use the current solo writer'
        foreach ($sc in 's13-air-practice','s13-learn-read','s13-air-read','s13-learn-return') {
            $same = Get-LearningProducer $sc $id $proof $build @('CallOfTheWild')
            Assert-That ($same.roster.Count -eq 1 -and $same.build.commit -ceq 'current') 'standard transfer changed'
        }
        foreach ($sc in 's13-learn-added','s13-learn-upgrade') {
            Assert-That ($sc -cnotin $script:SaveWriters -and $script:SaveReaders[$sc] -ceq 's13-learn-write') 'reader gained save permission'
        }
    }

    Test-Case 'a later provider cannot consume the same book choice twice' {
        # Sanitized controller observations from 20261221T011155Z. The subsequent positive
        # fixture is synthetic and fills the additional measurements required by F4.
        $json = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'fixtures/s14/paid-duplicate.json')
        $old = $json | ConvertFrom-Json
        $trial = [pscustomobject]@{ cycle = [pscustomobject]@{laterProvider=$old}; postChoice=[pscustomobject]@{party=@()} }
        $sc = 's13-learn-pair-off-write'
        $rejected = @(Get-FlyPairProblems $sc $trial)
        foreach ($name in 'WizardClass','SorcererClass') {
            Assert-That ($rejected -ccontains "Fly pair $name invalid selected" -and
                $rejected -ccontains "Fly pair $name lost original or knows duplicate") "accepted the two-ID result for $name"
        }
        $own = $script:SpellGuids[$false].ability
        $provider = $script:SpellGuids[$true].ability
        $alt = '3' * 32
        foreach ($name in 'WizardClass','SorcererClass') {
            $r = $old.$name
            $book = if ($name -ceq 'WizardClass') { '5a38c9ac8607890409fcb8f6342da6f4' } else { 'b3db3766a4b605040b366265e2af0e50' }
            $r.knownAfter = @($true,$false)
            $r | Add-Member -NotePropertyMembers @{ active=$true; option=$false }
            $r.next.selected = $false
            $r.next | Add-Member -NotePropertyMembers @{
                book=$book; slot=0; alternativeSlot=0; alternative=$alt; filter=$true
                eligible=$false; menuEligible=$false; padEligible=$false; providerAfter=$false
                freeBefore=$true; freeAfter=$true; spent=$true; actionsAdded=0; menuRemoved=1
                alternativeVisible=$true; bookUnchanged=$true; padAlternative=$true; alternativeSelected=$true
                alternativeKnownBefore=$false; alternativeKnown=$true; rowAfter=@($provider)
            }
            $known = [object[]]::new(10)
            $known[3] = @($own,$alt)
            $prepared = [object[]]::new(9)
            $prepared[2] = @($own,"$own|used")
            $trial.postChoice.party += [pscustomobject]@{
                unit=$name; bar=@("0|spell|$own|bound|usable|slot")
                books=@([pscustomobject]@{book=$book;casterLevel=$r.next.classLevel;known=$known;prepared=$prepared;spontaneous=@(0,0,3,0,0,0,0,0,0)})
            }
        }
        $trial.postChoice.party += @([pscustomobject]@{unit='other1'},[pscustomobject]@{unit='other2'})
        $json = ConvertTo-Json $trial -Depth 16
        $good = @(Get-FlyPairProblems $sc ($json | ConvertFrom-Json))
        Assert-That ($good.Count -eq 0) "same-slot recovery failed: $good"
        foreach ($change in @(
            { param($n) $n.selected=$true }, { param($n) $n.freeAfter=$false },
            { param($n) $n.actionsAdded=1 }, { param($n) $n.eligible=$true },
            { param($n) $n.PSObject.Properties.Remove('menuEligible') }, { param($n) $n.padEligible=$true },
            { param($n) $n.alternativeSlot=1 }, { param($n) $n.alternativeSelected=$false },
            { param($n) $n.bookUnchanged=$false }, { param($n) $n.rowAfter=@() }, { param($n) $n.providerAfter='False' }
        )) {
            $bad = $json | ConvertFrom-Json
            & $change $bad.cycle.laterProvider.SorcererClass.next
            Assert-That (@(Get-FlyPairProblems $sc $bad).Count -gt 0) "accepted $change"
        }
        $cold = [pscustomobject]@{state=$trial.postChoice; writerChoices=$old}
        $sc = 's13-learn-pair-off-read'
        Assert-That (@(Get-FlyPairProblems $sc $cold).Count -eq 0) 'cold books refused'
        foreach ($row in @(@($own,$alt,$provider),@($alt),@($own),@($own,$own,$alt))) {
            $cold.state.party[0].books[0].known[3] = $row
            Assert-That (@(Get-FlyPairProblems $sc $cold).Count -gt 0) "accepted cold row $row"
        }
        Assert-Throws { Assert-TransferPair $sc '20261221T011155Z-s13-learn-pair-on-write' 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks' } 'mismatched' 'cross-option transfer'
        Assert-Throws { Get-LearningProducer $sc 'writer' @{} @{} @() } 'provider' 'missing provider on reload'
    }

    Test-Case 'a new provider offers one Fly without replacing a learned standalone effect' {
        function ExampleCycle {
            $guid = 'e70ed627e4ea48ceb44bb9c314d99994'
            [pscustomobject]@{
                modStack = [pscustomobject]@{ requestedMods = @('CallOfTheWild') }
                playerOption = [pscustomobject]@{before=$false;beforeAdmitted=$false;saved=$true;admitted=$true;restored=$true;refusal=$null;wizard3=@($guid)}
                trial = [pscustomobject]@{cycle=[pscustomobject]@{
                    off=$true;hidden=$true;grounded=$true;retained=$true;landed=$true;disabled=$true;unchanged=$true
                    source='KingmakerFlightFlyBuff';offChoices=@($guid);choices=@($guid);height=0.5;shown='Fly: 4:42 left'
                    airborneRefusal='land everyone first'
                }}
            }
        }
        $good = ExampleCycle
        $p = @(Get-PlayerOptionProblems 's13-learn-added' $good)
        Assert-That ($p.Count -eq 0) "wrong added-provider verdict: $($p -join ', ')"
        Assert-That (@(Get-PlayerOptionProblems 's13-learn-read' $good).Count -gt 0) 'the stack was ignored'
        foreach ($change in @(
            { param($r) $r.trial.cycle.source = 'FlyBuff' },
            { param($r) $r.trial.cycle.unchanged = $false },
            { param($r) $r.trial.cycle.choices += '5c121d81ab314118ae6ef78c45a4fd1a' },
            { param($r) $r.trial.cycle.height = 0 },
            { param($r) $r.trial.cycle.hidden = $false },
            { param($r) $r.playerOption = $null },
            { param($r) $r.playerOption.restored = $false },
            { param($r) $r | Add-Member -NotePropertyName flySpellRequest -NotePropertyValue 'requested' }
        )) {
            $bad = ExampleCycle
            & $change $bad
            Assert-That (@(Get-PlayerOptionProblems 's13-learn-added' $bad).Count -gt 0) "admitted $change"
        }
    }

    Test-Case 'round 3 (R3-F3): the walker stop control needs the player''s ground click, arrival and a straight path, and no flight source' {
        Assert-That (-not $script:RequiredChecks['s17-walker-stop-open'].Contains('flight source:')) 'the grounded control still requires a flight source'
        function WalkerMove([double] $walked, [double] $charged) {
            # Round 4: the path walked is the route's debit; whatever the charge adds is debited on the frames after the stop.
            $path = $walked + .02
            [pscustomobject]@{ asked=$walked; input='player'; hovered=[pscustomobject]@{ handler='ClickGroundHandler' }; stillTurn=$true
                toGoal=.1; walked=$walked; path=$path; charged=$charged; over=($charged-$walked); overPath=($charged-$path)
                unobserved=[pscustomobject]@{ moved=0; debit=0 }; routeDebit=$path; stopDebit=($charged-$path); lateDebit=0 }
        }
        function Good { [pscustomobject]@{ flightActive=$false; moves=@((WalkerMove 2 2.15), (WalkerMove 3 3.02), (WalkerMove 4.5 4.5)) } }
        $ok = @(Get-WalkerStopProblems (Good))
        Assert-That ($ok.Count -eq 0) "a valid grounded walker record failed: $($ok -join '; ')"
        foreach ($change in @(
            { $r.moves[0].input='none (the point is off screen)' }, { $r.moves[1].hovered.handler='ClickUnitHandler' },
            { $r.moves[2].toGoal=.8 }, { $r.moves[0].stillTurn=$false }, { $r.flightActive=$true },
            # A bent route: 0.15 m more walked than displaced, which a straight-line reading would call a stopping frame.
            { $r.moves=@((WalkerMove 2 2.0), (WalkerMove 3 3.0), (WalkerMove 4.5 4.5)); $r.moves[0].path=2.15; $r.moves[0].charged=2.15; $r.moves[0].overPath=0 },
            { $r.moves=@((WalkerMove 2 2.02), (WalkerMove 3 3.02), (WalkerMove 4.5 4.52)) }, { $r.moves[0].overPath=.5 }, { $r.moves=@($r.moves[0]) },
            # Round 4: an excess debited before arrival (on the moving frames), not on the stop.
            { foreach ($m in $r.moves) { $m.routeDebit = $m.charged; $m.stopDebit = 0 } },
            { $r.moves[0].routeDebit += .1; $r.moves[0].stopDebit -= .1 },
            # An unobserved interval at dispatch: the walker had moved or been debited before the first sample.
            { $r.moves[0].unobserved.moved = .2 }, { $r.moves[0].unobserved.debit = .05 },
            # A route-distance discrepancy: the moving frames debited less than the path.
            { $r.moves[1].routeDebit -= .1; $r.moves[1].stopDebit += .1 },
            # Round 5: an exactly paid path whose last centimetre was debited after the movement (no charge over the path).
            { $r.moves=@((WalkerMove 2 2.02), (WalkerMove 3 3.02), (WalkerMove 4.5 4.52)); $r.moves[0].routeDebit = 2.01; $r.moves[0].stopDebit = .01 },
            # A later, unrelated debit in the settling, not on the stop.
            { $r.moves[0].stopDebit = 0; $r.moves[0].lateDebit = .13 })) {
            $r = Good
            & $change
            Assert-That (@(Get-WalkerStopProblems $r).Count -gt 0) "accepted $change"
        }
    }

    Test-Case 'the Sprint 14 ordinary-play verdict reads the defaults, the option, the one Fly, the learning, the cast and the command, not only the labels' {
        # Real option trials 173347Z and 173741Z. Preserve lists, acquisition,
        # effects and commands. Caster and instance identifiers are mapped.
        function Good([bool] $Cotw) {
            $stack = if ($Cotw) { 'cotw' } else { 'solo' }
            Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "fixtures/s14/ordinary.$stack.json") | ConvertFrom-Json
        }
        foreach ($cotw in @($false, $true)) {
            $g = Good $cotw
            $ok = @(Get-FlyOrdinaryProblems $g.result $g.record $cotw)
            Assert-That ($ok.Count -eq 0) "a good record (Call of the Wild $cotw) failed: $($ok -join '; ')"
        }
        $mutations = @(
            @{ name = 'a lab request'; cotw = $false; edit = { param($g) $g.result.flySpellRequest = 'requested' } },
            @{ name = 'the option on at load'; cotw = $false; edit = { param($g) $g.record.defaults.option = $true } },
            @{ name = 'Flight''s Fly offered by default'; cotw = $false; edit = { param($g) $g.record.defaults.wizard3 = @('5c121d81ab314118ae6ef78c45a4fd1a') } },
            @{ name = 'Flight''s own Fly not registered for saves'; cotw = $false; edit = { param($g) $g.record.defaults.flightOwnRegistered = $false } },
            @{ name = 'the option refused'; cotw = $false; edit = { param($g) $g.record.option.refusal = 'land everyone first' } },
            @{ name = 'two Flies with Call of the Wild'; cotw = $true; edit = { param($g) $g.record.option.wizard3 = @('e70ed627e4ea48ceb44bb9c314d99994', '5c121d81ab314118ae6ef78c45a4fd1a') } },
            @{ name = 'Flight''s Fly offered beside the provider'; cotw = $true; edit = { param($g) $g.record.option.offered = $true } },
            @{ name = 'the provider''s Fly on Flight alone'; cotw = $false; edit = { param($g) $g.record.option.wizard3 = @('e70ed627e4ea48ceb44bb9c314d99994') } },
            @{ name = 'the Sorcerer''s list without it'; cotw = $false; edit = { param($g) $g.record.option.sorcererListHasIt = $false } },
            @{ name = 'a physical-input claim'; cotw = $false; edit = { param($g) $g.record.option.input = 'clicked' } },
            @{ name = 'a level-up that did not offer it'; cotw = $false; edit = { param($g) $g.record.learned.offeredAtLevel3 = $false } },
            @{ name = 'the other stack''s effect'; cotw = $true; edit = { param($g) $g.record.effects = @('Flight|KingmakerFlightFlyBuff|u3|5|295.1|True|False|True|True|1') } },
            @{ name = 'an automatic lift'; cotw = $false; edit = { param($g) $g.record.groundedAfterCast = $false } },
            @{ name = 'an unsaved option'; cotw = $true; edit = { param($g) $g.record.option.saved = $false } },
            @{ name = 'truncated effect'; cotw = $false; edit = { param($g) $g.record.effects = @('Flight|KingmakerFlightFlyBuff') } },
            @{ name = 'changed caster'; cotw = $true; edit = { param($g) $g.record.effects[0] = $g.record.effects[0].Replace('|u3|','|u2|') } },
            @{ name = 'another recipient'; cotw = $true; edit = { param($g) $g.record.command.again = 'Baron|TakeOff|flying at 0.5 m.' } },
            @{ name = 'another actor refused'; cotw = $false; edit = { param($g) $g.record.command.landAgain = 'Baron|Refuse|already grounded' } },
            @{ name = 'recipient refused'; cotw = $true; edit = { param($g) $g.record.command.takeoff = 'Flight Tester|Refuse|no source' } },
            @{ name = 'a provider takeoff on the legacy buff'; cotw = $true; edit = { param($g) $g.record.command.source = 'KingmakerFlightFlyBuff' } },
            @{ name = 'disabling during flight'; cotw = $false; edit = { param($g) $g.record.command.airborneRefusal = $null } },
            @{ name = 'a command without its clock'; cotw = $false; edit = { param($g) $g.record.command.shown = '6|Fly|Click to take off.|True' } },
            @{ name = 'a takeoff on the Wings'; cotw = $false; edit = { param($g) $g.record.command.source = 'BuffWingsDraconicRed#1' } },
            @{ name = 'no second takeoff'; cotw = $false; edit = { param($g) $g.record.command.airborneAgain = $null } },
            @{ name = 'the option left on'; cotw = $false; edit = { param($g) $g.record.optionRestored = 'land everyone first' } },
            @{ name = 'an item with its own spellbook'; cotw = $false; edit = { param($g)
                $g.record.option.lists += 'ArmagsBladeSpellList'
                $g.record.option.offerLists += 'ArmagsBladeSpellList'
                $g.record.option.listOwners += 'ArmagsBladeSpellList: ArmagsBladeSpellbook'
            } },
            @{ name = 'the item changed outside the reported lists'; cotw = $false; edit = { param($g) $g.record.option.itemExcluded = $false } },
            @{ name = 'the actual and proposed lists differ'; cotw = $false; edit = { param($g) $g.record.option.lists += 'ExtraSpellList' } },
            @{ name = 'a missing eligible class'; cotw = $false; edit = { param($g)
                $g.record.option.lists = @($g.record.option.lists | Where-Object { $_ -ne 'MagusSpellList' })
                $g.record.option.offerLists = $g.record.option.lists
                $g.record.option.listOwners = @($g.record.option.listOwners | Where-Object { $_ -notlike 'MagusSpellList:*' })
            } },
            @{ name = 'a joined list naming no spellbook'; cotw = $false; edit = { param($g) $g.record.option.listOwners[0] = 'MagusSpellList: ' } },
            @{ name = 'a joined list without its owner line'; cotw = $false; edit = { param($g) $g.record.option.listOwners = @('WizardSpellList: WizardSpellbook') } }
        )
        foreach ($m in $mutations) {
            $g = Good $m.cotw
            & $m.edit $g
            Assert-That (@(Get-FlyOrdinaryProblems $g.result $g.record $m.cotw).Count -gt 0) "$($m.name) passed the verdict"
        }
        Assert-That (@(Get-FlyOrdinaryProblems $null $null $false).Count -gt 0) 'a missing record passed the verdict'
        # The Sprint 13 defaults control as Sprint 14 records it: Flight's own Fly registered for saves beside the verified
        # Fly, the option off; the older records (registration Off, no option field) still pass.
        $unrequested = [pscustomobject]@{ request = $null; admitted = $false; existing = 'Verified'; registration = 'RegisteredUnlisted'; spellFlightOption = $false; offered = $false
            effects = @('CallOfTheWild|FlyBuff|u3|5|295.1|True|False|True|True|1'); command = $null; activeSource = $null; ascend = [pscustomobject]@{ accepted = $false }
            direct = 'refused'; grounded = $true; wings = [pscustomobject]@{ source = 'BuffWingsDraconicRed#2' } }
        $u = @(Get-FlyUnrequestedProblems $unrequested $true)
        Assert-That ($u.Count -eq 0) "the Sprint 14 defaults control failed: $($u -join '; ')"
        $unrequested.spellFlightOption = $true
        Assert-That (@(Get-FlyUnrequestedProblems $unrequested $true).Count -gt 0) 'the defaults control passed with the option on'
        $unrequested.spellFlightOption = $false; $unrequested.offered = $true
        Assert-That (@(Get-FlyUnrequestedProblems $unrequested $true).Count -gt 0) 'the defaults control passed with Flight''s Fly offered beside the provider'
    }

    Test-Case 'a run is credited to a mod stack only when that stack was observed loaded: an inactive, missing, mismatched or extra mod fails the verdict' {
        param($lab)
        $receipt = @([pscustomobject]@{ id = 'CallOfTheWild'; version = '1.14.4c-2.1'; assembly = 'CallOfTheWild.dll'; assembly_sha256 = ('a' * 64) })
        function New-Stack([string[]] $Loaded, $Entries, [bool] $Holds = $true) { [pscustomobject]@{ requestedMods = @('CallOfTheWild'); loadedMods = @($Loaded); stagedModsMatch = @($Entries); stackMatchesReceipt = $Holds } }
        function New-Entry([bool] $Active = $true, [string] $Version = '1.14.4c-2.1', [string] $Assembly = ('a' * 64), [bool] $Agrees = $true) {
            [pscustomobject]@{ id = 'CallOfTheWild'; version = $Version; active = $Active; assemblySha256 = $Assembly; matchesReceipt = $Agrees }
        }
        $three = @('CallOfTheWild', 'KingmakerFlight', 'KingmakerFlightHarness')
        Assert-That (@(Get-ModStackProblems (New-Stack $three (New-Entry)) $receipt).Count -eq 0) 'the loaded, active, matching stack was refused'
        Assert-That (@(Get-ModStackProblems (New-Stack $three (New-Entry -Assembly ('A' * 64))) $receipt).Count -eq 0) 'a hash differing only in letter case was refused'
        Assert-That ((Get-ModStackProblems $null $receipt) -contains 'the loaded mod stack was not recorded') 'a run without the observation was credited'
        Assert-That (@(@(Get-ModStackProblems (New-Stack $three (New-Entry -Active $false -Agrees $false) $false) $receipt) -like '*not loaded and active*').Count -ge 1) 'a staged mod the loader left inactive was credited'
        Assert-That (@(Get-ModStackProblems (New-Stack @('KingmakerFlight', 'KingmakerFlightHarness') @() $false) $receipt).Count -ge 2) 'a staged mod that never loaded was credited'
        Assert-That (@(@(Get-ModStackProblems (New-Stack $three (New-Entry -Version '1.14.4b') $false) $receipt) -like '*not loaded and active at the staged version*').Count -ge 1) 'another version was credited'
        Assert-That (@(@(Get-ModStackProblems (New-Stack $three (New-Entry -Assembly ('b' * 64)) $false) $receipt) -like '*staged assembly*').Count -ge 1) 'another assembly was credited'
        Assert-That (@(@(Get-ModStackProblems (New-Stack ($three + 'SomeOtherMod') (New-Entry) $false) $receipt) -like '*are not exactly Flight, its harness and the staged mods*').Count -ge 1) 'a further loaded mod was credited'
        Assert-That (@(@(Get-ModStackProblems (New-Stack $three (New-Entry) $false) $receipt) -like '*own comparison*').Count -ge 1) 'the harness''s own failed comparison was ignored'
        # Flight alone: exactly Flight and its harness, nothing staged and nothing else loaded.
        $alone = [pscustomobject]@{ requestedMods = @(); loadedMods = @('KingmakerFlight', 'KingmakerFlightHarness'); stagedModsMatch = @(); stackMatchesReceipt = $true }
        Assert-That (@(Get-ModStackProblems $alone @()).Count -eq 0) 'Flight alone was refused'
        $stray = [pscustomobject]@{ requestedMods = @(); loadedMods = @('CallOfTheWild', 'KingmakerFlight', 'KingmakerFlightHarness'); stagedModsMatch = @(); stackMatchesReceipt = $false }
        Assert-That (@(Get-ModStackProblems $stray @()).Count -ge 1) 'a mod loaded beside a Flight-alone run was credited'
        # The verdict: the same complete result passes with the matching stack and fails without the observation or with an inactive mod.
        $clean = [pscustomobject]@{ clean = $true }
        $ok = [pscustomobject]@{ terminated = $false; exit_code = 0; contention = $null }
        $isolation = [pscustomobject]@{ unityPersistentDataPath = 'D:\Profile\AppData\LocalLow\KMFlightTest\Pathfinder Kingmaker'; unityConsoleLogPath = 'D:\Lab\evidence\native\r\player.log'
            savePath = 'D:\Lab\runtime-profiles\r\Saved Games'; areaCache = 'D:\Lab\runtime-profiles\r\Areas'; steamReplicatorBlocked = @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave'); savesStorageUploadEnabled = $false }
        $checks = @($script:RequiredChecks['s07-budget-open'].Keys | ForEach-Object { [pscustomobject]@{ name = "$_ (detail)"; passed = $true } })
        function New-Run($stack) { [pscustomobject]@{ status = 'passed'; checks = @($checks); teardown = [pscustomobject]@{ grounded = $true }; isolation = $isolation; modStack = $stack } }
        $good = Get-RunVerdict 's07-budget-open' (New-Run (New-Stack $three (New-Entry))) $ok $clean -StagedMods $receipt
        Assert-That $good.passed "the complete run on the loaded stack failed: $($good.problems -join '; ')"
        Assert-That (-not (Get-RunVerdict 's07-budget-open' (New-Run $null) $ok $clean -StagedMods $receipt).passed) 'a run without the loaded-stack observation passed'
        Assert-That (-not (Get-RunVerdict 's07-budget-open' (New-Run (New-Stack $three (New-Entry -Active $false -Agrees $false) $false)) $ok $clean -StagedMods $receipt).passed) 'a run whose staged mod was inactive passed'
        Assert-That (-not (Get-RunVerdict 's07-budget-open' (New-Run $alone) $ok $clean -StagedMods $receipt).passed) 'a run that exercised Flight alone passed as a Call of the Wild run'
        Assert-That ((Get-RunVerdict 's07-budget-open' (New-Run $alone) $ok $clean -StagedMods @()).passed) 'a Flight-alone run with exactly its own mods failed'
    }

    Test-Case 'the real gate and scenario entry scripts refuse the fixture tool, an unknown scenario, a fixture path and an unknown third-party mod before any build, reservation or lock' {
        param($lab)
        # A disposable checkout of the real scripts under the self-test overrides (as in the reservation entry test), so
        # that even a regression here could neither reach the machine's reservation nor launch anything.
        $entryLab = Join-Path $root 'gate lab'
        $repo = Join-Path $entryLab 'repo\KingmakerFlight'
        New-Item -ItemType Directory -Force -Path $repo | Out-Null
        foreach ($item in @('scripts', 'references', 'Info.json')) { Copy-Item -LiteralPath (Join-Path (Get-RepositoryRoot) $item) -Destination $repo -Recurse }
        $record = Join-Path $root 'gate-programdata\KingmakerNativeTest\reservation.v1.json'
        $saved = @{}
        foreach ($name in @('KMF_SELFTEST_RESERVATION_MUTEX', 'KMF_SELFTEST_RESERVATION_RECORD', 'KMF_SELFTEST_PROCESS_NAMES', 'KMF_SELFTEST_FOREIGN_LOCKS', 'KMF_SELFTEST_TOKEN')) { $saved[$name] = [Environment]::GetEnvironmentVariable($name) }
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_RESERVATION_MUTEX', 'Global\KingmakerNativeTest.GateSelfTest.' + [guid]::NewGuid().ToString('N'))
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_RESERVATION_RECORD', $record)
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_PROCESS_NAMES', $standInName)
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_FOREIGN_LOCKS', '')
        $token = [guid]::NewGuid().ToString('N')
        [Environment]::SetEnvironmentVariable('KMF_SELFTEST_TOKEN', $token)
        Set-Content -LiteralPath (Join-Path $entryLab 'selftest-overrides.token') -Value $token
        try {
            $gate = Join-Path $repo 'scripts\runtime\Invoke-NativeGate.ps1'
            $runner = Join-Path $repo 'scripts\runtime\Invoke-NativeScenario.ps1'
            $refusals = @(
                @{ name = 'the fixture tool at the gate'; args = @('-File', $gate, '-Scenario', 's00-make-fixture'); expect = "*does not run 's00-make-fixture'*" },
                @{ name = 'an unknown scenario at the gate'; args = @('-File', $gate, '-Scenario', 's99-unknown'); expect = "*does not run 's99-unknown'*" },
                @{ name = 'a fixture path at the gate'; args = @('-File', $gate, '-Scenario', 's08-aim-steady-open', '-Fixture', '..\other.zks'); expect = '*not a path*' },
                @{ name = 'an unknown third-party mod at the gate'; args = @('-File', $gate, '-Scenario', 's08-aim-steady-open', '-WithMods', 'SomeOtherMod'); expect = '*WithMods*' },
                @{ name = 'a fixture path at the scenario runner'; args = @('-File', $runner, '-Scenario', 's08-aim-steady-open', '-Fixture', '..\other.zks'); expect = '*not a path*' })
            foreach ($refusal in $refusals) {
                $output = Invoke-EntryScript $refusal.args
                Assert-That ($output -like $refusal.expect -and $output -notlike '*exit=0') "$($refusal.name) was not refused: $output"
                Assert-That ($output -notlike '*Build passed*' -and $output -notlike '*Launched game copy*' -and $output -notlike '*Self-test overrides are active*') "$($refusal.name) was refused only after a build or an admitted transaction: $output"
            }
            Assert-That (-not (Test-Path -LiteralPath $record) -and -not (Test-Path -LiteralPath (Join-Path $entryLab 'runtime-state')) -and -not (Test-Path -LiteralPath (Join-Path $entryLab 'evidence')) -and -not (Test-Path -LiteralPath (Join-Path $repo 'artifacts'))) 'a refused entry left a reservation, a lock, evidence or a build behind'
        }
        finally { foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) } }
    }
}
finally {
    Remove-FakeLab
    Remove-Item -LiteralPath $standInDirectory -Recurse -Force -ErrorAction SilentlyContinue
}

$failed = @($results | Where-Object { $_ -like 'FAIL*' }).Count
Write-Host "RESULT total=$($results.Count) passed=$($results.Count - $failed) failed=$failed"
if ($failed -gt 0 -or $results.Count -eq 0) { exit 1 }
