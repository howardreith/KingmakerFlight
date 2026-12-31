Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Native-test lab rules. The lab root is two levels above the repository checkout (lab\repo\X or lab\worktrees\X).
# Runs use ONLY the disposable game copy under <lab>\game-copy and a run-owned profile; the owner's live installation,
# profile, Steam remote-storage mirrors and registry settings are inventoried before and after every run and must not
# change. Every rule takes a $lab object (Get-LabPaths), so tests/runtime/Test-RuntimeLab.ps1 can exercise the same
# rules against disposable stand-ins. Patterns adapted from the owner's KingmakerSkipCinematic runtime scripts (MIT).
. (Join-Path $PSScriptRoot '..\Common.ps1')

# The disposable copy's Unity company name: replaces 'Owlcat Games' (same length) in globalgamemanagers and app.info.
$script:TestCompanyName = 'KMFlightTest'
$script:OwnerCompanyName = 'Owlcat Games'
# Time reserved, before the launcher's outer deadline, for the harness's teardown and the game's own exit.
$script:TeardownReserveSeconds = 120
$script:MinimumTimeoutMinutes = 6
# Kingmaker native-test reservation, protocol 1 (docs/NATIVE-RESERVATION.md): a machine-wide convention that every
# participating Kingmaker lab implements independently; it names no lab installation and needs none to exist.
$script:ReservationProtocol = 'kingmaker-native-test-reservation/1'
$script:ReservationLab = 'KingmakerFlight'

if (-not ('KmfFileIdentity' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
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
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern uint GetFinalPathNameByHandle(SafeFileHandle h, StringBuilder path, uint size, uint flags);
    static SafeFileHandle Open(string path) {
        // FILE_FLAG_BACKUP_SEMANTICS opens directories; links and junctions are followed to their final target.
        SafeFileHandle h = CreateFile(path, 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero);
        if (h.IsInvalid) throw new IOException("Cannot open " + path + ": " + Marshal.GetLastWin32Error());
        return h;
    }
    // Identity of the file or directory itself (volume serial + file index) and its hard-link count.
    public static string Of(string path, out uint links) {
        using (SafeFileHandle h = Open(path)) {
            Info i;
            if (!GetFileInformationByHandle(h, out i)) throw new IOException("GetFileInformationByHandle failed: " + Marshal.GetLastWin32Error());
            links = i.NumberOfLinks;
            return i.VolumeSerialNumber.ToString("x8") + ":" + i.FileIndexHigh.ToString("x8") + i.FileIndexLow.ToString("x8");
        }
    }
    // Where a path physically resolves after every link, junction and mount point on the way.
    public static string FinalPath(string path) {
        using (SafeFileHandle h = Open(path)) {
            var buffer = new StringBuilder(1024);
            uint length = GetFinalPathNameByHandle(h, buffer, (uint)buffer.Capacity, 0);
            if (length == 0 || length >= buffer.Capacity) throw new IOException("GetFinalPathNameByHandle failed for " + path);
            string final = buffer.ToString();
            if (final.StartsWith(@"\\?\UNC\")) return @"\\" + final.Substring(8);
            if (final.StartsWith(@"\\?\")) return final.Substring(4);
            return final;
        }
    }
}
'@
}

function Get-LabPaths {
    $labRoot = [IO.Path]::GetFullPath((Join-Path (Get-RepositoryRoot) '..\..'))
    $steam = $null
    try { $steam = [IO.Path]::GetFullPath((Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam').SteamPath) } catch { }
    $paths = [pscustomobject]@{
        Root = $labRoot
        GameCopy = Join-Path $labRoot 'game-copy\PathfinderKingmaker'
        State = Join-Path $labRoot 'runtime-state'
        Lock = Join-Path $labRoot 'runtime-state\flight-runtime.lock'
        Journal = Join-Path $labRoot 'runtime-state\active-run.json'
        ParamsBaseline = Join-Path $labRoot 'runtime-state\copy-params.baseline.xml'
        # Written only after a copy was created completely (or an existing tree was validated against the source); kept
        # outside the copy so an interrupted copy can never contain it.
        CopyComplete = Join-Path $labRoot 'runtime-state\game-copy-complete.json'
        Evidence = Join-Path $labRoot 'evidence\native'
        Profiles = Join-Path $labRoot 'runtime-profiles'
        Backups = Join-Path $labRoot 'runtime-backups'
        Fixtures = Join-Path $labRoot 'fixtures'
        # Third-party mods the lab keeps for itself, one folder per mod (unpacked under supervision from the mod's
        # released archive): read in preference to the owner's installation, which need not hold the mod. Only read.
        ThirdPartyMods = Join-Path $labRoot 'third-party-mods'
        OwnerInstall = $(if ($steam) { Join-Path (Join-Path (Join-Path $steam 'steamapps') 'common') 'Pathfinder Kingmaker' } else { $null })
        OwnerData = Join-Path $env:USERPROFILE 'AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker'
        OwnerRegistry = 'HKCU\Software\Owlcat Games\Pathfinder Kingmaker'
        TestData = Join-Path $env:USERPROFILE ('AppData\LocalLow\' + $script:TestCompanyName + '\Pathfinder Kingmaker')
        # Every Steam account's app 640820 remote-storage mirror is enumerated at each inventory (present or absent).
        SteamUserdata = $(if ($steam) { Join-Path $steam 'userdata' } else { $null })
        # Exclusion the sibling Kingmaker labs on this machine actually honor: each refuses to start while a game process
        # runs (Mounted Combat: Kingmaker, Wrath, UnityModManager; Waking Rune and Buff Planner: Kingmaker) and checks its
        # own lock file. Flight checks the same processes and every sibling lock (the agent-review Kingmaker projects'
        # shared list plus Waking Rune's transaction file) before staging, again immediately before launch, and
        # continuously while its game runs.
        ForeignLocks = @(
            'C:\Dev\KingmakerGunslingerLab\compatibility-state\compatibility.lock',
            'C:\Dev\KingmakerBuffPlannerLab\runtime-state\deployment.lock',
            'C:\Dev\KingmakerBuffPlannerLab\runtime-fixture-state\fixture.lock',
            'C:\Dev\KingmakerMemoryLeakResearchLab\runtime-state\kmld-runtime.lock',
            'C:\Dev\KingmakerMountedCombatLab\runtime-state\active-transaction.lock',
            'C:\Dev\KingmakerSkipCinematicLab\runtime-state\runtime.lock',
            'C:\Dev\KingmakerWakingRuneLab\runtime-state\transaction.json')
        ProcessNames = @('Kingmaker', 'Wrath', 'UnityModManager')
        Reservation = Get-ReservationConvention
    }
    # Disposable-lab overrides for the entry-script self-test: honoured only for a lab root inside the temporary folder
    # (never for a real lab checkout), so a production run can never be pointed at another reservation or contention set.
    $tokenFile = Join-Path $labRoot 'selftest-overrides.token'
    if ($env:KMF_SELFTEST_RESERVATION_MUTEX -and $env:KMF_SELFTEST_TOKEN -and (Test-PathInside $labRoot ([IO.Path]::GetTempPath())) -and
        (Test-Path -LiteralPath $tokenFile -PathType Leaf) -and ([IO.File]::ReadAllText($tokenFile).Trim() -ceq $env:KMF_SELFTEST_TOKEN)) {
        # Bound to the stand-in resources: a token file the self-test placed inside this disposable lab. Such a lab never
        # launches a game (Invoke-NativeScenario refuses before staging when SelfTestOverrides is set).
        $paths.Reservation = [pscustomobject]@{ MutexName = $env:KMF_SELFTEST_RESERVATION_MUTEX; RecordPath = $env:KMF_SELFTEST_RESERVATION_RECORD }
        $paths.ProcessNames = @($env:KMF_SELFTEST_PROCESS_NAMES -split ';' | Where-Object { $_ })
        $paths.ForeignLocks = @($env:KMF_SELFTEST_FOREIGN_LOCKS -split ';' | Where-Object { $_ })
        # Every owner resource is a stand-in inside this disposable lab as well, so no entry point (preparation,
        # recovery, a scenario) can read, compare, copy from or snapshot the owner's installation, profile, Steam mirror
        # or registry under the private convention, whatever it goes on to do.
        $standIn = Join-Path $labRoot 'selftest-owner'
        $paths.OwnerInstall = Join-Path $standIn 'install\Pathfinder Kingmaker'
        $paths.OwnerData = Join-Path $standIn 'LocalLow\Owlcat Games\Pathfinder Kingmaker'
        $paths.TestData = Join-Path $standIn ('LocalLow\' + $script:TestCompanyName + '\Pathfinder Kingmaker')
        $paths.SteamUserdata = Join-Path $standIn 'steam\userdata'
        $paths.OwnerRegistry = 'HKCU\Software\KMFlightSelfTest\' + ($env:KMF_SELFTEST_TOKEN -replace '[^A-Za-z0-9]', '')
        $paths | Add-Member -NotePropertyName SelfTestOverrides -NotePropertyValue $true
    }
    return $paths
}

# The neutral reservation every participating lab acquires: a named mutex in the Global namespace (all sessions of this
# machine) guards a lease record under %ProgramData% that any lab creates on demand. Neither depends on any lab.
function Get-ReservationConvention {
    return [pscustomobject]@{
        MutexName = 'Global\KingmakerNativeTest.Reservation.v1'
        RecordPath = Join-Path $env:ProgramData 'KingmakerNativeTest\reservation.v1.json'
    }
}

# --- physical isolation -------------------------------------------------------------------------------------------

function Test-PathInside([string] $Path, [string] $Root) {
    $p = [IO.Path]::GetFullPath($Path).TrimEnd('\') + '\'
    $r = [IO.Path]::GetFullPath($Root).TrimEnd('\') + '\'
    return $p.StartsWith($r, [StringComparison]::OrdinalIgnoreCase)
}

# Refuses a path any of whose existing components is a symbolic link, junction or other reparse point.
function Assert-NoReparsePoints([string] $Path, [string] $Label) {
    $current = [IO.Path]::GetFullPath($Path).TrimEnd('\')
    while ($current) {
        if (Test-Path -LiteralPath $current) {
            if (([IO.File]::GetAttributes($current) -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "$Label path component is a link or junction: $current" }
        }
        $parent = [IO.Path]::GetDirectoryName($current)
        if (-not $parent -or $parent -eq $current) { break }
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

# The destination of a write must physically resolve inside $Root (after every link, junction or mount point), contain
# no reparse point on its path, and, when it is an existing file, not be hard-linked to anything else. A destination that
# does not exist yet is judged by its nearest existing ancestor.
function Assert-WritableDestination([string] $Root, [string] $Path, [string] $Label) {
    $rootFinal = [KmfFileIdentity]::FinalPath($Root).TrimEnd('\') + '\'
    Assert-NoReparsePoints $Path $Label
    $probe = [IO.Path]::GetFullPath($Path)
    while (-not (Test-Path -LiteralPath $probe)) {
        $parent = [IO.Path]::GetDirectoryName($probe)
        if (-not $parent -or $parent -eq $probe) { throw "$Label has no existing ancestor: $Path" }
        $probe = $parent
    }
    $final = [KmfFileIdentity]::FinalPath($probe).TrimEnd('\') + '\'
    if (-not $final.StartsWith($rootFinal, [StringComparison]::OrdinalIgnoreCase)) { throw "$Label resolves outside $Root ($final)." }
    if ((Test-Path -LiteralPath $Path -PathType Leaf)) {
        $links = [uint32]0
        [void] [KmfFileIdentity]::Of($Path, [ref] $links)
        if ($links -ne 1) { throw "$Label is hard-linked ($links links); writes would reach another file: $Path" }
    }
}

# Every file and directory the copy preparation, staging and restoration write, relative to the copy root.
$script:CopyWritableDescendants = @(
    'Kingmaker_Data', 'Kingmaker_Data\app.info', 'Kingmaker_Data\globalgamemanagers', 'Kingmaker_Data\Managed',
    'Kingmaker_Data\Managed\Assembly-CSharp.dll', 'Kingmaker_Data\Managed\UnityModManager',
    'Kingmaker_Data\Managed\UnityModManager\Params.xml', 'Kingmaker_Data\Managed\UnityModManager\Log.txt',
    'steam_appid.txt', 'Kingmaker.exe', 'Mods')

# Where a new copy may be created: inside <lab>\game-copy, no links on the way, not overlapping the owner installation.
function Assert-CopyDestination($lab) {
    if (-not $lab.OwnerInstall) { throw 'The owner installation could not be located; refusing to run.' }
    $copy = [IO.Path]::GetFullPath($lab.GameCopy).TrimEnd('\')
    if ((Test-PathInside $copy $lab.OwnerInstall) -or (Test-PathInside $lab.OwnerInstall $copy)) { throw "Refusing a game copy that overlaps the owner's installation: $copy" }
    $copies = Join-Path $lab.Root 'game-copy'
    if (-not (Test-PathInside $copy $copies)) { throw "The game copy must live under the lab's game-copy folder: $copy" }
    Assert-NoReparsePoints $copy 'Game copy'
    if (Test-Path -LiteralPath $copies) { Assert-WritableDestination $copies $copy 'Game copy destination' }
}

# Creates the copy from the owner's installation (read-only there) into a fresh directory only: a partial copy, whatever
# it contains, is refused rather than resumed; the destination is checked before the first byte and the finished tree
# must contain no link or junction.
function New-GameCopy($lab) {
    Assert-CopyDestination $lab
    if (Test-Path -LiteralPath $lab.GameCopy) { throw "A partial game copy exists at $($lab.GameCopy) (no Kingmaker.exe); remove it by hand after inspection, then rerun." }
    if (Test-Path -LiteralPath $lab.CopyComplete) { throw "A completion record exists without its copy ($($lab.CopyComplete)); it is left for inspection and no copy is created." }
    New-Item -ItemType Directory -Path $lab.GameCopy | Out-Null
    Assert-CopyDestination $lab
    & robocopy.exe $lab.OwnerInstall $lab.GameCopy /E /COPY:DAT /DCOPY:T /R:1 /W:1 /XD (Join-Path $lab.OwnerInstall 'Mods') (Join-Path $lab.OwnerInstall 'DigitalRewards') /NFL /NDL /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed (exit $LASTEXITCODE)." }
    Assert-NoLinksBelow $lab.GameCopy 'New game copy'
    Write-CopyComplete $lab 'created' (Compare-CopyWithSource $lab)
}

# Relative path and size of every source file a copy must contain (the owner's installation without Mods and
# DigitalRewards), compared with the copy. Files the lab itself rewrites are compared by presence only. Read-only.
$script:CopyRewrittenFiles = @('Kingmaker_Data\app.info', 'Kingmaker_Data\globalgamemanagers', 'Kingmaker_Data\Managed\UnityModManager\Params.xml',
    'Kingmaker_Data\Managed\UnityModManager\Log.txt', 'steam_appid.txt')
function Compare-CopyWithSource($lab) {
    $sourceRoot = [IO.Path]::GetFullPath($lab.OwnerInstall).TrimEnd('\') + '\'
    $copyRoot = [IO.Path]::GetFullPath($lab.GameCopy).TrimEnd('\') + '\'
    $excluded = @(((Join-Path $sourceRoot 'Mods') + '\'), ((Join-Path $sourceRoot 'DigitalRewards') + '\'))
    $missing = @(); $mismatched = @(); $count = 0; $bytes = [long]0
    foreach ($file in @(Get-ChildItem -LiteralPath $sourceRoot -File -Recurse -Force)) {
        if (@($excluded | Where-Object { $file.FullName.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0) { continue }
        $relative = $file.FullName.Substring($sourceRoot.Length)
        $target = Join-Path $copyRoot $relative
        $count++; $bytes += $file.Length
        if (-not (Test-Path -LiteralPath $target -PathType Leaf)) { $missing += $relative; continue }
        if ($script:CopyRewrittenFiles -notcontains $relative -and (Get-Item -LiteralPath $target).Length -ne $file.Length) { $mismatched += $relative }
    }
    return [ordered]@{ files = $count; bytes = $bytes; missing = @($missing); size_mismatches = @($mismatched) }
}

function Write-CopyComplete($lab, [string] $How, $comparison) {
    if ($comparison.missing.Count -gt 0 -or $comparison.size_mismatches.Count -gt 0) {
        throw "The game copy is incomplete ($($comparison.missing.Count) missing, $($comparison.size_mismatches.Count) size mismatches; first: $(@($comparison.missing + $comparison.size_mismatches)[0])); it is left for inspection."
    }
    Assert-WritableDestination $lab.State $lab.CopyComplete 'Copy completion record'
    Write-JsonFile $lab.CopyComplete ([ordered]@{ how = $How; copy = [IO.Path]::GetFullPath($lab.GameCopy); source = $lab.OwnerInstall; files = $comparison.files; bytes = $comparison.bytes
        copy_identity = Get-CopyIdentityFingerprint $lab; utc = (Get-Date).ToUniversalTime().ToString('o') })
}

# The physical identity of the copy the completion record describes: the copy directory object and its executable
# (volume + file index), so a replaced or re-created copy never inherits an earlier copy's completion record.
function Get-CopyIdentityFingerprint($lab) {
    $links = [uint32]0
    return [ordered]@{ directory = [KmfFileIdentity]::Of($lab.GameCopy, [ref] $links); executable = [KmfFileIdentity]::Of((Join-Path $lab.GameCopy 'Kingmaker.exe'), [ref] $links) }
}

# The completion record must be readable and describe this very copy; anything else is stale or unexplained evidence
# and refuses before the copy changes.
function Assert-CopyComplete($lab) {
    if (-not (Test-Path -LiteralPath $lab.CopyComplete -PathType Leaf)) {
        throw "The game copy at $($lab.GameCopy) has no completion record (an interrupted or unexplained copy); it is left for inspection. Validate an existing complete copy with Initialize-GameCopy.ps1 -AdoptExistingCopy."
    }
    $record = $null
    try { $record = Get-Content -LiteralPath $lab.CopyComplete -Raw | ConvertFrom-Json } catch { }
    $identity = Get-OptionalValue $record @('copy_identity')
    $current = Get-CopyIdentityFingerprint $lab
    if (-not $identity -or [string] $identity.directory -cne [string] $current.directory -or [string] $identity.executable -cne [string] $current.executable -or
        -not [string]::Equals([IO.Path]::GetFullPath([string] $record.copy).TrimEnd('\'), [IO.Path]::GetFullPath($lab.GameCopy).TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase)) {
        throw "The copy completion record $($lab.CopyComplete) is stale, unreadable or describes another copy; it and the copy are left for inspection (remove the record after inspection, then validate with -AdoptExistingCopy)."
    }
}

# Supervised: an existing copy without a completion record (for example one created before the record existed) is
# validated file by file against the source; only a complete copy is recorded as complete. Nothing in the copy changes.
function Approve-ExistingCopy($lab) {
    Assert-CopyDestination $lab
    if (Test-Path -LiteralPath $lab.CopyComplete) { Assert-CopyComplete $lab; return 'The copy already has a valid completion record.' }
    Assert-NoLinksBelow $lab.GameCopy 'Existing game copy'
    $comparison = Compare-CopyWithSource $lab
    Write-CopyComplete $lab 'validated existing tree' $comparison
    return "Existing copy validated: $($comparison.files) files, $($comparison.bytes) bytes."
}

# The copy must be the lab's own physical copy: a valid destination, a different directory object from the owner's
# installation, and every descendant the lab writes physically inside it and unshared.
function Assert-GameCopy($lab) {
    Assert-CopyDestination $lab
    $copy = [IO.Path]::GetFullPath($lab.GameCopy).TrimEnd('\')
    Assert-FileExists (Join-Path $copy 'Kingmaker.exe') 'Game copy Kingmaker.exe'
    $links = [uint32]0
    if (Test-Path -LiteralPath $lab.OwnerInstall) {
        if ([KmfFileIdentity]::Of($copy, [ref] $links) -eq [KmfFileIdentity]::Of($lab.OwnerInstall, [ref] $links)) { throw 'The game copy is the same directory object as the owner installation.' }
    }
    foreach ($relative in $script:CopyWritableDescendants) {
        Assert-WritableDestination $copy (Join-Path $copy $relative) "Game copy $relative"
    }
    Assert-NoLinksBelow (Join-Path $copy 'Mods') 'Copy Mods'
    # Physical destinations first (so a link is reported as such), then the completion record for this very copy.
    Assert-CopyComplete $lab
}

# Unity resolves its startup profile (persistent data, PlayerPrefs, player log) from the copy's test company name before
# any harness code runs. That directory must physically be the test company's own: no link or junction on its path or
# below it, and never resolving into (or containing) the owner's Owlcat profile. Checked before launch.
function Assert-TestProfileDestination($lab) {
    # The path Unity will use comes from the copy's own identity (app.info: company, then product), not a constant.
    $identity = [IO.File]::ReadAllText((Join-Path $lab.GameCopy 'Kingmaker_Data\app.info')).Split("`n") | ForEach-Object { $_.Trim() }
    if ($identity.Count -lt 2 -or $identity[0] -cne $script:TestCompanyName -or -not $identity[1]) { throw "The copy's app.info does not name the test company and a product: $($identity -join ' / ')" }
    $expected = Join-Path (Join-Path (Split-Path -Parent (Split-Path -Parent $lab.OwnerData)) $identity[0]) $identity[1]
    if (-not [string]::Equals([IO.Path]::GetFullPath($expected).TrimEnd('\'), [IO.Path]::GetFullPath($lab.TestData).TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase)) {
        throw "Unity's startup profile from app.info ($expected) is not the lab's test profile ($($lab.TestData))."
    }
    $ownerCompany = Split-Path -Parent $lab.OwnerData
    Assert-NoReparsePoints $lab.TestData 'Unity test profile'
    $probe = [IO.Path]::GetFullPath($lab.TestData)
    while (-not (Test-Path -LiteralPath $probe)) { $probe = [IO.Path]::GetDirectoryName($probe); if (-not $probe) { throw "Unity test profile has no existing ancestor: $($lab.TestData)" } }
    $final = [KmfFileIdentity]::FinalPath($probe)
    $ownerFinal = if (Test-Path -LiteralPath $ownerCompany) { [KmfFileIdentity]::FinalPath($ownerCompany) } else { [IO.Path]::GetFullPath($ownerCompany) }
    if ((Test-PathInside $final $ownerFinal) -or ((Test-Path -LiteralPath $lab.TestData) -and (Test-PathInside $ownerFinal $final))) {
        throw "The Unity test profile resolves into the owner's profile ($final); refusing to launch."
    }
    if (Test-Path -LiteralPath $lab.TestData) {
        Assert-NoLinksBelow $lab.TestData 'Unity test profile'
        # Existing files Unity rewrites at startup (player logs, preferences) must not be hard-linked elsewhere.
        foreach ($file in @(Get-ChildItem -LiteralPath $lab.TestData -File -Recurse -Force)) { Assert-WritableDestination $lab.TestData $file.FullName 'Unity test profile file' }
    }
    return $final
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

# Creates a run-owned directory that must not exist yet (a fresh directory has no pre-existing leaves to validate),
# after checking where it would land; then re-checks it and its named children physically.
function New-RunDirectory($lab, [string] $Path, [string] $Label, [string[]] $Children = @()) {
    Assert-RunDirectory $lab $Path $Label
    if (Test-Path -LiteralPath $Path) { throw "$Label already exists; run directories are never reused: $Path" }
    [void] (New-Item -ItemType Directory -Path $Path)
    foreach ($child in $Children) { [void] (New-Item -ItemType Directory -Path (Join-Path $Path $child)) }
    Assert-RunDirectory $lab $Path $Label $Children
    Assert-NoLinksBelow $Path $Label
}

# Codex round 3, R3-F4: a run's journal (phase inventory) naming its evidence, profile and backup directories, written
# before any of them is created. The paths are checked first and an existing one refuses before anything is written (run
# directories are never reused), so the journal only ever names directories this launcher is about to create.
function New-RunJournal($lab, [string] $RunId) {
    $journal = [ordered]@{ runId = $RunId; evidence = (Join-Path $lab.Evidence $RunId); profile = (Join-Path $lab.Profiles $RunId)
        backup = (Join-Path $lab.Backups $RunId); phase = 'inventory'; launcherPid = $PID
        launcherStartUtc = (Get-Process -Id $PID).StartTime.ToUniversalTime().ToString('o'); startedUtc = (Get-Date).ToUniversalTime().ToString('o') }
    foreach ($pair in @(@($journal.evidence, 'Run evidence'), @($journal.profile, 'Run profile'), @($journal.backup, 'Run backup'))) {
        Assert-RunDirectory $lab $pair[0] $pair[1]
        if (Test-Path -LiteralPath $pair[0]) { throw "$($pair[1]) already exists; run directories are never reused: $($pair[0])" }
    }
    Write-JournalAtomic $lab $journal
    return $journal
}

# The directories a run journal names, created after the journal (R3-F4).
function New-RunDirectories($lab, $journal) {
    New-RunDirectory $lab $journal.evidence 'Run evidence'
    New-RunDirectory $lab $journal.profile 'Run profile' @('Saved Games')
    New-RunDirectory $lab $journal.backup 'Run backup'
    Assert-RunDirectory $lab $journal.profile 'Run profile' @('Saved Games', 'Areas')
}

# A launcher that stopped before staging (R29 (b), the owner's choice of 2026-12-26): the same "never staged" receipt the
# recovery shortcut writes, after the same checks (this lab's copy shows nothing staged, no launch is recorded, owner state
# equals its baseline where one was recorded), so the preflight can require a summary or a receipt for every run folder.
# Otherwise, or when a check itself fails, the journal stays for supervised -RecoverOnly and a warning says why (inside the
# launcher's cleanup the run's own error is the one reported). Returns 'receipt' or 'journal kept'.
function Complete-UnstagedRun($lab, $journal) {
    try {
        Assert-GameCopy $lab
        $evidence = [string] (Get-OptionalValue $journal @('evidence'))
        $baselineFile = if ($evidence) { Join-Path $evidence 'owner-inventory-before.json' } else { $null }
        $baselineRecorded = [bool] ($baselineFile -and (Test-Path -LiteralPath $baselineFile))
        $ownerUnchanged = if ($baselineRecorded) { (Compare-Inventory (ConvertTo-Inventory (Get-Content -LiteralPath $baselineFile -Raw | ConvertFrom-Json)) (Get-OwnerStateInventory $lab)).Count -eq 0 } else { $null }
        $launched = Test-LaunchRecorded $journal
        if ((Test-CopyUnstaged $lab) -and -not $launched -and (-not $baselineRecorded -or $ownerUnchanged)) {
            $receiptRecord = [ordered]@{ runId = [string] $journal.runId; phase = 'inventory'; journal_source = 'launcher'; copy_verified_unstaged = $true; launch_recorded = $false
                baseline_recorded = $baselineRecorded; owner_unchanged = $ownerUnchanged
                owner_comparison = $(if ($baselineRecorded) { 'measured: owner state equals the recorded baseline' } else { 'unmeasured: no owner baseline was recorded before the launcher stopped' })
                recordedUtc = (Get-Date).ToUniversalTime().ToString('o') }
            [void] (Write-RecoveryReceiptOnce $lab.State (Join-Path $lab.State ('recovered-' + [string] $journal.runId + '.json')) $receiptRecord @('runId', 'phase', 'copy_verified_unstaged', 'launch_recorded', 'baseline_recorded', 'owner_unchanged'))
            Remove-Journal $lab
            return 'receipt'
        }
        Write-Warning "Run $($journal.runId) stopped before staging, but the copy, a launch record or the owner state contradicts that; the journal stays for supervised -RecoverOnly."
    }
    catch { Write-Warning "Run $($journal.runId) stopped before staging; its never-staged receipt was not written ($($_.Exception.Message)); the journal stays for supervised -RecoverOnly." }
    return 'journal kept'
}

# A run-owned directory (profile, evidence, backup) and its named children: inside the lab, physically there, never
# inside the owner's data or install.
function Assert-RunDirectory($lab, [string] $Path, [string] $Label, [string[]] $Children = @()) {
    if (-not (Test-PathInside $Path $lab.Root)) { throw "$Label must be inside the lab: $Path" }
    if ((Test-PathInside $Path $lab.OwnerData) -or ($lab.OwnerInstall -and (Test-PathInside $Path $lab.OwnerInstall))) { throw "$Label resolves into the owner's data or installation: $Path" }
    Assert-WritableDestination $lab.Root $Path $Label
    foreach ($child in $Children) { Assert-WritableDestination $Path (Join-Path $Path $child) "$Label\$child" }
}

# Where a third-party mod is read from: the lab's own folder for it (<lab>\third-party-mods\<Name>) when one exists,
# otherwise the owner's installation (Mods\<Name>). Whichever it is, it is only read. A lab folder that exists is the
# source even when it then fails a check: a refused lab folder never falls back to the owner's installation.
function Resolve-ThirdPartyModSource($lab, [string] $Name) {
    $own = [IO.Path]::GetFullPath((Join-Path $lab.ThirdPartyMods $Name))
    if (Test-Path -LiteralPath $own) {
        if (-not (Test-Path -LiteralPath $own -PathType Container)) { throw "The lab's third-party-mods\$Name is not a folder; nothing to stage." }
        return [pscustomobject]@{ Path = $own; Label = "Lab third-party-mods\$Name"; Description = 'lab third-party-mods folder, copied read-only' }
    }
    if (-not $lab.OwnerInstall) { throw 'No owner installation is known and the lab keeps no copy of the mod; a third-party mod cannot be staged.' }
    $installed = [IO.Path]::GetFullPath((Join-Path (Join-Path $lab.OwnerInstall 'Mods') $Name))
    if (-not (Test-Path -LiteralPath $installed -PathType Container)) { throw "Neither the lab's third-party-mods nor the owner's installation has Mods\$Name; nothing to stage." }
    return [pscustomobject]@{ Path = $installed; Label = "Owner Mods\$Name"; Description = 'owner installation, copied read-only' }
}

# Copies one third-party mod into the copy's Mods from its source (Resolve-ThirdPartyModSource: the lab's own folder for
# it, or the owner's installed one), reading the source only (no link is followed on the source path, its ancestors or
# below it; nothing of the owner's is written), and returns the staged identity: where it was read from, the staged
# manifest's id and version (which must name the mod), the main assembly's and settings' hashes, and a file manifest
# verified against the source by relative path, size and hash. The destination must be new; the copy's Mods is emptied
# by restoration as for Flight's own files.
function Copy-ThirdPartyMod($lab, [string] $Name) {
    if ($Name -notmatch '^[A-Za-z0-9_.-]+$' -or $Name -match '^\.+$') { throw "Invalid third-party mod name '$Name'." }
    $resolved = Resolve-ThirdPartyModSource $lab $Name
    $source = $resolved.Path
    # The source and every ancestor up to its root must be real directories (a junction anywhere would redirect the read).
    $walk = Get-Item -LiteralPath $source -Force
    while ($walk) {
        if ($walk.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "$($resolved.Label)'s path contains a link or junction: $($walk.FullName)" }
        $walk = $walk.Parent
    }
    Assert-NoLinksBelow $source $resolved.Label
    # The destination is derived from the isolated copy itself, and the copy's Mods and every ancestor must be real
    # directories immediately before and after the copy (a junction swapped in would redirect the write).
    $Mods = [IO.Path]::GetFullPath((Join-Path $lab.GameCopy 'Mods'))
    $assertPhysical = {
        param($path, $label)
        $item = Get-Item -LiteralPath $path -Force
        while ($item) {
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "$label's path contains a link or junction: $($item.FullName)" }
            $item = $item.Parent
        }
    }
    & $assertPhysical $Mods "The copy's Mods"
    $destination = [IO.Path]::GetFullPath((Join-Path $Mods $Name))
    if (-not $destination.StartsWith($Mods.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Staging Mods\$Name would leave the copy's Mods." }
    if (Test-Path -LiteralPath $destination) { throw "The copy's Mods already holds $Name; staging needs a fresh folder." }
    # File by file: each directory is created and then checked to be a real directory under the checked Mods, and each
    # file is created exclusively (CreateNew) only after its parent chain is checked again, so a directory swapped for a
    # junction during staging stops the copy before a write goes through it. (Directory handles cannot be held across
    # .NET Framework file calls; the residual window is one file creation, and the post-copy checks below still apply.)
    [void] [IO.Directory]::CreateDirectory($destination)
    & $assertPhysical $destination "Staged Mods\$Name"
    foreach ($directory in @(Get-ChildItem -LiteralPath $source -Directory -Recurse -Force | Sort-Object { $_.FullName.Length })) {
        $target = Join-Path $destination ($directory.FullName.Substring($source.Length).TrimStart('\'))
        [void] [IO.Directory]::CreateDirectory($target)
        & $assertPhysical $target "Staged Mods\$Name"
    }
    foreach ($file in @(Get-ChildItem -LiteralPath $source -File -Recurse -Force)) {
        $target = Join-Path $destination ($file.FullName.Substring($source.Length).TrimStart('\'))
        & $assertPhysical (Split-Path -Parent $target) "Staged Mods\$Name"
        $in = [IO.File]::Open($file.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read)
        try {
            $out = [IO.File]::Open($target, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
            try { $in.CopyTo($out) } finally { $out.Dispose() }
        }
        finally { $in.Dispose() }
    }
    & $assertPhysical $destination "Staged Mods\$Name"
    Assert-NoLinksBelow $destination "Staged Mods\$Name"
    $relative = { param($root, $file) $file.FullName.Substring($root.Length).TrimStart('\') }
    $sourceFiles = @(Get-ChildItem -LiteralPath $source -File -Recurse -Force | ForEach-Object { [pscustomobject]@{ path = & $relative $source $_; length = $_.Length; sha256 = Get-Sha256 $_.FullName } } | Sort-Object path)
    $stagedFiles = @(Get-ChildItem -LiteralPath $destination -File -Recurse -Force | ForEach-Object { [pscustomobject]@{ path = & $relative $destination $_; length = $_.Length; sha256 = Get-Sha256 $_.FullName } } | Sort-Object path)
    $sourceText = ($sourceFiles | ForEach-Object { "$($_.path)|$($_.length)|$($_.sha256)" }) -join "`n"
    $stagedText = ($stagedFiles | ForEach-Object { "$($_.path)|$($_.length)|$($_.sha256)" }) -join "`n"
    if ($sourceText -cne $stagedText) { throw "Staged Mods\$Name differs from its source (by path, size or hash); the source changed during staging or the copy failed." }
    $infoFile = @(Get-ChildItem -LiteralPath $destination -File -Force | Where-Object { $_.Name -ieq 'Info.json' })[0]
    if (-not $infoFile) { throw "Staged Mods\$Name has no Info.json." }
    $info = Get-Content -LiteralPath $infoFile.FullName -Raw | ConvertFrom-Json
    if ([string] $info.Id -cne $Name) { throw "Staged Mods\$Name's manifest names '$($info.Id)'." }
    $assemblyName = [string] $info.AssemblyName
    if (-not $assemblyName -or $assemblyName -ne [IO.Path]::GetFileName($assemblyName) -or $assemblyName -match '\.\.') { throw "Staged Mods\$Name's assembly name '$assemblyName' is not a file in its folder." }
    $assembly = Join-Path $destination $assemblyName
    if (-not (Test-Path -LiteralPath $assembly -PathType Leaf)) { throw "Staged Mods\$Name has no $assemblyName." }
    $settings = Join-Path $destination 'settings.json'
    return [ordered]@{
        id = [string] $info.Id; version = [string] $info.Version; source = $resolved.Description
        assembly = $assemblyName; assembly_sha256 = Get-Sha256 $assembly
        settings_sha256 = $(if (Test-Path -LiteralPath $settings -PathType Leaf) { Get-Sha256 $settings } else { $null })
        files = $stagedFiles.Count; bytes = [long] (($stagedFiles | Measure-Object -Property length -Sum).Sum)
        manifest_sha256 = Get-StringSha256 $stagedText
    }
}

# SHA-256 of a string's UTF-8 bytes (lowercase hex).
function Get-StringSha256([string] $Text) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return (($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($Text)) | ForEach-Object { $_.ToString('x2') }) -join '') }
    finally { $sha.Dispose() }
}

# The copy's own staged mods folder: only what a run installs, emptied afterwards. Never follows a link.
function Clear-CopyMods($lab) {
    Assert-GameCopy $lab
    $mods = Join-Path $lab.GameCopy 'Mods'
    if (Test-Path -LiteralPath $mods) { Get-ChildItem -LiteralPath $mods -Force | Remove-Item -Recurse -Force }
    else { New-Item -ItemType Directory -Path $mods | Out-Null }
}

# The prepared loader-settings baseline must exist, be readable XML and sit physically in the lab state folder. Checked
# before a run declares anything staged, so a missing baseline refuses the run before the copy changes.
function Assert-ParamsBaseline($lab) {
    if (-not (Test-Path -LiteralPath $lab.ParamsBaseline -PathType Leaf)) { throw "No loader-settings baseline at $($lab.ParamsBaseline); run Initialize-GameCopy.ps1 (or -RecoverOnly -ReestablishParamsBaseline for a stranded run)." }
    Assert-WritableDestination $lab.State $lab.ParamsBaseline 'Loader-settings baseline'
    try { [void] ([xml] [IO.File]::ReadAllText($lab.ParamsBaseline)) } catch { throw "The loader-settings baseline is not readable XML: $($lab.ParamsBaseline)" }
}

# Prepares the copy's loader settings (no update check, no manager window, no per-mod settings) and records them as the
# baseline every restoration returns the copy to. Used by Initialize-GameCopy and by supervised recovery of a run
# stranded without a baseline; fails when the copy has no loader settings at all.
function Set-PreparedParams($lab) {
    Assert-GameCopy $lab
    $params = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml'
    if (-not (Test-Path -LiteralPath $params -PathType Leaf)) { throw "The copy has no loader settings at $params; the loader baseline cannot be established." }
    [xml] $xml = [IO.File]::ReadAllText($params)
    if (-not $xml.Param) { throw "The copy's loader settings have no Param element: $params" }
    foreach ($name in @('CheckUpdates', 'ShowOnStart')) {
        $node = $xml.Param.SelectSingleNode($name)
        if (-not $node) { $node = $xml.Param.AppendChild($xml.CreateElement($name)) }
        $node.InnerText = '0'
    }
    $mods = $xml.Param.SelectSingleNode('ModParams')
    if ($mods) { $mods.RemoveAll() }
    $xml.Save($params)
    Assert-WritableDestination $lab.State $lab.ParamsBaseline 'Loader-settings baseline'
    Copy-Item -LiteralPath $params -Destination $lab.ParamsBaseline -Force
    Assert-ParamsBaseline $lab
}

# Puts the copy's loader settings (Params.xml) back to the baseline recorded when the copy was prepared.
function Restore-CopyParams($lab) {
    Assert-GameCopy $lab
    $params = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml'
    Assert-ParamsBaseline $lab
    Copy-Item -LiteralPath $lab.ParamsBaseline -Destination $params -Force
    return ((Get-Sha256 $params) -eq (Get-Sha256 $lab.ParamsBaseline))
}

# --- owner-state inventory ----------------------------------------------------------------------------------------

function Add-EmptyMarker($Lines) {
    $list = [string[]] @($Lines)
    if ($list.Count -eq 0) { return ,([string[]] @('<empty>')) }
    return ,$list
}

# The content hash of an owner file; an unreadable file is an explicit '<unreadable>' that every comparison treats as a
# difference (an unavailable observation is never a clean one).
function Get-ContentHash([string] $Path) {
    try { return (Get-FileHash -LiteralPath $Path -Algorithm SHA256 -ErrorAction Stop).Hash } catch { return '<unreadable>' }
}

# relativePath|length|lastWriteTicks|sha256 for every file below a directory, in order (every file is hashed, whatever
# its size, so a change that keeps size and timestamp is still a difference).
function Get-TreeManifest([string] $Directory) {
    if (-not (Test-Path -LiteralPath $Directory)) { return ,([string[]] @('<absent>')) }
    $root = [IO.Path]::GetFullPath($Directory).TrimEnd('\') + '\'
    # An empty listing is the explicit '<empty>' line: an empty array does not survive a JSON round trip in PS 5.1.
    return Add-EmptyMarker @(Get-ChildItem -LiteralPath $Directory -File -Recurse -Force | Sort-Object FullName | ForEach-Object {
        $relative = $_.FullName.Substring($root.Length)
        '{0}|{1}|{2}|{3}' -f $relative, $_.Length, $_.LastWriteTimeUtc.Ticks, (Get-ContentHash $_.FullName)
    })
}

function Get-RegistryExport([string] $Key, [scriptblock] $Exporter = { param($k, $f) & reg.exe export $k $f /y 2>$null | Out-Null; $LASTEXITCODE }) {
    # A missing key is '<absent>'; a key that exists but cannot be exported is '<unreadable>' (inconclusive, never equal).
    $present = Test-Path -LiteralPath ('Registry::' + ($Key -replace '^HKCU\\', 'HKEY_CURRENT_USER\'))
    $file = [IO.Path]::GetTempFileName()
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'  # reg.exe reports a missing key on stderr; that is data here, not a failure
    try {
        $code = & $Exporter $Key $file
        if ($code -ne 0) { return ,([string[]] @($(if ($present) { '<unreadable>' } else { '<absent>' }))) }
        # Plain strings: Get-Content lines carry provider note properties that ConvertTo-Json would walk.
        return ,([string[]] @([IO.File]::ReadAllLines($file, [Text.Encoding]::Unicode)))
    }
    finally { $ErrorActionPreference = $previous; Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue }
}

# Everything of the owner's that a Kingmaker process could plausibly write, as ordered string lists. Steam accounts and
# their app 640820 remote-storage mirrors are enumerated afresh each time, so a mirror created during a run (or a new
# account) shows up as a difference against the baseline's '<absent>' or missing key.
function Get-OwnerStateInventory($lab) {
    $inventory = [ordered]@{
        owner_profile = Get-TreeManifest $lab.OwnerData
        owner_registry = Get-RegistryExport $lab.OwnerRegistry
        owner_install_mods = Get-TreeManifest (Join-Path $lab.OwnerInstall 'Mods')
        owner_install_loader = Get-TreeManifest (Join-Path $lab.OwnerInstall 'Kingmaker_Data\Managed\UnityModManager')
        owner_install_root = Add-EmptyMarker @(Get-ChildItem -LiteralPath $lab.OwnerInstall -File -Force | Sort-Object Name | ForEach-Object { '{0}|{1}|{2}|{3}' -f $_.Name, $_.Length, $_.LastWriteTimeUtc.Ticks, (Get-ContentHash $_.FullName) })
    }
    if ($lab.SteamUserdata -and (Test-Path -LiteralPath $lab.SteamUserdata)) {
        foreach ($account in @(Get-ChildItem -LiteralPath $lab.SteamUserdata -Directory -Force | Sort-Object Name)) {
            $inventory["steam_remote_$($account.Name)"] = Get-TreeManifest (Join-Path $account.FullName '640820\remote')
        }
    }
    return $inventory
}

# A Steam account's app mirror absent on one side and the whole account absent on the other are the same state: no
# app 640820 mirror. Any mirror that exists (empty or populated) stays a difference against its absence.
function Get-InventoryLines($inventory, [string] $Key) {
    if ($inventory.Contains($Key)) { return ,([string[]] @($inventory[$Key])) }
    if ($Key.StartsWith('steam_remote_')) { return ,([string[]] @('<absent>')) }
    return ,([string[]] @('<key absent>'))
}

function ConvertTo-Inventory($json) {
    $table = [ordered]@{}
    foreach ($p in $json.PSObject.Properties) { $table[$p.Name] = [string[]] @($p.Value) }
    return $table
}

# Exact, ordered comparison: every key's line list must be identical (same lines, same order, same count). Returns the
# complete delta per differing key: every removed and every added line (path, size, timestamp, hash), or an ordering
# note when only the order changed; an unreadable owner file is always a difference. Bounded per key, with the count.
function Compare-Inventory($before, $after) {
    $differences = @()
    $keys = @(@($before.Keys) + @($after.Keys | Where-Object { -not $before.Contains($_) }))
    foreach ($key in $keys) {
        $a = Get-InventoryLines $before $key
        $b = Get-InventoryLines $after $key
        $same = $a.Count -eq $b.Count
        if ($same) { for ($i = 0; $i -lt $a.Count; $i++) { if (-not (Test-OrdinalEqual $a[$i] $b[$i])) { $same = $false; break } } }
        $unreadable = @($b | Where-Object { $_.EndsWith('<unreadable>') })
        foreach ($line in $unreadable) { $differences += "${key}: unreadable after the run (inconclusive, counted as a difference) '$line'" }
        if ($same) { continue }
        $counts = New-Object 'System.Collections.Generic.Dictionary[string,int]' ([StringComparer]::Ordinal)
        foreach ($line in $b) { $n = 0; [void] $counts.TryGetValue($line, [ref] $n); $counts[$line] = $n + 1 }
        $removed = @()
        foreach ($line in $a) { $n = 0; if ($counts.TryGetValue($line, [ref] $n) -and $n -gt 0) { $counts[$line] = $n - 1 } else { $removed += $line } }
        $added = @()
        foreach ($line in $b) { $n = $counts[$line]; if ($n -gt 0) { $counts[$line] = $n - 1; $added += $line } }
        if ($removed.Count -eq 0 -and $added.Count -eq 0) { $differences += "${key}: same lines in a different order (counts $($a.Count)/$($b.Count))"; continue }
        $entries = @(@($removed | ForEach-Object { "${key}: removed '$_'" }) + @($added | ForEach-Object { "${key}: added '$_'" }))
        $differences += @($entries)
    }
    return ,$differences
}

# True when two inventories are identical. Compare-Inventory returns its difference list as one array (`return ,$x`):
# wrapping the call in @() counts that array as a single item and reports a change every time.
function Test-InventoryUnchanged($before, $after) { return (Compare-Inventory $before $after).Count -eq 0 }

# The owner's save files (path|size|time|hash lines) in an inventory.
function Get-SaveLines($inventory) { return ,([string[]] @(@($inventory.owner_profile) | Where-Object { $_ -match '\.zks\|' })) }

# The saves a new session must find unchanged: the owner's recorded snapshot when it was taken after the newest run,
# otherwise that run's closing inventory. A later run supersedes the snapshot.
function Resolve-SaveBaseline([string] $LatestRunId, $RunEnd, $Snapshot) {
    if ($Snapshot -and ([string] $Snapshot.after_run) -ceq $LatestRunId) {
        return [pscustomobject]@{ Source = "owner snapshot $($Snapshot.taken_utc)"; Saves = [string[]] @($Snapshot.saves) }
    }
    return [pscustomobject]@{ Source = "run $LatestRunId"; Saves = Get-SaveLines $RunEnd }
}

function Get-InventoryDigest($inventory) {
    $text = ($inventory.Keys | ForEach-Object { $_ + "`n" + (@($inventory[$_]) -join "`n") }) -join "`n--`n"
    $hasher = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($hasher.ComputeHash([Text.Encoding]::UTF8.GetBytes($text)))).Replace('-', '').ToLowerInvariant() }
    finally { $hasher.Dispose() }
}

# --- transaction ownership ----------------------------------------------------------------------------------------

# Replaces the journal atomically: the new state goes to <journal>.tmp, then File.Replace swaps it in (keeping the old
# one as <journal>.bak) or, for the first write, a plain move. An interruption leaves the old journal, the new one, or a
# .tmp/.bak that Read-Journal still recovers.
function Write-JournalAtomic($lab, $journal) {
    Assert-StateDirectory $lab
    $temp = $lab.Journal + '.tmp'
    foreach ($leaf in @($lab.Journal, $temp, ($lab.Journal + '.bak'))) { Assert-WritableDestination $lab.State $leaf 'Journal file' }
    # An existing temporary generation is unexplained (no writer leaves one behind except an interrupted swap, which
    # recovery reads first): it is preserved and the write refuses.
    if (Test-Path -LiteralPath $temp) { throw "An unexplained journal generation exists ($temp); it is left for recovery or inspection." }
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes(($journal | ConvertTo-Json -Depth 12))
    $stream = [IO.File]::Open($temp, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) } finally { $stream.Dispose() }
    if (Test-Path -LiteralPath $lab.Journal) { [IO.File]::Replace($temp, $lab.Journal, $lab.Journal + '.bak') }
    else { [IO.File]::Move($temp, $lab.Journal) }
}

# Sets a journal field whether the journal is the launcher's ordered table or one read back from disk.
function Set-JournalValue($journal, [string] $Name, $Value) {
    if ($journal -is [System.Collections.IDictionary]) { $journal[$Name] = $Value }
    else { $journal | Add-Member -NotePropertyName $Name -NotePropertyValue $Value -Force }
}

function Read-JournalFile([string] $Path) {
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    try { return Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json } catch { return $null }
}

# The journal, or after an interrupted replacement the newest readable leftover (.tmp is the state being written,
# .bak the state it replaced).
function Read-Journal($lab) { return (Read-JournalWithSource $lab).Journal }

$script:JournalPhaseOrder = @{ inventory = 0; staged = 1; running = 2; restoring = 3; leak = 4 }

# The journal and where it came from; every generation is classified before any caller mutates anything. A .tmp
# generation is only ever the next state being written (a write creates it, then swaps it in), so a same-run .tmp at
# the current phase or later is the interrupted swap's intended state and is taken (Source 'tmp-newer'), including a
# same-phase update; a same-run .tmp at an earlier phase cannot arise and is unexplained. The current journal, when
# present, is authoritative over .bak: if it exists but cannot be read, no older generation stands in for it. Without a
# current journal: an unreadable .tmp is never passed over for the older .bak (nothing is returned and both are
# preserved); a readable .tmp is taken; .bak is used only when there is no .tmp. A leftover of another run, or an
# unreadable leftover, is unexplained and listed so callers preserve it.
function Read-JournalWithSource($lab) {
    $result = [pscustomobject]@{ Journal = $null; Source = $null; Unexplained = @() }
    $tmpPath = $lab.Journal + '.tmp'; $bakPath = $lab.Journal + '.bak'
    $hasTmp = Test-Path -LiteralPath $tmpPath; $hasBak = Test-Path -LiteralPath $bakPath
    $tmp = if ($hasTmp) { Read-JournalFile $tmpPath } else { $null }
    $bak = if ($hasBak) { Read-JournalFile $bakPath } else { $null }
    if (Test-Path -LiteralPath $lab.Journal) {
        $current = Read-JournalFile $lab.Journal
        if (-not $current) { return $result }
        $result.Journal = $current; $result.Source = 'current'
        if ($hasBak -and (-not $bak -or [string] $bak.runId -cne [string] $current.runId)) { $result.Unexplained += $bakPath }
        if ($hasTmp) {
            if (-not $tmp -or [string] $tmp.runId -cne [string] $current.runId) { $result.Unexplained += $tmpPath }
            elseif ($script:JournalPhaseOrder[[string] $tmp.phase] -ge $script:JournalPhaseOrder[[string] $current.phase]) { $result.Journal = $tmp; $result.Source = 'tmp-newer' }
            else { $result.Unexplained += $tmpPath }
        }
        return $result
    }
    if ($hasTmp -and -not $tmp) {
        # The newest generation is unreadable: never fall back past it.
        $result.Unexplained += $tmpPath
        if ($hasBak) { $result.Unexplained += $bakPath }
        return $result
    }
    if ($tmp) {
        $result.Journal = $tmp; $result.Source = 'tmp'
        if ($hasBak -and (-not $bak -or [string] $bak.runId -cne [string] $tmp.runId)) { $result.Unexplained += $bakPath }
        return $result
    }
    if ($bak) { $result.Journal = $bak; $result.Source = 'bak' }
    elseif ($hasBak) { $result.Unexplained += $bakPath }
    return $result
}

function Test-JournalPresent($lab) {
    return @(@($lab.Journal, ($lab.Journal + '.tmp'), ($lab.Journal + '.bak')) | Where-Object { Test-Path -LiteralPath $_ }).Count -gt 0
}

# Removes the stale generations (.bak, then .tmp) before the authoritative journal, so an interruption can only leave
# the newest state behind, never fall back to an older one.
function Remove-Journal($lab) {
    # Only generations of the same run as the authoritative journal are removed; anything else is preserved (refused).
    $state = Read-JournalWithSource $lab
    if ($state.Unexplained.Count -gt 0) { throw "Unexplained journal generations are preserved: $($state.Unexplained -join ', ')" }
    foreach ($candidate in @(($lab.Journal + '.bak'), ($lab.Journal + '.tmp'), $lab.Journal)) {
        if (Test-Path -LiteralPath $candidate) { Remove-Item -LiteralPath $candidate -Force }
    }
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

# What would conflict with a Flight run right now: a lost reservation (when one is given), a sibling lab's lock file (an
# optional check, for labs that are present), or a game/loader process other than the one Flight launched
# ($OwnProcessId). Empty when there is none.
function Get-Contention($lab, [int] $OwnProcessId = 0, $Reservation = $null) {
    $conflicts = @()
    if ($Reservation -and -not (Test-NativeReservationHeld $lab $Reservation)) { $conflicts += "lost the Kingmaker native-test reservation $($lab.Reservation.RecordPath)" }
    foreach ($lock in @($lab.ForeignLocks)) {
        if (Test-Path -LiteralPath $lock) { $conflicts += "sibling lock $lock" }
    }
    foreach ($name in @($lab.ProcessNames)) {
        foreach ($process in @(Get-Process -Name $name -ErrorAction SilentlyContinue)) {
            if ($process.Id -ne $OwnProcessId) { $conflicts += "process $name ($($process.Id))" }
        }
    }
    return ,$conflicts
}

function Assert-NoContention($lab, [int] $OwnProcessId = 0, [string] $When = 'before staging', $Reservation = $null) {
    $conflicts = Get-Contention $lab $OwnProcessId $Reservation
    if ($conflicts.Count -gt 0) { throw "Runtime contention $When`: $($conflicts -join '; ')" }
}

# --- neutral reservation ------------------------------------------------------------------------------------------

# Runs $Body while holding the reservation mutex (a short critical section around the lease record, never held across a
# transaction). A mutex abandoned by a dead holder is owned all the same; the record, written atomically, stays the
# authority. A busy or inaccessible mutex refuses.
function Invoke-UnderReservationMutex($convention, [scriptblock] $Body) {
    $mutex = New-Object System.Threading.Mutex($false, $convention.MutexName)
    $owned = $false
    try {
        try { $owned = $mutex.WaitOne([TimeSpan]::FromSeconds(10)) }
        catch [System.Threading.AbandonedMutexException] { $owned = $true }
        if (-not $owned) { throw "The Kingmaker native-test reservation mutex stayed busy: $($convention.MutexName)" }
        return (& $Body)
    }
    finally {
        if ($owned) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
    }
}

# The lease record, or $null when the resources are free. A record that is unreadable, of another protocol (compared
# exactly) or missing a well-formed required field is ambiguous: it refuses, and no participant ever removes it.
function Read-ReservationRecord($convention) {
    if (-not (Test-Path -LiteralPath $convention.RecordPath)) { return $null }
    $record = $null
    try { $record = [IO.File]::ReadAllText($convention.RecordPath, [Text.UTF8Encoding]::new($false, $true)) | ConvertFrom-Json } catch { }
    $valid = $false
    if ($record -is [pscustomobject]) {
        $names = @($record.PSObject.Properties.Name)
        $valid = @(@('protocol', 'lab', 'runId', 'token', 'holderProcessId', 'holderStartUtc') | Where-Object { $names -notcontains $_ }).Count -eq 0
        if ($valid) {
            $valid = ($record.protocol -is [string]) -and ($record.protocol -ceq $script:ReservationProtocol) -and
                ($record.lab -is [string]) -and ($record.lab -cmatch '^[A-Za-z][A-Za-z0-9.-]{0,63}$') -and
                ($record.token -is [string]) -and ($record.token -cmatch '^\S{1,128}$') -and
                (($record.lab -cne $script:ReservationLab) -or ($record.token -cmatch '^[0-9a-f]{32}$')) -and
                (($record.holderProcessId -is [int]) -or ($record.holderProcessId -is [long])) -and ($record.holderProcessId -gt 0) -and
                ($record.holderStartUtc -is [string])
        }
    }
    if (-not $valid) {
        throw "The Kingmaker native-test reservation record is unreadable, malformed or of an unknown protocol; it is left for the owner: $($convention.RecordPath)"
    }
    return $record
}

# Whether the process that wrote a record may still be running. Gone only when no process has that PID, or one does but
# demonstrably started at another time (a reused PID); an unparsable start time or an inconclusive lookup counts as
# alive.
function Test-ReservationHolderAlive($record) {
    $process = Get-Process -Id ([int] $record.holderProcessId) -ErrorAction SilentlyContinue
    if (-not $process) { return $false }
    $recorded = [datetime]::MinValue
    if (-not [datetime]::TryParseExact([string] $record.holderStartUtc, 'o', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::RoundtripKind, [ref] $recorded)) { return $true }
    try { return ($process.StartTime.ToUniversalTime() -eq $recorded.ToUniversalTime()) } catch { return $true }
}

# Reserves the shared Kingmaker native-test resources for this Flight transaction, or refuses with the holder. A present
# record means reserved whoever wrote it and whether or not its writer still runs: an abandoned reservation is not proof
# that its transaction restored. Only recovery adopts a record, and only this Flight lab root's own record whose
# launcher is gone (Invoke-Recovery then restores through the journal before anything is admitted).
function Enter-NativeReservation($lab, [string] $RunId, [string] $Purpose, [switch] $Recovery, [string] $TransactionRunId = '') {
    $convention = $lab.Reservation
    return Invoke-UnderReservationMutex $convention {
        $directory = Split-Path -Parent $convention.RecordPath
        [IO.Directory]::CreateDirectory($directory) | Out-Null
        Assert-NoReparsePoints $directory 'Reservation directory'
        $existing = Read-ReservationRecord $convention
        if ($existing) {
            # Only this lab root's own record: another Flight checkout on the machine has its own journal to recover.
            $sameRoot = ($existing.PSObject.Properties.Name -contains 'labRoot') -and ([string] $existing.labRoot -eq [string] $lab.Root)
            $adoptable = $Recovery -and $existing.lab -ceq $script:ReservationLab -and $sameRoot -and -not (Test-ReservationHolderAlive $existing)
            if (-not $adoptable) {
                throw "Kingmaker native-test resources are reserved by $($existing.lab) run $($existing.runId) ($($existing.purpose); process $($existing.holderProcessId); since $($existing.createdUtc)); $($convention.RecordPath)"
            }
            # Under the mutex: the adopted record must belong to the transaction being recovered (its own run, or an
            # earlier recovery of that same transaction); anything else is left exactly as found. A Flight lease always
            # records its transaction: one without a well-formed transaction identity is never adopted, journal or not.
            $names = @($existing.PSObject.Properties.Name)
            if (-not (($names -contains 'transactionRunId') -and ($existing.transactionRunId -is [string]) -and ($existing.transactionRunId -cmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,127}$'))) {
                throw "The Flight reservation record has no transaction identity; it is left for inspection: $($convention.RecordPath)"
            }
            $existingTransaction = [string] $existing.transactionRunId
            if ($TransactionRunId -and $existingTransaction -cne $TransactionRunId) {
                throw "The reservation record belongs to transaction $existingTransaction, not $TransactionRunId; it is left for inspection: $($convention.RecordPath)"
            }
        }
        $transaction = if ($existing) { Get-ReservationTransaction $existing } elseif ($TransactionRunId) { $TransactionRunId } else { $RunId }
        $record = [ordered]@{
            protocol = $script:ReservationProtocol; lab = $script:ReservationLab; labRoot = [string] $lab.Root; runId = $RunId; purpose = $Purpose
            transactionRunId = $transaction
            token = [guid]::NewGuid().ToString('N'); holderProcessId = $PID
            holderStartUtc = (Get-Process -Id $PID).StartTime.ToUniversalTime().ToString('o'); host = $env:COMPUTERNAME
            createdUtc = (Get-Date).ToUniversalTime().ToString('o')
            adopted = $(if ($existing) { [ordered]@{ runId = $existing.runId; token = $existing.token; holderProcessId = $existing.holderProcessId } } else { $null })
            # Every token this lease has superseded for its transaction, carried through repeated adoptions, so the
            # original launcher's lock stays corroborated when an earlier recovery was refused before replacing it.
            adoptedTokens = @($(if ($existing) { @(Get-AdoptedTokens $existing) + @([string] $existing.token) } else { @() }))
        }
        $temporary = $convention.RecordPath + '.' + $record.token + '.tmp'
        $bytes = [Text.UTF8Encoding]::new($false).GetBytes(($record | ConvertTo-Json -Depth 4))
        $stream = [IO.File]::Open($temporary, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
        try { $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) } finally { $stream.Dispose() }
        if ($existing) { [IO.File]::Replace($temporary, $convention.RecordPath, [NullString]::Value) }
        else { [IO.File]::Move($temporary, $convention.RecordPath) }
        [pscustomobject] $record
    }
}

# The original transaction a reservation record stands for: its transactionRunId when recorded (carried through every
# adoption), otherwise its own run id.
function Get-ReservationTransaction($record) {
    if (($record.PSObject.Properties.Name -contains 'transactionRunId') -and $record.transactionRunId) { return [string] $record.transactionRunId }
    return [string] $record.runId
}

# Whether the record is still this transaction's own (a lost reservation is contention: another writer or the owner).
function Test-NativeReservationHeld($lab, $reservation) {
    if (-not $reservation) { return $false }
    try { $record = Read-ReservationRecord $lab.Reservation } catch { return $false }
    return ($null -ne $record -and $record.lab -ceq $script:ReservationLab -and $record.token -ceq $reservation.token)
}

# Releases this transaction's reservation. A record that is no longer its own is left alone and reported.
function Exit-NativeReservation($lab, $reservation) {
    Invoke-UnderReservationMutex $lab.Reservation {
        $record = Read-ReservationRecord $lab.Reservation
        if (-not $record -or $record.lab -cne $script:ReservationLab -or $record.token -cne $reservation.token) {
            $holder = if ($record) { "$($record.lab) run $($record.runId)" } else { 'nobody' }
            throw "The Kingmaker native-test reservation is no longer this transaction's (now: $holder); it is left alone."
        }
        Remove-Item -LiteralPath $lab.Reservation.RecordPath -Force
    }
}

# --- transaction admission ----------------------------------------------------------------------------------------

# A fixture is chosen by file name only, among the masters in the lab's fixtures folder: never by a path.
function Assert-FixtureName([string] $Fixture) {
    if ($Fixture -cnotmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,120}\.zks$') { throw "The fixture must be the file name of a save (.zks) in the lab's fixtures folder, not a path: '$Fixture'." }
}

# The fixture master a run loads: chosen by file name, and physically a file of the lab's own fixtures folder. The
# folder is inside the lab with no link or junction on its path, the master is inside that folder, is not a link and is
# not hard-linked to a file elsewhere. So the selector cannot reach a save outside the lab's fixture collection (an
# owner's campaign save, for instance) under a valid name: such a master is refused before it is hashed or copied.
function Resolve-FixtureMaster($lab, [string] $Fixture) {
    Assert-FixtureName $Fixture
    $path = Join-Path $lab.Fixtures $Fixture
    Assert-FileExists $path 'Fixture master'
    # The repository's physical-containment check (named for destinations; it writes nothing): resolved location inside
    # the root, no reparse point on the path, and a single hard link for a file.
    Assert-WritableDestination $lab.Root $lab.Fixtures 'Fixtures folder'
    Assert-WritableDestination $lab.Fixtures $path 'Fixture master'
    return $path
}

# Whether the native gate runs a scenario: every scenario the verdict has required checks for, except the supervised
# fixture tool (the one run that writes a save; it is run by hand).
# Scenarios whose expectations a later sprint replaced (their verdict rules stay for the recorded results). Sprint 16
# continuation (Pro review R13): the forced-grounding real-time contract of Sprint 13 is replaced by s16-realtime-spell-open.
$script:RetiredScenarios = @('s13-fly-realtime-open')

function Test-GateScenario([string] $Scenario) {
    return ($Scenario -cne 's00-make-fixture') -and (@($script:RequiredChecks.Keys) -ccontains $Scenario) -and ($Scenario -cnotin $script:RetiredScenarios)
}

# Copies the fixture master into the run profile and verifies the staged bytes against the master's recorded identity;
# returns the staged copy's hash.
function Copy-FixtureVerified([string] $Source, [string] $Destination, [string] $ExpectedSha256) {
    Copy-Item -LiteralPath $Source -Destination $Destination
    Set-ItemProperty -LiteralPath $Destination -Name IsReadOnly -Value $false
    $staged = Get-Sha256 $Destination
    if ($staged -ne $ExpectedSha256) { throw "The staged fixture ($staged) is not the recorded master ($ExpectedSha256); nothing was launched." }
    return $staged
}

# Whether the running process with this id started exactly at the recorded time (an unparsable time never matches).
function Test-ProcessStartMatches([int] $ProcessId, [string] $StartUtc) {
    $process = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    $recorded = [datetime]::MinValue
    if (-not $process -or -not [datetime]::TryParseExact($StartUtc, 'o', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::RoundtripKind, [ref] $recorded)) { return $false }
    try { return ($process.StartTime.ToUniversalTime() -eq $recorded.ToUniversalTime()) } catch { return $false }
}

# Whether a process with this id and (when known) this start time still runs. Unknown start time: alive if the id exists.
function Test-ProcessAlive([int] $ProcessId, [string] $StartUtc) {
    if ($ProcessId -le 0) { return $false }
    $process = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    if (-not $process) { return $false }
    $recorded = [datetime]::MinValue
    if (-not $StartUtc -or -not [datetime]::TryParseExact($StartUtc, 'o', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::RoundtripKind, [ref] $recorded)) { return $true }
    try { return ($process.StartTime.ToUniversalTime() -eq $recorded.ToUniversalTime()) } catch { return $true }
}

# A run's journal must name only directories derived from the validated lab and its own run id; existing destinations
# and the leaves restoration writes must be physically inside them and unshared. Refuses before anything is written.
function Assert-RunRecordPaths($lab, $journal) {
    $runId = [string] (Get-OptionalValue $journal @('runId'))
    if ($runId -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,127}$') { throw "The journal's run id is not a run id: '$runId'; the journal is left for inspection." }
    foreach ($field in @(@{ name = 'evidence'; root = $lab.Evidence }, @{ name = 'backup'; root = $lab.Backups }, @{ name = 'profile'; root = $lab.Profiles })) {
        $value = [string] (Get-OptionalValue $journal @($field.name))
        if (-not $value) { continue }
        $expected = [IO.Path]::GetFullPath((Join-Path $field.root $runId))
        if (-not [string]::Equals([IO.Path]::GetFullPath($value).TrimEnd('\'), $expected.TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase)) {
            throw "The journal's $($field.name) directory '$value' is not this lab's directory for run $runId ($expected); the journal is left for inspection."
        }
        Assert-RunDirectory $lab $value "Run $($field.name)"
        if (Test-Path -LiteralPath $value) { Assert-NoLinksBelow $value "Run $($field.name)" }
    }
    $evidence = [string] (Get-OptionalValue $journal @('evidence'))
    if ($evidence -and (Test-Path -LiteralPath $evidence)) {
        foreach ($leaf in @(Get-ChildItem -LiteralPath $evidence -File -Recurse -Force)) { Assert-WritableDestination $evidence $leaf.FullName "Run evidence file" }
    }
}

# Whether a lock belongs to a lease: the lease's own token, or the token the lease adopted when that adoption was for
# the lock's own transaction (a recovery interrupted after replacing the lease and before replacing the lock).
function Test-LockMatchesLease($lock, $record) {
    # Both paths (the lease's own token, or a token it superseded) require the lock and lease to name one transaction.
    $lockTransaction = if (($lock.PSObject.Properties.Name -contains 'transactionRunId') -and $lock.transactionRunId) { [string] $lock.transactionRunId } else { [string] $lock.runId }
    if ((Get-ReservationTransaction $record) -cne $lockTransaction) { return $false }
    if ([string] $lock.reservation -ceq [string] $record.token) { return $true }
    return @(Get-AdoptedTokens $record) -ccontains [string] $lock.reservation
}

# The tokens a lease superseded for its transaction: the recorded chain plus the directly adopted token.
function Get-AdoptedTokens($record) {
    $names = @($record.PSObject.Properties.Name)
    $tokens = @()
    if ($names -contains 'adoptedTokens') { $tokens += @($record.adoptedTokens | Where-Object { $_ -is [string] -and $_ }) }
    if (($names -contains 'adopted') -and $record.adopted -and $record.adopted.token) { $tokens += [string] $record.adopted.token }
    return $tokens
}

# Before recovery adopts anything: the abandoned resources must corroborate one another as a single Flight transaction
# whose launcher is gone. An unrecognized lock, a lock, journal or reservation naming different runs, or a launcher
# that still runs refuses, and every artifact is left exactly as found for inspection.
function Assert-RecoveryAdmissible($lab) {
    $journal = Read-Journal $lab
    $lock = $null
    if (Test-Path -LiteralPath $lab.Lock) {
        if (Test-LockHeld $lab) { throw "A live Flight launcher holds $($lab.Lock); recovery refuses to interfere." }
        try { $lock = [IO.File]::ReadAllText($lab.Lock) | ConvertFrom-Json } catch { $lock = $null }
        $names = if ($lock -is [pscustomobject]) { @($lock.PSObject.Properties.Name) } else { @() }
        if (@(@('runId', 'pid', 'reservation') | Where-Object { $names -notcontains $_ }).Count -gt 0) {
            throw "The Flight lock $($lab.Lock) is not a recognizable Flight transaction lock; it is left for inspection."
        }
        if (Test-ProcessAlive ([int] $lock.pid) ([string] (Get-OptionalValue $lock @('pidStartUtc')))) { throw "The launcher named by $($lab.Lock) (process $($lock.pid)) still runs; recovery refuses." }
    }
    $record = Read-ReservationRecord $lab.Reservation
    $ours = $record -and $record.lab -ceq $script:ReservationLab -and ($record.PSObject.Properties.Name -contains 'labRoot') -and ([string] $record.labRoot -eq [string] $lab.Root)
    $journalState = Read-JournalWithSource $lab
    if ($journalState.Unexplained.Count -gt 0) { throw "Unexplained journal generations are preserved: $($journalState.Unexplained -join ', ')" }
    # A lone lock (no journal) is adopted only when this lab's reservation corroborates it: the same token, or a
    # recovery lease that adopted exactly that token for the same transaction (the lease-to-lock handoff).
    if ($lock -and -not $journal) {
        if (-not $ours -or -not (Test-LockMatchesLease $lock $record)) { throw "The Flight lock $($lab.Lock) has no journal and no corroborating reservation; it is left for inspection." }
    }
    if ($journal) {
        $launcher = [int] (Get-OptionalValue $journal @('launcherPid'))
        if (Test-ProcessAlive $launcher ([string] (Get-OptionalValue $journal @('launcherStartUtc')))) { throw "The launcher of run $($journal.runId) (process $launcher) still runs; recovery refuses." }
        $lockTransaction = if (-not $lock) { $null } elseif (($lock.PSObject.Properties.Name -contains 'transactionRunId') -and $lock.transactionRunId) { [string] $lock.transactionRunId } else { [string] $lock.runId }
        if ($lock -and $lockTransaction -cne [string] $journal.runId) { throw "The Flight lock names transaction $lockTransaction but the journal names run $($journal.runId); both are left for inspection." }
        # The reservation must stand for the journal's own transaction (its run, or a recovery that carried its identity).
        if ($ours -and (Get-ReservationTransaction $record) -cne [string] $journal.runId) {
            throw "The reservation names run $($record.runId) but the journal names run $($journal.runId); both are left for inspection."
        }
        Assert-RunRecordPaths $lab $journal
    }
    if ($lock -and $ours -and -not (Test-LockMatchesLease $lock $record)) {
        throw "The Flight lock belongs to reservation $($lock.reservation), not the recorded one; both are left for inspection."
    }
}

# One acquisition order for preparation, scenarios and recovery: the neutral reservation, then the Flight lock (kept
# open, unshared, until Exit-RuntimeLock); then, under both, contention (game processes; sibling lock files when those
# labs are present) and interrupted runs, refusing before any mutation. -Recovery adopts Flight's own stale reservation
# and lock left by a dead launcher (never ones a live process holds) and tolerates the journal it is recovering.
# The runtime-state folder: inside the lab and link-free, checked before it is created and again after.
function Assert-StateDirectory($lab) {
    Assert-WritableDestination $lab.Root $lab.State 'Runtime state'
    [IO.Directory]::CreateDirectory($lab.State) | Out-Null
    Assert-NoReparsePoints $lab.State 'Runtime state'
    Assert-WritableDestination $lab.Root $lab.State 'Runtime state'
}

function Enter-RuntimeTransaction($lab, [string] $Purpose, [switch] $Recovery, [string] $RunId = '', [string] $TransactionRunId = '') {
    # The destinations are qualified (nearest existing ancestor) before anything is created; the state folder itself is
    # created only once the reservation is held, so a refused entry leaves no trace in the lab.
    Assert-WritableDestination $lab.Root $lab.State 'Runtime state'
    Assert-WritableDestination $lab.Root $lab.Lock 'Flight lock'
    if (-not $RunId) { $RunId = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssfffZ') + '-' + ($Purpose -replace '[^A-Za-z0-9.-]', '-') }
    $reservation = Enter-NativeReservation $lab $RunId $Purpose -Recovery:$Recovery -TransactionRunId $TransactionRunId
    $held = [pscustomobject]@{ Stream = $null; Purpose = $Purpose; RunId = $RunId; Reservation = $reservation }
    try {
        # Contention refuses before the state folder exists (a refused entry leaves no trace in the lab).
        Assert-NoContention $lab 0 'at entry' $reservation
        Assert-StateDirectory $lab
        Assert-WritableDestination $lab.State $lab.Lock 'Flight lock'
        if ((Test-Path -LiteralPath $lab.Lock) -and $Recovery) {
            if (Test-LockHeld $lab) { throw "A live Flight launcher holds $($lab.Lock); recovery refuses to interfere." }
            # Corroborated by Assert-RecoveryAdmissible before the reservation was adopted; its bytes go into the record.
            $held | Add-Member -NotePropertyName AdoptedLock -NotePropertyValue ([IO.File]::ReadAllText($lab.Lock))
            Remove-Item -LiteralPath $lab.Lock -Force
        }
        try { $held.Stream = [IO.File]::Open($lab.Lock, [IO.FileMode]::CreateNew, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None) }
        catch [IO.IOException] { throw "Another Flight transaction holds or left $($lab.Lock) (recover with -RecoverOnly)." }
        $bytes = [Text.Encoding]::UTF8.GetBytes((@{ purpose = $Purpose; runId = $RunId; transactionRunId = [string] $reservation.transactionRunId; pid = $PID; pidStartUtc = (Get-Process -Id $PID).StartTime.ToUniversalTime().ToString('o'); reservation = $reservation.token; createdUtc = (Get-Date).ToUniversalTime().ToString('o') } | ConvertTo-Json -Compress))
        $held.Stream.Write($bytes, 0, $bytes.Length)
        $held.Stream.Flush()
        Assert-NoContention $lab 0 'at entry' $reservation
        if (-not $Recovery -and (Test-JournalPresent $lab)) { throw "An interrupted or leaked Flight run journal exists (recover first): $($lab.Journal)" }
        return $held
    }
    catch {
        # A refused entry mutated nothing: it releases what it took, except an adopted record, which keeps standing for
        # the unresolved Flight transaction it belonged to.
        $failure = $_
        try {
            if ($held.Stream) { $held.Stream.Dispose(); $held.Stream = $null; Remove-Item -LiteralPath $lab.Lock -Force -ErrorAction SilentlyContinue }
            if (-not $reservation.adopted) { Exit-NativeReservation $lab $reservation }
        }
        catch { Write-Warning "Release after a refused entry: $($_.Exception.Message)" }
        throw $failure
    }
}

# Releases in reverse order: the Flight lock, then the reservation, but only once the transaction is resolved. While a
# journal remains (an interrupted, unrestored or leaked run) the reservation stays, so no participating lab starts over
# unresolved shared state; Flight's recovery adopts it and releases it after confirmed restoration. Returns what this
# transaction released, decided at release time (a successor's lock or reservation is never removed or counted).
function Exit-RuntimeLock($lab, $held) {
    $released = [ordered]@{ flight_lock_released = $false; reservation = 'none held' }
    if ($held -and $held.Stream) {
        $held.Stream.Dispose(); $held.Stream = $null
        $ours = $false
        try { $ours = ([string] ([IO.File]::ReadAllText($lab.Lock) | ConvertFrom-Json).runId) -ceq [string] $held.RunId } catch { $ours = $false }
        if ($ours) { Remove-Item -LiteralPath $lab.Lock -Force; $released.flight_lock_released = $true }
        else { Write-Warning "The Flight lock no longer names run $($held.RunId); it is left alone: $($lab.Lock)" }
    }
    if ($held -and $held.Reservation) {
        if (Test-JournalPresent $lab) {
            Write-Warning "The Kingmaker native-test reservation stays held for the unresolved run (recover with -RecoverOnly): $($lab.Reservation.RecordPath)"
            $released.reservation = 'retained for the unresolved run'
        }
        else {
            Exit-NativeReservation $lab $held.Reservation
            $held.Reservation = $null
            $released.reservation = 'released'
        }
    }
    return [pscustomobject] $released
}

# Whether a release record confirms that this transaction gave back what it took: its Flight lock, and its reservation
# either released or deliberately retained for an unresolved run (a journal stays and recovery owns it).
function Test-ReleaseConfirmed($Release) {
    return $Release -and [bool] (Get-OptionalValue $Release @('flight_lock_released')) -and
        (@('released', 'retained for the unresolved run') -contains [string] (Get-OptionalValue $Release @('reservation')))
}

# The release step of preparation and recovery: an unconfirmed release fails the command after a successful body, and is
# reported (without masking the body's own failure) otherwise.
function Complete-RuntimeRelease($lab, $held, [bool] $Succeeded) {
    $release = Exit-RuntimeLock $lab $held
    if (-not (Test-ReleaseConfirmed $release)) {
        $message = "The Flight lock or reservation release was not confirmed: lock released=$($release.flight_lock_released), reservation=$($release.reservation)"
        if ($Succeeded) { throw $message } else { Write-Warning $message }
    }
}

# --- restoration --------------------------------------------------------------------------------------------------

# Compares the owner's state with the run's baseline. Cleanup touches only demonstrably Flight-owned resources: the
# copy's Mods folder is emptied and its loader settings restored to the prepared baseline. The owner's files are NEVER
# written, not even while Flight still holds a valid reservation: an unexpected owner difference may be the owner's or
# another program's legitimate change, so it is preserved, not "repaired". A difference is a leak (the run fails): the
# first incident record (written once, never replaced) and the journal's 'leak' entry are persisted, then the current
# bytes of every changed small profile file are snapshotted next to the pre-run backup copies, with a per-file
# difference record. Later comparisons are recorded separately. Returns the restoration record; 'clean' requires no
# difference at all, an empty Mods folder and restored loader settings; 'owner_matches_baseline' reports whether the
# owner's state currently equals the baseline. -FailAfterSnapshot is a test hook (interruption after the evidence).
# The own-game identity check used by the restoration wait (pid and recorded start time); replaceable by the self-tests
# to present controlled process observations.
$script:OwnGameIdentityProbe = { param([int] $ProcessId, [string] $StartUtc) Test-ProcessStartMatches $ProcessId $StartUtc }

function Complete-Restoration($lab, $journal, [switch] $FailAfterSnapshot, $Reservation = $null) {
    # Still holding the reservation, with no game process and no sibling transaction, while the owner's state is compared.
    # Contention seen while waiting is kept: it fails the run even if it clears before the comparison.
    Assert-RunRecordPaths $lab $journal
    # Flight's own launched game (the journal's pid) is not contention while it finishes exiting, but it must be gone
    # before the owner's state is compared; any other game or loader process is contention and is kept.
    # The exemption needs the game's recorded start time as well as its pid: a reused or unverifiable pid is contention.
    $own = [int] (Get-OptionalValue $journal @('pid'))
    $ownStart = [string] (Get-OptionalValue $journal @('gameStartUtc'))
    # The identity is re-verified on every poll: once the pid is absent or shows another start time, the exemption is
    # gone for good (a later process reusing that pid is contention like any other).
    $observed = @()
    $wait = (Get-Date).AddSeconds(30)
    while ((Get-Date) -lt $wait) {
        if ($own -gt 0 -and -not ($ownStart -and (& $script:OwnGameIdentityProbe $own $ownStart))) { $own = 0 }
        $now = Get-Contention $lab $own $Reservation
        # Re-checked after the poll: a pid replaced during it is counted, not exempted.
        if ($own -gt 0 -and -not (& $script:OwnGameIdentityProbe $own $ownStart)) { $own = 0; $now = Get-Contention $lab 0 $Reservation }
        $ownAlive = $own -gt 0
        if ($now.Count -eq 0 -and -not $ownAlive) { break }
        $observed += @($now | Where-Object { $observed -notcontains $_ })
        Start-Sleep -Milliseconds 500
    }
    $running = Get-Contention $lab 0 $Reservation
    if ($running.Count -gt 0) { throw "Restoration waits for: $($running -join '; ') (the journal stays; recover later)." }
    $evidence = [string] $journal.evidence
    $incidentPath = Join-Path $evidence 'restoration-incident.json'
    $baselinePath = Join-Path $evidence 'owner-inventory-before.json'
    Assert-FileExists $baselinePath 'Owner inventory baseline'
    Clear-CopyMods $lab
    $paramsRestored = Restore-CopyParams $lab
    $before = ConvertTo-Inventory (Get-Content -LiteralPath $baselinePath -Raw | ConvertFrom-Json)
    $after = Get-OwnerStateInventory $lab
    $initial = Compare-Inventory $before $after
    # The first incident is durable: written once, never replaced, and consulted whatever journal generation recovers.
    $durable = Get-DurableIncident $evidence $journal
    $priorLeak = if ($durable) { $durable.Incident } else { $null }
    $snapshot = $null
    if ($initial.Count -gt 0) {
        $stamp = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssfffZ')
        if ($priorLeak) { $incident = $priorLeak }
        else {
            # One atomic record: the differences and the complete owner inventory at the first detection publish
            # together (temporary file, then a move), so no interruption can leave one without the other.
            $incident = [pscustomobject]([ordered]@{ kind = 'owner state differed after the run'; initial_differences = @($initial); recordedUtc = (Get-Date).ToUniversalTime().ToString('o')
                    owner_files_written_by_flight = $false; policy = 'owner changes are preserved; Flight never writes the owner profile'
                    first_inventory = $after })
            Write-JsonFileOnce $evidence $incidentPath $incident
        }
        Write-JsonFile (Join-Path $evidence ('restoration-differences-' + $stamp + '.json')) ([ordered]@{ differences = @($initial) })
        Set-JournalValue $journal 'leak' $incident
        Set-JournalValue $journal 'phase' 'leak'
        Write-JournalAtomic $lab $journal
        $snapshot = Save-OwnerDifferenceSnapshot $lab $journal (Join-Path $evidence ('owner-snapshot-' + $stamp))
        if ($FailAfterSnapshot) { throw 'test hook: interrupted after the owner snapshot' }
    }
    Write-JsonFile (Join-Path $evidence 'owner-inventory-after.json') $after
    $staged = @(Get-ChildItem -LiteralPath (Join-Path $lab.GameCopy 'Mods') -Force)
    $leak = ($initial.Count -gt 0) -or ($null -ne $priorLeak)
    $initialDifferences = if ($priorLeak) { @($priorLeak.initial_differences) } else { @($initial) }
    return [ordered]@{
        owner_digest_before = Get-InventoryDigest $before
        owner_digest_after = Get-InventoryDigest $after
        leak = $leak
        initial_differences = $initialDifferences
        remaining_differences = @($initial)
        owner_files_written = $false
        owner_snapshot = $snapshot
        copy_mods_empty = ($staged.Count -eq 0)
        copy_params_restored = $paramsRestored
        contention_during_restoration = @($observed)
        clean = (-not $leak -and $staged.Count -eq 0 -and $paramsRestored -and $observed.Count -eq 0)
        owner_matches_baseline = ($initial.Count -eq 0)
    }
}

# Evidence for an unexpected owner difference, written only inside the run's evidence folder: the current bytes of each
# small top-level profile file that differs from (or is absent from) its pre-run backup copy, plus a record of sizes,
# hashes and, for text files, the changed lines. The owner's files are only read.
function Save-OwnerDifferenceSnapshot($lab, $journal, [string] $Directory) {
    New-Item -ItemType Directory -Force -Path $Directory | Out-Null
    $backup = [string] (Get-OptionalValue $journal @('backup'))
    $files = @()
    $names = New-Object System.Collections.Generic.SortedSet[string]
    if ($backup -and (Test-Path -LiteralPath $backup)) { foreach ($f in @(Get-ChildItem -LiteralPath $backup -File)) { [void] $names.Add($f.Name) } }
    if (Test-Path -LiteralPath $lab.OwnerData) {
        foreach ($f in @(Get-ChildItem -LiteralPath $lab.OwnerData -File -Force | Where-Object { $_.Length -le 16MB -and $_.Extension -in @('.txt', '.json', '.log') })) { [void] $names.Add($f.Name) }
    }
    foreach ($name in $names) {
        $current = Join-Path $lab.OwnerData $name
        $saved = if ($backup) { Join-Path $backup $name } else { $null }
        $currentExists = Test-Path -LiteralPath $current
        $savedExists = $saved -and (Test-Path -LiteralPath $saved)
        $currentHash = if ($currentExists) { Get-Sha256 $current } else { $null }
        $savedHash = if ($savedExists) { Get-Sha256 $saved } else { $null }
        if ($currentHash -eq $savedHash) { continue }
        $entry = [ordered]@{ file = $name; before_sha256 = $savedHash; after_sha256 = $currentHash
            before_bytes = $(if ($savedExists) { (Get-Item -LiteralPath $saved).Length } else { $null })
            after_bytes = $(if ($currentExists) { (Get-Item -LiteralPath $current).Length } else { $null }); snapshot = $null; changed_lines = @() }
        if ($currentExists) {
            # Copied owner bytes live under files\, apart from the snapshot's own metadata (no name can collide). The
            # reported hash, size and changed lines describe the captured copy itself; a later change of the owner file
            # (or one between inventory and capture) is recorded as a disagreement, never written back.
            $copy = Join-Path (Join-Path $Directory 'files') $name
            [void] (New-Item -ItemType Directory -Force -Path (Split-Path -Parent $copy))
            Copy-Item -LiteralPath $current -Destination $copy
            $entry.snapshot = $copy
            $entry.after_sha256 = Get-Sha256 $copy
            $entry.after_bytes = (Get-Item -LiteralPath $copy).Length
            $entry.owner_changed_during_capture = ((Get-ContentHash $current) -ne $entry.after_sha256)
        }
        if ($currentExists -and $savedExists) {
            $diff = @(Compare-Object -ReferenceObject @(Get-Content -LiteralPath $saved) -DifferenceObject @(Get-Content -LiteralPath $entry.snapshot) -CaseSensitive)
            $entry.changed_lines = @($diff | Select-Object -First 200 | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" })
        }
        $files += [pscustomobject]$entry
    }
    $record = [ordered]@{ directory = $Directory; pre_run_backup = $backup; files = @($files); owner_files_written = $false }
    Write-JsonFile (Join-Path $Directory 'owner-difference.json') $record
    return $Directory
}

# Recovers an interrupted run under the reservation and the same exclusive lock (never while a live launcher holds
# either). A run interrupted in its inventory step changed nothing; later phases get Flight-owned cleanup and a fresh
# comparison. The owner's files are never written. A leak (recorded now or before the interruption) is reported; the
# journal is removed once the copy is restored and either the owner's state equals the baseline or a supervisor passes
# -AcceptOwnerDifference after inspecting the preserved difference (recorded; the leak verdict and incident remain).
function Invoke-Recovery($lab, [switch] $ReestablishParamsBaseline, [switch] $AcceptOwnerDifference) {
    $pendingState = Read-JournalWithSource $lab
    $pending = $pendingState.Journal
    if (-not $pending -and (Test-JournalPresent $lab)) { throw 'A journal file exists but none is readable; nothing is adopted or changed; inspect the runtime-state folder.' }
    Assert-RecoveryAdmissible $lab
    $held = Enter-RuntimeTransaction $lab 'recovery' -Recovery -TransactionRunId $(if ($pending) { [string] $pending.runId } else { '' })
    $recovered = $false
    try {
        # A run stranded by a missing loader baseline: supervised re-preparation of the copy's settings (only when absent).
        if ($ReestablishParamsBaseline -and -not (Test-Path -LiteralPath $lab.ParamsBaseline)) { Set-PreparedParams $lab }
        $journalState = Read-JournalWithSource $lab
        $journal = $journalState.Journal
        if (-not $journal) {
            if (Test-JournalPresent $lab) { throw 'A journal file exists but none is readable; inspect the runtime-state folder.' }
            $recovered = $true
            return 'No interrupted run.'
        }
        if ($journalState.Source -in @('tmp-newer', 'tmp')) {
            # A verified same-run temporary generation (an interrupted swap) becomes the current journal before any write.
            $temp = $lab.Journal + '.tmp'
            Assert-WritableDestination $lab.State $temp 'Journal file'
            if (Test-Path -LiteralPath $lab.Journal) { [IO.File]::Replace($temp, $lab.Journal, [NullString]::Value) } else { [IO.File]::Move($temp, $lab.Journal) }
            $journal = Read-JournalFile $lab.Journal
        }
        $incidentPath = if ($journal.evidence) { Join-Path ([string] $journal.evidence) 'restoration-incident.json' } else { $null }
        # Durable incident evidence is resolved before any shortcut is considered (every format, pending or published).
        $durable = if ($journal.phase -eq 'inventory' -and $journal.evidence -and (Test-Path -LiteralPath ([string] $journal.evidence))) { Get-DurableIncident ([string] $journal.evidence) $journal } else { $null }
        if ($journal.phase -eq 'inventory' -and -not $durable) {
            # Before staging nothing changed: the copy must show it (no staged mods, loader settings at the baseline);
            # otherwise the phase is contradicted and the full restoration runs instead of the shortcut.
            # The shortcut needs all of: the current journal generation (not a leftover), this lab's qualified copy showing
            # nothing staged, no recorded launch in the run's evidence, and (when a baseline exists) owner state equal to it.
            Assert-GameCopy $lab
            Assert-RunRecordPaths $lab $journal
            $evidenceDir = [string] $journal.evidence
            $launched = Test-LaunchRecorded $journal
            $baselineFile = if ($evidenceDir) { Join-Path $evidenceDir 'owner-inventory-before.json' } else { $null }
            # Owner equality is measured only against a recorded baseline. Without one (the interruption preceded it) it is
            # unmeasured: the verified unstaged copy may still be released, and the receipt says the comparison was not made.
            $baselineRecorded = [bool] ($baselineFile -and (Test-Path -LiteralPath $baselineFile))
            $ownerUnchanged = if ($baselineRecorded) { (Compare-Inventory (ConvertTo-Inventory (Get-Content -LiteralPath $baselineFile -Raw | ConvertFrom-Json)) (Get-OwnerStateInventory $lab)).Count -eq 0 } else { $null }
            $unstaged = ($journalState.Source -eq 'current') -and (Test-CopyUnstaged $lab) -and -not $launched -and (-not $baselineRecorded -or $ownerUnchanged)
            if ($unstaged) {
                $receiptRecord = [ordered]@{ runId = [string] $journal.runId; phase = 'inventory'; journal_source = $journalState.Source; copy_verified_unstaged = $true; launch_recorded = $false
                    baseline_recorded = $baselineRecorded; owner_unchanged = $ownerUnchanged
                    owner_comparison = $(if ($baselineRecorded) { 'measured: owner state equals the recorded baseline' } else { 'unmeasured: no owner baseline was recorded before the interruption' })
                    recordedUtc = (Get-Date).ToUniversalTime().ToString('o') }
                [void] (Write-RecoveryReceiptOnce $lab.State (Join-Path $lab.State ('recovered-' + [string] $journal.runId + '.json')) $receiptRecord @('runId', 'phase', 'copy_verified_unstaged', 'launch_recorded', 'baseline_recorded', 'owner_unchanged'))
                Remove-Journal $lab
                $recovered = $true
                $comparison = if ($baselineRecorded) { 'measured: equal to the baseline' } else { 'unmeasured: no baseline was recorded' }
                return "Recovered run $($journal.runId) (interrupted before staging; copy verified unstaged; nothing to restore; owner comparison $comparison)."
            }
            if (-not (Test-Path -LiteralPath (Join-Path ([string] $journal.evidence) 'owner-inventory-before.json'))) {
                throw "Run $($journal.runId) is recorded before staging but the copy shows staged changes and no owner baseline exists; the journal is left for inspection."
            }
            $journal.phase = 'restoring'
        }
        if ($journal.phase -eq 'inventory' -and -not (Test-CopyUnstaged $lab)) {
            throw "Run $($journal.runId) has a recorded incident and the copy shows staged changes; the journal is left for supervised inspection."
        }
        if ($journal.phase -eq 'inventory') {
            # A recorded incident outranks the phase: never a silent shortcut. Nothing was staged, so nothing is restored.
            if (-not $AcceptOwnerDifference) { throw "Run $($journal.runId) has a recorded owner-state incident ($incidentPath); the journal stays until a supervised -RecoverOnly -AcceptOwnerDifference." }
            # Supervision accepts the owner difference, not a contradicted phase: the same qualification as the shortcut
            # (this lab's qualified copy, the current journal generation, no recorded launch) applies first, and a
            # contradiction keeps the whole transaction for inspection.
            Assert-GameCopy $lab
            Assert-RunRecordPaths $lab $journal
            if ($journalState.Source -ne 'current' -or (Test-LaunchRecorded $journal)) {
                throw "Run $($journal.runId) is recorded before staging, but its journal generation ($($journalState.Source)) or its recorded launch contradicts that; the transaction is preserved for inspection."
            }
            $baseline = Join-Path ([string] $journal.evidence) 'owner-inventory-before.json'
            $outcome = [ordered]@{ runId = [string] $journal.runId; phase = 'inventory'; baseline_recorded = [bool] (Test-Path -LiteralPath $baseline); leak = $true; incident = $incidentPath; incident_source = $durable.Source
                initial_differences = @(Get-OptionalValue $durable.Incident @('initial_differences')); owner_difference_accepted = $true; owner_files_written = $false
                remaining_differences = $(if (Test-Path -LiteralPath $baseline) { @(Compare-Inventory (ConvertTo-Inventory (Get-Content -LiteralPath $baseline -Raw | ConvertFrom-Json)) (Get-OwnerStateInventory $lab)) } else { @('no baseline was recorded before the interruption') })
                recordedUtc = (Get-Date).ToUniversalTime().ToString('o') }
            [void] (Write-RecoveryReceiptOnce ([string] $journal.evidence) (Join-Path ([string] $journal.evidence) 'restoration-recovered.json') $outcome @('runId', 'phase', 'leak', 'incident', 'owner_difference_accepted'))
            Remove-Journal $lab
            $recovered = $true
            return "Recovered run $($journal.runId) (interrupted before staging); leak=True (recorded incident); owner_difference_accepted=True."
        }
        $restoration = Complete-Restoration $lab $journal -Reservation $held.Reservation
        $restoration.owner_difference_accepted = [bool] ($AcceptOwnerDifference -and -not $restoration.owner_matches_baseline)
        $restoration.journal_source = $journalState.Source
        $receipt = Join-Path ([string] $journal.evidence) 'restoration-recovered.json'
        Assert-WritableDestination ([string] $journal.evidence) $receipt 'Recovery receipt'
        if (Test-Path -LiteralPath $receipt) { Move-Item -LiteralPath $receipt -Destination ($receipt -replace '\.json$', ('-superseded-' + (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssfffZ') + '.json')) }
        Write-JsonFileOnce ([string] $journal.evidence) $receipt $restoration
        if (-not $restoration.copy_mods_empty -or -not $restoration.copy_params_restored) {
            throw "Recovery could not restore the game copy; the journal stays."
        }
        if (-not $restoration.owner_matches_baseline -and -not $AcceptOwnerDifference) {
            throw "Owner state differs from the run baseline and was preserved (not overwritten); the journal stays until a supervised -RecoverOnly -AcceptOwnerDifference: $($restoration.remaining_differences -join '; ')"
        }
        Remove-Journal $lab
        $recovered = $true
        return "Recovered run $($journal.runId); leak=$($restoration.leak); owner_difference_accepted=$($restoration.owner_difference_accepted)."
    }
    finally { Complete-RuntimeRelease $lab $held $recovered }
}

# Waits (bounded) for the game to exit after its result is written, still polling contention; the first conflict seen
# is kept in $Exit.contention for the verdict.
function Wait-GameExit($lab, $Process, $Reservation, $Exit, [int] $Seconds = 60) {
    $until = (Get-Date).AddSeconds($Seconds)
    while (-not $Process.HasExited -and (Get-Date) -lt $until) {
        $conflicts = Get-Contention $lab $Process.Id $Reservation
        if ($conflicts.Count -gt 0 -and -not $Exit.contention) { $Exit.contention = $conflicts -join '; ' }
        [void] $Process.WaitForExit(1000)
    }
}

# The game copy's command line: windowed, the player log into the run's evidence, and the harness request path. Each
# path argument is quoted as one Windows command-line argument (a lab path may contain spaces).
function Get-GameLaunchArguments([string] $Evidence, [string] $RequestPath) {
    return @('-screen-fullscreen', '0', '-screen-width', '1600', '-screen-height', '900',
        '-logFile', ('"' + (Join-Path $Evidence 'player.log') + '"'), ('-kmfRequest="' + $RequestPath + '"'))
}

# Whether the copy shows nothing staged: an empty Mods folder and loader settings byte-identical to the baseline.
function Test-CopyUnstaged($lab) {
    $mods = Join-Path $lab.GameCopy 'Mods'
    $params = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml'
    if ((Test-Path -LiteralPath $mods) -and @(Get-ChildItem -LiteralPath $mods -Force).Count -gt 0) { return $false }
    if (-not (Test-Path -LiteralPath $lab.ParamsBaseline) -or -not (Test-Path -LiteralPath $params)) { return $false }
    return (Get-Sha256 $params) -eq (Get-Sha256 $lab.ParamsBaseline)
}

# Writes a JSON record in one step: a fresh temporary file beside it, then a move into place (never a partial file).
# Refuses when the destination already exists (records written with this helper are written once).
function Write-JsonFileOnce([string] $Root, [string] $Path, $Value) {
    Assert-WritableDestination $Root $Path 'Record'
    if (Test-Path -LiteralPath $Path) { throw "A record already exists and is preserved: $Path" }
    $temp = $Path + '.' + [guid]::NewGuid().ToString('N') + '.tmp'
    $bytes = [Text.UTF8Encoding]::new($false).GetBytes(($Value | ConvertTo-Json -Depth 12))
    $stream = [IO.File]::Open($temp, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) } finally { $stream.Dispose() }
    [IO.File]::Move($temp, $Path)
}

# A recovery receipt, written once. A recovery interrupted after publishing it and before removing the journal finds
# its own receipt on the retry: a receipt that parses and records the same outcome (the $Match fields) is accepted with
# its bytes unchanged; any other existing record (unreadable, another run or outcome) is preserved and refuses.
function Write-RecoveryReceiptOnce([string] $Root, [string] $Path, $Value, [string[]] $Match) {
    Assert-WritableDestination $Root $Path 'Recovery receipt'
    if (Test-Path -LiteralPath $Path) {
        $existing = $null
        try { $existing = [IO.File]::ReadAllText($Path, [Text.UTF8Encoding]::new($false, $true)) | ConvertFrom-Json } catch { $existing = $null }
        $same = $existing -is [pscustomobject]
        foreach ($name in $Match) {
            if ($same -and ([string] (Get-OptionalValue $existing @($name))) -cne [string] $Value[$name]) { $same = $false }
        }
        if (-not $same) { throw "A different record already exists and is preserved: $Path" }
        return 'existing'
    }
    Write-JsonFileOnce $Root $Path $Value
    return 'published'
}

# Whether the run's evidence records a launch (the request, the player log or a runtime result).
function Test-LaunchRecorded($journal) {
    $evidenceDir = [string] (Get-OptionalValue $journal @('evidence'))
    return [bool] ($evidenceDir -and (Test-Path -LiteralPath $evidenceDir) -and (@(Get-ChildItem -LiteralPath $evidenceDir -File -Force | Where-Object { $_.Name -in @('request.json', 'player.log', 'runtime-result.json') }).Count -gt 0))
}

# The run's durable first-incident evidence, or $null when there is none: the published incident; the journal's leak
# entry; a fully written pending incident (interrupted before its move); or the predecessor format's separate
# first-inventory record (restoration-incident-inventory.json), from which the original differences are recomputed
# against the run's baseline. Evidence that exists but cannot be read is ambiguous: it is preserved and refuses.
function Get-DurableIncident([string] $Evidence, $Journal) {
    if (-not $Evidence) { return $null }
    $incidentPath = Join-Path $Evidence 'restoration-incident.json'
    if (Test-Path -LiteralPath $incidentPath) {
        try { return [pscustomobject]@{ Source = 'incident'; Incident = (Get-Content -LiteralPath $incidentPath -Raw | ConvertFrom-Json) } }
        catch { throw "The run's incident record is unreadable; it is preserved for inspection: $incidentPath" }
    }
    $leak = Get-OptionalValue $Journal @('leak')
    if ($leak) { return [pscustomobject]@{ Source = 'journal'; Incident = $leak } }
    $ambiguous = @()
    foreach ($pending in @(Get-ChildItem -LiteralPath $Evidence -File -Filter 'restoration-incident.json.*.tmp' -ErrorAction SilentlyContinue)) {
        try {
            $value = Get-Content -LiteralPath $pending.FullName -Raw | ConvertFrom-Json
            if ($value -is [pscustomobject]) { return [pscustomobject]@{ Source = 'pending'; Incident = $value } }
        }
        catch { }
        $ambiguous += $pending.FullName
    }
    $legacy = Join-Path $Evidence 'restoration-incident-inventory.json'
    $baselinePath = Join-Path $Evidence 'owner-inventory-before.json'
    if (Test-Path -LiteralPath $legacy) {
        try {
            $first = ConvertTo-Inventory (Get-Content -LiteralPath $legacy -Raw | ConvertFrom-Json)
            $before = ConvertTo-Inventory (Get-Content -LiteralPath $baselinePath -Raw | ConvertFrom-Json)
            $differences = @(Compare-Inventory $before $first)
            if ($differences.Count -gt 0) {
                return [pscustomobject]@{ Source = 'predecessor-first-inventory'; Incident = [pscustomobject]([ordered]@{
                            kind = 'owner state differed after the run (recomputed from the predecessor first-inventory record)'; initial_differences = $differences
                            first_inventory_record = $legacy; owner_files_written_by_flight = $false }) }
            }
        }
        catch { }
        $ambiguous += $legacy
    }
    if ($ambiguous.Count -gt 0) { throw "Ambiguous incident evidence is preserved for inspection: $($ambiguous -join '; ')" }
    return $null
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

# The harness's deadline (absolute UTC) for a launch at $LaunchUtc: the launcher's timeout less the teardown reserve.
function Get-ScenarioDeadline([datetime] $LaunchUtc, [int] $TimeoutMinutes) {
    if ($TimeoutMinutes -lt $script:MinimumTimeoutMinutes) { throw "TimeoutMinutes must be at least $($script:MinimumTimeoutMinutes) (startup plus a $($script:TeardownReserveSeconds) s teardown reserve)." }
    return $LaunchUtc.AddMinutes($TimeoutMinutes).AddSeconds(-$script:TeardownReserveSeconds)
}

# --- verdict ------------------------------------------------------------------------------------------------------

function Get-OptionalValue($object, [string[]] $Path) {
    $current = $object
    foreach ($name in $Path) {
        if ($null -eq $current) { return $null }
        if ($current -is [System.Collections.IDictionary]) {
            if (-not $current.Contains($name)) { return $null }
            $current = $current[$name]
        }
        elseif (-not $current.PSObject.Properties[$name]) { return $null }
        else { $current = $current.$name }
    }
    return $current
}

$script:RequiredElevationStills = @('01-before.png', '02-elevated.png', '03-elevated-6m.png', '04-restored.png')
$script:RequiredControlsStills = @('b01-before.png', 'b02-takeoff.png', 'b03-readout.png', 'b04-after-airborne-move.png', 'b05-landed.png')

# The installed Wings sources (Core/FlightSources.cs), held independently by the runner: the survey verdict needs the
# structured observation for every one of them, not just passing check labels.
$script:WingsSourceNames = [ordered]@{
    'd596694ff285f3f429528547f441b1c0' = 'BuffWingsAngel'; '3c958be25ab34dc448569331488bee27' = 'BuffWingsDemon'
    '38431e32f0e210342968d3a997eb233e' = 'BuffWingsDevil'; 'ddfe6e85e1eed7a40aa911280373c228' = 'BuffWingsDraconicBlack'
    '800cde038f9e6304d95365edc60ab0a4' = 'BuffWingsDraconicBlue'; '7f5acae38fc1e0f4c9325d8a4f4f81fc' = 'BuffWingsDraconicBrass'
    '482ee5d001527204bb86e34240e2ce65' = 'BuffWingsDraconicBronze'; 'a25d6fc69cba80548832afc6c4787379' = 'BuffWingsDraconicCopper'
    '984064a3dd0f25444ad143b8a33d7d92' = 'BuffWingsDraconicGold'; 'a4ccc396e60a00f44907e95bc8bf463f' = 'BuffWingsDraconicGreen'
    '08ae1c01155a2184db869e9ebedc758d' = 'BuffWingsDraconicRed'; '5a791c1b0bacee3459d7f5137fa0bd5f' = 'BuffWingsDraconicSilver'
    '381a168acd79cd54baf87a17ca861d9b' = 'BuffWingsDraconicWhite'; 'e4979934bdb39d842b28bee614606823' = 'BuffWingsMutagen' }
$script:MutagenGuid = 'e4979934bdb39d842b28bee614606823'
# The ledger's published candidate count for the pinned installation.
$script:PublishedCandidates = 56
# Each toggled source's own activatable ability (name and GUID), pinned independently of the product's declaration.
$script:WingsToggles = @{
    'd596694ff285f3f429528547f441b1c0' = 'AbilityWingsAngel|13143852b74718144ac4267b949615f0'
    '3c958be25ab34dc448569331488bee27' = 'AbilityWingsDemon|3c5c902ec6397094184195419a231ee6'
    '38431e32f0e210342968d3a997eb233e' = 'AbilityWingsDevil|9ae14c50ef7a28e468b585c673b5c48f'
    'ddfe6e85e1eed7a40aa911280373c228' = 'AbilityWingsDraconicBlack|a800d71694dc7634b9481c1cbf5b355f'
    '800cde038f9e6304d95365edc60ab0a4' = 'AbilityWingsDraconicBlue|7c46d0168cbc6884694f8392802a8f39'
    '7f5acae38fc1e0f4c9325d8a4f4f81fc' = 'AbilityWingsDraconicBrass|a5daeacf181c8bd44aea74b53542104c'
    '482ee5d001527204bb86e34240e2ce65' = 'AbilityWingsDraconicBronze|dade4a4a146073945bb2b50c0d669d52'
    'a25d6fc69cba80548832afc6c4787379' = 'AbilityWingsDraconicCopper|74b13a9f82635454facf7e2456fda78f'
    '984064a3dd0f25444ad143b8a33d7d92' = 'AbilityWingsDraconicGold|0d610d5c3713d5a46bca0833fad1847e'
    'a4ccc396e60a00f44907e95bc8bf463f' = 'AbilityWingsDraconicGreen|76ade4bf20c5f48459734087cf3f9a86'
    '08ae1c01155a2184db869e9ebedc758d' = 'AbilityWingsDraconicRed|b00344e4b4134bb42a374ad8971392fd'
    '5a791c1b0bacee3459d7f5137fa0bd5f' = 'AbilityWingsDraconicSilver|7679910a16368cc43b496cef2babe1cb'
    '381a168acd79cd54baf87a17ca861d9b' = 'AbilityWingsDraconicWhite|04b894e77ecc2b14d9c4297c1faba0cb'
}
$script:WingsSourceGuids = @($script:WingsSourceNames.Keys)
$script:WingsGraph = @(
    'ACBonusAgainstAttacks:Dodge:+3:melee-only:value-simple-0:touch-allowed:all-attacks:no-armor-check:shield-allowed',
    'AddConditionImmunity:DifficultTerrain',
    'BuffDescriptorImmunity:Ground:no-fact-check:no-ignore-feature')

# A property's value exactly as parsed (no unwrapping of one-element arrays, unlike Get-OptionalValue).
function Get-RawProperty($Object, [string] $Name) {
    if ($null -eq $Object) { return $null }
    $property = $Object.PSObject.Properties[$Name]
    if ($null -eq $property) { return $null }
    return ,$property.Value
}

# A Wings component's signature, rebuilt from the receipt's own typed fields (the same rule as the survey's).
function Get-WingsComponentSignature($Component) {
    $t = Get-RawProperty $Component 'type'; $f = Get-RawProperty $Component 'fields'
    # The same strictness as the survey: the game's exact component type, and every field read with its exact type.
    if ((Get-RawProperty $Component 'exactVanillaType') -ne $true -or -not ((Get-RawProperty $Component 'exactVanillaType') -is [bool])) { return "${t}:not-the-game's-type" }
    $typed = @{ 'ACBonusAgainstAttacks' = @{ ArmorClassBonus = 'int'; AgainstMeleeOnly = 'bool'; AgainstRangedOnly = 'bool'; Descriptor = 'string'; NotTouch = 'bool'; OnlyAttacksOfOpportunity = 'bool'; CheckArmorCategory = 'bool'; NoShield = 'bool' }
        'AddConditionImmunity' = @{ Condition = 'string' }; 'BuffDescriptorImmunity' = @{ Descriptor = 'string'; CheckFact = 'bool' } }
    if ($typed.ContainsKey([string]$t)) {
        foreach ($entry in $typed[[string]$t].GetEnumerator()) {
            $value = Get-RawProperty $f $entry.Key
            $ok = switch ($entry.Value) { 'int' { $value -is [int] -or $value -is [long] } 'bool' { $value -is [bool] } 'string' { $value -is [string] } }
            if (-not $ok) { return "${t}:unobserved-$($entry.Key)" }
        }
    }
    $flag = { param($name, $yes, $no) if ((Get-RawProperty $f $name) -eq $true) { $yes } else { $no } }
    if ($t -ceq 'ACBonusAgainstAttacks') {
        $bonus = Get-RawProperty $f 'ArmorClassBonus'; $v = Get-RawProperty $f 'Value'
        if (-not ($bonus -is [int] -or $bonus -is [long])) { return 'ACBonusAgainstAttacks:unobserved-ArmorClassBonus' }
        $melee = (Get-RawProperty $f 'AgainstMeleeOnly') -eq $true; $ranged = (Get-RawProperty $f 'AgainstRangedOnly') -eq $true
        $range = if ($melee -and -not $ranged) { 'melee-only' } elseif ($ranged) { 'ranged' } else { 'any' }
        $value = if ($null -eq $v) { 'value-null' } else { 'value-' + ([string](Get-RawProperty $v 'ValueType')).ToLowerInvariant() + '-' + [string](Get-RawProperty $v 'Value') }
        $sign = if ($bonus -ge 0) { '+' } else { '' }
        return (@('ACBonusAgainstAttacks', [string](Get-RawProperty $f 'Descriptor'), ($sign + $bonus), $range, $value,
            (& $flag 'NotTouch' 'not-touch' 'touch-allowed'), (& $flag 'OnlyAttacksOfOpportunity' 'aoo-only' 'all-attacks'),
            (& $flag 'CheckArmorCategory' 'armor-check' 'no-armor-check'), (& $flag 'NoShield' 'no-shield' 'shield-allowed')) -join ':')
    }
    if ($t -ceq 'AddConditionImmunity') { return 'AddConditionImmunity:' + [string](Get-RawProperty $f 'Condition') }
    if ($t -ceq 'BuffDescriptorImmunity') {
        $ignore = if ($null -eq (Get-RawProperty $f 'IgnoreFeature')) { 'no-ignore-feature' } else { 'ignore-feature' }
        return (@('BuffDescriptorImmunity', [string](Get-RawProperty $f 'Descriptor'), (& $flag 'CheckFact' 'fact-check' 'no-fact-check'), $ignore) -join ':')
    }
    return [string]$t
}

# Sprint 13: the critical measurements of the Fly spell scenarios, not only their labels (Codex R1-F7). The data a passing
# check carries must be present and say what the label claims, for the stack the run staged.
function Get-SpellCheckData($Result, [string] $Prefix) {
    $found = @(@(Get-OptionalValue $Result @('checks')) | Where-Object { $null -ne $_ -and ([string] $_.name).StartsWith($Prefix, [StringComparison]::Ordinal) -and $_.passed -eq $true })
    if ($found.Count -ne 1) { return $null }
    return Get-OptionalValue $found[0] @('data')
}

function Get-SpellEffect([string] $Line) {
    if (-not $Line) { return $null }
    $f = $Line -split '\|'
    if ($f.Count -lt 10) { return $null }
    return [pscustomobject]@{ owner = $f[0]; buff = $f[1]; caster = $f[2]; level = $f[3]; seconds = [double]::Parse($f[4], [Globalization.CultureInfo]::InvariantCulture); active = $f[5]; suppressed = $f[6]; fromSpell = $f[7]; dispellable = $f[8]; instance = $f[9] }
}

# Whether the object carries the property at all (an absent measurement), as distinct from a present null or empty value.
function Test-SpellField($Object, [string] $Name) { return $null -ne $Object -and $null -ne $Object.PSObject.Properties[$Name] }

# A present array (possibly empty), as parsed; $null when the field is absent or not an array. Assign it before use:
# wrapping the call in @() nests the array.
function Get-SpellArray($Object, [string] $Name) {
    if (-not (Test-SpellField $Object $Name)) { return $null }
    $value = $Object.PSObject.Properties[$Name].Value
    if ($null -eq $value) { return $null }
    if ($value -is [string] -or -not ($value -is [System.Collections.IList])) { return $null }
    return ,@($value)
}

$script:SpellGuids = @{
    $false = [pscustomobject]@{ ability = '5c121d81ab314118ae6ef78c45a4fd1a'; buff = 'eae06c421c3247f0ac74878c44dd27ef' }
    $true = [pscustomobject]@{ ability = 'e70ed627e4ea48ceb44bb9c314d99994'; buff = 'bc91b41bb7ff4e7b886dc96c171dd5fb' }
}

# The party a Sprint 13 save holds, checked on the writer's own record and on every successful reader's: the learned
# casters, their prepared and known Fly, the shortcuts bound to their own spellbooks (the Wizard's holding its available
# prepared copy, the engine offering that one use), and the two active, unsuppressed effects from the expected casters.
function Get-SpellBaselineProblems($State, [bool] $Cotw, [string] $Who = 'missing-mod writer') {
    $g = $script:SpellGuids[$Cotw]
    $party = Get-SpellArray $State 'party'
    if ($null -eq $party -or $party.Count -lt 4) { return @("${Who}: the party record is missing or smaller than four") }
    $problems = @()
    # Every member identified, once.
    $ids = @($party | ForEach-Object { [string] (Get-RawProperty $_ 'unit') })
    if (@($ids | Where-Object { -not $_ }).Count -gt 0 -or @($ids | Sort-Object -Unique).Count -ne $ids.Count) { $problems += "${Who}: a party member's identity is missing or repeated" }
    foreach ($m in $party) {
        $bar = Get-SpellArray $m 'bar'; $effects = Get-SpellArray $m 'flyEffects'
        if ($null -eq $bar -or $null -eq $effects -or -not (Test-SpellField $m 'books') -or -not (Test-SpellField $m 'state')) { $problems += "${Who}: $($m.name) has an incomplete record"; continue }
        # The unrelated state a damaged load would show, present and meaningful, everyone on the ground.
        $st = $m.state; $stats = Get-RawProperty $st 'stats'
        $statValues = @('Strength', 'Dexterity', 'Constitution', 'Intelligence', 'Wisdom', 'Charisma' | ForEach-Object { Get-RawProperty $stats $_ } | Where-Object { ($_ -is [int] -or $_ -is [long]) -and $_ -gt 0 })
        $level = Get-RawProperty $st 'level'; $maxHp = Get-RawProperty $st 'maxHp'; $hp = Get-RawProperty $st 'hp'
        # (A level 0 member with 1 hit point is a real party member of the fast-start fixture; an empty bar is legitimate,
        # but the ability and toggle inventories are always recorded.)
        if (-not ($level -is [int] -or $level -is [long]) -or $level -lt 0 -or -not ($maxHp -is [int] -or $maxHp -is [long]) -or $maxHp -lt 1 -or
            -not ($hp -is [int] -or $hp -is [long]) -or $hp -lt 1 -or $hp -gt $maxHp -or $statValues.Count -ne 6 -or
            $null -eq (Get-SpellArray $st 'features') -or $null -eq (Get-SpellArray $st 'equipment') -or $null -eq (Get-SpellArray $st 'abilities') -or
            $null -eq (Get-SpellArray $st 'toggles') -or (Get-RawProperty $st 'grounded') -ne $true) {
            $problems += "${Who}: $($m.name)'s character state is missing, meaningless or not on the ground"
        }
        foreach ($entry in $bar) {
            $p = ([string] $entry) -split '\|'
            if ($p.Count -ne 8 -or $p[3] -cne 'bound' -or $p[5] -notlike 'slot *' -or $p[6] -notmatch '\Auses -?[0-9]+\z' -or $p[7] -notlike 'engine *') { $problems += "${Who}: $($m.name)'s shortcut '$entry' is not a complete record bound to its own character" }
        }
    }
    $wizards = @($party | Where-Object { @($_.bar) -match "\|MechanicActionBarSlotMemorizedSpell\|$($g.ability)\|bound\|usable\|slot 3:[0-9]+:available\|uses 1\|engine available\z" })
    $sorcerers = @($party | Where-Object { @($_.bar) -match "\|MechanicActionBarSlotSpontaneusSpell\|$($g.ability)\|bound\|usable\|slot -\|uses [1-9]\|engine available\z" })
    if ($wizards.Count -ne 1 -or $sorcerers.Count -ne 1 -or $wizards[0].unit -ceq $sorcerers[0].unit) { return $problems + "${Who}: not exactly one Wizard whose Fly shortcut holds its available prepared copy (one use) and one Sorcerer with a usable Fly shortcut" }
    $w = $wizards[0]; $s = $sorcerers[0]
    $book = @($w.books | Where-Object { @(@($_.known)[3]) -ccontains $g.ability })
    $prepared = if ($book.Count -eq 1) { @(@($book[0].prepared)[2] | ForEach-Object { [string] $_ }) } else { @() }
    if ($book.Count -ne 1 -or @($prepared | Where-Object { $_ -ceq $g.ability }).Count -ne 1 -or @($prepared | Where-Object { $_ -ceq "$($g.ability)|used" }).Count -ne 1) {
        $problems += "${Who}: the Wizard does not know Fly with one 3rd-level slot prepared and one spent"
    }
    if (@($s.books | Where-Object { @(@($_.known)[3]) -ccontains $g.ability }).Count -ne 1) { $problems += "${Who}: the Sorcerer does not know Fly" }
    $flying = @($party | Where-Object { @($_.flyEffects).Count -gt 0 })
    $fromWizard = @($flying | Where-Object { $_.unit -cne $w.unit -and @($_.flyEffects).Count -eq 1 -and (([string] @($_.flyEffects)[0]) -split '\|')[1] -ceq $w.unit })
    $onSorcerer = @(@($s.flyEffects) | Where-Object { (([string] $_) -split '\|')[1] -ceq $s.unit })
    if ($flying.Count -ne 2 -or $fromWizard.Count -ne 1 -or $onSorcerer.Count -ne 1) { $problems += "${Who}: the two Fly effects are not the Wizard's on another character and the Sorcerer's on itself" }
    foreach ($m in $flying) {
        foreach ($e in @($m.flyEffects)) {
            $p = ([string] $e) -split '\|'
            if ($p.Count -ne 6 -or $p[0] -cne $g.buff -or $p[4] -cne 'active' -or $p[5] -cne 'unsuppressed' -or $p[2] -notin @('5', '6')) { $problems += "${Who}: the effect '$e' is not the stack's active, unsuppressed Fly" }
        }
    }
    return $problems
}

$script:SpellLoadLineCap = 200
# Pinned player lists on the standalone stack, independent of the reported choice.
$script:StandaloneFlyLists = @(
    'MagusSpellList',
    'ThassilonianAbjurationSpellList',
    'ThassilonianConjurationSpellList',
    'ThassilonianEvocationSpellList',
    'ThassilonianNecromancySpellList',
    'ThassilonianTransmutationSpellList',
    'WizardSpellList',
    'WizardTransmutationSpellList'
)
$script:VanillaWizardBooks = @('EldritchScoundrelSpellbook', 'EmpyrealSpellbook', 'SageSpellbook', 'SorcererSpellbook', 'WizardSpellbook')
# The pinned Call of the Wild 1.14.4c-2.1 stack adds exactly these books on the Sorcerer/Wizard list (observed).
$script:CotwWizardBooks = @($script:VanillaWizardBooks + @('ArcanistMemorizationSpellbook', 'ArcanistSpellbook', 'CrossbloodedSorcererSpellbook'))
# The harness's own load classification (SpellStateCheck.LoadProblem): these words, or a 32-digit GUID, bear on a load;
# the recorded problem is the first such line, cut to 200 characters.
$script:LoadKeywords = @('blueprint', 'serializ', 'LoadGameException', 'PostLoad', 'guid', 'failed to load save')

function Get-ExpectedLoadProblem([object[]] $Lines) {
    foreach ($l in $Lines) {
        $text = [string] $l
        if (-not $text) { continue }
        $relevant = @($script:LoadKeywords | Where-Object { $text.IndexOf($_, [StringComparison]::OrdinalIgnoreCase) -ge 0 }).Count -gt 0 -or $text -match '(?<![0-9a-fA-F])[0-9a-fA-F]{32}(?![0-9a-fA-F])'
        if ($relevant) { if ($text.Length -gt 200) { return $text.Substring(0, 200) } else { return $text } }
    }
    return $null
}

# The typed load diagnostics of a Sprint 13 trial, consistent with themselves and with the load's outcome: every retained
# line typed (Warning, Error, Assert or Exception); as many lines as were counted, up to the harness's cap of 200; when
# none was dropped, the counts by type equal the lines by type (an Assert counts as an error; zero events is zero lines);
# the recorded load problem is one of the retained lines; and the game's LoadGameException is claimed exactly when a
# retained line carries it.
function Get-LoadDiagnosticProblems($Trial) {
    $lines = Get-SpellArray $Trial 'loadErrors'
    $counts = Get-OptionalValue $Trial @('loadLogCounts')
    $n = @{}
    foreach ($k in @('warnings', 'errors', 'exceptions')) { $v = Get-RawProperty $counts $k; if ($v -is [int] -or $v -is [long]) { $n[$k] = [int] $v } }
    if ($null -eq $lines -or $n.Count -ne 3 -or -not (Test-SpellField $Trial 'loadProblem') -or -not ((Get-RawProperty $Trial 'loadGameException') -is [bool])) {
        return @('missing-mod: the typed load diagnostics (lines, counts, problem, load failure) are missing')
    }
    $problems = @()
    # Each line typed and with content after its type (a line reduced to its type prefix carries nothing to classify).
    $typed = @($lines | Where-Object { ([string] $_) -match '\A(Warning|Error|Assert|Exception)\|\S' })
    $total = $n['warnings'] + $n['errors'] + $n['exceptions']
    if ($typed.Count -ne $lines.Count) { $problems += 'missing-mod: a retained load line has no type' }
    if ($lines.Count -ne [Math]::Min($script:SpellLoadLineCap, $total)) { $problems += "missing-mod: $($lines.Count) load lines retained for $total counted" }
    elseif ($total -le $script:SpellLoadLineCap) {
        $byType = @{ warnings = @($lines -like 'Warning|*').Count; errors = @($lines -like 'Error|*').Count + @($lines -like 'Assert|*').Count; exceptions = @($lines -like 'Exception|*').Count }
        foreach ($k in $byType.Keys) { if ($byType[$k] -ne $n[$k]) { $problems += "missing-mod: the load $k counted ($($n[$k])) differ from the lines retained ($($byType[$k]))" } }
    }
    # The recorded problem is exactly the harness's classification of the retained lines: the first that bears on the load,
    # cut to 200 characters, or none.
    $problem = Get-RawProperty $Trial 'loadProblem'
    $expected = Get-ExpectedLoadProblem $lines
    if ([string] $problem -cne [string] $expected -or (($null -eq $problem) -ne ($null -eq $expected))) { $problems += "missing-mod: the recorded load problem is not the first retained line bearing on the load ('$expected')" }
    $carried = @($lines | Where-Object { ([string] $_).Contains('LoadGameException') }).Count -gt 0
    if ((Get-RawProperty $Trial 'loadGameException') -ne $carried) { $problems += 'missing-mod: the load-failure claim contradicts the retained lines' }
    return $problems
}

# Stage B (Codex R1-F9): the play, budget and unrequested scenarios' own record (their stage record, complete at the end),
# read measurement by measurement for the stack the run staged.
function Get-StageRecord($Result, [string] $Label) {
    $stage = @(Get-SpellItems $Result 'stages' | Where-Object { [string] (Get-RawProperty $_ 'label') -ceq $Label })
    if ($stage.Count -ne 1) { return $null }
    return Get-RawProperty $stage[0] 'record'
}

# The elements of a present array field (none when absent), to enumerate (Get-SpellArray keeps the array whole).
function Get-SpellItems($Object, [string] $Name) {
    $array = Get-SpellArray $Object $Name
    if ($null -eq $array) { return @() }
    return $array
}

function Test-Near($Value, [double] $Expected, [double] $Tolerance) {
    return ($Value -is [double] -or $Value -is [int] -or $Value -is [long] -or $Value -is [decimal] -or $Value -is [single]) -and [Math]::Abs([double] $Value - $Expected) -le $Tolerance
}

function Get-FlyPlayProblems($Record, [bool] $Cotw) {
    if ($null -eq $Record) { return @('play: the scenario''s record is missing') }
    $buff = if ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
    $p = @()
    $bar = Get-RawProperty $Record 'bar'
    $recipient = [string] (Get-RawProperty $bar 'recipient')
    if ($recipient -notmatch '\A[0-9]+\|Fly\|Click to take off to 0\.5 m on the Fly spell\..* left\.\|False\z' -or -not (Test-SpellField $bar 'caster') -or $null -ne (Get-RawProperty $bar 'caster')) { $p += 'play: the recipient''s command (and none on the caster) was not observed' }
    if ([string] (Get-RawProperty $bar 'storedAs') -cne 'MechanicActionBarSlotEmpty' -or (Get-RawProperty $bar 'storesRefused') -ne 1 -or -not (Get-RawProperty $bar 'afterStore')) { $p += 'play: the refused store was not observed' }
    $ui = Get-RawProperty $Record 'ui'
    $slot = Get-RawProperty $ui 'slot'; $hover = Get-RawProperty $ui 'hover'
    if ([string] (Get-RawProperty $slot 'type') -cne 'FlyCommandSlot' -or [string] (Get-RawProperty $slot 'title') -cne 'Fly' -or (Get-RawProperty $slot 'iconIsSpells') -ne $true -or (Get-RawProperty $slot 'lit') -ne $false -or
        -not ([string] (Get-RawProperty $hover 'hint')).Contains('Click to take off to 0.5 m on the Fly spell') -or [string] (Get-RawProperty $hover 'drawn') -cne [string] (Get-RawProperty $hover 'hint')) { $p += 'play: the UI slot, its icon, light and drawn hover text were not observed' }
    $up = Get-RawProperty $ui 'takeoff'; $down = Get-RawProperty $ui 'landing'
    if ((Get-RawProperty $up 'pressHandled') -ne $true -or (Get-RawProperty $up 'released') -ne $true -or -not ([string] (Get-RawProperty $up 'flyClick')).Contains('|TakeOff|') -or (Get-RawProperty $up 'onSpell') -ne $true -or
        (Get-RawProperty (Get-RawProperty $up 'after') 'lit') -ne $true -or -not ([string] (Get-RawProperty $down 'flyClick')).Contains('|Land|') -or (Get-RawProperty $down 'grounded') -ne $true -or (Get-RawProperty (Get-RawProperty $down 'after') 'lit') -ne $false) {
        $p += 'play: the UI press and release (takeoff lit, landing unlit) were not observed'
    }
    $holds = Get-RawProperty $ui 'holds'
    $order = Get-RawProperty $holds 'orderChange'; $selection = Get-RawProperty $holds 'selectionChange'; $effect = Get-RawProperty $holds 'effectChange'
    if (-not ([string] (Get-RawProperty $order 'click')).Contains('changed while it was held') -or -not (Test-Near (Get-RawProperty $order 'heightAfter') ([double] (Get-RawProperty $order 'heightBefore')) 0.001) -or
        -not ([string] (Get-RawProperty $selection 'click')).Contains('changed while it was held') -or (Get-RawProperty $selection 'grounded') -ne $true -or
        (Get-RawProperty $effect 'replaced') -ne $true -or (Get-RawProperty $effect 'grounded') -ne $true) { $p += 'play: the holds across an order, selection and effect change were not observed doing nothing' }
    # Every click the UI cells read is the recipient's own (its name first, as the product reports it), on the recipient's
    # own drawn slot, whose drawn active mark follows the flight.
    $actor = [string] (Get-RawProperty $ui 'actor')
    if (-not $actor -or [string] (Get-RawProperty $slot 'unit') -cne $actor -or [string] (Get-RawProperty (Get-RawProperty $up 'after') 'unit') -cne $actor -or [string] (Get-RawProperty (Get-RawProperty $down 'after') 'unit') -cne $actor -or
        (Get-RawProperty $slot 'activeMarkShown') -ne $false -or (Get-RawProperty (Get-RawProperty $up 'after') 'activeMarkShown') -ne $true -or (Get-RawProperty (Get-RawProperty $down 'after') 'activeMarkShown') -ne $false) {
        $p += 'play: the recipient''s own drawn slot and its drawn active mark (off, on in flight, off landed) were not observed'
    }
    $clicks = @((Get-RawProperty $up 'flyClick'), (Get-RawProperty $down 'flyClick'), (Get-RawProperty $order 'click'), (Get-RawProperty (Get-RawProperty $ui 'fullBar') 'click'))
    if (-not $actor -or @($clicks | Where-Object { -not ([string] $_).StartsWith($actor + '|') }).Count -gt 0) { $p += 'play: the UI cells'' clicks were not all the recipient''s' }
    $panel = Get-RawProperty $holds 'panel'
    if ((Get-RawProperty $panel 'visible') -ne $true -or (Get-RawProperty $panel 'pressed') -ne $true -or (Get-RawProperty $panel 'replaced') -ne $true -or (Get-RawProperty $panel 'released') -ne $true -or
        -not ([string] (Get-RawProperty $panel 'staleAction')).Contains('speed, source or turn changed while the button was held') -or (Get-RawProperty $panel 'staleGrounded') -ne $true -or
        (Get-RawProperty $panel 'freshReleased') -ne $true -or (Get-RawProperty $panel 'freshOnSpell') -ne $true -or [string] (Get-RawProperty $panel 'freshSource') -cne $buff -or
        -not ([string] (Get-RawProperty $panel 'landing')).StartsWith($actor + '|Land|')) { $p += 'play: the panel Confirm held across a recast and redraw was not observed doing nothing, then a fresh press taking off' }
    $drag = Get-RawProperty $ui 'drag'
    $before = Get-SpellArray $ui 'shortcutsBefore'; $after = Get-SpellArray $drag 'shortcutsAfter'
    if ((Get-RawProperty $drag 'manager') -ne $true -or (Get-RawProperty $drag 'dragStarted') -ne $false -or $null -eq $before -or $null -eq $after -or $before.Count -lt 1 -or (($before -join ';') -cne ($after -join ';')) -or @($after | Where-Object { -not ([string] $_).EndsWith('|ok') }).Count -gt 0) {
        $p += 'play: the drag refusal and the unchanged, usable unrelated shortcuts were not observed'
    }
    $full = Get-RawProperty $ui 'fullBar'
    if ((Get-RawProperty $full 'oneFree') -ne (Get-RawProperty $full 'free') -or (Get-RawProperty $full 'oneFreeOverlay') -ne $false -or (Get-RawProperty $full 'full') -ne 139 -or (Get-RawProperty $full 'fullOverlay') -ne $true -or
        -not ([string] (Get-RawProperty $full 'click')).Contains('|TakeOff|') -or (Get-RawProperty $full 'onSpell') -ne $true -or (Get-RawProperty $full 'storedUnchanged') -ne $true -or (Get-RawProperty $full 'lastSlotStillStored') -ne $true) {
        $p += 'play: the one-free and full bar placements were not observed'
    }
    $generic = Get-RawProperty $Record 'generic'
    if ((Get-RawProperty (Get-RawProperty $generic 'takeoff') 'accepted') -ne $true -or (Get-RawProperty $generic 'onSpell') -ne $true -or -not ([string] (Get-RawProperty $generic 'lit')).EndsWith('|True') -or -not ([string] (Get-RawProperty $generic 'landClick')).Contains('|Land|')) { $p += 'play: the generic ascend on the spell was not observed' }
    $both = Get-RawProperty $Record 'both'
    $sources = @(Get-SpellItems $both 'sources' | ForEach-Object { [string] $_ })
    if ($sources -cnotcontains 'BuffWingsDraconicRed' -or $sources -cnotcontains $buff -or -not ([string] (Get-RawProperty $both 'genericSource')).StartsWith('BuffWings') -or -not ([string] (Get-RawProperty $both 'commandWhileOnWings')).Contains('|Refuse|') -or
        (Get-RawProperty $both 'stillOnWings') -ne $true -or -not ([string] (Get-RawProperty $both 'commandSource')).StartsWith($buff + '#') -or (Get-RawProperty $both 'onSpell') -ne $true) { $p += "play: Wings beside the stack's Fly ($buff) was not observed" }
    $w = Get-RawProperty $Record 'wingsToolbar'
    if (-not ([string] (Get-RawProperty $w 'source')).StartsWith('BuffWings') -or (Get-RawProperty $w 'onSpell') -ne $false -or (Get-RawProperty $w 'wingsLit') -ne $true -or (Get-RawProperty $w 'flyLit') -ne $false -or
        -not ([string] (Get-RawProperty (Get-RawProperty $w 'hoverOnSpell') 'hint')).Contains('Fly spell') -or -not ([string] (Get-RawProperty (Get-RawProperty $w 'refusedClick') 'wingsClick')).Contains('Fly spell') -or
        (Get-RawProperty $w 'stillOnSpell') -ne $true -or (Get-RawProperty $w 'wingsLitOnSpell') -ne $false -or (Get-RawProperty $w 'flyLitOnSpell') -ne $true) { $p += 'play: the Wings toolbar beside the spell was not observed' }
    if ((Get-RawProperty (Get-RawProperty $w 'wingsState') 'activeMarkShown') -ne $true -or (Get-RawProperty (Get-RawProperty $w 'flyState') 'activeMarkShown') -ne $false -or
        (Get-RawProperty (Get-RawProperty $w 'wingsStateOnSpell') 'activeMarkShown') -ne $false -or (Get-RawProperty (Get-RawProperty $w 'flyStateOnSpell') 'activeMarkShown') -ne $true -or
        @('wingsState', 'flyState', 'wingsStateOnSpell', 'flyStateOnSpell' | Where-Object { [string] (Get-RawProperty (Get-RawProperty $w $_) 'unit') -cne $actor }).Count -gt 0) { $p += 'play: the drawn active marks of the Wings and the Fly command beside each other were not observed' }
    $second = Get-RawProperty $Record 'second'
    $tokens = @(Get-SpellItems $second 'tokens' | ForEach-Object { [string] $_ }); $speeds = @(Get-SpellItems $second 'airSpeeds')
    if ($tokens.Count -ne 2 -or @($tokens | Where-Object { -not $_.StartsWith($buff + '#') }).Count -gt 0 -or $tokens[0] -ceq $tokens[1] -or $speeds.Count -ne 2 -or @($speeds | Where-Object { -not (Test-Near $_ 6.096 0.01) }).Count -gt 0) { $p += 'play: the second, independent spell flyer was not observed' }
    $cast = Get-RawProperty $Record 'airborneCast'
    $wizardEffects = @(Get-SpellItems $cast 'wizardEffects' | ForEach-Object { [string] $_ })
    if ((Get-RawProperty $cast 'usesAfter') -ne ([int] (Get-RawProperty $cast 'usesBefore')) - 1 -or -not ((Get-RawProperty $cast 'heightBefore') -gt 0) -or -not (Test-Near (Get-RawProperty $cast 'heightAfter') ([double] (Get-RawProperty $cast 'heightBefore')) 0.01) -or
        $wizardEffects.Count -ne 1 -or ($wizardEffects[0] -split '\|')[1] -cne $buff -or ($wizardEffects[0] -split '\|')[3] -cne '6') { $p += 'play: the airborne cast was not observed' }
    $landed = Get-RawProperty $Record 'landed'
    $ga = @(Get-SpellItems $landed 'groundA'); $gs = @(Get-SpellItems $landed 'groundS')
    if ($ga.Count -ne 2 -or $gs.Count -ne 2 -or -not (Test-Near $ga[1] ([double] $ga[0]) 0.01) -or -not (Test-Near $gs[1] ([double] $gs[0]) 0.01)) { $p += 'play: the landings back to each ground speed were not observed' }
    return $p
}

function Get-FlyBudgetProblems($Record, [bool] $Cotw, [bool] $Pilot) {
    if ($null -eq $Record) { return @('budget: the scenario''s record is missing') }
    $buff = if ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
    $p = @()
    if ((Get-RawProperty $Record 'airFeet') -ne 60 -or -not (Test-Near (Get-RawProperty $Record 'airSpeed') 6.096 0.01) -or -not ([string] (Get-RawProperty $Record 'takeoffClick')).Contains('|TakeOff|')) { $p += 'budget: the takeoff at 60 ft was not observed' }
    if ($Pilot -and [string] (Get-RawProperty $Record 'pilotSwitch') -cne 'ok') { $p += 'budget: the pilot was not on in the pilot run' }
    if (-not $Pilot -and (Test-SpellField $Record 'pilotSwitch') -and [string] (Get-RawProperty $Record 'pilotSwitch') -ceq 'ok') { $p += 'budget: the pilot was on in the pilot-off run' }
    $keys = Get-RawProperty $Record 'keys'
    if ([string] (Get-RawProperty $keys 'up') -cne 'ok' -or [string] (Get-RawProperty $keys 'down') -cne 'ok' -or -not (Test-Near (Get-RawProperty $keys 'upSpent') 2.0 0.02) -or -not (Test-Near (Get-RawProperty $keys 'downSpent') 0.5 0.02)) { $p += 'budget: the height keys at the spell''s rates were not observed' }
    $roll = [string] (Get-RawProperty $keys 'roll')
    $firstUp = [string] (Get-RawProperty (Get-RawProperty $keys 'upCommand') 'refusal')
    if ($Pilot -and (-not $roll.Contains('Fly d20') -or -not $firstUp.Contains('Fly +8'))) { $p += 'budget: the pilot''s Fly check (+8 at CL 5) and its roll were not observed' }
    if (-not $Pilot -and $roll) { $p += 'budget: a pilot roll in the pilot-off run' }
    $load = Get-RawProperty $Record 'load'
    if ((Get-RawProperty $load 'feetLoaded') -ne 40 -or (Get-RawProperty $load 'feetLight') -ne 60 -or -not (Test-Near (Get-RawProperty $load 'speedLoaded') 4.064 0.01)) { $p += 'budget: the load''s 40 ft (the engine''s 4.064 m/s) was not observed' }
    $cases = @(Get-SpellItems $Record 'cases')
    $rate = if ($Pilot) { 1.0 } else { 2.0 }
    foreach ($f in 60, 40) {
        $exact = @($cases | Where-Object { (Get-RawProperty $_ 'feet') -eq $f -and [string] (Get-RawProperty $_ 'kind') -ceq 'exact' })
        $short = @($cases | Where-Object { (Get-RawProperty $_ 'feet') -eq $f -and [string] (Get-RawProperty $_ 'kind') -ceq 'short' })
        $fresh = @($cases | Where-Object { (Get-RawProperty $_ 'feet') -eq $f -and [string] (Get-RawProperty $_ 'kind') -ceq 'fresh3s' })
        $speed = if ($f -eq 60) { 6.096 } else { 4.064 }
        $priced = if ($exact.Count -eq 1) { [double] (Get-RawProperty (Get-RawProperty $exact[0] 'probe') 'routeMetres') + $rate * [double] (Get-RawProperty $exact[0] 'rise') } else { -1.0 }
        if ($exact.Count -ne 1 -or (Get-RawProperty $exact[0] 'committed') -ne 1 -or -not (Test-Near (Get-RawProperty $exact[0] 'speedMps') $speed 0.01) -or
            -not (Test-Near (Get-RawProperty $exact[0] 'displayedTotalMetres') $priced 0.05) -or
            -not (Test-Near (Get-RawProperty $exact[0] 'spentMetres') ([double] (Get-RawProperty $exact[0] 'displayedTotalMetres')) 0.15) -or
            -not (Test-Near (Get-RawProperty $exact[0] 'availableBeforeConfirmMetres') ([double] (Get-RawProperty $exact[0] 'displayedTotalMetres')) 0.01) -or
            (Get-RawProperty $exact[0] 'atPoint') -ne $true -or (Get-RawProperty $exact[0] 'atHeight') -ne $true) { $p += "budget: the exact order at $f ft at the spell's rates (exactly its total available, arriving) was not observed" }
        if ($short.Count -ne 1 -or (Get-RawProperty $short[0] 'committed') -ne 0 -or (Get-RawProperty $short[0] 'previewAllowed') -ne $false -or -not (Test-Near (Get-RawProperty $short[0] 'spentMetres') 0 0.001) -or
            -not (Test-Near (Get-RawProperty $short[0] 'availableBeforeConfirmMetres') ([double] (Get-RawProperty $short[0] 'displayedTotalMetres') - 0.1) 0.01) -or (Get-RawProperty $short[0] 'atPoint') -ne $false -or -not (Test-Near (Get-RawProperty $short[0] 'speedMps') $speed 0.01)) { $p += "budget: the 10 cm short refusal at $f ft was not observed" }
        if ($fresh.Count -ne 1 -or -not (Test-Near (Get-RawProperty $fresh[0] 'budgetMetres') (3 * $speed) 0.02) -or -not ((Get-RawProperty $fresh[0] 'travelled') -gt 9.4)) { $p += "budget: the fresh move at $f ft was not observed" }
    }
    $cycle = Get-RawProperty $Record 'cycle'
    $eb = @(Get-SpellItems $cycle 'effectsBefore' | ForEach-Object { [string] $_ }); $ea = @(Get-SpellItems $cycle 'effectsAfter' | ForEach-Object { [string] $_ })
    if ($eb.Count -ne 1 -or $ea.Count -ne 1 -or ($eb[0] -split '\|')[1] -cne $buff -or ($eb[0] -split '\|')[9] -cne ($ea[0] -split '\|')[9] -or [double]::Parse(($ea[0] -split '\|')[4], [Globalization.CultureInfo]::InvariantCulture) -gt [double]::Parse(($eb[0] -split '\|')[4], [Globalization.CultureInfo]::InvariantCulture) -or
        -not (Test-Near (Get-RawProperty $cycle 'landSpentMetres') (0.5 * [double] (Get-RawProperty $cycle 'from')) 0.03) -or -not (Test-Near (Get-RawProperty $cycle 'flightSpeed') 4.064 0.01) -or
        -not (Test-Near ([double] (Get-RawProperty $cycle 'againSpentSeconds') * 4.064) 0.5 0.03) -or (Get-RawProperty $Record 'wizardSlotsLeft') -ne 0 -or (Get-RawProperty (Get-RawProperty $Record 'cast') 'slotsLeft') -ne 0) { $p += "budget: the landing and second takeoff on the same $buff instance (no fresh cast) were not observed" }
    $eg = @(Get-SpellItems $cycle 'effectsAgain' | ForEach-Object { [string] $_ })
    # The cycle's clicks are the recipient's own (its name first, as the product reports it).
    $actor = [string] (Get-RawProperty $Record 'actor')
    if (-not $actor -or @((Get-RawProperty $Record 'takeoffClick'), (Get-RawProperty $cycle 'landClick'), (Get-RawProperty $cycle 'againClick') | Where-Object { -not ([string] $_).StartsWith($actor + '|') }).Count -gt 0) {
        $p += 'budget: the takeoff, the landing and the second takeoff were not all the recipient''s own clicks'
    }
    # The cast's own effect, through the landing and the second takeoff: its blueprint, caster, caster level, instance, live.
    $ec = @(Get-SpellItems (Get-RawProperty $Record 'cast') 'effects' | ForEach-Object { [string] $_ })
    $castFields = @(); if ($ec.Count -eq 1) { $castFields = @($ec[0] -split '\|') }
    $live = { param($f) $f.Count -ge 10 -and [string] $f[2] -ne '' -and [string] $f[9] -ne '' -and $f[5] -ceq 'True' -and $f[6] -ceq 'False' -and [double]::Parse($f[4], [Globalization.CultureInfo]::InvariantCulture) -gt 0 }
    if (-not (& $live $castFields)) { $p += 'budget: the cast''s effect was not read live (active, not suppressed, time left, a caster)' }
    foreach ($e in @($eb) + @($ea) + @($eg)) {
        $f = ([string] $e) -split '\|'
        if (-not (& $live $f) -or $castFields.Count -lt 10 -or $f[1] -cne $buff -or $f[1] -cne $castFields[1] -or $f[2] -cne $castFields[2] -or $f[3] -cne $castFields[3] -or $f[9] -cne $castFields[9] -or
            [double]::Parse($f[4], [Globalization.CultureInfo]::InvariantCulture) -gt [double]::Parse($castFields[4], [Globalization.CultureInfo]::InvariantCulture)) { $p += 'budget: an effect of the cycle is not the cast''s own (blueprint, caster, caster level, instance, live, time not reset)'; break }
    }
    if ($ea.Count -ne 1 -or $eg.Count -ne 1 -or ($eg[0] -split '\|')[1] -cne $buff -or ($eg[0] -split '\|')[9] -cne ($ea[0] -split '\|')[9] -or (Get-RawProperty $cycle 'sameEffectAgain') -ne $true -or
        [double]::Parse(($eg[0] -split '\|')[4], [Globalization.CultureInfo]::InvariantCulture) -gt [double]::Parse(($ea[0] -split '\|')[4], [Globalization.CultureInfo]::InvariantCulture) -or
        (Get-RawProperty $cycle 'wizardSlotsLeft') -ne 0) { $p += 'budget: after the second takeoff the caster''s uses and the same effect (read again) were not observed' }
    $r2 = Get-RawProperty $Record 'round2'
    $approval = Get-RawProperty $r2 'approval'
    if ((Get-RawProperty (Get-RawProperty $approval 'stale') 'committed') -ne 0 -or -not ([string] (Get-RawProperty (Get-RawProperty $approval 'stale') 'lastOrder')).Contains('speed, source or turn changed') -or
        -not (Test-Near (Get-RawProperty $approval 'staleSpentSeconds') 0 0.001) -or -not ((Get-RawProperty $approval 'staleMoved') -lt 0.05) -or (Get-RawProperty $approval 'staleRolled') -ne 0 -or
        -not (Test-Near (Get-RawProperty $approval 'speedShown') 6.096 0.01) -or -not (Test-Near (Get-RawProperty $approval 'engineSpeed') 3.048 0.01) -or -not (Test-Near (Get-RawProperty $approval 'speedAtClick') 3.048 0.01) -or
        [string] (Get-RawProperty $approval 'termsShown') -ceq [string] (Get-RawProperty $approval 'termsAtClick') -or (Get-RawProperty (Get-RawProperty $approval 'freshCommit') 'committed') -ne 1 -or (Get-RawProperty $approval 'restricted') -ne $true -or
        -not (Test-Near (Get-RawProperty $approval 'freshTravelled') 3.0 0.2) -or -not (Test-Near (Get-RawProperty $approval 'freshSpentSeconds') ([double] (Get-RawProperty $approval 'freshTotalMetres') / 3.048) (0.2 / 3.048)) -or
        -not (Test-Near (Get-RawProperty $approval 'unrestrictedSpeed') 6.096 0.01)) { $p += 'budget: the stale approval after the speed restriction, and the fresh order charged at the restricted speed, were not observed' }
    if ($Pilot -and -not (Test-Near (Get-RawProperty $approval 'restrictedTurnNormalMove') 9.144 0.05)) { $p += 'budget: the threshold of a turn begun under the restriction was not observed' }
    foreach ($pair in @(@('full60', 6.096), @('full40', 4.064))) {
        $m = Get-RawProperty $r2 $pair[0]
        $before = Get-RawProperty $m 'before'; $after = Get-RawProperty $m 'after'
        if ((Get-RawProperty $m 'observed') -ne $true -or -not (Test-Near (Get-RawProperty $m 'speedMps') $pair[1] 0.01) -or -not (Test-Near (Get-RawProperty $m 'budgetMetres') (3 * $pair[1]) 0.01) -or
            -not (Test-Near (Get-RawProperty $m 'orderMetres') ([double] (Get-RawProperty $m 'budgetMetres')) 0.002) -or -not (Test-Near (Get-RawProperty $m 'requestedMetres') ([double] (Get-RawProperty $m 'budgetMetres')) 0.05) -or
            -not (Test-Near (Get-RawProperty $m 'travelled') ([double] (Get-RawProperty $m 'requestedMetres')) 0.2) -or -not ((Get-RawProperty $m 'leftMetres') -lt 0.2) -or -not ((Get-RawProperty $m 'leftMetres') -gt -0.01) -or
            (Get-RawProperty $before 'ownTurn') -ne $true -or (Get-RawProperty $after 'ownTurn') -ne $true -or -not ((Get-RawProperty $m 'timeMovedSeconds') -gt 2.9)) { $p += "budget: the full move ($($pair[0])) over the whole budget was not observed" }
    }
    $stop = Get-RawProperty $r2 'stop'
    if ((Get-RawProperty (Get-RawProperty $stop 'commit') 'committed') -ne 1 -or -not ((Get-RawProperty $stop 'movedAfterStop') -lt 0.3) -or (Get-RawProperty $stop 'legsAfter') -ne 0 -or -not (Test-Near (Get-RawProperty $stop 'spentLater') ([double] (Get-RawProperty $stop 'spentMetres')) 0.001)) { $p += 'budget: the stopped order was not observed' }
    $t = Get-RawProperty $r2 'takeoff'
    $takeoffSeconds = 0.5 / 6.096
    if ((Get-RawProperty $t 'grounded') -ne $true -or -not (Test-Near (Get-RawProperty $t 'flightSpeed') 6.096 0.01) -or -not (Test-Near (Get-RawProperty $t 'exactSpentSeconds') $takeoffSeconds 0.002) -or
        -not (Test-Near (Get-RawProperty $t 'genericSpentSeconds') $takeoffSeconds 0.002) -or -not (Test-Near (Get-RawProperty $t 'shortSpentSeconds') 0 0.0005) -or -not (Test-Near (Get-RawProperty $t 'overloadSpentSeconds') 0 0.0005) -or
        -not (Test-Near (Get-RawProperty $t 'highSpentSeconds') (2.5 / 6.096) 0.003) -or (Get-RawProperty $t 'overloadGrounded') -ne $true -or (Get-RawProperty $t 'shortGrounded') -ne $true) { $p += 'budget: the ground-start takeoffs (exact, generic, short, overload, 1.5 m) were not observed' }
    if ($Pilot -and -not (Test-Near (Get-RawProperty $t 'flightNormalMove') 18.288 0.05)) { $p += 'budget: the flight''s threshold at the spell''s speed was not observed' }
    $ah = Get-RawProperty $t 'afterHigh'
    if ((Get-RawProperty $t 'exactRolled') -ne 0 -or (Get-RawProperty $t 'highRolled') -ne $(if ($Pilot) { 1 } else { 0 }) -or ($Pilot -and -not ([string] (Get-RawProperty $t 'highCheck')).Contains('vs DC 20: success')) -or (-not $Pilot -and $null -ne (Get-RawProperty $t 'highCheck'))) { $p += 'budget: the takeoffs'' checks (none for the minimum, the climb''s DC 20 above it under the pilot) were not observed' }
    if ($Pilot -and ((Get-RawProperty $ah 'failedRolled') -ne 1 -or -not ([string] (Get-RawProperty $ah 'failedCheck')).Contains('vs DC 20: failure') -or -not (Test-Near (Get-RawProperty $ah 'failedSpentSeconds') 0 0.0005) -or (Get-RawProperty $ah 'failedGrounded') -ne $true -or
        (Get-RawProperty $ah 'retryRolled') -ne 0 -or -not ([string] (Get-RawProperty $ah 'retry')).Contains('cannot be tried again') -or -not (Test-Near (Get-RawProperty $ah 'retrySpentSeconds') 0 0.0005) -or (Get-RawProperty $ah 'retryGrounded') -ne $true -or
        (Get-RawProperty $ah 'minimumAgainRolled') -ne 0)) { $p += 'budget: the failed higher takeoff and the refused retry were not observed' }
    if ((Get-RawProperty $ah 'restrictedGroundedFirst') -ne $true -or -not (Test-Near (Get-RawProperty $ah 'restrictedFlightSpeed') 3.048 0.01) -or -not ([string] (Get-RawProperty $ah 'restrictedClick')).Contains('|TakeOff|') -or
        (Get-RawProperty $ah 'restrictedOnSpell') -ne $true -or -not (Test-Near (Get-RawProperty $ah 'restrictedSpentSeconds') (0.5 / 3.048) 0.003)) { $p += 'budget: the takeoff under the speed restriction was not observed' }
    $hold = Get-RawProperty $t 'holdAcrossTurn'
    if (-not ((Get-RawProperty $hold 'newClick') -eq $false -or ([string] (Get-RawProperty $hold 'click')).Contains('changed while it was held')) -or (Get-RawProperty $hold 'pressed') -ne $true -or
        $null -eq (Get-RawProperty $hold 'heightBefore') -or -not (Test-Near (Get-RawProperty $hold 'heightAfter') ([double] (Get-RawProperty $hold 'heightBefore')) 0.001)) { $p += 'budget: the hold across a turn was not observed doing nothing' }
    if ($Pilot) {
        $corner = Get-RawProperty $r2 'corner'
        $cornerRoll = [string] (Get-RawProperty $corner 'lastCheck')
        if ((Get-RawProperty (Get-RawProperty $corner 'cornerCommit') 'committed') -ne 1 -or -not ((Get-RawProperty $corner 'displayedTotalMetres') -gt ([double] (Get-RawProperty $corner 'routeMetres') + 0.05)) -or (Get-RawProperty $corner 'checksRolled') -ne 1 -or
            -not $cornerRoll.Contains('vs DC 15') -or @(Get-SpellItems $corner 'readout' | Where-Object { @(([string] $_) -split "`n") -ccontains $cornerRoll }).Count -ne 1 -or -not ((Get-RawProperty $corner 'readoutFrame') -gt 0)) { $p += 'budget: the priced corner and its drawn roll were not observed' }
        $sustain = Get-RawProperty $t 'sustain'
        $sustainRoll = [string] (Get-RawProperty $sustain 'lastCheck')
        if (-not ([string] (Get-RawProperty $sustain 'label')).Contains('Slow flight') -or (Get-RawProperty $sustain 'sustainChecks') -ne 1 -or -not $sustainRoll.Contains('vs DC 10') -or
            @(Get-SpellItems $sustain 'readout' | Where-Object { @(([string] $_) -split "`n") -ccontains $sustainRoll }).Count -ne 1 -or -not ((Get-RawProperty $sustain 'readoutFrame') -gt 0)) { $p += 'budget: the ground-start turn''s slow-flight forecast and its drawn check were not observed' }
        $mixed = Get-RawProperty $r2 'mixedSources'
        $own = [double] (Get-RawProperty $mixed 'ownSpeed') * 3
        if ((Get-RawProperty $mixed 'observed') -ne $true -or (Get-RawProperty $mixed 'freshTurn') -ne $true -or -not (Test-Near (Get-RawProperty $mixed 'turnStartNormalMove') 18.288 0.05) -or -not (Test-Near (Get-RawProperty $mixed 'startSpeed') 6.096 0.01) -or (Get-RawProperty $mixed 'startOnSpell') -ne $true -or [string] (Get-RawProperty $mixed 'takeoff') -cne 'ok' -or -not ([string] (Get-RawProperty $mixed 'takeoffSource')).StartsWith('BuffWings') -or
            -not (Test-Near (Get-RawProperty $mixed 'takeoffSpentMetres') 1.5 0.03) -or (Get-RawProperty $mixed 'takeoffRolled') -ne 0 -or (Get-RawProperty $mixed 'takeoffFailed') -ne 0 -or
            -not (Test-Near (Get-RawProperty $mixed 'normalMove') $own 0.05) -or -not ($own -lt 17.288) -or -not ((Get-RawProperty $mixed 'airborneMetres') -gt $own / 2) -or -not ((Get-RawProperty $mixed 'airborneMetres') -lt 9.144) -or
            [string] (Get-RawProperty $mixed 'sustain') -cne 'Routine flight' -or (Get-RawProperty $mixed 'sustainChecks') -ne 0 -or (Get-RawProperty $mixed 'stillAloft') -ne $true) { $p += 'budget: the Wings after the spell in one turn (their takeoff unchecked, their own threshold) were not observed' }
        $stale = Get-RawProperty $keys 'staleTerms'
        if ((Get-RawProperty (Get-RawProperty $stale 'preview') 'accepted') -ne $false -or [string] (Get-RawProperty $stale 'termsPreview') -ceq [string] (Get-RawProperty $stale 'termsChanged') -or
            (Get-RawProperty (Get-RawProperty $stale 'afterSpeedChange') 'accepted') -ne $false -or -not ([string] (Get-RawProperty (Get-RawProperty $stale 'afterSpeedChange') 'refusal')).Contains('Press again') -or
            -not (Test-Near (Get-RawProperty $stale 'secondSpentSeconds') 0 0.0005) -or (Get-RawProperty $stale 'secondRolled') -ne 0 -or (Get-RawProperty (Get-RawProperty $stale 'fresh') 'accepted') -ne $true -or (Get-RawProperty $stale 'freshRolled') -ne 1 -or
            -not (Test-Near (Get-RawProperty $stale 'freshSpeed') 3.048 0.01) -or -not (Test-Near (Get-RawProperty $stale 'freshSpentSeconds') (2 / 3.048) 0.01) -or -not (Test-Near (Get-RawProperty $stale 'speedAfter') 6.096 0.01)) { $p += 'budget: the climb key''s confirmation across a speed change was not observed' }
    }
    elseif ($null -ne (Get-RawProperty $r2 'corner')) { $p += 'budget: a pilot corner in the pilot-off run' }
    return $p
}

# Stage C: a descent as its frame samples show it ([frame, game delta, clock, x, z, carrier, owned (-1 none), above the support
# (-9 none), flight serial, descending, paused]). The verdict reads the samples themselves (Codex R1-F9 and R1-F11 of stage C):
# - consecutive frames from before the removal through the release;
# - the removal observation (the first descending sample) is the start: its height is whatever the descent had reached in that
#   frame; each sample's game delta and pause state drove the drop from it to the next sample (round 4: the relation the samples
#   show, the product's tick running after the sampler's frame), paused frames applying none;
# - every drop from the removal observation to the last owned sample is 3.048 m/s times the preceding sample's delta (within
#   2 mm), and the aggregate within one frame's quantum; the last owned sample's own delta drove the final, partial step to
#   contact (the last owned height at most that drop); the release sample's delta is not the descent's;
# - the time to contact within two frames (and 20 ms) of the removal height / 3.048, and the product's own report within the same
#   (its game seconds, and its starting height within one frame's step of the removal observation);
# - heights never rising, one flight throughout, straight down (5 cm), continuous to the support (the last owned height within
#   one frame's step and 5 cm), the carrier 0 and the character on its support at the release (the ground-contact tolerance:
#   at most 5 cm above it and 1 cm below; every observed release placed it at 0.0 m);
# - the controller's landing confirmed (nothing pending, carrier 0, unowned), and the report naming the recipient, this cause and
#   the landing;
# - the record's summary agreeing with the samples (its times only when it states the same interval rule), and the descent bound
#   to the effect it was recorded on.
function Test-DescentNumber($Value) { return $Value -is [double] -or $Value -is [int] -or $Value -is [long] -or $Value -is [single] -or $Value -is [decimal] }
$script:DescentStepTolerance = 0.002
$script:DescentGroundTolerance = 0.05

function Get-DescentProblems($Descent, [string] $Cause, [string] $What, [string] $Bound, [string] $Name) {
    if ($null -eq $Descent) { return @("descent: the $What was not recorded") }
    $rows = Get-SpellArray $Descent 'samples'
    $t = Get-RawProperty $Descent 'derived'
    if ($null -eq $rows -or $rows.Count -lt 3 -or $null -eq $t) { return @("descent: the $What has no frame samples") }
    foreach ($r in $rows) {
        if (@($r).Count -ne 11) { return @("descent: the $What has a malformed sample") }
        foreach ($k in 0, 1, 2, 3, 4, 5, 6, 7, 8) { if (-not (Test-DescentNumber $r[$k])) { return @("descent: the $What has a sample with a missing or non-numeric field") } }
        if ($r[9] -isnot [bool] -or $r[10] -isnot [bool]) { return @("descent: the $What has a sample with a missing flag") }
    }
    $removal = -1
    for ($i = 0; $i -lt $rows.Count; $i++) { if ($rows[$i][9] -eq $true) { $removal = $i; break } }
    $release = -1
    if ($removal -ge 0) { for ($i = $removal + 1; $i -lt $rows.Count; $i++) { if ([double] $rows[$i][6] -lt 0) { $release = $i; break } } }
    if ($removal -lt 1 -or $release -lt $removal + 2) { return @("descent: the $What was not sampled from before its removal through its release") }
    $applied = 0.0; $toContact = 0.0; $quantum = 0.0; $drift = 0.0; $step = 0.0; $stepError = 0.0; $monotonic = $true; $gaps = 0
    $x0 = [double] $rows[$removal][3]; $z0 = [double] $rows[$removal][4]; $serial = [string] $rows[$removal][8]
    $lastOwned = $release - 1
    # Sample i's delta and pause state drove the drop from sample i to i + 1 (the last owned sample's, the final step to
    # contact); the release sample's delta is not the descent's.
    for ($i = $removal; $i -lt $release; $i++) {
        $dt = [double] $rows[$i][1]
        if ($dt -lt 0) { return @("descent: the $What has a negative frame time") }
        $paused = $rows[$i][10] -eq $true
        if (-not $paused) { $toContact += $dt; $quantum = [Math]::Max($quantum, $dt); if ($i -lt $lastOwned) { $applied += $dt } }
        if ($i -lt $lastOwned) {
            $before = [double] $rows[$i][6]; $now = [double] $rows[$i + 1][6]
            if ($now -gt $before + 0.001 -or [string] $rows[$i + 1][8] -cne $serial) { $monotonic = $false }
            $step = [Math]::Max($step, $before - $now)
            $stepError = [Math]::Max($stepError, [Math]::Abs(($before - $now) - $(if ($paused) { 0.0 } else { 3.048 * $dt })))
        }
    }
    for ($i = $removal + 1; $i -le $release; $i++) {
        if ([long] $rows[$i][0] -ne [long] $rows[$i - 1][0] + 1) { $gaps++ }
        $dx = [double] $rows[$i][3] - $x0; $dz = [double] $rows[$i][4] - $z0
        $drift = [Math]::Max($drift, [Math]::Sqrt($dx * $dx + $dz * $dz))
    }
    # The character's own height follows the flight (Codex R9-F3 of stage C): on every owned sample, from before the removal
    # to the last owned one, the native carrier (column 5) and the measured height above the support (column 7, present: a
    # missing support reads negative) agree with the owned height (column 6) within 1 cm (the native records agree within
    # 0.0001 m and 0.0004 m): a stalled character or a frozen carrier cannot qualify on the requested trajectory alone.
    for ($i = 0; $i -le $lastOwned; $i++) {
        $own = [double] $rows[$i][6]
        if ($own -lt 0) { continue }
        if ([double] $rows[$i][7] -lt -0.01) { return @("descent: the $What lost its support observation before the release") }
        if ([Math]::Abs([double] $rows[$i][5] - $own) -gt 0.01 -or [Math]::Abs([double] $rows[$i][7] - $own) -gt 0.01) {
            return @("descent: the $What's native carrier or measured height did not follow the owned descent")
        }
    }
    $from = [double] $rows[$removal][6]
    $lastHeight = [double] $rows[$lastOwned][6]
    $finalDelta = if ($rows[$lastOwned][10] -eq $true) { 0.0 } else { [double] $rows[$lastOwned][1] }
    $drop = $from - $lastHeight
    $tolerance = 2 * $quantum + 0.02
    $support = [double] $rows[$release][7]
    $last = [string] (Get-RawProperty $Descent 'last')
    $reported = Get-RawProperty $Descent 'reportedGameSeconds'
    $reportFrom = if ($last -match '\|from ([0-9]+\.[0-9]+)\|') { [double] $Matches[1] } else { -1.0 }
    $summary = @{}
    foreach ($k in 'durationGameSeconds', 'appliedSeconds', 'dropMetres', 'removalHeight', 'lastOwnedHeight', 'maxDrift', 'frameQuantum', 'carrierAtRelease', 'supportAtRelease') {
        $v = Get-RawProperty $t $k
        if (-not (Test-DescentNumber $v)) { return @("descent: the $What's summary has no $k") }
        $summary[$k] = [double] $v
    }
    $recordedFrom = Get-RawProperty $Descent 'from'
    # (PowerShell names are not case-sensitive: the flight's token must not reuse the parameter's name.)
    $flightToken = [string] (Get-RawProperty $Descent 'bound')
    $p = @()
    if ($gaps -gt 0 -or -not $monotonic -or $drift -gt 0.05 -or $applied -le 0 -or [Math]::Abs($drop - 3.048 * $applied) -gt 3.048 * $quantum + 0.001 -or
        $stepError -gt $script:DescentStepTolerance -or $lastHeight -gt 3.048 * $finalDelta + $script:DescentStepTolerance -or
        -not (Test-Near $toContact ($from / 3.048) $tolerance) -or $lastHeight -gt [Math]::Max(0.05, $step + 0.01) -or
        [Math]::Abs([double] $rows[$release][5]) -gt 0.001 -or $support -lt -0.01 -or $support -gt $script:DescentGroundTolerance -or
        -not (Test-DescentNumber $reported) -or -not (Test-Near $reported $toContact $tolerance) -or (Get-RawProperty $Descent 'grounded') -ne $true) {
        $p += "descent: the $What ($Cause) was not measured landing at 60 ft per round of game time, continuously and straight down"
    }
    # The harness's time summary is compared only when it states the interval rule the verdict applies (records made before
    # that rule carry another one; their times are then the verdict's own, from the samples).
    $sameRule = [string] (Get-RawProperty $t 'intervalRule') -ceq 'preceding'
    if (($sameRule -and (-not (Test-Near $summary['durationGameSeconds'] $toContact 0.001) -or -not (Test-Near $summary['appliedSeconds'] $applied 0.001))) -or -not (Test-Near $summary['dropMetres'] $drop 0.001) -or
        -not (Test-Near $summary['removalHeight'] $from 0.0001) -or -not (Test-Near $summary['lastOwnedHeight'] $lastHeight 0.0001) -or -not (Test-Near $summary['maxDrift'] $drift 0.001) -or
        $summary['maxDrift'] -lt 0 -or -not (Test-Near $summary['carrierAtRelease'] ([double] $rows[$release][5]) 0.0001) -or -not (Test-Near $summary['supportAtRelease'] $support 0.0001) -or
        -not (Test-DescentNumber $recordedFrom) -or -not (Test-Near $recordedFrom $from 0.0001)) {
        $p += "descent: the $What's recorded summary does not agree with its samples"
    }
    if (-not $Name -or -not $last.StartsWith("$Name|") -or -not $last.Contains("|$Cause|") -or -not $last.Contains('|landed|') -or -not (Test-Near $reportFrom $from ($step + 0.01))) { $p += "descent: the product's report is not this $What's (the recipient, $Cause, from its height, landed)" }
    if ((Get-RawProperty $Descent 'landingConfirmed') -ne $true -or (Get-RawProperty $Descent 'pendingReleases') -ne 0 -or -not (Test-SpellField $Descent 'ownedAtEnd') -or $null -ne (Get-RawProperty $Descent 'ownedAtEnd')) {
        $p += "descent: the $What's landing was not confirmed by the controller (nothing pending, carrier 0, unowned)"
    }
    # The flight's own token (the product's) and the effect instance it was bound to (blueprint and instance, as the effect lines give it).
    if (-not $flightToken.Contains('#') -or -not $Bound -or [string] (Get-RawProperty $Descent 'boundEffect') -cne $Bound -or $flightToken.Split('#')[0] -cne $Bound.Split('#')[0]) { $p += "descent: the $What was not bound to the recorded effect" }
    return $p
}

# The token of an effect line ("owner|blueprint|caster|CL|left|active|suppressed|from spell|dispellable|instance").
function Get-EffectToken([string] $Effect) {
    $f = $Effect -split '\|'
    if ($f.Count -lt 10) { return '' }
    return $f[1] + '#' + $f[9]
}

# The blueprint name of an effect line, or '' when it has none.
function Get-EffectBlueprint([string] $Effect) {
    $f = $Effect -split '\|'
    if ($f.Count -lt 2) { return '' }
    return [string] $f[1]
}

function Get-EffectCaster([string] $Effect) {
    $f = $Effect -split '\|'
    if ($f.Count -lt 10) { return '' }
    return [string] $f[2]
}

# A click line ("name|action|message") made for the recipient.
function Test-RecipientClick($Click, [string] $Name) { return [bool] $Name -and ([string] $Click).StartsWith($Name + '|') }

# A descent trace's flight identity on its owned interval (Codex R1-F11 of stage C, round 6), measured from the trace: the
# owned samples before the removal (owned height column 6 at or above 0; the derived samples before the removal) carry one
# serial (column 8) at or above 0; every owned sample after them carries the same; the no-flight sentinel -1 is on every
# unowned sample (after the release) and only there; at least one owned sample follows the removal. Returns the serial, or
# null when the trace does not establish it.
function Get-OwnedTraceSerial($Cell) {
    $rows = Get-SpellArray $Cell 'samples'
    $before = Get-RawProperty (Get-RawProperty $Cell 'derived') 'samplesBeforeRemoval'
    if ($null -eq $rows -or -not (Test-DescentNumber $before) -or $before -lt 1) { return $null }
    $pre = @(); $index = -1; $afterOwned = 0; $bad = 0; $owned = @()
    foreach ($r in $rows) {
        $index++
        if (@($r).Count -lt 9 -or -not (Test-DescentNumber $r[6]) -or -not (Test-DescentNumber $r[8])) { $bad++; continue }
        if ([double] $r[6] -ge 0) {
            $owned += [long] $r[8]
            if ($index -lt [int] $before) { $pre += [long] $r[8] } else { $afterOwned++ }
        }
        elseif ([long] $r[8] -ne -1) { $bad++ }
    }
    $preDistinct = @($pre | Select-Object -Unique)
    if ($bad -gt 0 -or $preDistinct.Count -ne 1 -or $preDistinct[0] -lt 0 -or $afterOwned -eq 0 -or @($owned | Where-Object { $_ -ne $preDistinct[0] }).Count -gt 0) { return $null }
    return [long] $preDistinct[0]
}

# Every effect identity a record observed (Codex R6-F1 of stage C, rounds 7-8): each full effect string's token
# (blueprint#instance), and each recorded effect token (either supported Fly blueprint, KingmakerFlightFlyBuff or FlyBuff,
# then '#' and an integer instance) held by an effect observation: a property whose name names an effect (boundEffect,
# effectBefore, effectAfter, effectAgain, effects, ...) or a rule's buff. Source tokens (bound, boundBefore, boundAfter,
# tokenBefore, tokenAgain, tokenAfterTakeoff, the sources) are flight counters, not effect hashes, and are not collected. The
# named property is skipped.
function Get-RecordEffectTokens($Node, [string] $Skip) {
    $out = New-Object System.Collections.Generic.List[string]
    $walk = $null
    $walk = {
        param($n, [string] $prop)
        if ($null -eq $n) { return }
        if ($n -is [string]) {
            if ($n -match '^[^|]+\|[^|]+\|[^|]*\|[^|]*\|[^|]*\|[^|]*\|[^|]*\|[^|]*\|[^|]*\|-?\d+$') { $out.Add((Get-EffectToken $n)) }
            elseif (($prop -match '(?i)effect' -or $prop -ceq 'buff') -and $prop -notmatch '(?i)token|source' -and $n -match '^(KingmakerFlightFlyBuff|FlyBuff)#-?\d+$') { $out.Add($n) }
            return
        }
        if ($n -is [System.Collections.IList]) { foreach ($i in $n) { & $walk $i $prop }; return }
        if ($n -is [pscustomobject]) { foreach ($p in $n.PSObject.Properties) { if ($p.Name -cne $Skip) { & $walk $p.Value $p.Name } } }
    }
    & $walk $Node ''
    return $out.ToArray()
}

# A compulsory-move record (Codex R9-F1 of stage C): nothing is required while it reports no move (a diagnostic); a real
# move (moving before the removal, no 'no move' report) must be the game's own (the expected origin), the flyer out of direct
# control at the removal, still moving after it, kept by the product, nothing refused, landed by the expected cause, on this
# stack's spell by the Wizard, taken off by the recipient.
function Get-CompulsoryMoveProblems($Cm, [string] $Origin, [string] $Cause, [string] $Name, [string] $Buff, [string] $Wizard) {
    if ($null -eq $Cm -or (Get-RawProperty $Cm 'movingBeforeRemoval') -ne $true -or ((Test-SpellField $Cm 'noCompulsoryMove') -and $null -ne (Get-RawProperty $Cm 'noCompulsoryMove'))) { return @() }
    $after = Get-RawProperty $Cm 'movedAfterRemoval'
    $effect = [string] (Get-RawProperty $Cm 'effect')
    $last = [string] (Get-RawProperty $Cm 'last')
    if (-not ([string] (Get-RawProperty $Cm 'origin')).StartsWith($Origin) -or (Get-RawProperty $Cm 'onSpell') -ne $true -or (Get-RawProperty $Cm 'descending') -ne $true -or
        -not ((Get-RawProperty $Cm 'panickedAtRemoval') -eq $true -or (Get-RawProperty $Cm 'directlyControllableAtRemoval') -eq $false) -or
        -not (Test-DescentNumber $after) -or $after -le 0.3 -or (Get-RawProperty $Cm 'compulsoryKept') -ne 1 -or (Get-RawProperty $Cm 'movesRefused') -ne 0 -or
        (Get-RawProperty $Cm 'landed') -ne $true -or -not (Test-RecipientClick $last $Name) -or -not $last.Contains('|landed|') -or -not $last.Contains($Cause) -or
        -not (Test-EffectIdentity $effect) -or (Get-EffectBlueprint $effect) -cne $Buff -or (Get-EffectCaster $effect) -cne $Wizard -or
        -not (Test-RecipientClick (Get-RawProperty $Cm 'takeoff') $Name)) {
        return @('descent: a compulsory move recorded underway at the spell''s end does not show it left running (out of direct control, kept, moving after the removal, landed)')
    }
    return @()
}

# Effect serials (round 10): an instance hash can be reused by a later buff object, so the harness records, per cell, the
# run-unique serial of each buff object it observed ('effectSerials': token -> serial). Two observations are the same effect
# by serial when both carry one, otherwise by their hash token (records without serials).
# A cell's map is used only when it reconciles with the cell's own observations (Codex R10-F1): every effect token the cell
# records appears in its map with one positive serial; an incomplete or malformed map is unknown (the hash rule applies).
function Test-CompleteEffectMap($Cell) {
    $map = Get-RawProperty $Cell 'effectSerials'
    if ($null -eq $map) { return $false }
    foreach ($tok in @(Get-RecordEffectTokens $Cell 'effectSerials' | Select-Object -Unique)) {
        $e = $map.PSObject.Properties[$tok]
        if ($null -eq $e -or -not ([string] $e.Value -match '^[1-9][0-9]*$')) { return $false }
    }
    return $true
}

function Get-EffectSerial($Cell, [string] $Token) {
    if (-not $Token -or -not (Test-CompleteEffectMap $Cell)) { return $null }
    $e = (Get-RawProperty $Cell 'effectSerials').PSObject.Properties[$Token]
    if ($null -eq $e) { return $null }
    return [long] $e.Value
}

function Test-SameEffect($CellA, [string] $TokenA, $CellB, [string] $TokenB) {
    $a = Get-EffectSerial $CellA $TokenA; $b = Get-EffectSerial $CellB $TokenB
    if ($null -ne $a -and $null -ne $b) { return $a -eq $b }
    return [bool] $TokenA -and $TokenA -ceq $TokenB
}

# Whether every cell of a record that observed effects carries a reconciled map (then serials decide freshness). A cell
# with a map must reconcile with its own observations; a cell without one (the record's first cast, written by the shared
# cast helper) is resolved only when each token it records appears in another cell's reconciled map.
function Test-RecordEffectMapsComplete($Record, [string] $Skip) {
    $cells = @(foreach ($prop in $Record.PSObject.Properties) { if ($prop.Name -cne $Skip -and $prop.Value -is [pscustomobject]) { $prop.Value } })
    $known = @{}
    foreach ($c in $cells) {
        if ($null -ne (Get-RawProperty $c 'effectSerials')) {
            if (@(Get-RecordEffectTokens $c 'effectSerials').Count -gt 0 -and -not (Test-CompleteEffectMap $c)) { return $false }
            foreach ($e in (Get-RawProperty $c 'effectSerials').PSObject.Properties) { $known[$e.Name] = $true }
        }
    }
    foreach ($c in $cells) {
        if ($null -ne (Get-RawProperty $c 'effectSerials')) { continue }
        foreach ($tok in @(Get-RecordEffectTokens $c 'effectSerials')) { if (-not $known.ContainsKey($tok)) { return $false } }
    }
    return $true
}

# Every effect serial a record's cells (and the record itself) observed, skipping the named cell.
function Get-RecordEffectSerials($Record, [string] $Skip) {
    $out = New-Object System.Collections.Generic.List[long]
    $holders = @($Record) + @(foreach ($prop in $Record.PSObject.Properties) { if ($prop.Name -cne $Skip -and $prop.Value -is [pscustomobject]) { $prop.Value } })
    foreach ($h in $holders) {
        $map = Get-RawProperty $h 'effectSerials'
        if ($null -ne $map) { foreach ($e in $map.PSObject.Properties) { $out.Add([long] $e.Value) } }
    }
    return $out.ToArray()
}

# A well-formed effect identity: ten fields, the instance an integer.
function Test-EffectIdentity([string] $Effect) {
    $f = $Effect -split '\|'
    return $f.Count -ge 10 -and $f[1] -and $f[2] -and $f[9] -match '^-?\d+$'
}

function Get-FlyDescentProblems($Record, [bool] $Cotw) {
    if ($null -eq $Record) { return @('descent: the scenario''s record is missing') }
    $buff = if ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
    $p = @()
    $flyer = [string] (Get-RawProperty $Record 'flyerId'); $wizard = [string] (Get-RawProperty $Record 'wizardId'); $name = [string] (Get-RawProperty $Record 'flyerName')
    $effects = @(Get-SpellItems (Get-RawProperty $Record 'cast') 'effects' | ForEach-Object { [string] $_ })
    if (-not $flyer -or -not $wizard -or -not $name -or $flyer -ceq $wizard -or $effects.Count -ne 1 -or ($effects[0] -split '\|')[1] -cne $buff -or (Get-EffectCaster $effects[0]) -cne $wizard -or
        -not (Test-RecipientClick (Get-RawProperty $Record 'takeoff') $name)) {
        $p += "descent: the stack's Fly ($buff) was not cast by the recorded Wizard on the recorded flyer"
    }
    # The qualified top height: 9 m, else 6 m with the record's own reason.
    $top = Get-RawProperty $Record 'topHeight'
    if (-not (Test-DescentNumber $top) -or -not ((Test-Near $top 9.0 0.01) -or ((Test-Near $top 6.0 0.01) -and [string] (Get-RawProperty $Record 'nineRefused')))) { $p += 'descent: the qualified top height (9 m, else 6 m with its reason) was not recorded' }
    # The expiry from the top, with an order probed and a paused interval, on the cast's own effect.
    $expiry = Get-RawProperty $Record 'expiry'
    $expiryEffect = Get-EffectToken ([string] (Get-RawProperty $expiry 'effectBefore'))
    $p += @(Get-DescentProblems $expiry 'Expired' 'expiry' $expiryEffect $name)
    $probe = Get-RawProperty $expiry 'orderDuringDescent'
    if ($expiryEffect -cne (Get-EffectToken $effects[0]) -or (Get-RawProperty $expiry 'shortened') -ne $true -or -not (Test-Near (Get-RawProperty $expiry 'heightBefore') ([double] $top) 0.05) -or
        (Get-RawProperty $expiry 'orderRefused') -ne $true -or $null -eq $probe -or (Get-RawProperty $probe 'accepted') -ne $false -or -not ([string] (Get-RawProperty $probe 'refusal')).Contains('drifting down') -or
        -not ([string] (Get-RawProperty $expiry 'commandDuringDescent')).Contains('drifting down') -or (Get-RawProperty (Get-RawProperty $expiry 'walk') 'ok') -ne $true) {
        $p += 'descent: the expiry from the top height (on the cast''s effect, orders refused, the command naming it, then a walk) was not measured'
    }
    $rows = Get-SpellArray $expiry 'samples'
    $paused = 0; $pausedChange = 0.0
    if ($null -ne $rows) {
        for ($i = 1; $i -lt $rows.Count; $i++) {
            if (@($rows[$i]).Count -eq 11 -and $rows[$i][10] -eq $true -and $rows[$i - 1][10] -eq $true -and [double] $rows[$i][6] -ge 0) {
                $paused++
                $pausedChange = [Math]::Max($pausedChange, [Math]::Max([Math]::Abs([double] $rows[$i][6] - [double] $rows[$i - 1][6]), [Math]::Abs([double] $rows[$i][3] - [double] $rows[$i - 1][3]) + [Math]::Abs([double] $rows[$i][4] - [double] $rows[$i - 1][4])))
            }
        }
    }
    if ($paused -lt 5 -or $pausedChange -gt 0.0005 -or (Get-RawProperty $expiry 'descentPausePausedBefore') -ne $false -or (Get-RawProperty $expiry 'descentPauseClaimed') -ne $true -or
        [string] (Get-RawProperty $expiry 'descentPauseUndo') -cne 'restored to the captured value') { $p += 'descent: the paused interval (nothing moving while the game is paused; the harness''s own pause, undone and read back) was not measured' }
    # The same from 0.5 m, on this stack's spell cast by the recorded Wizard.
    $low = Get-RawProperty $Record 'low'
    $lowEffect = [string] (Get-RawProperty $low 'effect')
    $p += @(Get-DescentProblems $low 'Expired' 'expiry from 0.5 m' (Get-EffectToken $lowEffect) $name)
    if ((Get-RawProperty $low 'shortened') -ne $true -or -not (Test-Near (Get-RawProperty $low 'heightBefore') 0.5 0.01) -or ($lowEffect -split '\|')[1] -cne $buff -or (Get-EffectCaster $lowEffect) -cne $wizard -or
        -not (Test-RecipientClick (Get-RawProperty $low 'takeoff') $name)) { $p += 'descent: the expiry from 0.5 m (this stack''s spell, the recorded flyer) was not measured' }
    # The dispel: two attempts, the rule on the bound effect observed failing (the flight held), then succeeding.
    $dispel = Get-RawProperty $Record 'dispel'
    $attempts = @(Get-SpellItems $dispel 'attempts')
    $bound = if ($attempts.Count -ge 1) { [string] (Get-RawProperty $attempts[0] 'effectBefore') } else { '' }
    $flight = if ($attempts.Count -ge 1) { [string] (Get-RawProperty $attempts[0] 'boundBefore') } else { '' }
    $ruleOk = {
        param($Attempt, [bool] $Success)
        $r = Get-RawProperty $Attempt 'boundRule'
        $null -ne $r -and (Get-RawProperty $r 'resolved') -eq $true -and (Get-RawProperty $r 'success') -eq $Success -and (Get-RawProperty $Attempt 'success') -eq $Success -and
            [string] (Get-RawProperty $r 'initiator') -ceq $wizard -and [string] (Get-RawProperty $r 'target') -ceq $flyer -and [string] (Get-RawProperty $r 'buff') -ceq $bound -and $bound -ne ''
    }
    if ($attempts.Count -ne 2 -or -not $bound.StartsWith($buff + '#') -or -not $flight -or -not (& $ruleOk $attempts[0] $false) -or (Get-RawProperty $attempts[0] 'heldAfterFailure') -ne $true -or [string] (Get-RawProperty $attempts[0] 'boundAfter') -cne $flight -or
        (Get-RawProperty $attempts[0] 'forcedDie') -ne 1 -or -not (& $ruleOk $attempts[1] $true) -or [string] (Get-RawProperty $attempts[1] 'effectBefore') -cne $bound -or [string] (Get-RawProperty $attempts[1] 'boundBefore') -cne $flight -or (Get-RawProperty $attempts[1] 'forcedDie') -ne 20 -or
        -not ([string] (Get-RawProperty $attempts[1] 'reportAfter')).Contains('|Dispelled|')) {
        $p += 'descent: the failed Dispel Magic rule on the bound effect (the flight held) and the successful one classified Dispelled were not measured'
    }
    $p += @(Get-DescentProblems $dispel 'Dispelled' 'dispel' $bound $name)
    # A cell's own cast (this stack's Fly, by the recorded Wizard), its takeoff by the recorded flyer and its descent report for
    # that flyer and cause (Codex R1-F11 of stage C).
    $cellBound = {
        param($Cell, [string] $Cause)
        $e = [string] (Get-RawProperty $Cell 'effect')
        $null -ne $Cell -and (Get-EffectBlueprint $e) -ceq $buff -and (Get-EffectCaster $e) -ceq $wizard -and (Test-RecipientClick (Get-RawProperty $Cell 'takeoff') $name) -and
            ([string] (Get-RawProperty $Cell 'takeoff')).Contains('|TakeOff|') -and ([string] (Get-RawProperty $Cell 'last')).StartsWith("$name|$Cause|")
    }
    # A recast while airborne: the old effect's and flight's identities recorded, the new effect another instance of this
    # stack's spell by the same Wizard.
    $recast = Get-RawProperty $Record 'recast'
    $recastLast = [string] (Get-RawProperty $recast 'last')
    $oldEffect = [string] (Get-RawProperty $recast 'effectBefore')
    $newEffects = @(Get-SpellItems $recast 'effects' | ForEach-Object { [string] $_ })
    if (-not ([string] (Get-RawProperty $recast 'tokenBefore')).StartsWith($buff + '#') -or (Get-EffectBlueprint $oldEffect) -cne $buff -or (Get-EffectCaster $oldEffect) -cne $wizard -or
        $newEffects.Count -ne 1 -or ($newEffects[0] -split '\|')[1] -cne $buff -or (Get-EffectCaster $newEffects[0]) -cne $wizard -or (Test-SameEffect $recast (Get-EffectToken $newEffects[0]) $recast (Get-EffectToken $oldEffect)) -or
        -not (Test-RecipientClick (Get-RawProperty $recast 'takeoff') $name) -or -not $recastLast.StartsWith("$name|")) {
        $p += 'descent: the recast''s identities (the old flight and effect, a new instance of this stack''s spell by the Wizard, the recipient) were not recorded'
    }
    if ([string] (Get-RawProperty $recast 'recastAirborne') -cne 'Success' -or -not $recastLast.Contains('|Other|') -or -not $recastLast.Contains('released (no descent)') -or
        (Get-RawProperty $recast 'groundedAfterRecast') -ne $true -or -not (Test-RecipientClick (Get-RawProperty $recast 'takeoffAgain') $name) -or -not ([string] (Get-RawProperty $recast 'takeoffAgain')).Contains('|TakeOff|') -or
        -not ([string] (Get-RawProperty $recast 'tokenAgain')).StartsWith($buff + '#') -or [string] (Get-RawProperty $recast 'tokenAgain') -ceq [string] (Get-RawProperty $recast 'tokenBefore')) {
        $p += 'descent: the recast while airborne (a free release, no descent, then a takeoff on the new effect) was not measured'
    }
    # A second caster's Fly.
    $second = Get-RawProperty $Record 'secondCaster'
    $secondId = [string] (Get-RawProperty $second 'secondCaster')
    $secondLast = [string] (Get-RawProperty $second 'last')
    $after = @(Get-SpellItems $second 'effectsAfter' | ForEach-Object { [string] $_ })
    if ($null -eq $second -or -not $secondId -or $secondId -ceq $wizard -or $secondId -ceq $flyer -or [string] (Get-RawProperty $second 'firstCaster') -cne $wizard -or [string] (Get-RawProperty $second 'cast') -cne 'Success' -or
        (Get-EffectCaster ([string] (Get-RawProperty $second 'effectBefore'))) -cne $wizard -or -not $secondLast.Contains('|Other|') -or -not $secondLast.Contains('released (no descent)') -or
        (Get-RawProperty $second 'groundedAfter') -ne $true -or (Get-RawProperty $second 'descendedAfter') -ne $false -or -not (Test-SpellField $second 'sourceAfter') -or $null -ne (Get-RawProperty $second 'sourceAfter') -or
        $after.Count -ne 1 -or (Get-EffectCaster $after[0]) -cne $secondId -or ($after[0] -split '\|')[1] -cne $buff -or -not (Test-RecipientClick (Get-RawProperty $second 'takeoff') $name) -or -not ([string] (Get-RawProperty $second 'takeoff')).Contains('|TakeOff|') -or
        (Get-EffectCaster ([string] (Get-RawProperty $second 'effectAfterTakeoff'))) -cne $secondId -or [string] (Get-RawProperty $second 'tokenAfterTakeoff') -ceq [string] (Get-RawProperty $second 'tokenBefore')) {
        $p += 'descent: the second caster''s replacement (a free release, no descent or transfer, then a takeoff on the second caster''s effect) was not measured'
    }
    # The replacement's identities (Codex R1-F11 of stage C, round 4): the flight replaced is the recast's re-takeoff, and the
    # second caster's takeoff is a flight of this stack's spell on that caster's effect instance.
    $secondAfter = [string] (Get-RawProperty $second 'tokenAfterTakeoff')
    if (-not ([string] (Get-RawProperty $second 'tokenBefore')).StartsWith($buff + '#') -or [string] (Get-RawProperty $second 'tokenBefore') -cne [string] (Get-RawProperty $recast 'tokenAgain') -or
        -not $secondAfter.StartsWith($buff + '#') -or -not (Get-EffectToken ([string] (Get-RawProperty $second 'effectAfterTakeoff'))).StartsWith($buff + '#') -or
        $after.Count -ne 1 -or (Get-EffectToken ([string] (Get-RawProperty $second 'effectAfterTakeoff'))) -cne (Get-EffectToken $after[0])) {
        $p += 'descent: the second caster''s replacement and takeoff identities (the recast''s flight replaced; a flight of this stack''s spell on the second caster''s effect) were not recorded'
    }
    # The replacement effects (Codex R1-F11 of stage C, round 5): the effect the second caster replaced is the recast's new
    # instance (the Wizard's), never the recast's earlier one; the effect it then flies on is that caster's own instance.
    $recastNew = if ($newEffects.Count -eq 1) { Get-EffectToken $newEffects[0] } else { '' }
    $secondBefore = [string] (Get-RawProperty $second 'effectBefore')
    if (-not $recastNew -or -not (Test-SameEffect $second (Get-EffectToken $secondBefore) $recast $recastNew) -or (Test-SameEffect $second (Get-EffectToken $secondBefore) $recast (Get-EffectToken $oldEffect)) -or (Get-EffectCaster $secondBefore) -cne $wizard -or
        $after.Count -ne 1 -or (Test-SameEffect $second (Get-EffectToken $after[0]) $recast $recastNew)) {
        $p += 'descent: the second caster''s replacement does not reconcile with the recast (the recast''s new instance replaced, by another caster''s own instance)'
    }
    # The Wings beside the spell.
    $wings = Get-RawProperty $Record 'wings'
    $p += @(Get-DescentProblems $wings 'Expired' 'expiry beside the Wings' (Get-EffectToken ([string] (Get-RawProperty $wings 'effect'))) $name)
    if (-not ([string] (Get-RawProperty $wings 'tokenBefore')).StartsWith($buff + '#') -or (Get-RawProperty $wings 'wingsStillOn') -ne $true -or -not ([string] (Get-RawProperty $wings 'wingsSource')).StartsWith('BuffWings')) {
        $p += 'descent: with the Wings also on, the spell''s expiry (on the spell, the Wings kept and flown after) was not measured'
    }
    # Its own flight (Codex R1-F11 of stage C, round 4): the traced flight is the one the cell recorded, which is the second
    # caster's takeoff (the same source token and effect instance), not another cell's.
    $wingsEffect = Get-EffectToken ([string] (Get-RawProperty $wings 'effect'))
    if ([string] (Get-RawProperty $wings 'bound') -cne [string] (Get-RawProperty $wings 'tokenBefore') -or [string] (Get-RawProperty $wings 'tokenBefore') -cne $secondAfter -or
        -not $wingsEffect -or [string] (Get-RawProperty $wings 'boundEffect') -cne $wingsEffect -or -not (Test-SameEffect $wings $wingsEffect $second (Get-EffectToken ([string] (Get-RawProperty $second 'effectAfterTakeoff'))))) {
        $p += 'descent: the Wings cell''s trace is not its own flight (the second caster''s takeoff, on that effect)'
    }
    $wingsEffectText = [string] (Get-RawProperty $wings 'effect')
    if ((Get-EffectCaster $wingsEffectText) -cne $secondId -or (Get-EffectBlueprint $wingsEffectText) -cne $buff) {
        $p += 'descent: the Wings cell''s effect is not the second caster''s Fly it flew on'
    }
    # Controls during a descent (displacements present, non-negative and within 5 cm).
    $c = Get-RawProperty $Record 'controls'
    $ascend = Get-RawProperty $c 'ascendDuring'
    $m1 = Get-RawProperty $c 'movedAfterRemoval'; $m2 = Get-RawProperty $c 'movedAfterClick'; $walk = Get-RawProperty $c 'walkAfter'
    if ($null -eq $c -or (Get-RawProperty $c 'moveUnderway') -ne $true -or (Get-RawProperty $c 'descending') -ne $true -or -not (Test-DescentNumber $m1) -or $m1 -lt 0 -or $m1 -gt 0.05 -or
        -not (Test-DescentNumber $m2) -or $m2 -lt 0 -or $m2 -gt 0.05 -or -not ((Get-RawProperty $c 'clickRefused') -ge 1) -or -not ([string] (Get-RawProperty $c 'heightChange')).Contains('drifting down') -or
        $null -eq $ascend -or (Get-RawProperty $ascend 'accepted') -ne $false -or -not ([string] (Get-RawProperty $ascend 'refusal')).Contains('drifting down') -or (Get-RawProperty $c 'landed') -ne $true -or
        -not ([string] (Get-RawProperty $c 'last')).Contains('|landed|') -or -not (Test-DescentNumber $walk) -or $walk -le 1 -or -not (& $cellBound $c 'Expired')) {
        $p += 'descent: the controls during a descent (on this stack''s spell by the Wizard, the recipient''s: a move stopped, a new move, a height change and the ascend refused, a walk after) were not measured'
    }
    # A loss of all actions.
    $h = Get-RawProperty $Record 'helpless'
    $e0 = [string] (Get-RawProperty $h 'effectBefore')
    if ($null -eq $h -or (Get-RawProperty $h 'cantMoveStillFlying') -ne $true -or (Get-RawProperty $h 'paralysisOwned') -ne $true -or (Get-RawProperty $h 'paralyzedAfterRetire') -ne $false -or (Get-RawProperty $h 'helpless') -ne $true -or
        (Get-RawProperty $h 'grounded') -ne $true -or -not (Test-DescentNumber (Get-RawProperty $h 'carrier')) -or [Math]::Abs([double] (Get-RawProperty $h 'carrier')) -gt 0.01 -or (Get-RawProperty $h 'sawDescent') -ne $false -or
        -not ([string] (Get-RawProperty $h 'last')).Contains('|LostAllActions|') -or -not ((Get-RawProperty $h 'released') -ge 1) -or -not $e0.StartsWith($buff + '#') -or
        [string] (Get-RawProperty $h 'effectAfter') -cne $e0 -or [string] (Get-RawProperty $h 'effectAgain') -cne $e0 -or -not (Test-RecipientClick (Get-RawProperty $h 'takeoffAgain') $name) -or
        -not ([string] (Get-RawProperty $h 'takeoffAgain')).Contains('|TakeOff|') -or (Get-RawProperty $h 'onSpellAgain') -ne $true) {
        $p += 'descent: the release of a spell flyer that lost all actions (CantMove kept it, Paralyzed released it free, the same effect after) was not measured'
    }
    # A descent interrupted by another writer.
    $x = Get-RawProperty $Record 'interrupted'
    $xLast = [string] (Get-RawProperty $x 'last')
    $xa = Get-RawProperty $x 'admission'
    $marked = [string] (Get-RawProperty $xa 'expectedMarkedBits')
    if ($null -eq $xa -or -not (Test-SpellField $xa 'refusal') -or $null -ne (Get-RawProperty $xa 'refusal') -or -not ($marked -match '^0x[0-9A-F]{8}$') -or [string] (Get-RawProperty $xa 'carrierBits') -cne $marked -or
        -not (Test-DescentNumber (Get-RawProperty $xa 'owned')) -or (Get-RawProperty $xa 'descending') -ne $true -or (Get-RawProperty $xa 'paused') -ne $false -or (Get-RawProperty $xa 'nativeWriter') -ne $false -or
        (Get-RawProperty $xa 'pitPart') -ne $false -or (Get-RawProperty $xa 'harnessWriteHeld') -ne $false -or -not (& $cellBound $x 'Expired') -or -not $xLast.Contains('ForeignWriter')) {
        $p += 'descent: the interruption was not admitted on the product''s exact marked carrier of a live, running descent on this stack''s spell, or not released by the foreign writer'
    }
    if ($null -eq $x -or (Get-RawProperty $x 'admitted') -ne $true -or (Get-RawProperty $x 'descendingBefore') -ne $true -or -not (Test-SpellField $x 'owned') -or $null -ne (Get-RawProperty $x 'owned') -or
        (Get-RawProperty $x 'descendingAfter') -ne $false -or -not (Test-Near (Get-RawProperty $x 'carrier') 1.25 0.001) -or -not $xLast.Contains('released by another cause') -or $xLast.Contains('|landed|') -or
        (Get-RawProperty $x 'restored') -ne $true -or -not (Test-Near (Get-RawProperty $x 'carrierAfterRestore') 0 0.001) -or -not ((Get-RawProperty $x 'walkAfter') -gt 1)) {
        $p += 'descent: the descent interrupted by another writer (admitted, let go, released by another cause, restored, a walk) was not measured'
    }
    # A Ctrl click during the descent (the game paused by the harness, then undone and read back), with the Wings still on and on
    # the spell alone. Since 0.1.5 (ab15b7a) a descending flyer starts no Flight aim: the click reaches the game's own move, which
    # the descent refuses with its reason (Pro review R22): no aim, nothing committed, at least one move refused, the reason
    # shown; no leg, move, roll or settlement; landed.
    $aimHeld = {
        param($Aim)
        $commit = Get-RawProperty $Aim 'commit'
        $moved = Get-RawProperty $Aim 'moved'
        $null -ne $Aim -and (& $cellBound $Aim 'Expired') -and (Get-RawProperty $Aim 'onSpell') -eq $true -and (Get-RawProperty $Aim 'shortened') -eq $true -and (Get-RawProperty $Aim 'descending') -eq $true -and
            (Get-RawProperty $Aim 'paused') -eq $true -and (Get-RawProperty $Aim 'aimPausePausedBefore') -eq $false -and [string] (Get-RawProperty $Aim 'aimPauseUndo') -ceq 'restored to the captured value' -and
            (Test-DescentNumber (Get-RawProperty $Aim 'heightAtPause')) -and (Test-Near (Get-RawProperty $Aim 'heightWhilePaused') ([double] (Get-RawProperty $Aim 'heightAtPause')) 0.001) -and
            $null -ne $commit -and (Get-RawProperty $commit 'aimActive') -eq $false -and (Get-RawProperty $commit 'committed') -eq 0 -and
            ([string] (Get-RawProperty $commit 'message')).Contains('drifting down') -and (Get-RawProperty $Aim 'movesRefused') -ge 1 -and
            (Get-RawProperty $Aim 'committed') -eq 0 -and
            (Get-RawProperty $Aim 'legsAfter') -eq 0 -and (Test-DescentNumber $moved) -and $moved -ge 0 -and $moved -le 0.05 -and (Get-RawProperty $Aim 'rolled') -eq 0 -and (Get-RawProperty $Aim 'settlementsAdded') -eq 0 -and
            (Get-RawProperty $Aim 'landed') -eq $true -and ([string] (Get-RawProperty $Aim 'last')).Contains('|landed|')
    }
    $aim = Get-RawProperty $Record 'aim'
    if (-not (& $aimHeld $aim) -or (Get-RawProperty $aim 'wingsOn') -ne $true -or -not ([string] (Get-RawProperty $aim 'activeSourceDuring')).StartsWith('BuffWings') -or
        (Get-RawProperty (Get-RawProperty $aim 'wingsTakeoff') 'accepted') -ne $true -or -not ([string] (Get-RawProperty $aim 'wingsSource')).StartsWith('BuffWings')) {
        $p += 'descent: a Ctrl aim during the descent with the Wings on (refused with its reason; no order, leg, move, roll or charge; the Wings after) was not measured'
    }
    $solo = Get-RawProperty $Record 'aimSpellOnly'
    $soloWalk = Get-RawProperty $solo 'walkAfter'
    if (-not (& $aimHeld $solo) -or (Get-RawProperty $solo 'wingsOn') -ne $false -or -not (Test-SpellField $solo 'activeSourceDuring') -or $null -ne (Get-RawProperty $solo 'activeSourceDuring') -or
        -not (Test-DescentNumber $soloWalk) -or $soloWalk -le 1) {
        $p += 'descent: a Ctrl aim during a spell-only descent (no source left: refused with the descent''s reason; no order, leg, move, roll or charge; a walk after) was not measured'
    }
    # Each trace is its own flight's (Codex R1-F11 of stage C, rounds 4-6): on every sample the flight owns (owned height
    # column 6 at or above 0) the serial (column 8) is present and one value, the cell's serial at its start; the no-flight
    # sentinel -1 only where the flight is not owned (after the release); the owned samples include the descent itself
    # (owned samples from the removal on: index at or after the derived samples before the removal). Required on every record (no marker selects a weaker path); the record's round is at least 5.
    $round = Get-RawProperty $Record 'descentRound'
    if (-not (Test-DescentNumber $round) -or [double] $round -lt 5 -or [double] $round -ne [math]::Floor([double] $round)) { $p += 'descent: the record does not state its round (5 or later)' }
    $serials = @{}
    foreach ($k in 'expiry', 'low', 'dispel', 'wings') {
        $cell = Get-RawProperty $Record $k
        $rows = Get-SpellArray $cell 'samples'
        if ($null -eq $rows) { $rows = @() }
        $start = Get-RawProperty $cell 'serialAtStart'
        if (-not (Test-DescentNumber $start) -or [long] $start -lt 0) { $p += "descent: the $k cell does not record the flight it began with"; continue }
        $bad = 0; $owned = 0; $descendingOwned = 0; $index = -1
        $beforeRemoval = Get-RawProperty (Get-RawProperty $cell 'derived') 'samplesBeforeRemoval'
        if (-not (Test-DescentNumber $beforeRemoval) -or $beforeRemoval -lt 1) { $p += "descent: the $k trace does not mark its removal"; continue }
        foreach ($r in $rows) {
            $index++
            if (@($r).Count -lt 11 -or -not (Test-DescentNumber $r[6]) -or -not (Test-DescentNumber $r[8])) { $bad++; continue }
            if ([double] $r[6] -ge 0) {
                $owned++
                if ([long] $r[8] -ne [long] $start) { $bad++ }
                if ($index -ge [int] $beforeRemoval) { $descendingOwned++ }
            }
            elseif ([long] $r[8] -ne -1) { $bad++ }
        }
        if ($rows.Count -eq 0 -or $owned -eq 0 -or $descendingOwned -eq 0 -or $bad -gt 0) { $p += "descent: the $k trace does not carry its flight's serial on every owned sample (the sentinel only after the release)"; continue }
        $serials[$k] = [long] $start
    }
    if ($serials.Count -eq 4 -and @($serials.Values | Select-Object -Unique).Count -ne 4) { $p += 'descent: two cells share one flight''s trace (each cell flies its own takeoff)' }
    # The Wings action during the descent (Codex R1-F2 of stage C, round 4; required on every record, Codex R5-F1): the decision
    # hint names the descent, the slot's real click gives the descent's reason, the toggle stays on and the height holds.
    if ($true) {
        $wa = Get-RawProperty $aim 'wingsAction'
        $waClick = [string] (Get-RawProperty (Get-RawProperty $wa 'click') 'wingsClick')
        if ($null -eq $wa -or (Get-RawProperty $wa 'slot') -ne $true -or [string] (Get-RawProperty $wa 'hint') -cne 'Wings: refused: the Fly spell has ended: the character is drifting down to the ground.' -or
            -not $waClick.StartsWith("$name|") -or -not $waClick.Contains('drifting down') -or
            (Get-RawProperty $wa 'clicksAdded') -ne 1 -or
            (Get-RawProperty $wa 'toggleBefore') -ne $true -or (Get-RawProperty $wa 'toggleAfter') -ne $true -or (Get-RawProperty $wa 'descending') -ne $true -or
            -not (Test-DescentNumber (Get-RawProperty $wa 'height')) -or -not (Test-Near (Get-RawProperty $wa 'height') ([double] (Get-RawProperty $aim 'heightAtPause')) 0.001)) {
            $p += 'descent: the Wings action during the descent (its hint and its slot click giving the descent''s reason; the toggle unchanged; nothing moved) was not measured'
        }
    }
    # The out-of-combat attempt (a diagnostic, Codex R9-F1): held to the full checks only if it ever carries a real move.
    $p += @(Get-CompulsoryMoveProblems (Get-RawProperty $Record 'compulsoryOutOfCombat') 'UnitFearController.TickOnUnit' '|Expired|' $name $buff $wizard)
    # Unpaused presses during a descent (Codex R1-F2 of stage C, round 5): on the Wings slot and on the Fly command's slot, a
    # press and its release at least one measured descent step (5 cm) apart give the descent's reason, no held-change refusal,
    # the toggle unchanged; a press held across the descent's end is refused as changed and nothing takes off; nothing is
    # dispatched, spent or moved.
    $tp = Get-RawProperty $Record 'toolbarPress'
    $pressOk = {
        param($r, [string] $Decision, [string] $Text)
        $null -ne $r -and ([string] (Get-RawProperty $r 'click')).StartsWith("$name|$Decision|$Text") -and (Get-RawProperty $r 'slot') -eq $true -and (Get-RawProperty $r 'pressHandled') -eq $true -and (Get-RawProperty $r 'released') -eq $true -and
            (Get-RawProperty $r 'descendingAtPress') -eq $true -and (Get-RawProperty $r 'descendingAtRelease') -eq $true -and (Test-DescentNumber (Get-RawProperty $r 'step')) -and
            [double] (Get-RawProperty $r 'step') -ge 0.05 -and (Test-DescentNumber (Get-RawProperty $r 'heightAtPress')) -and (Test-DescentNumber (Get-RawProperty $r 'heightAtRelease')) -and
            [math]::Abs([double] (Get-RawProperty $r 'heightAtPress') - [double] (Get-RawProperty $r 'heightAtRelease') - [double] (Get-RawProperty $r 'step')) -lt 0.001 -and
            (Get-RawProperty $r 'heldRefusals') -eq 0 -and (Get-RawProperty $r 'clicksAdded') -eq 1 -and ([string] (Get-RawProperty $r 'click')).StartsWith("$name|") -and
            ([string] (Get-RawProperty $r 'click')).Contains('drifting down') -and (Get-RawProperty $r 'toggleBefore') -eq $true -and (Get-RawProperty $r 'toggleAfter') -eq $true
    }
    $across = Get-RawProperty $tp 'acrossEnd'
    $tpMoved = Get-RawProperty $tp 'moved'
    # The cell's own cast (Codex R6-F1 of stage C): this stack's spell by the recorded Wizard, a fresh instance (not an earlier
    # cell's), the recipient's takeoff; the Wings gesture refuses with the Wings text and the Fly gesture is the Fly command's
    # own decision (Busy, 'Fly:'), pressed later (lower) in the same descent.
    $tpEffect = [string] (Get-RawProperty $tp 'effect')
    $tw = Get-RawProperty $tp 'wings'; $tf = Get-RawProperty $tp 'fly'
    # Fresh: not any effect the record observed elsewhere (the top and low expiries, the dispel, the recast and its replaced
    # instance, the second caster's, the Wings cell's, the helpless cell's, the controls, the interruption, the aims).
    $earlier = @(Get-RecordEffectTokens $Record 'toolbarPress')
    $tpSerial = Get-EffectSerial $tp (Get-EffectToken ([string] (Get-RawProperty $tp 'effect')))
    # By serial only when the toolbar cell's map and every other cell's map reconcile with their observations; otherwise the
    # stricter hash rule (Codex R10-F1).
    $tpStale = if ($null -ne $tpSerial -and (Test-RecordEffectMapsComplete $Record 'toolbarPress')) { @(Get-RecordEffectSerials $Record 'toolbarPress') -contains $tpSerial } else { $earlier -ccontains (Get-EffectToken ([string] (Get-RawProperty $tp 'effect'))) }
    # Its landing report is its own descent's: the recipient, an expiry, from the height its first press was made at (within
    # a step), landed, and no other cell's report.
    $tpLast = [string] (Get-RawProperty $tp 'last')
    $tpFrom = [regex]::Match($tpLast, '^[^|]+\|Expired\|from ([0-9.]+)\|landed\|')
    $otherLasts = @(foreach ($prop in $Record.PSObject.Properties) { if ($prop.Name -cne 'toolbarPress') { [string] (Get-RawProperty $prop.Value 'last') } })
    if (-not (Test-RecipientClick $tpLast $name) -or -not $tpFrom.Success -or -not (Test-DescentNumber (Get-RawProperty $tw 'heightAtPress')) -or
        [double] $tpFrom.Groups[1].Value -lt [double] (Get-RawProperty $tw 'heightAtPress') - 0.01 -or [double] $tpFrom.Groups[1].Value -gt [double] (Get-RawProperty $tw 'heightAtPress') + 0.5 -or
        $otherLasts -ccontains $tpLast) {
        $p += 'descent: the toolbar cell''s landing report is not its own descent''s (the recipient, an expiry from the height its presses began at, landed)'
    }
    if ($null -eq $tp -or -not (Test-EffectIdentity $tpEffect) -or [string] (Get-RawProperty $tp 'cast') -cne 'Success' -or (Get-EffectBlueprint $tpEffect) -cne $buff -or (Get-EffectCaster $tpEffect) -cne $wizard -or
        ($tpEffect -split '\|')[5] -cne 'True' -or ($tpEffect -split '\|')[6] -cne 'False' -or -not (Get-EffectToken $tpEffect) -or $tpStale -or
        (Get-RawProperty $tp 'onSpell') -ne $true -or (Get-RawProperty $tp 'shortened') -ne $true -or
        -not (Test-RecipientClick (Get-RawProperty $tp 'takeoff') $name) -or -not ([string] (Get-RawProperty $tp 'takeoff')).Contains('|TakeOff|') -or
        -not (Test-DescentNumber (Get-RawProperty $tf 'heightAtPress')) -or -not (Test-DescentNumber (Get-RawProperty $tw 'heightAtRelease')) -or
        [double] (Get-RawProperty $tf 'heightAtPress') -gt [double] (Get-RawProperty $tw 'heightAtRelease') + 0.001) {
        $p += 'descent: the toolbar press cell''s own cast (this stack''s spell by the Wizard, a fresh instance, the recipient''s takeoff) or its gesture order was not recorded'
    }
    if ($null -eq $tp -or (Get-RawProperty $tp 'paused') -ne $false -or (Get-RawProperty $tp 'descending') -ne $true -or
        -not (& $pressOk $tw 'Refuse' "$name`: cannot land: the Fly spell has ended") -or -not (& $pressOk $tf 'Busy' 'Fly: the Fly spell has ended') -or
        (Get-RawProperty $across 'released') -ne $true -or -not (Test-RecipientClick (Get-RawProperty $across 'click') $name) -or -not (Test-DescentNumber (Get-RawProperty $across 'heightAtPress')) -or
        $null -eq $across -or (Get-RawProperty $across 'slot') -ne $true -or (Get-RawProperty $across 'pressHandled') -ne $true -or (Get-RawProperty $across 'descendingAtPress') -ne $true -or
        (Get-RawProperty $across 'descendingAtRelease') -ne $false -or -not (Test-SpellField $across 'heightAtRelease') -or $null -ne (Get-RawProperty $across 'heightAtRelease') -or
        (Get-RawProperty $across 'heldRefusals') -ne 1 -or (Get-RawProperty $across 'clicksAdded') -ne 1 -or -not ([string] (Get-RawProperty $across 'click')).Contains('|HeldActionChanged|') -or (Get-RawProperty $across 'groundedAfter') -ne $true -or
        (Get-RawProperty $tp 'committed') -ne 0 -or (Get-RawProperty $tp 'settlementsAdded') -ne 0 -or -not (Test-DescentNumber $tpMoved) -or $tpMoved -lt 0 -or $tpMoved -ge 0.05 -or
        (Get-RawProperty $tp 'toggleAfter') -ne $true -or -not ([string] (Get-RawProperty $tp 'last')).Contains('|landed|')) {
        $p += 'descent: unpaused presses during the descent (Wings and Fly command, a measured step apart, refused with the descent''s reason; a press across the end refused as changed) were not measured'
    }
    # Complete source tokens on every real-time flight observation (Codex R9-F2 of stage C): the stack's Fly blueprint, '#',
    # a positive integer; compared with their own kind only (never with effect instances or flight serials).
    $tokenPattern = '^' + $buff + '#[1-9][0-9]*$'
    $tokens = @(
        foreach ($k in 'expiry', 'low', 'dispel', 'wings') { [pscustomobject]@{ where = "$k.bound"; value = Get-RawProperty (Get-RawProperty $Record $k) 'bound' } }
        [pscustomobject]@{ where = 'wings.tokenBefore'; value = Get-RawProperty (Get-RawProperty $Record 'wings') 'tokenBefore' }
        foreach ($k in 'tokenBefore', 'tokenAgain') { [pscustomobject]@{ where = "recast.$k"; value = Get-RawProperty (Get-RawProperty $Record 'recast') $k } }
        foreach ($k in 'tokenBefore', 'tokenAfterTakeoff') { [pscustomobject]@{ where = "secondCaster.$k"; value = Get-RawProperty (Get-RawProperty $Record 'secondCaster') $k } }
        foreach ($at in @(Get-SpellItems (Get-RawProperty $Record 'dispel') 'attempts')) { [pscustomobject]@{ where = 'dispel attempt boundBefore'; value = Get-RawProperty $at 'boundBefore' } }
    )
    foreach ($t in $tokens) { if ([string] $t.value -cnotmatch $tokenPattern) { $p += "descent: the source token $($t.where) is not complete (the stack's Fly, '#', a positive integer)" } }
    # The dispel trace and both attempts (Codex R9-F2): the failed attempt leaves the same flight at its measured height, not
    # descending, then the successful one starts the traced descent from that height, on the same flight and effect.
    $dispelCell = Get-RawProperty $Record 'dispel'
    $att = @(Get-SpellItems $dispelCell 'attempts')
    $dBound = [string] (Get-RawProperty $dispelCell 'bound'); $dEffect = [string] (Get-RawProperty $dispelCell 'boundEffect')
    $removalHeight = Get-RawProperty (Get-RawProperty $dispelCell 'derived') 'removalHeight'
    if ($att.Count -ne 2 -or [string] (Get-RawProperty $att[0] 'boundBefore') -cne $dBound -or [string] (Get-RawProperty $att[0] 'boundAfter') -cne $dBound -or
        [string] (Get-RawProperty $att[1] 'boundBefore') -cne $dBound -or [string] (Get-RawProperty $att[0] 'effectBefore') -cne $dEffect -or [string] (Get-RawProperty $att[1] 'effectBefore') -cne $dEffect -or
        (Get-RawProperty $att[0] 'success') -ne $false -or (Get-RawProperty $att[0] 'descendingAfter') -ne $false -or (Get-RawProperty $att[0] 'heldAfterFailure') -ne $true -or
        -not (Test-DescentNumber (Get-RawProperty $att[0] 'heightBefore')) -or -not (Test-DescentNumber (Get-RawProperty $att[0] 'heightAfter')) -or
        -not (Test-Near (Get-RawProperty $att[0] 'heightAfter') ([double] (Get-RawProperty $att[0] 'heightBefore')) 0.01) -or
        (Get-RawProperty $att[1] 'success') -ne $true -or (Get-RawProperty $att[1] 'descendingAfter') -ne $true -or -not (Test-DescentNumber (Get-RawProperty $att[1] 'heightBefore')) -or
        -not (Test-Near (Get-RawProperty $att[1] 'heightBefore') ([double] (Get-RawProperty $att[0] 'heightAfter')) 0.01) -or
        -not (Test-DescentNumber $removalHeight) -or -not (Test-Near $removalHeight ([double] (Get-RawProperty $att[1] 'heightBefore')) 0.05)) {
        $p += 'descent: the dispel trace does not reconcile with its two attempts (the failed one holding the same flight at its measured height, the successful one starting the traced descent there)'
    }
    # The release reports are the recipient's (Codex R9-F2).
    foreach ($k in 'secondCaster', 'helpless') {
        if (-not (Test-RecipientClick (Get-RawProperty (Get-RawProperty $Record $k) 'last') $name)) { $p += "descent: the $k release report is not the recipient's" }
    }
    return $p
}

function Get-FlyDescentTurnProblems($Result, $Record, [bool] $Cotw) {
    if ($null -eq $Record) { return @('descent turn: the scenario''s record is missing') }
    $buff = if ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
    $p = @()
    $flyer = [string] (Get-RawProperty $Record 'flyerId'); $wizard = [string] (Get-RawProperty $Record 'wizardId'); $name = [string] (Get-RawProperty $Record 'flyerName')
    $effects = @(Get-SpellItems (Get-RawProperty $Record 'cast') 'effects' | ForEach-Object { [string] $_ })
    if (-not $flyer -or -not $wizard -or -not $name -or $flyer -ceq $wizard -or $effects.Count -ne 1 -or ($effects[0] -split '\|')[1] -cne $buff -or (Get-EffectCaster $effects[0]) -cne $wizard) {
        $p += "descent turn: the stack's Fly ($buff) was not cast by the recorded Wizard on the recorded flyer"
    }
    $order = Get-RawProperty $Record 'order'
    $bound = [string] (Get-RawProperty $order 'effectToken')
    $probe = Get-RawProperty $order 'probe'
    $refusal = Get-RawProperty $order 'orderDuringDescent'
    $rules = @(Get-SpellItems $order 'rules' | Where-Object { [string] (Get-RawProperty $_ 'buff') -ceq $bound -and (Get-RawProperty $_ 'resolved') -eq $true })
    $movedAfter = Get-RawProperty $order 'movedAfterLoss'
    if ($null -eq $probe -or @($probe.PSObject.Properties).Count -eq 0 -or (Get-RawProperty $probe 'active') -ne $true -or -not ((Get-RawProperty $order 'quoted') -gt 0) -or
        (Get-RawProperty (Get-RawProperty $order 'commit') 'committed') -ne 1 -or (Get-RawProperty $order 'dispelled') -ne $true -or $bound -cne (Get-EffectToken $effects[0]) -or
        -not $bound.StartsWith($buff + '#') -or -not ([string] (Get-RawProperty $order 'bound')).StartsWith($buff + '#') -or $rules.Count -ne 1 -or (Get-RawProperty $rules[0] 'success') -ne $true -or
        [string] (Get-RawProperty $rules[0] 'target') -cne $flyer -or [string] (Get-RawProperty $rules[0] 'initiator') -cne $wizard -or -not ([string] (Get-RawProperty $order 'reportAtRemoval')).Contains('|Dispelled|') -or
        (Get-RawProperty $order 'descending') -ne $true -or (Get-RawProperty $order 'orderRefused') -ne $true -or $null -eq $refusal -or (Get-RawProperty $refusal 'accepted') -ne $false -or
        (Get-RawProperty $order 'orderEnded') -ne 1 -or (Get-RawProperty $order 'legsAfter') -ne 0 -or -not (Test-DescentNumber $movedAfter) -or $movedAfter -lt 0 -or $movedAfter -gt 0.05 -or
        (Get-RawProperty $order 'clockStill') -ne $true -or (Get-RawProperty $order 'turnStillFlyers') -ne $true) {
        $p += 'descent turn: the paid order ended by the dispel on the bound effect on the flyer''s turn (no further leg or move, orders refused, the clock still) was not measured'
    }
    # The approved terms (Codex R1-F11 of stage C): the preview allowed the order at the quoted cost over its route to its target,
    # and the recipient's click committed exactly that one order.
    $commit = Get-RawProperty $order 'commit'
    if ((Get-RawProperty $probe 'allowed') -ne $true -or -not (Test-DescentNumber (Get-RawProperty $probe 'costMetres')) -or -not (Test-Near (Get-RawProperty $probe 'costMetres') ([double] (Get-RawProperty $order 'quoted')) 0.0005) -or
        -not (Test-DescentNumber (Get-RawProperty $probe 'routeMetres')) -or -not ((Get-RawProperty $probe 'routeMetres') -gt 0) -or -not (Test-DescentNumber (Get-RawProperty $probe 'target')) -or
        $null -eq $commit -or (Get-RawProperty $commit 'refused') -ne 0 -or (Get-RawProperty $commit 'moveOrders') -ne 1 -or
        -not ([string] (Get-RawProperty $commit 'lastOrder')).StartsWith("$name|")) {
        $p += 'descent turn: the paid order''s approved terms (the preview''s cost, route and target, the recipient''s one committed click) were not recorded'
    }
    # The settlement: one receipt at the removal whose walk and climb charge are what the turn's movement lost since the order
    # began; nothing after it; the turn and its standard action unchanged.
    $b0 = Get-RawProperty $order 'beforeOrder'; $b1 = Get-RawProperty $order 'beforeRemoval'; $s = Get-RawProperty $order 'atSettlement'; $l = Get-RawProperty $order 'afterLanding'
    # Older turn records have only the standard-action flag. Where the
    # harness also records actual and predicted states, reconcile all four
    # samples. A hover prediction never supplies a spent action.
    $readings = @($b0, $b1, $s, $l)
    if (@($readings | Where-Object { (Test-SpellField $_ 'standardPrediction') -or (Test-SpellField $_ 'standardCooldown') -or
        (Test-SpellField $_ 'hasStandard') -or (Test-SpellField $_ 'canUseAbility') -or (Test-SpellField $_ 'previewAvailable') }).Count) {
        foreach ($reading in $readings) {
            $prediction = Get-RawProperty $reading 'standardPrediction'
            if ((Get-RawProperty $reading 'standard') -ne $true -or (Get-RawProperty $reading 'hasStandard') -ne $true -or
                (Get-RawProperty $reading 'canUseAbility') -ne $true -or -not (Test-Near (Get-RawProperty $reading 'standardCooldown') 0 0) -or
                $prediction -cnotin @('Available','WillBeUsed','WillBeLost') -or
                (Get-RawProperty $reading 'previewAvailable') -ne ($prediction -ceq 'Available')) {
                $p += 'descent turn: a standard action was spent or its prediction disagrees'
            }
        }
    }
    $spent = Get-RawProperty $order 'spentMetres'; $speed = Get-RawProperty $order 'speedMps'
    $receipt = [string] (Get-RawProperty $s 'lastSettlement')
    $walked = if ($receipt -match '(^| )walked=([0-9.]+)') { [double] $Matches[2] } else { -1.0 }
    $charged = if ($receipt -match ' charged=([0-9.]+)') { [double] $Matches[1] } else { -1.0 }
    $part = @{}
    foreach ($k in 'route', 'base', 'extra', 'arrivalWalk', 'bends', 'p', 'v') { $part[$k] = if ($receipt -match " $k=([0-9.]+)") { [double] $Matches[1] } else { -1.0 } }
    $lost = if ((Test-DescentNumber (Get-RawProperty $b0 'remainingSeconds')) -and (Test-DescentNumber (Get-RawProperty $s 'remainingSeconds')) -and (Test-DescentNumber $speed)) {
        ([double] (Get-RawProperty $b0 'remainingSeconds') - [double] (Get-RawProperty $s 'remainingSeconds')) * [double] $speed } else { -1.0 }
    if ($null -eq $b0 -or $null -eq $b1 -or $null -eq $s -or $null -eq $l -or ([int] (Get-RawProperty $s 'settlements') - [int] (Get-RawProperty $b1 'settlements')) -ne 1 -or
        (Get-RawProperty $l 'settlements') -ne (Get-RawProperty $s 'settlements') -or -not $receipt -or [string] (Get-RawProperty $l 'lastSettlement') -cne $receipt -or
        $walked -lt 0 -or $charged -lt 0 -or $lost -le 0 -or [Math]::Abs($lost - ($walked + $charged)) -gt 0.02 -or -not (Test-DescentNumber $spent) -or [Math]::Abs([double] $spent - $lost) -gt 0.02 -or
        -not ($spent -le [double] (Get-RawProperty $order 'quoted') + 0.01) -or -not (Test-Near (Get-RawProperty $l 'remainingSeconds') ([double] (Get-RawProperty $s 'remainingSeconds')) 0.0005) -or
        -not (Test-Near (Get-RawProperty $l 'moveCooldown') ([double] (Get-RawProperty $s 'moveCooldown')) 0.0005) -or (Get-RawProperty $b0 'standard') -ne $true -or (Get-RawProperty $s 'standard') -ne $true -or
        (Get-RawProperty $l 'standard') -ne $true -or (Get-RawProperty $b0 'turn') -ne (Get-RawProperty $l 'turn') -or (Get-RawProperty $l 'sameTurn') -ne $true) {
        $p += 'descent turn: the order''s single settlement (its receipt equal to the movement the turn lost, no later debit, the turn and its standard action unchanged) was not measured'
    }
    # The settlement counts (Codex R1-F11 of stage C, round 4): present at all four readings, unchanged from the order to the
    # removal, exactly one more at the settlement, unchanged after the landing.
    $counts = @((Get-RawProperty $b0 'settlements'), (Get-RawProperty $b1 'settlements'), (Get-RawProperty $s 'settlements'), (Get-RawProperty $l 'settlements'))
    if ($counts.Count -ne 4 -or @($counts | Where-Object { -not (Test-DescentNumber $_) }).Count -gt 0 -or [long] $counts[1] -ne [long] $counts[0] -or
        [long] $counts[2] -ne [long] $counts[0] + 1 -or [long] $counts[3] -ne [long] $counts[2]) {
        $p += 'descent turn: the settlement counts (before the order, before the removal, at the settlement, after landing) do not show exactly one settlement at the removal'
    }
    # The receipt's components against what was observed (Codex R1-F11 of stage C): its route and base the approved terms, its
    # extra the climb's part of them; the walk the horizontal distance the recipient covered from the order to the settlement;
    # the climb charge the extra in proportion to the progress (between the confirmed and the written fractions); the height at
    # the removal the written fraction of the climb; no arrival walk or bend fee on this straight order cut short.
    $p0 = @(Get-SpellItems $b0 'position'); $p1 = @(Get-SpellItems $s 'position')
    $walkSeen = if ($p0.Count -eq 2 -and $p1.Count -eq 2 -and (Test-DescentNumber $p0[0]) -and (Test-DescentNumber $p1[0])) { [Math]::Sqrt([Math]::Pow([double] $p1[0] - [double] $p0[0], 2) + [Math]::Pow([double] $p1[1] - [double] $p0[1], 2)) } else { -1.0 }
    $h0 = Get-RawProperty $order 'heightBeforeOrder'; $target = Get-RawProperty $probe 'target'
    $hRemoval = Get-RawProperty (Get-RawProperty (Get-RawProperty $Record 'dispelDescent') 'derived') 'removalHeight'
    $lo = [Math]::Min($part['p'], $part['v']); $hi = [Math]::Max($part['p'], $part['v'])
    if (@($part.Values | Where-Object { $_ -lt 0 }).Count -gt 0 -or -not (Test-Near $part['route'] ([double] (Get-RawProperty $probe 'routeMetres')) 0.0005) -or
        -not (Test-Near $part['base'] ([double] (Get-RawProperty $order 'quoted')) 0.0005) -or -not (Test-Near $part['extra'] ($part['base'] - $part['route']) 0.0005) -or
        $walkSeen -lt 0 -or -not (Test-Near $walked $walkSeen 0.02) -or $charged -lt $part['extra'] * $lo - 0.01 -or $charged -gt $part['extra'] * $hi + 0.01 -or $part['p'] -gt 1 -or $part['v'] -gt 1 -or
        $part['arrivalWalk'] -ne 0 -or $part['bends'] -ne 0 -or -not (Test-DescentNumber $h0) -or -not (Test-DescentNumber $target) -or -not (Test-DescentNumber $hRemoval) -or
        -not (Test-Near $hRemoval ([double] $h0 + $part['v'] * ([double] $target - [double] $h0)) 0.02)) {
        $p += 'descent turn: the receipt''s components (route, base and extra of the approved terms; the walk, the climb charge and the height against the movement and climb observed) do not reconcile'
    }
    $p += @(Get-DescentProblems (Get-RawProperty $Record 'dispelDescent') 'Dispelled' 'turn''s dispel' $bound $name)
    # The expiry between turns.
    $expiry = Get-RawProperty $Record 'expiry'
    $after = @(Get-SpellItems $expiry 'effects' | ForEach-Object { [string] $_ })
    $p += @(Get-DescentProblems $expiry 'Expired' 'expiry between turns' $(if ($after.Count -eq 1) { Get-EffectToken $after[0] } else { '' }) $name)
    if ((Get-RawProperty $expiry 'flyerTurn') -ne $true -or (Get-RawProperty $expiry 'shortened') -ne $true -or -not (Test-Near (Get-RawProperty $expiry 'height') 3.0 0.05) -or $after.Count -ne 1 -or
        ($after[0] -split '\|')[1] -cne $buff -or (Get-EffectCaster $after[0]) -cne $wizard -or -not (Test-RecipientClick (Get-RawProperty $expiry 'takeoff') $name)) {
        $p += 'descent turn: the recast, takeoff and climb before the expiry between turns were not measured'
    }
    # Each turn trace is its own flight (Codex R1-F11 of stage C, round 6): the owned interval carries the identity measured
    # before the removal; the paid order's source token is the dispelled flight's, the expiry's the subsequent flight's (the
    # recast's takeoff), another serial and another effect instance.
    $dispel = Get-RawProperty $Record 'dispelDescent'
    $dispelSerial = Get-OwnedTraceSerial $dispel
    $expirySerial = Get-OwnedTraceSerial $expiry
    if ($null -eq $dispelSerial) { $p += 'descent turn: the dispel trace does not carry one flight''s serial on its owned interval (the sentinel only after the release)' }
    if ($null -eq $expirySerial) { $p += 'descent turn: the expiry trace does not carry one flight''s serial on its owned interval (the sentinel only after the release)' }
    $orderToken = [string] (Get-RawProperty $order 'bound')
    $dispelToken = [string] (Get-RawProperty $dispel 'bound'); $expiryToken = [string] (Get-RawProperty $expiry 'bound')
    if ($null -ne $dispelSerial -and $null -ne $expirySerial -and (
        $orderToken -cnotmatch ('^' + $buff + '#[1-9][0-9]*$') -or $dispelToken -cnotmatch ('^' + $buff + '#[1-9][0-9]*$') -or $orderToken -cne $dispelToken -or
        $expiryToken -cnotmatch ('^' + $buff + '#[1-9][0-9]*$') -or $expirySerial -eq $dispelSerial -or $expiryToken -ceq $dispelToken -or
        [string] (Get-RawProperty $dispel 'boundEffect') -cne $bound -or
        (Test-SameEffect $order $bound $expiry ([string] (Get-RawProperty $expiry 'boundEffect'))))) {
        $p += 'descent turn: the paid order, its dispelled flight and the subsequent flight do not reconcile (one source token per flight, the recast another flight on another effect)'
    }
    # A compulsory move goes on (Codex R9-F1 of stage C). No native compulsory move of an airborne flyer could be produced
    # (out of combat: run 20261219T091819Z; in turn-based combat: 20261219T093505Z), so the attempt is a diagnostic record and
    # not required; the rule (MagicalDescent.StopsMoveAtRemoval) is covered by its behavior test. A record that does carry a
    # real compulsory move (the flyer moving before the removal, no 'no move' report) must satisfy the full checks.
    $p += @(Get-CompulsoryMoveProblems (Get-RawProperty $Record 'compulsoryInTurn') "the game's turn-based AI" '|Dispelled|' $name $buff $wizard)
    $next = Get-SpellCheckData $Result 'fly descent turn after'
    if ((Get-RawProperty $next 'flyerTurn') -ne $true -or (Get-RawProperty $next 'grounded') -ne $true -or (Get-RawProperty $next 'ended') -ne $true -or
        -not (Test-SpellField $next 'command') -or $null -ne (Get-RawProperty $next 'command') -or (Get-RawProperty $next 'takeoffRefused') -ne $true) { $p += 'descent turn: the flyer''s next turn (on the ground, no command, ended) was not measured' }
    return $p
}

function Get-FlyUnrequestedProblems($Record, [bool] $Cotw) {
    if ($null -eq $Record) { return @('unrequested: the scenario''s record is missing') }
    $p = @()
    if (-not $Cotw) { $p += 'unrequested: the negative control runs on the Call of the Wild stack' }
    $effects = @(Get-SpellItems $Record 'effects' | ForEach-Object { [string] $_ })
    if ((Test-SpellField $Record 'request') -and $null -ne (Get-RawProperty $Record 'request')) { $p += 'unrequested: a lab request was made' }
    # Flight's own Fly: off before Sprint 14; from Sprint 14 (a record that carries the option) registered for saves but
    # never listed beside the verified Fly, with the spell-flight option off.
    $registration = [string] (Get-RawProperty $Record 'registration')
    $ownOff = if (Test-SpellField $Record 'spellFlightOption') {
        $registration -ceq 'RegisteredUnlisted' -and (Get-RawProperty $Record 'spellFlightOption') -eq $false -and (Get-RawProperty $Record 'offered') -eq $false
    } else { $registration -ceq 'Off' }
    if ((Get-RawProperty $Record 'admitted') -ne $false -or [string] (Get-RawProperty $Record 'existing') -cne 'Verified' -or -not $ownOff) { $p += 'unrequested: the boundary (not admitted; that mod''s Fly verified; Flight''s own off) was not observed' }
    if ($effects.Count -ne 1 -or ($effects[0] -split '\|')[0] -cne 'CallOfTheWild' -or ($effects[0] -split '\|')[1] -cne 'FlyBuff') { $p += 'unrequested: that mod''s cast effect was not observed' }
    if (-not (Test-SpellField $Record 'command') -or $null -ne (Get-RawProperty $Record 'command') -or $null -ne (Get-RawProperty $Record 'activeSource') -or (Get-RawProperty (Get-RawProperty $Record 'ascend') 'accepted') -ne $false -or
        -not (Get-RawProperty $Record 'direct') -or (Get-RawProperty $Record 'grounded') -ne $true) { $p += 'unrequested: no command, no source and refused takeoffs were not observed' }
    if (-not ([string] (Get-RawProperty (Get-RawProperty $Record 'wings') 'source')).StartsWith('BuffWings')) { $p += 'unrequested: the Wings flight was not observed' }
    return $p
}

# Sprint 14, s14-fly-ordinary-open, read from its own record: no lab request of any kind; the defaults (option off, Flight's
# own Fly registered for saves and not offered: RegisteredNotOffered alone, RegisteredUnlisted beside the verified Fly; not
# admitted; no Fly of Flight's on the list); the option switched through the settings call, after which exactly one Fly is on
# the Sorcerer/Wizard list at 3 (Flight's alone, that mod's with Call of the Wild) and both spellbooks offer it; the Wizard's
# level-up offered and selected it from that list; one effect of the stack's own spell on the recipient, who stayed grounded;
# the command showed its time left, took off at 0.5 m on the spell, landed and took off again; the option restored.
# The S14 replays of controls, grounded spells and cold saves use the
# player's setting. Only the inventory and library probe need lab requests.
# Replay the actual row, book, action and slot. The counts of global offers and passed checks
# cannot establish a refusal. A cold reader binds the writer's choices to its own loaded books.
function Get-FlyPairProblems([string] $Scenario, $Trial) {
    $own = $script:SpellGuids[$false].ability
    $provider = $script:SpellGuids[$true].ability
    $on = $Scenario -clike '*-on-*'
    $reload = $Scenario -clike '*-read'
    $observed = $Scenario -ceq 's13-learn-added'
    $report = if ($reload) { Get-RawProperty $Trial 'writerChoices' } else { Get-OptionalValue $Trial @('cycle','laterProvider') }
    $snapshot = if ($reload) { 'state' } else { 'postChoice' }
    $party = Get-SpellArray (Get-RawProperty $Trial $snapshot) 'party'
    if ($null -eq $party -or $party.Count -ne 4) { 'Fly pair: missing resulting party' }

    function Check-Flags($Data, $Keys, $Expected) {
        foreach ($key in $Keys) {
            $value = Get-RawProperty $Data $key
            if ($value -isnot [bool] -or $value -ne $Expected) { "Fly pair $name invalid $key" }
        }
    }
    function Test-PairKnown($Data, $Key, $First) {
        $flags = Get-SpellArray $Data $Key
        return $null -ne $flags -and $flags.Count -eq 2 -and $flags[0] -is [bool] -and $flags[1] -is [bool] -and
            $flags[0] -eq $First -and $flags[1] -ne $First
    }

    $books = @{ WizardClass = '5a38c9ac8607890409fcb8f6342da6f4'; SorcererClass = 'b3db3766a4b605040b366265e2af0e50' }
    foreach ($name in 'WizardClass','SorcererClass') {
        $wizard = $name -ceq 'WizardClass'
        $level = if ($wizard) { 6 } else { 7 }
        $uses = if ($wizard) { 2 } else { 4 }
        $r = Get-RawProperty $report $name
        $n = Get-RawProperty $r 'next'
        $caster = Get-RawProperty $r 'caster'
        Check-Flags $r @('active','legacyKnown','clean') $true
        Check-Flags $r 'option' $on
        Check-Flags $r 'providerKnown' $false
        if (-not $caster -or -not (Get-RawProperty $r 'target') -or (Get-RawProperty $r 'source') -cne $caster -or
            (Get-RawProperty $r 'result') -cne 'Success' -or (Get-RawProperty $r 'effect') -cne $script:SpellGuids[$false].buff -or
            (Get-RawProperty $r 'rested') -ne $uses -or (Get-RawProperty $r 'after') -ne ($uses - 1)) { "Fly pair $name original recast" }
        if (-not (Test-PairKnown $r 'knownAfter' $true)) { "Fly pair $name lost original or knows duplicate" }
        foreach ($field in 'flyChoices','rowAfter') {
            if ((@(Get-SpellItems $n $field) -join ',') -cne $provider) { "Fly pair $name shared row $field" }
        }
        Check-Flags $n @('classSelected','thirdLevelRow','offeredAtLevel3','filter','freeBefore','freeAfter','alternativeVisible',
            'bookUnchanged','padAlternative','alternativeSelected','spent','alternativeKnown') $true
        Check-Flags $n @('menuEligible','padEligible','eligible','selected','providerAfter','alternativeKnownBefore') $false
        if ($observed) { Check-Flags $n 'disabledAllows' $true }
        $slot = Get-RawProperty $n 'slot'
        $alt = Get-RawProperty $n 'alternative'
        if ((Get-RawProperty $n 'class') -cne $name -or (Get-RawProperty $n 'classLevel') -ne $level -or
            (Get-RawProperty $n 'book') -cne $books[$name] -or (Get-RawProperty $n 'listLevel') -ne 3 -or
            (Get-RawProperty $n 'menuRemoved') -ne 1 -or (Get-RawProperty $n 'actionsAdded') -ne 0 -or
            ($slot -isnot [int] -and $slot -isnot [long]) -or $slot -lt 0 -or (Get-RawProperty $n 'alternativeSlot') -ne $slot -or
            $alt -cnotmatch '\A[0-9a-f]{32}\z' -or $alt -cin @($own,$provider)) { "Fly pair $name wrong book, action or replacement slot" }

        $members = @($party | Where-Object { (Get-RawProperty $_ 'unit') -ceq $caster })
        if ($members.Count -ne 1) { "Fly pair $name missing caster"; continue }
        $book = @(Get-SpellItems $members[0] 'books' | Where-Object { (Get-RawProperty $_ 'book') -ceq $books[$name] })
        if ($book.Count -ne 1) { "Fly pair $name missing book"; continue }
        $known = Get-SpellArray $book[0] 'known'
        if ($null -eq $known -or $known.Count -ne 10 -or (Get-RawProperty $book[0] 'casterLevel') -ne $level -or
            @($known[3] | Where-Object { $_ -ceq $own }).Count -ne 1 -or @($known[3] | Where-Object { $_ -ceq $alt }).Count -ne 1 -or
            @($known | Where-Object { $_ -ccontains $provider }).Count -ne 0) { "Fly pair $name resulting known spells" }
        if (-not (@(Get-SpellItems $members[0] 'bar') -cmatch "\|$own\|bound\|usable\|")) { "Fly pair $name missing shortcut" }
        if ($wizard) {
            $prepared = Get-SpellArray $book[0] 'prepared'
            if ($null -eq $prepared -or $prepared.Count -ne 9 -or $prepared[2] -cnotcontains $own -or
                $prepared[2] -cnotcontains "$own|used") { 'Fly pair lost prepared copies' }
        } else {
            $slots = Get-SpellArray $book[0] 'spontaneous'
            if ($null -eq $slots -or $slots.Count -ne 9 -or $slots[2] -lt 1) { 'Fly pair lost spontaneous uses' }
        }
    }
    $wizardId = Get-OptionalValue $report @('WizardClass','caster')
    if ($wizardId -ceq (Get-OptionalValue $report @('SorcererClass','caster'))) { 'Fly pair repeated caster' }
    if ($observed) {
        $other = Get-OptionalValue $Trial @('cycle','independent')
        Check-Flags $other @('selected','thirdLevelRow') $true
        if ((Get-RawProperty $other 'caster') -cne $wizardId -or (Get-RawProperty $other 'book') -cne $books.SorcererClass -or
            (Get-RawProperty $other 'classLevel') -ne 6 -or (@(Get-SpellItems $other 'flyChoices') -join ',') -cne $provider -or
            -not (Test-PairKnown $other 'original' $true) -or -not (Test-PairKnown $other 'second' $false)) { 'Fly pair independent book' }
    }
}

function Get-PlayerOptionProblems([string] $Scenario, $Result) {
    if (($Scenario -cnotlike 's13-*' -and $Scenario -cnotlike 's15-mass-*' -and $Scenario -cne 's24-mass-ordinary-open' -and $Scenario -cne 's15-formation-open' -and $Scenario -cne 's18-formation-open' -and $Scenario -cne 's15-pose-open' -and $Scenario -cnotlike 's15-turn-spell*') -or $Scenario -cin @('s13-spell-inventory','s13-spell-survey','s13-fly-unrequested-open') -or
        $Scenario -cin $script:FlightAbsentTrials) { return }
    $p = @()
    $choice = Get-RawProperty $Result 'playerOption'
    $provider = @((Get-OptionalValue $Result @('modStack','requestedMods'))) -ccontains 'CallOfTheWild'
    $ability = $script:SpellGuids[$provider].ability
    if ($null -ne (Get-RawProperty $Result 'flySpellRequest') -or $null -ne (Get-RawProperty $Result 'flySpellSuppress') -or
        -not (Test-SpellField $choice 'refusal') -or $null -ne (Get-RawProperty $choice 'refusal') -or
        (@(Get-SpellItems $choice 'wizard3') -join ',') -cne $ability) { $p += 'player path: lab request, rejected option or wrong choice' }
    foreach ($key in 'before','beforeAdmitted','saved','admitted','restored') {
        $flag = Get-RawProperty $choice $key
        if ($flag -isnot [bool] -or $flag -ne ($key -cin @('saved','admitted','restored'))) { $p += "player path: invalid $key" }
    }
    if ($Scenario -ceq 's13-learn-write') {
        $setup = Get-OptionalValue $Result @('trial','setup')
        $uses = Get-RawProperty $setup 'sorcererBefore'
        if ($uses -le 0 -or (Get-RawProperty $setup 'sorcererAfter') -ne ($uses - 1) -or
            (Get-RawProperty $setup 'wizardAfter') -ne 1) { $p += 'player path: wrong spell resource debit' }
    }
    elseif ($Scenario -clike 's13-learn-*') {
        $cycle = Get-OptionalValue $Result @('trial','cycle')
        $source = if ($provider -and $Scenario -cne 's13-learn-added' -and $Scenario -cnotlike 's13-learn-pair-*') { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
        foreach ($key in 'off','hidden','grounded','retained','landed','disabled','unchanged') {
            $flag = Get-RawProperty $cycle $key
            if ($flag -isnot [bool] -or -not $flag) { $p += "player recovery: invalid $key" }
        }
        $prior = if ($provider) { $ability } else { '' }
        if ($null -eq (Get-SpellArray $cycle 'offChoices') -or (@(Get-SpellItems $cycle 'offChoices') -join ',') -cne $prior -or
            (@(Get-SpellItems $cycle 'choices') -join ',') -cne $ability -or (Get-RawProperty $cycle 'source') -cne $source -or
            -not (Test-Near (Get-RawProperty $cycle 'height') 0.5 0.05) -or (Get-RawProperty $cycle 'shown') -cnotlike '* left*' -or
            (Get-RawProperty $cycle 'airborneRefusal') -cnotlike 'land everyone first*') { $p += 'player recovery: choice, active source, height or refusal changed' }
    }
    return $p
}

function Get-FlyLifecycleProblems($Result, [bool] $Cotw, [bool] $Delayed) {
    $record = Get-StageRecord $Result 'fly-lifecycle'
    if (-not $record) { 'lifecycle: missing record'; return }
    if ((Get-RawProperty $record 'returned') -ne $true -or (Get-RawProperty $record 'hooks') -cne '') { 'lifecycle: unload unconfirmed' }
    if ((Get-RawProperty $record 'selectionHooks') -ne (3 * [int]$Cotw) -or (Get-RawProperty $record 'selectionAfter') -ne 0) {
        'lifecycle: selection hooks missing or left behind'
    }
    $states = @('start','off1','on1','off2','on2','unloaded')
    if ($Delayed) {
        $states += 'menu'
        if ((Get-RawProperty $Result 'earlyDisable') -ne $true) { 'lifecycle: missing early disable' }
    }
    $provider = $script:SpellGuids[$true].ability
    $reference = @(Get-SpellItems (Get-RawProperty $record 'start') 'rows' | ForEach-Object { $_.name + ':' + $_.others })
    foreach ($label in $states) {
        $state = if ($label -eq 'menu') { Get-RawProperty $Result 'inactiveAtMenu' } else { Get-RawProperty $record $label }
        $active = $label -in 'start','on1','on2'
        foreach ($key in 'active','admitted','definitions','setting','saved') {
            $flag = Get-RawProperty $state $key
            if ($flag -isnot [bool] -or $flag -ne ($active -or $key -in 'definitions','setting','saved')) { "lifecycle $label wrong $key" }
        }
        $expected = if ($Cotw) { $provider } elseif ($active) { $script:SpellGuids[$false].ability } else { '' }
        $rows = @(Get-SpellItems $state 'rows')
        $n = [int]($active -and -not $Cotw)
        if (-not $rows.Count -or $null -eq (Get-SpellArray $state 'wizard3') -or (@(Get-SpellItems $state 'wizard3') -join ',') -cne $expected -or
            (@($rows | ForEach-Object { $_.name + ':' + $_.others }) -join '|') -cne ($reference -join '|') -or
            @($rows | Where-Object { $_.raw -ne $n -or $_.filtered -ne $n }).Count) { "lifecycle $label list content changed" }
    }
    $want = if ($Cotw) { $provider } else { '' }
    foreach ($name in 'WizardClass','SorcererClass') {
        $level = Get-RawProperty $record $name
        if ((Get-RawProperty $level 'thirdLevelRow') -ne $true -or (Get-RawProperty $level 'selected') -ne $Cotw -or
            $null -eq (Get-SpellArray $level 'flyChoices') -or (@(Get-SpellItems $level 'flyChoices') -join ',') -cne $want) { "lifecycle $name choices changed" }
    }
}

function Get-FlyOrdinaryProblems($Result, $Record, [bool] $Cotw) {
    if ($null -eq $Record) { return @('ordinary: the scenario''s record is missing') }
    $p = @()
    $flightGuid = $script:SpellGuids[$false].ability; $guid = $script:SpellGuids[$Cotw].ability
    if ($null -ne (Get-OptionalValue $Result @('flySpellRequest')) -or $null -ne (Get-OptionalValue $Result @('flySpellSuppress'))) { $p += 'ordinary: a lab spell request was made' }
    $d = Get-RawProperty $Record 'defaults'
    $atLoad = if ($Cotw) { 'RegisteredUnlisted' } else { 'RegisteredNotOffered' }
    $w0 = Get-SpellArray $d 'wizard3'
    if ($null -eq $d -or (Get-RawProperty $d 'option') -ne $false -or (Get-RawProperty $d 'admitted') -ne $false -or [string] (Get-RawProperty $d 'registration') -cne $atLoad -or
        (Get-RawProperty $d 'offered') -ne $false -or (Get-RawProperty $d 'flightOwnRegistered') -ne $true -or $null -eq $w0 -or @($w0) -ccontains $flightGuid) {
        $p += 'ordinary: the defaults (option off, not admitted, Flight''s own Fly registered and not offered) were not observed'
    }
    $c = Get-RawProperty $Record 'option'
    $w1 = Get-SpellArray $c 'wizard3'
    $registration = if ($Cotw) { 'RegisteredUnlisted' } else { 'Listed' }
    if ($null -eq $c -or -not (Test-SpellField $c 'refusal') -or $null -ne (Get-RawProperty $c 'refusal') -or (Get-RawProperty $c 'option') -ne $true -or (Get-RawProperty $c 'admitted') -ne $true -or
        [string] (Get-RawProperty $c 'registration') -cne $registration -or (Get-RawProperty $c 'offered') -ne (-not $Cotw) -or $null -eq $w1 -or @($w1).Count -ne 1 -or [string] @($w1)[0] -cne $guid -or
        [string] (Get-RawProperty $c 'abilityGuid') -cne $guid -or (Get-RawProperty $c 'wizardListHasIt') -ne $true -or (Get-RawProperty $c 'sorcererListHasIt') -ne $true -or
        -not ([string] (Get-RawProperty $c 'input')).Contains('not a physical click')) {
        $p += 'ordinary: the option did not offer exactly the one expected Fly on both spellbooks'
    }
    if (-not $Cotw -and -not (@(Get-SpellItems $c 'lists' | ForEach-Object { [string] $_ }) -ccontains 'WizardSpellList')) { $p += 'ordinary: Flight''s own Fly is not on the Sorcerer/Wizard list' }
    # From fix 2: each list it joins names what casts from it (a spellbook, or a class feature's special list).
    if (-not (Test-SpellField $c 'listOwners') -or -not (Test-SpellField $c 'offerLists') -or
        (Get-RawProperty $c 'saved') -ne $true -or (Get-RawProperty $Record 'offSaved') -ne $true) {
        $p += 'ordinary: missing list ownership or settings file readback'
    }
    if (Test-SpellField $c 'listOwners') {
        $owners = @(Get-SpellItems $c 'listOwners' | ForEach-Object { [string] $_ }); $offer = @(Get-SpellItems $c 'offerLists' | ForEach-Object { [string] $_ })
        $listed = @(Get-SpellItems $c 'lists' | ForEach-Object { [string] $_ })
        $expectedLists = @(if (-not $Cotw) { $script:StandaloneFlyLists })
        if ($null -eq (Get-SpellArray $c 'lists') -or $null -eq (Get-SpellArray $c 'offerLists') -or
            (Get-RawProperty $c 'itemExcluded') -ne $true -or ($listed -join '|') -cne ($offer -join '|') -or
            (($offer | Sort-Object) -join '|') -cne (($expectedLists | Sort-Object) -join '|')) {
            $p += 'ordinary: the item book was not excluded or the offered lists disagree with the actual lists'
        }
        if ($owners.Count -ne $offer.Count -or @($owners | Where-Object { $_ -notmatch '\A[^:]+: \S' }).Count -gt 0 -or
            @($offer | Where-Object { $name = $_; -not @($owners | Where-Object { $_.StartsWith("${name}: ") }) }).Count -gt 0) {
            $p += 'ordinary: a list Flight''s Fly joins does not name the spellbook that casts from it'
        }
    }
    $learned = Get-RawProperty $Record 'learned'
    if ($null -eq $learned -or (Get-RawProperty $learned 'offeredAtLevel3') -ne $true -or (Get-RawProperty $learned 'selected') -ne $true -or [string] (Get-RawProperty $learned 'list') -cne 'WizardSpellList') {
        $p += 'ordinary: the level-up did not offer and select Fly from the list'
    }
    $effects = @(Get-SpellItems $Record 'effects' | ForEach-Object { [string] $_ })
    $owner = if ($Cotw) { 'CallOfTheWild' } else { 'Flight' }
    $buff = if ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
    $cast = Get-RawProperty $Record 'cast'
    $initial = @(Get-SpellItems $cast 'effects')
    $pattern = '^' + $owner + '\|' + $buff + '\|[^|]+\|5\|[0-9]+(?:\.[0-9]+)?\|True\|False\|True\|True\|-?[0-9]+\z'
    if ($effects.Count -ne 1 -or $initial.Count -ne 1 -or $effects[0] -cnotmatch $pattern -or $initial[0] -cnotmatch $pattern -or
        (Get-RawProperty $cast 'result') -cne 'Success' -or (Get-RawProperty $Record 'groundedAfterCast') -ne $true) {
        $p += 'ordinary: missing complete effect on the grounded recipient'
    } else {
        $e = Get-SpellEffect $effects[0]
        $first = Get-SpellEffect $initial[0]
        if ($e.caster -cne $first.caster -or $e.instance -cne $first.instance -or $e.seconds -le 280 -or $e.seconds -gt $first.seconds -or $first.seconds -gt 300 -or
            ((Test-SpellField $Record 'wizardId') -and $Record.wizardId -cne $e.caster)) { $p += 'ordinary: effect differs from the original cast' }
    }
    $cmd = Get-RawProperty $Record 'command'
    $actor = [string](Get-OptionalValue $Result @('openEnvironment','flyer'))
    if (-not $actor -or ((Test-SpellField $Record 'recipient') -and $Record.recipient -cne $actor)) { $p += 'ordinary: recipient mismatch' }
    foreach ($key in 'takeoff','again','land','landAgain') {
        $report = if ($key -in 'takeoff','again') { '|TakeOff|flying at 0.5 m.' } else { '|Land|landed.' }
        if ((Get-RawProperty $cmd $key) -cne ($actor + $report)) { $p += "ordinary: $key was not a successful command for the recipient" }
    }
    $up = Get-RawProperty $cmd 'airborne'; $upAgain = Get-RawProperty $cmd 'airborneAgain'
    if ($null -eq $cmd -or -not ([string] (Get-RawProperty $cmd 'shown')).Contains(' left') -or -not (Test-Near $up 0.5 0.05) -or [string] (Get-RawProperty $cmd 'source') -cne $buff -or
        (Get-RawProperty $cmd 'airborneRefusal') -cnotlike 'land everyone first*' -or (Get-RawProperty $cmd 'held') -ne $true -or
        (Get-RawProperty $cmd 'landed') -ne $true -or -not (Test-Near $upAgain 0.5 0.05) -or (Get-RawProperty $cmd 'landedAgain') -ne $true) {
        $p += 'ordinary: the command''s clock, takeoff, landing and second takeoff were not observed'
    }
    if (-not ([string] (Get-RawProperty $Record 'optionRestored')).StartsWith('restored to False')) { $p += 'ordinary: the option was not restored' }
    return $p
}

# F2. The movement spent is read back from the turn, independent of the order's quote.
function Get-FlyLandingProblems($Record, [bool] $Cotw) {
    $actor = [string](Get-RawProperty $Record 'actor')
    if (-not $actor) { return @('landing: missing actor') }
    foreach ($source in 'spell','wings') {
        $buff = if ($source -eq 'wings') { 'BuffWingsDraconicRed' } elseif ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
        $rise = if ($source -eq 'spell') { 2 } else { 1 }
        foreach ($action in 'plain','cancel','click','hold') {
            $name = "$source-$action"
            $c = Get-RawProperty $Record $name
            $missing = @('flightSource','sourceAfter','route','quote','startHeight','target','pending','along','heightAtPress','available','pressed','handled','heightAtArrival','heightAfter','settlements','supersessions','spentMetres','distanceLeft','lastOrder','walked','residual' | Where-Object { $null -eq (Get-RawProperty $c $_) })
            if ($missing.Count) { "landing $name missing $missing"; continue }
            $held = $action -eq 'hold'
            $end = if ($held) { $c.heightAtPress } else { 8.5 }
            $clicks = if ($action -eq 'click') { 1 } else { 0 }
            if (-not (Test-AirSourceToken $c.flightSource $buff) -or $c.sourceAfter -cne $c.flightSource -or
                (Get-OptionalValue $c @('commit','committed')) -ne 1 -or [math]::Abs($c.route - 3) -gt 0.15 -or
                [math]::Abs($c.startHeight - 7.5) -gt 0.02 -or [math]::Abs($c.target - 8.5) -gt 0.02 -or
                [math]::Abs($c.quote - $c.route - $rise) -gt 0.03) { "landing $name wrong source or climb" }
            if (-not $c.pending -or $c.along -lt $c.route * 0.49 -or $c.along -gt $c.route * 0.8 -or
                $c.heightAtPress -lt 7.8 -or $c.heightAtPress -gt 8.3 -or ($c.available -ge $c.heightAtPress / $rise) -ne $held -or
                $c.pressed -ne ($action -ne 'plain') -or ($c.pressed -and -not (Get-RawProperty $c 'released')) -or
                $c.handled -ne $clicks -or ($clicks -and (Get-RawProperty $c 'delivery') -cnotin 'button','mechanic slot') -or
                ($clicks -and [string](Get-RawProperty $c 'click') -cnotmatch ('^' + [regex]::Escape($actor) + '\|Land\|.*not enough movement'))) { "landing $name wrong budget or pointer outcome" }
            if ($c.supersessions -ne 0 -or $c.settlements -ne 1 -or $c.distanceLeft -gt 0.18 -or
                [math]::Abs($c.heightAtArrival - $end) -gt 0.08 -or [math]::Abs($c.heightAfter - $end) -gt 0.08 -or
                ($c.lastOrder -cmatch 'held the height') -ne $held -or
                $c.residual -lt 0 -or $c.residual -gt 0.35 -or ($held -and [math]::Abs([math]::Max(0.0, $c.walked - $c.route) - $c.residual) -gt 0.02) -or
                [math]::Abs($c.spentMetres - $c.route - ($end - 7.5) * $rise - $c.residual) -gt 0.04) { "landing $name wrong arrival, settlement or charge" }
        }
    }
}

# Pro's W1 of Sprint 13: the wrong-icon presses read from their own measurements. Each wrong press was made halfway, the
# climb went on past it to the uninterrupted climb's height on the same source (within 0.15 m), its arrival is its own, its
# click was that source's refusal and left the flight up; the right icon's press held the height through the arrival and landed.
function Get-FlyWrongIconProblems($Record, [bool] $Cotw) {
    if ($null -eq $Record) { return @('wrong icon: the scenario''s record is missing') }
    $p = @()
    # Round 4 (Codex R2-F1 of stage D): this stack's spell only, each climb's own commit, source tokens and arrival.
    $buff = if ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }; $owner = if ($Cotw) { 'CallOfTheWild' } else { 'Flight' }
    $castEffects = @(Get-SpellItems (Get-RawProperty $Record 'cast') 'effects' | ForEach-Object { [string] $_ })
    $ce = if ($castEffects.Count -eq 1) { Get-SpellEffect $castEffects[0] } else { $null }
    if ([string] (Get-OptionalValue $Record @('cast', 'result')) -cne 'Success' -or -not $ce -or $ce.owner -cne $owner -or $ce.buff -cne $buff -or $ce.level -cne '5') { $p += "wrong icon: the cast is not this stack's $buff at caster level 5" }
    if (((@(Get-SpellItems $Record 'sources' | ForEach-Object { [string] $_ }) | Sort-Object) -join ',') -cne ((@('BuffWingsDraconicRed', $buff) | Sort-Object) -join ',')) { $p += "wrong icon: the sources are not the Wings and this stack's spell" }
    foreach ($name in 'spellUninterrupted', 'wingsPressedDuringSpellClimb', 'flyPressedDuringSpellClimb', 'wingsUninterrupted', 'flyPressedDuringWingsClimb') {
        $cell = Get-RawProperty $Record $name
        $src = if ($name -clike '*SpellClimb' -or $name -ceq 'spellUninterrupted') { $buff } else { 'BuffWingsDraconicRed' }
        $superseded = Get-RawProperty $cell 'superseded'
        if ((Get-OptionalValue $cell @('commit', 'committed')) -ne 1 -or -not (Test-AirSourceToken ([string] (Get-RawProperty $cell 'flightSource')) $src) -or
            -not ($superseded -is [int] -or $superseded -is [long]) -or $superseded -ne 0) { $p += "wrong icon: $name is not one committed climb on its own $src flight, never superseded" }
        if ($name -cne 'flyPressedDuringSpellClimb' -and ([string] (Get-RawProperty $cell 'lastOrder') -cnotmatch '\|arrived at [0-9.]+ m\.\z' -or [string] (Get-RawProperty $cell 'sourceAfter') -cne [string] (Get-RawProperty $cell 'flightSource'))) {
            $p += "wrong icon: $name did not end in its own arrival on the same flight"
        }
    }
    function Num($Cell, [string] $Name) { $v = Get-RawProperty $Cell $Name; if ($v -is [double] -or $v -is [int] -or $v -is [long] -or $v -is [decimal]) { [double] $v } else { $null } }
    foreach ($pair in @(@('wingsPressedDuringSpellClimb', 'spellUninterrupted', 'wingsClick', 'Fly spell', ('\A' + [regex]::Escape($buff) + '#')),
                        @('flyPressedDuringWingsClimb', 'wingsUninterrupted', 'flyClick', '|Refuse|', 'BuffWings'))) {
        $cell = Get-RawProperty $Record $pair[0]; $plain = Get-RawProperty $Record $pair[1]
        $end = Num $plain 'heightAtArrival'; $half = Num $plain 'heightAtHalf'
        $pressAt = Num $cell 'heightAtPress'; $arrived = Num $cell 'heightAtArrival'; $after = Num $cell 'heightAfter'
        if ($null -eq $end -or $null -eq $half -or $end - $half -le 0.5 -or ([string] (Get-RawProperty $plain 'lastOrder')).Contains('held the height')) {
            $p += "wrong icon: the uninterrupted climb for $($pair[0]) was not measured"; continue
        }
        if ((Get-RawProperty $cell 'pressed') -ne $true -or (Get-RawProperty $cell 'released') -ne $true -or $null -eq $pressAt -or $null -eq $arrived -or $null -eq $after -or
            [Math]::Abs($arrived - 4.5) -gt 0.01 -or $arrived - $pressAt -le 0.5 -or [Math]::Abs($arrived - $end) -ge 0.15 -or [Math]::Abs($after - $arrived) -ge 0.1 -or
            ([string] (Get-RawProperty $cell 'lastOrder')).Contains('held the height') -or (Get-RawProperty $cell 'heldChangeRefusals') -ne 0 -or
            -not ([string] (Get-RawProperty $cell $pair[2])).Contains($pair[3]) -or [string] (Get-RawProperty $cell 'sourceAfter') -notmatch $pair[4]) {
            $p += "wrong icon: $($pair[0]): the climb was not left alone (pressed, climbed on to the uninterrupted height, its own arrival, the source's refusal, still up)"
        }
    }
    $right = Get-RawProperty $Record 'flyPressedDuringSpellClimb'
    $rPress = Num $right 'heightAtPress'; $rArrive = Num $right 'heightAtArrival'
    if ((Get-RawProperty $right 'pressed') -ne $true -or $null -eq $rPress -or $null -eq $rArrive -or [Math]::Abs($rArrive - $rPress) -ge 0.1 -or
        -not ([string] (Get-RawProperty $right 'lastOrder')).Contains('a press on the Fly command held the height') -or -not ([string] (Get-RawProperty $right 'flyClick')).Contains('|Land|') -or
        $null -ne (Get-RawProperty $right 'heightAfter')) {
        $p += 'wrong icon: the right icon''s press did not hold the height through the arrival and land'
    }
    return $p
}

# A Fly trial snapshot of the named unit (Codex R1-F4 of stage D): settled, at the height, flying on the named source; or, on
# the ground, with no flight and the named source only available ('' for none).
function Test-AirSnapshot($Snapshot, [string] $Unit, [double] $Height, [string] $Active) {
    if ($null -eq $Snapshot -or -not $Unit -or [string] (Get-RawProperty $Snapshot 'unit') -cne $Unit -or (Get-RawProperty $Snapshot 'ok') -ne $true) { return $false }
    $carrier = Get-RawProperty $Snapshot 'carrier'
    if (-not ($carrier -is [double] -or $carrier -is [decimal] -or $carrier -is [int] -or $carrier -is [long]) -or [Math]::Abs([double] $carrier - $Height) -gt 0.01) { return $false }
    if ($Height -eq 0) { return $null -eq (Get-RawProperty $Snapshot 'owned') -and $null -eq (Get-RawProperty $Snapshot 'source') -and [string] (Get-RawProperty $Snapshot 'active') -ceq $Active }
    return [string] (Get-RawProperty $Snapshot 'active') -ceq $Active -and ([string] (Get-RawProperty $Snapshot 'source')).StartsWith("$Active#", [StringComparison]::Ordinal)
}

# A Fly trial's effect line: the stack's own spell, active and unsuppressed, from a caster who is not the recipient (the
# named Wizard where the trial records it) at caster level 5, as a dispellable spell, with its remaining seconds strictly
# inside the bounds (below a fresh 5-minute duration). $null when it holds, else the reason.
function Get-AirEffectProblem([string] $Line, [string] $Owner, [string] $Buff, [string] $Caster, [string] $Recipient, [double] $Least, [double] $Most) {
    $e = Get-SpellEffect $Line
    if (-not $e) { return 'no effect' }
    if ($e.owner -cne $Owner -or $e.buff -cne $Buff) { return "not $Owner's $Buff" }
    if (-not $e.caster -or $e.caster -ceq $Recipient -or ($Caster -and $e.caster -cne $Caster)) { return 'not from the Wizard' }
    if ($e.level -cne '5' -or $e.active -cne 'True' -or $e.suppressed -cne 'False' -or $e.fromSpell -cne 'True' -or $e.dispellable -cne 'True' -or $e.instance -cnotmatch '\A-?[0-9]+\z') { return 'not the active CL 5 spell' }
    if (-not ($e.seconds -gt $Least -and $e.seconds -lt $Most)) { return "$($e.seconds) s left, outside ($Least, $Most)" }
    return $null
}

# The command's "Fly: m:ss left" against the effect read just before it: the same clock, at most 3 s later.
function Test-AirCommandClock([string] $Command, [string] $Line) {
    $e = Get-SpellEffect $Line
    if (-not $e -or $Command -cnotmatch 'Fly: ([0-9]+):([0-5][0-9]) left') { return $false }
    $shown = [int] $Matches[1] * 60 + [int] $Matches[2]
    return $shown -le $e.seconds -and $shown -ge $e.seconds - 3
}

# The Fly trials' substantive records (Codex R1-F4 of stage D), on top of their check labels: the proven cast and the live
# effect bound to the stack, its caster and its recipient; the trial's actors (the main character, the Wings companion, the
# Wizard) in each snapshot; the passage and the descent; the companion's independent outcome; the refusal-time probe; the
# slot counts; the producer; the archive.
function Get-AirTrialProblems([string] $Scenario, $Result, [bool] $Cotw, [string] $Owner) {
    $p = @()
    $t = Get-OptionalValue $Result @('trial')
    if ($null -eq $t) { return @('air trial: the trial record is missing') }
    $buff = if ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
    $wings = 'BuffWingsDraconicRed'
    $mc = [string] (Get-OptionalValue $t @('first', 'unit')); $co = [string] (Get-OptionalValue $t @('companion', 'unit')); $wz = [string] (Get-OptionalValue $t @('third', 'unit'))
    if (-not $mc -or -not $co -or $mc -ceq $co) { $p += 'air trial: the main character and the companion are not two recorded units' }
    $writer = [string] (Get-RawProperty $t 'writer')
    $producer = @{ 's13-air-read' = 's13-air-write'; 's13-air-practice' = 's13-air-write'; 's13-air-absent-write' = 's13-air-write'; 's13-air-return-read' = 's13-air-absent-write' }[$Scenario]
    if ($producer) { if ($writer -cnotmatch ('\A[0-9]{8}T[0-9]{6}Z-' + [regex]::Escape($producer) + '\z')) { $p += "air trial: the input was not produced by $producer" } }
    elseif (-not (Test-SpellField $t 'writer') -or $writer) { $p += 'air trial: a writer took an input from another run' }
    if ([string] (Get-RawProperty $t 'inputSha256') -cnotmatch '\A[0-9a-f]{64}\z' -or [string] (Get-RawProperty $t 'harness') -cnotmatch '\A[0-9a-f]{64}\z') { $p += 'air trial: the input or harness hash is missing' }
    $writes = if ($Scenario -cin @('s13-air-write', 's13-air-retry-write', 's13-air-absent-write')) { 1 } else { 0 }
    foreach ($n in 'requests', 'prepared', 'denied') {
        $v = Get-RawProperty $t $n
        if (-not ($v -is [int] -or $v -is [long]) -or $v -ne $(if ($n -ceq 'denied') { 0 } else { $writes })) { $p += "air trial: $n is not $(if ($n -ceq 'denied') { 0 } else { $writes })" }
    }
    if ($Scenario -cin @('s13-air-absent-write', 's13-air-return-read') -and -not $Cotw) { $p += 'air trial: the removal and the return run with Call of the Wild' }
    if ($writes -eq 1) {
        $archive = Get-RawProperty $t 'archive'
        $file = @{ 's13-air-write' = 'Manual_2_FLIGHT_S13_AIR.zks'; 's13-air-retry-write' = 'Manual_2_FLIGHT_S13_RETRY.zks'; 's13-air-absent-write' = 'Manual_2_FLIGHT_S13_AIR_RETURN.zks' }[$Scenario]
        if ([string] (Get-RawProperty $archive 'file') -cne $file -or [string] (Get-RawProperty $archive 'sha256') -cnotmatch '\A[0-9a-f]{64}\z' -or
            -not (Test-SpellField $archive 'problem') -or $null -ne (Get-RawProperty $archive 'problem') -or (Get-RawProperty $t 'settled') -ne $true) { $p += "air trial: the settled archive $file was not measured" }
    }
    if ($Scenario -cin @('s13-air-write', 's13-air-retry-write')) {
        $cast = Get-OptionalValue $t @('flyCast', 'cast')
        $effects = Get-SpellArray $cast 'effects'
        $line = if ($null -ne $effects -and $effects.Count -eq 1) { [string] $effects[0] } else { '' }
        if ([string] (Get-RawProperty $cast 'result') -cne 'Success' -or -not $line -or (Get-RawProperty $cast 'slotsLeft') -ne 0 -or (Get-OptionalValue $t @('flyCast', 'wizardSlotsLeft')) -ne 0) {
            $p += 'air writer: the Wizard''s cast (a success, one effect, its prepared slot spent) was not measured'
        }
        $why = Get-AirEffectProblem $line $Owner $buff $wz $mc 295 300.001
        if ($why) { $p += "air writer: the cast effect on the main character is wrong ($why)" }
        if (-not ([string] (Get-RawProperty $t 'takeoff')).Contains('|TakeOff|') -or -not (Test-SpellField $t 'climb') -or $null -ne (Get-RawProperty $t 'climb')) { $p += 'air writer: the sourced takeoff and the climb were not accepted' }
        if (-not (Test-AirSnapshot (Get-RawProperty $t 'first') $mc 0 '')) { $p += 'air writer: the main character did not start on the ground' }
    }
    switch ($Scenario) {
        's13-air-write' {
            if (-not $wz -or $wz -ceq $mc -or $wz -ceq $co) { $p += 'air writer: the Wizard is not a third recorded unit' }
            if (-not (Test-SpellField $t 'secondTakeoff') -or $null -ne (Get-RawProperty $t 'secondTakeoff')) { $p += 'air writer: the companion''s Wings takeoff was not accepted' }
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'before') $mc 2.5 $buff) -or -not (Test-AirSnapshot (Get-RawProperty $t 'after') $mc 2.5 $buff)) { $p += 'air writer: the main character was not saved at 2.5 m on the spell' }
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'other') $co 1.5 $wings) -or -not (Test-AirSnapshot (Get-RawProperty $t 'afterOther') $co 1.5 $wings)) { $p += 'air writer: the companion was not saved at 1.5 m on its Wings' }
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'third') $wz 0 '') -or -not (Test-AirSnapshot (Get-RawProperty $t 'afterThird') $wz 0 '')) { $p += 'air writer: the Wizard was not saved on the ground' }
        }
        's13-air-retry-write' {
            $probe = Get-RawProperty $t 'descentProbe'
            $d = Get-RawProperty $probe 'descent'
            $height = Get-RawProperty $probe 'heightAtRequest'
            $samples = Get-SpellArray $d 'samples'
            if ((Get-RawProperty $probe 'shortened') -ne $true -or -not ($height -is [double] -or $height -is [decimal] -or $height -is [int] -or $height -is [long]) -or [double] $height -le 0 -or
                -not ([string] (Get-RawProperty $probe 'message')).Contains('land before saving') -or (Get-RawProperty $probe 'stillDescending') -ne $true) {
                $p += 'air retry: the refused save during the descent (in the air, still descending, its message) was not measured'
            }
            if ((Get-RawProperty $d 'grounded') -ne $true -or (Get-RawProperty $d 'monotonic') -ne $true -or -not ([string] (Get-RawProperty $d 'last')).Contains('|Expired|') -or
                -not ([string] (Get-RawProperty $d 'last')).Contains('|landed|') -or -not ([string] (Get-RawProperty $d 'bound')).StartsWith("$buff#", [StringComparison]::Ordinal) -or $null -eq $samples -or $samples.Count -lt 2) {
                $p += 'air retry: the probe''s descent on the spell to the ground was not measured'
            }
            if (-not (Test-AirSourceToken ([string] (Get-RawProperty $d 'bound')) $buff)) { $p += 'air retry: the probe descent''s source token is not a name#counter token of the spell' }
            $p += @(Get-AirTraceProblems $d (Get-RawProperty $d 'serialAtStart') 'air retry')
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'before') $mc 0 '') -or -not (Test-AirSnapshot (Get-RawProperty $t 'after') $mc 0 '')) { $p += 'air retry: the save after the landing was not on the ground' }
        }
        's13-air-absent-write' {
            $after = Get-SpellArray $t 'effectAfterLoad'
            if ($null -eq $after -or $after.Count -ne 0) { $p += 'air removal: the effect read with Flight removed was not measured empty' }
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'first') $mc 0 '') -or -not (Test-AirSnapshot (Get-RawProperty $t 'companion') $co 0 '') -or
                -not (Test-AirSnapshot (Get-RawProperty $t 'before') $mc 0 '') -or -not (Test-AirSnapshot (Get-RawProperty $t 'after') $mc 0 '')) { $p += 'air removal: the party was not loaded and saved on the ground' }
            if ([string] (Get-OptionalValue $t @('walk', 'unit')) -cne $mc -or (Get-OptionalValue $t @('walk', 'ok')) -ne $true) { $p += 'air removal: the main character''s walk was not measured' }
        }
        's13-air-return-read' {
            $after = Get-SpellArray $t 'effectAfterLoad'
            $line = if ($null -ne $after -and $after.Count -eq 1) { [string] $after[0] } else { '' }
            $why = Get-AirEffectProblem $line $Owner $buff '' $mc 240 299.5
            if ($why) { $p += "air return: the spell after the return is wrong ($why)" }
            $shown = [string] (Get-RawProperty $t 'shown')
            if (-not $shown.Contains('|Fly|') -or -not $shown.Contains('take off') -or -not $shown.EndsWith('|False') -or -not (Test-AirCommandClock $shown $line)) { $p += 'air return: the grounded Fly command on the same clock was not shown' }
            if (-not ([string] (Get-RawProperty $t 'takeoff')).Contains('|TakeOff|') -or -not ([string] (Get-RawProperty $t 'land')).Contains('|Land|')) { $p += 'air return: the command''s takeoff and landing were not measured' }
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'first') $mc 0 $buff) -or -not (Test-AirSnapshot (Get-RawProperty $t 'companion') $co 0 $wings)) { $p += 'air return: the party was not loaded on the ground, the spell and the Wings still on' }
            if ([string] (Get-OptionalValue $t @('walk', 'unit')) -cne $mc -or (Get-OptionalValue $t @('walk', 'ok')) -ne $true) { $p += 'air return: the main character''s walk was not measured' }
        }
        { $_ -cin @('s13-air-read', 's13-air-practice') } {
            if (-not $wz -or $wz -ceq $mc -or $wz -ceq $co) { $p += 'air reader: the Wizard is not a third recorded unit' }
            $field = if ($Scenario -ceq 's13-air-read') { 'effectAfterLoad' } else { 'effect' }
            $after = Get-SpellArray $t $field
            $line = if ($null -ne $after -and $after.Count -eq 1) { [string] $after[0] } else { '' }
            $why = Get-AirEffectProblem $line $Owner $buff $wz $mc 270 299.5
            if ($why) { $p += "air reader: the resumed spell is wrong ($why)" }
            $lit = [string] (Get-RawProperty $t 'lit')
            if (-not $lit.Contains('|Fly|Click to land from 2.5 m') -or -not $lit.EndsWith('|True') -or -not (Test-AirCommandClock $lit $line)) { $p += 'air reader: the lit command on the same clock was not shown' }
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'first') $mc 2.5 $buff)) { $p += 'air reader: the main character was not resumed at 2.5 m on the spell' }
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'companion') $co 1.5 $wings)) { $p += 'air reader: the companion was not resumed at 1.5 m on its Wings' }
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'third') $wz 0 '')) { $p += 'air reader: the Wizard was not loaded on the ground' }
        }
        's13-air-practice' {
            $practice = Get-RawProperty $t 'practice'
            $pairs = Get-RawProperty $practice 'bothLabels'; $frames = Get-RawProperty $practice 'frames'
            if (-not ($pairs -is [int] -or $pairs -is [long]) -or $pairs -le 0 -or -not ($frames -is [int] -or $frames -is [long]) -or $frames -lt $pairs -or
                (Get-RawProperty $practice 'hardwareAssessed') -ne $false -or -not ((Get-RawProperty $practice 'hardwareAssessed') -is [bool]) -or
                [string] (Get-OptionalValue $practice @('beforeCleanup', 'unit')) -cne $mc -or $null -eq (Get-SpellArray $practice 'effectAtEnd')) {
                $p += 'air practice: the window (both labels drawn, hardware not assessed, the state before cleanup) was not measured'
            }
        }
        's13-air-read' {
            $first = Get-RawProperty $t 'first'
            $serial = Get-RawProperty $first 'serial'
            if (-not (Test-SpellField $t 'heightChange') -or $null -ne (Get-RawProperty $t 'heightChange') -or -not (Test-AirSnapshot (Get-RawProperty $t 'beforeTravel') $mc 0.5 $buff) -or
                $null -eq $serial -or (Get-OptionalValue $t @('beforeTravel', 'serial')) -ne $serial) { $p += 'air reader: the height change to 0.5 m on the same flight was not measured' }
            $passage = Get-RawProperty $t 'passage'
            $under = Get-SpellArray $passage 'under'; $samples = Get-SpellArray $passage 'samples'; $near = Get-RawProperty $passage 'nearLight'
            if ($null -eq $passage -or (Get-RawProperty $passage 'continuous') -ne $true -or $null -eq $under -or $under.Count -ne 3 -or $null -eq $samples -or $samples.Count -lt 10 -or
                -not ($near -is [int] -or $near -is [long]) -or $near -le 0) { $p += 'air reader: the passage under the chandelier was not measured' }
            if ([string] (Get-OptionalValue $t @('airMove', 'unit')) -cne $mc -or (Get-OptionalValue $t @('airMove', 'ok')) -ne $true -or -not (Test-SpellField $t 'climb') -or $null -ne (Get-RawProperty $t 'climb')) {
                $p += 'air reader: the resumed move and the climb were not measured'
            }
            $d = Get-RawProperty $t 'descent'
            $instance = if ($line) { ($line -split '\|')[9] } else { '' }
            $descentSamples = Get-SpellArray $d 'samples'
            if ($null -eq $d -or (Get-RawProperty $d 'grounded') -ne $true -or (Get-RawProperty $d 'monotonic') -ne $true -or (Get-RawProperty $d 'orderRefused') -ne $true -or
                -not ([string] (Get-RawProperty $d 'last')).Contains('|Expired|') -or -not ([string] (Get-RawProperty $d 'last')).Contains('|landed|') -or
                -not (Test-AirSourceToken ([string] (Get-RawProperty $d 'bound')) $buff) -or [string] (Get-RawProperty $d 'bound') -cne [string] (Get-RawProperty $first 'source') -or
                (Get-RawProperty $d 'serialAtStart') -ne $serial -or [string] (Get-RawProperty $d 'boundEffect') -cne "$buff#$instance" -or
                -not ([string] (Get-RawProperty $d 'commandDuringDescent')).Contains('drifting down') -or $null -eq $descentSamples -or $descentSamples.Count -lt 2) {
                $p += 'air reader: the descent of the resumed flight on the loaded effect was not measured'
            }
            # Round 4 (Codex R1-F4 of stage D): the source token and the flight serial are separate identities, each compared
            # only with its own kind, and the trace itself is read.
            if (-not (Test-AirSourceToken ([string] (Get-RawProperty $first 'source')) $buff) -or [string] (Get-OptionalValue $t @('beforeTravel', 'source')) -cne [string] (Get-RawProperty $first 'source')) {
                $p += 'air reader: the resumed flight''s source token (name#counter) was not kept through the height change'
            }
            $p += @(Get-AirTraceProblems $d $serial 'air reader')
            if (-not (Test-AirSnapshot (Get-RawProperty $t 'companionAfterDescent') $co 1.5 $wings)) { $p += 'air reader: the companion did not stay up on its Wings through the descent' }
            if ((Get-OptionalValue $t @('otherLanding', 'accepted')) -ne $true -or -not (Test-AirSnapshot (Get-RawProperty $t 'otherLanded') $co 0 $wings)) { $p += 'air reader: the companion''s own landing was not measured' }
            if (-not (Test-SpellField $t 'unlit') -or $null -ne (Get-RawProperty $t 'unlit')) { $p += 'air reader: the command did not go with the spell' }
            if ([string] (Get-OptionalValue $t @('walk', 'unit')) -cne $mc -or (Get-OptionalValue $t @('walk', 'ok')) -ne $true) { $p += 'air reader: the main character''s walk was not measured' }
        }
    }
    $p += @(Get-AirArchiveProblems $Scenario $t)
    $p += @(Get-AirRound4Problems $Scenario $Result $Cotw)
    return $p
}

# Stage D round 3 (Codex R1-F3): what the archive itself holds, read by the harness from the archive's own party.json and
# player.json, against verified ground and the live facts. Required for a record of this round (the harness marks it with
# stateRule 'archive-v1'); records of earlier rounds carry neither the marker nor these fields (their fixtures predate the
# archive reading) and are judged by the checks above.
function Get-AirArchiveProblems([string] $Scenario, $t) {
    $p = @()
    # Round 4 (Codex R1-F4 of stage D): the archive rule is required on every air trial; a missing or altered marker fails.
    if ([string] (Get-RawProperty $t 'stateRule') -cne 'archive-v1') { return @('air archive: the archive rule marker (stateRule archive-v1) is missing or altered') }
    if ($Scenario -ceq 's13-air-absent-write') { return @(Get-AirAbsentArchiveProblems $t) }
    $reader = $Scenario -cin @('s13-air-read', 's13-air-return-read', 's13-air-practice')
    if (-not $reader -and $Scenario -cnotin @('s13-air-write', 's13-air-retry-write')) { return $p }
    $key = if ($reader) { 'inputState' } else { 'savedState' }
    $s = Get-RawProperty $t $key
    if ($null -eq $s -or [string] (Get-RawProperty $s 'rule') -cne 'archive-v1' -or $null -ne (Get-RawProperty $s 'error')) { return @("air archive: the archive's own record ($key) is missing or unreadable") }
    function Num($v) { if ($v -is [double] -or $v -is [decimal] -or $v -is [int] -or $v -is [long] -or $v -is [single]) { return [double] $v } return $null }
    function Clock($v) { $x = [TimeSpan]::Zero; if ([TimeSpan]::TryParse([string] $v, [ref] $x)) { return $x } return $null }
    # Both flyers saved on verified ground (the grounded projection): carrier 0, the position over the live point on its
    # support, the previous position the same point.
    # Assigned in each branch: an if expression would unwrap the single pair of the retry writer.
    if ($reader) { $refs = @(@((Get-RawProperty $t 'first'), 'the main character'), @((Get-RawProperty $t 'companion'), 'the companion')) }
    elseif ($Scenario -ceq 's13-air-write') { $refs = @(@((Get-RawProperty $t 'before'), 'the main character'), @((Get-RawProperty $t 'other'), 'the companion')) }
    else { $refs = @(, @((Get-RawProperty $t 'before'), 'the main character')) }
    $rows = Get-SpellArray $s 'units'
    foreach ($ref in $refs) {
        $snap = $ref[0]; $who = $ref[1]
        $unit = [string] (Get-RawProperty $snap 'unit')
        $row = @(if ($rows) { $rows | Where-Object { [string] (Get-RawProperty $_ 'unit') -ceq $unit } })
        $pos = if ($row.Count -eq 1) { Get-RawProperty $row[0] 'position' } else { $null }; $prev = if ($row.Count -eq 1) { Get-RawProperty $row[0] 'previous' } else { $null }
        $carrier = if ($row.Count -eq 1) { Num (Get-RawProperty $row[0] 'flyHeight') } else { $null }
        $ok = $unit -and $row.Count -eq 1 -and (Get-RawProperty $row[0] 'found') -eq $true -and $null -ne $carrier -and [Math]::Abs($carrier) -le 0.001
        foreach ($axis in 'x', 'y', 'z') {
            $a = Num (Get-RawProperty $pos $axis); $b = Num (Get-RawProperty $prev $axis)
            $want = if ($axis -ceq 'y') { Num (Get-RawProperty $snap 'support') } else { Num (Get-RawProperty $snap $axis) }
            if ($null -eq $a -or $null -eq $b -or $null -eq $want -or [Math]::Abs($a - $want) -gt 0.05 -or [Math]::Abs($a - $b) -gt 0.001) { $ok = $false }
        }
        if (-not $ok) { $p += "air archive: $who is not saved on verified ground (carrier 0, the live point on its support, the previous position the same)" }
    }
    # The Fly effect as saved: its own cast's caster, level and end time, against the live effect at the save (writer) or
    # right after the load (reader); the remaining time follows from the saved end and the clock.
    $saved = Get-SpellArray $s 'effects'
    $live = if ($reader) { Get-RawProperty $t 'loadedAt' } else { Get-RawProperty $t 'liveAtSave' }
    $liveEffects = Get-SpellArray $live 'effects'
    $gameTime = Clock (Get-RawProperty $s 'gameTime'); $liveTime = Clock (Get-RawProperty $live 'gameTime')
    if ($Scenario -ceq 's13-air-retry-write') {
        if ($null -eq $saved -or $saved.Count -ne 0) { $p += 'air archive: the save after the landing still holds the ended spell' }
    }
    elseif ($null -eq $saved -or $saved.Count -ne 1 -or $null -eq $liveEffects -or $liveEffects.Count -ne 1 -or $null -eq $gameTime -or $null -eq $liveTime) {
        $p += 'air archive: the saved and live Fly effects (one each) and their clocks were not read'
    }
    else {
        $e = $saved[0]; $l = $liveEffects[0]
        $end = Clock (Get-RawProperty $e 'endTime'); $liveEnd = Clock (Get-RawProperty $l 'endTime')
        $level = Num (Get-RawProperty $e 'casterLevel'); $liveLevel = Num (Get-RawProperty $l 'casterLevel')
        $caster = [string] (Get-RawProperty $e 'caster')
        if (-not $caster -or $caster -cne [string] (Get-RawProperty $l 'caster') -or $caster -ceq [string] (Get-OptionalValue $t @('first', 'unit'))) { $p += 'air archive: the saved cast''s caster is not the live effect''s (and not its recipient)' }
        $wizard = [string] (Get-OptionalValue $t @('third', 'unit'))
        if ($wizard -and $caster -cne $wizard) { $p += 'air archive: the saved cast''s caster is not the recorded Wizard' }
        if ($null -eq $level -or $level -le 0 -or $level -ne $liveLevel) { $p += 'air archive: the saved cast''s caster level is not the live effect''s' }
        if ((Get-RawProperty $e 'active') -ne $true -or (Get-RawProperty $e 'suppressed') -ne $false) { $p += 'air archive: the saved effect is not active and unsuppressed' }
        if ($null -eq $end -or $null -eq $liveEnd -or [Math]::Abs(($end - $liveEnd).TotalSeconds) -gt 0.001) { $p += 'air archive: the saved end time is not the live effect''s' }
        else {
            $remaining = ($end - $gameTime).TotalSeconds
            if ($remaining -le 0 -or $remaining -gt 300.001) { $p += "air archive: the saved effect's remaining time ($remaining s) is not that of a fresh cast" }
            $left = Num (Get-RawProperty $l 'secondsLeft')
            if ($null -eq $left -or [Math]::Abs(($end - $liveTime).TotalSeconds - $left) -gt 0.05) { $p += 'air archive: the live remaining time does not follow from the saved end and the clock' }
            if ($reader -and ($liveTime - $gameTime).TotalSeconds -lt -0.001) { $p += 'air archive: the loaded clock is behind the save''s' }
            if (-not $reader -and [Math]::Abs(($gameTime - $liveTime).TotalSeconds) -gt 1) { $p += 'air archive: the save''s clock is not the clock at the request' }
        }
    }
    # The caster's Fly spellbook: known, its slots and those still available, the same in the archive and live.
    $book = Get-RawProperty $s 'spellbook'; $liveBook = Get-RawProperty $live 'spellbook'
    if ($Scenario -cne 's13-air-retry-write') {
        $same = $null -ne $book -and $null -ne $liveBook -and [string] (Get-RawProperty $book 'owner') -ceq [string] (Get-RawProperty $liveBook 'owner')
        foreach ($n in 'known', 'slots', 'available') { if ($same -and (Num (Get-RawProperty $book $n)) -ne (Num (Get-RawProperty $liveBook $n))) { $same = $false } }
        if (-not $same -or (Num (Get-RawProperty $book 'known')) -lt 1 -or ($saved -and $saved.Count -eq 1 -and [string] (Get-RawProperty $book 'owner') -cne [string] (Get-RawProperty $saved[0] 'caster'))) {
            $p += 'air archive: the caster''s Fly spellbook (known, slots, available) is not the same in the archive and live'
        }
    }
    return $p
}

# The save trials' teardown (Codex R1-F5 of stage D): every party member read, released where the product owned its
# flight, and verified grounded within the bounded wait, each as its own step; the trial's own actors among them; the
# pause the harness changed restored and read back; the product's records empty. Otherwise cleanup is not established.
function Get-TrialTeardownProblems($Result) {
    $td = Get-OptionalValue $Result @('teardown')
    $members = Get-SpellArray $td 'participants'
    if ($null -eq $members -or $members.Count -eq 0) { return @('teardown: no party member was verified') }
    $p = @()
    foreach ($step in 'readParty', 'restorePause', 'verifyPause', 'verifyFlyer', 'verifyProduct') {
        if ([string] (Get-RawProperty $td $step) -cne 'done') { $p += "teardown: $step was not done ($(Get-RawProperty $td $step))" }
    }
    $waited = Get-RawProperty $td 'waitedSeconds'
    if (-not ($waited -is [double] -or $waited -is [decimal] -or $waited -is [int] -or $waited -is [long]) -or $waited -lt 0 -or $waited -gt 5) { $p += 'teardown: the bounded grounding wait was not recorded' }
    $units = @()
    foreach ($m in $members) {
        $unit = [string] (Get-RawProperty $m 'unit')
        $units += $unit
        if (-not $unit -or [string] (Get-RawProperty $m 'read') -cne 'done' -or (Get-RawProperty $m 'error')) { $p += "teardown: the party member '$unit' was not read" }
        if ($null -ne (Get-RawProperty $m 'ownedBefore') -and [string] (Get-RawProperty $m 'release') -cne 'done') { $p += "teardown: the flight of '$unit' was not released" }
        if ((Get-RawProperty $m 'grounded') -ne $true) { $p += "teardown: '$unit' was not verified on the ground" }
    }
    $distinct = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($unit in $units) { [void] $distinct.Add($unit) }
    if ($distinct.Count -ne $units.Count) { $p += 'teardown: a party member was verified twice' }
    foreach ($actor in 'first', 'companion', 'third') {
        $unit = [string] (Get-OptionalValue $Result @('trial', $actor, 'unit'))
        if ($unit -and $units -cnotcontains $unit) { $p += "teardown: the trial's $actor was not verified" }
    }
    return $p
}

# ---- Stage D round 4 (Codex D round 3: R1-F3, R1-F4, R1-F5, R2-F1): verdict rules ------------------------------------
# Both the transfer and the terminal verdict require the measured round-4 fields.
# A recorded source token: the source blueprint's name, '#', a positive whole number (the product's own token counter, which
# is independent of the flight serial and compared only with other tokens).
function Test-AirSourceToken([string] $Token, [string] $Buff) { return $Token -cmatch ('\A' + [regex]::Escape($Buff) + '#[1-9][0-9]*\z') }

# The round marker of a record part: $null when absent, else its value (an altered marker is any value other than 4).
function Get-DRoundMarker($Part) {
    if ($null -eq $Part -or $null -eq $Part.PSObject.Properties['dRound']) { return $null }
    return Get-RawProperty $Part 'dRound'
}

# Whether the round-4 rules apply to a record part, with the problem when its marker is altered or required and missing.
function Get-DRoundState($Part, [string] $What) {
    $m = Get-DRoundMarker $Part
    if ($null -eq $m) { return @{ apply = $false; problem = "$What`: the round-4 record marker (dRound 4) is missing" } }
    if (-not ($m -is [int] -or $m -is [long]) -or $m -ne 4) { return @{ apply = $false; problem = "$What`: the round marker is altered ('$m', not 4)" } }
    return @{ apply = $true; problem = $null }
}

# A descent trace as the harness records it, each sample [frame, delta, clock, x, z, carrier, owned, aboveSupport, serial,
# removed, paused]: consecutive frames; the flight's own serial on every owned sample and the -1 sentinel (owned -1) on every
# unowned one (the removal flag only on the release sample); never owned again after the release; at least one owned sample after the removal; the carrier never rising
# after the removal; the preceding-delta rate (3.048 m/s, each step within 2 mm) in the harness's own derivation; the
# carrier at most 5 cm at the release.
function Get-AirTraceProblems($Descent, $Serial, [string] $What) {
    $samples = Get-SpellArray $Descent 'samples'
    if ($null -eq $samples -or $samples.Count -lt 3) { return @("$What`: the descent trace is empty or too short") }
    if (-not ($Serial -is [int] -or $Serial -is [long]) -or $Serial -lt 0) { return @("$What`: the descent's flight serial was not recorded") }
    $p = @()
    $prev = $null; $released = $false; $ownedAfterRemoval = 0; $lastCarrier = $null; $lastOwnedCarrier = $null
    foreach ($s in $samples) {
        if (-not ($s -is [System.Collections.IList]) -or $s.Count -lt 11) { $p += "$What`: a trace entry is not a full sample"; break }
        $frame = $s[0]; $owned = $s[6]; $sampleSerial = $s[8]; $removed = $s[9]; $carrier = $s[5]
        if (-not ($frame -is [int] -or $frame -is [long]) -or -not ($carrier -is [double] -or $carrier -is [decimal] -or $carrier -is [int] -or $carrier -is [long]) -or
            -not ($sampleSerial -is [int] -or $sampleSerial -is [long]) -or -not ($removed -is [bool])) { $p += "$What`: a trace entry has a missing or malformed field"; break }
        if ($null -ne $prev -and $frame -ne $prev + 1) { $p += "$What`: the trace skips frames ($prev to $frame)"; break }
        $prev = $frame
        $isOwned = $null -ne $owned -and [double] $owned -ge 0
        if ($isOwned) {
            if ($released) { $p += "$What`: the flight is owned again after its release"; break }
            if ($sampleSerial -ne $Serial) { $p += "$What`: an owned sample carries another flight's serial ($sampleSerial, not $Serial)"; break }
            if ($removed) {
                $ownedAfterRemoval++
                if ($null -ne $lastCarrier -and [double] $carrier -gt [double] $lastCarrier + 0.0005) { $p += "$What`: the carrier rose during the descent"; break }
                $lastCarrier = $carrier
            }
            $lastOwnedCarrier = $carrier
        }
        else {
            # The release sample (the first unowned one after the flight) still carries the removal flag; no later one does.
            $releaseSample = $null -ne $lastOwnedCarrier -and -not $released
            if ($sampleSerial -ne -1 -or [double] $owned -ne -1 -or ($removed -and -not $releaseSample)) { $p += "$What`: an unowned sample is not the -1 sentinel"; break }
            if ($null -ne $lastOwnedCarrier) { $released = $true }
        }
    }
    if ($p.Count -gt 0) { return $p }
    if ($ownedAfterRemoval -lt 1) { $p += "$What`: no owned sample follows the removal" }
    if (-not $released) { $p += "$What`: the trace does not reach the release" }
    $derived = Get-RawProperty $Descent 'derived'
    $step = Get-RawProperty $derived 'maxStepError'
    if ([string] (Get-RawProperty $derived 'intervalRule') -cne 'preceding' -or -not (Test-Near (Get-RawProperty $derived 'rate') 3.048 0.002) -or
        -not ($step -is [double] -or $step -is [decimal]) -or [double] $step -gt 0.002 -or (Get-RawProperty $derived 'serialKept') -ne $true -or
        -not (Test-Near (Get-RawProperty $derived 'carrierAtRelease') 0.0 0.05)) { $p += "$What`: the descent's preceding-delta rate (3.048 m/s, each step within 2 mm, the serial kept, carrier 0 at release) was not derived" }
    return $p
}

# Round 4 (R1-F3): the unrelated state the save must leave untouched, recorded by the harness per role ('recipient',
# 'companion', 'wizard'): { party: [roles], spells: { role: ['book|level|ability', 'book|level|ability|available|spent',
# 'book|level|uses N'] }, toolbar: { role: ['index|type|identity|ok|bad'] }, flightActions: { role: { actions:
# ['index|type|identity'], count } } }. A writer records it just before its save request ('unrelatedAtSave'), a cold reader
# right after loading that archive ('unrelatedAtLoad'); the removal records both. Within a record: present, the trial's
# roles in the party, each role's flight actions counted and never held twice. Across the transfer, the reader's load
# against its writer's save (Assert-UnrelatedTransfer in FlightSaveTrials.ps1).
function Get-UnrelatedShapeProblems($u, [string] $Key, $t) {
    if ($null -eq $u) { return @("air unrelated state: $Key (the unrelated spells, shortcuts and flight actions per role) is missing") }
    $p = @()
    $party = @(Get-SpellItems $u 'party' | ForEach-Object { [string] $_ })
    if (($party | Sort-Object) -join ',' -cne 'companion,recipient,wizard') { $p += "air party at $Key is incomplete" }
    $ids = Get-RawProperty $u 'ids'
    foreach ($actor in @(@('recipient','first'), @('companion','companion'), @('wizard','third'))) {
        $id = [string] (Get-RawProperty $ids $actor[0])
        if (-not $id -or $id -cne [string] (Get-OptionalValue $t @($actor[1], 'unit'))) { $p += "air party at $Key has the wrong $($actor[0])" }
    }
    # A separate level-one selection with one real cast and one copy still on the bar.
    $known = @(Get-SpellItems (Get-RawProperty $u 'spells') 'wizard')
    $bar = @(Get-SpellItems (Get-RawProperty $u 'toolbar') 'wizard')
    $spent = @($known -cmatch '^WizardSpellbook\|1\|[a-f0-9]{32}\|spent$')
    if ($spent.Count -ne 1 -or $spent[0] -cne 'WizardSpellbook|1|9e1ad5d6f87d19e4d8883d63a6e35568|spent') { $p += "air party at $Key lacks the spent unrelated slot" }
    else {
        $spell = ($spent[0] -split '\|')[2]
        if ($known -cnotcontains "WizardSpellbook|1|$spell" -or $known -cnotcontains "WizardSpellbook|1|$spell|available" -or
            @($bar -cmatch ("\|MechanicActionBarSlotMemorizedSpell\|" + $spell + '\|ok\|bound\|uses 1$')).Count -ne 1) {
            $p += "air party at $Key lacks the known, prepared or usable unrelated spell"
        }
    }
    foreach ($pair in @(@('first', 'recipient'), @('companion', 'companion'), @('third', 'wizard'))) {
        if (($pair[0] -ceq 'first' -or $null -ne (Get-RawProperty $t $pair[0])) -and $party -cnotcontains $pair[1]) { $p += "air unrelated state: $Key does not hold the $($pair[1])" }
    }
    foreach ($field in 'spells', 'toolbar', 'flightActions') {
        $o = Get-RawProperty $u $field
        foreach ($role in $party) { if ($null -eq $o -or $null -eq $o.PSObject.Properties[$role]) { $p += "air unrelated state: $Key has no $field for '$role'"; break } }
    }
    $fa = Get-RawProperty $u 'flightActions'
    foreach ($role in $party) {
        $entry = Get-RawProperty $fa $role
        $actions = @(Get-SpellItems $entry 'actions' | ForEach-Object { [string] $_ })
        $count = Get-RawProperty $entry 'count'
        $kinds = @($actions | ForEach-Object { ($_ -split '\|', 2)[1] })
        if (-not ($count -is [int] -or $count -is [long]) -or $count -ne $actions.Count -or @($kinds | Sort-Object -Unique).Count -ne $kinds.Count) {
            $p += "air unrelated state: '$role' holds a flight action twice or its count is wrong in $Key"
        }
    }
    return $p
}

function Get-AirUnrelatedProblems([string] $Scenario, $t) {
    $p = @()
    if ($Scenario -cin @('s13-air-write', 's13-air-retry-write', 's13-air-absent-write')) { $p += @(Get-UnrelatedShapeProblems (Get-RawProperty $t 'unrelatedAtSave') 'unrelatedAtSave' $t) }
    if ($Scenario -cin @('s13-air-read', 's13-air-practice', 's13-air-return-read', 's13-air-absent-write')) { $p += @(Get-UnrelatedShapeProblems (Get-RawProperty $t 'unrelatedAtLoad') 'unrelatedAtLoad' $t) }
    return $p
}

# Round 4 (R1-F4 and R1-F3): the air trials' rules beyond round 3's.
function Get-AirRound4Problems([string] $Scenario, $Result, [bool] $Cotw) {
    $t = Get-OptionalValue $Result @('trial')
    $state = Get-DRoundState $t 'air trial'
    $p = @(if ($state.problem) { $state.problem })
    if (-not $state.apply) { return $p }
    $p += @(Get-AirUnrelatedProblems $Scenario $t)
    if ($Scenario -ceq 's13-air-write' -and ((Get-OptionalValue $t @('flyCast','unrelatedSpell')) -cne '9e1ad5d6f87d19e4d8883d63a6e35568' -or
        (Get-OptionalValue $t @('flyCast','unrelatedCast')) -cne 'Success')) { $p += 'air trial: missing independent Mage Armor cast' }
    $wizard = [string] (Get-OptionalValue $t @('third','unit'))
    if (-not $wizard -or -not (Test-AirSnapshot (Get-RawProperty $t 'third') $wizard 0 '')) { $p += 'air trial: the Wizard is not grounded' }
    if ($Scenario -ceq 's13-air-absent-write') {
        try { Assert-UnrelatedTransfer $Scenario (Get-RawProperty $t 'unrelatedAtLoad') (Get-RawProperty $t 'unrelatedAtSave') }
        catch { $p += 'air trial: unrelated state changed during removal' }
    }
    foreach ($key in 'inputState', 'savedState') {
        $state = Get-RawProperty $t $key
        if ($null -eq $state -or $Scenario -ceq 's13-air-retry-write') { continue }
        $book = Get-RawProperty $state 'spellbook'
        if ((Get-RawProperty $book 'owner') -cne $wizard -or -not (Test-Near (Get-RawProperty $book 'slots') 1 0) -or
            -not (Test-Near (Get-RawProperty $book 'known') 1 0) -or -not (Test-Near (Get-RawProperty $book 'available') 0 0)) {
            $p += "air trial: $key must hold the Wizard's single spent Fly slot"
        }
    }
    if ($Scenario -ceq 's13-air-retry-write') {
        $probe = Get-RawProperty $t 'descentProbe'
        foreach ($n in 'requests', 'prepared') {
            $v = Get-RawProperty $probe $n
            if (-not ($v -is [int] -or $v -is [long]) -or $v -ne 0) { $p += "air retry: the refused save's $n at the refusal were not recorded as 0" }
        }
    }
    return $p
}

# Round 4 (R1-F5): a teardown member's verified support, as the round-4 harness records it on every member: 'support' (the
# floor's height), 'aboveSupport' and 'viewAboveSupport' (the entity and its view above it, each within 1 cm below to 5 cm
# above) and 'supported' true; a member grounded on the record but unsupported or with a carrier is contradictory; a member
# owned at the release, or whose ownership could not be read, records its guarded release attempt (a failed diagnostic
# read never suppresses it); a 'foreign' member (airborne without a product flight) is left as it is. A run with Flight
# absent has no product owner: no product read, release or foreign flight, every member grounded on its measured support.
# Applies to an air trial carrying round 4's marker (trial.dRound).
# The air trials that run with Flight absent by design (no product, so no ownership and no guarded release).
$script:ProductAbsentScenarios = @('s13-air-absent-write')

function Get-TeardownRound4Problems($Result) {
    $state = Get-DRoundState (Get-OptionalValue $Result @('trial')) 'teardown'
    $p = @(if ($state.problem) { $state.problem })
    if (-not $state.apply) { return $p }
    $td = Get-OptionalValue $Result @('teardown')
    # A run with Flight absent (the product records itself absent) has no product owner; only the removal runs that way.
    $absent = (Get-OptionalValue $Result @('product', 'absent')) -eq $true
    if ($absent -and [string] $Result.scenario -cnotin $script:ProductAbsentScenarios) { $p += "teardown: the product is absent in $($Result.scenario), which needs Flight" }
    foreach ($m in @(Get-SpellItems $td 'participants')) {
        $unit = [string] (Get-RawProperty $m 'unit')
        $ok = $true
        foreach ($n in 'aboveSupport', 'viewAboveSupport') {
            $v = Get-RawProperty $m $n
            if (-not ($v -is [double] -or $v -is [decimal] -or $v -is [int] -or $v -is [long]) -or [double] $v -lt -0.01 -or [double] $v -gt 0.05) { $ok = $false }
        }
        if (-not $ok -or -not ((Get-RawProperty $m 'support') -is [ValueType]) -or (Get-RawProperty $m 'supported') -ne $true) { $p += "teardown: '$unit' was not verified on its support (entity and view within 1 cm below to 5 cm above)" }
        $carrier = Get-RawProperty $m 'carrier'
        if ((Get-RawProperty $m 'grounded') -eq $true -and ((Get-RawProperty $m 'supported') -ne $true -or -not ($carrier -is [ValueType]) -or [Math]::Abs([double] $carrier) -gt 0.001)) { $p += "teardown: '$unit' is recorded grounded but unsupported or with a carrier" }
        $foreign = [string] (Get-RawProperty $m 'foreign')
        $release = [string] (Get-RawProperty $m 'release')
        if ($absent) {
            # With Flight absent there is no product, so no ownership to read and nothing to release: every member grounded on
            # its measured support with no product read, release or foreign write recorded.
            if ($release -or $null -ne $m.PSObject.Properties['released'] -or $null -ne $m.PSObject.Properties['ownedRead'] -or $null -ne $m.PSObject.Properties['ownedAtRelease'] -or
                $null -ne (Get-RawProperty $m 'ownedBefore') -or $null -ne (Get-RawProperty $m 'owned') -or $foreign -or (Get-RawProperty $m 'grounded') -ne $true) {
                $p += "teardown: '$unit' in a run without Flight records a product read, a release or a foreign flight, or is not grounded"
            }
            continue
        }
        if ($foreign -and $release) { $p += "teardown: the foreign flight of '$unit' was not left as it is" }
        $ownedKnown = [string] (Get-RawProperty $m 'ownedRead') -ceq 'done'
        if (-not $foreign -and ((-not $ownedKnown) -or $null -ne (Get-RawProperty $m 'ownedAtRelease')) -and (-not $release -or $release -ceq 'skipped')) {
            $p += "teardown: '$unit' (owned at the release, or its ownership unread) has no guarded release attempt"
        }
    }
    return $p
}

# Round 4 (R2-F1): the controls' cells bound to the setup cast. Each cell the harness records carries 'unit' (the
# recipient) and 'effectInstance' (the setup effect's instance) in a round-4 record.
function Get-FlyControlsRound4Problems($Result, [string[]] $Prefixes) {
    $setup = Get-SpellCheckData $Result 'fly controls setup:'
    $state = Get-DRoundState $setup 'fly controls'
    $p = @(if ($state.problem) { $state.problem })
    if (-not $state.apply) { return $p }
    $effects = @(Get-SpellItems $setup 'effects' | ForEach-Object { [string] $_ })
    $e = if ($effects.Count -eq 1) { Get-SpellEffect $effects[0] } else { $null }
    $recipient = [string] (Get-RawProperty $setup 'recipient')
    foreach ($prefix in $Prefixes) {
        $c = Get-SpellCheckData $Result $prefix
        if ($c -is [Array]) { $cells = @($c) } else { $cells = @(, $c) }
        foreach ($cell in $cells) {
            if (-not $e -or [string] (Get-RawProperty $cell 'unit') -cne $recipient -or [string] (Get-RawProperty $cell 'effectInstance') -cne $e.instance) {
                $p += "fly controls: $prefix is not bound to the recipient and the setup's effect instance"; break
            }
        }
    }
    return $p
}

# Round 4 (R1-F4): the absent writer, read on both sides. Its input is the airborne writer's archive (with Flight removed,
# Call of the Wild keeps its spell): both flyers grounded at their recorded start, one Fly effect from its caster, the
# spellbook; the live state just after the load agrees. Its own save: the main character where its walk ended, the
# companion where it stood, the same effect (same caster, level and end time), the same spellbook; the live state at the
# save agrees, and the clocks run forward. A missing, unreadable or contradictory side fails.
function Get-AirAbsentArchiveProblems($t) {
    $p = @()
    function Num($v) { if ($v -is [double] -or $v -is [decimal] -or $v -is [int] -or $v -is [long] -or $v -is [single]) { return [double] $v } return $null }
    function Clock($v) { $x = [TimeSpan]::Zero; if ([TimeSpan]::TryParse([string] $v, [ref] $x)) { return $x } return $null }
    $mc = [string] (Get-OptionalValue $t @('first', 'unit')); $co = [string] (Get-OptionalValue $t @('companion', 'unit'))
    $sides = @(@('inputState', 'loadedAt', 'the input archive', @(@((Get-RawProperty $t 'first'), $mc), @((Get-RawProperty $t 'companion'), $co))),
               @('savedState', 'liveAtSave', 'its own save', @(@((Get-RawProperty $t 'after'), $mc), @((Get-RawProperty $t 'companion'), $co))))
    $facts = @()
    foreach ($side in $sides) {
        $s = Get-RawProperty $t $side[0]; $live = Get-RawProperty $t $side[1]; $what = $side[2]
        if ($null -eq $s -or [string] (Get-RawProperty $s 'rule') -cne 'archive-v1' -or $null -ne (Get-RawProperty $s 'error') -or $null -eq $live) { $p += "air removal: $what (archive and live) is missing or unreadable"; continue }
        $rows = @(Get-SpellItems $s 'units')
        foreach ($ref in $side[3]) {
            $snap = $ref[0]; $unit = $ref[1]
            $row = @($rows | Where-Object { [string] (Get-RawProperty $_ 'unit') -ceq $unit })
            $ok = $unit -and $row.Count -eq 1 -and (Get-RawProperty $row[0] 'found') -eq $true -and [Math]::Abs([double] (Num (Get-RawProperty $row[0] 'flyHeight'))) -le 0.001 -and $null -ne (Num (Get-RawProperty $row[0] 'flyHeight'))
            foreach ($axis in 'x', 'y', 'z') {
                $a = if ($ok) { Num (Get-OptionalValue $row[0] @('position', $axis)) } else { $null }; $b = if ($ok) { Num (Get-OptionalValue $row[0] @('previous', $axis)) } else { $null }
                $want = if ($axis -ceq 'y') { Num (Get-RawProperty $snap 'support') } else { Num (Get-RawProperty $snap $axis) }
                if ($null -eq $a -or $null -eq $b -or $null -eq $want -or [Math]::Abs($a - $want) -gt 0.05 -or [Math]::Abs($a - $b) -gt 0.001) { $ok = $false }
            }
            if (-not $ok) { $p += "air removal: $what does not hold '$unit' on verified ground where it was recorded" }
        }
        $effects = @(Get-SpellItems $s 'effects'); $liveEffects = @(Get-SpellItems $live 'effects')
        $book = Get-RawProperty $s 'spellbook'; $liveBook = Get-RawProperty $live 'spellbook'
        $gameTime = Clock (Get-RawProperty $s 'gameTime'); $liveTime = Clock (Get-RawProperty $live 'gameTime')
        if ($effects.Count -ne 1 -or $liveEffects.Count -ne 1 -or $null -eq $gameTime -or $null -eq $liveTime -or $null -eq $book -or $null -eq $liveBook) { $p += "air removal: $what does not hold one Fly effect, its clock and the spellbook"; continue }
        $e = $effects[0]; $l = $liveEffects[0]
        $caster = [string] (Get-RawProperty $e 'caster'); $level = Num (Get-RawProperty $e 'casterLevel'); $end = Clock (Get-RawProperty $e 'endTime')
        if (-not $caster -or $caster -ceq $mc -or $caster -ceq $co -or $caster -cne [string] (Get-RawProperty $l 'caster') -or $caster -cne [string] (Get-RawProperty $book 'owner') -or
            $level -ne 5 -or (Get-RawProperty $l 'active') -ne $true -or (Get-RawProperty $l 'suppressed') -ne $false -or
            (Get-RawProperty $e 'fromSpell') -ne $true -or (Get-RawProperty $liveBook 'owner') -cne $caster -or $level -ne (Num (Get-RawProperty $l 'casterLevel')) -or (Get-RawProperty $e 'active') -ne $true -or (Get-RawProperty $e 'suppressed') -ne $false) {
            $p += "air removal: $what's Fly effect is not its caster's active cast (the spellbook's owner, not a flyer, the same level live)"
        }
        $left = Num (Get-RawProperty $l 'secondsLeft')
        if ($null -eq $end -or $end -ne (Clock (Get-RawProperty $l 'endTime')) -or $null -eq $left -or [Math]::Abs(($end - $liveTime).TotalSeconds - $left) -gt 0.05) { $p += "air removal: $what's end time and the live remaining time do not agree" }
        foreach ($n in 'known', 'slots', 'available') { if ((Num (Get-RawProperty $book $n)) -ne (Num (Get-RawProperty $liveBook $n))) { $p += "air removal: $what's spellbook ($n) differs live"; break } }
        $facts += , @($caster, $level, $end, $gameTime, ((@('known', 'slots', 'available') | ForEach-Object { [string] (Num (Get-RawProperty $book $_)) }) -join ','))
    }
    if ($facts.Count -eq 2) {
        if ($facts[0][0] -cne $facts[1][0] -or $facts[0][1] -ne $facts[1][1] -or $facts[0][2] -ne $facts[1][2] -or $facts[0][4] -cne $facts[1][4]) { $p += 'air removal: the effect or the spellbook changed between the input archive and its own save' }
        if ($facts[1][3] -lt $facts[0][3]) { $p += 'air removal: its own save''s clock is behind the input archive''s' }
    }
    return $p
}

# A settlement receipt that reconciled at its displayed total (no residual).
function Test-ReconciledReceipt($Cell, [double] $Route) {
    $r = [string] (Get-RawProperty $Cell 'receipt')
    if ($r -cnotmatch '^walked=([0-9.]+) route=([0-9.]+) base=([0-9.]+) extra=([0-9.]+) charged=([0-9.]+) arrivalWalk=([0-9.]+) bends=0\.0000 p=1\.0000 v=1\.0000 residual=0\.0000 outcome=reconciled$') { return $false }
    try {
        $walk, $path, $base, $extra, $paid, $arrival = @(1..6 | ForEach-Object { [double]::Parse($Matches[$_], [Globalization.CultureInfo]::InvariantCulture) })
    } catch { return $false }
    return (Test-Near $path $Route 0.01) -and (Test-Near $extra ($base - $path) 0.001) -and
        (Test-Near (Get-RawProperty $Cell 'quote') $base 0.001) -and (Test-Near ($walk + $paid + $arrival) $base 0.002) -and
        (Test-Near (Get-RawProperty $Cell 'spent') $base 0.01)
}

function Test-ControlBudget($Cell) {
    $available = Get-RawProperty $Cell 'available'
    $spent = Get-RawProperty $Cell 'spent'
    if (-not (Test-Near $available 12 0.01) -or -not (Test-DescentNumber $spent)) { return $false }
    return Test-Near (Get-RawProperty $Cell 'remaining') ($available - $spent) 0.002
}

function Get-FlyCrossingProblems($Result) {
    foreach ($direction in 'out','back') {
        $high = Get-SpellCheckData $Result "passage: $direction refusal"
        $low = Get-SpellCheckData $Result "passage: $direction arrival"
        if ((Get-RawProperty $high 'middle') -cne 'Runner chandelier' -or (Get-RawProperty $high 'allowed') -ne $false -or
            (Get-RawProperty $high 'red') -ne $true -or (Get-RawProperty $high 'held') -ne $true -or (Get-RawProperty $high 'exploration') -ne $true -or
            -not (Test-Near (Get-RawProperty $high 'height') 5.5 0.01) -or -not (Test-Near (Get-RawProperty $high 'travel') 0 0.002) -or
            -not (Test-Near (Get-RawProperty $high 'settled') 0 0) -or -not (Test-Near (Get-RawProperty $high 'extra') 0 0) -or
            -not (Test-Near (Get-RawProperty $high 'bends') 0 0) -or (Get-RawProperty $high 'orders') -ne 0 -or (Get-RawProperty $high 'clicks') -ne 1 -or (Get-RawProperty $high 'rolls') -ne 0) {
            "crossing $direction missing high refusal before movement"
        }
        if ((Get-RawProperty $low 'supported') -ne $true -or (Get-RawProperty $low 'green') -ne $true -or
            -not (Test-Near (Get-RawProperty $low 'height') 0.5 0.01) -or -not (Test-Near (Get-RawProperty $low 'carrier') 0.5 0.01) -or
            -not (Test-Near (Get-RawProperty $low 'range') 6.5 0.05) -or -not (Test-Near (Get-RawProperty $low 'miss') 0 0.05) -or
            (Get-RawProperty $low 'orders') -ne 1 -or (Get-RawProperty $low 'rolls') -ne 0 -or
            [string] (Get-RawProperty $low 'command') -cnotmatch '\|MoveOnly\|arrived\.$') { "crossing $direction missing low arrival" }
        $points = @(Get-SpellItems $low 'samples')
        $overlap = 0
        foreach ($sample in $points) {
            $pos = @(Get-SpellItems $sample 'entity')
            if ($pos.Count -ne 3 -or -not (Test-DescentNumber $pos[0]) -or -not (Test-DescentNumber $pos[2]) -or
                -not (Test-Near (Get-RawProperty $sample 'carrier') 0.5 0.01) -or -not (Test-Near (Get-RawProperty $sample 'error') 0 0.05)) {
                "crossing $direction missing low contact"
                break
            }
            $dx = $pos[0] - 20.5
            $dz = $pos[2] - 13.125
            if ($dx * $dx + $dz * $dz -le 0.25) { $overlap++ }
        }
        if ($points.Count -lt 5 -or -not (Test-Near (Get-RawProperty $low 'radius') 0.5 0.001) -or
            $overlap -lt 1 -or (Get-RawProperty $low 'nearLight') -lt 1) { "crossing $direction missed the chandelier" }
        foreach ($axis in 0,2) {
            $from = @(Get-SpellItems $high 'origin')
            $to = @(Get-SpellItems $high 'target')
            $start = @(Get-SpellItems $low 'start')
            $end = @(Get-SpellItems $low 'target')
            if ($from.Count -ne 3 -or $to.Count -ne 3 -or $start.Count -ne 3 -or $end.Count -ne 3 -or
                -not (Test-Near $start[$axis] $from[$axis] 0.05) -or -not (Test-Near $end[$axis] $to[$axis] 0.05)) {
                "crossing $direction not the same route"
            }
        }
    }
}

# Sprint 25 (Codex R1-F5): the measured Overland Flight stage, independent of the scenario's check labels.
# Sprint 26 (H3, Codex R1-F5): each Glitterdust cast after the S15 prerequisites: both subjects in order, the selection applied
# and dusted, blindness by each recipient's own failed save, and the spread recomputed from the recorded bodies and centre for every
# judged body (airborne, or grounded under a centre more than 1.5 m above its feet); the overhead flyer excluded.
# Codex S27 R3 (R1-F6): the launcher's own reading of the observe27 stage, independent of the harness checks: the creature (its own AI,
# the Airborne trait, not held by Flight, a weapon) and, in each phase, its own enemy-turn row whose snapshot names it, the flyer and the
# ally, its AI on, Flight active or disabled as the phase requires, and the measured heights (Flight's ownership and the native carrier).
# It records what the AI did (commands, travel, end position) without prescribing it.
function Get-ObserveProblems($Record, $Source) {
    try {
        if ($null -eq $Record) { throw 'missing observe27 stage' }
        # Codex S27 R4 (R1-F6): the source watch's own record: one successful Wings grant tagged observe27 to the flyer, the override off,
        # every takeoff bound to the flyer's own active source, no fault or loss, airborne samples only bound.
        $grants = Get-SpellArray $Source 'grants'; $takeoffs = Get-SpellArray $Source 'takeoffs'
        $faults = Get-SpellArray $Source 'faultSamples'; $losses = Get-SpellArray $Source 'losses'; $air = Get-RawProperty $Source 'airborneSamples'
        if ($null -eq $grants -or $grants.Count -ne 1 -or [string] $grants[0].tag -cne 'observe27' -or $grants[0].failed -ne $false) { throw 'flight source: not one successful Wings grant' }
        if ((Get-RawProperty $Source 'allowUnsourcedFlight') -ne $false -or $null -ne (Get-RawProperty $Source 'probeFailure')) { throw 'flight source: override on or probe failed' }
        if ($null -eq $takeoffs -or $takeoffs.Count -lt 1 -or @($takeoffs | Where-Object { $_.bound -ne $true -or $_.activeOwnedByFlyer -ne $true -or $_.activeIsBoundInstance -ne $true }).Count -gt 0) { throw 'flight source: a takeoff not bound to the flyer''s own source' }
        if ($null -eq $faults -or $faults.Count -ne 0 -or $null -eq $losses -or $losses.Count -ne 0 -or -not ((Get-RawProperty $air 'bound') -gt 0) -or
            @('lost', 'foreign', 'substituted', 'unbound' | Where-Object { (Get-RawProperty $air $_) -ne 0 }).Count -gt 0) { throw 'flight source: a fault, a loss or an unbound airborne sample' }
        $id = [string] (Get-RawProperty $Record 'creatureId'); $flyer = [string] (Get-RawProperty $Record 'flyerId'); $ally = [string] (Get-RawProperty $Record 'allyId')
        if ([string]::IsNullOrEmpty($id) -or [string]::IsNullOrEmpty($flyer) -or [string]::IsNullOrEmpty($ally) -or $flyer -ceq $ally) { throw 'participant identities missing' }
        $facts = Get-RawProperty $Record 'creature'
        $weapons = Get-SpellArray $facts 'weapons'
        if ((Get-RawProperty $facts 'brain') -ne $true -or (Get-RawProperty $facts 'airborneTrait') -ne $true -or (Get-RawProperty $facts 'heldByFlight') -ne $false -or $null -eq $weapons -or $weapons.Count -lt 1) { throw 'creature setup not as required' }
        if ((Get-RawProperty $Record 'creatureHeldByFlight') -ne $false) { throw 'the creature became held by Flight' }
        foreach ($phase in @(@{ n='ground'; high=$false; active=$true }, @{ n='high'; high=$true; active=$true }, @{ n='absent'; high=$false; active=$false })) {
            $rows = @(Get-SpellItems $Record $phase.n | Where-Object { $null -ne (Get-RawProperty $_ 'snapshot') -and [string] (Get-RawProperty (Get-RawProperty $_ 'snapshot') 'enemyId') -ceq $id })
            if ($rows.Count -ne 1) { throw "phase $($phase.n): not exactly one turn of the creature" }
            $row = $rows[0]; $s = Get-RawProperty $row 'snapshot'
            if ([string] (Get-RawProperty $s 'aId') -cne $flyer -or [string] (Get-RawProperty $s 'bId') -cne $ally) { throw "phase $($phase.n): wrong participants" }
            if (@($takeoffs | Where-Object { [string] $_.recipientId -cne $flyer }).Count -gt 0) { throw 'flight source: a takeoff by another unit' }
            # An omitted field is not a recorded null (Codex S27 R4).
            foreach ($k in @('flyerHeight', 'allyHeight')) { if ($null -eq $row.PSObject.Properties[$k]) { throw "phase $($phase.n): $k not recorded" } }
            if ((Get-RawProperty $s 'enemyBrain') -ne $true) { throw "phase $($phase.n): the creature's AI was not on" }
            if ((Get-RawProperty $s 'flightActive') -ne $phase.active) { throw "phase $($phase.n): Flight active is not as the phase requires" }
            $bCarrier = Get-RawProperty $s 'bCarrier'
            if ((Get-RawProperty $s 'bAirborne') -ne $false -or $null -ne (Get-RawProperty $row 'allyHeight') -or $null -eq $bCarrier -or [math]::Abs([double] $bCarrier) -gt 0.001) { throw "phase $($phase.n): the ally was not on the ground" }
            $aCarrier = Get-RawProperty $s 'aCarrier'; $owned = Get-RawProperty $row 'flyerHeight'
            if ($null -eq $aCarrier) { throw "phase $($phase.n): no carrier height for the flyer" }
            if ($phase.high) {
                if ((Get-RawProperty $s 'aAirborne') -ne $true -or $null -eq $owned -or [math]::Abs([double] $owned - 5.0) -gt 0.05 -or [math]::Abs([double] $aCarrier - 5.0) -gt 0.05) { throw 'phase high: the flyer was not at 5 m' }
            } elseif ((Get-RawProperty $s 'aAirborne') -ne $false -or $null -ne $owned -or [math]::Abs([double] $aCarrier) -gt 0.001) { throw "phase $($phase.n): the flyer was not on the ground" }
            foreach ($k in @('enemyFeet', 'aFeet', 'bFeet')) { $v = Get-SpellArray $s $k; if ($null -eq $v -or $v.Count -ne 3) { throw "phase $($phase.n): no $k" } }
            $end = Get-SpellArray $row 'endFeet'; $commands = Get-SpellArray $row 'commands'
            if ($null -eq $end -or $end.Count -ne 3 -or $null -eq $commands -or $null -eq (Get-RawProperty $row 'moved') -or $null -eq (Get-RawProperty $row 'endedByItself')) { throw "phase $($phase.n): the turn's outcome is not recorded" }
            $from = Get-SpellArray $s 'enemyFeet'
            $walked = [math]::Sqrt([math]::Pow([double] $end[0] - [double] $from[0], 2) + [math]::Pow([double] $end[2] - [double] $from[2], 2))
            if ([math]::Abs($walked - [double] (Get-RawProperty $row 'moved')) -gt 0.05) { throw "phase $($phase.n): the recorded travel disagrees with the positions" }
        }
        return @()
    } catch { return @("observe27: $($_.Exception.Message)") }
}

# Sprint 28 (J1, harness-confined): the launcher's own reading of the pilot28 stage. The hostile Soul Eater on the granted lab Wings ability
# and its bound Wings buff (override off), held at 5 m on its own AI, the party on the ground; per phase exactly one turn of the creature,
# with both participants, its AI on, Flight active or disabled, the creature's ownership and carrier heights at the start and the end,
# the party's explicit grounded fields and zero carriers, travel consistent with the positions, and a turn that ended by itself (a turn the
# harness had to end is a stall). Only the pilot turn has a pilot step: taken while the turn was Preparing or Acting with the creature
# eligible, the player's own height key refused for the creature by this build's party boundary (nothing moved, nothing charged), then
# carried out ('ordered') in accepted 1 m lab orders each charged against the turn's movement, reaching the ordered altitude within
# Flight's bounds. Flight is restored afterwards. What the AI then did (commands, travel, attack rolls) is recorded, not prescribed.
# Codex S28 R2: the census identity of the creature; its bound source instance at the start and end of each active turn; the control and
# pilot turns from the same positions; every weapon attack rule of the creature complete and inside Flight's reach rule while Flight is
# active; the pilot's plan an attack on a participant, its steps continuous and each charged one metre at the creature's speed, then one
# complete attack rule on the planned target inside its reach and sight, the standard action spent and the movement inside the move action.
# FINAL R1-F11: the combat practice re-judged from its recorded state before cleanup: the setup's launch and landing charged their
# 1 m, the timer reached, and at the end nothing moving and no Flight order, aim, commit, descent, release, Wings takeoff or gamepad
# flight mode pending, in the same area, with the timer drawn and no hardware claimed.
function Get-PracticeProblems($Record) {
    try {
        if ($null -eq $Record) { throw 'missing practice19 stage' }
        if ((Get-RawProperty $Record 'hardwareAssessed') -ne $false) { throw 'the practice claims an assessed input' }
        $balance = Get-RawProperty $Record 'setupBalance'
        $charged = Get-RawProperty $balance 'charged'
        if ($null -eq $charged -or [math]::Abs([double] $charged - 1.0) -gt 0.05) { throw "the setup charged $charged m, not its 1 m" }
        if ($null -eq (Get-RawProperty $Record 'timerEnd')) { throw 'the timer end was not recorded' }
        $end = Get-RawProperty $Record 'end'
        if ($null -eq $end) { throw 'the end state was not recorded' }
        foreach ($flag in @('moving', 'aim', 'commitPending', 'descentPending', 'wingsPending', 'gamepadMode')) {
            if ((Get-RawProperty $end $flag) -ne $false) { throw "at the end: $flag" }
        }
        foreach ($count in @('flightOrders', 'releasePending')) {
            $v = Get-RawProperty $end $count
            if ($null -eq $v -or [int] $v -ne 0) { throw "at the end: $count $v" }
        }
        if ((Get-RawProperty $end 'sameArea') -ne $true) { throw 'the area changed' }
        $draws = Get-RawProperty $end 'draws'
        if ($null -eq $draws -or [int] $draws -le 0) { throw 'the timer was never drawn' }
        return @()
    }
    catch { return @("practice: $($_.Exception.Message)") }
}

function Get-PilotProblems($Record) {
    try {
        if ($null -eq $Record) { throw 'missing pilot28 stage' }
        $id = [string] (Get-RawProperty $Record 'creatureId'); $flyer = [string] (Get-RawProperty $Record 'flyerId'); $ally = [string] (Get-RawProperty $Record 'allyId')
        if ([string]::IsNullOrEmpty($id) -or [string]::IsNullOrEmpty($flyer) -or [string]::IsNullOrEmpty($ally) -or $flyer -ceq $ally -or $id -ceq $flyer -or $id -ceq $ally) { throw 'participant identities missing' }
        if ($null -eq $Record.PSObject.Properties['takeoff'] -or $null -ne $Record.takeoff) { throw 'the lab takeoff was not carried out' }
        $h = Get-RawProperty $Record 'creatureHeight'
        if ($null -eq $h -or [math]::Abs([double] $h - 5.0) -gt 0.05) { throw 'the creature was not held at 5 m' }
        $src = Get-RawProperty $Record 'creatureSource'
        if ([string] (Get-RawProperty $src 'grantedAbility') -cne 'b00344e4b4134bb42a374ad8971392fd' -or [string] (Get-RawProperty $src 'bound') -cne 'BuffWingsDraconicRed' -or
            (Get-RawProperty $src 'ownedByCreature') -ne $true -or (Get-RawProperty $src 'active') -ne $true -or (Get-RawProperty $src 'sourced') -ne $true -or
            (Get-RawProperty $src 'allowUnsourcedFlight') -ne $false) { throw 'the creature''s flight was not on its own granted Wings and bound buff' }
        $c = Get-RawProperty $Record 'creature'
        $carrier = Get-RawProperty $c 'carrier'
        if ([string] (Get-RawProperty $c 'blueprint') -cne 'CR7_SoulEaterStandart' -or (Get-RawProperty $c 'brain') -ne $true -or (Get-RawProperty $c 'inParty') -ne $false -or
            (Get-RawProperty $c 'hostile') -ne $true -or (Get-RawProperty $c 'pilotOption') -ne $false -or (Get-RawProperty $c 'heldByFlight') -ne $true -or
            $null -eq $carrier -or [math]::Abs([double] $carrier - 5.0) -gt 0.05) { throw 'creature setup not as required' }
        if ((Get-RawProperty $Record 'creatureHeldAtEnd') -ne $false -or (Get-RawProperty $Record 'flightRestored') -ne $true) { throw 'the creature was still held or Flight was not restored' }
        if ([string] (Get-RawProperty $Record 'creatureGuid') -cne '2fa5425c75b55b5488bfc99d81538cca') { throw 'the creature is not the census lead' }
        $token = Get-RawProperty $src 'boundToken'
        if ($null -eq $token) { throw 'the bound source instance was not identified' }
        $origin = $null
        $ordered = $null
        foreach ($phase in @(@{ n='control'; active=$true; pilot=$false }, @{ n='piloted'; active=$true; pilot=$true }, @{ n='absent'; active=$false; pilot=$false })) {
            $rows = @(Get-SpellItems $Record $phase.n | Where-Object { $null -ne (Get-RawProperty $_ 'snapshot') -and [string] (Get-RawProperty (Get-RawProperty $_ 'snapshot') 'enemyId') -ceq $id })
            if ($rows.Count -ne 1) { throw "phase $($phase.n): not exactly one turn of the creature" }
            $row = $rows[0]; $s = Get-RawProperty $row 'snapshot'
            if ([string] (Get-RawProperty $s 'aId') -cne $flyer -or [string] (Get-RawProperty $s 'bId') -cne $ally) { throw "phase $($phase.n): wrong participants" }
            if ((Get-RawProperty $s 'enemyBrain') -ne $true) { throw "phase $($phase.n): the creature's AI was not on" }
            if ((Get-RawProperty $s 'flightActive') -ne $phase.active) { throw "phase $($phase.n): Flight active is not as the phase requires" }
            foreach ($k in @('flyerHeight', 'allyHeight', 'enemyHeight', 'enemyHeightEnd', 'enemyCarrierEnd')) { if ($null -eq $row.PSObject.Properties[$k]) { throw "phase $($phase.n): $k not recorded" } }
            $ac = Get-RawProperty $s 'aCarrier'; $bc = Get-RawProperty $s 'bCarrier'
            if ((Get-RawProperty $s 'aAirborne') -ne $false -or (Get-RawProperty $s 'bAirborne') -ne $false -or $null -ne $row.flyerHeight -or $null -ne $row.allyHeight -or
                $null -eq $ac -or $null -eq $bc -or [math]::Abs([double] $ac) -gt 0.001 -or [math]::Abs([double] $bc) -gt 0.001) { throw "phase $($phase.n): the party was not on the ground" }
            $ec = Get-RawProperty $s 'enemyCarrier'
            $rules = Get-SpellArray $row 'attackRules'
            if ($null -eq $rules) { throw "phase $($phase.n): the attack rules were not recorded" }
            if ($phase.active) {
                foreach ($k in @('Start', 'End')) {
                    if ($null -eq (Get-RawProperty $row "boundToken$k") -or [string] (Get-RawProperty $row "boundToken$k") -cne [string] $token -or (Get-RawProperty $row "boundActive$k") -ne $true) { throw "phase $($phase.n): the bound source instance changed or was inactive" }
                }
                foreach ($r in $rules) {
                    $d = [math]::Abs([double] $r.initiatorY - [double] $r.targetY)
                    if ([string] $r.initiatorId -cne $id -or $r.complete -ne $true -or $null -eq $r.reachRadius -or ($d -gt 1.5 -and $d / 2 -gt [double] $r.reachRadius + 0.001)) { throw "phase $($phase.n): an attack rule incomplete or outside Flight's reach rule" }
                }
                # The control and the pilot turns start from the same positions.
                $feet = @((Get-SpellArray $s 'enemyFeet'), (Get-SpellArray $s 'aFeet'), (Get-SpellArray $s 'bFeet'))
                if ($null -eq $origin) { $origin = $feet }
                else {
                    for ($u = 0; $u -lt 3; $u++) { for ($x = 0; $x -lt 3; $x++) { if ([math]::Abs([double] $feet[$u][$x] - [double] $origin[$u][$x]) -gt 0.05) { throw "phase $($phase.n): not the control's starting positions" } } }
                }
                if ((Get-RawProperty $s 'enemyAirborne') -ne $true -or $null -eq $row.enemyHeight -or [math]::Abs([double] $row.enemyHeight - 5.0) -gt 0.05 -or $null -eq $ec -or [math]::Abs([double] $ec - 5.0) -gt 0.05) { throw "phase $($phase.n): the creature was not at 5 m at its turn's start" }
            } elseif ((Get-RawProperty $s 'enemyAirborne') -ne $false -or $null -ne $row.enemyHeight -or $null -eq $ec -or [math]::Abs([double] $ec) -gt 0.001) { throw "phase $($phase.n): the creature was not on the ground" }
            foreach ($k in @('enemyFeet', 'aFeet', 'bFeet')) { $v = Get-SpellArray $s $k; if ($null -eq $v -or $v.Count -ne 3) { throw "phase $($phase.n): no $k" } }
            $end = Get-SpellArray $row 'endFeet'; $commands = Get-SpellArray $row 'commands'; $rolls = Get-SpellArray $row 'attackRolls'
            if ($null -eq $end -or $end.Count -ne 3 -or $null -eq $commands -or $null -eq $rolls -or $null -eq (Get-RawProperty $row 'moved')) { throw "phase $($phase.n): the turn's outcome is not recorded" }
            if ((Get-RawProperty $row 'endedByItself') -ne $true -or $null -ne $row.PSObject.Properties['harnessEnded']) { throw "phase $($phase.n): the turn did not end by itself" }
            $from = Get-SpellArray $s 'enemyFeet'
            $walked = [math]::Sqrt([math]::Pow([double] $end[0] - [double] $from[0], 2) + [math]::Pow([double] $end[2] - [double] $from[2], 2))
            if ([math]::Abs($walked - [double] (Get-RawProperty $row 'moved')) -gt 0.05) { throw "phase $($phase.n): the recorded travel disagrees with the positions" }
            # The end heights: unchanged at 5 m in the control, on the ground with Flight disabled, the ordered altitude in the pilot turn.
            $eh = $row.enemyHeightEnd; $ece = $row.enemyCarrierEnd
            if ($null -eq $ece) { throw "phase $($phase.n): no end carrier" }
            if ($phase.n -ceq 'control' -and ($null -eq $eh -or [math]::Abs([double] $eh - 5.0) -gt 0.05 -or [math]::Abs([double] $ece - 5.0) -gt 0.05)) { throw 'phase control: the creature did not stay at 5 m' }
            if ($phase.n -ceq 'absent' -and ($null -ne $eh -or [math]::Abs([double] $ece) -gt 0.001)) { throw 'phase absent: the creature did not stay on the ground' }
            if (-not $phase.pilot) { if ($null -ne $row.PSObject.Properties['pilot']) { throw "phase $($phase.n): a pilot step outside the pilot turn" }; continue }
            $step = Get-RawProperty $row 'pilot'
            if ($null -eq $step -or [string]::IsNullOrEmpty([string] (Get-RawProperty $step 'plan')) -or [string] (Get-RawProperty $step 'executed') -cne 'ordered') { throw 'phase piloted: no pilot step carried out' }
            if (@('Preparing', 'Acting') -cnotcontains [string] (Get-RawProperty $row 'statusAtPilot') -or [string] (Get-RawProperty $step 'eligibility') -cne 'eligible') { throw 'phase piloted: the step was not taken in the eligible creature''s acting turn' }
            $snap = Get-RawProperty $step 'snapshot'
            if ($null -eq $snap -or (Get-RawProperty $snap 'standardAction') -ne $true -or -not ([double] (Get-RawProperty $snap 'moveMetres') -gt 0)) { throw 'phase piloted: no fresh snapshot with movement and the standard action' }
            $target = [string] (Get-RawProperty $step 'target')
            if ([string] (Get-RawProperty $step 'action') -cne 'ChangeHeightAndAttack' -or ($target -cne $flyer -and $target -cne $ally)) { throw 'phase piloted: the plan is not a height change and attack on a participant' }
            $key = Get-RawProperty $step 'playerKey'
            if ($null -eq $key -or (Get-RawProperty $key 'accepted') -ne $false -or [string] (Get-RawProperty $key 'refusal') -cne 'only controllable party members can fly in this build' -or
                $null -eq $key.altitudeAfter -or [math]::Abs([double] $key.altitudeAfter - [double] (Get-RawProperty $step 'altitudeBefore')) -gt 0.001 -or
                [double] $key.movementAfter -ne [double] $key.movementBefore) { throw 'phase piloted: the player''s key was not refused for the creature at no cost' }
            $ordered = Get-RawProperty $step 'altitudeOrdered'; $before = Get-RawProperty $step 'altitudeBefore'
            if ($null -eq $ordered -or $null -eq $before -or [double] $ordered -lt 0.5 - 1e-4 -or [double] $ordered -gt 9.0 + 1e-4) { throw 'phase piloted: the ordered altitude is outside Flight''s bounds' }
            $steps = Get-SpellArray $step 'steps'
            $count = [int] [math]::Round([math]::Abs([double] $before - [double] $ordered))
            if ($null -eq $steps -or $steps.Count -ne $count -or $count -lt 1) { throw 'phase piloted: the steps do not cover the ordered change' }
            # Continuous steps from the refused key's reading, each charged one metre at the creature's speed (the Wings: one metre per metre).
            $speed = [double] (Get-RawProperty $s 'speedMps')
            $altitude = [double] $before; $movement = [double] $key.movementAfter
            foreach ($t in $steps) {
                if ([math]::Abs([double] $t.altitudeBefore - $altitude) -gt 0.001 -or [math]::Abs([double] $t.movementBefore - $movement) -gt 0.0001 -or -not ($speed -gt 0) -or
                    [math]::Abs(([double] $t.movementBefore - [double] $t.movementAfter) - 1.0 / $speed) -gt 0.005) { throw 'phase piloted: the steps are not continuous or not each charged one metre' }
                $altitude = [double] $t.altitudeAfter; $movement = [double] $t.movementAfter
            }
            foreach ($t in $steps) {
                if ($t.accepted -ne $true -or [string] $t.order -cne 'TrySetAltitude' -or $null -eq $t.altitudeAfter -or [math]::Abs([math]::Abs([double] $t.altitudeAfter - [double] $t.altitudeBefore) - 1.0) -gt 0.02 -or
                    -not ([double] $t.movementAfter -lt [double] $t.movementBefore)) { throw 'phase piloted: a step was not accepted, settled and charged' }
            }
            if ($null -eq $eh -or [math]::Abs([double] $eh - [double] $ordered) -gt 0.05 -or [math]::Abs([double] $ece - [double] $ordered) -gt 0.05) { throw 'phase piloted: the creature did not reach the ordered altitude' }
            $hits = @($rules | Where-Object { [string] $_.targetId -ceq $target -and $_.sightClear -eq $true -and $null -ne $_.mechanicsDistance -and [double] $_.mechanicsDistance -le [double] $_.reachRadius + 0.01 -and $null -ne $_.hit })
            if ($rules.Count -ne 1 -or $hits.Count -ne 1) { throw 'phase piloted: not exactly one attack, on the planned target inside its reach and sight' }
            if ((Get-RawProperty $row 'standardActionEnd') -ne $false -or $null -eq (Get-RawProperty $row 'moveCooldownEnd') -or [double] (Get-RawProperty $row 'moveCooldownEnd') -gt 3.01) { throw 'phase piloted: the attack did not spend the standard action or the movement exceeded the move action' }
        }
        return @()
    } catch { return @("pilot28: $($_.Exception.Message)") }
}

function Get-SpreadProblems($Record) {
    try {
        if ($null -eq $Record) { throw 'missing dust stage' }
        $takes = Get-SpellArray $Record 'samples'
        if ($null -eq $takes -or $takes.Count -ne 5) { throw 'not five casts' }
        $names = @('floor','low','high','overhead','raised')
        for ($k = 0; $k -lt 5; $k++) {
            $take = $takes[$k]
            if ($take.case -cne $names[$k] -or $take.result -cne 'Success' -or $take.shapeAgrees -ne $true) { throw "cast $($names[$k]) disagrees" }
            $c = Get-SpellArray $take 'resolved'
            # Get-SpellArray already returns one array (never wrap it in @(): Codex S25 R2-F1).
            if ($null -eq $c -or $c.Count -ne 3) { throw "no resolved centre in $($names[$k])" }
            $attempted = Get-SpellArray $take 'attempted'
            $applied = Get-SpellArray $take 'applied'
            $saves = Get-SpellArray $take 'saves'
            $units = Get-SpellArray $take 'units'
            if ($null -eq $units -or $units.Count -ne 2 -or $units[0].id -cne $Record.subject -or $units[1].id -cne $Record.control) { throw "wrong subjects in $($names[$k])" }
            foreach ($u in $units) {
                $f = Get-SpellArray $u 'feet'; $e = Get-SpellArray $u 'eye'
                $dx = [double]$f[0] - [double]$c[0]; $dz = [double]$f[2] - [double]$c[2]
                $across = [math]::Max(0.0, [math]::Sqrt($dx * $dx + $dz * $dz) - [double]$u.corpulence)
                $nearest = [math]::Min([math]::Max([double]$c[1], [math]::Min([double]$f[1], [double]$e[1])), [math]::Max([double]$f[1], [double]$e[1]))
                $up = $nearest - [double]$c[1]
                $shape = ($across * $across + $up * $up) -le (3.048 * 3.048 + 1e-6)
                $inCast = $attempted -contains $u.id
                $judged = ($u.airborne -eq $true) -or (([double]$c[1] - [double]$f[1]) -gt .25)
                if ($u.preview -ne $inCast) { throw "the preview disagrees with the cast in $($names[$k])" }
                if ($judged -and $inCast -ne $shape) { throw "a judged body outside the shape in $($names[$k])" }
                if (($applied -contains $u.id) -ne $inCast) { throw "the application disagrees with the selection in $($names[$k])" }
                $effects = Get-SpellArray $u 'effects'
                if (($effects -contains 'GlitterdustBuff') -ne $inCast) { throw "the dust disagrees with the selection in $($names[$k])" }
                $save = @($saves | Where-Object { $_.who -ceq $u.id })
                if ($inCast) {
                    if ($save.Count -ne 1 -or ($effects -contains 'GlitterdustBlindnessBuff') -ne ($save[0].passed -eq $false)) { throw "blindness without its own failed save in $($names[$k])" }
                } elseif ($save.Count -ne 0 -or $effects.Count -ne 0 -or $u.afterBlind -eq $true) {
                    # Codex S26 R2 (R1-F5): an excluded body carries no save, effect or blindness.
                    throw "an excluded body was affected in $($names[$k])"
                }
                # The buff events agree with the recipients and their saves.
                $events = @($take.buffs | Where-Object { $_.who -ceq $u.id })
                if (@($events | Where-Object { $_.name -ceq 'GlitterdustBuff' }).Count -ne [int]$inCast -or
                    @($events | Where-Object { $_.name -ceq 'GlitterdustBlindnessBuff' }).Count -ne [int]($inCast -and $save.Count -eq 1 -and $save[0].passed -eq $false) -or
                    @($events | Where-Object { $_.name -cne 'GlitterdustBuff' -and $_.name -cne 'GlitterdustBlindnessBuff' }).Count -ne 0) { throw "buff events disagree in $($names[$k])" }
            }
            # Codex S26 R2 (R1-F5): each case's centre and height bound: beside A on the floor, under A on the floor, or at A's feet.
            $aF = Get-SpellArray $units[0] 'feet'; $bF = Get-SpellArray $units[1] 'feet'
            $across = [math]::Sqrt([math]::Pow([double]$aF[0] - [double]$c[0], 2) + [math]::Pow([double]$aF[2] - [double]$c[2], 2))
            $aUp = [double]$aF[1] - [double]$bF[1]
            if ([math]::Abs($aUp - @(0, 2, 2.5, 3.5, 3.5)[$k]) -gt .06) { throw "wrong flyer height in $($names[$k])" }
            if ($k -le 2 -and ([math]::Abs($across - 2) -gt .05 -or [math]::Abs([double]$c[1] - [double]$bF[1]) -gt .1)) { throw "the centre is not 2 m beside the flyer on the floor in $($names[$k])" }
            if ($k -eq 3 -and ($across -gt .05 -or [math]::Abs([double]$c[1] - [double]$bF[1]) -gt .1)) { throw 'the overhead centre is not under the flyer on the floor' }
            if ($k -eq 4 -and ($across -gt .05 -or [math]::Abs([double]$c[1] - [double]$aF[1]) -gt .01)) { throw "the raised centre is not at the flyer's feet" }
            if ($names[$k] -ceq 'overhead') {
                $flyer = @($units | Where-Object { $_.airborne -eq $true })
                if ($flyer.Count -ne 1 -or $attempted -contains $flyer[0].id -or $flyer[0].preview -ne $false) { throw 'the overhead flyer was not excluded' }
            }
        }
    }
    catch { return @("Sprint 26 spread: $($_.Exception.Message)") }
    return @()
}

function Get-OverlandProblems($Record, [bool] $Provider) {
    function Num($Row, [string] $Key) {
        $v = Get-RawProperty $Row $Key
        if (($v -isnot [int] -and $v -isnot [long] -and $v -isnot [single] -and $v -isnot [double] -and $v -isnot [decimal]) -or
            [double]::IsNaN($v) -or [double]::IsInfinity($v)) { throw "missing or invalid $Key" }
        return [double]$v
    }
    function Flag($Row, [string] $Key, [bool] $Expected) {
        $v = Get-RawProperty $Row $Key
        if ($v -isnot [bool] -or $v -ne $Expected) { throw "wrong $Key" }
    }
    try {
        if ($null -eq $Record) { throw 'missing overland25 stage' }
        $guid = if ($Provider) { '3433e2f772c647df9bf0ac09d0a483d9' } else { 'b1bb9cc01fdd442fb70d7c6c7b7d9cbf' }
        Flag $Record 'provider' $Provider
        if ($null -ne $Record.request) { throw 'a lab request was made' }
        if ($Record.guid -cne $guid -or $Record.ability -cne $guid -or $Record.range -cne 'Personal') { throw 'wrong Overland Flight for the stack' }
        Flag $Record 'self' $true; Flag $Record 'friends' $false
        $wantProvider = if ($Provider) { 1 } else { 0 }
        $wantOwn = if ($Provider) { 0 } else { 1 }
        $off = Get-RawProperty $Record 'optionOff'; $on = Get-RawProperty $Record 'optionOn'
        if ($null -eq $off -or $null -eq $on) { throw 'missing option facts' }
        Flag $off 'option' $false; Flag $off 'admitted' $false; Flag $on 'option' $true; Flag $on 'admitted' $true
        if ($off.refusal -or $on.refusal) { throw 'option change refused' }
        if ((Num $off.counts 'own') -ne 0 -or (Num $off.counts 'provider') -ne $wantProvider -or
            (Num $on.counts 'own') -ne $wantOwn -or (Num $on.counts 'provider') -ne $wantProvider) { throw 'wrong identities in the fifth-level row' }
        if ((Num $Record 'level') -ne 9 -or (Num $Record 'before') -ne 1 -or (Num $Record 'after') -ne 0 -or $Record.result -cne 'Success' -or
            (Num $Record 'casterLevel') -ne 9) { throw 'cast or resource mismatch' }
        $seconds = Num $Record 'seconds'
        if ($seconds -lt 32370 -or $seconds -gt 32400) { throw 'not nine hours' }
        Flag $Record 'allyTargetable' $false; Flag $Record 'selfTargetable' $true; Flag $Record 'caster' $true; Flag $Record 'onAlly' $false
        Flag $Record 'recognized' $true; Flag $Record 'groundedAfterCast' $true
        if (-not $Record.bar) { throw 'no Fly command' }
        $instance = Num $Record 'effectInstance'
        if ($instance -le 0 -or (Num $Record 'boundInstance') -ne $instance -or (Num $Record 'instanceAfterLanding') -ne $instance) { throw 'the flight was not carried by the cast effect' }
        $t = ([string]$Record.takeoff).Split('|'); $l = ([string]$Record.land).Split('|')
        if ($t.Count -lt 3 -or $t[1] -cne 'TakeOff' -or -not $t[2].StartsWith('taking off') -or $l.Count -lt 3 -or $l[1] -cne 'Land' -or -not $l[2].StartsWith('landing')) { throw 'wrong command outcome' }
        if ([math]::Abs((Num $Record 'height') - 0.5) -gt .01 -or [math]::Abs((Num $Record 'elevation') - 0.5) -gt .05 -or [math]::Abs((Num $Record 'carrier') - 0.5) -gt .01 -or
            [math]::Abs((Num $Record 'elevationAfterLanding')) -gt .05) { throw 'takeoff or landing not settled' }
        if ([math]::Abs((Num $Record 'speed') - 4.064) -gt .001 -or [math]::Abs((Num $Record 'nativeSpeed') - 4.064) -gt .01) { throw 'not 40 feet per move' }
        Flag $Record 'effectAfterLanding' $true
        Flag $Record 'knownWithOptionOff' $Provider; Flag $Record 'knownAfterReenable' $true
        if ((Num $Record 'sorcererLevel') -ne 11) { throw 'wrong Sorcerer level' }
        $armoured = Get-RawProperty $Record 'armoured'
        if ($null -eq $armoured -or [math]::Abs((Num $armoured 'speed') - 3.048) -gt .001 -or [math]::Abs((Num $armoured 'nativeSpeed') - 3.048) -gt .01) { throw 'not 30 feet per move in armour' }
        $dispel = Get-RawProperty $Record 'dispel'
        if ($null -eq $dispel) { throw 'missing dispel' }
        Flag $dispel 'landed' $true; Flag $dispel 'effectAfter' $false
        if ((Num $dispel 'hpChange') -ne 0) { throw 'injured by the dispelled descent' }
        # Codex S25 R2-F1: the attempts as one array (no nesting); every attempt before the last failed and held the flight.
        $attempts = Get-RawProperty $dispel 'attempts'
        if ($attempts -isnot [array]) { $attempts = @($attempts) }
        if ($attempts.Count -lt 1 -or $attempts[$attempts.Count - 1].success -ne $true -or $attempts[$attempts.Count - 1].descendingAfter -ne $true) { throw 'no successful dispel descent' }
        for ($i = 0; $i -lt $attempts.Count - 1; $i++) {
            if ($attempts[$i].success -ne $false -or $attempts[$i].heldAfterFailure -ne $true) { throw 'an earlier dispel attempt did not fail and hold the flight' }
        }
        # Codex S25 R3 (R2-F1): every attempt's own resolved rule on the one bound effect; the earlier ones failed, the last succeeded.
        $first = $attempts[0].boundRule
        for ($i = 0; $i -lt $attempts.Count; $i++) {
            $rule = $attempts[$i].boundRule
            if ($null -eq $rule -or $rule.resolved -ne $true -or -not $rule.target -or $rule.target -cne $first.target -or $rule.instance -ne $first.instance) { throw 'a dispel attempt without its resolved rule on the bound effect' }
            if ($rule.success -ne ($i -eq $attempts.Count - 1)) { throw 'a dispel rule disagrees with its attempt' }
        }
        # Codex S25 R3-F1: the descent itself reported landed from 3.00 m.
        if (-not ([string]$dispel.report).Contains('|Dispelled|from 3.00|landed|')) { throw 'no protected descent after the dispel' }
        $expiry = Get-RawProperty $Record 'expiry'
        if ($null -eq $expiry -or $expiry.result -cne 'Success' -or (Num $expiry 'usesAfter') -ne (Num $expiry 'usesBefore') - 1 -or
            [math]::Abs((Num $expiry 'seconds') - 39600) -gt 30 -or $expiry.landed -ne $true -or $expiry.effectAfter -ne $false -or (Num $expiry 'hpChange') -ne 0 -or
            -not ([string]$expiry.report).Contains('|Expired|from 3.00|landed|')) { throw 'no spontaneous cast run out to a protected landing' }
    }
    catch { return @("Sprint 25 Overland: $($_.Exception.Message)") }
    return @()
}

function Get-SharedCastProblems([string] $Scenario, $Record, [bool] $Provider) {
    function Number($Row, [string] $Key) {
        $v = Get-RawProperty $Row $Key
        if (($v -isnot [int] -and $v -isnot [long] -and $v -isnot [single] -and $v -isnot [double] -and $v -isnot [decimal]) -or
            [double]::IsNaN($v) -or [double]::IsInfinity($v)) { throw "missing or invalid $Key" }
        return $v
    }
    function Require-Flag($Row, [string] $Key, [bool] $Expected) {
        $v = Get-RawProperty $Row $Key
        if ($v -isnot [bool] -or $v -ne $Expected) { throw "wrong $Key" }
    }
    try {
        $baseline = $Scenario -ceq 's15-mass-baseline-open'
        $dispel = $Scenario -ceq 's15-mass-dispel-open'
        $ability = if ($Provider) { 'fc8b00640b5d409abce2f12678e9a9ac' } else { 'e0b0e5601bd3402fb2025ba9935c2fb6' }
        $buff = if ($Provider) { 'bc91b41bb7ff4e7b886dc96c171dd5fb' } else { '4b06cfe9f2484ec0973658834ffd4a2c' }
        Require-Flag $Record 'provider' $Provider
        Require-Flag $Record 'baseline' $baseline
        Require-Flag $Record 'override' $false
        Require-Flag $Record 'prepared' $true
        Require-Flag $Record 'cancelActed' $false
        if ($baseline) {
            if (!$Provider -or $null -ne $Record.request) { throw 'provider baseline must not request integration' }
            # Codex S24 R1-F4: since the graduation the baseline is the option-off control.
            Require-Flag $Record 'baselineOption' $false
            Require-Flag $Record 'baselineAdmitted' $false
        } elseif ($Scenario -ceq 's24-mass-ordinary-open') {
            if ($null -ne $Record.request) { throw 'the ordinary rehearsal must make no lab request' }
            Require-Flag $Record 'ordinary' $true
            # Codex S24 R1-F4: the recorded option-off and option-on facts, and both identities counted in the actual row.
            $off = Get-RawProperty $Record 'optionOff'
            $on = Get-RawProperty $Record 'optionOn'
            if ($null -eq $off -or $null -eq $on) { throw 'missing option facts' }
            Require-Flag $off 'option' $false
            Require-Flag $off 'admitted' $false
            Require-Flag $on 'option' $true
            Require-Flag $on 'admitted' $true
            if ($off.refusal -or $on.refusal) { throw 'option change refused' }
            $offCounts = Get-RawProperty $off 'counts'
            $onCounts = Get-RawProperty $on 'counts'
            $wantOwnOn = if ($Provider) { 0 } else { 1 }
            $wantProvider = if ($Provider) { 1 } else { 0 }
            if ($null -eq $offCounts -or $null -eq $onCounts -or (Number $offCounts 'own') -ne 0 -or (Number $offCounts 'provider') -ne $wantProvider -or
                (Number $onCounts 'own') -ne $wantOwnOn -or (Number $onCounts 'provider') -ne $wantProvider) { throw 'wrong Mass Fly identities in the seventh-level row' }
            if ($on.guid -cne $ability) { throw 'wrong Mass Fly for the stack' }
        } elseif ($Record.request -cne 'requested') { throw 'missing isolated experiment request' }
        if ($Record.ability -cne $ability -or $Record.action -cne 'Standard' -or $Record.targets -cne 'Ally' -or
            (Number $Record 'radius') -ne 30 -or $Record.range -cne 'Close') { throw 'wrong graph' }
        foreach ($book in 'wizard','sorcerer') {
            $levels = Get-SpellArray $Record $book
            $last = $levels[-1]
            Require-Flag $last 'selected' $true
            if ((Number $last 'listLevel') -ne 7 -or ((Get-SpellArray $last 'massChoices') -join ',') -cne $ability) { throw "wrong $book offer" }
        }
        if ((Number $Record 'level') -ne 13 -or (Number $Record 'spontaneousLevel') -ne 14 -or
            (Number $Record 'spontaneousUses') -lt 1 -or (Number $Record 'before') -ne 1 -or
            (Number $Record 'afterCancel') -ne 1 -or (Number $Record 'after') -ne 0 -or $Record.result -cne 'Success' -or
            (Number $Record 'initialEffects') -ne 0 -or (Number $Record 'cancelEffects') -ne 0) { throw 'cast or cancellation resource mismatch' }
        $actors = Get-SpellArray $Record 'actors'
        $all = Get-SpellArray $Record 'recipients'
        if ($actors.Count -ne 2 -or !$actors[0] -or !$actors[1] -or $actors[0] -eq $actors[1] -or
            !$Record.caster -or !$Record.excluded -or $Record.caster -eq $Record.excluded -or (Number $Record 'excludedMetres') -le 10 -or
            $all.Count -lt 2 -or (!$Provider -and $all.Count -gt 13)) { throw 'missing actors, exclusion or recipients' }
        $seen = @{}
        $instances = @()
        foreach ($u in $all) {
            $id = $u.id
            $instance = Number $u 'instance'
            $seconds = Number $u 'seconds'
            if (!$id -or $seen.ContainsKey($id) -or $instance -le 0 -or $instances -contains $instance -or $id -eq $Record.excluded -or
                $u.owner -cne $id -or $u.ability -cne $ability -or $u.buff -cne $buff -or $u.caster -cne $Record.caster -or
                (Number $u 'level') -ne 13 -or (Number $u 'end') -le 0 -or $seconds -le 7780 -or $seconds -gt 7800 -or
                !$u.stacking -or [bool]$u.bar -eq $baseline) { throw 'wrong recipient, spell clock or binding' }
            foreach ($key in 'active','spell','dispel','grounded') { Require-Flag $u $key $true }
            Require-Flag $u 'recognized' (!$baseline)
            if (!$Provider) {
                foreach ($v in (@($seen.Values) + @([pscustomobject]@{ x=0; y=0; z=0 }))) {
                    $square = 0
                    foreach ($axis in 'x','y','z') { $square += [math]::Pow(([double](Number $u $axis) - (Number $v $axis)), 2) }
                    if ($square -gt [math]::Pow(9.144, 2)) { throw 'outside standalone spacing' }
                }
            }
            $seen[$id] = $u
            $instances += $instance
        }
        foreach ($id in $actors) { if (!$seen.ContainsKey($id)) { throw 'missing flyer' } }
        if ($baseline) { return }
        $steps = Get-SpellArray $Record 'steps'
        if ($steps.Count -ne 4) { throw 'missing independent play' }
        for ($i = 0; $i -lt 4; $i++) {
            $s = $steps[$i]
            $kind = if ($i -eq 2) { 'Land' } else { 'TakeOff' }
            if ($s.id -cne $actors[@(0,1,0,0)[$i]] -or $s.click -cnotlike "*|$kind|*" -or !$s.bar0 -or !$s.bar1) { throw 'wrong bar or command' }
            foreach ($j in 0,1) {
                $h = if ($j -eq 0) { @(1.5,1.5,0,1.5)[$i] } else { @(0,3.5,3.5,3.5)[$i] }
                $binding = if ($h -gt 0) { $seen[$actors[$j]].instance } else { 0 }
                if ([math]::Abs((Number $s @('a','b')[$j]) - $h) -ge .001 -or (Number $s "bound$j") -ne $binding) { throw 'wrong height or substituted effect' }
            }
        }
        if ($Scenario -ceq 's15-mass-pair-write') { return }
        if ($Scenario -ceq 's15-mass-formation-open') {
            function Distance($p,$q) {
                return [math]::Sqrt([math]::Pow((Number $p 'x')-(Number $q 'x'),2)+[math]::Pow((Number $p 'z')-(Number $q 'z'),2))
            }
            $ids = @($actors[0],$actors[1],$Record.caster)
            if (@($ids | Sort-Object -Unique).Count -ne 3) { throw 'missing grounded companion' }
            foreach ($option in 'off','on') {
                $cell = Get-RawProperty $Record $option
                Require-Flag $cell 'destination' ($option -eq 'on')
                $steps = Get-SpellArray $cell 'stages'
                $slots = Get-SpellArray $cell 'slots'
                if ((Number $cell 'bytes') -le 0 -or $steps.Count -ne 6 -or $slots.Count -ne 3) { throw 'missing group observations' }
                $last = -1
                foreach ($i in 0..5) {
                    $row = $steps[$i]
                    $frame = Number $row 'frame'
                    $members = Get-SpellArray $row 'members'
                    $selected = Get-SpellArray $row 'selected'
                    $want = if ($i -eq 2) { $Record.caster } else { ($ids | Sort-Object) -join ',' }
                    Require-Flag $row 'waiting' $false
                    if ($frame -le $last -or $members.Count -ne 3 -or (($selected | Sort-Object) -join ',') -cne $want -or
                        $row.stage -cne @('ready','outbound','redirect','stop','still','recovered')[$i] -or
                        (Number $row 'orders') -ne @(0,2,4,4,4,6)[$i] -or (Number $row 'legs') -ne @(0,2,2,0,0,0)[$i]) { throw "shared selection or orders $i" }
                    $last = $frame
                    foreach ($j in 0..2) {
                        $member = $members[$j]
                        $h = @(1.5,3.5,0)[$j]
                        $effect = if ($j -eq 2) { 0 } else { $seen[$ids[$j]].instance }
                        if ($member.id -cne $ids[$j] -or (Number $member 'binding') -ne $effect -or
                            [math]::Abs((Number $member 'height')-$h) -ge .001 -or
                            ($j -lt 2 -and (!$member.bar -or [math]::Abs((Number $member 'owner')-$h) -ge .001)) -or
                            ($j -eq 2 -and $null -ne $member.owner)) { throw 'lost or substituted group member' }
                    }
                }
                foreach ($j in 0..2) {
                    $initial = $steps[0].members[$j]
                    $out = $steps[1].members[$j]
                    $back = $steps[2].members[$j]
                    $stopped = $steps[3].members[$j]
                    $still = $steps[4].members[$j]
                    $final = $steps[5].members[$j]
                    $dot = 0
                    foreach ($axis in 'x','z') { $dot += ((Number $out $axis)-(Number $initial $axis))*((Number $back $axis)-(Number $out $axis)) }
                    if ($dot -ge 0 -or (Distance $initial $out) -le .4 -or (Distance $back $out) -le .4 -or
                        (Distance $stopped $still) -ge .05 -or (Distance $still $final) -le .4 -or (Distance $final $slots[$j]) -ge .5) {
                        throw 'missing reversal, Stop or recovery'
                    }
                    Require-Flag $still 'walking' $false
                    foreach ($k in 0..2) {
                        if ($k -ne $j -and (Distance $slots[$j] $slots[$k]) -lt .1) { throw 'duplicated slot' }
                    }
                }
            }
            return
        }
        if ($Scenario -ceq 's15-mass-turn-open') {
            $rows = Get-SpellArray $Record 'turns'
            if ($rows.Count -ne 3 -or (Number $Record 'bytes') -le 0) { throw 'missing turns or take' }
            $usedTurns = @()
            foreach ($i in 0..2) {
                $r = $rows[$i]
                $cut = $i -eq 1
                $index = @(1,0,1)[$i]
                $from = @(3.5,1.5,4.5)[$i]
                $to = @(4.5,0,3.5)[$i]
                $other = @(1.5,4.5,0)[$i]
                $peer = @(0,1,0)[$i]
                $id = $actors[$index]
                $sibling = $actors[$peer]
                $pre = $r.before
                $post = $r.after
                $turn = Number $pre 'turn'
                $speed = Number $r 'speed'
                $settlements = Number $pre 'settlements'
                $a = $seen[$actors[0]].instance
                $b = $seen[$actors[1]].instance
                $peerEffect = if ($i -eq 2) { 0 } else { $seen[$sibling].instance }
                $afterA = if ($i -eq 0) { $a } else { 0 }
                Require-Flag $r 'accepted' $true
                if ($speed -le 0 -or $r.id -cne $id -or $r.other -cne $sibling -or (Number $r 'effect') -ne $seen[$id].instance -or
                    $r.command -cne @('ascend','land','descend')[$i] -or $turn -le 0 -or $usedTurns -contains $turn -or
                    (Number $post 'settlements') -ne ($settlements+1) -or (Number $r 'legs') -ne 0 -or
                    [math]::Abs((Number $r 'from')-$from) -ge .001 -or [math]::Abs((Number $r 'final')-$to) -ge .001 -or
                    [math]::Abs((Number $r 'peerBefore')-$other) -ge .001 -or [math]::Abs((Number $r 'otherFinal')-$other) -ge .001 -or
                    (Number $r 'afterA') -ne $afterA -or (Number $r 'afterB') -ne $b -or [bool]$r.barA -ne ($i -eq 0) -or !$r.barB) {
                    throw "turn $i identity, price receipt or final state"
                }
                $usedTurns += $turn
                $loss = 0
                $readings = @($pre,$post)
                if ($cut) {
                    $readings += @($r.beforeLoss,$r.atSettlement)
                    $loss = Number $r 'atLoss'
                    $when = Number $r 'lossFrame'
                    $rules = Get-SpellArray $r 'rules'
                    Require-Flag $r 'drifting' $true
                    Require-Flag $r 'orderRefused' $true
                    if ($rules.Count -ne 1 -or (Number $rules[0] 'instance') -ne $a -or $rules[0].initiator -cne $Record.caster -or
                        $rules[0].target -cne $id -or (Number $rules[0] 'frame') -ne $when -or $r.report -cnotlike '*|Dispelled|*' -or
                        (Number $r.beforeLoss 'settlements') -ne $settlements -or (Number $r.atSettlement 'settlements') -ne ($settlements+1) -or
                        !$r.atSettlement.lastSettlement -or $r.atSettlement.lastSettlement -cne $post.lastSettlement -or
                        $loss -le .55 -or $loss -ge 1.16 -or [math]::Abs((Number $r 'sameFrame')-$loss) -ge .001) { throw 'wrong interruption' }
                    Require-Flag $rules[0] 'resolved' $true
                    Require-Flag $rules[0] 'success' $true
                    foreach ($k in 'moveCooldown','remainingSeconds') {
                        foreach ($sample in $r.beforeLoss,$r.atSettlement) {
                            if ([math]::Abs((Number $sample $k)-(Number $post $k)) -ge .0005) { throw 'additional descent charge' }
                        }
                    }
                }
                foreach ($reading in $readings) {
                    Require-Flag $reading 'sameTurn' $true
                    Require-Flag $reading 'ownTurn' $true
                    Require-Flag $reading 'standard' $true
                    if ((Number $reading 'turn') -ne $turn -or (Number $reading 'remainingSeconds') -lt 0) { throw 'turn changed' }
                }
                $price = @(2,((1.5-$loss)*.5),.5)[$i]
                $initial = Number $pre 'remainingSeconds'
                $spent = ($initial-(Number $post 'remainingSeconds'))*$speed
                if ([math]::Abs($spent-$price) -ge .005 -or
                    [math]::Abs(((Number $post 'moveCooldown')-(Number $pre 'moveCooldown'))*$speed-$price) -ge .005) { throw "wrong paid movement $i" }
                $frame = -1
                $last = $from
                $earned = $floatDown = $atRemoval = $false
                foreach ($sample in (Get-SpellArray $r 'samples')) {
                    $h = Number $sample 'height'
                    $next = Number $sample 'frame'
                    if ($next -le $frame -or (Number $sample 'delta') -lt 0 -or (Number $sample 'drift') -gt .05 -or
                        [math]::Abs((Number $sample 'entity')-(Number $sample 'view')) -ge .01 -or
                        [math]::Abs((Number $sample 'other')-$other) -ge .001 -or (Number $sample 'peerEffect') -ne $peerEffect -or
                        ($h -gt .01 -and [math]::Abs((Number $sample 'owner')-$h) -ge .001) -or
                        ($i -eq 0 -and $h -lt $last-.001) -or ($i -gt 0 -and $h -gt $last+.001)) { throw "discontinuous sample $i" }
                    $amount = ($initial-(Number $sample 'remaining'))*$speed
                    $due = if ($cut -and $next -gt $when) { $price } elseif ($i -eq 0) { ($h-$from)*2 } else { ($from-$h)*.5 }
                    if ([math]::Abs($amount-$due) -ge .005) { throw 'progress mismatch' }
                    if ($amount -gt .01 -and $amount -lt $price-.01) { $earned = $true }
                    if ($cut -and $next -eq $when -and [math]::Abs($h-$loss) -lt .001) { $atRemoval = $true }
                    if ($cut -and $next -gt $when -and $h -gt .01 -and $h -lt $loss-.01) {
                        Require-Flag $sample 'protected' $true
                        $floatDown = $true
                    } elseif (!$cut -or $next -le $when) { Require-Flag $sample 'protected' $false }
                    $last = $h
                    $frame = $next
                }
                if (!$earned -or ($cut -and (!$floatDown -or !$atRemoval))) { throw 'missing actual progress or protected descent' }
            }
            return
        }
        $loss = Get-SpellArray $Record 'loss'
        if ($loss.Count -lt 3 -or (Number $Record 'afterA') -ne 0 -or $null -ne $Record.barA) { throw 'failed source loss' }
        $midA = $midB = $false
        $frame = -1
        foreach ($sample in $loss) {
            if ($sample.Count -ne 5 -or $sample[0] -le $frame -or $sample[3] -isnot [bool] -or $sample[4] -isnot [bool]) { throw 'invalid loss sample' }
            $frame = $sample[0]
            if ($sample[3] -and $sample[1] -gt 0 -and $sample[1] -lt 1.49) { $midA = $true }
            if ($sample[4] -and $sample[2] -gt 0 -and $sample[2] -lt 3.49) { $midB = $true }
            if ($dispel -and ([math]::Abs($sample[2] - 3.5) -ge .001 -or $sample[4])) { throw 'selective dispel disturbed sibling' }
        }
        if (!$midA -or $loss[-1][1] -ne 0) { throw 'missing A descent' }
        if ($dispel) {
            Require-Flag $Record 'diceInstalled' $true
            if ((Number $Record 'forced') -lt 1) { throw 'missing dispel roll' }
            $attempts = Get-SpellArray $Record 'attempts'
            $rule = $attempts[-1].boundRule
            Require-Flag $rule 'resolved' $true
            Require-Flag $rule 'success' $true
            if ($rule.target -cne $actors[0] -or $rule.initiator -cne $Record.caster -or (Number $rule 'instance') -ne $seen[$actors[0]].instance -or
                (Number $Record 'afterB') -ne $seen[$actors[1]].instance -or !$Record.barB) { throw 'wrong dispelled effect or sibling' }
        } else {
            Require-Flag $Record 'shortened' $true
            if (!$midB -or $loss[-1][2] -ne 0 -or (Number $Record 'afterB') -ne 0 -or $null -ne $Record.barB) { throw 'missing B descent' }
        }
    } catch { "Sprint 15 shared cast: $($_.Exception.Message)" }
}

# Read the numbers back from each Sprint 15 run. Missing/null data and strings
# that PowerShell could otherwise coerce to zero are not measurements.
# Codex round 3, R3-F3: the grounded Flight-disabled control of Q4. Each of its three moves is a player's ground click through
# the game's pointer on the caster's own turn and arrives; its walked path, summed frame by frame, is nearly straight.
# Round 4: the stopping frame is witnessed, not inferred. Nothing moved or was debited between the press and the first frame
# sampled (that interval is unobserved), the debit on the moving frames matches the path walked (no excess before arrival,
# no route-distance discrepancy), and the debit on the frames after the last movement is the stopping frame's.
function Get-WalkerStopProblems($Record) {
    function Number($Row, [string] $Key) {
        $value = Get-RawProperty $Row $Key
        if (($value -isnot [int] -and $value -isnot [long] -and $value -isnot [single] -and $value -isnot [double] -and $value -isnot [decimal]) -or
            [double]::IsNaN($value) -or [double]::IsInfinity($value)) { throw "missing or invalid $Key" }
        return [double]$value
    }
    try {
        if ($null -eq $Record) { throw 'missing walker stop record' }
        if ((Get-RawProperty $Record 'flightActive') -ne $false) { throw 'Flight was not disabled' }
        $moves = @(Get-SpellItems $Record 'moves')
        if ($moves.Count -ne 3) { throw 'not three moves' }
        $over = $false
        foreach ($move in $moves) {
            if ([string](Get-RawProperty $move 'input') -cne 'player' -or
                [string](Get-RawProperty (Get-RawProperty $move 'hovered') 'handler') -cne 'ClickGroundHandler') { throw 'a move without the player''s ground click' }
            if ((Get-RawProperty $move 'stillTurn') -ne $true) { throw 'a move off the caster''s turn' }
            if ((Number $move 'toGoal') -gt .3) { throw 'a move that did not arrive' }
            $walked = Number $move 'walked'
            $path = Number $move 'path'
            if ($walked -le 1 -or $path -lt $walked - .001) { throw 'a move that did not walk, or a path shorter than its displacement' }
            if ($path - $walked -gt .05) { throw 'a bent route: its extra distance is not a stopping frame' }
            if ([math]::Abs((Number $move 'overPath') - ((Number $move 'charged') - $path)) -gt .001) { throw 'the charge over the path does not match its parts' }
            $unobserved = Get-RawProperty $move 'unobserved'
            if ((Number $unobserved 'moved') -gt .01 -or [math]::Abs((Number $unobserved 'debit')) -gt .001) { throw 'movement or debit between the press and the first sample (an unobserved interval)' }
            $routeDebit = Number $move 'routeDebit'
            $stopDebit = Number $move 'stopDebit'
            $lateDebit = Number $move 'lateDebit'
            if ([math]::Abs($routeDebit + $stopDebit + $lateDebit - (Number $move 'charged')) -gt .002) { throw 'the route, stop and later debits do not add up to the charge' }
            if ($lateDebit -gt .001) { throw 'a debit later in the settling than the stop (not the stopping frame)' }
            if ([math]::Abs($routeDebit - $path) -gt .002) { throw 'the debit while moving differs from the path walked (an excess before arrival or a route-distance discrepancy)' }
            # Round 5: the same move is charged over its path, and that excess is the stop's.
            $overPath = Number $move 'overPath'
            if ($overPath -gt .005 -and $stopDebit -ge $overPath - .002) { $over = $true }
        }
        if (-not $over) { throw 'no debit on a stopping frame' }
    } catch { "Walker stop: $($_.Exception.Message)" }
}

# Pro F1 (2026-12-28), s18-walk-owner-open: the walk Flight holds as the player's when a delayed return replaces it, with the
# pilot and destination controls off. A second plain click B during walk A: if the game made B the running move (a player's,
# not forced, nothing queued, on the same turn), Flight tracks B; if the game kept A, the click transfers nothing and Flight
# still tracks A. The arch's descent: one descent and no landing, the same walk going on lower after it, and Flight still
# tracking that walk. Either way the return replaces exactly the tracked walk and is judged as the native samples are (the
# hold, the retirement, the first move's direction, the commit's terms, one settlement or, expired, the walk resumed with no
# order, roll or debit). A descent sample whose fight never reached the flyer's turn is the harness's "not shown".
function Get-WalkOwnerProblems($Record) {
    # Its own reader, as Assert-FormationTake's (the movement verifier's is local to it); Assert-NativeOutboundHold uses it too.
    function Read-FlightNumber($Row, [string] $Key) {
        $value = Get-RawProperty $Row $Key
        if (($value -isnot [int] -and $value -isnot [long] -and $value -isnot [single] -and $value -isnot [double] -and $value -isnot [decimal]) -or
            [double]::IsNaN($value) -or [double]::IsInfinity($value)) { throw "missing or invalid $Key" }
        return [double]$value
    }
    if ($null -eq $Record) { return @('Walk owner: missing record') }
    $problems = @()
    foreach ($path in 'second', 'descent') {
        $part = Get-RawProperty $Record $path
        foreach ($name in 'inTime', 'late') {
            try {
                $r = Get-RawProperty $part $name
                if ($path -eq 'descent' -and $null -eq $r) {
                    $setup = Get-RawProperty $part ($name + 'Setup')
                    if ($null -ne $setup -and (Get-RawProperty $setup 'ready') -eq $false) { continue }
                }
                if ($null -eq $r) { throw 'sample missing' }
                $expired = $name -ne 'inTime'
                foreach ($flag in 'shown', 'oldActive', 'revised', 'sameTurn') {
                    $value = Get-RawProperty $r $flag
                    if ($value -isnot [bool] -or -not $value) { throw "missing $flag" }
                }
                if ($path -eq 'second') {
                    $b = Get-RawProperty $r 'secondClick'
                    $first = [string](Get-RawProperty $b 'first')
                    $second = [string](Get-RawProperty $b 'second')
                    $distinct = Get-RawProperty $b 'distinct'
                    if ($null -eq $b -or -not $first -or $first -ceq 'none' -or $distinct -isnot [bool] -or (Get-RawProperty $b 'firstPlayer') -ne $true -or
                        (Read-FlightNumber $b 'queue') -ne 0 -or (Get-RawProperty $b 'aiCommand') -ne $false -or (Get-RawProperty $b 'sameTurn') -ne $true -or
                        [string](Get-RawProperty $b 'trackedBefore') -cne ($first + ' current')) { throw 'second click not given over the tracked walk A' }
                    if ($distinct) {
                        if ((Get-RawProperty $b 'secondPlayer') -ne $true -or (Get-RawProperty $b 'secondForced') -ne $false -or (Get-RawProperty $b 'firstFinished') -ne $true -or
                            [string](Get-RawProperty $b 'trackedLater') -cne ($second + ' current')) { throw 'the game made B current but Flight does not track it' }
                        $walkId = $second
                    } else {
                        if ($second -cne $first -or (Get-RawProperty $b 'firstFinished') -ne $false -or [string](Get-RawProperty $b 'trackedAfter') -cne ($first + ' current') -or
                            [string](Get-RawProperty $b 'trackedLater') -cne ($first + ' current')) { throw 'the game kept A but the click changed what Flight tracks' }
                        $walkId = $first
                    }
                    $heightBefore = Read-FlightNumber $r 'heightAtStart'
                    # Codex R9-F2: the climbing return's own geometry, as the Wings turn's native samples (0.5 m to 1.5 m, at least
                    # 1 m along the outbound and 1 m short of the old endpoint; in time, the walk plus the climb's 2 m extra within
                    # 0.2 m of the displayed quote).
                    if ((Read-FlightNumber $r 'outbound') -lt 1 -or (Read-FlightNumber $r 'shortOfOld') -lt 1 -or [math]::Abs($heightBefore - .5) -gt .001 -or
                        [math]::Abs((Read-FlightNumber $r 'target') - 1.5) -gt .001 -or (Read-FlightNumber $r 'first') -le 2 -or
                        (Read-FlightNumber $r 'approved') -le (Read-FlightNumber $r 'first') + .001) { throw 'not the climbing return from 0.5 m to 1.5 m' }
                    if (!$expired -and [math]::Abs((Read-FlightNumber $r 'returnWalk') + 2 - (Read-FlightNumber $r 'approved')) -gt .2) { throw 'the climbing return''s walk and climb do not make its quote' }
                } else {
                    $h = Get-RawProperty $r 'descentHold'
                    $walkId = [string](Get-RawProperty $h 'walk')
                    $high = Read-FlightNumber $h 'heightAtHold'
                    $heightBefore = Read-FlightNumber $h 'heightAfter'
                    if ($null -eq $h -or -not $walkId -or $walkId -ceq 'none' -or (Read-FlightNumber $h 'descents') -ne 1 -or (Read-FlightNumber $h 'landings') -ne 0 -or
                        (Get-RawProperty $h 'sameWalk') -ne $true -or (Get-RawProperty $h 'sameTurn') -ne $true -or (Read-FlightNumber $h 'resumedBy') -lt .15 -or
                        $heightBefore -lt .499 -or $heightBefore -gt $high - .1) { throw 'the walk was not held for a descent and going on lower' }
                    if ([string](Get-RawProperty $h 'trackedAfter') -cne ($walkId + ' current')) { throw 'Flight no longer tracks the walk its descent adapted' }
                }
                if ([string](Get-RawProperty $r 'outboundCommand') -cne $walkId) { throw 'the return replaced another walk than the tracked one' }
                $commitment = Assert-NativeOutboundHold $r $name $expired
                $walk = Read-FlightNumber $r 'returnWalk'
                $paid = Read-FlightNumber $r 'charged'
                if ((Read-FlightNumber $r 'outboundLegs') -ne 0 -or (Read-FlightNumber $r 'beforeConfirm') -ne 0 -or (Read-FlightNumber $r 'earlyRolls') -ne 0 -or
                    (Read-FlightNumber $r 'rolls') -ne 0 -or (Read-FlightNumber $r 'returnFees') -ne 0 -or
                    (Read-FlightNumber $r.request 'delay') -lt 1 -or (Read-FlightNumber $r.request 'advance') -le .001 -or
                    (Read-FlightNumber $r.confirm 'delay') -lt 1 -or (Read-FlightNumber $r.confirm 'advance') -gt .001 -or
                    (!$expired -and ((Read-FlightNumber $r 'drift') -gt .001 -or [math]::Abs((Read-FlightNumber $r 'heldTime')) -gt .001 -or
                    [math]::Abs((Read-FlightNumber $r 'heldDebit')) -gt .001)) -or (Read-FlightNumber $r 'miss') -ge .5 -or
                    (Read-FlightNumber $r 'orders') -ne [int](!$expired) -or (Read-FlightNumber $r 'settlements') -ne [int](!$expired)) { throw 'unverified return' }
                if ($expired) {
                    if ((Read-FlightNumber $r 'answer') -le (Read-FlightNumber $r 'deadline') -or (Read-FlightNumber $r 'requests') -ne 1 -or
                        (Read-FlightNumber $r 'refusals') -ne 1 -or (Read-FlightNumber $r 'resumed') -lt .05 -or (Get-RawProperty $r 'resumeCommand') -ne $true -or
                        [math]::Abs((Read-FlightNumber $r 'height') - $heightBefore) -gt .001 -or [math]::Abs($paid - $walk) -gt .01) { throw 'the expired return changed course or charged Flight' }
                } elseif ([math]::Abs((Read-FlightNumber $r 'height') - (Read-FlightNumber $r 'target')) -gt .001 -or
                    $paid -gt $commitment + .001 -or $paid -lt $commitment - .01) { throw 'the in-time return was not charged what it committed' }
            } catch { $problems += "Walk owner $path ${name}: $($_.Exception.Message)" }
        }
    }
    $problems
}

# Pro F1 (2026-12-28): one native-outbound return sample's hold, decision and commitment (the s15 Wings turn's in time, late
# and untaken samples, and s18-walk-owner's): the sampled frames and the product's own events from before the hold, the
# retirement of the very outbound, the first move's direction, an expiry that never commits, and the in-time commit's terms
# allowed by the last offer. Returns the in-time commitment's cost (null for an expired click); throws on the first failure.
function Assert-NativeOutboundHold($r, [string] $name, [bool] $expired) {
    # Sprint 18 (R1-F11): the sampled frames from before the hold. While the product's confirmation is pending
    # the flyer neither moves nor is charged; a late or untaken click then resumes the very outbound command
    # (no other command ever runs), and an in-time one moves under the new order.
    $frames = Get-SpellArray $r 'handoffFrames'
    if ($null -eq $frames -or $frames.Count -lt 3) { throw "native outbound $name handoff frames missing" }
    # Codex R2 (R1-F11): the hold runs from the first frame the review holds the outbound (column 9; records
    # before it: the first confirming-click frame still pending) to the last frame held or pending after it. The
    # first click's own route search is pending without a hold, and the outbound goes on meanwhile.
    $holdStart = -1
    for ($k = 0; $k -lt $frames.Count -and $holdStart -lt 0; $k++) {
        if (($frames[$k].Count -ge 10 -and $frames[$k][9] -eq $true) -or ($frames[$k].Count -lt 10 -and $frames[$k][1] -cne 'review' -and $frames[$k][8] -eq $true)) { $holdStart = $k }
    }
    $pendingRows = @()
    if ($holdStart -ge 0) {
        $holdEnd = $holdStart
        for ($k = $holdStart; $k -lt $frames.Count; $k++) { if ($frames[$k][8] -eq $true -or ($frames[$k].Count -ge 10 -and $frames[$k][9] -eq $true)) { $holdEnd = $k } }
        $pendingRows = @($frames[$holdStart..$holdEnd])
    }
    if ($pendingRows.Count -lt 2) { throw "native outbound $name never pending" }
    # Codex R2 (R1-F11): the product's own events, in order, from before the first click. From the first event that
    # shows the review's hold or the pending confirmation to the decision (expiry or cancellation for a late or
    # untaken click, the commit for an in-time one) no movement tick moves the flyer and the turn's movement and
    # balance stay as they were; the first tick that moves it after the decision is the outbound's (expired) or the
    # committed order's (in time).
    $outboundId = [string](Get-RawProperty $r 'outboundCommand')
    # Codex R3: an expiry is the product's own expiry event, not any cancellation; an in-time click retires the running
    # outbound before its commit.
    $hold = Get-FlightHandoffHold (Get-SpellArray $r 'handoffEvents') ([string](Get-RawProperty $r 'unitId')) $(if ($expired) { '^expired$' } else { '^commit ' })
    if ($null -eq $hold) { throw "native outbound $name hold or decision not traced" }
    # Pro F2 (2026-12-28): an expired click never commits a return.
    $trace = Get-SpellArray $r 'handoffEvents'
    if ($expired -and $null -ne $trace -and @($trace -match '\|commit ').Count -ne 0) { throw "expired $name committed a return (events)" }
    if (!$expired -and -not $hold.Retired) { throw "native outbound $name did not retire the outbound before its commit (events)" }
    # Codex R4 (R1-F11): the last outbound tick, every tick held in the hold and the retirement name the very outbound
    # command recorded at the click; an in-time retirement stopped its agent.
    if (-not $outboundId -or $hold.BaselineCommand -cne $outboundId -or @($hold.HeldCommands | Where-Object { $_ -cne $outboundId }).Count -ne 0 -or
        (!$expired -and ($hold.RetiredCommand -cne $outboundId -or -not $hold.RetireStopped))) { throw "native outbound $name held or retired another command (events)" }
    # Codex R5: after an in-time commit the first move goes back toward home, after an expiry onward along the outbound.
    if ($null -eq $hold.ResumeAlong -or ($expired -and $hold.ResumeAlong -le 0) -or (!$expired -and $hold.ResumeAlong -ge 0)) { throw "native outbound $name first move after the decision went the wrong way (events)" }
    # The in-time click's order is the one its own commit event names (that event ends the hold).
    $committedMove = if ($expired) { $outboundId } else { Get-FlightCommittedField ($hold.Decision -replace '^commit ', '') 'move' }
    if (-not $hold.Still) { throw "native outbound $name moved or was charged during its hold (events)" }
    if (-not $outboundId -or -not $committedMove -or $hold.ResumedBy -cne $committedMove) { throw "native outbound $name resumed under another command (events)" }
    for ($k = 1; $k -lt $pendingRows.Count; $k++) {
        if ([math]::Abs([double]$pendingRows[$k][2] - [double]$pendingRows[0][2]) -gt .001 -or
            [math]::Abs([double]$pendingRows[$k][4] - [double]$pendingRows[0][4]) -gt .001) { throw "native outbound $name moved or was charged while held" }
    }
    $lastPending = $holdEnd
    $resumed = $null
    for ($k = $lastPending + 1; $k -lt $frames.Count; $k++) {
        if ([math]::Abs([double]$frames[$k][2] - [double]$pendingRows[-1][2]) -gt .005) { $resumed = $frames[$k]; break }
    }
    if ($null -eq $resumed) { throw "native outbound $name never moved after its hold" }
    if ($expired -and ([string]$resumed[6] -cne 'outbound' -or @($frames | Where-Object { ([string]$_[6]).StartsWith('new#') }).Count -ne 0)) {
        throw "expired $name resumed another command"
    }
    if (!$expired -and -not ([string]$resumed[6]).StartsWith('new#')) { throw "in-time $name moved under the old command after its hold" }
    $price = Read-FlightNumber $r 'approved'
    $commitment = $null
    # Pro F2 (2026-12-28): the in-time return's price and check are its commit event's, allowed by the last offer (the
    # preview, to its 4-decimal rounding; a cheaper revalidation is lawful) and with no check, the pilot being off.
    if (!$expired) {
        $terms = Read-FlightCommittedTerms ($hold.Decision -replace '^commit ', '')
        if ($null -eq $terms) { throw "in-time $name committed terms missing or invalid" }
        if ($terms.Cost -gt $price + .0001 -or $terms.Dc -ne -1) { throw "in-time $name committed terms the last offer did not allow" }
        $commitment = $terms.Cost
    }
    return $commitment
}

# Codex R2 (R1-F9): one field of the product's committed-order record ("cost=..|dc=..|frame=..|unit=..|serial=..|speed=..|move=..").
function Get-FlightCommittedField([string] $Committed, [string] $Name) {
    if (-not $Committed) { return $null }
    foreach ($part in $Committed -split '\|') { if ($part.StartsWith($Name + '=')) { return $part.Substring($Name.Length + 1) } }
    return $null
}

# Pro F2 (2026-12-28): the committed order's own price and check, from its commit record: a finite, non-negative cost and a
# whole DC or the explicit "none" (-1). Null when either is missing or invalid.
function Read-FlightCommittedTerms([string] $Committed) {
    $cost = 0.0
    $text = Get-FlightCommittedField $Committed 'cost'
    $dcText = Get-FlightCommittedField $Committed 'dc'
    if (-not $text -or -not [double]::TryParse($text, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref] $cost) -or
        [double]::IsNaN($cost) -or [double]::IsInfinity($cost) -or $cost -lt 0) { return $null }
    $dc = -1
    if ($dcText -cne 'none' -and (-not $dcText -or $dcText -notmatch '^\d{1,3}$' -or -not [int]::TryParse($dcText, [ref] $dc))) { return $null }
    [pscustomobject]@{ Cost = $cost; Dc = $dc }
}

# Codex R2/R3 (R1-F11): the hold in the product's ordered handoff events ("seq|frame|unit|timeMoved|remaining|what") for one
# unit. The hold starts at the first event that shows the review holding the move (the first click's own route search is
# pending without a hold, and the outbound goes on meanwhile) and ends at the first later event matching $Decision. Its
# baseline is the last movement tick that ended before the hold (the last outbound tick): Still means that no event from
# the hold's start to the decision shows the flyer more than 1 mm from that tick's end or the turn's movement and balance
# changed from it, so motion or a debit at the review's entry counts. Retired: a retirement of a running native walk
# ("retire native=1") between the hold's start and the decision. ResumedBy: the command of the first tick after the decision
# that moved the flyer more than 5 mm. Null when no hold, baseline or decision is traced. With -AnyStart (an approval's
# commit event): the hold starts at the first event, and the origin is where the first tick after the decision began.
function Get-FlightHandoffHold($Events, [string] $UnitId, [string] $Decision, [switch] $AnyStart) {
    if ($null -eq $Events -or -not $UnitId) { return $null }
    $rows = @()
    foreach ($event in $Events) {
        $parts = ([string]$event) -split '\|', 6
        if ($parts.Count -eq 6 -and $parts[2] -ceq $UnitId) { $rows += ,$parts }
    }
    function At($what) {
        if ($what -match ' at=(-?[0-9.]+),(-?[0-9.]+)') { return @([double]$Matches[1], [double]$Matches[2]) }
        return $null
    }
    function Off($here, $origin) { return [math]::Sqrt([math]::Pow($here[0] - $origin[0], 2) + [math]::Pow($here[1] - $origin[1], 2)) }
    $start = -1
    for ($i = 0; $i -lt $rows.Count; $i++) {
        if ($AnyStart -or $rows[$i][5] -match '^held ' -or $rows[$i][5] -match ' review=1') { $start = $i; break }
    }
    if ($start -lt 0) { return $null }
    $end = -1
    for ($i = $start; $i -lt $rows.Count; $i++) { if ($rows[$i][5] -match $Decision) { $end = $i; break } }
    if ($end -lt 0) { return $null }
    $origin = $null
    $baseline = $null
    if ($AnyStart) {
        for ($i = $end + 1; $i -lt $rows.Count -and $null -eq $origin; $i++) { if ($rows[$i][5] -match '^tick-begin ') { $origin = At $rows[$i][5] } }
    } else {
        for ($i = $start - 1; $i -ge 0 -and $null -eq $baseline; $i--) { if ($rows[$i][5] -match '^tick-end ') { $baseline = $rows[$i] } }
        if ($null -ne $baseline) { $origin = At $baseline[5] }
    }
    if ($null -eq $origin) { return $null }
    $still = $true
    $retired = $false
    $retiredCommand = $null
    $retireStopped = $false
    $heldCommands = @()
    for ($i = $start; $i -le $end; $i++) {
        if ($null -ne $baseline -and ($rows[$i][3] -cne $baseline[3] -or $rows[$i][4] -cne $baseline[4])) { $still = $false }
        $here = At $rows[$i][5]
        if ($null -ne $here -and (Off $here $origin) -gt .001) { $still = $false }
        if ($rows[$i][5] -match '^(held|tick-begin|tick-end) cmd=(\S+)') { $heldCommands += $Matches[2] }
        if ($rows[$i][5] -match '^retire native=1') {
            $retired = $true
            if ($rows[$i][5] -match ' cmd=(\S+)') { $retiredCommand = $Matches[1] }
            # Codex R5: 'stopped' is the stop request; the observed outcome is the agent no longer moving after it.
            $retireStopped = $rows[$i][5] -match ' stopped=1' -and $rows[$i][5] -match ' moving=0'
        }
    }
    $baselineCommand = if ($null -ne $baseline -and $baseline[5] -match '^tick-end cmd=(\S+)') { $Matches[1] } else { $null }
    $resumedBy = $null
    $resumedAt = $null
    for ($i = $end + 1; $i -lt $rows.Count -and $null -eq $resumedBy; $i++) {
        $here = At $rows[$i][5]
        if ($rows[$i][5] -match '^tick-end cmd=(\S+)' -and $null -ne $here -and (Off $here $origin) -gt .005) { $resumedBy = $Matches[1]; $resumedAt = $here }
    }
    # Codex R5: the outbound's own heading, from its last two tick ends before the hold, and the sign of the first move after
    # the decision along it (+ onward, - back), so an outward carry-over is told from progress home.
    $resumeAlong = $null
    if ($null -ne $baseline -and $null -ne $resumedAt) {
        $earlier = $null
        $baselineIndex = [array]::IndexOf($rows, $baseline)
        for ($i = $baselineIndex - 1; $i -ge 0 -and $null -eq $earlier; $i--) {
            if ($rows[$i][5] -match '^tick-end ') { $p = At $rows[$i][5]; if ($null -ne $p -and (Off $p $origin) -gt .005) { $earlier = $p } }
        }
        if ($null -ne $earlier) {
            $hx = $origin[0] - $earlier[0]; $hz = $origin[1] - $earlier[1]; $hl = [math]::Sqrt($hx * $hx + $hz * $hz)
            $resumeAlong = (($resumedAt[0] - $origin[0]) * $hx + ($resumedAt[1] - $origin[1]) * $hz) / $hl
        }
    }
    return [pscustomobject]@{ Still = $still; Retired = $retired; RetiredCommand = $retiredCommand; RetireStopped = $retireStopped; BaselineCommand = $baselineCommand
        HeldCommands = $heldCommands; ResumedBy = $resumedBy; ResumeAlong = $resumeAlong; Start = $start; End = $end; Decision = $rows[$end][5] }
}

# Codex R3 (R1-F8): the moving selection through individual Stop and landing (FormationTake), for s15- and s18-formation-open.
function Assert-FormationTake($Record) {
    function Read-FlightNumber($Row, [string] $Key) {
        $value = Get-RawProperty $Row $Key
        if (($value -isnot [int] -and $value -isnot [long] -and $value -isnot [single] -and $value -isnot [double] -and $value -isnot [decimal]) -or
            [double]::IsNaN($value) -or [double]::IsInfinity($value)) { throw "missing or invalid $Key" }
        return [double]$value
    }
    $take = Get-RawProperty $Record 'take'
    $trail = Get-SpellArray $take 'trail'
    $phases = 'moving','selected','level','reverse','diagonal','redirect','single','stop','hover','land'
    if ($take.movingAtPress -isnot [bool] -or !$take.movingAtPress -or $take.pendingAfterDrag -isnot [bool] -or $take.pendingAfterDrag -or
        (Read-FlightNumber $take 'pressOrders') -ne 0 -or (Read-FlightNumber $take 'heldOrders') -ne 0) { throw 'selection started stationary or issued movement' }
    if ($take.box -isnot [bool] -or !$take.box -or (Read-FlightNumber $take 'dragOrders') -ne 0 -or
        (Read-FlightNumber $take 'bytes') -le 0 -or $null -eq $trail -or $trail.Count -ne $phases.Count) { throw 'missing party take' }
    $actors = @($Record.wings,$Record.recipient,$Record.caster)
    $previous = -1
    $previousClip = -1
    $orderStart = Read-FlightNumber $trail[0] 'orders'
    $wingsHeights = @()
    $spellHeights = @()
    for ($k=0; $k -lt $phases.Count; $k++) {
        $stage = $trail[$k]
        $frame = Read-FlightNumber $stage 'frame'
        $film = Read-FlightNumber $stage 'clip'
        $add = @(0,0,2,4,6,8,8,9,9,9)[$k]
        if ($stage.stage -cne $phases[$k] -or $frame -le $previous -or $film -le $previousClip -or
            $film -gt (Read-FlightNumber $take 'frames') -or (Read-FlightNumber $stage 'orders') -ne ($orderStart + $add)) {
            throw "wrong party sequence at $k"
        }
        $previous = $frame
        $previousClip = $film
        $selected = Get-SpellArray $stage 'selected'
        $members = Get-SpellArray $stage 'positions'
        if (!$selected -or $selected -cnotcontains $actors[0] -or $null -eq $members -or $members.Count -ne 3) { throw 'missing member' }
        if ($k -ge 1 -and $k -le 5) {
            if ($selected -cnotcontains $actors[1] -or $selected -cnotcontains $actors[2]) { throw 'box selection changed' }
        } elseif ($selected.Count -ne 1) { throw 'wrong individual selection' }
        for ($u=0; $u -lt 3; $u++) {
            $member = $members[$u]
            $height = Read-FlightNumber $member 'height'
            if ($member.id -cne $actors[$u]) { throw 'swapped actors' }
            if ($u -eq 2 -or ($u -eq 0 -and $k -eq 9)) {
                if ($height -ne 0 -or $null -ne $member.owner) { throw 'not grounded' }
            } elseif ($height -lt .5 -or [math]::Abs((Read-FlightNumber $member 'owner') - $height) -ge .001) { throw 'height ownership' }
            if ($k -eq 2 -or ($k -eq 1 -and $u -eq 0)) {
                $earlier = $trail[$k-1].positions[$u]
                $dx = (Read-FlightNumber $member 'x') - (Read-FlightNumber $earlier 'x')
                $dz = (Read-FlightNumber $member 'z') - (Read-FlightNumber $earlier 'z')
                if ($dx*$dx + $dz*$dz -le .04) { throw 'stationary member' }
            }
        }
        $wingsHeights += $members[0].height
        $spellHeights += $members[1].height
        if ($k -lt 4 -and ([math]::Abs($wingsHeights[$k]-1.37) -ge .01 -or [math]::Abs($spellHeights[$k]-3.5) -ge .01)) { throw 'lost level height' }
        if ($k -ge 2 -and $k -le 5 -and (Read-FlightNumber $stage 'legs') -ne 2) { throw 'early arrival or lost leg' }
    }
    if ($wingsHeights[4] -le 1.37 -or $wingsHeights[4] -ge 2.65 -or $spellHeights[4] -ge 3.5 -or $spellHeights[4] -le 2.65 -or
        [math]::Abs($wingsHeights[5]-$wingsHeights[6]) -ge .01 -or
        $wingsHeights[7] -le $wingsHeights[6] -or $wingsHeights[7] -ge 5.65 -or
        [math]::Abs($wingsHeights[7]-$wingsHeights[8]) -ge .001 -or
        [math]::Abs($spellHeights[5]-$spellHeights[9]) -ge .01) { throw 'wrong change of course, Stop or landing' }
}

function Get-DirectMovementProblems([string] $Scenario, $Record) {
    function Read-FlightNumber($Row, [string] $Key) {
        $value = Get-RawProperty $Row $Key
        if (($value -isnot [int] -and $value -isnot [long] -and $value -isnot [single] -and $value -isnot [double] -and $value -isnot [decimal]) -or
            [double]::IsNaN($value) -or [double]::IsInfinity($value)) { throw "missing or invalid $Key" }
        return [double]$value
    }
    function Test-FlightFrameRange($Rows, [double] $From, [double] $To) {
        if ($null -eq $Rows -or $Rows.Count -lt 2) { return $false }
        $frame = -1
        $middle = $false
        foreach ($r in $Rows) {
            $h = Read-FlightNumber $r 'height'
            $next = Read-FlightNumber $r 'frame'
            if ($next -le $frame -or (Read-FlightNumber $r 'drift') -gt .05 -or
                [math]::Abs((Read-FlightNumber $r 'view') - (Read-FlightNumber $r 'entity')) -ge .01) { return $false }
            if ($h -gt .01 -and [math]::Abs((Read-FlightNumber $r 'owner') - $h) -gt .001) { return $false }
            if ($h -gt [math]::Min($From,$To) + .01 -and $h -lt [math]::Max($From,$To) - .01) { $middle = $true }
            $frame = $next
        }
        return $middle
    }
    function Assert-OppositeEdits([bool] $Pad) {
        $edits = Get-SpellArray $Record 'opposite'
        if ($null -eq $edits -or $edits.Count -ne 2) { throw 'missing opposite edits' }
        for ($i = 0; $i -lt 2; $i++) {
            $r = $edits[$i]
            $from = @(2,4)[$i]
            $sign = @(1,-1)[$i]
            $rate = @(2,1)[$i]
            $back = @(1,2)[$i]
            $shown = Read-FlightNumber $r 'shown'
            $held = Read-FlightNumber $r 'held'
            $target = Read-FlightNumber $r 'target'
            $route = Read-FlightNumber $r 'route'
            $offer = Read-FlightNumber $r 'approved'
            $paid = Read-FlightNumber $r 'paid'
            $walk = Read-FlightNumber $r 'walk'
            foreach ($key in 'allowed','revised','sameFlight','sameTurn','landed','pilot','destination') {
                $flag = Get-RawProperty $r $key
                $expected = $key -ne 'pilot' -and ($key -ne 'destination' -or $Pad)
                if ($flag -isnot [bool] -or $flag -ne $expected) { throw "wrong opposite edit $key" }
            }
            if ($r.owner -cne 'RiseOrDescent' -or (Read-FlightNumber $r 'turn') -lt 0 -or
                (Read-FlightNumber $r 'from') -ne $from -or [math]::Abs((Read-FlightNumber $r 'outTarget') + $from - 6) -gt .001 -or
                (Read-FlightNumber $r 'frame') -ge (Read-FlightNumber $r 'revisedFrame') -or
                $sign*($shown-$from) -le .5 -or $sign*($held-$shown) -le .001 -or $sign*($held-$from) -ge 2 -or
                $sign*($shown-$target) -le .5 -or [math]::Abs($route+$back*$sign*($shown-$target)-(Read-FlightNumber $r 'first')) -gt .005 -or
                $offer -le $r.first+.001 -or [math]::Abs($route+$back*$sign*($held-$target)-$offer) -gt .005 -or
                [math]::Abs((Read-FlightNumber $r 'partial')-$rate*$sign*($held-$from)) -gt .01 -or
                (Read-FlightNumber $r 'readTime') -lt .19 -or [math]::Abs((Read-FlightNumber $r 'confirmed')-$held) -gt .001 -or
                [math]::Abs((Read-FlightNumber $r 'heldDebit')) -gt .001 -or (Read-FlightNumber $r 'earlySettlements') -ne 0 -or
                (Read-FlightNumber $r 'handoffCount') -ne 1 -or (Read-FlightNumber $r 'settlements') -ne 2 -or
                (Read-FlightNumber $r 'orders') -ne 2 -or (Read-FlightNumber $r 'rolls') -ne 0 -or
                [math]::Abs((Read-FlightNumber $r 'height')-$target) -gt .001 -or (Read-FlightNumber $r 'miss') -ge .5 -or
                $paid -gt $offer+.001 -or $paid -lt $offer-.01) { throw 'unreconciled opposite edit' }
            if ($Pad) {
                if ($r.input -cne 'D-pad' -or $route -ne 0 -or [math]::Abs($walk) -gt .001) { throw 'unexpected D-pad route' }
            } elseif ($r.input -cne 'Ctrl' -or [math]::Abs($target-$from) -gt .001 -or [math]::Abs($route-3) -gt .2 -or
                [math]::Abs($route-$walk) -gt .2 -or (Read-FlightNumber $r.request 'delay') -lt 1 -or
                (Read-FlightNumber $r.confirm 'delay') -lt 1) { throw 'missing delayed Ctrl reversal' }
        }
    }
    try {
        if ($Scenario -ceq 's15-pad-open') {
            Assert-OppositeEdits $true
            if ($Record.tier -cne 'injected-rewired-action-read' -or $null -ne $Record.hook -or (Read-FlightNumber $Record 'bytes') -le 0) { throw 'missing gamepad recording' }
            foreach ($mode in 'off','on') {
                $cell = Get-RawProperty $Record $mode
                $enabled = $mode -ceq 'on'
                $target = if ($enabled) { 2.47 } else { 2.37 }
                if ($cell.destination -isnot [bool] -or $cell.destination -ne $enabled -or $cell.open -isnot [bool] -or !$cell.open -or
                    $cell.closed -isnot [bool] -or !$cell.closed -or (Read-FlightNumber $cell 'legs') -ne 0 -or
                    (Read-FlightNumber $cell 'orders') -ne [int]$enabled -or (Read-FlightNumber $cell 'requests') -ne 0 -or
                    (Read-FlightNumber $cell 'verticalMoves') -ne 0) { throw "incorrect gamepad routing $mode" }
                $expected = @{ planned=.5; risen=.5; initial=1.37; before=1.37; target=$target; arrived=$target; final=0 }
                foreach ($key in $expected.Keys) {
                    if ([math]::Abs((Read-FlightNumber $cell $key)-$expected[$key]) -ge .001) { throw "incorrect gamepad $key" }
                }
                if (!(Test-FlightFrameRange (Get-SpellArray $cell 'rise') 0 .5) -or
                    !(Test-FlightFrameRange (Get-SpellArray $cell 'climb') 1.37 $target) -or
                    !(Test-FlightFrameRange (Get-SpellArray $cell 'landing') $target 0)) { throw 'no controller transition' }
                if (!$enabled) { continue }
                if ((Read-FlightNumber $cell 'sweep') -ne 0 -or (Read-FlightNumber $cell 'stationary') -ne 1 -or
                    (Read-FlightNumber $cell 'reads') -le 1 -or $cell.preview -isnot [bool] -or !$cell.preview -or
                    (Read-FlightNumber $cell 'distance') -lt 3 -or (Read-FlightNumber $cell 'allOrders') -ne 2 -or
                    (Read-FlightNumber $cell 'allRequests') -ne 2 -or (Read-FlightNumber $cell 'miss') -lt 0 -or
                    (Read-FlightNumber $cell 'miss') -ge .5 -or (Read-FlightNumber $cell 'travel') -le 2 -or
                    (Read-FlightNumber $cell 'continuous') -ne 0 -or [math]::Abs((Read-FlightNumber $cell 'height')-$target) -ge .001) {
                    throw 'no level stick order or unexpected search'
                }
                foreach ($name in 'upLand','downLand') {
                    $trial = Get-RawProperty $cell $name
                    $at = Read-FlightNumber $trial.shown 'height'
                    $sign = if ($name -ceq 'upLand') { 1 } else { -1 }
                    $advance = $sign * ($at - 2.5)
                    foreach ($flag in 'open','launch','command','released') {
                        $value = Get-RawProperty $trial $flag
                        if ($value -isnot [bool] -or !$value) { throw "missing moving Land $flag" }
                    }
                    if ($advance -lt .3 -or $advance -ge .95 -or [math]::Abs((Read-FlightNumber $trial 'from') - 2.5) -gt .001 -or
                        (Read-FlightNumber $trial.press 'frame') -ne (Read-FlightNumber $trial.shown 'frame') + 1 -or
                        [math]::Abs((Read-FlightNumber $trial.press 'height') - $at) -gt .001 -or
                        (Read-FlightNumber $trial.end 'game') -le (Read-FlightNumber $trial.press 'game') -or
                        (Read-FlightNumber $trial.end 'height') -ne 0 -or
                        !(Test-FlightFrameRange (Get-SpellArray $trial 'path') $at 0)) { throw "no moving Land $name" }
                }
            }
            $trials = Get-SpellArray $Record.on 'redirects'
            if ($Record.on.delayInstalled -isnot [bool] -or !$Record.on.delayInstalled -or $null -eq $trials -or $trials.Count -ne 3) {
                throw 'missing moving controller trials'
            }
            for ($i = 0; $i -lt 3; $i++) {
                $r = $trials[$i]
                foreach ($flag in 'oldActive','displayed','finished') {
                    $v = Get-RawProperty $r $flag
                    if ($v -isnot [bool] -or !$v) { throw "missing moving stick $flag" }
                }
                $seconds = Read-FlightNumber $r 'seconds'
                $column = $i -eq 1
                $expected = if ($column) { 3.47 } else { 2.47 }
                # Sprint 18 (B): first green by 0.3 s, after the route window's 0.15 s dwell for the trials that search a route (the
                # column's D-pad height edit follows the flyer and searches none: it shows at once), while the old order still ran
                # with at least 1 m to go and the flyer moving; the continued movement (0.5 m) is read at the 0.4-0.5 s observation.
                $green = Get-RawProperty $r 'firstGreen'
                $greenShown = Get-RawProperty $green 'shown'
                $greenActive = Get-RawProperty $green 'oldActive'
                $greenMoving = Get-RawProperty $green 'moving'
                $observed = Read-FlightNumber $r 'observedAt'
                if ($null -eq $green -or $greenShown -isnot [bool] -or !$greenShown -or $greenActive -isnot [bool] -or !$greenActive -or
                    $greenMoving -isnot [bool] -or !$greenMoving -or [math]::Abs((Read-FlightNumber $green 'seconds') - $seconds) -gt .001 -or
                    (Read-FlightNumber $green 'oldMiss') -lt 1) { throw "bad moving stick first green $i" }
                # Codex R1-F6: the controlled timing observation at 0.20-0.30 s after release (one 40 ms frame of slack) and the
                # press: the preview still shown, the flyer still moving on the very command running at first green, the old
                # order's endpoint at least 1 m away, and at the timing observation already more than 0.5 m along.
                # Codex R2 (R1-F6): the same order owner (by identity) at all three, the flyer itself the one selected character,
                # the press observed inside the poll that read it, and the timing observation strictly inside 0.20-0.30 s.
                $oldCommand = Read-FlightNumber $r 'oldCommand'
                $ownerId = Read-FlightNumber $green 'ownerId'
                $flyerId = [string](Get-RawProperty $r 'flyerId')
                foreach ($obs in @((Get-RawProperty $r 'timing'), (Get-RawProperty $r 'press'))) {
                    $obsShown = Get-RawProperty $obs 'shown'
                    $obsMoving = Get-RawProperty $obs 'moving'
                    if ($null -eq $obs -or $obsShown -isnot [bool] -or !$obsShown -or $obsMoving -isnot [bool] -or !$obsMoving -or
                        (Read-FlightNumber $obs 'command') -ne $oldCommand -or (Read-FlightNumber $green 'command') -ne $oldCommand -or
                        $ownerId -eq 0 -or (Read-FlightNumber $obs 'ownerId') -ne $ownerId -or
                        (Read-FlightNumber $obs 'oldMiss') -lt 1 -or (Read-FlightNumber $obs 'selected') -ne 1 -or
                        -not $flyerId -or [string](Get-RawProperty $obs 'selectedId') -cne $flyerId) { throw "bad moving stick observation $i" }
                }
                if ((Read-FlightNumber $r 'pressReadFrame') -le 0 -or (Read-FlightNumber $r.press 'frame') -ne (Read-FlightNumber $r 'pressReadFrame')) { throw "moving stick press not observed at its poll $i" }
                # Codex R3 (R1-F6): the press as Flight's own pad poll consumed it, in that frame or the next: one consumption, the
                # flyer alone selected, the very command and order owner running at first green, its leg still running, approved.
                $consumed = ([string](Get-RawProperty $r 'padConfirm')) -split '\|'
                $readFrame = Read-FlightNumber $r 'pressReadFrame'
                if ($consumed.Count -ne 10 -or (Read-FlightNumber $r 'padConfirms') -ne 1 -or [int]$consumed[0] -lt $readFrame -or [int]$consumed[0] -gt $readFrame + 1 -or
                    $consumed[1] -cne $flyerId -or $consumed[2] -cne $flyerId -or [double]$consumed[3] -ne $oldCommand -or [double]$consumed[4] -ne $ownerId -or
                    $consumed[5] -cne '1' -or $consumed[9] -cne '1') { throw "moving stick press not consumed by Flight on the running order $i" }
                # Codex R4 (R1-F6): the target Flight approved at that poll is the one displayed and the one flown to; the trial stayed in
                # exploration (no turn, nothing charged), and the flyer's last movement tick ended where the trial says it ended.
                $consumedTarget = 0.0
                if (-not [double]::TryParse($consumed[6], [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref] $consumedTarget) -or
                    [math]::Abs($consumedTarget - (Read-FlightNumber $r 'target')) -gt .001 -or [math]::Abs($consumedTarget - (Read-FlightNumber $r 'height')) -gt .001) { throw "moving stick consumed another target $i" }
                if ($r.inCombatAtPress -isnot [bool] -or $r.inCombatAtPress -or $r.inCombatAtEnd -isnot [bool] -or $r.inCombatAtEnd) { throw "moving stick trial left exploration $i" }
                # Codex R5 (R1-F6): the spend itself: the price Flight consumed is zero (exploration), and no traced movement tick of the
                # trial carries a turn's movement or balance (no debit at any tick, Stop included).
                $consumedCost = -1.0
                if (-not [double]::TryParse($consumed[7], [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref] $consumedCost) -or $consumedCost -ne 0) { throw "moving stick consumed a price in exploration $i" }
                foreach ($tick in @(Get-SpellArray $r 'tickTrace' | ForEach-Object { $_ })) {
                    $fields = ([string]$tick) -split '\|', 6
                    if ($fields.Count -ne 6 -or $fields[3] -cne '-' -or $fields[4] -cne '-') { throw "moving stick tick carried a turn reading $i" }
                }
                # Codex R6 (R1-F6): the whole trial, every frame from before the old order's launch to its end: never in combat, no turn
                # under way (the only state in which movement is charged) and no settlement.
                $charge = Get-RawProperty $r 'charge'
                # Codex R7: the movement actually debited (Flight's own and the game's), not only the state it could be debited in.
                if ($null -eq $charge -or (Read-FlightNumber $charge 'frames') -lt 30 -or (Read-FlightNumber $charge 'readErrors') -ne 0 -or
                    (Read-FlightNumber $charge 'combatFrames') -ne 0 -or (Read-FlightNumber $charge 'turnFrames') -ne 0 -or (Read-FlightNumber $charge 'settlements') -ne 0 -or
                    [math]::Abs((Read-FlightNumber $charge 'flightDebitSeconds')) -gt 1e-6 -or (Read-FlightNumber $charge 'gameDebitSeconds') -gt 1e-6) { throw "moving stick trial charged or left exploration $i" }
                $finalAt = Get-SpellArray $r 'finalAt'
                $ticks = Get-SpellArray $r 'tickTrace'
                if ($null -eq $ticks) { $ticks = @() }
                $lastTick = $ticks | Where-Object { ([string]$_) -match '\|tick-end cmd=\S+ at=(-?[0-9.]+),(-?[0-9.]+)' } | Select-Object -Last 1
                if ($null -eq $finalAt -or $finalAt.Count -ne 2 -or $null -eq $lastTick -or ([string]$lastTick) -notmatch ' at=(-?[0-9.]+),(-?[0-9.]+)' -or
                    [math]::Sqrt([math]::Pow([double]$Matches[1] - [double]$finalAt[0], 2) + [math]::Pow([double]$Matches[2] - [double]$finalAt[1], 2)) -gt .05) { throw "moving stick final position not reconciled with its ticks $i" }
                if ($observed -lt .2 -or $observed -gt .3 -or [math]::Abs((Read-FlightNumber $r.timing 'seconds') - $observed) -gt .001 -or
                    (Read-FlightNumber $r.timing 'advance') -le .5) { throw "bad moving stick timing $i" }
                if ($r.action -cne @('reverse','column','stop')[$i] -or (!$column -and $seconds -lt .15) -or $seconds -lt 0 -or $seconds -gt .3 -or
                    (Read-FlightNumber $r 'sweep') -ne 0 -or (Read-FlightNumber $r 'requests') -ne [int](!$column) -or
                    (Read-FlightNumber $r 'oldMiss') -lt 1 -or
                    $r.owner -cne 'PendingLeg' -or (Read-FlightNumber $r 'movement') -le .5 -or
                    (Read-FlightNumber $r 'orders') -ne @(2,2,1)[$i] -or
                    [math]::Abs((Read-FlightNumber $r 'target') - $expected) -gt .001 -or
                    [math]::Abs((Read-FlightNumber $r 'height') - $expected) -gt .001) { throw "bad moving stick trial $i" }
                if ($column) {
                    # A mark following the moving flyer is read after the frame's movement tick (Codex R2, R1-F6): behind the flyer
                    # along its own measured step in that tick, by no more than that step plus 1 cm, and within 1 cm of its line.
                    $stepVector = Get-SpellArray $r 'columnStepVector'
                    $offsetVector = Get-SpellArray $r 'columnOffsetVector'
                    if ($null -eq $stepVector -or $null -eq $offsetVector -or $stepVector.Count -ne 2 -or $offsetVector.Count -ne 2) { throw 'vertical mark left behind' }
                    $sx = [double]$stepVector[0]; $sz = [double]$stepVector[1]; $ox = [double]$offsetVector[0]; $oz = [double]$offsetVector[1]
                    $length = [math]::Sqrt($sx * $sx + $sz * $sz)
                    if ($length -gt .5) { throw 'vertical mark left behind' }
                    if ($length -lt 1e-4) { if ([math]::Sqrt($ox * $ox + $oz * $oz) -gt .01) { throw 'vertical mark left behind' } }
                    else {
                        $along = ($ox * $sx + $oz * $sz) / $length
                        $lateral = [math]::Abs($ox * $sz - $oz * $sx) / $length
                        if ($along -lt -.01 -or $along -gt $length + .01 -or $lateral -gt .01) { throw 'vertical mark left behind' }
                    }
                } elseif ((Read-FlightNumber $r.reply 'delay') -lt 1 -or (Read-FlightNumber $r.reply 'advance') -le 0 -or
                    $r.reply.decidedHeld -isnot [bool] -or !$r.reply.decidedHeld -or
                    ($i -eq 2 -and ((Read-FlightNumber $r 'restFromStop') -lt 0 -or (Read-FlightNumber $r 'restFromStop') -gt .3 -or (Read-FlightNumber $r 'oldEndMiss') -lt 1)) -or
                    [math]::Abs((Read-FlightNumber $r 'markDrift')) -gt .001 -or
                    ($i -eq 0 -and [math]::Abs((Read-FlightNumber $r 'miss')) -ge .5) -or
                    ($i -eq 2 -and (Read-FlightNumber $r 'miss') -lt 1)) { throw 'missing delayed pad handoff or stale arrival' }
            }
            # Codex R5 (R1-F6): the cancel trial's own accounting: one Confirm and one order, the old order's own (the trial counts from
            # before it launches that order), none for the cancelled offer; the old order at its own point,
            # exploration throughout and no turn reading on any traced tick.
            $cancel = Get-RawProperty $Record.on 'cancel'
            if ($null -eq $cancel) { throw 'moving pad cancel missing' }
            $cancelCharge = Get-RawProperty $cancel 'charge'
            if ($null -eq $cancelCharge -or (Read-FlightNumber $cancelCharge 'frames') -lt 30 -or (Read-FlightNumber $cancelCharge 'readErrors') -ne 0 -or
                (Read-FlightNumber $cancelCharge 'combatFrames') -ne 0 -or (Read-FlightNumber $cancelCharge 'turnFrames') -ne 0 -or (Read-FlightNumber $cancelCharge 'settlements') -ne 0 -or
                [math]::Abs((Read-FlightNumber $cancelCharge 'flightDebitSeconds')) -gt 1e-6 -or (Read-FlightNumber $cancelCharge 'gameDebitSeconds') -gt 1e-6) { throw 'moving pad cancel charged or left exploration' }
            if ($true) {
                if ((Read-FlightNumber $cancel 'padConfirms') -ne 1 -or (Read-FlightNumber $cancel 'orders') -ne 1 -or (Read-FlightNumber $cancel 'oldMiss') -ge .5 -or
                    $cancel.inCombatAtEnd -isnot [bool] -or $cancel.inCombatAtEnd) { throw 'moving pad cancel acted or left exploration' }
                $cancelTicks = Get-SpellArray $cancel 'tickTrace'
                if ($null -eq $cancelTicks -or $cancelTicks.Count -eq 0) { throw 'moving pad cancel ticks missing' }
                foreach ($tick in $cancelTicks) {
                    $fields = ([string]$tick) -split '\|', 6
                    if ($fields.Count -ne 6 -or $fields[3] -cne '-' -or $fields[4] -cne '-') { throw 'moving pad cancel tick carried a turn reading' }
                }
            }
            $paidPad = Get-SpellArray $Record 'combat'
            if ($null -eq $paidPad -or $paidPad.Count -ne 2) { throw 'missing controller turns' }
            for ($i = 0; $i -lt 2; $i++) {
                $r = $paidPad[$i]
                foreach ($flag in 'launch','key','allowed','next','sameTurn','released','paused','pending') {
                    $value = Get-RawProperty $r $flag
                    $expected = $i -eq 1 -or $flag -notin @('paused','pending')
                    if ($value -isnot [bool] -or $value -ne $expected) { throw "bad combat pad $flag" }
                }
                # Sprint 18 (R1-F7): the game's own pause state at the shown frame and at the press, not only the request. A
                # requested pause the game did not hold is a failed setup, reported apart from movement under a held pause.
                foreach ($key in 'pausedAtShown','pausedAtPress') {
                    $observed = Get-RawProperty $r $key
                    if ($observed -isnot [bool]) { throw "combat pad $key missing" }
                    if ($observed -ne ($i -eq 1)) { throw $(if ($i -eq 1) { "combat pad pause not held by the game ($key)" } else { "combat pad paused unexpectedly ($key)" }) }
                }
                $shown = Read-FlightNumber $r 'shown'
                $top = Read-FlightNumber $r 'top'
                $press = Read-FlightNumber $r 'press'
                if ((Read-FlightNumber $r 'turn') -lt 0 -or $r.owner -cne 'RiseOrDescent' -or
                    (Read-FlightNumber $r 'originRadius') -lt 1 -or [math]::Abs((Read-FlightNumber $r 'offset')) -gt .05 -or
                    [math]::Abs((Read-FlightNumber $r 'column')) -gt .05 -or (Read-FlightNumber $r 'movement') -lt 0 -or
                    [math]::Abs((Read-FlightNumber $r 'start') - .5) -gt .001 -or $shown -le .5 -or $press -ge 1.5 -or
                    ($i -eq 0 -and $press -le $shown) -or ($i -eq 1 -and
                    ([math]::Abs((Read-FlightNumber $r 'drift')) -gt .001 -or [math]::Abs((Read-FlightNumber $r 'debit')) -gt .001)) -or
                    $top -le 1.5 -or [math]::Abs($top - (Read-FlightNumber $r 'target')) -gt .001 -or
                    [math]::Abs((Read-FlightNumber $r 'spent') - 2*($top-.5)) -gt .01 -or
                    (Read-FlightNumber $r 'orders') -ne 1 -or (Read-FlightNumber $r 'settlements') -ne 2 -or
                    (Read-FlightNumber $r 'rolls') -ne 0 -or !(Test-FlightFrameRange (Get-SpellArray $r 'path') $press $top)) {
                    throw 'controller vertical edit lost its origin or price'
                }
                $at = Read-FlightNumber $r.shownLand 'height'
                $delta = ($at - $top) * @(1,-1)[$i]
                $partial = $delta * @(2,1)[$i]
                if ($r.direction -cne @('up','down')[$i] -or $delta -lt .3 -or $delta -ge .95 -or
                    (Read-FlightNumber $r.pressLand 'frame') -ne (Read-FlightNumber $r.shownLand 'frame')+1 -or
                    [math]::Abs((Read-FlightNumber $r.pressLand 'height') - $at) -gt .001 -or
                    [math]::Abs((Read-FlightNumber $r 'preLandPaid') - $partial) -gt .01 -or
                    [math]::Abs((Read-FlightNumber $r 'totalPaid') - $partial - $at) -gt .01 -or
                    (Read-FlightNumber $r 'landSettlements') -ne 2 -or (Read-FlightNumber $r.end 'height') -ne 0 -or
                    # Sprint 18: in turn-based combat the game clock stands still during the acting turn (equal at press and end in
                    # every retained run since Sprint 17), so the landing's end is ordered by frame; its path shows the descent.
                    (Read-FlightNumber $r.end 'frame') -le (Read-FlightNumber $r.pressLand 'frame') -or
                    !(Test-FlightFrameRange (Get-SpellArray $r 'landing') $at 0)) { throw 'missing paid moving Y' }
            }
            return
        }
        if ($Scenario -cin @('s15-hover-write','s15-hover-read')) {
            $writer = $Scenario -ceq 's15-hover-write'
            $requests = if ($writer) { 1 } else { 0 }
            foreach ($key in 'prepared','requests') { if ((Read-FlightNumber $Record $key) -ne $requests) { throw "wrong $key" } }
            if ((Read-FlightNumber $Record 'denied') -ne 0) { throw 'unexpected save attempt' }
            $names = if ($writer) { 'before','after' } else { 'first','idle' }
            $saved = $null
            foreach ($name in $names) {
                $snapshot = Get-RawProperty $Record $name
                $height = Read-FlightNumber $snapshot 'owned'
                $bits = [BitConverter]::ToInt32([BitConverter]::GetBytes([single]$height),0)
                if (!$snapshot.unit -or $snapshot.active -cne 'BuffWingsDraconicRed' -or
                    [math]::Abs($height-1.37) -ge .001 -or [math]::Abs((Read-FlightNumber $snapshot 'carrier')-$height) -ge .001 -or
                    (Read-FlightNumber $snapshot 'heightBits') -ne $bits -or
                    ($saved -and ($saved.unit -cne $snapshot.unit -or $saved.heightBits -ne $bits))) { throw "unstable fractional hover $name" }
                $saved = $snapshot
            }
            $steps = if ($writer) { 'fraction' } else { 'high','low' }
            foreach ($step in $steps) {
                $order = Get-RawProperty $Record $step
                # Since Sprint 16 the reader's low order starts at the planned course's passage height (Pro review R22).
                $from = if ($step -ceq 'low') { Read-FlightNumber (Get-RawProperty $Record 'blocked') 'height' } else { @{ fraction=.5; high=1.37 }[$step] }
                $to = @{ fraction=1.37; high=5.5; low=.5 }[$step]
                if ((Read-FlightNumber $order 'orders') -ne 1 -or (Read-FlightNumber $order 'searches') -ne 0 -or
                    [math]::Abs((Read-FlightNumber $order 'from')-$from) -ge .001 -or
                    [math]::Abs((Read-FlightNumber $order 'target')-$to) -ge .001 -or [math]::Abs((Read-FlightNumber $order 'end')-$to) -ge .001 -or
                    !(Test-FlightFrameRange (Get-SpellArray $order 'samples') $from $to)) { throw "wrong vertical order $step" }
            }
            if ($writer) {
                if ($Record.archive.file -cne 'Manual_2_FLIGHT_S15_HOVER.zks' -or $Record.archive.sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'unexpected archive' }
                return
            }
            # Pro review R22: the high order under the chandelier is a planned course since Sprint 16 (a descent in place to the
            # passage's height, the passage flown low): one order, no roll or preview, carried out to its point at that height.
            $b = $Record.blocked
            foreach ($field in 'rolls','previews') {
                if ((Read-FlightNumber $b $field) -ne 0) { throw "planned course $field" }
            }
            $passage = Read-FlightNumber $b 'passageHeight'
            if ((Read-FlightNumber $b 'orders') -ne 1 -or $b.red -isnot [bool] -or $b.red -or "$($b.reason) $($b.notice)" -notmatch 'low passage' -or
                $passage -ge 5.5 -or $passage -lt .5 -or (Read-FlightNumber $b 'lowest') -gt ($passage + .01) -or (Read-FlightNumber $b 'height') -lt ($passage - .02) -or
                (Read-FlightNumber $b 'rest') -ge .6 -or $b.stage -cne 'done' -or (Read-FlightNumber $b 'paths') -lt 1) { throw 'missing planned indoor course' }
            foreach ($key in 'airMove','walk') {
                $move = Get-RawProperty $Record $key
                if ($move.unit -cne $saved.unit -or (Read-FlightNumber $move 'distance') -le 1 -or
                    (Read-FlightNumber $move 'endError') -gt .05 -or $move.finished -isnot [bool] -or !$move.finished) { throw "missing $key" }
            }
            $p = $Record.passage
            if ((Read-FlightNumber $Record.airMove 'ordersSinceClick') -ne 1 -or [math]::Abs((Read-FlightNumber $Record.airMove 'owned')-.5) -ge .001 -or
                $p.continuous -isnot [bool] -or !$p.continuous -or (Read-FlightNumber $p 'nearLight') -le 0 -or
                (Read-FlightNumber $p 'peak') -gt .05 -or (Read-FlightNumber $p 'corrected') -gt .05 -or (Read-FlightNumber $p 'offset') -gt .5 -or
                (Read-FlightNumber $Record.walk 'carrier') -ne 0 -or (Read-FlightNumber $Record.landed 'carrier') -ne 0) { throw 'incomplete crossing' }
            return
        }
        if ($Scenario -ceq 's15-dust-open') {
            $takes = Get-SpellArray $Record 'samples'
            if ($Record.name -cne 'Glitterdust' -or $Record.guid -cne 'ce7dad2b25acf85429b6c9550787b2d9' -or [math]::Abs((Read-FlightNumber $Record 'radius') - 3.048) -ge .001 -or
                !$Record.subject -or !$Record.control -or $Record.subject -eq $Record.control -or $takes.Count -ne 5) { throw 'incomplete spell survey' }
            for ($k=0; $k -lt 5; $k++) {
                $take = $takes[$k]
                if ($take.case -cne @('floor','low','high','overhead','raised')[$k] -or $take.result -cne 'Success' -or
                    [math]::Abs((Read-FlightNumber $take 'height') - @(0,2,2.5,3.5,3.5)[$k]) -ge .001) { throw 'wrong cast or height' }
                if ((Read-FlightNumber $take 'selections') -ne 1 -or $take.anchorUnit -isnot [bool] -or
                    (Read-FlightNumber $take 'appliedFrame') -lt (Read-FlightNumber $take 'resolvedFrame')) { throw 'missing selector observation' }
                foreach ($key in 'requested','chosen','contextTarget','resolved') {
                    $point = Get-SpellArray $take $key
                    if ($point.Count -ne 3) { throw "no $key origin" }
                    foreach ($axis in $point) {
                        if ($axis -isnot [ValueType] -or $axis -is [bool] -or [double]::IsNaN($axis) -or [double]::IsInfinity($axis)) { throw 'invalid origin' }
                    }
                }
                foreach ($key in 'attempted','applied','saves','buffs') {
                    if ($null -eq (Get-SpellArray $take $key)) { throw "missing $key observation" }
                }
                $units = Get-SpellArray $take 'units'
                if ($units.Count -ne 2 -or $units[0].id -cne $Record.subject -or $units[1].id -cne $Record.control) { throw 'wrong subjects' }
                foreach ($unit in $units) {
                    foreach ($key in 'preview','los','beforeBlind','afterBlind') {
                        if ((Get-RawProperty $unit $key) -isnot [bool]) { throw "unmeasured $key" }
                    }
                    if ((Read-FlightNumber $unit 'corpulence') -le 0 -or (Read-FlightNumber $unit 'space') -lt 0 -or
                        (Read-FlightNumber $unit 'mechanics') -lt 0 -or $null -eq (Get-SpellArray $unit 'effects') -or
                        (Get-SpellArray $unit 'feet').Count -ne 3 -or (Get-SpellArray $unit 'eye').Count -ne 3 -or
                        (Get-SpellArray $unit 'afterFeet').Count -ne 3) { throw 'missing geometry or effects' }
                }
                if ($k -eq 0 -and ($take.applied -cnotcontains $Record.subject -or $take.attempted -cnotcontains $Record.subject -or
                    $units[0].effects.Count -lt 1)) { throw 'ground control lacks a hit' }
            }
            return
        }
        if ($Scenario -ceq 's15-pose-open') {
            $takes = Get-SpellArray $Record 'takes'
            if ($null -eq $takes -or $takes.Count -ne 4 -or (Read-FlightNumber $Record 'castBytes') -le 0 -or
                $Record.sawCast -isnot [bool] -or !$Record.sawCast -or $Record.castWhileAirborne -cne 'Success') { throw 'missing views or cast' }
            foreach ($body in 'melee','wizard') {
                foreach ($angle in 'side','oblique') {
                    $match = @($takes | Where-Object { $_.body -ceq $body -and $_.angle -ceq $angle })
                    if ($match.Count -ne 1 -or (Read-FlightNumber $match[0] 'bytes') -le 0) { throw "missing $body $angle" }
                    $frames = Get-SpellArray $match[0] 'samples'
                    if ($null -eq $frames -or $frames.Count -ne (Read-FlightNumber $match[0] 'frames') -or
                        @($frames | Where-Object { $_.phase -eq 'travel' -and $_.step -gt .001 -and $_.inclination -ge 45 }).Count -lt 3 -or
                        $frames[-1].phase -ne 'stop' -or (Read-FlightNumber $frames[-1] 'inclination') -ge 25) { throw 'missing travel or upright stop' }
                }
            }
            return
        }
        if ($Scenario -clike 's15-turn-*') {
            $spell = $Scenario -clike 's15-turn-spell*'
            $pilot = $Scenario -clike '*-pilot-open'
            $charges = Get-SpellArray $Record 'charges'
            if ($null -eq $charges -or $charges.Count -ne 3 -or $Record.spell -isnot [bool] -or $Record.spell -ne $spell -or
                $Record.pilot -isnot [bool] -or $Record.pilot -ne $pilot -or (Read-FlightNumber $Record 'bytes') -le 0) { throw 'missing or mismatched turn' }
            if (!$spell) {
                $low = Get-RawProperty $Record 'low'
                foreach ($flag in 'sameTurn','land','grounded','changeSpeed') {
                    $value = Get-RawProperty $low $flag
                    if ($value -isnot [bool] -or $value -ne ($pilot -or $flag -ne 'changeSpeed')) { throw "invalid low landing $flag" }
                }
                $path = Get-SpellArray $low 'path'
                $at = Read-FlightNumber $low.inside 'height'
                $before = Read-FlightNumber $low 'before'
                $left = Read-FlightNumber $low 'left'
                $external = Read-FlightNumber $low 'external'
                $difference = (Read-FlightNumber $low 'changed') - (Read-FlightNumber $low 'speed')
                if ($at -le .05 -or $at -ge .5 -or [math]::Abs((Read-FlightNumber $low 'partial') + $at - .5) -gt .005 -or
                    [math]::Abs($external - .05 * [int](!$pilot)) -gt .001 -or ($pilot -and $difference -le 0) -or
                    (!$pilot -and ([math]::Abs($difference) -gt .001 -or [math]::Abs($left) -gt .005)) -or
                    ($pilot -and $left -le 0) -or [math]::Abs($before - $left - .5) -gt .005 -or
                    (Read-FlightNumber $low 'settlements') -ne 1 -or (Read-FlightNumber $low 'walk') -ne 0 -or
                    $null -eq $path -or $path.Count -lt 2 -or (Read-FlightNumber $path[-1] 'height') -ne 0 -or
                    (Read-FlightNumber $path[-1] 'frame') -le (Read-FlightNumber $low.inside 'frame')) { throw 'unpaid low landing' }
            }
            if (!$pilot -and !$spell) {
                Assert-OppositeEdits $false
                foreach ($name in 'inTime','late','untaken') {
                    $r = Get-RawProperty $Record $name
                    $expired = $name -ne 'inTime'
                    $flags = @{ destination=$false; pilot=$false; outboundCtrl=$false; outboundPlayer=$true
                        shown=$true; oldActive=$true; revised=$true; sameTurn=$true; landed=$true }
                    if ($expired) {
                        $flags += @{ waiting=$true; pending=$false; resumeCommand=$true; complete=($name -eq 'late') }
                        if ($name -eq 'untaken') { $flags.retryEligible=$true }
                    }
                    foreach ($flag in $flags.Keys) {
                        $value = Get-RawProperty $r $flag
                        if ($value -isnot [bool] -or $value -ne $flags[$flag]) { throw "native outbound $name missing $flag" }
                    }
                    $commitment = Assert-NativeOutboundHold $r $name $expired
                    $walk = Read-FlightNumber $r 'returnWalk'
                    $paid = Read-FlightNumber $r 'charged'
                    $price = Read-FlightNumber $r 'approved'
                    if ($r.owner -cne 'NativeWalk' -or (Read-FlightNumber $r 'outboundLegs') -ne 0 -or
                        (Read-FlightNumber $r 'outbound') -lt 1 -or (Read-FlightNumber $r 'shortOfOld') -lt 1 -or
                        (Read-FlightNumber $r 'beforeConfirm') -ne 0 -or (Read-FlightNumber $r 'earlyRolls') -ne 0 -or
                        (Read-FlightNumber $r 'rolls') -ne 0 -or (Read-FlightNumber $r 'returnFees') -ne 0 -or
                        [math]::Abs((Read-FlightNumber $r 'target')-1.5) -gt .001 -or
                        (Read-FlightNumber $r 'first') -le 2 -or $price -le $r.first+.001 -or
                        (Read-FlightNumber $r.request 'delay') -lt 1 -or (Read-FlightNumber $r.request 'advance') -le .001 -or
                        (Read-FlightNumber $r.confirm 'delay') -lt 1 -or (Read-FlightNumber $r.confirm 'advance') -gt .001 -or
                        # Sprint 18 (R1-F11): an expired click's hold is judged on the sampled frames above (no motion or charge while
                        # pending, then the original command); its drift/heldTime/heldDebit are read a frame after the expiry, when the
                        # outbound has resumed (s18-c5: 0.107-0.119 m, all after pending ended), so they bind the in-time click only.
                        (!$expired -and ((Read-FlightNumber $r 'drift') -gt .001 -or [math]::Abs((Read-FlightNumber $r 'heldTime')) -gt .001 -or
                        [math]::Abs((Read-FlightNumber $r 'heldDebit')) -gt .001)) -or (Read-FlightNumber $r 'bytes') -le 0 -or
                        (Read-FlightNumber $r 'miss') -ge .5 -or $walk -lt 1 -or
                        (Read-FlightNumber $r 'orders') -ne [int](!$expired) -or (Read-FlightNumber $r 'settlements') -ne [int](!$expired)) {
                        throw "unverified native outbound $name"
                    }
                    if ($expired) {
                        $answer = Read-FlightNumber $r 'answer'
                        $deadline = Read-FlightNumber $r 'deadline'
                        if (($name -eq 'late' -and $answer -le $deadline) -or ($name -eq 'untaken' -and $answer -ne 0) -or
                            (Read-FlightNumber $r 'requests') -ne 1 -or (Read-FlightNumber $r 'refusals') -ne 1 -or
                            (Read-FlightNumber $r 'resumed') -lt .05 -or [math]::Abs((Read-FlightNumber $r 'height')-.5) -gt .001 -or
                            [math]::Abs($paid-$walk) -gt .01) { throw "expired $name changed course or retried" }
                    } elseif ([math]::Abs((Read-FlightNumber $r 'height')-1.5) -gt .001 -or [math]::Abs($walk+2-$price) -gt .2 -or
                        # A climbing return (0.5 m to 1.5 m, its 2 m climb charged): paid never above what it committed (the geometry above
                        # stays against the displayed quote). Q4 (b)'s stopping allowance is the owner's decision for a level order's
                        # arrival only (Codex round 3, R3-F2).
                        $paid -gt $commitment+.001 -or $paid -lt $commitment-.01) { throw 'unverified in-time default redirect' }
                }
            }
            $back = Get-RawProperty $Record 'reverse'
            $flags = @{ destination=$spell; pilot=$pilot; outboundAllowed=$true; shown=$true; oldActive=$true; revised=$true; sameTurn=$true; landed=$true }
            foreach ($flag in $flags.Keys) {
                $value = Get-RawProperty $back $flag
                if ($value -isnot [bool] -or $value -ne $flags[$flag]) { throw "missing combat reversal $flag" }
            }
            $offer = Read-FlightNumber $back 'approved'
            $paid = Read-FlightNumber $back 'charged'
            $fees = Read-FlightNumber $back 'returnFees'
            $walk = Read-FlightNumber $back 'returnWalk'
            # Q4 (b) checked here, not taken from the product (Sprint 18, D1, R1-F9): the speed the order was approved at (its
            # terms at the approval), finite and positive, equal to the speed its charge was read with and to the flight speed
            # after it, and within 5% of the speed the flyer was observed to move at, gives the allowance max(0.10 m, 0.05 s x
            # speed); the recorded allowance must be that value.
            # Codex R2 (R1-F9): the approval is the committed order's own record (its unit, its approved speed, the move it
            # launched), not a live reading; the move must be the one the flyer's first ticks after the commit run.
            # The commit event the product wrote at the approval, in order (the record's own reading can be a frame early).
            # The last commit is the accepted return (a first click can commit an order of its own before the review).
            $backEvents = Get-SpellArray $back 'handoffEvents'
            if ($null -eq $backEvents) { $backEvents = @() }
            $lastCommit = -1
            for ($k = 0; $k -lt $backEvents.Count; $k++) { if (([string]$backEvents[$k]) -match '\|commit ') { $lastCommit = $k } }
            $approval = if ($lastCommit -lt 0) { $null } else { Get-FlightHandoffHold @($backEvents[$lastCommit..($backEvents.Count - 1)]) ([string](Get-RawProperty $back 'unitId')) '^commit ' -AnyStart }
            $committed = if ($null -eq $approval) { $null } else { $approval.Decision -replace '^commit ', '' }
            $approvedSpeed = 0.0
            if (-not $committed -or -not [double]::TryParse((Get-FlightCommittedField $committed 'speed'), [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref] $approvedSpeed) -or
                [double]::IsNaN($approvedSpeed) -or [double]::IsInfinity($approvedSpeed) -or $approvedSpeed -le 0) { throw 'combat reversal approved speed missing' }
            if ((Get-FlightCommittedField $committed 'unit') -cne [string](Get-RawProperty $back 'unitId')) { throw 'combat reversal approval is another unit''s' }
            if ($approval.ResumedBy -cne (Get-FlightCommittedField $committed 'move')) { throw 'combat reversal moved under another order than the approved one' }
            # Pro F2 (2026-12-28): the price and the check are the committed order's: allowed by the last offer (its price to the
            # commit's 4-decimal rounding, a cheaper revalidation being lawful; exactly its DC, Codex R9-F1: the reversal's check
            # is fixed by its maneuver, DC 20 with the pilot and none without, checked below), the rolls those of the committed
            # check, and the spend judged against the commitment below.
            $terms = Read-FlightCommittedTerms $committed
            if ($null -eq $terms) { throw 'combat reversal committed terms missing or invalid' }
            $offerDc = Read-FlightNumber $back 'dc'
            if ($terms.Cost -gt $offer + .0001 -or $terms.Dc -ne [int]$offerDc) { throw 'combat reversal committed terms the last offer did not allow' }
            if ((Read-FlightNumber $back 'rolls') -ne [int]($terms.Dc -ge 0)) { throw 'combat reversal rolls are not its committed check''s' }
            $commitment = $terms.Cost
            $speed = Read-FlightNumber $back 'speed'
            $observedSpeed = Read-FlightNumber $back 'observedSpeed'
            if ([math]::Abs($speed - $approvedSpeed) -gt .001 -or [math]::Abs((Read-FlightNumber $back 'orderSpeed') - $approvedSpeed) -gt .001 -or
                $observedSpeed -le 0 -or [math]::Abs($observedSpeed - $approvedSpeed) -gt .05 * $approvedSpeed) { throw 'combat reversal speed is not the approved order''s' }
            $allowance = [math]::Max(.10, .05 * $approvedSpeed)
            if ([math]::Abs((Read-FlightNumber $back 'stopAllowance') - $allowance) -gt .001) { throw 'combat reversal allowance is not Q4 (b) at the order''s speed' }
            if ((Read-FlightNumber $back 'outbound') -lt 1 -or (Read-FlightNumber $back 'shortOfOld') -lt 1 -or
                (Read-FlightNumber $back.request 'delay') -lt 1 -or (Read-FlightNumber $back.request 'advance') -le .001 -or
                (Read-FlightNumber $back.confirm 'delay') -lt 1 -or (Read-FlightNumber $back.confirm 'advance') -gt .001 -or
                (Read-FlightNumber $back 'first') -le 0 -or $offer -le $back.first + .001 -or
                (Read-FlightNumber $back 'drift') -gt .001 -or [math]::Abs((Read-FlightNumber $back 'heldTime')) -gt .001 -or
                [math]::Abs((Read-FlightNumber $back 'heldDebit')) -gt .001 -or
                (Read-FlightNumber $back 'earlyRolls') -ne 0 -or (Read-FlightNumber $back 'rolls') -ne [int]$pilot -or
                ($pilot -and (Read-FlightNumber $back 'forwardDc') -ge (Read-FlightNumber $back 'dc')) -or
                (Read-FlightNumber $back 'dc') -ne (21 * [int]$pilot - 1) -or
                [math]::Abs($fees - 3.048 * [int]$pilot) -gt .001 -or $walk -lt 1 -or
                # Q4 (b): the paid-not-above-commitment term widened by the recorded ProgressCharge.StoppingAllowance only.
                [math]::Abs($paid - $walk - $fees) -gt .01 -or $paid -gt $commitment + $allowance + .001 -or $commitment - $paid -ge .2 -or
                (Read-FlightNumber $back 'beforeConfirm') -ne 1 -or (Read-FlightNumber $back 'orders') -ne 2 -or
                (Read-FlightNumber $back 'miss') -ge .5 -or (Read-FlightNumber $back 'bytes') -le 0) { throw 'unverified combat reversal' }
            $landing = if ($spell) { 2 } else { 4 }
            for ($i = 0; $i -lt 3; $i++) {
                $r = $charges[$i]
                $from = @(1.25, 3.5, 4)[$i]
                $to = @(3.5, 4, 0)[$i]
                $price = @(4.5, 1, $landing)[$i]
                $rolls = if ($pilot -and $to -gt 0) { 1 } else { 0 }
                if ($r.sameTurn -isnot [bool] -or !$r.sameTurn -or (Read-FlightNumber $r 'searches') -ne 0 -or
                    (Read-FlightNumber $r 'rolled') -ne $rolls -or (Read-FlightNumber $r 'settlements') -ne 1 -or
                    [math]::Abs((Read-FlightNumber $r 'from') - $from) -gt .01 -or
                    [math]::Abs((Read-FlightNumber $r 'final') - $to) -gt .01 -or
                    [math]::Abs((Read-FlightNumber $r 'before') - (Read-FlightNumber $r 'after') - $price) -ge .005 -or
                    ($i -lt 2 -and [math]::Abs((Read-FlightNumber $r 'quote') - $price) -ge .001) -or
                    !(Test-FlightFrameRange (Get-SpellArray $r 'samples') $from $to)) { throw "invalid turn price $i" }
                if ($i -gt 0 -and [math]::Abs((Read-FlightNumber $charges[$i-1] 'after') - (Read-FlightNumber $r 'before')) -ge .005) { throw 'changed balance between orders' }
            }
            $m = Get-RawProperty $Record 'moving'
            foreach ($flag in 'wings','exact','sameTurn','sameSource','delayInstalled','shown','land','grounded') {
                $value = Get-RawProperty $m $flag
                if ($value -isnot [bool] -or !$value) { throw "moving turn missing $flag" }
            }
            $speed = Read-FlightNumber $m 'speed'
            $generic = Read-FlightNumber $m 'genericSpeed'
            $first = Read-FlightNumber $m 'first'
            if ($m.spell -isnot [bool] -or $m.spell -ne $spell -or !$m.bound -or $m.click -cnotmatch '\|TakeOff\|' -or
                $speed -le 0 -or $generic -le 0 -or ($spell -and ($generic -ge $speed -or (Read-FlightNumber $m 'spellFeet') -ne 60)) -or
                $first -le 0 -or $first -ge .5 -or (Read-FlightNumber $m 'takeoffSettlements') -ne 1 -or
                [math]::Abs((Read-FlightNumber $m 'takeoffTime') * $speed - .5) -ge .005 -or
                [math]::Abs((Read-FlightNumber $m 'height') - .5) -gt .001 -or
                !(Test-FlightFrameRange (Get-SpellArray $m 'launch') 0 .5)) { throw 'missing exact deferred launch' }
            $handoff = Read-FlightNumber $m 'handoff'
            $shown = Read-FlightNumber $m 'shownHeight'
            $release = Read-FlightNumber $m 'releasedHeight'
            $delayed = Read-FlightNumber $m 'delayHeight'
            $rolls = Read-FlightNumber $m 'redirectRolls'
            # With the pilot off the redirect is priced by a first click, whose reviewable terms hold the running climb until
            # the confirmation is settled (RouteWindow.Offer, 84b88e17, after this rule was written): the four heights are one.
            # With the pilot on the terms come from a still preview, which never holds the order: the climb goes on (s17-r2b).
            $ordered = if ($pilot) { $delayed -ge $shown -and $release -gt $delayed -and $handoff -ge $release }
                else { [math]::Abs($delayed - $shown) -le .001 -and [math]::Abs($release - $shown) -le .001 -and [math]::Abs($handoff - $shown) -le .001 }
            if ($shown -le .5 -or !$ordered -or $handoff -ge 4.49 -or
                (Read-FlightNumber $m 'withheld') -lt 1 -or (Read-FlightNumber $m 'quoted') -le 0 -or
                ($pilot -and (Read-FlightNumber $m 'previews') -lt 1) -or
                [math]::Abs((Read-FlightNumber $m 'target') - 4.5) -gt .002 -or
                [math]::Abs((Read-FlightNumber $m 'verticalPaid') - 2 * ($handoff - .5)) -gt .01 -or
                $rolls -lt 0 -or $rolls -gt [int]$pilot -or (Read-FlightNumber $m 'orders') -ne 2 -or
                (Read-FlightNumber $m 'settlements') -ne 1 -or $m.order -cnotmatch '\|MoveOnly\|' -or
                (Read-FlightNumber $m 'miss') -ge .5 -or [math]::Abs((Read-FlightNumber $m 'final') - $handoff) -gt .001) {
                throw 'missing or stale moving climb handoff'
            }
            $travel = Get-SpellArray $m 'travel'
            if ($null -eq $travel -or $travel.Count -lt 2 -or (Read-FlightNumber $travel[0] 'miss') -lt 2) { throw 'missing redirect travel' }
            $ledger = Get-RawProperty $m 'budget'
            $start = Get-RawProperty $ledger 'start'
            $swap = Get-RawProperty $ledger 'swap'
            $end = Get-RawProperty $ledger 'end'
            $turn = Read-FlightNumber $start 'turn'
            $flight = Read-FlightNumber $start 'flight'
            $external = Read-FlightNumber $ledger 'external'
            if ($turn -lt 0 -or $flight -lt 0 -or [math]::Abs($external - .1 * [int]($spell -and !$pilot)) -gt .001) {
                throw 'missing redirect identity or independent debit'
            }
            $prev = $null
            $seenSwap = $false
            foreach ($frame in @($start) + $travel + @($end)) {
                $index = Read-FlightNumber $frame 'frame'
                $height = Read-FlightNumber $frame 'height'
                $left = Read-FlightNumber $frame 'balance'
                $time = Read-FlightNumber $frame 'moved'
                $bends = Read-FlightNumber $frame 'bends'
                if ((Read-FlightNumber $frame 'turn') -ne $turn -or (Read-FlightNumber $frame 'flight') -ne $flight -or
                    $frame.source -cne $m.bound -or [math]::Abs((Read-FlightNumber $frame 'speed') - $speed) -gt .001 -or
                    $left -lt -.001 -or $time -lt 0 -or $bends -lt 0 -or ($prev -and
                      ($index -le $prev.frame -or $left -gt $prev.balance+.001 -or $time -lt $prev.moved -or $bends -lt $prev.bends))) {
                    throw 'discontinuous redirect readings'
                }
                if ($index -eq (Read-FlightNumber $swap 'frame')) {
                    foreach ($name in 'frame','turn','flight','speed','balance','moved','bends','height') {
                        if ((Read-FlightNumber $swap $name) -ne (Read-FlightNumber $frame $name)) { throw "incorrect handoff $name" }
                    }
                    if ($swap.source -cne $m.bound -or $index -ge $end.frame) { throw 'invalid handoff frame' }
                    $seenSwap = $true
                }
                if ($height -gt $handoff + .001 -or ($seenSwap -and [math]::Abs($height - $handoff) -gt .001)) {
                    throw 'climb continued after handoff'
                }
                $prev = $frame
            }
            $rise = 2 * ($handoff - $start.height)
            $walk = ($end.moved - $start.moved) * $speed
            $fees = $end.bends - $start.bends
            $total = ($start.balance - $end.balance) * $speed
            $expected = $rise + $walk + $fees + $external
            # Subtract overlap once at the swap. Compute the total independently from the two outer samples.
            $overlap = ($swap.moved - $start.moved) * $speed + ($swap.bends - $start.bends)
            if (!$seenSwap -or [math]::Abs($start.height - .5) -gt .001 -or $walk -le 0 -or (!$pilot -and $fees -ne 0) -or
                [math]::Abs(($start.balance - $swap.balance) * $speed - $overlap - $rise) -gt .01 -or
                [math]::Abs($total - $expected) -gt .01 -or [math]::Abs($walk + $fees - $m.quoted) -ge .2 -or
                [math]::Abs((Read-FlightNumber $ledger 'walkMetres') - $walk) -gt .001 -or
                [math]::Abs((Read-FlightNumber $ledger 'chargedMetres') - $total) -gt .001 -or
                [math]::Abs((Read-FlightNumber $ledger 'expectedMetres') - $expected) -gt .001) {
                throw 'unreconciled redirect movement'
            }
            if ($spell) {
                $loss = Get-RawProperty $m 'loss'
                foreach ($flag in 'sameTurn','success','released') {
                    $value = Get-RawProperty $loss $flag
                    if ($value -isnot [bool] -or !$value) { throw "missing spell loss $flag" }
                }
                $at = Read-FlightNumber $loss 'at'
                $paid = Read-FlightNumber $loss 'paid'
                if ($pilot) {
                    if ($loss.click -cnotmatch '\|TakeOff\|' -or (Read-FlightNumber $loss 'submitted') -ne 1 -or
                        $at -ne 0 -or (Read-FlightNumber $loss 'peak') -ne 0 -or $paid -ne 0) { throw 'pre-launch dispel switched source or charged' }
                } else {
                    $during = Read-FlightNumber $loss 'during'
                    if ($loss.bound -cne $m.bound -or $loss.descending -isnot [bool] -or !$loss.descending -or
                        $loss.slot.iconIsSpells -isnot [bool] -or !$loss.slot.iconIsSpells -or $loss.slot.type -cne 'FlyCommandSlot' -or
                        $loss.shown -cnotmatch 'drifting down' -or $loss.click -cnotmatch '\|Busy\|.*drifting down' -or $null -ne $loss.after -or
                        $paid -le 0 -or $at -le $during -or $during -le 0 -or (Read-FlightNumber $loss 'settlements') -ne 1 -or
                        [math]::Abs((Read-FlightNumber $loss 'finalPaid') - $paid) -gt .001 -or
                        [math]::Abs(((Read-FlightNumber $loss 'from') - $at) / 2 - $paid) -gt .005 -or
                        !(Test-FlightFrameRange (Get-SpellArray $loss 'path') $at 0)) { throw 'paid landing did not transfer to free protected descent' }
                }
            }
            if (!$pilot) {
                $keys = Get-SpellArray $m 'keys'
                if ($null -eq $keys -or $keys.Count -ne 3) { throw 'missing timed keys' }
                for ($i = 0; $i -lt 3; $i++) {
                    $key = $keys[$i]
                    $paid = Read-FlightNumber $key 'paid'
                    $delta = (Read-FlightNumber $key 'end') - (Read-FlightNumber $key 'from')
                    if ($key.case -cne @('complete','newer','stop')[$i] -or $key.sameTurn -isnot [bool] -or !$key.sameTurn -or
                    [math]::Abs((Read-FlightNumber $key 'external') - .1 * [int]($i -eq 2)) -gt .001 -or
                        (Read-FlightNumber $key 'settlements') -ne 1 -or $paid -le 0 -or (Read-FlightNumber $key 'left') -lt 0) { throw 'invalid timed key' }
                    if ($i -eq 1) {
                        if ($key.later -cne $key.message -or $key.message -cnotmatch 'already on the way' -or $delta -ge 0) { throw 'overwritten feedback' }
                    } elseif ($key.message -cnotmatch 'ft of movement spent; .+ ft left this turn' -or
                        [math]::Abs($paid - 2 * $delta) -gt .005 -or ($i -eq 0 -and [math]::Abs($paid - 2) -gt .005) -or
                        ($i -eq 2 -and $paid -ge 2)) { throw 'missing key completion receipt' }
                }
            }
            return
        }
        if ($Scenario -ceq 's15-formation-open') {
            $ids = @('wings', 'recipient', 'caster' | ForEach-Object { [string](Get-RawProperty $Record $_) } | Where-Object { $_ } | Sort-Object -Unique)
            if ($ids.Count -ne 3 -or -not $Record.wingSource -or -not $Record.spellSource -or $Record.wingSource -ceq $Record.spellSource) { throw 'missing member or source' }
            $effects = Get-SpellArray $Record 'effects'
            if ($null -eq $effects -or $effects.Count -ne 1) { throw 'missing cast' }
            $effect = Get-SpellEffect $effects[0]
            if ($null -eq $effect -or $effect.caster -cne $Record.caster -or $effect.level -ne 5 -or $effect.fromSpell -cne 'True' -or -not $effect.instance) { throw 'wrong effect' }
            foreach ($option in 'off','on') {
                $cell = Get-RawProperty $Record $option
                if ((Read-FlightNumber $cell 'queuedA') -ne 1 -or (Read-FlightNumber $cell 'heldA') -ne 1 -or
                    (Read-FlightNumber $cell 'queuedB') -ne 2 -or [math]::Abs((Read-FlightNumber $cell 'editedB') - 2.65) -ge .01) {
                    throw "$option paused duplicate or lost replacement"
                }
                if ($cell.pausedPending -isnot [bool] -or !$cell.pausedPending -or
                    (Read-FlightNumber $cell 'pausedReplacements') -ne 0 -or (Read-FlightNumber $cell 'pausedOrders') -ne 0 -or
                    (Read-FlightNumber $cell 'pausedSearches') -ne 0 -or (Read-FlightNumber $cell 'pausedDrift') -lt 0 -or
                    (Read-FlightNumber $cell 'pausedDrift') -ge .001) { throw "$option changed course during pause" }
                foreach ($key in 'travel','misses') {
                    $values = Get-SpellArray $cell $key
                    if ($null -eq $values -or $values.Count -ne 3) { throw "$option missing $key" }
                    foreach ($n in $values) {
                        $distance = Read-FlightNumber ([pscustomobject]@{ metres = $n }) 'metres'
                        if (($key -eq 'travel' -and $distance -le .4) -or ($key -eq 'misses' -and ($distance -lt 0 -or $distance -ge .5))) { throw "$option invalid $key" }
                    }
                }
                if ((Read-FlightNumber $cell 'selected') -ne 3 -or (Read-FlightNumber $cell 'legs') -ne 2 -or (Read-FlightNumber $cell 'orders') -ne 4 -or
                    (Read-FlightNumber $cell 'walker') -ne 0 -or (Read-FlightNumber $cell 'bytes') -le 0 -or
                    [math]::Abs((Read-FlightNumber $cell 'outboundWings') - 1.37) -gt .01 -or
                    [math]::Abs((Read-FlightNumber $cell 'outboundSpell') - 3.5) -gt .01) { throw "$option wrong party movement" }
                foreach ($key in 'wings','spell','edited') {
                    if ([math]::Abs((Read-FlightNumber $cell $key) - 2.65) -ge .01) { throw "$option wrong $key height" }
                }
            }
            Assert-FormationTake $Record
            return
        }
        if ($Scenario -cne 's15-direct-open') { throw 'unknown scenario' }
        $redirect = Get-RawProperty $Record 'redirects'
        foreach ($flag in 'hook','continued','waitingB','waitingC','settled') {
            $value = Get-RawProperty $redirect $flag
            if ($value -isnot [bool] -or !$value) { throw "missing redirect $flag" }
        }
        if ($redirect.acceptedC -cnotmatch 'discarded=(\d+)') { throw 'missing callback count at C' }
        $discarded = [int]$Matches[1]
        if ($redirect.afterReplay -cnotmatch 'discarded=(\d+)' -or [int]$Matches[1] -ne $discarded + 2 -or
            (Read-FlightNumber $redirect 'paths') -ne 4 -or (Read-FlightNumber $redirect 'orders') -ne 2 -or
            (Read-FlightNumber $redirect 'refused') -ne 1 -or (Read-FlightNumber $redirect 'progress') -le .05 -or
            (Read-FlightNumber $redirect 'generationB') -ge (Read-FlightNumber $redirect 'generationC') -or
            (Read-FlightNumber $redirect 'miss') -ge .4 -or [math]::Abs((Read-FlightNumber $redirect 'height') - .5) -gt .001 -or
            (Read-FlightNumber $redirect 'bytes') -le 0) { throw 'stale or unverified redirect' }
        $stops = Get-SpellArray $Record 'wingsStop'
        if ($null -eq $stops -or $stops.Count -ne 2) { throw 'missing Wings pre-acquisition stop' }
        for ($i = 0; $i -lt 2; $i++) {
            $r = $stops[$i]
            $flags = @{ before=[bool]$i; after=[bool]$i; activationOwned=(!$i); grounded=$true; finished=$true; released=$true }
            foreach ($flag in $flags.Keys) {
                $value = Get-RawProperty $r $flag
                if ($value -isnot [bool] -or $value -ne $flags[$flag]) { throw "incorrect Wings stop $flag" }
            }
            if ((Read-FlightNumber $r 'submitted') -ne 1 -or (Read-FlightNumber $r 'clicks') -ne 1 -or
                (Read-FlightNumber $r 'height') -ne 0 -or (Read-FlightNumber $r 'settlements') -ne 0) { throw 'late or duplicate Wings stop' }
        }
        $early = Get-SpellArray $Record 'recognition'
        if ($null -eq $early -or $early.Count -ne 3) { throw 'missing Wings recognition window' }
        for ($i=0; $i -lt 3; $i++) {
            $r = $early[$i]
            $acquire = $i -eq 2
            foreach ($flag in 'release','activated','pending','temporary','restored','grounded','finished','before','after') {
                $value = Get-RawProperty $r $flag
                $expected = $flag -ne 'before' -and ($flag -ne 'after' -or $acquire)
                if ($value -isnot [bool] -or $value -ne $expected) { throw "incorrect early Wings $flag" }
            }
            if ($r.action -cne @('stop','walk','acquire')[$i] -or (Read-FlightNumber $r 'elapsed') -ge 1.5 -or
                (Read-FlightNumber $r 'hidden') -lt 2 -or (Read-FlightNumber $r 'clicks') -ne 1 -or
                (Read-FlightNumber $r 'submitted') -ne 0 -or (Read-FlightNumber $r 'height') -ne 0 -or
                (Read-FlightNumber $r 'settlements') -ne 0 -or (Read-FlightNumber $r 'miss') -ge .5 -or
                ($i -eq 1 -and (Read-FlightNumber $r 'distance') -lt 2) -or
                (Read-FlightNumber $r 'launches') -ne [int]$acquire -or
                [math]::Abs((Read-FlightNumber $r 'peak') - .5 * [int]$acquire) -gt .001 -or
                ($acquire -and ($r.acquired -isnot [bool] -or !$r.acquired))) { throw "early Wings launch $i failed" }
        }
        $native = Get-RawProperty $Record 'nativeLevel'
        foreach ($key in 'native','optionsOff','held','groundMoveMark','groundClickMark') {
            $value = Get-RawProperty $native $key
            if ($value -isnot [bool] -or $value -ne ($key -cnotlike 'ground*')) { throw "native level $key" }
        }
        foreach ($key in 'orders','searches','pausedOrders','pausedSearches') {
            if ((Read-FlightNumber $native $key) -ne 0) { throw "unexpected native $key" }
        }
        if ((Read-FlightNumber $native 'marks') -ne 1 -or (Read-FlightNumber $native 'bytes') -le 0 -or
            (Read-FlightNumber $native 'returnOrders') -ne 1 -or (Read-FlightNumber $native 'returnSearches') -lt 1 -or
            (Read-FlightNumber $native 'outbound') -le .75 -or (Read-FlightNumber $native 'miss') -ge .4 -or
            (Read-FlightNumber $native 'pauseDrift') -ge .001 -or [math]::Abs((Read-FlightNumber $native 'before')-.5) -ge .001 -or
            [math]::Abs((Read-FlightNumber $native 'after')-.5) -ge .001) { throw 'invalid native level reversal' }
        $clover = Get-OptionalValue $native @('clover')
        if ($null -ne $clover) {
            # Sprint 16 (C1): the game's four-part indicator, shown, at the 0.5 m aerial endpoint over the clicked ground.
            $c = @($clover)
            if ($c.Count -ne 6) { throw 'missing native endpoint' }
            if ((Read-FlightNumber ([pscustomobject]@{ n=$c[0] }) 'n') -lt 4 -or $c[1] -ne 1 -or
                [math]::Abs($c[3] - (Read-FlightNumber $native 'cloverGround') - .5) -ge .02) { throw 'wrong native marker count or altitude' }
        }
        else {
            $lines = Get-SpellArray $native 'lines'
            if ($lines.Count -ne 17) { throw 'missing native endpoint' }
            foreach ($n in $lines) { $null = Read-FlightNumber ([pscustomobject]@{ n=$n }) 'n' }
            if ($lines[0] -lt 3 -or $lines[1] -ne 2 -or $lines[2] -lt 3 -or $lines[3] -ne 0 -or $lines[4] -ne 0 -or
                [math]::Abs($lines[9]-$lines[6]-.45) -ge .001) { throw 'wrong native marker count or altitude' }
        }
        # The line marker's own geometry (before Sprint 16's game indicator replaced it at the endpoint).
        if ($null -eq $clover) { foreach ($axis in 0..2) {
            if ([math]::Abs($lines[5+$axis]-$lines[11+$axis]) -ge .001 -or
                [math]::Abs($lines[8+$axis]-$lines[14+$axis]) -ge .001 -or
                ($axis -ne 1 -and [math]::Abs($lines[5+$axis]-$lines[8+$axis]) -ge .001)) { throw 'displaced marker' }
        } }
        foreach ($key in 'red','pendingCaptions','sweepSearches','afterPause','ordersDuringDrag','pointerTicksSuppressed') {
            if ((Read-FlightNumber $Record $key) -ne 0) { throw "unexpected $key" }
        }
        foreach ($key in 'bytes','sweepBytes','verticalBytes') { if ((Read-FlightNumber $Record $key) -le 0) { throw "missing $key" } }
        if ((Read-FlightNumber $Record 'pointerEntries') -lt 2 -or (Read-FlightNumber $Record 'pointerBodies') -ne $Record.pointerEntries -or
            $Record.downClaimed -isnot [bool] -or $Record.downClaimed) { throw 'original pointer did not run' }
        if ((Read-FlightNumber $Record 'previews') -ne 0 -or (Read-FlightNumber $Record 'executionSearches') -lt 2) { throw 'unexpected path search' }
        foreach ($name in 'below','above') {
            $edge = Get-RawProperty $Record $name
            $drag = $name -ceq 'above'
            $pixels = if ($drag) { 5 } else { 3 }
            $orders = if ($drag) { 0 } else { 1 }
            foreach ($flag in 'pressed','drag','box','released') { if ((Get-RawProperty $edge $flag) -isnot [bool]) { throw "missing $flag" } }
            if (!$edge.pressed -or !$edge.released -or $edge.box -or $edge.drag -ne $drag -or
                [math]::Abs((Read-FlightNumber $edge 'pixels') - $pixels) -ge .01 -or
                (Read-FlightNumber $edge 'beforeRelease') -ne 0 -or (Read-FlightNumber $edge 'held') -ne 0 -or
                (Read-FlightNumber $edge 'orders') -ne $orders) { throw "wrong native resolution $name" }
            if ($drag -and ($edge.changedSelection -isnot [bool] -or !$edge.changedSelection -or $edge.pending -isnot [bool] -or $edge.pending)) { throw 'selection loss' }
        }
        $sweep = Get-SpellArray $Record 'sweep'
        if ($null -eq $sweep -or $sweep.Count -ne 36) { throw 'incomplete sweep' }
        foreach ($tick in $sweep) {
            if ($tick.drawn -isnot [bool] -or !$tick.drawn -or $tick.state -cne 'neutral' -or $tick.label -match 'finding|checking the route' -or
                (Read-FlightNumber $tick 'searches') -ne 0) { throw 'unstable sweep' }
            $guide = Get-SpellArray $tick 'guide'
            if ($null -eq $guide -or $guide.Count -ne 10) { throw 'missing altitude guide' }
            foreach ($i in 0..9) {
                $sample = [pscustomobject]@{ channel = $guide[$i] }
                $value = Read-FlightNumber $sample 'channel'
                $low = @(0,.90,0,.10,0,.90,0,.10,.01,.01)[$i]
                $high = @(.45,1,.50,1,.45,1,.50,1,.022,.022)[$i]
                if ($value -lt $low -or $value -gt $high) { throw 'altitude guide is not thin and green' }
            }
        }
        if ((Read-FlightNumber $Record 'orders') -ne 2 -or (Read-FlightNumber $Record 'legAtReversal') -ne 1 -or
            (Read-FlightNumber $Record 'outbound') -le .75 -or (Read-FlightNumber $Record 'returnMiss') -ge .4) { throw 'missing reversal' }
        if (!(Test-FlightFrameRange (Get-SpellArray $Record 'rise') 0 .5)) { throw 'missing rise' }
        $rows = Get-SpellArray $Record 'vertical'
        if ($null -eq $rows -or $rows.Count -ne 6) { throw 'missing orders' }
        for ($i = 0; $i -lt 6; $i++) {
            $r = $rows[$i]
            $target = @(1.37,2.65,4.20)[$i % 3]
            $from = @(.5,1.37,2.65)[$i % 3]
            if ($r.destinations -isnot [bool] -or $r.destinations -ne ($i -ge 3) -or
                $r.plainFree -isnot [bool] -or !$r.plainFree -or $r.ctrlFree -isnot [bool] -or !$r.ctrlFree -or
                [math]::Abs((Read-FlightNumber $r 'pinned') - (Read-FlightNumber $r 'from')) -ge .001 -or
                [math]::Abs((Read-FlightNumber $r 'afterWheel') - (Read-FlightNumber $r 'from')) -ge .001 -or
                (Read-FlightNumber $r 'orders') -ne 1 -or (Read-FlightNumber $r 'beforeClick') -ne 0 -or
                (Read-FlightNumber $r 'searches') -ne 0 -or [math]::Abs((Read-FlightNumber $r 'ready') - $target) -ge .002 -or
                [math]::Abs((Read-FlightNumber $r 'from') - $from) -gt .01 -or
                !(Test-FlightFrameRange (Get-SpellArray $r 'samples') $from $target)) { throw "invalid order $i" }
            $height = Read-FlightNumber $r 'final'
            if ($target -lt 4) {
                if ([math]::Abs($height - $target) -gt .01) { throw 'wrong arrival' }
            } else {
                if ($height -le $from -or $height -ge $target - .01 -or [math]::Abs($height - (Read-FlightNumber $r 'atStop')) -ge .001 -or
                    (Read-FlightNumber $r 'pauseDrift') -ge .001) { throw 'pause or Stop failed' }
                $land = if ($r.destinations) { 'landOn' } else { 'landOff' }
                $samples = Get-SpellArray $Record $land
                if (!(Test-FlightFrameRange $samples $height 0) -or (Read-FlightNumber $samples[-1] 'height') -ne 0) { throw 'missing touchdown' }
            }
        }
    } catch { "Sprint 15 evidence: $($_.Exception.Message)" }
}

function Get-SpellProblems([string] $Scenario, $Result) {
    $problems = @()
    $requested = @(Get-OptionalValue $Result @('modStack', 'requestedMods') | Where-Object { $null -ne $_ } | ForEach-Object { [string] $_ })
    if ($requested.Count -gt 1 -or ($requested.Count -eq 1 -and $requested[0] -cne 'CallOfTheWild')) { $problems += "Sprint 13 runs only on Flight alone or with Call of the Wild, not [$($requested -join ', ')]" }
    $cotw = $requested -ccontains 'CallOfTheWild'
    $owner = if ($cotw) { 'CallOfTheWild' } else { 'Flight' }
    $g = $script:SpellGuids[$cotw]
    switch -Wildcard ($Scenario) {
        's13-spell-inventory' {
            $reg = Get-SpellCheckData $Result 'fly inventory: registration not requested'
            if ([string] (Get-OptionalValue $reg @('registration')) -cne 'Off') { $problems += 'inventory: Flight''s own Fly was not off' }
            # Sprint 14: the inventory leaves Flight's spell out by the lab's own request (a record from before has none).
            if ((Test-SpellField $reg 'suppress') -and [string] (Get-RawProperty $reg 'suppress') -cne 'suppressed') { $problems += 'inventory: the lab''s request to leave Flight''s spell out was not accepted' }
            $wings = Get-SpellCheckData $Result 'fly inventory: the Wings identity set'
            if ((Get-RawProperty $wings 'declared') -ne 14 -or (Get-RawProperty $wings 'resolved') -ne 14 -or (Get-RawProperty $wings 'recognizedWithSet') -ne 14 -or (Get-RawProperty $wings 'ordinaryBuffRejected') -ne $true) {
                $problems += 'inventory: the Wings identity set is not all 14, resolved and recognized, with the ordinary buff rejected'
            }
            $read = Get-SpellCheckData $Result 'fly inventory: the whole library read'
            $unreadable = Get-SpellArray $read 'unreadable'
            if (-not ([int] (Get-OptionalValue $read @('blueprints')) -gt 80000) -or $null -eq $unreadable -or $unreadable.Count -ne 0) { $problems += 'inventory: the library scan is missing, partial or had unreadable blueprints' }
            $grant = Get-SpellCheckData $Result 'fly inventory: the spells that grant flight'
            $granting = Get-SpellArray $grant 'granting'; $errors = Get-SpellArray $grant 'errors'
            $onList = @(Get-OptionalValue $grant @('onSorcererWizard3') | ForEach-Object { [string] $_ })
            $listed = Get-RawProperty $grant 'listedCount'
            if ($null -eq $granting -or $null -eq $errors -or $errors.Count -ne 0 -or -not ($listed -is [int] -or $listed -is [long])) { $problems += 'inventory: the flight-granting graph is missing' }
            elseif ($cotw) {
                $fly = @($granting | Where-Object { $_.abilityGuid -ceq $g.ability -and $_.buffGuid -ceq $g.buff -and @($_.lists) -ccontains 'WizardSpellList@3' })
                if (($onList -join ',') -cne 'FlyAbility' -or $fly.Count -ne 1) { $problems += 'inventory: Call of the Wild''s Fly is not the one listed flight spell at Sorcerer/Wizard 3' }
            }
            elseif ($listed -ne 0 -or $onList.Count -ne 0) { $problems += 'inventory: a flight-granting spell is listed on Flight alone' }
            $bookList = Get-SpellArray (Get-SpellCheckData $Result 'fly inventory: spellbooks on the Sorcerer/Wizard list') 'spellbooks'
            $books = @($bookList | ForEach-Object { [string] $_ })
            $wantBooks = if ($cotw) { $script:CotwWizardBooks } else { $script:VanillaWizardBooks }
            $booksOk = (($books | Sort-Object) -join ',') -ceq (($wantBooks | Sort-Object) -join ',')
            if (-not $booksOk) { $problems += "inventory: the spellbooks on the Sorcerer/Wizard list are not this stack's: [$($books -join ', ')]" }
            $jumps = Get-SpellArray (Get-SpellCheckData $Result 'fly inventory: the debug jumps recorded and excluded') 'jumps'
            if ($null -eq $jumps -or (@($jumps | ForEach-Object { [string] (Get-RawProperty $_ 'name') } | Sort-Object) -join ',') -cne 'FlyTest,FlyTrampleTest' -or
                @($jumps | Where-Object { (Get-RawProperty $_ 'present') -ne $true -or (Get-RawProperty $_ 'listed') -ne $false }).Count -gt 0) { $problems += 'inventory: the debug jumps were not recorded present and unlisted' }
            $existing = Get-SpellCheckData $Result 'fly inventory: the product''s verdict on an existing Fly'
            $facts = [string] (Get-OptionalValue $existing @('facts'))
            if (-not (Test-SpellField $existing 'facts')) { $problems += 'inventory: the existing Fly''s facts were not recorded' }
            elseif ($cotw -and ([string] (Get-OptionalValue $existing @('existing')) -cne 'Verified' -or -not $facts.Contains('standard True') -or -not $facts.Contains('duration rank is the caster level True'))) { $problems += 'inventory: Call of the Wild''s Fly not verified as a standard action of minutes per caster level' }
            elseif (-not $cotw -and ([string] (Get-OptionalValue $existing @('existing')) -cne 'Absent' -or $facts)) { $problems += 'inventory: an existing Fly reported on Flight alone' }
            $hooks = Get-SpellCheckData $Result 'fly inventory: Flight''s spell hooks'
            if (-not (Test-SpellField $hooks 'before') -or -not (Test-SpellField $hooks 'after') -or [string] (Get-RawProperty $hooks 'before') -cne '' -or [string] (Get-RawProperty $hooks 'after') -cne '' -or
                (Get-RawProperty $hooks 'textPresent') -ne $false -or (Get-RawProperty $hooks 'unloadReturned') -ne $true) { $problems += 'inventory: the spell hooks or text were not shown absent before and after the unload' }
        }
        's13-spell-survey' {
            $reg = Get-SpellCheckData $Result 'fly survey: registration'
            $expected = if ($cotw) { 'RegisteredUnlisted' } else { 'Listed' }
            if ([string] (Get-OptionalValue $reg @('registration')) -cne $expected -or (Get-OptionalValue $reg @('callOfTheWildVerified')) -ne $cotw) { $problems += "survey: the registration is not $expected for this stack" }
            $surveyBookList = Get-SpellArray (Get-SpellCheckData $Result 'fly survey: wizard-list spellbooks') 'spellbooks'
            $surveyBooks = @($surveyBookList | ForEach-Object { [string] $_ })
            $wantSurveyBooks = if ($cotw) { $script:CotwWizardBooks } else { $script:VanillaWizardBooks }
            if ((($surveyBooks | Sort-Object) -join ',') -cne (($wantSurveyBooks | Sort-Object) -join ',')) { $problems += "survey: the spellbooks on the Sorcerer/Wizard list are not this stack's: [$($surveyBooks -join ', ')]" }
            $objects = Get-SpellCheckData $Result 'fly survey: one object per Flight GUID'
            $abilityObjects = Get-SpellArray $objects 'ability'; $buffObjects = Get-SpellArray $objects 'buff'
            if ($null -eq $abilityObjects -or $null -eq $buffObjects -or ($abilityObjects -join ',') -cne 'KingmakerFlightFlyAbility|Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility' -or
                ($buffObjects -join ',') -cne 'KingmakerFlightFlyBuff|Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff') { $problems += 'survey: one object per Flight GUID was not observed' }
            $genuine = Get-SpellCheckData $Result 'fly survey: genuine Fly'
            $expectedFly = if ($cotw) { "FlyAbility|$($g.ability)" } else { "KingmakerFlightFlyAbility|$($g.ability)" }
            $level3 = Get-SpellArray $genuine 'wizardLevel3'
            if ($null -eq $level3 -or ($level3 -join ',') -cne $expectedFly -or (Get-RawProperty $genuine 'debugJumpsPresentAndExcluded') -ne $true) { $problems += "survey: the only Fly at Sorcerer/Wizard 3 was not observed as $expectedFly" }
            $graph = Get-SpellCheckData $Result 'fly survey: graph'
            $expectGraph = @{ matches = $true; type = 'Spell'; range = 'Touch'; action = 'Standard'; school = 'Transmutation'; list = 'WizardSpellList@3'; durationRate = 'Minutes'; fromSpell = $true; dispellable = $true; buffFxLinks = $true; buffFromSpellFlag = $true }
            foreach ($k in $expectGraph.Keys) { if (-not (Test-SpellField $graph $k) -or (Get-RawProperty $graph $k) -cne $expectGraph[$k]) { $problems += "survey: Flight's Fly graph's $k was not measured as $($expectGraph[$k])" } }
            $lists = Get-SpellCheckData $Result 'fly survey: lists'
            $expectedNames = @(if (-not $cotw) { $script:StandaloneFlyLists })
            $expectedRows = @($expectedNames | ForEach-Object { "$_@3" } | Sort-Object) -join ','
            $actual = @(Get-SpellItems $lists 'lists' | Sort-Object) -join ','
            $registered = @(Get-SpellItems $reg 'listed' | Sort-Object) -join ','
            if ($null -eq (Get-SpellArray $lists 'lists') -or $null -eq (Get-SpellArray $reg 'listed') -or
                $actual -cne $expectedRows -or $registered -cne (($expectedNames | Sort-Object) -join ',') -or
                (Get-RawProperty $lists 'duplicates') -ne 0 -or (Get-RawProperty $lists 'entries') -ne $expectedNames.Count) {
                $problems += "survey: Flight's Fly is on [$actual], expected [$expectedRows] once each"
            }
            $hooks = Get-SpellCheckData $Result 'fly survey: Flight''s spell hooks'
            if (-not (Test-SpellField $hooks 'after') -or [string] (Get-RawProperty $hooks 'after') -cne '' -or [string] (Get-OptionalValue $hooks @('before')) -cne 'localization' -or (Get-RawProperty $hooks 'unloadReturned') -ne $true) { $problems += 'survey: the spell hooks were not localization only, then none after the unload' }
        }
        's13-spell-cast' {
            $wl = Get-SpellCheckData $Result 'fly cast: a Wizard learns Fly'
            $wLast = @(Get-OptionalValue $wl @('levels'))[-1]
            if ((Get-RawProperty $wl 'casterLevel') -ne 5 -or (Get-RawProperty $wl 'known') -ne $true -or (Get-RawProperty $wl 'level') -ne 3 -or [string] (Get-RawProperty $wLast 'class') -cne 'WizardClass' -or
                (Get-RawProperty $wLast 'classLevel') -ne 5 -or (Get-RawProperty $wLast 'listLevel') -ne 3 -or (Get-RawProperty $wLast 'offeredAtLevel3') -ne $true -or (Get-RawProperty $wLast 'selected') -ne $true) { $problems += 'cast: the Wizard''s level-up selection of Fly was not measured' }
            $sl = Get-SpellCheckData $Result 'fly cast: a Sorcerer learns Fly'
            $sLast = @(Get-OptionalValue $sl @('levels'))[-1]
            if ((Get-RawProperty $sl 'casterLevel') -ne 6 -or [string] (Get-RawProperty $sLast 'class') -cne 'SorcererClass' -or (Get-RawProperty $sLast 'classLevel') -ne 6 -or
                (Get-RawProperty $sLast 'offeredAtLevel3') -ne $true -or (Get-RawProperty $sLast 'selected') -ne $true) { $problems += 'cast: the Sorcerer''s level-up selection of Fly was not measured' }
            # Stage B: the effect is the recipient's flight source (the stack's Fly buff), and the cast alone lifts no one.
            $grounded = Get-SpellCheckData $Result 'fly cast: the effect is a flight source'
            $flyBuff = if ($cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
            if ([string] (Get-RawProperty $grounded 'activeSource') -cne $flyBuff -or (Get-RawProperty $grounded 'flyHeight') -ne 0) { $problems += 'cast: the effect as a grounded flight source was not measured' }
            $control = Get-SpellCheckData $Result 'fly cast: negative control'
            if ((Get-RawProperty $control 'injected') -ne $true -or (Get-RawProperty $control 'recognized') -ne $false) { $problems += 'cast: the injection control was not measured' }
            $prep = Get-SpellCheckData $Result 'fly cast: the Wizard prepares Fly'
            if ((Get-RawProperty $prep 'availableBeforeRest') -ne 0 -or (Get-RawProperty $prep 'availableAfterRest') -ne 1) { $problems += 'cast: the Wizard''s preparation (none before the rest, one after) was not measured' }
            $cancel = Get-SpellCheckData $Result 'fly cast: a cancelled cast'
            $cancelEffects = Get-SpellArray $cancel 'effects'
            if ((Get-RawProperty $cancel 'actedBeforeCancel') -ne $false -or (Get-RawProperty $cancel 'available') -ne 1 -or $null -eq $cancelEffects -or $cancelEffects.Count -ne 0) { $problems += 'cast: the cancelled cast was not shown to spend and apply nothing' }
            $w = Get-SpellCheckData $Result 'fly cast: the Wizard''s cast spends one prepared slot'
            $e = Get-SpellEffect ([string] @(Get-OptionalValue $w @('effects'))[0])
            $main = [string] (Get-OptionalValue $w @('mainCharacter'))
            if (-not $w -or -not $e -or @(Get-OptionalValue $w @('effects')).Count -ne 1 -or $e.owner -cne $owner -or $e.caster -cne [string] (Get-OptionalValue $w @('caster')) -or
                -not $main -or [string] (Get-OptionalValue $w @('recipient')) -cne $main -or $main -ceq $e.caster -or $e.level -cne '5' -or $e.seconds -le 280 -or $e.seconds -gt 300 -or $e.fromSpell -cne 'True' -or $e.dispellable -cne 'True') {
                $problems += 'cast: the Wizard''s effect is missing or not from the Wizard on the main character at CL 5 for at most 5 minutes'
            }
            if ((Get-RawProperty $w 'availableBefore') -ne 1 -or (Get-RawProperty $w 'availableAfter') -ne 0) { $problems += 'cast: the Wizard''s cast did not spend exactly its one prepared slot' }
            $s = Get-SpellCheckData $Result 'fly cast: the Sorcerer''s self cast'
            $se = Get-SpellEffect ([string] @(Get-OptionalValue $s @('effects'))[0])
            if (-not $s -or -not $se -or $se.owner -cne $owner -or $se.caster -cne [string] (Get-OptionalValue $s @('caster')) -or [string] (Get-OptionalValue $s @('recipient')) -cne $se.caster -or
                $se.level -cne '6' -or $se.seconds -le 340 -or $se.seconds -gt 360) { $problems += 'cast: the Sorcerer''s self effect is missing or not at CL 6' }
            $before = Get-RawProperty $s 'usesBefore'; $after = Get-RawProperty $s 'usesAfter'
            if (-not ($before -is [int] -or $before -is [long]) -or -not ($after -is [int] -or $after -is [long]) -or $after -ne $before - 1) { $problems += 'cast: the Sorcerer''s cast did not spend exactly one 3rd-level use' }
            $d = Get-SpellCheckData $Result 'fly cast: a real Dispel Magic removes the exact Fly instance'
            $dRules = Get-SpellArray $d 'rules'; $failed = Get-RawProperty $d 'failedRolls'
            if ($null -eq $dRules -or @($dRules | Where-Object { (Get-RawProperty $_ 'success') -eq $true -and (Get-RawProperty $_ 'exact') -eq $true }).Count -ne 1 -or
                @($dRules | Where-Object { (Get-RawProperty $_ 'exact') -ne $true }).Count -gt 0 -or -not ($failed -is [int] -or $failed -is [long]) -or
                $failed -ne @($dRules | Where-Object { (Get-RawProperty $_ 'success') -ne $true }).Count -or (Get-RawProperty $d 'grounded') -ne $true) {
                $problems += 'cast: the dispel (one successful exact rule, its failed rolls, the target grounded) was not measured'
            }
        }
        's13-fly-play-open' { $problems += @(Get-FlyPlayProblems (Get-StageRecord $Result 'fly-play') $cotw) }
        's13-fly-landing-open' { $problems += @(Get-FlyLandingProblems (Get-StageRecord $Result 'fly-landing') $cotw) }
        's13-fly-wrong-icon-open' { $problems += @(Get-FlyWrongIconProblems (Get-StageRecord $Result 'fly-wrong-icon') $cotw) }
        's13-fly-budget-open' { $problems += @(Get-FlyBudgetProblems (Get-StageRecord $Result 'fly-budget') $cotw $false) }
        's13-fly-budget-pilot-open' { $problems += @(Get-FlyBudgetProblems (Get-StageRecord $Result 'fly-budget') $cotw $true) }
        's13-fly-unrequested-open' { $problems += @(Get-FlyUnrequestedProblems (Get-StageRecord $Result 'fly-unrequested') $cotw) }
        's14-fly-saved-open' { $problems += @(Get-FlyLifecycleProblems $Result $cotw $false) }
        's14-fly-delayed-open' { $problems += @(Get-FlyLifecycleProblems $Result $cotw $true) }
        's14-fly-ordinary-open' { $problems += @(Get-FlyOrdinaryProblems $Result (Get-StageRecord $Result 'fly-ordinary') $cotw) }
        's13-fly-descent-open' { $problems += @(Get-FlyDescentProblems (Get-StageRecord $Result 'fly-descent') $cotw) }
        's13-fly-descent-turn-open' { $problems += @(Get-FlyDescentTurnProblems $Result (Get-StageRecord $Result 'fly-descent-turn') $cotw) }
        's13-fly-controls-open' { $problems += @(Get-FlyControlsProblems $Result $cotw $owner $false) }
        's13-fly-controls-pilot-open' { $problems += @(Get-FlyControlsProblems $Result $cotw $owner $true) }
        's13-fly-pad-open' { $problems += @(Get-FlyPadProblems $Result $cotw $owner) }
        's13-fly-realtime-open' { $problems += @(Get-FlyRealTimeProblems $Result $cotw $owner) }
        's13-fly-crossing' { $problems += @(Get-FlyControlsSetupProblems $Result $cotw $owner); $problems += @(Get-FlyCrossingProblems $Result) }
        's13-air-*' { $problems += @(Get-AirTrialProblems $Scenario $Result $cotw $owner) }
        's13-learn-*' {
            $trial = Get-OptionalValue $Result @('trial')
            $outcome = [string] (Get-OptionalValue $trial @('outcome'))
            $walk = (Get-OptionalValue $trial @('walk', 'ok')) -eq $true
            $unresolved = Get-SpellArray $trial 'unresolvedGuids'
            if ($null -eq $unresolved -or -not (Test-SpellField $trial 'archiveReferences')) { $problems += 'missing-mod: the unresolved-GUID scan or the archive references are missing' }
            $problems += @(Get-LoadDiagnosticProblems $trial)
            if ($Scenario -ceq 's13-learn-absent' -and -not $cotw) {
                $refs = Get-OptionalValue $trial @('archiveReferences', 'party.json')
                $flightRefs = if (@($refs).Count -eq 4) { [int] @($refs)[0] + [int] @($refs)[1] } else { 0 }
                $sorted = @($unresolved | ForEach-Object { [string] $_ } | Sort-Object) -join ','
                if ($outcome -cne 'refused' -or -not (Test-SpellField $trial 'refusalProblem') -or $null -ne (Get-OptionalValue $trial @('refusalProblem')) -or
                    [string] (Get-OptionalValue $trial @('inputSha256')) -notmatch '\A[0-9a-f]{64}\z' -or [string] (Get-OptionalValue $trial @('inputAfterSha256')) -notmatch '\A[0-9a-f]{64}\z' -or
                    (Get-OptionalValue $trial @('loadGameException')) -ne $true -or -not (Get-OptionalValue $trial @('loadProblem')) -or $flightRefs -le 0 -or
                    $sorted -cne ((@($g.ability, $g.buff) | Sort-Object) -join ',') -or (Get-RawProperty $trial 'requests') -ne 0 -or (Get-RawProperty $trial 'prepared') -ne 0 -or (Get-RawProperty $trial 'denied') -ne 0) {
                    $problems += 'missing-mod: the Flight-alone refusal is not the clean, archive-proven refusal with its diagnostics'
                }
                # The affirmative archive comparison, consistent with the recorded hashes.
                $comparison = [string] (Get-OptionalValue $trial @('archiveComparison'))
                $after = [string] (Get-OptionalValue $trial @('inputAfterSha256')); $inputHash = [string] (Get-OptionalValue $trial @('inputSha256'))
                if ((Get-RawProperty $trial 'archiveUnchanged') -ne $true -or [string] (Get-OptionalValue $trial @('countedHash')) -cne $after -or
                    -not (($comparison -ceq 'byte-identical' -and $after -ceq $inputHash) -or ($comparison -ceq 'load counter only' -and $after -cne $inputHash))) {
                    $problems += 'missing-mod: the refusal''s archive comparison is absent, negative or inconsistent with its hashes'
                }
            }
            elseif ($Scenario -ceq 's13-learn-write') {
                if ($outcome -cne 'loaded' -or -not (Get-OptionalValue $trial @('archive', 'sha256')) -or $null -ne (Get-OptionalValue $trial @('loadProblem'))) { $problems += 'missing-mod writer: the fixture did not load cleanly or the archive was not recorded' }
                $problems += @(Get-SpellBaselineProblems (Get-OptionalValue $trial @('state')) $cotw)
                $levels = @(Get-SpellCheckData $Result 'save: learned through level-up' | Where-Object { $null -ne $_ })
                $chosen = @($levels | Where-Object { (Get-RawProperty $_ 'selected') -eq $true -and (Get-RawProperty $_ 'offeredAtLevel3') -eq $true -and (Get-RawProperty $_ 'listLevel') -eq 3 })
                $at = { param($class, $level) @($chosen | Where-Object { [string] (Get-RawProperty $_ 'class') -ceq $class -and (Get-RawProperty $_ 'classLevel') -eq $level }).Count }
                if ($chosen.Count -ne 2 -or (& $at 'WizardClass' 5) -ne 1 -or (& $at 'SorcererClass' 6) -ne 1) {
                    $problems += 'missing-mod writer: the level-up selections (Fly offered and chosen at Wizard 5 and Sorcerer 6) were not recorded'
                }
            }
            else {
                $party = Get-SpellArray (Get-OptionalValue $trial @('state')) 'party'
                if ($outcome -cne 'loaded' -or -not (Test-SpellField $trial 'difference') -or $null -ne (Get-OptionalValue $trial @('difference')) -or -not $walk -or
                    $null -eq $unresolved -or $unresolved.Count -ne 0 -or $null -ne (Get-OptionalValue $trial @('loadProblem')) -or $null -eq $party -or $party.Count -lt 4) {
                    $problems += 'missing-mod reader: not loaded as saved (an affirmative comparison), with no unresolved blueprint or load warning, and walked'
                }
                # After adding the provider, all learned spells and active effects still belong to Flight.
                $added = $Scenario -cin @('s13-learn-added','s13-learn-pair-off-write','s13-learn-pair-on-write')
                $reload = $Scenario -cin @('s13-learn-pair-off-read','s13-learn-pair-on-read')
                if (-not $reload) {
                    $problems += @(Get-SpellBaselineProblems (Get-OptionalValue $trial @('state')) ($cotw -and -not $added) 'missing-mod reader')
                }
                if ($added -and (Get-RawProperty $trial 'addedProviderMembers') -ne 4) {
                    $problems += 'missing-mod reader: expected exactly four provider grant sets'
                }
                if ($added -or $reload) {
                    if (-not $cotw) { $problems += 'Fly pair requires pinned provider' }
                    $problems += @(Get-FlyPairProblems $Scenario $trial)
                }
                if ($Scenario -ceq 's13-learn-absent-reload' -and (-not $cotw -or (Get-RawProperty $trial 'requests') -ne 0 -or
                    (Get-RawProperty $trial 'prepared') -ne 0 -or (Get-RawProperty $trial 'denied') -ne 0)) {
                    $problems += 'missing-mod reader: the reload must be read-only with the verified provider'
                }
                if ($Scenario -ceq 's13-learn-absent-write') {
                    if (-not (Get-OptionalValue $trial @('archive', 'sha256'))) { $problems += 'missing-mod absent writer: no archive' }
                    # The party it saved, after its walk: the record the returning reader is compared with. The same party as
                    # loaded (members, spellbooks, shortcuts and effects), still the baseline.
                    $walked = Get-OptionalValue $trial @('afterWalk')
                    $problems += @(Get-SpellBaselineProblems $walked $cotw 'missing-mod absent writer after its walk')
                    $loadedParty = Get-SpellArray (Get-OptionalValue $trial @('state')) 'party'
                    $before = @{}; foreach ($m in $loadedParty) { $before[[string] $m.unit] = $m }
                    $afterParty = Get-SpellArray $walked 'party'
                    if ($null -eq $afterParty) { $afterParty = @() }
                    if ($afterParty.Count -ne $before.Count -or @($afterParty | Where-Object {
                            $m0 = $before[[string] $_.unit]
                            -not $m0 -or ($_.books | ConvertTo-Json -Depth 8 -Compress) -cne ($m0.books | ConvertTo-Json -Depth 8 -Compress) -or (@($_.bar) -join ';') -cne (@($m0.bar) -join ';') -or @($_.flyEffects).Count -ne @($m0.flyEffects).Count -or
                            ($_.state | ConvertTo-Json -Depth 8 -Compress) -cne ($m0.state | ConvertTo-Json -Depth 8 -Compress)
                        }).Count -gt 0) { $problems += 'missing-mod absent writer: the party after its walk is not the party it loaded' }
                }
                if ($Scenario -like 's13-learn-absent*' -and -not $cotw) { $problems += 'missing-mod: a Flight-alone absent load cannot pass as loaded' }
            }
        }
    }
    return $problems
}

function Get-SourceSurveyProblems($Result) {
    $survey = Get-OptionalValue $Result @('sourceSurvey')
    if (-not $survey) { return @('source survey observation missing') }
    $problems = @()
    $scanned = Get-RawProperty $survey 'blueprintsScanned'
    # The whole pinned library: the absence claims hold only for a scan of all of it.
    if (-not ($scanned -is [int] -or $scanned -is [long]) -or $scanned -ne 81301) { $problems += "source survey scanned $scanned blueprints, not the pinned installation's 81301" }
    $toggleFailures = Get-RawProperty $survey 'toggleScanReadFailures'
    if (-not ($toggleFailures -is [int] -or $toggleFailures -is [long]) -or $toggleFailures -ne 0) { $problems += "source survey: the toggle scan had unreadable abilities ('$toggleFailures'), so absence of a mutagen toggle is unproven" }
    $registry = Get-OptionalValue $survey @('registry')
    $ready = Get-RawProperty $registry 'ready'
    if (-not ($ready -is [bool]) -or -not $ready) { $problems += 'source survey: the product did not report every source resolved (ready is not the Boolean true)' }
    $crossChecked = Get-RawProperty $registry 'crossChecked'
    if (-not ($crossChecked -is [int] -or $crossChecked -is [long]) -or $crossChecked -ne $script:WingsSourceGuids.Count) { $problems += "source survey: crossChecked is '$crossChecked', expected $($script:WingsSourceGuids.Count)" }
    # The raw value exactly as parsed: an array of exactly 14 entries, each an object (no flattening, so a nested array or
    # an extra empty array is an entry of the wrong shape).
    $rawValue = Get-RawProperty $registry 'sources'
    $sources = @()
    if ($null -eq $rawValue -or $rawValue -is [string] -or -not ($rawValue -is [System.Collections.IList])) { $problems += 'source survey: sources is not an array' }
    else {
        if ($rawValue.Count -ne $script:WingsSourceGuids.Count) { $problems += "source survey reports $($rawValue.Count) source entries, expected $($script:WingsSourceGuids.Count)" }
        foreach ($item in $rawValue) {
            if ($item -is [System.Management.Automation.PSCustomObject]) { $sources += $item } else { $problems += 'source survey: a source entry is not an object' }
        }
    }
    $candidates = Get-RawProperty $survey 'candidateFacts'
    if (-not ($candidates -is [int] -or $candidates -is [long]) -or $candidates -ne $script:PublishedCandidates) { $problems += "source survey: candidate facts '$candidates', not the published $($script:PublishedCandidates)" }
    $flyer = Get-RawProperty $survey 'flyer'
    $flyerRace = Get-RawProperty $flyer 'race'
    if (-not ($flyerRace -is [string]) -or [string]::IsNullOrEmpty($flyerRace)) { $problems += 'source survey: the flyer observation (race) was not recorded' }
    foreach ($list in @('classes', 'features', 'buffs', 'activatable')) {
        $value = Get-RawProperty $flyer $list
        if ($null -eq $value -or $value -is [string] -or -not ($value -is [System.Collections.IList])) { $problems += "source survey: the flyer's $list were not recorded" }
    }
    $names = Get-RawProperty $survey 'candidateNames'
    if ($null -eq $names -or -not ($names -is [System.Collections.IList])) { $problems += 'source survey: the candidate fact names were not recorded' }
    else { foreach ($guid in $script:WingsSourceGuids) { if (-not (@($names) -ccontains $script:WingsSourceNames[$guid])) { $problems += "source survey: candidate $($script:WingsSourceNames[$guid]) was not recorded" } } }
    # The detailed candidate rows reconcile with the count and the names: one object row per candidate, each with a
    # string name, GUID and type, and every Wings source among them under its own GUID.
    $rows = Get-RawProperty $survey 'candidateRows'
    if ($null -eq $rows -or $rows -is [string] -or -not ($rows -is [System.Collections.IList])) { $problems += 'source survey: the candidate rows were not recorded' }
    else {
        if ($rows.Count -ne $candidates) { $problems += "source survey: $($rows.Count) candidate rows for a count of $candidates" }
        foreach ($row in $rows) {
            if (-not ($row -is [System.Management.Automation.PSCustomObject]) -or -not ((Get-RawProperty $row 'name') -is [string]) -or -not ((Get-RawProperty $row 'guid') -is [string]) -or -not ((Get-RawProperty $row 'type') -is [string])) { $problems += 'source survey: a candidate row lacks a string name, GUID or type'; break }
        }
        foreach ($guid in $script:WingsSourceGuids) {
            if (@($rows | Where-Object { (Get-RawProperty $_ 'guid') -ceq $guid -and (Get-RawProperty $_ 'name') -ceq $script:WingsSourceNames[$guid] -and (Get-RawProperty $_ 'type') -ceq 'BlueprintBuff' }).Count -ne 1) { $problems += "source survey: candidate row for $($script:WingsSourceNames[$guid]) missing" }
        }
    }
    # The full row list reconciles with the full name list, in order.
    if ($rows -is [System.Collections.IList] -and $names -is [System.Collections.IList]) {
        if ($rows.Count -ne $names.Count) { $problems += 'source survey: the candidate rows do not match the candidate names' }
        else { for ($i = 0; $i -lt $rows.Count; $i++) { $n = $names[$i]; if (-not ($n -is [string]) -or (Get-RawProperty $rows[$i] 'name') -cne $n) { $problems += "source survey: candidate row $i does not match name $i"; break } } }
        $guids = @(foreach ($row in $rows) { [string](Get-RawProperty $row 'guid') })
        if (@($guids | Sort-Object -Unique).Count -ne $guids.Count) { $problems += 'source survey: a candidate GUID appears in more than one row' }
    }
    # Each Wings source's detailed entry carries exactly the three graph components, by type.
    $wingsDetails = Get-RawProperty $survey 'candidateDetails'
    if (-not ($wingsDetails -is [System.Collections.IList])) { $wingsDetails = @() }
    if ($true) {
        foreach ($guid in $script:WingsSourceGuids) {
            $d = @(foreach ($x in $wingsDetails) { if ($x -is [System.Management.Automation.PSCustomObject] -and (Get-RawProperty $x 'guid') -ceq $guid) { $x } })
            $comps = if ($d.Count -eq 1) { Get-RawProperty $d[0] 'components' } else { $null }
            $types = if ($comps -is [System.Collections.IList]) { @(foreach ($c in $comps) { [string](Get-RawProperty $c 'type') }) | Sort-Object } else { @() }
            if (($types -join ',') -cne 'ACBonusAgainstAttacks,AddConditionImmunity,BuffDescriptorImmunity') { $problems += "source survey: the detailed entry for $($script:WingsSourceNames[$guid]) lacks the three graph components" }
            elseif (((@(foreach ($c in $comps) { Get-WingsComponentSignature $c }) | Sort-Object) -join '|') -cne ((@($script:WingsGraph) | Sort-Object) -join '|')) { $problems += "source survey: the signatures rebuilt from $($script:WingsSourceNames[$guid])'s own fields are not the pinned Wings graph" }
            elseif ($comps -is [System.Collections.IList]) {
                # Every field each signature reads is present in the receipt's own detail.
                $required = @{ 'ACBonusAgainstAttacks' = @('ArmorClassBonus', 'AgainstMeleeOnly', 'AgainstRangedOnly', 'Descriptor', 'Value', 'NotTouch', 'OnlyAttacksOfOpportunity', 'CheckArmorCategory', 'NoShield'); 'AddConditionImmunity' = @('Condition'); 'BuffDescriptorImmunity' = @('Descriptor', 'CheckFact', 'IgnoreFeature') }
                foreach ($c in $comps) {
                    $fields = Get-RawProperty $c 'fields'; $ctype = [string](Get-RawProperty $c 'type')
                    foreach ($f in $required[$ctype]) { if ($null -eq $fields -or $null -eq $fields.PSObject.Properties[$f]) { $problems += "source survey: $($script:WingsSourceNames[$guid]) $ctype detail lacks the field $f"; break } }
                }
            }
        }
    }
    # The fixture's flyer: the Human test fighter, Fighter 1, with no Wings buff or toggle.
    if ($flyerRace -cne 'HumanRace') { $problems += "source survey: the flyer's race '$flyerRace' is not the fixture's HumanRace" }
    $flyerName = Get-RawProperty $flyer 'name'
    if (-not ($flyerName -is [string]) -or $flyerName -cne 'Flight Tester') { $problems += "source survey: the flyer '$(Get-RawProperty $flyer 'name')' is not the fixture's Flight Tester" }
    $classes = Get-RawProperty $flyer 'classes'
    if (-not ($classes -is [System.Collections.IList]) -or (@($classes) -join ',') -cne 'FighterClass 1') { $problems += "source survey: the flyer's classes '$(@($classes) -join ',')' are not the fixture's FighterClass 1" }
    foreach ($list in @('buffs', 'activatable', 'features')) {
        $value = Get-RawProperty $flyer $list
        if ($value -is [System.Collections.IList] -and @($value | Where-Object { ([string]$_) -match 'Wings' }).Count -gt 0) { $problems += "source survey: the fixture flyer already has Wings ($list)" }
    }
    # The published Airborne count and Fly inventory come from this receipt: a complete scan of the pinned feature, and
    # exactly the two abilities the ledger names.
    $airborne = Get-RawProperty $survey 'airborne'
    $complete = Get-RawProperty $airborne 'complete'; $units = Get-RawProperty $airborne 'units'; $airborneGuid = Get-RawProperty $airborne 'guid'
    if (-not ($airborneGuid -is [string]) -or $airborneGuid -cne '70cffb448c132fa409e49156d013b175' -or -not ($complete -is [bool]) -or -not $complete -or -not ($units -is [int] -or $units -is [long]) -or $units -ne 67) { $problems += "source survey: the Airborne count is not a complete scan of the pinned feature finding the published 67 (complete '$complete', units '$units')" }
    $fly = Get-RawProperty $survey 'abilitiesNamedFly'
    $flyOk = $fly -is [System.Collections.IList] -and $fly.Count -eq 2
    if ($flyOk) { $flyNames = @(foreach ($f in $fly) { if ($f -is [string]) { $f } }); $flyOk = $flyNames.Count -eq 2 -and (@($flyNames | Sort-Object) -join '|') -ceq 'FlyTest|FlyTrampleTest' }
    if (-not $flyOk) { $problems += 'source survey: the Fly inventory is not exactly the two strings FlyTest and FlyTrampleTest' }
    $ruledOut = Get-RawProperty $survey 'ruledOutNamesFound'
    if (-not ($ruledOut -is [System.Collections.IList]) -or $ruledOut.Count -ne 0) { $problems += "source survey: blueprints with a name the ledger rules out were found or not recorded ('$(@($ruledOut) -join ',')')" }
    # The detailed candidate facts (fields and components) are in this same receipt and match the rows.
    $details = Get-RawProperty $survey 'candidateDetails'
    if (-not ($details -is [System.Collections.IList]) -or $details.Count -ne $candidates) { $problems += 'source survey: the detailed candidate facts are missing or do not match the count' }
    else {
        for ($i = 0; $i -lt $details.Count; $i++) {
            $d = $details[$i]
            $ok = $d -is [System.Management.Automation.PSCustomObject] -and (Get-RawProperty $d 'components') -is [System.Collections.IList] -and (Get-RawProperty $d 'fields') -is [System.Management.Automation.PSCustomObject] -and $rows -is [System.Collections.IList] -and $i -lt $rows.Count
            if ($ok) { foreach ($key in @('name', 'guid', 'type')) { $dv = Get-RawProperty $d $key; if (-not ($dv -is [string]) -or $dv -cne (Get-RawProperty $rows[$i] $key)) { $ok = $false } } }
            if (-not $ok) { $problems += "source survey: detailed candidate $i lacks its fields or components, or does not match its row by name, GUID and type"; break }
        }
    }
    # The stock fixture has no Wings: its active-source lookup must have completed and found none.
    $flyerSource = Get-RawProperty $registry 'flyerActiveSource'
    if (-not ($flyerSource -is [string]) -or $flyerSource -cne 'none') { $problems += "source survey: the flyer's active-source lookup reported '$flyerSource', expected a completed lookup with none" }
    foreach ($guid in $script:WingsSourceGuids) {
        $entry = @($sources | Where-Object { $g = Get-RawProperty $_ 'guid'; $g -is [string] -and $g -ceq $guid })
        if ($entry.Count -ne 1) { $problems += "source survey: $guid not reported exactly once as a string GUID"; continue }
        $e = $entry[0]
        $expectedName = $script:WingsSourceNames[$guid]
        $verdict = Get-RawProperty $e 'verdict'
        if (-not ($verdict -is [string]) -or $verdict -cne 'ok') { $problems += "source survey: $guid verdict '$verdict'" }
        foreach ($field in @('name', 'surveyName')) {
            $value = Get-RawProperty $e $field
            if (-not ($value -is [string]) -or $value -cne $expectedName) { $problems += "source survey: $guid $field is '$value', expected $expectedName" }
        }
        $type = Get-RawProperty $e 'surveyType'
        if (-not ($type -is [string]) -or $type -cne 'BlueprintBuff') { $problems += "source survey: $guid surveyType is '$type', not BlueprintBuff" }
        $exact = Get-RawProperty $e 'surveyExactType'
        if (-not ($exact -is [bool]) -or -not $exact) { $problems += "source survey: $guid is not the game's exact BlueprintBuff type (surveyExactType '$exact')" }
        $toggle = Get-RawProperty $e 'toggle'
        $expectedToggle = if ($guid -ceq $script:MutagenGuid) { 'none' } else { 'ok' }
        if (-not ($toggle -is [string]) -or $toggle -cne $expectedToggle) { $problems += "source survey: $guid toggle '$toggle', expected '$expectedToggle'" }
        if ($guid -ceq $script:MutagenGuid) {
            # No toggle identity for the mutagen: the field present and explicitly null.
            if ($null -eq $e.PSObject.Properties['toggleAbility'] -or $null -ne (Get-RawProperty $e 'toggleAbility')) { $problems += 'source survey: the mutagen row reports a toggle identity (or omits the field)' }
        }
        if ($guid -cne $script:MutagenGuid) {
            $identity = Get-RawProperty $e 'toggleAbility'
            $pin = $script:WingsToggles[$guid] -split '\|'
            $idName = Get-RawProperty $identity 'name'; $idGuid = Get-RawProperty $identity 'guid'; $idApplies = Get-RawProperty $identity 'applies'
            if (-not ($identity -is [System.Management.Automation.PSCustomObject]) -or -not ($idName -is [string]) -or -not ($idGuid -is [string]) -or -not ($idApplies -is [string]) -or $idName -cne $pin[0] -or $idGuid -cne $pin[1] -or $idApplies -cne $guid) { $problems += "source survey: $guid's toggle is not the pinned $($pin[0]) ($($pin[1])) applying it" }
            # The toggle's activation settings the ledger cites, from its own detail in this receipt.
            $ad = @(foreach ($x in $wingsDetails) { if ($x -is [System.Management.Automation.PSCustomObject] -and (Get-RawProperty $x 'guid') -ceq $pin[1]) { $x } })
            $af = if ($ad.Count -eq 1 -and (Get-RawProperty $ad[0] 'name') -ceq $pin[0] -and (Get-RawProperty $ad[0] 'type') -ceq 'BlueprintActivatableAbility') { Get-RawProperty $ad[0] 'fields' } else { $null }
            $str = { param($o, $n, $v) $x = Get-RawProperty $o $n; $x -is [string] -and $x -ceq $v }
            $bool = { param($o, $n, $v) $x = Get-RawProperty $o $n; $x -is [bool] -and $x -eq $v }
            $settingsOk = $null -ne $af -and (& $str $af 'Group' 'Wings') -and (& $str $af 'ActivationType' 'Immediately') -and (& $bool $af 'IsOnByDefault' $true) -and (& $bool $af 'DeactivateImmediately' $true)
            if ($settingsOk) { foreach ($off in @('OnlyInCombat', 'DeactivateIfCombatEnded', 'DeactivateIfOwnerDisabled', 'DeactivateIfOwnerUnconscious')) { if (-not (& $bool $af $off $false)) { $settingsOk = $false } } }
            if ($settingsOk) { $settingsOk = & $str (Get-RawProperty $af 'Buff') 'guid' $guid }
            # The mutagen lockout the ledger cites: RestrictionHasFact(BuffWingsMutagen, Not) on the toggle.
            if ($settingsOk) {
                $acomps = Get-RawProperty $ad[0] 'components'
                $restriction = @(foreach ($c in @(if ($acomps -is [System.Collections.IList]) { $acomps })) { if ((Get-RawProperty $c 'type') -ceq 'RestrictionHasFact' -and (& $str (Get-RawProperty (Get-RawProperty $c 'fields') 'Feature') 'guid' $script:MutagenGuid) -and (& $bool (Get-RawProperty $c 'fields') 'Not' $true)) { $c } })
                if ($restriction.Count -ne 1) { $problems += "source survey: $($pin[0]) does not carry RestrictionHasFact(BuffWingsMutagen, Not)" }
            }
            if (-not $settingsOk) { $problems += "source survey: $($pin[0])'s recorded activation settings are not the ledger's (Wings group, Immediately, on by default, deactivate immediately, no combat or owner conditions, applying its buff)" }
        }
        $applying = Get-RawProperty $e 'abilitiesApplyingBuff'
        if ($guid -ceq $script:MutagenGuid -and (-not ($applying -is [int] -or $applying -is [long]) -or $applying -ne 0)) { $problems += "source survey: $applying activatable abilities apply the mutagen buff (none expected)" }
        if ($guid -cne $script:MutagenGuid -and (-not ($applying -is [int] -or $applying -is [long]) -or $applying -lt 1)) { $problems += "source survey: no activatable ability was found applying $guid" }
        # Exact types as parsed, not PowerShell's coercions or array unwrapping: a Boolean true, an integer count of 1.
        foreach ($flag in @('independentMatch', 'canonicalObject')) {
            $value = Get-RawProperty $e $flag
            if (-not ($value -is [bool]) -or -not $value) { $problems += "source survey: $guid $flag is not the Boolean true" }
        }
        $count = Get-RawProperty $e 'objectsWithGuid'
        if (-not ($count -is [int] -or $count -is [long]) -or $count -ne 1) { $problems += "source survey: $guid is not exactly one canonical object ($count)" }
        foreach ($field in @('signatures', 'independentSignatures')) {
            $raw = Get-RawProperty $e $field
            $list = @($raw)
            if (-not ($raw -is [array]) -or $list.Count -ne $script:WingsGraph.Count -or @($list | Where-Object { -not ($_ -is [string]) }).Count -gt 0) {
                $problems += "source survey: $guid $field is not an array of $($script:WingsGraph.Count) strings"; continue
            }
            $sorted = @($list | Sort-Object); $expected = @($script:WingsGraph | Sort-Object)
            for ($i = 0; $i -lt $expected.Count; $i++) {
                if ($sorted[$i] -cne $expected[$i]) { $problems += "source survey: $guid $field differs ($($sorted -join '; '))"; break }
            }
        }
    }
    return $problems
}

# Sprint 13 D round 3 (Codex R1-F7 on PR #39): the player's controls and the real-time fallback on the Fly spell. Each run's
# own measurements, bound to the recipient, the Wizard's effect and the stack the run staged, not only its labels.
function Get-FlyControlsSetupProblems($Result, [bool] $Cotw, [string] $Owner) {
    $p = @()
    $buff = if ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
    $setup = Get-SpellCheckData $Result 'fly controls setup:'
    $effects = @(Get-SpellItems $setup 'effects' | ForEach-Object { [string] $_ })
    $e = if ($effects.Count -eq 1) { Get-SpellEffect $effects[0] } else { $null }
    $caster = [string] (Get-RawProperty $setup 'caster'); $recipient = [string] (Get-RawProperty $setup 'recipient')
    if (-not $e -or $e.owner -cne $Owner -or $e.buff -cne $buff -or -not $caster -or $e.caster -cne $caster -or -not $recipient -or $caster -ceq $recipient -or $e.level -cne '5' -or
        $e.active -cne 'True' -or $e.suppressed -cne 'False' -or $e.fromSpell -cne 'True' -or (Get-RawProperty $setup 'grantedWings') -ne 0 -or (Get-RawProperty $setup 'groundedAfterCast') -ne $true) {
        $p += "fly controls: the Wizard's $buff on the wingless recipient (caster level 5, its caster not the recipient, no Wings, still grounded) was not observed"
    }
    $source = Get-OptionalValue $Result @('flightSource')
    $takeoffs = @(Get-SpellItems $source 'takeoffs')
    $grants = Get-SpellArray $source 'grants'
    if ([string] (Get-RawProperty $source 'spellBuff') -cne $buff -or $null -eq $grants -or $grants.Count -ne 0 -or $takeoffs.Count -lt 1 -or
        @($takeoffs | Where-Object { [string] (Get-RawProperty $_ 'boundSource') -cne $buff -or (Get-RawProperty $_ 'bound') -ne $true -or (Get-RawProperty $_ 'activeOwnedByFlyer') -ne $true }).Count -gt 0) {
        $p += "fly controls: every takeoff bound to the flyer's own $buff, with no Wings granted, was not observed"
    }
    $version = Get-DRoundState $setup 'fly controls setup'
    if ($version.problem) { $p += $version.problem }
    foreach ($takeoff in $takeoffs) {
        if (-not $e -or $e.instance -cnotmatch '^-?[0-9]+$' -or (Get-RawProperty $takeoff 'recipientId') -cne $recipient -or
            [string] (Get-RawProperty $takeoff 'effectInstance') -cne $e.instance) { $p += 'fly controls: wrong observed takeoff actor or effect' }
    }
    # Round 4 (Codex R2-F1 of stage D): the source watch saw only the bound instance of the flyer's own effect, never another
    # flyer's, a foreign, substituted, unbound or lost flight.
    $air = Get-RawProperty $source 'airborneSamples'
    $faults = Get-SpellArray $source 'faultSamples'; $losses = Get-SpellArray $source 'losses'
    if (@($takeoffs | Where-Object { (Get-RawProperty $_ 'activeIsBoundInstance') -ne $true -or $null -ne (Get-RawProperty $_ 'otherFlyerActiveSource') }).Count -gt 0 -or
        (Get-RawProperty $source 'allowUnsourcedFlight') -ne $false -or $null -eq $faults -or $faults.Count -ne 0 -or $null -eq $losses -or $losses.Count -ne 0 -or
        -not ((Get-RawProperty $air 'bound') -gt 0) -or @('lost', 'foreign', 'substituted', 'unbound' | Where-Object { (Get-RawProperty $air $_) -ne 0 }).Count -gt 0) {
        $p += "fly controls: the source watch did not see only the flyer's own bound $buff instance"
    }
    return $p
}

function Get-FlyControlsProblems($Result, [bool] $Cotw, [string] $Owner, [bool] $Pilot) {
    $p = @(Get-FlyControlsSetupProblems $Result $Cotw $Owner)
    $glide = @(Get-SpellItems $Result 'stages' | Where-Object { [string] (Get-RawProperty $_ 'label') -ceq 'combat-glide' })
    $record = if ($glide.Count -eq 1) { Get-RawProperty $glide[0] 'combatGlide' } else { $null }
    if ($null -eq $record -or (Get-RawProperty $record 'pilot') -ne $Pilot -or ($Pilot -and [string] (Get-RawProperty $record 'pilotSwitch') -cne 'ok')) { $p += "fly controls: the pilot was not $(if ($Pilot) { 'on' } else { 'off' }) for the destination cells" }
    # The spell's prices (FLY-SPELL.md): 1 m straight up 2; 6 m forward and 1 m up 8 with the pilot off, 7 with it on; level 4 m 4.
    $combined = if ($Pilot) { 7.0 } else { 8.0 }
    $level = Get-SpellCheckData $Result 'destination level:'
    if (-not (Test-Near (Get-RawProperty $level 'quote') 4.0 0.05) -or -not (Test-Near (Get-RawProperty $level 'spent') 4.0 0.15) -or (Get-RawProperty $level 'committed') -ne 1 -or (Get-RawProperty $level 'moves') -ne 1) { $p += 'fly controls: the level 4 m click on the spell (quote and debit 4 m) was not measured' }
    $vertical = Get-SpellCheckData $Result 'destination vertical:'
    if (-not (Test-Near (Get-RawProperty $vertical 'quote') 2.0 0.01) -or -not (Test-Near (Get-RawProperty $vertical 'spent') 2.0 0.002) -or (Get-RawProperty $vertical 'committed') -ne 1) { $p += 'fly controls: the 1 m vertical on the spell (quote and debit 2 m) was not measured' }
    foreach ($cell in $level,$vertical,(Get-SpellCheckData $Result 'destination combined:')) {
        if (-not (Test-Near (Get-RawProperty $cell 'forecastMetres') (12 - [double] (Get-RawProperty $cell 'quote')) 0.01) -or
            -not (Get-RawProperty $cell 'expectedText') -or
            -not ([string] (Get-RawProperty $cell 'label')).Contains([string] (Get-RawProperty $cell 'expectedText'))) {
            $p += 'fly controls: wrong displayed remainder'
        }
    }
    if (-not (Test-ControlBudget $level) -or (Get-RawProperty $level 'shown') -ne $true -or (Get-RawProperty $level 'sequence') -cne 'MoveOnly' -or
        -not (Test-Near (Get-RawProperty $level 'travel') 4 0.15) -or -not (Test-Near (Get-RawProperty $level 'end') 0.5 0.01) -or
        [string] (Get-RawProperty $level 'lastOrder') -cnotmatch '\|MoveOnly\|arrived\.$') { $p += 'fly controls: incomplete level move' }
    if (-not (Test-ControlBudget $vertical) -or (Get-RawProperty $vertical 'approved') -ne $true -or (Get-RawProperty $vertical 'sequence') -cne 'VerticalOnly' -or
        (Get-RawProperty $vertical 'moves') -ne 0 -or (Get-RawProperty $vertical 'rolled') -ne [int] $Pilot -or
        -not (Test-Near (Get-RawProperty $vertical 'end') 1.5 0.01)) { $p += 'fly controls: incomplete vertical move' }
    foreach ($name in 'destination combined:', 'destination first wheel:') {
        $c = Get-SpellCheckData $Result $name
        if (-not (Test-Near (Get-RawProperty $c 'quote') $combined 0.06) -or -not (Test-Near (Get-RawProperty $c 'spent') $combined 0.05)) { $p += "fly controls: $name 6 m forward and 1 m up on the spell at $combined m was not measured" }
        # Round 4 (Codex R2-F1 of stage D): one committed order, settled once, its receipt reconciled at its displayed total.
        $once = if ($name -ceq 'destination combined:') { (Get-RawProperty $c 'committed') -eq 1 -and (Get-RawProperty $c 'settled') -eq 1 } else { (Get-RawProperty $c 'orders') -eq 1 }
        if (-not $once -or (Get-RawProperty $c 'moves') -ne 1 -or -not (Test-ReconciledReceipt $c 6) -or
            (Get-RawProperty $c 'sequence') -cne 'Diagonal' -or (Get-RawProperty $c 'approved') -ne $true -or (Get-RawProperty $c 'settled') -ne 1 -or
            -not (Test-ControlBudget $c) -or -not (Test-Near (Get-RawProperty $c 'target') 1.5 0.01) -or
            -not (Test-Near (Get-RawProperty $c 'end') 1.5 0.01) -or -not (Test-Near (Get-RawProperty $c 'endpointError') 0 0.15) -or
            [string] (Get-RawProperty $c 'lastOrder') -cnotmatch '\|Diagonal\|arrived at 1\.5 m\.$') { $p += "fly controls: $name is not one committed order settled once with a reconciled receipt" }
    }
    $p += @(Get-FlyControlsRound4Problems $Result @('destination level:', 'destination vertical:', 'destination combined:', 'destination first wheel:', 'fly price table:'))
    $table =Get-SpellCheckData $Result 'fly price table:'
    $rows = @(if ($table -is [Array]) { $table } else { @() })
    $want = if ($Pilot) { 4.0, 6.0, 4.0, 2.0, 4.0 } else { 4.0, 8.0, 4.0, 2.0, 5.0 }
    $names = 'level 4 m', '4 m forward and 2 m up', '2 m straight up', '4 m straight down', '4 m forward and 2 m down'
    $kinds = 'MoveOnly', 'Diagonal', 'VerticalOnly', 'VerticalOnly', 'Diagonal'
    if ($rows.Count -ne 5) { $p += 'fly controls: the spell''s price table (five rows) was not measured' }
    else {
        for ($i = 0; $i -lt 5; $i++) {
            $r = $rows[$i]
            $carried = $i -eq 3
            $ok = [string] (Get-RawProperty $r 'name') -ceq $names[$i] -and [string] (Get-RawProperty $r 'sequence') -ceq $kinds[$i] -and (Get-RawProperty $r 'pilot') -eq $Pilot -and
                (Test-Near (Get-RawProperty $r 'available') 12.0 0.002) -and
                (Test-Near (Get-RawProperty $r 'quote') $want[$i] 0.25) -and (Test-Near (Get-RawProperty $r 'quote') ([double] (Get-RawProperty $r 'expected')) 0.05) -and
                (Test-Near (Get-RawProperty $r 'previewSpend') 0.0 0.002) -and (Get-RawProperty $r 'previewRolls') -eq 0 -and (Get-RawProperty $r 'moves') -eq 0
            # A row with a horizontal leg is aimed exactly 4 m level from where the flyer stands, along a straight route (its
            # length within 1 cm of the point's distance).
            if ($i -in 0, 1, 4) { $ok = $ok -and (Test-Near (Get-RawProperty $r 'pointDistance') 4.0 0.2) -and (Test-Near (Get-RawProperty $r 'routeMetres') 4.0 0.2) -and
                (Test-Near (Get-RawProperty $r 'routeMetres') ([double] (Get-RawProperty $r 'pointDistance')) 0.01) }
            # The table excludes bend fees: no sharp turn, bend or turning check in the row's own label, aimed along the heading.
            $label = [string] (Get-RawProperty $r 'label')
            $ok = $ok -and -not $label.Contains('sharp') -and -not $label.Contains('bend') -and -not $label.Contains([string][char]0x00B0) -and (Get-RawProperty $r 'offHeadingDegrees') -is [ValueType] -and [double] (Get-RawProperty $r 'offHeadingDegrees') -lt 5
            if ($carried) { $ok = $ok -and (Get-RawProperty $r 'committed') -eq 1 -and (Test-Near (Get-RawProperty $r 'spent') ([double] (Get-RawProperty $r 'quote')) 0.01) -and (Test-Near (Get-RawProperty $r 'end') 0.5 0.01) }
            else { $ok = $ok -and (Get-RawProperty $r 'committed') -eq 0 -and (Test-Near (Get-RawProperty $r 'spent') 0.0 0.002) -and (Get-RawProperty $r 'previewCleared') -eq $true }
            if (-not $ok) { $p += "fly controls: the price row '$($names[$i])' at the spell's rates ($($want[$i]) m) was not measured" }
        }
    }
    return $p
}

function Get-FlyPadProblems($Result, [bool] $Cotw, [string] $Owner) {
    $p = @(Get-FlyControlsSetupProblems $Result $Cotw $Owner)
    # Pilot off: 1 m straight up 2; a combined 1 m climb H + 2; a level order its path; Land from 2.5 m half the drop.
    $v = Get-SpellCheckData $Result 'pad order VerticalOnly:'
    if (-not (Test-Near (Get-RawProperty $v 'quote') 2.0 0.05) -or -not (Test-Near (Get-RawProperty $v 'spent') ([double] (Get-RawProperty $v 'quote')) 0.01) -or (Get-RawProperty $v 'orders') -ne 1) { $p += 'fly pad: the 1 m vertical on the spell (2 m) was not measured' }
    $d = Get-SpellCheckData $Result 'pad order Diagonal:'
    if (-not ((Get-RawProperty $d 'path') -gt 1.0) -or -not (Test-Near (Get-RawProperty $d 'quote') ([double] (Get-RawProperty $d 'path') + 2.0) 0.05) -or -not (Test-Near (Get-RawProperty $d 'spent') ([double] (Get-RawProperty $d 'quote')) 0.01)) { $p += 'fly pad: the combined order on the spell (path + 2 m) was not measured' }
    $m = Get-SpellCheckData $Result 'pad order MoveOnly:'
    # A level order is charged by the game's own walk: up to about 17 cm over at the spell's speed (FLY-SPELL.md).
    if (-not (Test-Near (Get-RawProperty $m 'quote') ([double] (Get-RawProperty $m 'path')) 0.05) -or -not (Test-Near (Get-RawProperty $m 'spent') ([double] (Get-RawProperty $m 'quote')) 0.17)) { $p += 'fly pad: the level order on the spell (its path) was not measured' }
    # The landing's cost in the turn's time at the flight's speed (the ground speed after it is the character's own).
    $l = Get-SpellCheckData $Result 'pad landing:'
    # Round 4 (Codex R2-F1 of stage D): each order one command with its own arrival and settlement count, never rolled.
    $orders = @(@($v, 'VerticalOnly', 0, 0, ': flying at 1.5 m.', 1.5), @($m, 'MoveOnly', 1, 0, ': arrived.', 1.5), @($d, 'Diagonal', 1, 1, ': arrived at 2.5 m.', 2.5))
    foreach ($o in $orders) {
        $c = $o[0]
        if ((Get-RawProperty $c 'orders') -ne 1 -or (Get-RawProperty $c 'commands') -ne $o[2] -or (Get-RawProperty $c 'settlements') -ne $o[3] -or (Get-RawProperty $c 'rolls') -ne 0 -or
            (Get-RawProperty $c 'complete') -ne $true -or (Get-RawProperty $c 'sameTurn') -ne $true -or -not ([string] (Get-RawProperty $c 'message')).EndsWith($o[4], [StringComparison]::Ordinal) -or
            (Get-RawProperty $c 'shown') -ne $true -or (Get-RawProperty $c 'forecast') -ne $true -or
            -not (Test-Near (Get-RawProperty $c 'target') $o[5] 0.01) -or -not (Test-Near (Get-RawProperty $c 'error') 0 0.15) -or
            -not (Test-Near (Get-RawProperty $c 'forecastMetres') (12 - [double] (Get-RawProperty $c 'quote')) 0.01) -or
            (Get-RawProperty $c 'allowed') -ne $true -or (Get-RawProperty $c 'kind') -cne $o[1] -or -not (Test-ControlBudget $c) -or
            -not (Test-Near (Get-RawProperty $c 'end') (Get-RawProperty $c 'target') 0.01) -or
            ($o[3] -eq 1 -and -not (Test-ReconciledReceipt $c (Get-RawProperty $c 'path')))) { $p += "fly pad: the $($o[1]) order is not one complete command with its own arrival and settlement" }
    }
    $p += @(Get-FlyControlsRound4Problems $Result @('pad order VerticalOnly:', 'pad order MoveOnly:', 'pad order Diagonal:', 'pad landing:'))
    # Convert the same time remaining at each stack's measured ground speed.
    $groundSpeed = if ($Cotw) { 4.064 } else { 3.048 }
    $after = (6.0 - 1.25) / 6.096 * $groundSpeed
    if (-not (Test-Near (Get-RawProperty $l 'groundSpeed') $groundSpeed 0.002) -or
        -not (Test-Near (Get-RawProperty $l 'landingPrice') 1.25 0.002) -or
        -not ([string] (Get-RawProperty $l 'message')).EndsWith(': landed.', [StringComparison]::Ordinal) -or
        -not (Test-Near (Get-RawProperty $l 'after') $after 0.002) -or -not (Test-Near (Get-RawProperty $l 'from') 2.5 0.002) -or -not (Test-Near (Get-RawProperty $l 'budget') 6.0 0.002) -or -not (Test-Near (Get-RawProperty $l 'landingSpent') 1.25 0.002) -or
        -not (Test-Near (Get-RawProperty $l 'flightSpeed') 6.096 0.01)) { $p += 'fly pad: the Land button on the spell (half the 2.5 m drop at the spell''s speed) was not measured' }
    return $p
}

function Get-FlyRealTimeProblems($Result, [bool] $Cotw, [string] $Owner) {
    $p = @(Get-FlyControlsSetupProblems $Result $Cotw $Owner)
    $buff = if ($Cotw) { 'FlyBuff' } else { 'KingmakerFlightFlyBuff' }
    $s = Get-SpellCheckData $Result 'fly realtime start:'
    $before = Get-SpellEffect ([string] (Get-RawProperty $s 'effectBefore')); $after = Get-SpellEffect ([string] (Get-RawProperty $s 'effectAfter'))
    if (-not $before -or -not $after -or $before.buff -cne $buff -or $before.instance -cne $after.instance -or $after.active -cne 'True' -or (Get-RawProperty (Get-RawProperty $s 'click') 'committed') -ne 1 -or
        -not ((Get-RawProperty $s 'movedBeforeCombat') -ge 1.0) -or (Get-RawProperty $s 'ordersEndedByRelease') -ne 1 -or (Get-RawProperty $s 'inCombat') -ne $true -or (Get-RawProperty $s 'turnBasedCombat') -ne $false -or
        $null -ne (Get-RawProperty $s 'ownedHeight') -or (Get-RawProperty $s 'grounded') -ne $true) { $p += 'fly realtime: the order ended and the landing at real-time combat start, the same spell instance going on, was not measured' }
    $r = Get-SpellCheckData $Result 'fly realtime refusal:'
    if (([string] (Get-RawProperty $r 'click')).Contains('flying at') -or -not ([string] (Get-RawProperty $r 'click')).Contains('turn-based') -or (Get-RawProperty $r 'grounded') -ne $true -or $null -ne (Get-RawProperty $r 'ownedHeight')) { $p += 'fly realtime: the refused command in real-time combat was not measured' }
    $t = Get-SpellCheckData $Result 'fly realtime to turn-based:'
    if (-not ([string] (Get-RawProperty $t 'click')).Contains('flying at 0.5 m') -or (Get-RawProperty $t 'onSpell') -ne $true -or (Get-RawProperty $t 'flyerTurn') -ne $true -or (Get-RawProperty $t 'sameTurn') -ne $true -or
        -not (Test-Near (Get-RawProperty $t 'airSpeed') 6.096 0.01) -or -not (Test-Near (Get-RawProperty $t 'spent') 0.5 0.02)) { $p += 'fly realtime: the takeoff on the spell after the switch to turn-based was not measured' }
    $b = Get-SpellCheckData $Result 'fly realtime from turn-based:'
    $be = Get-SpellEffect ([string] (Get-RawProperty $b 'effect'))
    if ((Get-RawProperty $b 'airborneBefore') -ne $true -or (Get-RawProperty $b 'grounded') -ne $true -or $null -ne (Get-RawProperty $b 'ownedHeight') -or (Get-RawProperty $b 'turnBasedCombat') -ne $false -or -not $be -or $be.buff -cne $buff) { $p += 'fly realtime: the landing on the switch back to real time, the spell going on, was not measured' }
    # Round 4 (Codex R2-F1 of stage D): the spell's instance is the setup cast's throughout.
    $setupEffects = @(Get-SpellItems (Get-SpellCheckData $Result 'fly controls setup:') 'effects' | ForEach-Object { [string] $_ })
    $se = if ($setupEffects.Count -eq 1) { Get-SpellEffect $setupEffects[0] } else { $null }
    if (-not $se -or -not $before -or -not $be -or $before.instance -cne $se.instance -or $be.instance -cne $se.instance) { $p += 'fly realtime: the spell''s instance is not the setup cast''s throughout' }
    $p += @(Get-FlyControlsRound4Problems $Result @('fly realtime start:', 'fly realtime refusal:', 'fly realtime to turn-based:', 'fly realtime from turn-based:', 'fly realtime walk:'))
    # Round 4 (Codex R1-F7 of stage D): after the fallback, a measured walk of about 3 m on the ground in the same real-time
    # combat (required from records carrying round 4's marker; the round-3 records predate the cell).
    if ((Get-DRoundMarker (Get-SpellCheckData $Result 'fly controls setup:')) -eq 4) {
        $w = Get-SpellCheckData $Result 'fly realtime walk:'
        $walked = Get-RawProperty $w 'walked'
        if (-not (Test-Near $walked 3 0.45) -or -not (Test-Near (Get-RawProperty $w 'miss') 0 0.05) -or
            -not (Test-Near (Get-RawProperty $w 'peak') 0 0.05) -or -not (Test-Near (Get-RawProperty $w 'carrier') 0 0.001) -or
            (Get-RawProperty $w 'support') -ne $true -or (Get-RawProperty $w 'ended') -ne $true -or
            (Get-RawProperty $w 'brainRestored') -ne $true -or (Get-RawProperty $s 'moving') -ne $false -or
            (Get-RawProperty $s 'lastOrder') -cnotmatch 'flight ended \(CombatStarted\)') { $p += 'fly realtime: missing termination, supported arrival or AI restoration' }
        if (-not ($walked -is [ValueType]) -or [double] $walked -lt 2.5 -or (Get-RawProperty $w 'inCombat') -ne $true -or (Get-RawProperty $w 'turnBasedCombat') -ne $false -or
            (Get-RawProperty $w 'grounded') -ne $true -or $null -ne (Get-RawProperty $w 'ownedHeight')) { $p += 'fly realtime: the measured walk after the fallback (about 3 m on the ground in the same real-time combat) was not measured' }
    }
    return $p
}

# Checks each scenario must record as passed (name prefix -> how many entries at least). Absence fails like failure.
$destinationChecks = [ordered]@{
    'flight source:' = 1
    'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
    'product carrier write hook ready' = 1
    'product loaded and enabled' = 1
    'fixture is inside the isolated profile' = 1
    'combat glide setup:' = 1
    'destination takeoff:' = 1
    'destination exploration:' = 1
    'destination height hint:' = 1
    'destination fallback:' = 1
    'destination first wheel:' = 1
    'destination level:' = 1
    'destination vertical:' = 1
    'destination combined:' = 1
    'destination film:' = 1
    'destination ownership:' = 1
    'destination other input:' = 1
    'destination native handover:' = 1
    'destination delayed routes:' = 1
    'destination delayed refusal:' = 1
    'destination input tier:' = 1
}
$padSetup = [ordered]@{
    'flight source:' = 1
    'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
    'product carrier write hook ready' = 1
    'product loaded and enabled' = 1
    'fixture is inside the isolated profile' = 1
    'pad destination setup:' = 1
    'pad destination turn:' = 1
    'pad entry:' = 1
    'pad cursor:' = 1
    'pad forced close:' = 1
    'pad pending:' = 1
}
$padChecks = $padSetup + [ordered]@{
    'pad approval:' = 1
    'pad fresh vertical:' = 1
    'pad order VerticalOnly:' = 1
    'pad order MoveOnly:' = 1
    'pad order Diagonal:' = 1
    'pad film:' = 1
    'pad landing:' = 1
    'pad exit:' = 1
}
$reachChecks = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'product attack reach guard ready' = 1; 'reach setup: kobold melee warrior and ranged fighter spawned' = 1
        'reach setup: native turn-based combat started with the flyer still airborne at 3 m' = 1
        'reach: the flyer at 3 m makes its melee attack' = 1; 'reach: the grounded warrior makes its melee attack on the flyer at 3 m' = 1
        'reach: the ranged fighter makes its ranged attack on the flyer at 3 m' = 1; 'reach: the climb to 5 m on the flyer''s own turn' = 1
        'reach: the flyer''s melee attack from 5 m is refused' = 1; 'reach: the grounded warrior''s melee attack on the flyer at 5 m is refused' = 1
        'reach: the ranged fighter''s ranged attack on the flyer at 5 m is made' = 1; 'reach: the flyer stayed airborne' = 1
        'reach: the player''s display tells why the party flyer''s melee attack stopped' = 1; 'reach: the enemy''s refused attack is not shown to the player' = 1
    }
. (Join-Path $PSScriptRoot 'FlightSaveTrials.ps1')

$script:RequiredChecks = @{
    's12-practice' = [ordered]@{
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: light on' = 1
        'save: stable before input' = 1
        'save: practice' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
    }
    's12-quick-write' = [ordered]@{
        'save: sourced takeoff' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: live snapshot' = 1
        'save: settled archive' = 1
        'save: native quicksave' = 1
        'save: travel refused' = 1
    }
    's12-quick-read' = [ordered]@{
        'save: height accepted and settled' = 1
        'save: under chandelier' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: walk away' = 1
        'save: light on' = 1
        'save: light off' = 1
        'save: resumed control' = 1
        'save: controlled landing' = 1
    }
    's12-exit-write' = [ordered]@{
        'save: sourced takeoff' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: transition released' = 1
        'save: settled archive' = 1
        'save: native automatic' = 1
    }
    's12-exit-read' = [ordered]@{
        'save: height accepted and settled' = 1
        'save: under chandelier' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: walk away' = 1
        'save: light on' = 1
        'save: light off' = 1
        'save: resumed control' = 1
        'save: controlled landing' = 1
    }
    's12-slots' = [ordered]@{
        'save: movingExit armed' = 1
        'save: movingExit refused' = 1
        'save: movingExit ready' = 1
        'save: movingExit recovery' = 1
        'save: pendingExit armed' = 1
        'save: pendingExit refused' = 1
        'save: pendingExit ready' = 1
        'save: pendingExit recovery' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: live snapshot' = 1
        'save: settled archive' = 1
        'save: alternating slots' = 1
        'save: overwrite' = 2
    }
    's12-late-write' = [ordered]@{
        'save: sourced takeoff' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: twoLate ready' = 1
        'save: twoLate refused' = 1
        'save: late companion lands' = 1
        'save: lateFirst ready' = 1
        'save: lateFirst refused' = 1
        'save: twoLate unload refused' = 1
        'save: lateFirst unload refused' = 1
        'save: unload after write' = 1
        'save: immediate takeoff' = 1
        'save: live snapshot' = 1
        'save: independent party' = 1
        'save: settled archive' = 1
    }
    # Sprint 17 · S17-2: the save trials.
    's17-save-motion-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: sourced takeoff' = 1; 'save: refused while climbing' = 1; 'save: refused while travelling' = 1
        'save: refused while descending' = 1; 'save: refused while landing' = 1; 'save: landed between' = 1; 'save: four refusals, then airborne at rest' = 1
        'save: at rest before the save' = 1; 'save: legal before request' = 1; 'save: live snapshot' = 1; 'save: settled archive' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's17-save-passage-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: sourced takeoff' = 1; 'save: passage ended at an unstepped height' = 1
        'save: at rest before the save' = 1; 'save: legal before request' = 1; 'save: live snapshot' = 1; 'save: settled archive' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's17-save-teleport-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: sourced takeoff' = 1; 'save: another floor found' = 1; 'save: arrived at 2 m on the other floor' = 1
        'save: at rest before the save' = 1; 'save: legal before request' = 1; 'save: live snapshot' = 1; 'save: settled archive' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's17-save-fight-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: sourced takeoff' = 1; 'save: native opponent' = 1; 'save: the game refuses a save in real-time combat' = 1
        'save: the fight won, the flyer still at its height' = 1
        'save: at rest before the save' = 1; 'save: legal before request' = 1; 'save: live snapshot' = 1; 'save: settled archive' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    # Sprint 20 · B4: the save on the grounded part of a passage walk, and its cold reload.
    's20-save-walk-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: sourced takeoff' = 1; 'save: landed for the passage, walking on' = 1
        'save: legal before request' = 1; 'save: live snapshot' = 1; 'save: settled archive' = 1; 'save: no Flight record with nobody airborne' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's20-save-walk-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: restored grounded with nothing resuming' = 1; 'save: still after two seconds' = 1; 'save: a new move after the load' = 1; 'save: a takeoff after the load' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's17-save-passage-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: light on' = 1; 'save: restored airborne, out of combat' = 1; 'save: landed on the saved floor' = 1; 'save: light off' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's17-save-teleport-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: light on' = 1; 'save: restored airborne, out of combat' = 1; 'save: landed on the saved floor' = 1; 'save: light off' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's17-save-fight-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: light on' = 1; 'save: restored airborne, out of combat' = 1; 'save: landed on the saved floor' = 1; 'save: light off' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's15-hover-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: sourced takeoff' = 1; 'save: in-place fraction' = 1; 'save: legal before request' = 1
        'save: live snapshot' = 1; 'save: settled archive' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's15-hover-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: light on' = 1; 'save: in-place high' = 1; 'save: high route planned' = 1; 'save: in-place low' = 1
        'save: under chandelier' = 1; 'save: resumed control' = 1; 'save: controlled landing' = 1; 'save: light off' = 1
        'save: walk away' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's12-indoor-write' = [ordered]@{
        'save: sourced takeoff' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: live snapshot' = 1
        'save: settled archive' = 1
    }
    's12-indoor-read' = [ordered]@{
        'save: height accepted and settled' = 1
        'save: under chandelier' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: walk away' = 1
        'save: light on' = 1
        'save: light off' = 1
        'save: resumed control' = 1
        'save: controlled landing' = 1
    }
    's12-absent-write' = [ordered]@{
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: live snapshot' = 1
        'save: settled archive' = 1
        'save: walk away' = 1
        'save: product absent' = 1
    }
    's12-return-read' = [ordered]@{
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: walk away' = 1
    }
    's12-open-write' = [ordered]@{
        'save: sourced takeoff' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: live snapshot' = 1
        'save: settled archive' = 1
    }
    's12-open-read' = [ordered]@{
        'save: height accepted and settled' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: walk away' = 1
        'save: light on' = 1
        'save: light off' = 1
        'save: resumed control' = 1
        'save: controlled landing' = 1
    }
    's12-ground-write' = [ordered]@{
        'save: never flown' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: live snapshot' = 1
        'save: settled archive' = 1
    }
    's12-ground-read' = [ordered]@{
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: walk away' = 1
    }
    's12-party-write' = [ordered]@{
        'save: sourced takeoff' = 1
        'save: grounded companion' = 1
        'save: recruited control' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: live snapshot' = 1
        'save: settled archive' = 1
        'save: independent party' = 1
    }
    's12-party-read' = [ordered]@{
        'save: height accepted and settled' = 1
        'save: under chandelier' = 1
        'save: cold grounded companion' = 1
        'save: roster and process' = 1
        'save: immutable input' = 1
        'save: first control' = 1
        'save: only the load counter changed' = 1
        'save: bounded operations' = 1
        'save: walk away' = 1
        'save: light on' = 1
        'save: light off' = 1
        'save: resumed control' = 1
        'save: controlled landing' = 1
        'save: independent party' = 1
    }
    's09-pad-flight-open' = $padChecks
    's09-pad-floor-open' = $padChecks + [ordered]@{ 'floor pad:' = 1 }
    's09-pad-pilot-open' = $padChecks + [ordered]@{ 'pad bend:' = 1; 'pad held failure:' = 1 }
    's09-pad-edges-open' = $padSetup + [ordered]@{
        'pad cross:' = 1
        'pad close:' = 1
        'pad short land:' = 1
        'pad moving land:' = 2
    }
    's09-pad-supersede-open' = $padSetup + [ordered]@{ 'pad neutral:' = 1; 'pad waiting:' = 3; 'pad moving refusal:' = 1 }
    's09-pad-fee-open' = $padSetup + [ordered]@{ 'pad incoming:' = 1; 'pad earned fee:' = 2 }
    's09-pad-preview-open' = $padSetup + [ordered]@{ 'preview sweep:' = 2 }
    's09-destinations-preview-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1
        'product loaded and enabled' = 1
        'fixture is inside the isolated profile' = 1
        'combat glide setup:' = 1
        'preview sweep:' = 4
        'first wheel after travel:' = 4
        'ordinary click after travel:' = 4
    }
    's09-destinations-reach-open' = $reachChecks + [ordered]@{ 'flight source:' = 1; 'destination reach:' = 1 }
    's09-destinations-corner-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1
        'product loaded and enabled' = 1
        'fixture is inside the isolated profile' = 1
        'combat glide setup:' = 1
        'destination corner setup:' = 1
        'destination corner display:' = 6
        'destination corner execution:' = 6
    }
    's09-destinations-loss-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1
        'product loaded and enabled' = 1
        'fixture is inside the isolated profile' = 1
        'combat glide setup:' = 1
        'destination pause:' = 1
        'destination loss:' = 1
    }
    's10-floor-turn-open' = [ordered]@{
        'combat: native saves unavailable' = 1
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1
        'product loaded and enabled' = 1
        'fixture is inside the isolated profile' = 1
        'combat glide setup:' = 1
        'destination pause:' = 1
        'destination loss:' = 1
        'floor turn: fresh' = 1
        'floor turn: travel' = 1
        'floor turn: stop' = 1
        'floor turn: obstructed landing' = 1
        'floor loss balance:' = 1
    }
    's09-destinations-corner-pilot-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1
        'product loaded and enabled' = 1
        'fixture is inside the isolated profile' = 1
        'combat glide setup:' = 1
        'destination corner setup:' = 1
        'destination corner display:' = 1
        'destination corner execution:' = 1
    }
    's09-pad-step-open' = $padSetup + [ordered]@{ 'pad step:' = 1 }
    's09-pad-probe-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1
        'product loaded and enabled' = 1
        'fixture is inside the isolated profile' = 1
        'pad destination setup:' = 1
        'pad destination turn:' = 1
        'pad axis probe: exploration open' = 2
        'pad axis probe: exploration closed' = 2
        'pad axis probe: combat open' = 2
        'pad axis probe: combat closed' = 2
    }
    's09-destinations-open' = $destinationChecks
    's09-destinations-pilot-open' = $destinationChecks
    's01a-elevation' = [ordered]@{
        'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1; 'baseline: flyer is grounded' = 1
        'baseline: ally is within native melee reach' = 1; 'raised: takeoff accepted' = 1; 'raised: rendered model lifted' = 1
        'hold: idle unit stayed put' = 1; 'sweep: every labelled altitude' = 1; 'attack query: native IsReach changes' = 1
        'raised: grounded ally unaffected' = 1; 'pre-landing: return to 3 m' = 1; 'landed: landing completed' = 1; 'landed: native melee reach restored' = 1
        'grounded move (before-flight)' = 1; 'grounded move (after-landing)' = 1
        'interruption precondition (disable)' = 1; 'interruption: disabling the mod' = 1; 'interruption: re-enabled cleanly' = 1
        'interruption precondition (fault)' = 1; 'interruption: a fault during a product write' = 1
        'interruption precondition (foreign)' = 1; 'interruption: a foreign height writer' = 1; 'interruption: the harness''s own foreign write was undone' = 1
        'interruption precondition (area-unload)' = 1; 'interruption: area unload' = 1; 'repeat: five measured' = 1
        'interruption precondition (handoff)' = 1; 'interruption precondition (handoff acquisition)' = 1; 'interruption: a native writer taking over at the same height' = 1
        'interruption precondition (same-value control)' = 1; 'same-value control: an ordinary landing from 3 m' = 1
        'interruption precondition (same-value)' = 1; 'interruption precondition (same-value assignment)' = 1
        'interruption: an unmarked writer assigning exactly the product''s 3 m' = 1; 'same-value cleanup' = 1
        'product carrier write hook ready' = 1
        'interruption precondition (copy-back)' = 1; 'interruption precondition (copy-back assignment)' = 1
        'interruption: a writer copying back the product''s exact carrier bits' = 1; 'copy-back cleanup' = 1
        'interruption precondition (marked-bits)' = 1; 'interruption precondition (marked-bits assignment)' = 1
        'interruption: an independent write of exactly the product''s marked carrier bits' = 1; 'marked-bits cleanup' = 1
        'interruption: admission refuses a unit the product observed as taken over' = 2
        'interruption precondition (nested-climb)' = 1; 'interruption precondition (nested-landing)' = 1
        'interruption: a nested copy-back before the store of the product''s climb keeps the foreign bits' = 1; 'nested-climb cleanup' = 1
        'interruption: a nested copy-back before the store of the product''s landing keeps the foreign bits' = 1; 'nested-landing cleanup' = 1
        'interruption: after the successful unload the product''s carrier hook is confirmed absent' = 1
        'interruption: the harness''s own cleanup yields to an active native writer' = 1
        'interruption precondition (unload)' = 1; 'interruption: the loader''s registered unload callback refuses while a release is pending' = 1
        'interruption: the pending release completes on the product''s host and a second unload callback succeeds' = 1
        'sweep: the writer trace shows only the product' = 1
    }
    's01a-teardown' = [ordered]@{ 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1; 'teardown setup: takeoff confirmed' = 1 }
    's01a-deadline' = [ordered]@{ 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1; 'deadline setup: takeoff confirmed' = 1 }
    's01a-unload-interrupt' = [ordered]@{
        'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1; 'unload-interrupt setup: takeoff confirmed' = 1
        'unload-interrupt setup: the registered unload callback refused while the release is pending' = 1
    }
    's00-make-fixture' = [ordered]@{
        'product loaded and enabled' = 1; 'fixture: two melee-armed pregenerated characters' = 1; 'fixture: new game entered ordinary play' = 1
        'fixture: two melee-armed humanoids in the party' = 1; 'fixture: one manual save written inside the run profile' = 1
    }
    's02-survey' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'survey: area recorded' = 1; 'survey: turn-based setting readable' = 1
        'survey: kobold melee and ranged candidates found' = 1; 'survey: a cylinder ground-hazard area candidate found' = 1
    }
    's02-reach' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'product attack reach guard ready' = 1; 'reach setup: kobold melee warrior and ranged fighter spawned' = 1
        'reach setup: native turn-based combat started with the flyer still airborne at 3 m' = 1
        'reach: the flyer at 3 m makes its melee attack' = 1; 'reach: the grounded warrior makes its melee attack on the flyer at 3 m' = 1
        'reach: the ranged fighter makes its ranged attack on the flyer at 3 m' = 1; 'reach: the climb to 5 m on the flyer''s own turn' = 1
        'reach: the flyer''s melee attack from 5 m is refused' = 1; 'reach: the grounded warrior''s melee attack on the flyer at 5 m is refused' = 1
        'reach: the ranged fighter''s ranged attack on the flyer at 5 m is made' = 1; 'reach: the flyer stayed airborne' = 1
        'reach: the player''s display tells why the party flyer''s melee attack stopped' = 1; 'reach: the enemy''s refused attack is not shown to the player' = 1
    }
    's02-movement' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'product ground-hazard guard ready' = 1; 'movement setup: kobold enemies spawned' = 1
        'movement setup: native turn-based combat started with the flyer grounded' = 1
        'movement: a takeoff the remaining movement does not cover (less than 0.5 m left) is refused on the ground' = 1
        'movement: takeoff to 0.5 m in combat spends 0.5 m of movement' = 1; 'movement: climbing 1 m spends 1 m of movement' = 1
        'movement: descending 1 m spends 1 m of movement' = 1; 'movement: a climb the remaining movement does not cover is refused while airborne' = 1
        'movement: a climb on another unit''s turn is refused while airborne' = 1
        'movement: an ordinary landing on a fresh own turn spends 0.5 m of movement' = 1
        'hazard: the pinned Grease area holds the grounded ally and excludes the airborne flyer' = 1
        'hazard: after the ordinary landing the flyer is inside the hazard' = 1
    }
    's02-encounter' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'product attack reach guard ready' = 1; 'encounter setup: kobold melee warrior and ranged fighter spawned' = 1
        'encounter setup: native turn-based combat started with the flyer airborne at 3 m and enemy AI active' = 1
        'encounter: the flyer''s melee attack at 3 m is made and its displayed and mechanical heights agree' = 1
        'encounter: at 3 m the warrior''s own AI attacked the airborne flyer, legally' = 1
        'encounter: at 5 m the warrior''s own AI made no melee attack on the flyer and ended each turn itself' = 1
        'encounter: the flyer climbs to 5 m on its turn' = 1; 'encounter: each enemy completed its own turns after the climb' = 1
        'encounter: each enemy acted after the climb' = 1; 'encounter: an enemy attack was observed after the climb' = 1
        'encounter: landing by the controls command restored the ground' = 1; 'encounter: after landing, a turn-based move order on a forced path arrives on the ground in combat' = 1; 'encounter: after landing, once combat ended, an ordinary move order arrives' = 1
        'encounter: at 5 m, on its own turn, the flyer travelled horizontally with its displayed and mechanical heights at 5 m throughout' = 1
    }
    's02-reach-open' = $reachChecks
    's03-hover' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'hover setup: Wings active and recognized, the stance enabled' = 1
        'hover: the flyer is held at the lowest airborne altitude' = 1
        'hover: at 0.5 m the legs hang beneath the hips' = 1; 'hover: at 3 m the legs hang free beneath the hips' = 1; 'hover: back at 0.5 m after the 3 m clip' = 1; 'hover: with the hips lowered 0.6 m at 0.5 m' = 1; 'hover: with the hips lowered 1.0 m no fold can keep the feet clear and the stance is withheld' = 1; 'hover: the stance moves no mechanical height' = 1
        'hover: switching the stance off changes the legs but not the entity' = 1
        'hover: travelling 3 m (to 0.25 m) each way, out and back, at 0.5 m the legs keep hanging in each direction with a modest rearward sweep' = 1
        'hover combat setup: a kobold warrior spawned beside the flyer' = 1; 'hover combat setup: native turn-based combat started' = 1
        'hover combat: the stance changes neither the engine''s reach decision' = 1; 'hover combat: the flyer''s attack at 0.5 m is observed' = 1
        'hover: the landing clip opens on the hover stance (applied, legs hanging, feet trailing and clear) and, after landing, the flyer is on the ground in the ordinary stance' = 1; 'hover: the review clips were recorded' = 1
    }
    's03-hover-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'hover setup: Wings active and recognized, the stance enabled' = 1
        'hover: the flyer is held at the lowest airborne altitude' = 1
        'hover: at 0.5 m the legs hang beneath the hips' = 1; 'hover: at 3 m the legs hang free beneath the hips' = 1; 'hover: back at 0.5 m after the 3 m clip' = 1; 'hover: with the hips lowered 0.6 m at 0.5 m' = 1; 'hover: with the hips lowered 1.0 m no fold can keep the feet clear and the stance is withheld' = 1; 'hover: the stance moves no mechanical height' = 1
        'hover: switching the stance off changes the legs but not the entity' = 1
        'hover: travelling 3 m (to 0.25 m) each way, out and back, at 0.5 m the legs keep hanging in each direction with a modest rearward sweep' = 1
        'hover combat setup: a kobold warrior spawned beside the flyer' = 1; 'hover combat setup: native turn-based combat started' = 1
        'hover combat: the stance changes neither the engine''s reach decision' = 1; 'hover combat: the flyer''s attack at 0.5 m is observed' = 1
        'hover: the landing clip opens on the hover stance (applied, legs hanging, feet trailing and clear) and, after landing, the flyer is on the ground in the ordinary stance' = 1; 'hover: the review clips were recorded' = 1
    }
    's07-rules-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'rules readings: the Dexterity modifier the product reads for the Fly check is the attribute''s own bonus' = 1
        'rules readings: with standard chain mail put on (no shield), the armor check penalty read is negative and equals the armour''s own penalty' = 1
        'rules readings: the Fly modifier is Dex + armor check + size + maneuverability' = 1
        'rules sources: with the mutagen''s Wings stored first and Red Draconic Wings second, pilot off keeps 0.1.2''s choice' = 1
        'rules sources: when the chosen Red Wings end, the flight ends with them' = 1
        'rules turns: the turn lifecycle hooks are installed' = 1
        'rules turns: one normal move is the current effective speed over one move action' = 1
    }
    's07-travel-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'travel setup: the pilot switched on out of combat with everyone grounded' = 1
        'travel pilot: in combat the switch is refused' = 1
        'travel climb: a straight route with a climb previews max(route, rise) plus the rise' = 1
        'travel sharp bend: a route at a right angle to the last movement this turn previews a bend at the start' = 1
        'travel reversal: a route back the way it came previews a reversal at the start' = 1
        'travel bend: a route about 30 degrees off the last movement previews a bend' = 1
        'travel key: a height key from the air under the pilot costs twice the rise' = 1
        'travel record: the airborne horizontal distance this turn is the four straight routes as the harness measured them' = 1
        'travel next turn: the flyer''s next turn starts with no travel and no heading' = 1
        'travel wings retakeoff' = 1
        'travel: every gesture frame was an injected read of the product''s own input' = 1
    }
    's07-checks-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'checks setup: the pilot on, native turn-based combat on A''s turn' = 1
        'checks order: a straight order needs no check' = 1
        'checks order: a right angle shows Fly check DC 15 and its chance before the click' = 1
        'checks order: the same maneuver again this turn is refused before the click' = 1
        'checks order: a reversal (a different maneuver) shows DC 20' = 1
        'checks key: the first climb key press previews the Fly check' = 1
        'checks key: the second press rolls it' = 1
        'checks key: with a 1 rolled the climb is not made and not charged' = 1
        'checks native move: the game''s own move order for the airborne flyer under the pilot is stopped' = 1
        'checks turn end: after more than half a normal move flown' = 1
        'checks turn end: a turn with no travel shows a hover check DC 15 in the panel' = 1
        'checks turn end: after a short flight (more than nothing, up to half a normal move) the panel shows a slow-flight check DC 10' = 1
        'checks: every die the cases depended on was fixed by the harness and used' = 1
    }
    's07-pilot-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'pilot option: a fresh profile loads with the pilot off' = 1
        'pilot option: with a flyer airborne the option is refused' = 1
        'pilot setup: native turn-based combat on A''s turn' = 1
        'pilot option: in combat the option is refused' = 1
        'pilot off: a climb key climbs at the first press' = 1
        'pilot off: an order at a right angle to the last costs its route' = 1
        'pilot off: the flyer''s turn ends with no check' = 1
        'pilot: every gesture frame was an injected read' = 1
    }
    's07-review-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'review setup: the pilot on' = 1
        'review readout:' = 1
        'review native:' = 1
        'review step:' = 1
        'review obstacle: an order on a natural obstacle route stopped before its first interior turn' = 1
        'review obstacle: the natural obstacle route flown in full' = 1
        'review budget:' = 1
        'review Ctrl:' = 1
        'review key:' = 1
        'review unforced:' = 1
        'review two flyers:' = 1
        'review panel:' = 1
        'review panel turn:' = 1
        'review auto end:' = 1
        'review panicked:' = 1
        'review queued:' = 1
        'review Ctrl+click:' = 1
        'review end with preview:' = 1
        'review source loss:' = 1
    }
    's07-pad-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'pad setup:' = 1
        'pad readout:' = 1
        'pad panel:' = 1
        'pad same poll:' = 1
        'pad unseen confirm:' = 1
        'pad native:' = 1
    }
    's07-budget-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'budget setup:' = 1
        'budget exact:' = 1
        'budget spare:' = 1
        'budget short:' = 1
        'budget several pieces:' = 1
        'budget unrelated and speed:' = 1
    }
    's07-budget-off-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'budget setup:' = 1
        'budget exact:' = 1
        'budget spare:' = 1
        'budget short:' = 1
        'budget several pieces:' = 1
        'budget unrelated and speed:' = 1
    }
    's08-aim-steady-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'aim steady setup:' = 1
        'aim steady valid sweeps:' = 1
        'aim steady routine refresh:' = 1
        'aim steady vertical:' = 1
        'aim steady sampling:' = 1
        'aim steady film:' = 1
        'aim steady invalid:' = 1
    }
    's15-mass-baseline-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'mass graph:' = 1; 'mass learn:' = 1; 'mass cancel:' = 1; 'mass cast:' = 1
    }
    's15-mass-pair-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: shared stack' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'mass graph:' = 1; 'mass learn:' = 1; 'mass cancel:' = 1; 'mass cast:' = 1; 'flight source:' = 1; 'mass step:' = 4
        'save: shared site' = 1; 'save: shared airborne pair' = 1
        'save: legal before request' = 1; 'save: live snapshot' = 1; 'save: settled archive' = 1; 'save: independent party' = 1
        'save: shared reference before' = 1; 'save: shared reference other' = 1
    }
    's15-mass-pair-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: shared stack' = 1
        'save: shared reference first' = 1; 'save: shared reference companion' = 1; 'save: shared bindings' = 1
        'save: shared move' = 2; 'save: shared land and walk' = 2
    }
    's15-mass-one-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: shared stack' = 1
        'save: shared reference first' = 1; 'save: shared reference companion' = 1; 'save: shared bindings' = 1
        'save: removed just one' = 1
        'save: legal before request' = 1; 'save: live snapshot' = 1; 'save: settled archive' = 1; 'save: independent party' = 1
        'save: shared reference before' = 1; 'save: shared reference other' = 1
    }
    's15-mass-one-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: stable before input' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: shared stack' = 1
        'save: shared reference first' = 1; 'save: shared reference companion' = 1; 'save: shared bindings' = 1
        'save: shared move' = 1; 'save: shared land and walk' = 1
    }
    # Sprint 25 (G1): Overland Flight in ordinary play.
    's25-overland-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'overland graph:' = 1; 'overland off:' = 1; 'overland on:' = 1; 'overland learn:' = 1; 'overland ally:' = 1
        'overland cast:' = 1; 'overland fly:' = 1; 'overland land:' = 1
        'overland sorcerer:' = 1; 'overland armour:' = 1; 'overland dispel:' = 1; 'overland expiry:' = 1
    }
    # Sprint 24 (F1): the ordinary rehearsal of Mass Fly, no lab request, the player's option off then on.
    's24-mass-ordinary-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'mass ordinary off:' = 1; 'mass ordinary on:' = 1
        'mass graph:' = 1; 'mass learn:' = 1; 'mass cancel:' = 1; 'mass cast:' = 1
        'flight source:' = 1; 'mass step:' = 4; 'mass loss:' = 1
    }
    's15-mass-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'mass graph:' = 1; 'mass learn:' = 1; 'mass cancel:' = 1; 'mass cast:' = 1
        'flight source:' = 1; 'mass step:' = 4; 'mass loss:' = 1
    }
    's15-mass-formation-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'mass graph:' = 1; 'mass learn:' = 1; 'mass cancel:' = 1; 'mass cast:' = 1
        'flight source:' = 1; 'mass step:' = 4; 'shared formation:' = 2
    }
    's15-mass-turn-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'mass graph:' = 1; 'mass learn:' = 1; 'mass cancel:' = 1; 'mass cast:' = 1
        'flight source:' = 1; 'mass step:' = 4; 'shared turn setup:' = 1; 'shared turn actor:' = 3; 'shared turn take:' = 1
    }
    's15-mass-dispel-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'mass graph:' = 1; 'mass learn:' = 1; 'mass cancel:' = 1; 'mass cast:' = 1
        'flight source:' = 1; 'mass step:' = 4; 'mass loss:' = 1
    }
    # FINAL K3: the owner's guarded combat practice on Sprint 19's fight (setup, a five-minute timer and a calm end; no input judged).
    # FINAL R1-F11: ready and clear are required each on its own (a duplicated ready cannot stand in for the clear).
    's19-practice-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'combat site:' = 1; 'practice setup:' = 1; 'practice combat: ready' = 1; 'practice combat: clear' = 1
    }
    # FINAL R1-F4: the game's control lock ends a climb with nothing on the command list; an empty AI-only interruption does not.
    'final-lock-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'lock setup:' = 1; 'lock empty:' = 1; 'lock control:' = 1; 'lock release:' = 1
    }
    # FINAL R1-F3: an empty AI-only interruption between a climb's offer and its confirmation (key and panel, each with a Stop control).
    'final-confirm-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'confirm setup:' = 1; 'confirm key empty:' = 1; 'confirm key stop:' = 1; 'confirm key lock:' = 1; 'confirm panel empty:' = 1; 'confirm panel stop:' = 1
        # FINAL R2-F3: a real mouse press held on Land or on Confirm for a step lower, through an empty interruption and through a Stop.
        'confirm held land empty:' = 1; 'confirm held land stop:' = 1; 'confirm held lower empty:' = 1; 'confirm held lower stop:' = 1
    }
    # Sprint 28 (J1, harness-confined): a lab pilot's one height step from the shadow plan, with its own-AI controls.
    's28-pilot-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'pilot setup:' = 1; 'pilot control:' = 1; 'pilot step:' = 1; 'pilot absent:' = 1
    }
    # Sprint 27 (I2): observation only, a census lead on its own AI.
    's27-observe-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'observe setup:' = 1; 'observe ground:' = 1; 'observe high:' = 1; 'observe absent:' = 1
    }
    # Sprint 26 (H3): Glitterdust's spread shared by its preview and its delivery.
    's26-dust-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'dust setup:' = 1; 'dust cast:' = 5; 'dust end:' = 5; 'dust shape:' = 5
    }
    's15-dust-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'dust setup:' = 1; 'dust cast:' = 5; 'dust end:' = 5
    }
    's15-pose-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'pose cast setup:' = 1; 'pose body:' = 2; 'pose view:' = 4; 'pose casting:' = 1; 'pose release:' = 2
    }
    's15-turn-wings-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'direct turn setup:' = 1; 'direct turn price:' = 3; 'direct turn take:' = 1
    }
    # Codex round 8 (R8-F1): the Wings turn's native samples without the pending one (blocked after two attempts).
    's15-turn-wings-timeout-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'direct turn setup:' = 1; 'direct turn price:' = 3; 'direct turn take:' = 1
    }
    's15-turn-wings-pilot-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'direct turn setup:' = 1; 'direct turn price:' = 3; 'direct turn take:' = 1
    }
    's15-turn-spell-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'fly controls setup:' = 1; 'direct turn setup:' = 1; 'direct turn price:' = 3; 'direct turn take:' = 1
    }
    's15-turn-spell-pilot-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'fly controls setup:' = 1; 'direct turn setup:' = 1; 'direct turn price:' = 3; 'direct turn take:' = 1
    }
    's18-formation-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'fly controls setup:' = 1; 'formation setup:' = 1
        'formation off:' = 1; 'formation off-held:' = 1; 'formation on:' = 1; 'formation on-held:' = 1; 'formation off-side:' = 1; 'formation on-side:' = 1; 'formation stop one:' = 2; 'formation replace one:' = 2; 'formation take:' = 1
    }
    # Sprint 23 (E2): the first genuine fall behind the Falling option.
    's23-fall-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'fall setup:' = 1; 'fall exposure:' = 1; 'fall off:' = 1; 'fall disabled:' = 1; 'fall miss by two:' = 1; 'fall at 5 m:' = 1; 'fall below 10 ft:' = 1; 'fall pause:' = 1; 'fall option:' = 1
    }
    # Sprint 23 (E1): the damage-free fall observer on real lift changes.
    's23-observe-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'observe setup:' = 1; 'observe wings off:' = 1; 'observe wing drop:' = 1; 'observe touchdown:' = 1; 'observe disable:' = 1; 'observe land:' = 1; 'observe falls:' = 1
    }
    # Sprint 22 (D3): the formation cells on a site clear of the camp's dialogue zone.
    's22-formation-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'fly controls setup:' = 1; 'formation setup:' = 1
        'formation off:' = 1; 'formation off-held:' = 1; 'formation on:' = 1; 'formation on-held:' = 1; 'formation off-side:' = 1; 'formation on-side:' = 1; 'formation stop one:' = 2; 'formation replace one:' = 2; 'formation take:' = 1
    }
    's15-formation-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'fly controls setup:' = 1; 'formation setup:' = 1
        'formation off:' = 1; 'formation on:' = 1; 'formation take:' = 1
    }
    's15-pad-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'direct pad setup:' = 1; 'direct pad height:' = 2; 'direct pad level:' = 1; 'direct pad land:' = 2; 'direct pad recording:' = 1; 'moving pad: cancel:' = 1
    }
    's16-orders-spell-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'orders setup:' = 1; 'orders marker compare:' = 1; 'orders wobble:' = 1; 'orders marker:' = 1; 'orders again:' = 1; 'orders bend:' = 1; 'orders bend price:' = 1; 'orders failed:' = 1
        'orders refused:' = 1; 'orders onward:' = 1; 'orders next turn:' = 1; 'orders log:' = 1; 'orders lockout:' = 1
        'orders spell:' = 1
    }
    's16-attack-spell-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'attack setup:' = 1; 'attack approach:' = 1; 'attack in range:' = 1
    }
    's16-indoor-spell' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'indoor cap:' = 1; 'indoor order:' = 1; 'indoor key:' = 1; 'indoor doorway:' = 1; 'indoor sill:' = 1; 'indoor teleport:' = 1; 'indoor arch:' = 1; 'indoor arch turn:' = 1
    }
    's16-teleport-spell-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'teleport setup:' = 1; 'teleport level:' = 1; 'teleport floor:' = 1; 'teleport next:' = 1
        'teleport pinned:' = 1; 'teleport escape:' = 1; 'teleport range:' = 1; 'teleport shift:' = 1; 'teleport control:' = 1
    }
    's16-realtime-spell-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'realtime entry:' = 1; 'realtime order:' = 1; 'realtime pause:' = 1; 'realtime rounds:' = 1; 'realtime takeoff:' = 1
        'realtime modes:' = 1; 'realtime exit:' = 1; 'realtime own:' = 1; 'realtime stop:' = 1; 'realtime expiry:' = 1; 'realtime dispel:' = 1; 'realtime pace:' = 1
    }
    's16-passage-turn' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'passage pictured:' = 1; 'passage setup:' = 1; 'passage door:' = 1; 'passage stop:' = 1; 'passage stop landing:' = 1; 'passage redirect:' = 1; 'passage unaffordable:' = 1; 'passage sill:' = 1; 'passage held second click:' = 1
    }
    # Sprint 20 (B1): the game's own walk through the tavern's low doorway, held for Flight's descent; the returns, Stop and
    # another unit's command during it. The return, Stop and other-unit cells may be not shown (their setup is a fight each).
    's20-passage' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'passage walk setup:' = 1; 'passage walk:' = 1; 'passage walk landing:' = 1
        # Codex R1-F7: every cell is required (a missed prerequisite is a not-shown cell, never an absent one).
        'passage arch setup:' = 1; 'passage arch walk:' = 1; 'direct reversal: descent inTime' = 1; 'direct reversal: descent late' = 1
        'passage walk stop:' = 1; 'passage walk other unit:' = 1
    }
    's16-passage-turn-off' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'passage pictured:' = 1; 'passage setup:' = 1; 'passage door:' = 1; 'passage stop:' = 1; 'passage stop landing:' = 1; 'passage redirect:' = 1; 'passage unaffordable:' = 1; 'passage sill:' = 1; 'passage held second click:' = 1
    }
    's16-gather' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'gather setup:' = 1; 'gather ordinary:' = 1; 'gather cancelled:' = 1; 'gather carried:' = 1
    }
    's16-configs-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'configs setup:' = 1; 'configs pilot off:' = 1; 'configs original:' = 1; 'configs both:' = 1; 'configs pace:' = 1
    }
    's16-bounce-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'bounce measured:' = 1; 'bounce steady:' = 1
    }
    's17-lifecycle' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'lifecycle setup:' = 1; 'lifecycle selection:' = 1; 'lifecycle pause:' = 1; 'lifecycle wings off:' = 1
        'lifecycle combat:' = 1; 'lifecycle disable:' = 1; 'lifecycle unconscious in combat:' = 1; 'lifecycle fallen wing hit:' = 1
    }
    # Codex round 3, R3-F3: a grounded control with Flight disabled makes no takeoff, so it has no flight source to check.
    's17-walker-stop-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'walker stop setup:' = 1; 'walker stop:' = 1
    }
    's17-placement-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'placement setup:' = 1; 'placement high:' = 1; 'placement control:' = 1
    }
    's17-disable-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'disable hover:' = 1; 'disable order:' = 1; 'disable realtime:' = 1; 'disable teleport pin:' = 1
    }
    's17-pad-passage' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'pad passage setup:' = 1; 'pad passage:' = 1
    }
    # Pro F1 (2026-12-28): the walk Flight holds as the player's when a return replaces it (a second plain click, the arch's
    # descent). The descent cells may be not shown (their setup is a fight at the arch); the second click's setup is required.
    # Sprint 21 (C3): an interrupt against an empty predicate during Flight's height order, against Stop, a replacement and the
    # plain interrupt.
    's21-interrupt-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'interrupt setup:' = 1; 'interrupt empty predicate:' = 1; 'interrupt inactive brain:' = 1; 'interrupt stop:' = 1
        'interrupt replacement:' = 1; 'interrupt plain:' = 1; 'interrupt scripted:' = 1; 'interrupt realtime brain:' = 1
    }
    's18-walk-owner-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'walk owner setup:' = 1
    }
    # Sprint 19 (A1, A2): one fight clear of the area's script zones, default controls, the same unit as a walker with Flight
    # disabled, a walker with Flight active and a flyer (Wings, or the Fly spell in the -spell variant), from a player's click.
    's19-combat-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'combat site:' = 1; 'combat setup:' = 1; 'combat no interruption:' = 1
        'combat walker off in range:' = 1; 'combat walker off approach:' = 1
        'combat walker on in range:' = 1; 'combat walker on approach:' = 1; 'combat walker on moving:' = 1; 'combat walker on spent:' = 1
        'combat flyer in range:' = 1; 'combat flyer approach:' = 1; 'combat flyer moving:' = 1; 'combat flyer spent:' = 1
        'combat walker off manual:' = 1; 'combat flyer manual:' = 1; 'combat walker off ranged weapon:' = 1; 'combat flyer ranged weapon:' = 1; 'combat flyer obstructed:' = 1; 'combat flyer boundary pursuit:' = 1; 'combat flyer boundary stop:' = 1
    }
    's19-combat-spell-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'combat site:' = 1; 'combat setup:' = 1; 'combat no interruption:' = 1
        'combat walker off in range:' = 1; 'combat walker off approach:' = 1
        'combat walker on in range:' = 1; 'combat walker on approach:' = 1; 'combat walker on moving:' = 1; 'combat walker on spent:' = 1
        'combat flyer in range:' = 1; 'combat flyer approach:' = 1; 'combat flyer moving:' = 1; 'combat flyer spent:' = 1
        'combat walker off manual:' = 1; 'combat flyer manual:' = 1; 'combat walker off ranged weapon:' = 1; 'combat flyer ranged weapon:' = 1; 'combat flyer obstructed:' = 1; 'combat flyer boundary pursuit:' = 1; 'combat flyer boundary stop:' = 1
    }
    's19-combat-rt-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'combat site:' = 1; 'combat setup:' = 1; 'combat no interruption:' = 1
        'combat walker off in range:' = 1; 'combat walker off approach:' = 1
        'combat walker on in range:' = 1; 'combat walker on approach:' = 1; 'combat walker on moving:' = 1
        'combat flyer in range:' = 1; 'combat flyer approach:' = 1; 'combat flyer moving:' = 1
    }
    's19-combat-rt-spell-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'combat site:' = 1; 'combat setup:' = 1; 'combat no interruption:' = 1
        'combat walker off in range:' = 1; 'combat walker off approach:' = 1
        'combat walker on in range:' = 1; 'combat walker on approach:' = 1; 'combat walker on moving:' = 1
        'combat flyer in range:' = 1; 'combat flyer approach:' = 1; 'combat flyer moving:' = 1
    }
    # Sprint 19 (A3): the next order after two moves, a Stop, a failed approach, a target's death and a five-foot step.
    's19-next-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'combat site:' = 1; 'next setup:' = 1; 'next no interruption:' = 1
        'next walker off two moves:' = 1; 'next walker off stop:' = 1; 'next walker off turn after failure:' = 1; 'next walker off death:' = 1; 'next walker off five-foot step:' = 1
        'next flyer two moves:' = 1; 'next flyer stop:' = 1; 'next flyer turn after failure:' = 1; 'next flyer death:' = 1; 'next flyer five-foot step:' = 1; 'next flyer direct after step:' = 1
    }
    # Sprint 19 (A4): height and reach, the enemies' AI with the flyer and then the whole party airborne, and landing.
    's19-height-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'combat site:' = 1; 'height setup:' = 1
        'height low:' = 1; 'height high:' = 1; 'height enemy turns:' = 1; 'height party airborne:' = 1; 'height landing:' = 1; 'height opportunity:' = 1
    }
    's18-climb-checks-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'climb checks exploration:' = 1; 'climb checks setup:' = 1; 'climb checks realtime offer:' = 1; 'climb checks realtime success:' = 1
        'climb checks two selected:' = 1; 'climb checks panel:' = 1; 'climb checks realtime failure:' = 1; 'climb checks second flyer:' = 1
        'climb checks lock to turn-based:' = 1; 'climb checks lock to real time:' = 1; 'climb checks stale offer:' = 1; 'climb checks panel after lock:' = 1; 'climb checks controller:' = 1; 'climb checks lock to real time aimed:' = 1
    }
    's17-pad-realtime-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'pad destination setup:' = 1; 'pad entry:' = 1; 'pad cursor:' = 1; 'pad pending:' = 1; 'pad forced close:' = 1; 'pad realtime:' = 1
    }
    's17-attack-repeat-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'attack repeat setup:' = 1; 'attack repeat open:' = 1; 'attack repeat away:' = 1; 'attack repeat grounded:' = 1; 'attack repeat told:' = 1
        'attack repeat player:' = 1; 'attack repeat walker player:' = 1
    }
    's17-cost-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'cost measured:' = 1; 'cost readout:' = 1; 'cost hover repeats:' = 1; 'cost flying work:' = 1; 'cost disabled:' = 1
    }
    's16-winghit-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'winghit high:' = 1; 'winghit success:' = 1; 'winghit zero:' = 1; 'winghit dedupe:' = 1; 'winghit low:' = 1; 'winghit off:' = 1; 'winghit pause:' = 1
    }
    's16-teleport-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'teleport setup:' = 1; 'teleport level:' = 1; 'teleport floor:' = 1; 'teleport next:' = 1
        'teleport pinned:' = 1; 'teleport escape:' = 1; 'teleport range:' = 1; 'teleport shift:' = 1; 'teleport control:' = 1; 'teleport party:' = 1
    }
    's16-realtime-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'realtime entry:' = 1; 'realtime order:' = 1; 'realtime pause:' = 1; 'realtime rounds:' = 1; 'realtime takeoff:' = 1
        'realtime modes:' = 1; 'realtime exit:' = 1; 'realtime own:' = 1; 'realtime stop:' = 1; 'realtime winghit:' = 1; 'realtime pace:' = 1
    }
    's16-attack-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'attack setup:' = 1; 'attack approach:' = 1; 'attack in range:' = 1
    }
    's16-attack-indoor-cap' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'attack indoor setup:' = 1; 'attack indoor cap:' = 1; 'attack indoor doorway high:' = 1
    }
    's16-attack-indoor-cap-spell' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'attack indoor setup:' = 1; 'attack indoor cap:' = 1; 'attack indoor doorway high:' = 1
    }
    's16-attack-cells-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'attack cells setup:' = 1; 'attack explicit:' = 1; 'attack stop:' = 1; 'attack moving:' = 1; 'attack spent:' = 1
        'attack weapon:' = 1; 'attack death:' = 1; 'attack grounded:' = 1
    }
    # Codex round 4 (R2-F6): the five-foot step alone, so its remaining attempt repeats none of the exhausted attack cells.
    's16-attack-step-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'attack cells setup:' = 1; 'attack five-foot step:' = 1
    }
    's16-gather-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'gather open setup:' = 1; 'gather ordinary:' = 1; 'gather cancelled:' = 1; 'gather carried:' = 1
    }
    's16-attack-indoor' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'attack indoor setup:' = 1; 'attack indoor low:' = 1; 'attack indoor doorway:' = 1
    }
    's16-attack-indoor-spell' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'attack indoor setup:' = 1; 'attack indoor low:' = 1; 'attack indoor doorway:' = 1
    }
    's16-indoor' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'indoor cap:' = 1; 'indoor order:' = 1; 'indoor key:' = 1; 'indoor doorway:' = 1; 'indoor sill:' = 1; 'indoor teleport:' = 1; 'indoor arch:' = 1; 'indoor arch turn:' = 1
    }
    's16-orders-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'orders setup:' = 1; 'orders marker compare:' = 1; 'orders wobble:' = 1; 'orders marker:' = 1; 'orders again:' = 1; 'orders bend:' = 1; 'orders bend price:' = 1; 'orders failed:' = 1
        'orders refused:' = 1; 'orders onward:' = 1; 'orders next turn:' = 1; 'orders log:' = 1; 'orders lockout:' = 1
    }
    's15-direct-open' = [ordered]@{
        'native level:' = 1
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'vertical order:' = 6; 'vertical land:' = 2
        'direct setup:' = 1; 'direct sweep:' = 1; 'direct press:' = 1; 'direct reversal:' = 1
    }
    's08-diagonal-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'diagonal setup:' = 1
        'diagonal climb and descent:' = 1
        'diagonal film:' = 1
        'diagonal corner:' = 1
        'diagonal stop:' = 1
        'diagonal pause:' = 1
        'diagonal blocked:' = 1
        'diagonal held press discarded:' = 1
        'diagonal held press corner:' = 1
        'diagonal held press arrival:' = 1
        'diagonal displaced into the end:' = 1
        'diagonal held press late:' = 1
        'diagonal nudged while blocked:' = 1
        'diagonal drifted while blocked:' = 1
        'diagonal reblocked:' = 1
        'diagonal shoved as released (known limitation, owner amendment of 2026-12-14):' = 1
        'diagonal opposing shifts:' = 1
        'diagonal paused near the arrival:' = 1
        'diagonal blocked near the arrival:' = 1
        'diagonal paused after the move finished:' = 1
        'diagonal blocked after the move finished:' = 1
        'diagonal held press released while paused:' = 1
    }
    's08-combat-open' = [ordered]@{
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'combat glide setup:' = 1
        'combat glide climb:' = 1
        'combat glide stop:' = 1
        'combat glide held press:' = 1
        'combat glide stop while held:' = 1
        'combat glide arrive while held:' = 1
        'combat glide exact:' = 1
        'combat glide 45:' = 1
        'combat glide next actor:' = 1
    }
    's08-combat-off-open' = [ordered]@{
        'combat glide accepted late key:' = 1
        'combat glide refused late key:' = 1
        'flight source:' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'combat glide setup:' = 1
        'combat glide climb:' = 1
        'combat glide stop:' = 1
        'combat glide held press:' = 1
        'combat glide stop while held:' = 1
        'combat glide arrive while held:' = 1
        'combat glide exact:' = 1
        'combat glide next actor:' = 1
    }
    's06-key-cost-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'key cost setup: native turn-based combat on A''s own turn, A on the ground with its Wings and alone selected' = 1
        'key cost: the takeoff key''s message reports the 0.5 m spent and the movement left from the readings the order was decided on' = 1
        'key cost: the height key''s message reports the 1 m spent and the movement left from the readings the order was decided on' = 1
        'key cost: the landing key''s message reports the decision-time cost of the 1.5 m landing into Grease although the flyer''s speed had changed' = 1
        'key cost: every command went through the flight keys'' own handler' = 1
    }
    's06-exact-budget-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'exact budget setup: native turn-based combat on A''s turn, A at 3.0 m on its Wings' = 1
        'exact budget: with exactly the displayed total left, three orders (a route of about 3 m and a 1 m height change) each arrived' = 1
        'exact budget: with exactly the displayed total left and the native walk charged more than the previewed route' = 1
        'exact budget: a walk charged more than the bound the order can absorb' = 1
        'exact budget: the game''s own click prediction run on the flyer during an order' = 1
        'exact budget: every gesture frame was an injected read of the product''s own input' = 1
    }
    's06-aim-handover-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'aim handover setup: native turn-based combat on A''s turn, A at 3.0 m on its Wings, the route check''s answer under the test''s control' = 1
        'aim handover: while a click waits for its route (the answer withheld), with the button and Ctrl up, Flight does not hold the game''s pointer' = 1
        'aim handover: the game''s own ground click made during that wait is carried out and replaces the waiting flight order' = 1
        'aim handover: with the waiting click''s search first taken over on the agent (and asked again), the game''s own ground click then replaces the flight order' = 1
        'aim handover: with nothing else asked of the character, the click that waited without the pointer is carried out' = 1
        'aim handover: while a click waits with Ctrl still held, the pointer stays Flight''s' = 1
        'aim handover: Page Up while a level move''s click waits for its route' = 1
        'aim handover: Page Down and Page Up while the click waits' = 1
        'aim handover: a Page Up that is refused while the click waits' = 1
        'aim handover: the display after a Page Up that was carried out while a click waited still shows that key''s own message' = 1
        'aim handover: the display after a Page Up that was refused while a click waited still shows the refusal itself' = 1
        'aim handover: an order to move and climb a metre on the way, with Page Up and Page Down pressed during the flight' = 1
        'aim second click: after a height change confirmed and made at once, with Ctrl still down, a second click at another point does not reach the game' = 1
        'aim second click: during an order that is travelling, with Ctrl still down, a second click at another point does not reach the game either' = 1
        'aim second click: once Ctrl is up the pointer is the game''s again within one frame' = 1
        'aim second click: a Ctrl pressed anew over the interface while the click''s route is checked is not kept as Flight''s' = 1
        'aim second click: a click refused (the order would now cost more) while a Ctrl pressed anew over the interface is down leaves no aim and no preview' = 1
        'aim drift: a flyer that stands 9 cm farther from the destination than where its route was found is shown the route and the cost from where it stands' = 1
        'aim drift: approved with exactly its displayed total, then 9 cm farther from the destination while the click waits' = 1
        'aim drift: with movement to spare, 9 cm farther while the click waits' = 1
        'aim drift: a second click on that preview approves the new cost' = 1
        'aim drift: approved with exactly its displayed total, then 9 cm nearer the destination while the click waits' = 1
        'aim route: another search started on the flyer''s own movement agent in the call in which Flight asks for its route' = 1
        'aim edge: with the game''s screen-edge scrolling on, the camera scrolls from the screen''s edge before and after an aim and not while the aim is shaped' = 1
        'aim hints: in turn-based combat with the flyer selected and no aim, the gesture is named in the flyer''s own line of the altitude readout' = 1
        'aim hints: while aiming there, the readout adds how to set the height and how to confirm or cancel' = 1
        'aim hints: the screen size the run started with was restored' = 1
        'aim handover: every gesture frame was an injected read of the product''s own input' = 1
    }
    's06-aim-marker-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'aim marker setup: the mouse aim is installed, A is airborne at 3.0 m on its Wings and nothing of the preview exists before the first aim' = 1
        'aim marker: out of combat the preview shows the footprint on the ground point, the vertical cue and the primary marker at the aerial endpoint' = 1
        'aim marker: the committed order kept its confirmation marker at the aerial endpoint on every sample while it was carried out' = 1
        'aim marker: out of combat an order around a gap in the navmesh, previewed with its aerial destination and no route line, flew its hidden route' = 1
        'aim marker: a destination without a route is drawn refused' = 1
        'aim marker: releasing Ctrl and pressing Escape each removed the footprint, the vertical cue, the endpoint' = 1
        'aim marker: a height change alone was confirmed at its aerial endpoint, and the game''s Stop removed that confirmation in the same call' = 1
        'aim marker: selecting another character while the order was carried out removed its confirmation marker at once' = 1
        'aim marker combat setup: native turn-based combat on A''s turn, at 3.0 m' = 1
        'aim marker turn-based: the verified route is still drawn' = 1
        'aim marker: every gesture frame was an injected read of the product''s own input' = 1
    }
    's06-panel-hidden-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'panel hidden setup: mouse-and-keyboard mode, the diagnostic option off by default' = 1
        'panel hidden: grounded with Wings and hovering after the Wings icon''s takeoff, no panel is shown' = 1
        'panel hidden: while aiming (the preview''s label carries the height and the cost) and while the committed order moved A' = 1
        'panel hidden: a refused order is shown refused in the preview''s label and reported through Flight''s message, with no panel' = 1
        'panel hidden: the diagnostic option shows the panel for A with its buttons working' = 1
        'panel hidden: the option is registered with the mod manager (its window and save callbacks) and saving wrote its value' = 1
        'panel hidden: after a selection change and the Wings icon''s landing A is on the ground with no panel shown' = 1
    }
    's06-pose-bodies-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'pose bodies setup: a female and a male pregenerated character and a vanilla robe item are available' = 1
        'pose bodies: male-armour-fixture is posed by Flight''s own rig' = 1; 'pose bodies: female-own-outfit is posed by Flight''s own rig' = 1
        'pose bodies: female-robe is posed by Flight''s own rig' = 1; 'pose bodies: male-robe is posed by Flight''s own rig' = 1
        'pose bodies: a spell cast while hovering at 0.5 m' = 1
    }
    's04-ui-panel-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'ui panel: the diagnostic option is off by default and was switched on for this scenario' = 1
        'ui panel: hidden for the selected flyer before it has Wings' = 1
        'ui panel: discovered: with Wings on, the panel shows the selected flyer, says it can fly and offers Take off' = 1
        'ui panel: Take off planned a takeoff to 0.5 m, free out of combat, and changed nothing' = 1; 'ui panel: pressed again on the ground, the button still plans the takeoff to 0.5 m and nothing higher' = 1; 'ui panel: Confirm took off to the planned 0.5 m' = 1
        'ui panel: from the 0.5 m takeoff an explicit altitude brought the flyer to 3.0 m for the later stages' = 1
        'ui panel: Cancel discarded a planned climb to 5.0 m and changed nothing' = 1
        'ui panel: a Land press held while the selection changed to another flyer landed neither flyer' = 1
        'ui panel combat setup: native turn-based combat on the flyer''s turn, at 3.0 m' = 1
        'ui panel combat: a planned climb beyond the movement left is shown refused with the reason, and Confirm refuses it, spending nothing' = 1
        'ui panel combat: Lower recovered an affordable climb, and Confirm spent exactly the quoted movement' = 1
        'ui panel combat: a Land press held while the height changed landed nothing and billed no landing' = 1
        'ui panel combat: Land, with its cost shown, landed the flyer and spent exactly the quoted movement' = 1
        'ui panel: after landing the panel shows the grounded flyer again' = 1
        'ui panel: every panel action reached its own button' = 1
        'ui panel: no panel action dispatched a move order or moved the flyer' = 1
    }
    's04-gamepad-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'gamepad setup: the game is in gamepad mode with its gameplay input layers loaded' = 1
        'gamepad: in the game''s gamepad mode with flight mode closed there is no flight panel (none built) and the readout''s one line names the selected flyer' = 1
        'gamepad: holding the open button opened flight mode, which took the game''s input' = 1
        'gamepad: D-pad up planned a free takeoff to 0.5 m and Confirm took off to it' = 1
        'gamepad: from the 0.5 m takeoff an explicit altitude brought the flyer to 3.0 m for the later stages' = 1
        'gamepad: Decline cancelled a planned climb, changed nothing, and kept flight mode open' = 1
        'gamepad: Decline with nothing planned closed flight mode and every button is the game''s again' = 1
        'gamepad: closing flight mode while the open button is still held keeps Flight''s layer' = 1
        'gamepad: when the panel goes away while the open button is held' = 1
        'gamepad: a player''s melee order on a flyer out of height reach is refused with its reason drawn on screen' = 1
        'gamepad: disabling Flight while the open button is held' = 1
        'gamepad: the game leaving ordinary play for a full-screen window while flight mode is open with a height planned closes the mode and leaves no panel and no plan' = 1
        'gamepad: a window that takes the controller''s input without the game leaving ordinary play' = 1
        'gamepad: when another selected character becomes the flyer while flight mode is open with a takeoff planned' = 1
        'gamepad: on every frame of the run the full panel was shown exactly while flight mode was open' = 1
        'gamepad combat setup: native turn-based combat on the flyer''s turn, at 3.0 m' = 1
        'gamepad combat: a planned climb beyond the movement left is shown refused with the reason, and Confirm refuses it, spending nothing' = 1
        'gamepad combat: D-pad down recovered an affordable climb, and Confirm spent exactly the quoted movement' = 1
        'gamepad combat: the land button, with the landing cost shown, landed the flyer and spent exactly the quoted movement' = 1
        'gamepad: after landing, Decline closed flight mode and the game''s in-game layer has the input again' = 1
        'gamepad: every flight action was a gamepad press Flight''s gamepad mode handled from its poll' = 1
        'gamepad: no gamepad press dispatched a move order or moved the flyer' = 1
    }
    's04-gamepad-probe' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'gamepad probe: the input state, Rewired and the gamepad layers were recorded, and the controller mode was restored' = 1
    }
    's03-hover-unload' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'hover unload setup: the flyer took off on its Wings (override off, flight bound to the Red Wings instance) and the stance is posed' = 1
        'hover unload: a controlled landing (the probe''s known rotations as the stance''s base, no animator rewriting the legs) released the stance' = 1
        'hover unload: the product''s unload, with no animation tick after the stance was applied' = 1
    }
    'r01-airborne-floor' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 3
        'r01 placement observed: TR2' = 1
        'r01 placement observed: VT6' = 1
        'r01 placement observed: SL1' = 1
        'r01 within 0.05 m: TR2' = 1
        'r01 within 0.05 m: VT6' = 1
        'r01 within 0.05 m: SL1' = 1
    }
    'r01-mesh-points' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'r01 winding: palace' = 1
        'r01 winding: tavern' = 1
        'r01 winding: vordakai' = 1
        'r01 winding: staglord' = 1
        'r01 winding: caves' = 1
        'r01 mesh samples: palace' = 1
        'r01 mesh samples: tavern' = 1
        'r01 mesh samples: vordakai' = 1
        'r01 mesh samples: staglord' = 1
        'r01 mesh samples: caves' = 1
        'r01 temporary geometry removed: palace' = 1
        'r01 temporary geometry removed: tavern' = 1
        'r01 temporary geometry removed: vordakai' = 1
        'r01 temporary geometry removed: staglord' = 1
        'r01 temporary geometry removed: caves' = 1
    }
    'r01-floor-pairs' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 3
        'floor: ordinary settings' = 1
        'floor pair: sky' = 1
        'floor pair: seam' = 1
        'floor: VT6-travel' = 1
        'floor: VT6-induced' = 1
        'floor: TR2-idle' = 1
        'floor: TR2-travel' = 1
        'floor: TR2-induced' = 1
        'floor: VT6-low' = 1
        'floor: TR2-low' = 1
        'floor: sky-ground' = 1
        'floor: sky-air' = 1
        'floor: seam-ground' = 1
        'floor: seam-air' = 1
    }
    'r01-room-survey' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'rooms: palace' = 1
        'rooms: tavern' = 1
        'rooms: caves' = 1
        'rooms: staglord' = 1
    }
    'r01-room-baseline' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 1
        'room: palace loaded' = 1
        'timing: grounded' = 1
        'timing: hover' = 1
        'timing: moving' = 1
        'access: same climb' = 1
        'access: hall travel' = 1
        'access: landing' = 1
        'room: sampled carpet' = 1
        'grant: carpet' = 1
        'grant: atrium' = 1
        'room: sampled atrium' = 1
        'room: atrium survey' = 1
    }
    'r01-opening-survey' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'opening: TR2' = 1
        'opening: SL5' = 1
        'opening: VT2' = 1
        'opening: VT6' = 1
    }
    'r01-arch-audit' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 1
        'arch: loaded' = 1
        'arch: section' = 1
        'grant: south' = 1
        'grant: north' = 1
        'sill: ground southbound' = 1
        'sill: ground northbound' = 1
        'arch: southbound' = 1
        'arch: northbound' = 1
    }
    'r01-galleries' = [ordered]@{
        'room: sampled carpet' = 1
        'room: sampled atrium' = 1
        'grant: carpet' = 1
        'grant: atrium' = 1
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 3
        'room: palace loaded' = 1
        'timing: grounded' = 1
        'timing: hover' = 1
        'timing: moving' = 1
        'access: same climb' = 1
        'access: hall travel' = 1
        'access: landing' = 1
        'door: closed boundary' = 1
        'room: atrium hover' = 1
        'room: atrium boundary' = 1
    }
    'r01-other-rooms' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 3
        'room: TV1' = 1
        'room: OS1' = 1
        'room: SL1' = 1
        'tavern: upstairs' = 1
        'tavern: stairs' = 1
    }
    'r01-gallery-input' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 1
        'gallery: loaded' = 1
        'gallery: low' = 1
        'passage: gallery climb' = 1
        'passage: gallery arrival' = 1
        'passage: gallery height' = 1
        'gallery: landing' = 1
        'gallery: forward walk' = 1
    }
    'r01-crossing' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 1
        'passage: loaded' = 1
        'passage: hover' = 1
        'passage: climb' = 1
        'passage: land' = 1
        'passage: walk' = 1
        'passage: out refusal' = 1
        'passage: out descend' = 1
        'passage: out arrival' = 1
        'passage: out height' = 1
        'passage: out rise' = 1
        'passage: back refusal' = 1
        'passage: back descend' = 1
        'passage: back arrival' = 1
        'passage: back height' = 1
        'passage: back rise' = 1
    }
    'r01-watchtower' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 1
        'passage: loaded' = 1
        'passage: hover' = 1
        'passage: climb' = 1
        'passage: land' = 1
        'passage: walk' = 1
        'passage: out refusal' = 1
        'passage: out descend' = 1
        'passage: out arrival' = 1
        'passage: out height' = 1
        'passage: out rise' = 1
        'passage: back refusal' = 1
        'passage: back descend' = 1
        'passage: back arrival' = 1
        'passage: back height' = 1
        'passage: back rise' = 1
    }
    'r01-world-practice' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 2
        'practice: Gallery ready' = 1
        'practice: Gallery clear' = 1
        'practice: Aisle ready' = 1
        'practice: Aisle clear' = 1
    }
    'r01-throne-survey' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'survey: nave' = 1
        'survey: paths' = 1
        'survey: centre' = 1
        'grant: runner north' = 1
        'grant: runner south' = 1
        'survey: runner light' = 1
        'survey: overhead' = 1
        'grant: nave north' = 1
        'grant: nave south' = 1
    }
    'r01-throne-crossing' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 1
        'passage: loaded' = 1
        'passage: hover' = 1
        'passage: climb' = 1
        'passage: land' = 1
        'passage: walk' = 1
        'passage: out refusal' = 1
        'passage: out descend' = 1
        'passage: out arrival' = 1
        'passage: out height' = 1
        'passage: out rise' = 1
        'passage: back refusal' = 1
        'passage: back descend' = 1
        'passage: back arrival' = 1
        'passage: back height' = 1
        'passage: back rise' = 1
    }
    'r01-walk-replay' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'control: never flown' = 1
        'control: previous exit' = 1
        'pair: previous exit' = 1
        'control: previous gallery' = 1
        'pair: previous gallery' = 1
        'control: previous supplied' = 1
        'pair: previous supplied' = 1
        'control: previous native' = 1
        'pair: previous native' = 1
        'control: first supplied' = 1
        'pair: first supplied' = 1
        'control: first native' = 1
        'pair: first native' = 1
        'control: release supplied' = 1
        'pair: release supplied' = 1
        'control: release native' = 1
        'pair: release native' = 1
        'control: baseline gallery' = 1
        'pair: baseline gallery' = 1
        'control: wide gallery' = 1
        'pair: wide gallery' = 1
        'control: wide supplied' = 1
        'pair: wide supplied' = 1
        'control: wide native' = 1
        'pair: wide native' = 1
        'control: old supplied' = 1
        'pair: old supplied' = 1
        'control: old native' = 1
        'pair: old native' = 1
        'control: old gallery' = 1
        'pair: old gallery' = 1
        'control: atrium' = 1
        'pair: atrium' = 1
        'control: current supplied' = 1
        'pair: current supplied' = 1
        'control: current native' = 1
        'pair: current native' = 1
        'control: current exit' = 1
        'pair: current exit' = 1
        'control: current gallery' = 1
        'pair: current gallery' = 1
    }
    'r01-aisle-track' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 1
        'aisle: finished' = 1
        'passage: probe-' = 32
    }
    'r01-carpet-track' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 1
        'aisle: finished' = 1
        'passage: probe-' = 16
    }
    'r01-floor-guard' = [ordered]@{
        'product loaded and enabled' = 1
        'product carrier write hook ready' = 1
        'fixture is inside the isolated profile' = 1
        'flight source:' = 3
        'floor: ordinary settings' = 1
        'floor pair: sky' = 1
        'floor refusal: VT6' = 1
        'floor aimed: VT6' = 1
        'floor: ridge landing' = 1
        'floor: native unforced move' = 1
        'floor: view replacement' = 1
        'floor: replacement takeover' = 1
        'floor: TR2-exit' = 1
        'floor: TR2-ground' = 1
        'floor: TR2-ordinary' = 1
        'floor refusal: TR2' = 1
        'floor: VT6-low' = 1
        'floor: TR2-low' = 1
        'floor: sky-ground' = 1
        'floor: sky-air' = 1
    }
    'r01-ceiling-survey' = [ordered]@{
        'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'r01: physics environment recorded' = 1; 'r01: area inventory recorded' = 1; 'r01: survey finished' = 1
        'r01: dormant-geometry positive controls found' = 1; 'r01: every survey target loaded and sampled' = 1
        'r01: every survey file written' = 1; 'r01: every still written' = 1
    }
    'r01-ceiling-points' = [ordered]@{
        'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'r01: physics environment recorded' = 1; 'r01: points measured' = 1
        'r01: every planned area loaded' = 1; 'r01: every planned point measured' = 1; 'r01: every planned route measured' = 1
        'r01: instrument controls as expected' = 1; 'r01: dormant-geometry positive controls found' = 1
        'r01: reload repeat reproduced' = 1; 'r01: no render-probe errors' = 1; 'r01: every still written' = 1
        'r01: game-camera stills usable' = 1
    }
    's05-transition-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'transition setup: the mouse aim is installed and A is airborne at 3.0 m on its Wings, on the stack the launcher staged' = 1
        'transition setup: A stands before a gap in the navmesh with a route of several points around it' = 1
        'transition: the area unloading ended the flight order inside the unload itself' = 1
        'transition: the area unloading removed the order''s confirmation marker and destroyed every preview object' = 1
        'transition: real-time combat starting during an aimed order ended the order with the forced landing, in the same call' = 1
    }
    's05-aim-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'aim setup: the mouse aim is installed and A is airborne at 3.0 m on its Wings, on the stack the launcher staged' = 1
        'aim: Ctrl on a point 4 m ahead and the mouse raised 2 steps show the native route' = 1
        'aim: one click climbed A to 5.0 m and moved it along the previewed route to the previewed point' = 1
        'aim combat: a plan allowed in its preview and refused at the click after the movement left changed' = 1
        'aim: a move with a descent flew down along the way and arrived at the previewed point at 3.0 m' = 1
        'aim: Ctrl on A''s own ground point and the mouse raised 3 steps changed only the height' = 1
        'aim: releasing Ctrl and pressing Escape each discarded the preview' = 1
        'aim: a move with a descent interrupted after it started kept the height reached' = 1
        'aim combat setup: native turn-based combat on A''s turn, at 3.0 m' = 1
        'aim combat: the owner''s example (route plus climb from 3 m to 5 m) with a metre too little movement left was shown refused' = 1
        'aim combat: the same order with the quote left arrived at the point at 5.0 m and spent no more than the quote, once' = 1
        'aim ownership: the game''s Stop pressed halfway through a combined climb ended the order at the height reached' = 1
        'aim ownership: a newer order given during a combined climb replaced it' = 1
        'aim ownership: the game''s Stop pressed inside the arrival tolerance of a combined descent ended the order' = 1
        'aim ownership: a height key pressed during a combined descent kept its own height' = 1
        'aim ownership: the game''s Stop pressed while a click waited for its route cancelled it' = 1
        'aim abandon: the inventory window opened after an aimed order''s move had begun stopped that move' = 1
        'aim abandon: a command queued during an aimed order''s segment ended the order and stopped that segment at once' = 1
        'aim combat: a point whose own navmesh triangle was cut off after its preview was refused at the click as no route in turn-based combat' = 1
        'aim modes: opening the game''s inventory window while the preview was shown cleared it and freed the pointer' = 1
        'aim modes: Ctrl pressed over the interface started nothing, and a click over the interface during an aim committed nothing' = 1
        'aim combat: the inventory window opened while a click waited for its route cancelled the order' = 1
        'aim edges: a point pinned 80 px under the screen''s top edge still reached 9.0 m' = 1
        'aim route: a point the game''s pathfinder cannot reach from A was shown and refused as no route' = 1
        'aim route: out of combat, orders along routes with several points arrived at their points along the previewed routes' = 1
        'aim combat: an order to a point behind a gap in the navmesh was walked as its route''s segments' = 1
        'aim: every gesture frame was an injected read of the product''s own input' = 1
    }
    's05-toolbar-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'toolbar setup: A and B have their Wings icon on the action bar; granting and redrawing took nobody off; the stack is the one the launcher staged' = 1
        'toolbar: grounded with Wings on, A''s icon is unlit and hovering it offers Take off to 0.5 m' = 1
        'toolbar: a click on A''s Wings icon took A off to 0.5 m and lit the icon' = 1
        'toolbar: the next click landed A, the icon is unlit, and the Wings are still on' = 1
        'toolbar: with the Wings off, one click turned them on and took A off to 0.5 m' = 1
        'toolbar: B''s own Wings icon took B off and landed it while A stayed grounded' = 1
        'toolbar: a press on A''s Wings icon held while the selection changed to B ordered nobody' = 1
        'toolbar: a press on another of A''s abilities held while the selection changed to B''s Wings in that position ordered nobody' = 1
        'toolbar: a held press is bound to what it showed' = 1
        'toolbar combat: a press that showed a refused landing did not land when the refusal cleared while the button was held' = 1
        'toolbar: a press on A''s Wings icon whose button was given another of A''s abilities while held triggered nothing' = 1
        'toolbar combat setup: native turn-based combat on A''s turn, A grounded' = 1
        'toolbar combat: the Wings icon showed the takeoff''s cost, took A off to 0.5 m and spent exactly the quoted movement' = 1
        'toolbar combat: from the 0.5 m takeoff an explicit altitude brought A to 3.0 m for the landing stages' = 1
        'toolbar combat: with too little movement the Wings icon refused the landing with its reason' = 1
        'toolbar combat: on a fresh turn the Wings icon landed A and spent exactly the quoted movement' = 1
        'toolbar: every click was the game''s UGUI event sequence on the slot''s own button' = 1
    }
    's06-takeoff-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'takeoff setup: A has its Wings icon on the action bar; granting and redrawing took nobody off; the developer override is off; the stack is the one the launcher staged' = 1
        'takeoff: out of combat, grounded with the Wings on, the Wings icon''s hint offers a takeoff to 0.5 m, free' = 1
        'takeoff: the click on the Wings icon took A off to exactly 0.5 m' = 1
        'takeoff: the next click landed A from 0.5 m' = 1
        'takeoff keys: the ascend command took A from the ground to 0.5 m' = 1
        'takeoff keys: a second ascend climbed one step, 0.5 m to 1.5 m' = 1
        'takeoff keys: descend returned A to 0.5 m' = 1
        'takeoff keys: a further descend is refused at the 0.5 m minimum' = 1
        'takeoff keys: land restored the ground from 0.5 m' = 1
        'takeoff: with the Wings off, the hint offers a takeoff to 0.5 m that turns the Wings on, and one click turned them on and took A off to 0.5 m' = 1
        'takeoff combat setup: native turn-based combat on A''s own turn, A grounded with the Wings on' = 1
        'takeoff combat: on A''s own turn the Wings icon''s hint shows the takeoff to 0.5 m costing 0.5 m (1.6 ft) of movement, and the click took A off to 0.5 m and spent exactly that' = 1
        'takeoff combat: the key command landed A from 0.5 m, charged exactly 0.5 m' = 1
        'takeoff combat: the key command took A off to 0.5 m, charged exactly 0.5 m' = 1
        'takeoff combat: the Wings icon''s hint shows the landing from 0.5 m costing 0.5 m (1.6 ft) of movement, and the click landed A and spent exactly that' = 1
        'takeoff combat: with less than 0.5 m of movement left the Wings icon''s hint shows the takeoff refused, and the click was refused with nothing charged or changed' = 1
        'takeoff combat: with less than 0.5 m of movement left the key command''s takeoff was refused atomically' = 1
        'takeoff combat: after the refusals A is still on the ground with the turn''s movement as it was before them' = 1
        'takeoff combat: with 0.75 m of movement left (more than the takeoff''s 0.5 m, a quarter of the old 3 m) the key command''s takeoff was accepted' = 1
        'takeoff: every click was the game''s UGUI event sequence on the slot''s own button' = 1
    }
    's05-source-stack' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'stack setup: A and B each have active Wings the product recognizes, the developer override off, on the stack the launcher staged' = 1
        'stack: A took off to 0.5 m on its Wings through the controls'' command' = 1
        'airborne move: a native move order travelled at the carrier height' = 1
        'stack: B took off and landed on its own while A stayed at 0.5 m' = 1
        'stack: an unrelated Wings buff does not start flight' = 1
        'stack: B''s own Wings, suppressed by the game, do not start flight' = 1
        'stack: losing A''s Wings landed A alone, and B stayed at 0.5 m' = 1
        'stack: Grease membership holds grounded B and not A at 0.5 m, and holds A once it lands' = 1
        'stack: the Wings AC bonus against a melee attacker without Wings applies once' = 1
        'stack: after the scenario both characters are grounded, their views on the ground, and nothing is held' = 1
    }
    's05-source-diagnose' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'diagnose: the loaded mod stack is the one the launcher staged, and the product''s source resolution was recorded' = 1
        'diagnose: A (AbilityWingsDraconicRed) toggle, buff, identity verdict and takeoff were recorded' = 1
        'diagnose: B (AbilityWingsDemon) toggle, buff, identity verdict and takeoff were recorded' = 1
        'diagnose: a party member without Wings is refused takeoff' = 1
    }
    's03-source-play' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'source play setup: the Wings source registry scan completed, the developer override is off' = 1
        'source play: the whole scenario ran out of combat' = 1; 'source play: without Wings the player''s takeoff is refused' = 1; 'source play: with the Wings toggled off the takeoff is refused' = 1
        'source play: toggling the Wings ability on applies BuffWingsDraconicRed' = 1; 'source play: the Wings buff has no duration' = 1
        'source play: takeoff through the player controls' = 1; 'source play: climb through the player controls' = 1
        'source play: descend through the player controls' = 1; 'source play: land through the player controls' = 1
        'source play: toggling the Wings off during a sourced flight lands the flyer' = 1; 'source play: after the lost-source landing the flyer walks at least 1 m' = 1
        'source play: Dispel Magic on the airborne flyer removed the Mage Armor control' = 1; 'source play: the granted Wings feature added its activatable ability' = 1
    }
    's13-air-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
        'save: spell cast' = 1; 'save: sourced takeoff' = 1; 'save: grounded companion' = 1; 'save: live snapshot' = 1; 'save: settled archive' = 1; 'save: independent party' = 1
        'save: stable before input' = 1; 'save: legal before request' = 1
    }
    's13-air-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
        'save: cold grounded companion' = 1; 'save: command lit' = 1; 'save: height accepted and settled' = 1; 'save: under chandelier' = 1; 'save: resumed control' = 1
        'save: climbed' = 1; 'save: safe descent' = 1; 'save: independent party' = 1; 'save: companion landed' = 1; 'save: command gone' = 1; 'save: walk away' = 1
        'save: stable before input' = 1
    }
    's13-air-practice' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
        'save: cold grounded companion' = 1; 'save: stable before input' = 1; 'save: command lit' = 1; 'save: practice' = 1
    }
    's13-air-retry-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
        'save: spell cast' = 1; 'save: sourced takeoff' = 1; 'save: descent save refused' = 1; 'save: live snapshot' = 1; 'save: settled archive' = 1
        'save: stable before input' = 1; 'save: legal before request' = 1
    }
    's13-air-absent-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
        'save: live snapshot' = 1; 'save: settled archive' = 1; 'save: walk away' = 1
        'save: product absent' = 1; 'save: stable before input' = 1; 'save: legal before request' = 1
    }
    's13-air-return-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: first control' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
        'save: spell flight after return' = 1; 'save: walk away' = 1; 'save: stable before input' = 1
    }
    's13-learn-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: spell setup' = 1; 'save: casters joined' = 1
        'save: learned through level-up' = 1; 'save: prepared twice' = 1; 'save: on the action bars' = 1; 'save: cast and active' = 1; 'save: learned state recorded' = 1
        'save: settled archive' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's13-learn-upgrade' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: spells, slots, bars and effects as saved' = 1; 'save: walk away' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: option cycle' = 1
    }
    's13-learn-added' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: spells, slots, bars and effects as saved' = 1; 'save: walk away' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: option cycle' = 1
        'save: choice option' = 1; 'save: legacy recast' = 2; 'save: no duplicate Fly choice' = 1; 'save: independent book' = 1
    }
    's13-learn-pair-off-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: spells, slots, bars and effects as saved' = 1; 'save: walk away' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: option cycle' = 1
        'save: choice option' = 1; 'save: legacy recast' = 2; 'save: no duplicate Fly choice' = 1; 'save: settled archive' = 1
    }
    's13-learn-pair-off-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: spells, slots, bars and effects as saved' = 1; 'save: walk away' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: option cycle' = 1
    }
    's13-learn-pair-on-write' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: spells, slots, bars and effects as saved' = 1; 'save: walk away' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: option cycle' = 1
        'save: choice option' = 1; 'save: legacy recast' = 2; 'save: no duplicate Fly choice' = 1; 'save: settled archive' = 1
    }
    's13-learn-pair-on-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: spells, slots, bars and effects as saved' = 1; 'save: walk away' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1; 'save: option cycle' = 1
    }
    's13-learn-read' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: spells, slots, bars and effects as saved' = 1; 'save: walk away' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's13-learn-absent' = [ordered]@{
        'save: product absent' = 1; 'save: roster and process' = 1; 'save: immutable input' = 1; 'save: absent load outcome as expected for this stack' = 1
    }
    's13-learn-absent-write' = [ordered]@{
        'save: product absent' = 1; 'save: roster and process' = 1; 'save: immutable input' = 1; 'save: absent load outcome as expected for this stack' = 1
        'save: walk away' = 1; 'save: settled archive' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's13-learn-absent-reload' = [ordered]@{
        'save: product absent' = 1; 'save: roster and process' = 1; 'save: immutable input' = 1; 'save: absent load outcome as expected for this stack' = 1
        'save: walk away' = 1; 'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's13-learn-return' = [ordered]@{
        'save: roster and process' = 1; 'save: immutable input' = 1; 'save: spells, slots, bars and effects as saved' = 1; 'save: walk away' = 1
        'save: only the load counter changed' = 1; 'save: bounded operations' = 1
    }
    's13-fly-descent-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly descent setup' = 1; 'fly descent expiry' = 1; 'fly descent walk' = 1; 'fly descent low' = 1; 'fly descent dispel' = 1; 'fly descent recast' = 1
        # The separator is part of each name (Codex R5-F1 of stage C): 'fly descent wings:' and 'fly descent wings action:' are
        # distinct requirements, so neither check can stand in for the other.
        'fly descent second caster' = 1; 'fly descent wings:' = 1
        'fly descent controls' = 1; 'fly descent helpless' = 1; 'fly descent interrupted' = 1; 'fly descent aim:' = 1; 'fly descent spell-only aim' = 1; 'fly descent wings action:' = 1
        'fly descent unpaused press:' = 1
    }
    's13-fly-descent-turn-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly descent turn setup' = 1; 'fly descent turn dispel:' = 1; 'fly descent turn settlement' = 1; 'fly descent turn dispel descent' = 1; 'fly descent turn expiry' = 1
        'fly descent turn after' = 1
    }
    's13-fly-play-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly play: the recipient''s bar shows the Fly command' = 1; 'fly play: the command is never stored' = 1; 'fly play: with no Wings the player''s ascend' = 1
        'fly play: with Wings and Fly both on' = 1; 'fly play: a second character''s own Fly' = 1; 'fly play: the airborne Sorcerer casts Fly' = 1; 'fly play: both land on their commands' = 1
        'fly ui: the game''s bar draws' = 1; 'fly ui: an injected press' = 1; 'fly ui: a hold whose order' = 1; 'fly ui: the command cannot be dragged' = 1
        'fly ui: with one free slot' = 1; 'fly ui: with the Wings off and Fly on' = 1; 'fly ui: on the spell with the Wings also on' = 1
        'fly ui panel: a Confirm press held' = 1
    }
    # Pro's W1 of Sprint 13: a press on the other source's action holds nothing; the right source's still holds.
    's13-fly-landing-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly landing setup:' = 1; 'fly landing climb:' = 8
    }
    's13-fly-wrong-icon-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly wrong icon: a press on the Wings action' = 1; 'fly wrong icon: a press on the Fly command halfway' = 1; 'fly wrong icon: a press on the Fly command during its own climb' = 1
    }
    # Sprint 14: the Fly spell in ordinary play, with no lab request: the defaults, the player's option, one Fly, the cast, the command.
    's14-fly-saved-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly lifecycle start:' = 1; 'fly lifecycle cycle:' = 2; 'fly lifecycle learner:' = 2; 'fly lifecycle unload:' = 1
    }
    's14-fly-delayed-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly lifecycle start:' = 1; 'fly lifecycle cycle:' = 2; 'fly lifecycle learner:' = 2; 'fly lifecycle unload:' = 1
    }
    's14-fly-ordinary-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly ordinary: the defaults' = 1; 'fly ordinary: the option offers exactly one Fly' = 1; 'fly ordinary: the Wizard learns Fly' = 1
        'fly ordinary: the recipient''s Fly command' = 1
    }
    's13-fly-unrequested-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly unrequested: no lab request' = 1; 'fly unrequested: the ordinary spell' = 1; 'fly unrequested: the Wings still' = 1
    }
    's13-fly-budget-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly budget setup' = 1; 'fly budget speed' = 1; 'fly budget turn' = 1; 'fly budget height' = 1; 'fly budget exact' = 1; 'fly budget short' = 1
        'fly budget fresh move' = 1; 'fly budget load' = 1; 'fly budget landing' = 1; 'fly budget again' = 1
        'fly budget approval' = 1; 'fly budget stop' = 1; 'fly budget takeoff' = 1; 'fly budget hold' = 1; 'fly budget full move' = 1
        'fly budget restricted takeoff' = 1; 'fly budget rolled takeoff: with the pilot off' = 1
    }
    's13-fly-budget-pilot-open' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly budget setup' = 1; 'fly budget speed' = 1; 'fly budget turn' = 1; 'fly budget height' = 1; 'fly budget exact' = 1; 'fly budget short' = 1
        'fly budget fresh move' = 1; 'fly budget load' = 1; 'fly budget landing' = 1; 'fly budget again' = 1
        'fly budget approval' = 1; 'fly budget stop' = 1; 'fly budget takeoff' = 1; 'fly budget threshold' = 1; 'fly budget hold' = 1; 'fly budget full move' = 1
        'fly budget corner' = 1; 'fly budget sustain' = 1
        'fly budget restricted takeoff' = 1; 'fly budget restricted threshold' = 1; 'fly budget rolled takeoff: the minimum' = 1; 'fly budget key confirmation' = 1
        'fly budget mixed sources' = 1
    }
    # Sprint 13 D round 3 (Codex R1-F7): the qualified Wings cells on the Fly spell, at the spell's prices, and its price table;
    # the gamepad cells; the real-time fallback. The source watch requires every takeoff on the stack's Fly buff, no Wings.
    's13-fly-controls-open' = $destinationChecks + [ordered]@{ 'fly controls setup:' = 1; 'fly price table:' = 1 }
    's13-fly-controls-pilot-open' = $destinationChecks + [ordered]@{ 'fly controls setup:' = 1; 'fly price table:' = 1 }
    's13-fly-pad-open' = $padChecks + [ordered]@{ 'floor pad:' = 1; 'fly controls setup:' = 1 }
    's13-fly-realtime-open' = [ordered]@{
        'flight source:' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'fly controls setup:' = 1; 'fly realtime start:' = 1; 'fly realtime refusal:' = 1; 'fly realtime to turn-based:' = 1; 'fly realtime from turn-based:' = 1
        'fly realtime walk:' = 1
    }
    # Stage D round 4 (Codex R1-F7): the qualified high passage over real terrain (the throne room's chandelier crossing,
    # TR2) on the Fly spell: the r01-throne-crossing cells, after the Wizard's cast.
    's13-fly-crossing' = [ordered]@{
        'product loaded and enabled' = 1; 'product carrier write hook ready' = 1; 'fixture is inside the isolated profile' = 1
        'flight source:' = 1; 'fly controls setup:' = 1
        'passage: loaded' = 1; 'passage: hover' = 1; 'passage: climb' = 1; 'passage: land' = 1; 'passage: walk' = 1
        'passage: out refusal' = 1; 'passage: out descend' = 1; 'passage: out arrival' = 1; 'passage: out height' = 1; 'passage: out rise' = 1
        'passage: back refusal' = 1; 'passage: back descend' = 1; 'passage: back arrival' = 1; 'passage: back height' = 1; 'passage: back rise' = 1
    }
    's13-spell-cast' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'fly cast setup: the stack''s Fly, Wizard and Sorcerer classes and a caster body resolved' = 1
        'fly cast: a Wizard learns Fly through level-up' = 1; 'fly cast: the Wizard prepares Fly in a 3rd-level slot' = 1
        'fly cast: a cancelled cast spends nothing and applies nothing' = 1
        'fly cast: the Wizard''s cast spends one prepared slot and applies Fly for 5 minutes at caster level 5' = 1
        'fly cast: the effect is a flight source and the target stays on the ground until it takes off' = 1
        'fly cast: a Sorcerer learns Fly through level-up' = 1
        'fly cast: the Sorcerer''s self cast spends one 3rd-level use and applies Fly for 6 minutes at caster level 6' = 1
        'fly cast: negative control: the buff added without a cast is not recognized' = 1
        'fly cast: a real Dispel Magic removes the exact Fly instance' = 1
    }
    's13-spell-survey' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'fly survey: requested before the library load' = 1; 'fly survey: registration' = 1; 'fly survey: library scanned' = 1
        'fly survey: one object per Flight GUID' = 1; 'fly survey: graph' = 1; 'fly survey: lists' = 1; 'fly survey: text' = 1
        'fly survey: wizard-list spellbooks' = 1; 'fly survey: genuine Fly' = 1; 'fly survey: Wings sources unchanged' = 1
        'fly survey: Flight''s spell hooks' = 1
    }
    's13-spell-inventory' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'fly inventory: registration not requested' = 1; 'fly inventory: the Wings identity set' = 1; 'fly inventory: the whole library read' = 1; 'fly inventory: the spells that grant flight' = 1
        'fly inventory: spellbooks on the Sorcerer/Wizard list' = 1; 'fly inventory: the debug jumps recorded and excluded' = 1
        'fly inventory: the product''s verdict on an existing Fly' = 1; 'fly inventory: Flight''s spell hooks' = 1
    }
    's03-source-survey' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'source survey: the installed blueprint library was enumerated' = 1; 'source survey: candidate flight and wings facts recorded' = 1
        'source survey: the flyer''s race, classes, features, buffs and activatable abilities recorded' = 1
        'source survey: the product resolved every recognized Wings source' = 1
    }
    's02-open-survey' = [ordered]@{
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
    }
    's02-movement-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'product ground-hazard guard ready' = 1; 'movement setup: kobold enemies spawned' = 1
        'movement setup: native turn-based combat started with the flyer grounded' = 1
        'movement: a takeoff the remaining movement does not cover (less than 0.5 m left) is refused on the ground' = 1
        'movement: takeoff to 0.5 m in combat spends 0.5 m of movement' = 1; 'movement: climbing 1 m spends 1 m of movement' = 1
        'movement: descending 1 m spends 1 m of movement' = 1; 'movement: a climb the remaining movement does not cover is refused while airborne' = 1
        'movement: a climb on another unit''s turn is refused while airborne' = 1
        'movement: an ordinary landing on a fresh own turn spends 0.5 m of movement' = 1
        'hazard: the pinned Grease area holds the grounded ally and excludes the airborne flyer' = 1
        'hazard: after the ordinary landing the flyer is inside the hazard' = 1
    }
    's02-encounter-open' = [ordered]@{
        'open area: an outdoor area loaded by the game''s own transition, with a qualified spot' = 1
        'product carrier write hook ready' = 1; 'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1
        'product attack reach guard ready' = 1; 'encounter setup: kobold melee warrior and ranged fighter spawned' = 1
        'encounter setup: native turn-based combat started with the flyer airborne at 3 m and enemy AI active' = 1
        'encounter: the flyer''s melee attack at 3 m is made and its displayed and mechanical heights agree' = 1
        'encounter: at 3 m the warrior''s own AI attacked the airborne flyer, legally' = 1
        'encounter: at 5 m the warrior''s own AI made no melee attack on the flyer and ended each turn itself' = 1
        'encounter: the flyer climbs to 5 m on its turn' = 1; 'encounter: each enemy completed its own turns after the climb' = 1
        'encounter: each enemy acted after the climb' = 1; 'encounter: an enemy attack was observed after the climb' = 1
        'encounter: landing by the controls command restored the ground' = 1; 'encounter: after landing, a turn-based move order on a forced path arrives on the ground in combat' = 1; 'encounter: after landing, once combat ended, an ordinary move order arrives' = 1
        'encounter: at 5 m, on its own turn, the flyer travelled horizontally with its displayed and mechanical heights at 5 m throughout' = 1
    }
    's01b-controls' = [ordered]@{
        'product carrier write hook ready' = 1
        'product loaded and enabled' = 1; 'fixture is inside the isolated profile' = 1; 'controls setup: only the flyer is selected' = 1
        'controls baseline: flyer is grounded' = 1; 'controls: ascend #1' = 1; 'controls: ascend #2' = 1; 'controls: descend #3' = 1
        'api controls: ascend then descend' = 1; 'readout: the selected flyer' = 1
        'controls: from the 0.5 m takeoff height an explicit altitude brought the flyer to 3.0 m' = 1; 'airborne move:' = 1; 'controls: descent stops at the 0.5 m minimum' = 1
        'controls: land restored the ground' = 1; 'grounded move (after-landing)' = 1
    }
}
$script:InjectedReadFailure = 'failed: harness injected diagnostic read failure'
$script:InjectedCountFailure = 'harness injected ownership-count read failure'

# One verdict for a run. Every scenario needs a game that exited by itself with code 0, no contention, a clean
# restoration, a successful error-free teardown, every recorded check passed and every required check present and
# passed. s01a-elevation needs status "passed", the required non-empty stills, and a window-input status that is not
# "fail". s01a-teardown expects its controlled abort, both injected diagnostic failures (exactly) and the product
# landing still attempted. s01a-deadline expects the host's deadline stop with the product still holding an airborne
# participant at expiry.
# The writer evidence of a controlled flight stage: the product's own placement (ForcePlaceAboveGround called by
# UnitFlightBody.Place) at least once and no other writer of the traced unit in that stage. Returns a problem or $null.
function Test-StageWriters($Result, [string] $Stage, [int] $Minimum = 1) {
    $writers = Get-OptionalValue $Result @('writerTrace', $Stage)
    $names = if ($writers -is [pscustomobject]) { @($writers.PSObject.Properties.Name) } else { @() }
    $product = 'ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place'
    $count = if ($names -contains $product) { [int] $writers.$product } else { 0 }
    if ($count -lt 1) { return "writer evidence missing: $Stage placement by UnitFlightBody.Place" }
    if ($count -lt $Minimum) { return "writer evidence insufficient: $Stage has $count placement(s) by UnitFlightBody.Place for $Minimum accepted change(s)" }
    $others = @($names | Where-Object { $_ -cne $product })
    if ($others.Count -gt 0) { return "writer evidence contradicts the claim: $Stage also written by $($others -join ', ')" }
    return $null
}

# The labelled sweep altitudes of s01a-elevation (0.5, 1, 1.5, 2, 3, 4, 5, 6, 8 m): each is an accepted altitude change.
$script:SweepAltitudeCount = 9

# The product placements the persisted sweep trace must hold: one per accepted change, that is every labelled sweep
# altitude, or the accepted-change count the sweep writer check recorded if that is larger.
function Get-SweepMinimumPlacements($Checks) {
    $minimum = $script:SweepAltitudeCount
    foreach ($check in @($Checks)) {
        if (-not ([string] (Get-OptionalValue $check @('name'))).StartsWith('sweep: the writer trace shows only the product')) { continue }
        $accepted = Get-OptionalValue $check @('data', 'acceptedChanges')
        if ($accepted -is [ValueType] -and [int] $accepted -gt $minimum) { $minimum = [int] $accepted }
    }
    return $minimum
}

# Problems with the harness's in-process isolation record: every required observation present, the Steam upload off and
# the replicator blocked, and (when the launcher's expected destinations are given) Unity's profile exactly the test
# profile, the player log inside the run's evidence and the saves and area cache inside the run profile.
function Get-IsolationProblems($Isolation, $ExpectedPaths) {
    if (-not $Isolation) { return @('in-process isolation record missing or failed') }
    if (Get-OptionalValue $Isolation @('failure')) { return @("in-process isolation failed: $(Get-OptionalValue $Isolation @('failure'))") }
    $problems = @()
    foreach ($field in @('unityPersistentDataPath', 'unityConsoleLogPath', 'savePath', 'areaCache')) {
        if (-not [string] (Get-OptionalValue $Isolation @($field))) { $problems += "isolation observation missing: $field" }
    }
    $upload = Get-OptionalValue $Isolation @('savesStorageUploadEnabled')
    if (-not ($upload -is [bool]) -or $upload) { $problems += 'isolation: the saves-storage upload is not recorded as disabled' }
    $blocked = @(Get-OptionalValue $Isolation @('steamReplicatorBlocked') | Where-Object { $_ })
    foreach ($method in @('Initialize', 'PullUpdates', 'RegisterSave', 'DeleteSave')) { if ($blocked -notcontains $method) { $problems += "isolation: Steam replicator $method not recorded as blocked" } }
    if ($ExpectedPaths) {
        function Format-IsolationPath([string] $Path) { if (-not $Path) { return '' }; return [IO.Path]::GetFullPath($Path.Replace('/', '\')).TrimEnd('\') }
        function Test-IsolationInside([string] $Path, [string] $Root) { $p = Format-IsolationPath $Path; $r = Format-IsolationPath $Root; return $p -and $r -and $p.StartsWith($r + '\', [StringComparison]::OrdinalIgnoreCase) }
        $unity = [string] (Get-OptionalValue $Isolation @('unityPersistentDataPath'))
        if ($unity -and -not [string]::Equals((Format-IsolationPath $unity), (Format-IsolationPath $ExpectedPaths.TestData), [StringComparison]::OrdinalIgnoreCase)) { $problems += "isolation: Unity's profile $unity is not the test profile $($ExpectedPaths.TestData)" }
        $log = [string] (Get-OptionalValue $Isolation @('unityConsoleLogPath'))
        if ($log -and -not (Test-IsolationInside $log $ExpectedPaths.Evidence)) { $problems += "isolation: the player log $log is not inside the run evidence" }
        foreach ($field in @('savePath', 'areaCache')) {
            $value = [string] (Get-OptionalValue $Isolation @($field))
            if ($value -and -not (Test-IsolationInside $value $ExpectedPaths.Profile)) { $problems += "isolation: $field $value is not inside the run profile" }
        }
    }
    return $problems
}

# The elevation scenarios' window-input outcome: 'pass', 'fail', or the documented skip 'not_run' (zero events sent, with
# its reason). Anything else, or no record, is missing or invalid evidence.
function Get-WindowInputProblem($Result) {
    $record = Get-OptionalValue $Result @('windowInput')
    if (-not $record) { return 'window-message input evidence missing' }
    $status = [string] (Get-OptionalValue $record @('status'))
    if ($status -eq 'pass') { return $null }
    if ($status -eq 'fail') { return 'window-message input failed' }
    if ($status -eq 'not_run') { if ([string] (Get-OptionalValue $record @('reason'))) { return $null } else { return 'window-message input not_run without the recorded zero-event reason' } }
    return "window-message input status '$status' is not a recognized outcome"
}

# s01b-controls: the persisted key evidence re-checked against the one per-press rule. A "pass" needs the four presses
# PageUp, PageUp, PageDown, End in order, each with a complete pair (2 events) to the game's window owned by the game
# process, the foreground observed at dispatch, exactly one handling and the expected state measured; a "not_run" needs
# no event dispatched by any step and the API route recorded. Returns the problems (none for a consistent record).
$script:ControlKeySequence = @('PageUp', 'PageUp', 'PageDown', 'End')
function Get-ControlKeyProblems($Result) {
    $record = Get-OptionalValue $Result @('windowInput')
    if (-not $record) { return @() }
    $status = [string] (Get-OptionalValue $record @('status'))
    $steps = @(Get-OptionalValue $record @('steps') | Where-Object { $null -ne $_ })
    $problems = @()
    if ($status -eq 'pass') {
        $keyed = @($steps | Where-Object { [string] (Get-OptionalValue $_ @('route')) -eq 'window-message' })
        $keys = @($keyed | ForEach-Object { [string] (Get-OptionalValue $_ @('key')) })
        if (($keys -join ',') -cne ($script:ControlKeySequence -join ',')) { $problems += "control keys: a pass needs PageUp, PageUp, PageDown, End by window message, recorded $($keys -join ', ')" }
        foreach ($step in $keyed) {
            $key = [string] (Get-OptionalValue $step @('key'))
            if ((Get-OptionalValue $step @('eventsPosted')) -ne 2) { $problems += "control keys: $key was not a complete key-down/key-up pair" }
            if ((Get-OptionalValue $step @('recipientWindowIsGameWindow')) -ne $true) { $problems += "control keys: $key was not posted to the game's window" }
            $recipient = Get-OptionalValue $step @('recipientProcess'); $game = Get-OptionalValue $step @('gameProcess')
            if ($null -eq $recipient -or $null -eq $game -or [string] $recipient -ne [string] $game) { $problems += "control keys: $key was not posted to the game process" }
            if ((Get-OptionalValue $step @('foregroundAtDispatch')) -ne $true) { $problems += "control keys: $key was dispatched without the foreground observed" }
            if ((Get-OptionalValue $step @('keysHandled')) -ne 1) { $problems += "control keys: $key was not handled exactly once" }
            if ((Get-OptionalValue $step @('expectedStateReached')) -ne $true) { $problems += "control keys: $key did not reach its expected state" }
            if ([string] (Get-OptionalValue $step @('status')) -ne 'pass') { $problems += "control keys: $key is recorded as $([string] (Get-OptionalValue $step @('status')))" }
        }
    }
    elseif ($status -eq 'not_run') {
        if (@($steps | Where-Object { [int] (Get-OptionalValue $_ @('eventsPosted')) -gt 0 }).Count -gt 0) { $problems += 'control keys: not_run recorded although a key event was dispatched' }
        if ([string] (Get-OptionalValue $record @('route')) -ne 'api') { $problems += 'control keys: an API-only run is not labelled as the api route' }
        # API coverage is claimed only for commands the API actually ran: with no key dispatched, every step must have run.
        foreach ($step in $steps) {
            if ($null -eq (Get-OptionalValue $step @('api'))) { $problems += "control keys: not_run claims API coverage but $([string] (Get-OptionalValue $step @('key'))) did not run through the API" }
        }
    }
    return $problems
}

# The loaded mod stack, as the harness observed it in the running game (result.modStack), against the launcher's staging
# receipt ($StagedMods: the run summary's third_party_mods, empty for Flight alone): exactly Flight, its harness and the
# staged mods are loaded, and each staged mod is active at the staged version with the staged assembly's bytes. A mod
# that was copied but did not load, loaded disabled, at another version or from another assembly, or any further mod,
# is a problem: a run is credited to a mod stack only when that stack was observed loaded.
function Get-ModStackProblems($Stack, $StagedMods, [string] $Scenario = "") {
    if (-not $Stack) { return @('the loaded mod stack was not recorded') }
    $problems = @()
    $staged = @($StagedMods | Where-Object { $null -ne $_ })
    $expected = @(@('KingmakerFlight', 'KingmakerFlightHarness') + @($staged | ForEach-Object { [string] (Get-OptionalValue $_ @('id')) }))
    if ($Scenario -cin $script:FlightAbsentTrials) { $expected = @($expected | Where-Object { $_ -cne 'KingmakerFlight' }) }
    $loaded = @(Get-OptionalValue $Stack @('loadedMods') | Where-Object { $null -ne $_ } | ForEach-Object { [string] $_ })
    $missing = @($expected | Where-Object { $loaded -cnotcontains $_ })
    $extra = @($loaded | Where-Object { $expected -cnotcontains $_ })
    if ($missing.Count -gt 0 -or $extra.Count -gt 0 -or $loaded.Count -ne $expected.Count) {
        $description = if ($Scenario -cin $script:FlightAbsentTrials) { 'the harness and the staged mods' } else { 'Flight, its harness and the staged mods' }
        $problems += "the loaded mods [$($loaded -join ', ')] are not exactly $description [$($expected -join ', ')]"
    }
    $observed = @(Get-OptionalValue $Stack @('stagedModsMatch') | Where-Object { $null -ne $_ })
    foreach ($mod in $staged) {
        $id = [string] (Get-OptionalValue $mod @('id'))
        $entry = @($observed | Where-Object { [string] (Get-OptionalValue $_ @('id')) -ceq $id })
        if ($entry.Count -ne 1) { $problems += "staged mod $id was not observed in the loaded stack"; continue }
        $active = Get-OptionalValue $entry[0] @('active')
        $version = [string] (Get-OptionalValue $entry[0] @('version'))
        $assembly = [string] (Get-OptionalValue $entry[0] @('assemblySha256'))
        $stagedAssembly = [string] (Get-OptionalValue $mod @('assembly_sha256'))
        if (-not ($active -is [bool]) -or -not $active -or -not $version -or $version -cne [string] (Get-OptionalValue $mod @('version')) -or
            -not $stagedAssembly -or -not [string]::Equals($assembly, $stagedAssembly, [StringComparison]::OrdinalIgnoreCase) -or (Get-OptionalValue $entry[0] @('matchesReceipt')) -ne $true) {
            $problems += "staged mod $id is not loaded and active at the staged version with the staged assembly (active=$active version=$version assembly=$assembly)"
        }
    }
    if ($problems.Count -eq 0 -and (Get-OptionalValue $Stack @('stackMatchesReceipt')) -ne $true) { $problems += "the harness's own comparison of the loaded mods with the staging receipt did not hold" }
    return $problems
}

function Get-RunVerdict([string] $Scenario, $Result, $Exit, $Restoration, [string] $ExpectedDllSha256 = '', $ExpectedPaths = $null, [object[]] $StagedMods = $null) {
    $notShown = @()
    $problems = @()
    # The loaded product must be the built candidate, and the in-process isolation record must be complete.
    if ($Result -and $Scenario -cin $script:FlightAbsentTrials) {
        if ((Get-OptionalValue $Result @('product','absent')) -ne $true -or (Get-OptionalValue $Result @('product','assemblySha256'))) { $problems += 'removal was not proved' }
    }
    elseif ($Result -and $ExpectedDllSha256) {
        $loaded = [string] (Get-OptionalValue $Result @('product', 'assemblySha256'))
        if (-not $loaded -or $loaded -ne $ExpectedDllSha256) { $problems += "loaded product $loaded is not the built candidate $ExpectedDllSha256" }
    }
    if ($Result) {
        $problems += @(Get-IsolationProblems (Get-OptionalValue $Result @('isolation')) $ExpectedPaths)
        # The launcher always gives its staging receipt (empty for Flight alone): the loaded stack must be that one.
        if ($PSBoundParameters.ContainsKey('StagedMods')) { $problems += @(Get-ModStackProblems (Get-OptionalValue $Result @('modStack')) $StagedMods $Scenario) }
    }
    $status = [string] (Get-OptionalValue $Result @('status'))
    $checks = @(Get-OptionalValue $Result @('checks') | Where-Object { $null -ne $_ })
    $inputStatus = [string] (Get-OptionalValue $Result @('windowInput', 'status'))
    if (-not $Result) { $problems += 'no runtime result' }
    else {
        # Pro review R40: a check whose precondition was not reached reports 'not shown: <precondition>'. It is neither a pass
        # nor a fail: it is listed apart, and a run with one does not pass.
        foreach ($check in $checks) {
            $precondition = [string] (Get-OptionalValue $check @('notShown'))
            if ($precondition) { $notShown += "$(Get-OptionalValue $check @('name')) not shown: $precondition"; continue }
            if (-not (Get-OptionalValue $check @('passed'))) { $problems += "check failed: $(Get-OptionalValue $check @('name'))" }
        }
        $required = $script:RequiredChecks[$Scenario]
        if (-not $required) { $problems += "unknown scenario '$Scenario'" }
        else {
            foreach ($prefix in $required.Keys) {
                $found = @($checks | Where-Object { ([string](Get-OptionalValue $_ @('name'))).StartsWith($prefix) -and (Get-OptionalValue $_ @('passed')) -eq $true }).Count
                $unshown = @($checks | Where-Object { ([string](Get-OptionalValue $_ @('name'))).StartsWith($prefix) -and [string](Get-OptionalValue $_ @('notShown')) }).Count
                if ($found -lt $required[$prefix] -and $unshown -eq 0) { $problems += "required check missing: $prefix" }
            }
        }
        if ((Get-OptionalValue $Result @('teardown', 'grounded')) -ne $true) { $problems += 'teardown did not leave the unit grounded and released' }
        if (Get-OptionalValue $Result @('teardown', 'error')) { $problems += "teardown error: $(Get-OptionalValue $Result @('teardown', 'error'))" }
    if ($Scenario -like 's12-*' -or $Scenario -like 's13-air-*' -or (($Scenario -like 's15-*' -or $Scenario -like 's17-save-*' -or $Scenario -like 's20-save-*') -and $Scenario -cin $script:SaveTrials)) { $problems += @(Get-TrialTeardownProblems $Result) }
        if ($Scenario -like 's13-air-*') { $problems += @(Get-TeardownRound4Problems $Result) }
        if ($Scenario -eq 's01a-teardown') {
            if ($inputStatus -eq 'fail') { $problems += 'window-message input failed' }
            if ($status -ne 'error' -or -not ([string](Get-OptionalValue $Result @('failure'))).Contains('harness controlled abort')) { $problems += "expected the controlled abort, got '$status'" }
            if ([string](Get-OptionalValue $Result @('teardown', 'preObservation')) -ne $script:InjectedReadFailure) { $problems += 'the injected diagnostic read failure was not observed' }
            if (@(Get-OptionalValue $Result @('teardown', 'countReadFailures') | Where-Object { [string]$_ -eq $script:InjectedCountFailure }).Count -ne 1) { $problems += 'the injected ownership-count failure was not observed' }
            if ((Get-OptionalValue $Result @('teardown', 'productLanded')) -ne $true) { $problems += 'the product landing was not attempted and completed' }
        }
        elseif ($Scenario -eq 's01a-unload-interrupt') {
            # R1-F1: the abort came immediately after a refused unload; teardown preserved that refusal, recognised the
            # inactive product with a live host as a pending unload, let the pending landing finish, settled the unload
            # with a second callback and verified the final state (inactive, host stopped).
            if ($inputStatus -eq 'fail') { $problems += 'window-message input failed' }
            if ($status -ne 'error' -or -not ([string](Get-OptionalValue $Result @('failure'))).Contains('harness controlled abort immediately after a refused unload')) { $problems += "expected the controlled abort after a refused unload, got '$status'" }
            $teardown = Get-OptionalValue $Result @('teardown')
            if ([string] (Get-OptionalValue $teardown @('unloadFirstCallback')) -ne 'refused') { $problems += 'teardown did not preserve the refused first unload callback' }
            if ([string] (Get-OptionalValue $teardown @('unloadStateAfterAttempt')) -notlike 'refused-pending*') { $problems += 'teardown did not recognise the inactive product with a live host as a pending unload' }
            if ((Get-OptionalValue $teardown @('pendingReleaseCompletedByHost')) -ne $true) { $problems += 'the pending landing did not finish on the product''s host before the unload was settled' }
            if ((Get-OptionalValue $teardown @('secondUnloadReturned')) -ne $true) { $problems += 'teardown did not settle the unload with a second callback' }
            if ((Get-OptionalValue $teardown @('finalProductActive')) -ne $false -or (Get-OptionalValue $teardown @('finalHostRunning')) -ne $false) { $problems += 'the final product state is not inactive with its host stopped' }
            if ((Get-OptionalValue $teardown @('unloadSettled')) -ne $true) { $problems += 'teardown did not record the unload as settled' }
        }
        elseif ($Scenario -eq 's00-make-fixture') {
            # A tool run: it needs its own checks and a grounded teardown, not the elevation evidence.
            if ($status -ne 'passed') { $problems += "scenario status '$status'" }
            if ($inputStatus -eq 'fail') { $problems += 'window-message input failed' }
        }
        elseif ($Scenario -cin $script:SaveTrials -or $Scenario -like 'r01-*' -or $Scenario -like 's02-*' -or $Scenario -like 's03-*' -or $Scenario -like 's04-*' -or $Scenario -like 's05-*' -or $Scenario -like 's06-*' -or $Scenario -like 's07-*' -or $Scenario -like 's08-*' -or $Scenario -like 's13-*' -or $Scenario -like 's14-*' -or $Scenario -like 's15-*' -or $Scenario -like 's16-*' -or $Scenario -like 's17-*' -or $Scenario -like 's18-*' -or $Scenario -like 's19-*' -or $Scenario -like 's20-*' -or $Scenario -like 's21-*' -or $Scenario -like 's22-*' -or $Scenario -like 's23-*' -or $Scenario -like 's24-*' -or $Scenario -like 's25-*' -or $Scenario -like 's26-*' -or $Scenario -like 's27-*' -or $Scenario -like 's28-*' -or $Scenario -like 'final-*' -or $Scenario -in @('s09-destinations-open', 's09-destinations-pilot-open', 's09-pad-probe-open', 's09-pad-flight-open', 's09-pad-floor-open', 's09-pad-pilot-open', 's09-pad-edges-open', 's09-pad-supersede-open', 's09-pad-fee-open', 's09-pad-preview-open', 's09-destinations-preview-open', 's09-destinations-reach-open', 's09-destinations-corner-open', 's09-destinations-loss-open', 's10-floor-turn-open', 's09-destinations-corner-pilot-open', 's09-pad-step-open')) {
            # S02 encounter and S03 source/hover scenarios (and the later sprints'): their own required checks, a grounded teardown and no failed
            # window input; no elevation stills or writer-stage certification (each scenario certifies its own
            # observations by checks).
            if ($status -ne 'passed') { $problems += "scenario status '$status'" }
            if ($inputStatus -eq 'fail') { $problems += 'window-message input failed' }
            if ($Scenario -eq 's03-source-survey') { $problems += @(Get-SourceSurveyProblems $Result) }
            if ($Scenario -ceq 's26-dust-open') {
                # Codex S26 R1-F5: the S15 prerequisites (subjects, heights, origins, selector observations, the grounded hit), then the spread.
                $problems += @(Get-DirectMovementProblems 's15-dust-open' (Get-StageRecord $Result 'dust') | ForEach-Object { "S15 prerequisites: $_" })
                $problems += @(Get-SpreadProblems (Get-StageRecord $Result 'dust'))
            }
            if ($Scenario -ceq 's28-pilot-open') { $problems += @(Get-PilotProblems (Get-StageRecord $Result 'pilot28')) }
            if ($Scenario -ceq 's19-practice-open') { $problems += @(Get-PracticeProblems (Get-StageRecord $Result 'practice19')) }
            if ($Scenario -ceq 's27-observe-open') { $problems += @(Get-ObserveProblems (Get-StageRecord $Result 'observe27') (Get-OptionalValue $Result @('flightSource'))) }
            if ($Scenario -ceq 's25-overland-open') {
                $provider = @((Get-OptionalValue $Result @('modStack','requestedMods'))) -ccontains 'CallOfTheWild'
                $problems += @(Get-OverlandProblems (Get-StageRecord $Result 'overland25') $provider)
            }
            if ($Scenario -clike 's15-mass-*' -or $Scenario -ceq 's24-mass-ordinary-open') {
                $provider = @((Get-OptionalValue $Result @('modStack','requestedMods'))) -ccontains 'CallOfTheWild'
            if ($Scenario -cin $script:SaveTrials) {
                try { Assert-SharedSave $Scenario (Get-RawProperty $Result 'trial') $provider (Get-StageRecord $Result 'mass-cast') }
                catch { $problems += "Shared save: $($_.Exception.Message)" }
            }
            if ($Scenario -cnotin $script:SaveTrials -or $Scenario -ceq 's15-mass-pair-write') {
                $problems += @(Get-SharedCastProblems $Scenario (Get-StageRecord $Result 'mass-cast') $provider)
            }
            }
        elseif ($Scenario -ceq 's18-walk-owner-open') {
            $problems += @(Get-WalkOwnerProblems (Get-StageRecord $Result 'walk-owner'))
        }
        elseif ($Scenario -ceq 's18-formation-open') {
            try { Assert-FormationTake (Get-StageRecord $Result 'formation') }
            catch { $problems += "Formation take: $($_.Exception.Message)" }
        }
        elseif ($Scenario -ceq 's17-walker-stop-open') {
            $problems += @(Get-WalkerStopProblems (Get-StageRecord $Result 'walker stop'))
        }
        elseif ($Scenario -clike 's20-save-*') {
            $problems += @(Get-S20SaveProblems $Scenario (Get-RawProperty $Result 'trial'))
        }
        elseif ($Scenario -clike 's17-save-*') {
            $problems += @(Get-S17SaveProblems $Scenario (Get-RawProperty $Result 'trial'))
        }
        elseif ($Scenario -clike 's15-hover-*') {
            $problems += @(Get-DirectMovementProblems $Scenario (Get-RawProperty $Result 'trial'))
        }
            elseif ($Scenario -like 's15-*') {
                $stage = if ($Scenario -ceq 's15-pad-open') { 'direct-pad' } elseif ($Scenario -ceq 's15-dust-open') { 'dust' } elseif ($Scenario -ceq 's15-pose-open') { 'direct-pose' } elseif ($Scenario -ceq 's15-formation-open') { 'formation' } elseif ($Scenario -clike 's15-turn-*') { 'direct-turn' } else { 'direct' }
                $problems += @(Get-DirectMovementProblems $Scenario (Get-StageRecord $Result $stage))
            }
            if ($Scenario -like 's13-*' -or $Scenario -like 's14-*') { $problems += @(Get-SpellProblems $Scenario $Result) }
        # The frozen S13 upgrade inputs predate the settings field. Their
        # exact archive, commit, receipt and binaries are pinned separately.
        $oldWriter = $Scenario -ceq 's13-learn-write' -and $ExpectedDllSha256 -ceq '8899a00430e857e3729402a9a216b125589e7f2d7e2468e5db91313a6543edfc'
        if (($ExpectedPaths -or (Test-SpellField $Result 'playerOption')) -and -not $oldWriter) {
            $problems += @(Get-PlayerOptionProblems $Scenario $Result)
        }
        }
        elseif ($Scenario -eq 's01a-deadline') {
            if ($inputStatus -eq 'fail') { $problems += 'window-message input failed' }
            if ($status -ne 'error' -or -not ([string](Get-OptionalValue $Result @('failure'))).Contains('scenario reached its deadline')) { $problems += "expected the deadline stop, got '$status'" }
            $records = Get-OptionalValue $Result @('atInterruption', 'productRecords')
            $carrier = Get-OptionalValue $Result @('atInterruption', 'carrier')
            if (-not ($records -is [ValueType] -and [double]$records -gt 0 -and $carrier -is [ValueType] -and [double]$carrier -gt 0)) { $problems += 'no airborne participant recorded at the deadline' }
        }
        else {
            if ($status -ne 'passed') { $problems += "scenario status '$status'" }
            $inputProblem = Get-WindowInputProblem $Result
            if ($inputProblem) { $problems += $inputProblem }
            if ($Scenario -eq 's01b-controls') { $problems += @(Get-ControlKeyProblems $Result) }
            # The writer evidence for the claim that the product's own placement raised and landed the unit.
            # s01a-elevation also certifies its sweep and the return to 3 m from the persisted trace (only the product's
            # placement), and its idle hold (no writer of the unit at all), whatever its check list says.
            # The sweep needs at least one product placement per accepted altitude change: every labelled sweep altitude
            # (the required sweep check accepts nothing less), or more if the harness recorded more accepted changes.
            $stages = if ($Scenario -eq 's01a-elevation') { @('takeoff', 'sweep', 'pre-landing', 'landing') } else { @('takeoff', 'landing') }
            foreach ($stage in $stages) {
                $minimum = if ($stage -eq 'sweep') { Get-SweepMinimumPlacements $checks } else { 1 }
                $problem = Test-StageWriters $Result $stage $minimum
                if ($problem) { $problems += $problem }
            }
            if ($Scenario -eq 's01a-elevation') {
                $hold = Get-OptionalValue $Result @('writerTrace', 'hold')
                $holdWriters = @(if ($hold -is [pscustomobject]) { $hold.PSObject.Properties | Where-Object { [int] $_.Value -gt 0 } | ForEach-Object { $_.Name } })
                if ($holdWriters.Count -gt 0) { $problems += "writer evidence contradicts the claim: hold ($($holdWriters -join ', '))" }
            }
            $stills = @(Get-OptionalValue $Result @('stills') | Where-Object { $null -ne $_ })
            $requiredStills = if ($Scenario -eq 's01b-controls') { $script:RequiredControlsStills } else { $script:RequiredElevationStills }
            foreach ($name in $requiredStills) {
                if (@($stills | Where-Object { (Get-OptionalValue $_ @('name')) -eq $name -and [long](Get-OptionalValue $_ @('bytes')) -gt 0 }).Count -ne 1) { $problems += "required still missing or empty: $name" }
            }
        }
    }
    if (Get-OptionalValue $Exit @('contention')) { $problems += "contention: $(Get-OptionalValue $Exit @('contention'))" }
    if (Get-OptionalValue $Exit @('terminated')) { $problems += 'the launcher had to terminate the game' }
    if ((Get-OptionalValue $Exit @('exit_code')) -ne 0) { $problems += "game exit code $(Get-OptionalValue $Exit @('exit_code'))" }
    if (-not (Get-OptionalValue $Restoration @('clean'))) { $problems += 'restoration was not clean' }
    return [ordered]@{
        passed = ($problems.Count -eq 0 -and $notShown.Count -eq 0)
        outcome = $(if ($problems.Count -gt 0) { 'fail' } elseif ($notShown.Count -gt 0) { 'not shown' } else { 'pass' })
        problems = @($problems)
        not_shown = @($notShown)
        status = $status
        window_input = $(if ($inputStatus) { $inputStatus } else { 'missing' })
    }
}

# A problem found after Get-RunVerdict (the save transfer, the release): the final verdict fails, and its outcome says so
# (Codex round 14, R13-F7: a late failure left outcome=pass beside passed=false). Returns the verdict.
function Add-VerdictProblem($Verdict, [string] $Problem) {
    $Verdict.problems = @(@($Verdict.problems) + $Problem)
    $Verdict.passed = $false
    if ($Verdict -is [System.Collections.IDictionary]) { $Verdict['outcome'] = 'fail' }
    elseif ($Verdict.PSObject.Properties['outcome']) { $Verdict.outcome = 'fail' }
    else { $Verdict | Add-Member -NotePropertyName outcome -NotePropertyValue 'fail' }
    return $Verdict
}

# A run passes only if it also released what it owned: its Flight lock and its reservation (a passing run never leaves a
# journal, so its reservation must be 'released'). Returns the verdict with any release problem added.
function Add-ReleaseToVerdict($Verdict, $Release) {
    $lock = [bool] (Get-OptionalValue $Release @('flight_lock_released'))
    $reservation = [string] (Get-OptionalValue $Release @('reservation'))
    if (-not $lock -or $reservation -ne 'released') {
        $Verdict = Add-VerdictProblem $Verdict "release not confirmed: flight lock released=$lock, reservation=$reservation"
    }
    return $Verdict
}

# The review-evidence record the native gate prints for one run; tolerant of absent fields (an early failure).
function Write-GateRecord([string] $Scenario, $Summary, $Result) {
    function Show([string] $Title, $Value) {
        Write-Host "===== $Title"
        Write-Host ($Value | ConvertTo-Json -Depth 12 -Compress)
    }
    Write-Host "########## scenario $Scenario"
    Show 'run summary' $Summary
    if ($Result) {
        Show 'checks' @(@(Get-OptionalValue $Result @('checks') | Where-Object { $null -ne $_ }) | ForEach-Object { [ordered]@{ passed = (Get-OptionalValue $_ @('passed')); name = (Get-OptionalValue $_ @('name')) } })
        foreach ($name in @('problems', 'environment', 'isolation', 'product', 'modStack', 'windowInput', 'atInterruption', 'teardown', 'stills', 'writerTrace', 'failure')) {
            $value = Get-OptionalValue $Result @($name)
            if ($null -ne $value) { Show $name $value }
        }
        foreach ($stage in @(Get-OptionalValue $Result @('stages') | Where-Object { $null -ne $_ })) { Show "stage $(Get-OptionalValue $stage @('label'))" $stage }
    }
    else { Write-Host '===== no runtime result' }
}
