Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Native-test lab rules. The lab root is two levels above the repository checkout (lab\repo\X or lab\worktrees\X).
# Runs use ONLY the disposable game copy under <lab>\game-copy and a run-owned profile; the owner's live installation,
# profile, Steam remote-storage mirror and registry settings are inventoried before and after every run and must not
# change. Every rule takes a $lab object (Get-LabPaths), so tests/runtime/Test-RuntimeLab.ps1 can exercise the same
# rules against disposable stand-ins. Patterns adapted from the owner's KingmakerSkipCinematic runtime scripts (MIT).
. (Join-Path $PSScriptRoot '..\Common.ps1')

# The disposable copy's Unity company name: replaces 'Owlcat Games' (same length) in globalgamemanagers and app.info.
$script:TestCompanyName = 'KMFlightTest'
$script:OwnerCompanyName = 'Owlcat Games'

if (-not ('KmfFileIdentity' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
public static class KmfFileIdentity {
    [StructLayout(LayoutKind.Sequential)]
    struct Info {
        public uint FileAttributes;
        public uint CreationTimeLow, CreationTimeHigh, LastAccessTimeLow, LastAccessTimeHigh, LastWriteTimeLow, LastWriteTimeHigh;
        public uint VolumeSerialNumber, FileSizeHigh, FileSizeLow, NumberOfLinks, FileIndexHigh, FileIndexLow;
    }
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetFileInformationByHandle(SafeFileHandle h, out Info i);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
    // Identity of the file or directory itself (volume serial + file index) and its hard-link count.
    public static string Of(string path, out uint links) {
        using (SafeFileHandle h = CreateFile(path, 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero)) {
            if (h.IsInvalid) throw new IOException("Cannot open " + path + ": " + Marshal.GetLastWin32Error());
            Info i;
            if (!GetFileInformationByHandle(h, out i)) throw new IOException("GetFileInformationByHandle failed: " + Marshal.GetLastWin32Error());
            links = i.NumberOfLinks;
            return i.VolumeSerialNumber.ToString("x8") + ":" + i.FileIndexHigh.ToString("x8") + i.FileIndexLow.ToString("x8");
        }
    }
}
'@
}

function Get-LabPaths {
    $labRoot = [IO.Path]::GetFullPath((Join-Path (Get-RepositoryRoot) '..\..'))
    $steam = $null
    try { $steam = [IO.Path]::GetFullPath((Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam').SteamPath) } catch { }
    $remotes = @()
    if ($steam -and (Test-Path -LiteralPath (Join-Path $steam 'userdata'))) {
        $remotes = @(Get-ChildItem -LiteralPath (Join-Path $steam 'userdata') -Directory | ForEach-Object { Join-Path $_.FullName '640820\remote' } | Where-Object { Test-Path -LiteralPath $_ })
    }
    return [pscustomobject]@{
        Root = $labRoot
        GameCopy = Join-Path $labRoot 'game-copy\PathfinderKingmaker'
        State = Join-Path $labRoot 'runtime-state'
        Lock = Join-Path $labRoot 'runtime-state\flight-runtime.lock'
        Journal = Join-Path $labRoot 'runtime-state\active-run.json'
        Evidence = Join-Path $labRoot 'evidence\native'
        Profiles = Join-Path $labRoot 'runtime-profiles'
        Backups = Join-Path $labRoot 'runtime-backups'
        Fixtures = Join-Path $labRoot 'fixtures'
        OwnerInstall = $(if ($steam) { Join-Path (Join-Path (Join-Path $steam 'steamapps') 'common') 'Pathfinder Kingmaker' } else { $null })
        OwnerData = Join-Path $env:USERPROFILE 'AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker'
        OwnerRegistry = 'HKCU\Software\Owlcat Games\Pathfinder Kingmaker'
        TestData = Join-Path $env:USERPROFILE ('AppData\LocalLow\' + $script:TestCompanyName + '\Pathfinder Kingmaker')
        SteamRemotes = $remotes
        # Locks held by sibling Kingmaker labs (the agent-review Kingmaker projects' shared list plus Waking Rune's
        # transaction file). A run never proceeds while one exists.
        ForeignLocks = @(
            'C:\Dev\KingmakerGunslingerLab\compatibility-state\compatibility.lock',
            'C:\Dev\KingmakerBuffPlannerLab\runtime-state\deployment.lock',
            'C:\Dev\KingmakerBuffPlannerLab\runtime-fixture-state\fixture.lock',
            'C:\Dev\KingmakerMemoryLeakResearchLab\runtime-state\kmld-runtime.lock',
            'C:\Dev\KingmakerMountedCombatLab\runtime-state\active-transaction.lock',
            'C:\Dev\KingmakerSkipCinematicLab\runtime-state\runtime.lock',
            'C:\Dev\KingmakerWakingRuneLab\runtime-state\transaction.json')
        ProcessName = 'Kingmaker'
    }
}

# --- physical isolation -------------------------------------------------------------------------------------------

# Refuses a path any of whose existing components is a symbolic link, junction or other reparse point.
function Assert-NoReparsePoints([string] $Path, [string] $Label) {
    $full = [IO.Path]::GetFullPath($Path).TrimEnd('\')
    $current = $full
    while ($current) {
        if (Test-Path -LiteralPath $current) {
            $attributes = [IO.File]::GetAttributes($current)
            if (($attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "$Label path component is a link or junction: $current" }
        }
        $parent = [IO.Path]::GetDirectoryName($current)
        if ($parent -eq $current) { break }
        $current = $parent
    }
}

# Refuses a directory that contains any link or junction below it (so a recursive delete can never follow one).
function Assert-NoLinksBelow([string] $Directory, [string] $Label) {
    if (-not (Test-Path -LiteralPath $Directory)) { return }
    foreach ($item in @(Get-ChildItem -LiteralPath $Directory -Recurse -Force -Attributes ReparsePoint -ErrorAction Stop)) {
        throw "$Label contains a link or junction: $($item.FullName)"
    }
}

function Test-PathInside([string] $Path, [string] $Root) {
    $p = [IO.Path]::GetFullPath($Path).TrimEnd('\') + '\'
    $r = [IO.Path]::GetFullPath($Root).TrimEnd('\') + '\'
    return $p.StartsWith($r, [StringComparison]::OrdinalIgnoreCase)
}

# The copy must be the lab's own physical copy: inside <lab>\game-copy, no links on the way, a different directory
# object from the owner's installation, and key files that are not hard links shared with anything.
function Assert-GameCopy($lab) {
    if (-not $lab.OwnerInstall) { throw 'The owner installation could not be located; refusing to run.' }
    $copy = [IO.Path]::GetFullPath($lab.GameCopy).TrimEnd('\')
    if ((Test-PathInside $copy $lab.OwnerInstall) -or (Test-PathInside $lab.OwnerInstall $copy)) { throw "Refusing a game copy that overlaps the owner's installation: $copy" }
    if (-not (Test-PathInside $copy (Join-Path $lab.Root 'game-copy'))) { throw "The game copy must live under the lab's game-copy folder: $copy" }
    Assert-NoReparsePoints $copy 'Game copy'
    Assert-FileExists (Join-Path $copy 'Kingmaker.exe') 'Game copy Kingmaker.exe'
    $links = [uint32]0
    $copyId = [KmfFileIdentity]::Of($copy, [ref] $links)
    if (Test-Path -LiteralPath $lab.OwnerInstall) {
        $ownerId = [KmfFileIdentity]::Of($lab.OwnerInstall, [ref] $links)
        if ($copyId -eq $ownerId) { throw 'The game copy is the same directory object as the owner installation.' }
    }
    foreach ($relative in @('Kingmaker.exe', 'Kingmaker_Data\app.info', 'Kingmaker_Data\globalgamemanagers', 'Kingmaker_Data\Managed\Assembly-CSharp.dll')) {
        $file = Join-Path $copy $relative
        if (Test-Path -LiteralPath $file) {
            [void] [KmfFileIdentity]::Of($file, [ref] $links)
            if ($links -ne 1) { throw "Game copy file $relative is hard-linked ($links links); the copy must not share files." }
        }
    }
}

# The copy must carry the test identity in both Unity sources before anything launches it.
function Assert-CopyIdentity($lab) {
    Assert-GameCopy $lab
    $appInfo = [IO.File]::ReadAllText((Join-Path $lab.GameCopy 'Kingmaker_Data\app.info')).Split("`n")[0]
    $ggm = [Text.Encoding]::GetEncoding(28591).GetString([IO.File]::ReadAllBytes((Join-Path $lab.GameCopy 'Kingmaker_Data\globalgamemanagers')))
    if ($appInfo -ne $script:TestCompanyName -or $ggm.IndexOf($script:OwnerCompanyName, [StringComparison]::Ordinal) -ge 0 -or $ggm.IndexOf($script:TestCompanyName, [StringComparison]::Ordinal) -lt 0) {
        throw 'The game copy does not carry the test company identity in app.info and globalgamemanagers; run Initialize-GameCopy.ps1.'
    }
    if (-not (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'steam_appid.txt'))) { throw 'The game copy lacks steam_appid.txt; run Initialize-GameCopy.ps1.' }
}

# A run-owned directory (profile, evidence, backup): inside the lab, no links, never inside the owner's data or install.
function Assert-RunDirectory($lab, [string] $Path, [string] $Label) {
    if (-not (Test-PathInside $Path $lab.Root)) { throw "$Label must be inside the lab: $Path" }
    if ((Test-PathInside $Path $lab.OwnerData) -or ($lab.OwnerInstall -and (Test-PathInside $Path $lab.OwnerInstall))) { throw "$Label resolves into the owner's data or installation: $Path" }
    Assert-NoReparsePoints $Path $Label
}

# The copy's own staged mods folder: only what a run installs, emptied afterwards. Never follows a link.
function Clear-CopyMods($lab) {
    Assert-GameCopy $lab
    $mods = Join-Path $lab.GameCopy 'Mods'
    Assert-NoReparsePoints $mods 'Copy Mods'
    Assert-NoLinksBelow $mods 'Copy Mods'
    if (Test-Path -LiteralPath $mods) { Get-ChildItem -LiteralPath $mods -Force | Remove-Item -Recurse -Force }
    else { New-Item -ItemType Directory -Path $mods | Out-Null }
}

# --- owner-state inventory ----------------------------------------------------------------------------------------

# relativePath|length|lastWriteTicks|sha256 (hash for files up to 1 MB) for every file below a directory, in order.
function Get-TreeManifest([string] $Directory) {
    if (-not (Test-Path -LiteralPath $Directory)) { return @('<absent>') }
    $root = [IO.Path]::GetFullPath($Directory).TrimEnd('\') + '\'
    # An empty listing is the explicit '<empty>' line: an empty array does not survive a JSON round trip in PS 5.1.
    return Add-EmptyMarker @(Get-ChildItem -LiteralPath $Directory -File -Recurse -Force | Sort-Object FullName | ForEach-Object {
        $relative = $_.FullName.Substring($root.Length)
        $hash = if ($_.Length -le 1MB) { (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash } else { '-' }
        '{0}|{1}|{2}|{3}' -f $relative, $_.Length, $_.LastWriteTimeUtc.Ticks, $hash
    })
}

function Add-EmptyMarker($Lines) {
    $list = [string[]] @($Lines)
    if ($list.Count -eq 0) { return ,([string[]] @('<empty>')) }
    return ,$list
}

function Get-RegistryExport([string] $Key) {
    $file = [IO.Path]::GetTempFileName()
    try {
        & reg.exe export $Key $file /y 2>$null | Out-Null
        if ($LASTEXITCODE -ne 0) { return [string[]] @('<absent>') }
        # Plain strings: Get-Content lines carry provider note properties that ConvertTo-Json would walk.
        return [string[]] @([IO.File]::ReadAllLines($file, [Text.Encoding]::Unicode))
    }
    finally { Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue }
}

# Everything of the owner's that a Kingmaker process could plausibly write, as ordered string lists.
function Get-OwnerStateInventory($lab) {
    $inventory = [ordered]@{
        owner_profile = Get-TreeManifest $lab.OwnerData
        owner_registry = Get-RegistryExport $lab.OwnerRegistry
        owner_install_mods = Get-TreeManifest (Join-Path $lab.OwnerInstall 'Mods')
        owner_install_loader = Get-TreeManifest (Join-Path $lab.OwnerInstall 'Kingmaker_Data\Managed\UnityModManager')
        owner_install_root = Add-EmptyMarker @(Get-ChildItem -LiteralPath $lab.OwnerInstall -File -Force | Sort-Object Name | ForEach-Object { '{0}|{1}|{2}' -f $_.Name, $_.Length, $_.LastWriteTimeUtc.Ticks })
    }
    $i = 0
    foreach ($remote in @($lab.SteamRemotes)) { $inventory["steam_remote_$i"] = Get-TreeManifest $remote; $i++ }
    return $inventory
}

function ConvertTo-Inventory($json) {
    $table = [ordered]@{}
    foreach ($p in $json.PSObject.Properties) { $table[$p.Name] = [string[]] @($p.Value) }
    return $table
}

# Exact, ordered comparison: every key's line list must be identical (same lines, same order, same count). Returns one
# description per differing key with its first differing line, so duplicates and reordering are differences too.
function Compare-Inventory($before, $after) {
    $differences = @()
    $keys = @(@($before.Keys) + @($after.Keys | Where-Object { -not $before.Contains($_) }))
    foreach ($key in $keys) {
        $a = [string[]] @(if ($before.Contains($key)) { $before[$key] } else { @('<key absent>') })
        $b = [string[]] @(if ($after.Contains($key)) { $after[$key] } else { @('<key absent>') })
        $n = [Math]::Max($a.Count, $b.Count)
        for ($i = 0; $i -lt $n; $i++) {
            $x = if ($i -lt $a.Count) { $a[$i] } else { '<none>' }
            $y = if ($i -lt $b.Count) { $b[$i] } else { '<none>' }
            if (-not (Test-OrdinalEqual $x $y)) {
                $differences += "${key}: line $i before '$(($x -split '\|')[0])' after '$(($y -split '\|')[0])' (counts $($a.Count)/$($b.Count))"
                break
            }
        }
    }
    return ,$differences
}

function Get-InventoryDigest($inventory) {
    $text = ($inventory.Keys | ForEach-Object { $_ + "`n" + (@($inventory[$_]) -join "`n") }) -join "`n--`n"
    $hasher = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($hasher.ComputeHash([Text.Encoding]::UTF8.GetBytes($text)))).Replace('-', '').ToLowerInvariant() }
    finally { $hasher.Dispose() }
}

# --- transaction ownership ----------------------------------------------------------------------------------------

function Write-JournalAtomic($lab, $journal) {
    [IO.Directory]::CreateDirectory($lab.State) | Out-Null
    $temp = $lab.Journal + '.tmp'
    Write-JsonFile $temp $journal
    Move-Item -LiteralPath $temp -Destination $lab.Journal -Force
}

function Read-Journal($lab) {
    if (-not (Test-Path -LiteralPath $lab.Journal)) { return $null }
    return Get-Content -LiteralPath $lab.Journal -Raw | ConvertFrom-Json
}

# Whether a process holds the Flight lock open (the launcher keeps it open, unshared, for the whole transaction).
function Test-LockHeld($lab) {
    if (-not (Test-Path -LiteralPath $lab.Lock)) { return $false }
    try {
        $probe = [IO.File]::Open($lab.Lock, [IO.FileMode]::Open, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
        $probe.Dispose()
        return $false
    }
    catch [IO.IOException] { return $true }
}

# Takes the Flight lock and keeps it open (unshared) until Exit-RuntimeLock. Only then are sibling-lab locks, game
# processes and interrupted runs checked, so a lab that starts after this point sees Flight's lock, and one that started
# before is seen here: two labs following "own lock first, then look" can never both proceed. -Recovery adopts a stale
# lock left by a dead launcher (never one a live process still holds) and tolerates the journal it is recovering.
function Enter-RuntimeTransaction($lab, [string] $Purpose, [switch] $Recovery) {
    [IO.Directory]::CreateDirectory($lab.State) | Out-Null
    Assert-NoReparsePoints $lab.State 'Runtime state'
    if ((Test-Path -LiteralPath $lab.Lock) -and $Recovery) {
        if (Test-LockHeld $lab) { throw "A live Flight launcher holds $($lab.Lock); recovery refuses to interfere." }
        Remove-Item -LiteralPath $lab.Lock -Force
    }
    try { $stream = [IO.File]::Open($lab.Lock, [IO.FileMode]::CreateNew, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None) }
    catch [IO.IOException] { throw "Another Flight transaction holds or left $($lab.Lock) (recover with -RecoverOnly)." }
    $held = [pscustomobject]@{ Stream = $stream; Purpose = $Purpose }
    try {
        $bytes = [Text.Encoding]::UTF8.GetBytes((@{ purpose = $Purpose; pid = $PID; createdUtc = (Get-Date).ToUniversalTime().ToString('o') } | ConvertTo-Json -Compress))
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Flush()
        foreach ($lock in @($lab.ForeignLocks)) {
            if (Test-Path -LiteralPath $lock) { throw "Another lab holds a runtime lock: $lock" }
        }
        $running = @(Get-Process -Name $lab.ProcessName -ErrorAction SilentlyContinue)
        if ($running.Count -gt 0) { throw "A $($lab.ProcessName) process is running (pid $(@($running | ForEach-Object Id) -join ', ')); runs never share the game." }
        if (-not $Recovery -and (Test-Path -LiteralPath $lab.Journal)) { throw "An interrupted Flight run journal exists (recover first): $($lab.Journal)" }
        return $held
    }
    catch {
        Exit-RuntimeLock $lab $held
        throw
    }
}

function Exit-RuntimeLock($lab, $held) {
    if ($held -and $held.Stream) { $held.Stream.Dispose(); $held.Stream = $null }
    if (Test-Path -LiteralPath $lab.Lock) { Remove-Item -LiteralPath $lab.Lock -Force }
}

# --- restoration --------------------------------------------------------------------------------------------------

# Compares the owner's state with the run's baseline. Any difference is a leak: owner files with a byte copy are put
# back (with their timestamps) and the comparison repeated, but the leak verdict and the first differences are kept,
# and an incident record is written. Returns the restoration record; 'clean' is true only with no difference at all.
function Complete-Restoration($lab, [string] $Evidence, [string] $Backup) {
    $wait = (Get-Date).AddSeconds(30)
    while (@(Get-Process -Name $lab.ProcessName -ErrorAction SilentlyContinue).Count -gt 0 -and (Get-Date) -lt $wait) { Start-Sleep -Milliseconds 500 }
    if (@(Get-Process -Name $lab.ProcessName -ErrorAction SilentlyContinue).Count -gt 0) { throw "A $($lab.ProcessName) process is still running; restoration waits for it to exit." }
    Clear-CopyMods $lab
    $baselinePath = Join-Path $Evidence 'owner-inventory-before.json'
    Assert-FileExists $baselinePath 'Owner inventory baseline'
    $before = ConvertTo-Inventory (Get-Content -LiteralPath $baselinePath -Raw | ConvertFrom-Json)
    $after = Get-OwnerStateInventory $lab
    $initial = Compare-Inventory $before $after  # an array (the function returns it unrolled-safe)
    $repaired = @()
    if ($initial.Count -gt 0 -and $Backup -and (Test-Path -LiteralPath $Backup)) {
        foreach ($copy in @(Get-ChildItem -LiteralPath $Backup -File)) {
            $target = Join-Path $lab.OwnerData $copy.Name
            if (-not (Test-Path -LiteralPath $target) -or (Get-Sha256 $target) -ne (Get-Sha256 $copy.FullName)) {
                Copy-Item -LiteralPath $copy.FullName -Destination $target -Force
                (Get-Item -LiteralPath $target).LastWriteTimeUtc = $copy.LastWriteTimeUtc
                $repaired += $copy.Name
            }
        }
        if ($repaired.Count -gt 0) { $after = Get-OwnerStateInventory $lab }
    }
    if ($repaired.Count -gt 0) { $final = Compare-Inventory $before $after } else { $final = $initial }
    Write-JsonFile (Join-Path $Evidence 'owner-inventory-after.json') $after
    $staged = @(Get-ChildItem -LiteralPath (Join-Path $lab.GameCopy 'Mods') -Force)
    $record = [ordered]@{
        owner_digest_before = Get-InventoryDigest $before
        owner_digest_after = Get-InventoryDigest $after
        leak = ($initial.Count -gt 0)
        initial_differences = @($initial)
        restored_from_backup = @($repaired)
        remaining_differences = @($final)
        copy_mods_empty = ($staged.Count -eq 0)
        clean = ($initial.Count -eq 0 -and $staged.Count -eq 0)
        owner_restored = ($final.Count -eq 0)
    }
    if ($record.leak) {
        Write-JsonFile (Join-Path $Evidence 'restoration-incident.json') ([ordered]@{
            kind = 'owner state differed after the run'; initial_differences = @($initial); restored_from_backup = @($repaired)
            remaining_differences = @($final); recordedUtc = (Get-Date).ToUniversalTime().ToString('o') })
    }
    return $record
}

# Recovers an interrupted run under the same exclusive lock (never while a live launcher holds it). A run interrupted
# in its inventory step changed nothing; later phases are restored and re-inventoried, and the journal stays unless the
# owner's state and the copy are confirmed restored.
function Invoke-Recovery($lab) {
    $held = Enter-RuntimeTransaction $lab 'recovery' -Recovery
    try {
        $journal = Read-Journal $lab
        if (-not $journal) { return 'No interrupted run.' }
        if ($journal.phase -eq 'inventory') {
            Remove-Item -LiteralPath $lab.Journal -Force
            return "Recovered run $($journal.runId) (interrupted before staging; nothing to restore)."
        }
        $restoration = Complete-Restoration $lab $journal.evidence $journal.backup
        Write-JsonFile (Join-Path $journal.evidence 'restoration-recovered.json') $restoration
        if (-not $restoration.owner_restored -or -not $restoration.copy_mods_empty) {
            throw "Recovery could not confirm restoration; the journal stays: $($restoration.remaining_differences -join '; ')"
        }
        Remove-Item -LiteralPath $lab.Journal -Force
        return "Recovered run $($journal.runId); leak=$($restoration.leak)."
    }
    finally { Exit-RuntimeLock $lab $held }
}

# --- identity -----------------------------------------------------------------------------------------------------

# Runtime identity measured from the files at launch time (never from a cached receipt).
function Measure-RuntimeIdentity($lab) {
    $managed = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed'
    return [ordered]@{
        kingmaker_exe_sha256 = Get-Sha256 (Join-Path $lab.GameCopy 'Kingmaker.exe')
        assembly_csharp_sha256 = Get-Sha256 (Join-Path $managed 'Assembly-CSharp.dll')
        globalgamemanagers_sha256 = Get-Sha256 (Join-Path $lab.GameCopy 'Kingmaker_Data\globalgamemanagers')
        app_info_company = [IO.File]::ReadAllText((Join-Path $lab.GameCopy 'Kingmaker_Data\app.info')).Split("`n")[0]
        unity_mod_manager = Get-AssemblyIdentity (Join-Path $managed 'UnityModManager\UnityModManager.dll') 'installed loader runtime (copy)'
        harmony12 = Get-AssemblyIdentity (Join-Path $managed 'UnityModManager\0Harmony12.dll') 'installed Harmony12 runtime (copy)'
        steam_appid = [string] [IO.File]::ReadAllText((Join-Path $lab.GameCopy 'steam_appid.txt')).Trim()
        measured_utc = (Get-Date).ToUniversalTime().ToString('o')
    }
}

# The game assembly the run loads must be the qualified build, and the staged files must be the clean build's outputs.
function Assert-RunIdentity($runtime, $build, $gameIdentity, [hashtable] $Staged) {
    $qualified = @($gameIdentity.assemblies | Where-Object { $_.file -eq 'Assembly-CSharp.dll' })[0].sha256
    if (-not (Test-OrdinalEqual $runtime.assembly_csharp_sha256 ([string]$qualified))) { throw "The copy's Assembly-CSharp ($($runtime.assembly_csharp_sha256)) is not the qualified build ($qualified)." }
    if ($runtime.steam_appid -ne '640820') { throw "The copy's steam_appid.txt is '$($runtime.steam_appid)'." }
    if ($runtime.app_info_company -ne $script:TestCompanyName) { throw "The copy's app.info names '$($runtime.app_info_company)'." }
    if ($build.dirty) { throw 'The build receipt comes from a dirty tree.' }
    foreach ($name in $Staged.Keys) {
        $expected = [string] $build.$name
        $actual = Get-Sha256 $Staged[$name]
        if (-not (Test-OrdinalEqual $expected $actual)) { throw "Staged $name ($actual) does not match the build receipt ($expected)." }
    }
}

# --- verdict ------------------------------------------------------------------------------------------------------

function Get-OptionalValue($object, [string[]] $Path) {
    $current = $object
    foreach ($name in $Path) {
        if ($null -eq $current -or -not $current.PSObject.Properties[$name]) { return $null }
        $current = $current.$name
    }
    return $current
}

# One verdict for a run. A pass needs the expected scenario outcome, a game that exited by itself with code 0, and a
# clean restoration. The teardown scenario expects its controlled abort (status "error") with the unit grounded.
function Get-RunVerdict([string] $Scenario, $Result, $Exit, $Restoration) {
    $problems = @()
    $status = [string] (Get-OptionalValue $Result @('status'))
    if (-not $Result) { $problems += 'no runtime result' }
    elseif ($Scenario -eq 's01a-teardown') {
        if ($status -ne 'error' -or -not ([string](Get-OptionalValue $Result @('failure'))).Contains('harness controlled abort')) { $problems += "expected the controlled abort, got '$status'" }
        if ((Get-OptionalValue $Result @('teardown', 'grounded')) -ne $true) { $problems += 'teardown did not leave the unit grounded and unowned' }
        $setup = @(Get-OptionalValue $Result @('checks') | Where-Object { $_.name -like 'teardown setup*' })
        if ($setup.Count -ne 1 -or -not $setup[0].passed) { $problems += 'the takeoff before the abort was not confirmed' }
    }
    elseif ($status -ne 'passed') { $problems += "scenario status '$status'" }
    if ($Exit.terminated) { $problems += 'the launcher had to terminate the game' }
    if ($Exit.exit_code -ne 0) { $problems += "game exit code $($Exit.exit_code)" }
    if (-not $Restoration.clean) { $problems += 'restoration was not clean' }
    return [ordered]@{
        passed = ($problems.Count -eq 0)
        problems = @($problems)
        status = $status
        real_input = $(if (Get-OptionalValue $Result @('realInput', 'status')) { [string] (Get-OptionalValue $Result @('realInput', 'status')) } else { 'not_run' })
    }
}
