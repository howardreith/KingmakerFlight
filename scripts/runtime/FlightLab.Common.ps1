Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Native-test lab helpers. The lab root is two levels above the repository checkout (lab\repo\X or lab\worktrees\X).
# Runs use ONLY the disposable game copy under <lab>\game-copy and a run-owned profile; the owner's live installation,
# profile, Steam remote-storage mirror and registry settings are inventoried before and after every run and must not
# change. Pattern adapted from the owner's KingmakerSkipCinematic runtime scripts (MIT).
. (Join-Path $PSScriptRoot '..\Common.ps1')

# Locks held by sibling Kingmaker labs (the agent-review Kingmaker projects' shared list plus Waking Rune's transaction
# file). A run never starts while one exists.
$script:ForeignRuntimeLocks = @(
    'C:\Dev\KingmakerGunslingerLab\compatibility-state\compatibility.lock',
    'C:\Dev\KingmakerBuffPlannerLab\runtime-state\deployment.lock',
    'C:\Dev\KingmakerBuffPlannerLab\runtime-fixture-state\fixture.lock',
    'C:\Dev\KingmakerMemoryLeakResearchLab\runtime-state\kmld-runtime.lock',
    'C:\Dev\KingmakerMountedCombatLab\runtime-state\active-transaction.lock',
    'C:\Dev\KingmakerSkipCinematicLab\runtime-state\runtime.lock',
    'C:\Dev\KingmakerWakingRuneLab\runtime-state\transaction.json')

# The disposable copy's Unity company name: replaces 'Owlcat Games' (same length) in its globalgamemanagers, which moves
# Application.persistentDataPath, PlayerPrefs and the player log to a separate test identity.
$script:TestCompanyName = 'KMFlightTest'
$script:OwnerCompanyName = 'Owlcat Games'

function Get-LabPaths {
    $labRoot = [IO.Path]::GetFullPath((Join-Path (Get-RepositoryRoot) '..\..'))
    $ownerData = Join-Path $env:USERPROFILE 'AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker'
    $testData = Join-Path $env:USERPROFILE ('AppData\LocalLow\' + $script:TestCompanyName + '\Pathfinder Kingmaker')
    $steam = $null
    try { $steam = [IO.Path]::GetFullPath((Get-ItemProperty -LiteralPath 'HKCU:\Software\Valve\Steam').SteamPath) } catch { }
    return [pscustomobject]@{
        Root = $labRoot
        GameCopy = Join-Path $labRoot 'game-copy\PathfinderKingmaker'
        State = Join-Path $labRoot 'runtime-state'
        Lock = Join-Path $labRoot 'runtime-state\flight-runtime.lock'
        Journal = Join-Path $labRoot 'runtime-state\active-run.json'
        Evidence = Join-Path $labRoot 'evidence\native'
        Profiles = Join-Path $labRoot 'runtime-profiles'
        Fixtures = Join-Path $labRoot 'fixtures'
        OwnerInstall = $(if ($steam) { Join-Path (Join-Path (Join-Path $steam 'steamapps') 'common') 'Pathfinder Kingmaker' } else { $null })
        OwnerData = $ownerData
        TestData = $testData
        OwnerRegistry = 'HKCU\Software\Owlcat Games\Pathfinder Kingmaker'
        TestRegistry = 'HKCU\Software\' + $script:TestCompanyName + '\Pathfinder Kingmaker'
        SteamRoot = $steam
    }
}

# Refuses anything but the lab's copy, so a mistyped path can never touch a real installation.
function Assert-GameCopy($lab) {
    if (-not $lab.OwnerInstall) { throw 'The owner installation could not be located through Steam; refusing to run.' }
    $copy = [IO.Path]::GetFullPath($lab.GameCopy).TrimEnd('\')
    $owner = [IO.Path]::GetFullPath($lab.OwnerInstall).TrimEnd('\')
    if ($copy -ieq $owner -or $copy.StartsWith($owner + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Refusing to use the owner's installation as the game copy: $copy" }
    if (-not $copy.StartsWith(([IO.Path]::GetFullPath($lab.Root).TrimEnd('\') + '\game-copy\'), [StringComparison]::OrdinalIgnoreCase)) { throw "The game copy must live under the lab's game-copy folder: $copy" }
    Assert-FileExists (Join-Path $copy 'Kingmaker.exe') 'Game copy Kingmaker.exe'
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

function Get-SteamRemoteDirectories($lab) {
    if (-not $lab.SteamRoot) { return @() }
    $userdata = Join-Path $lab.SteamRoot 'userdata'
    if (-not (Test-Path -LiteralPath $userdata)) { return @() }
    return @(Get-ChildItem -LiteralPath $userdata -Directory | ForEach-Object { Join-Path $_.FullName '640820\remote' } | Where-Object { Test-Path -LiteralPath $_ })
}

# name|length|lastWriteTicks for every file below a directory (hashes only for small files; saves are large and their
# timestamps and lengths change on any write).
function Get-TreeManifest([string] $Directory) {
    if (-not (Test-Path -LiteralPath $Directory)) { return @('<absent>') }
    $root = [IO.Path]::GetFullPath($Directory).TrimEnd('\') + '\'
    return @(Get-ChildItem -LiteralPath $Directory -File -Recurse -Force | Sort-Object FullName | ForEach-Object {
        $relative = $_.FullName.Substring($root.Length)
        $hash = if ($_.Length -le 1MB) { (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash } else { '-' }
        '{0}|{1}|{2}|{3}' -f $relative, $_.Length, $_.LastWriteTimeUtc.Ticks, $hash
    })
}

function Get-RegistryExport([string] $Key) {
    $file = [IO.Path]::GetTempFileName()
    try {
        & reg.exe export $Key $file /y 2>$null | Out-Null
        if ($LASTEXITCODE -ne 0) { return @('<absent>') }
        # Plain strings: Get-Content lines carry provider note properties that ConvertTo-Json would walk.
        return [string[]] @([IO.File]::ReadAllLines($file, [Text.Encoding]::Unicode))
    }
    finally { Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue }
}

# Everything of the owner's that a Kingmaker process could plausibly write.
function Get-OwnerStateInventory($lab) {
    $inventory = [ordered]@{
        owner_profile = Get-TreeManifest $lab.OwnerData
        owner_registry = Get-RegistryExport $lab.OwnerRegistry
        owner_install_mods = Get-TreeManifest (Join-Path $lab.OwnerInstall 'Mods')
        owner_install_loader = Get-TreeManifest (Join-Path $lab.OwnerInstall 'Kingmaker_Data\Managed\UnityModManager')
        owner_install_root = @(Get-ChildItem -LiteralPath $lab.OwnerInstall -File -Force | Sort-Object Name | ForEach-Object { '{0}|{1}|{2}' -f $_.Name, $_.Length, $_.LastWriteTimeUtc.Ticks })
    }
    $i = 0
    foreach ($remote in (Get-SteamRemoteDirectories $lab)) { $inventory["steam_remote_$i"] = Get-TreeManifest $remote; $i++ }
    return $inventory
}

function Compare-Inventory($before, $after) {
    $changes = @()
    foreach ($key in @($before.Keys) + @($after.Keys | Where-Object { -not $before.Contains($_) })) {
        $a = @(if ($before.Contains($key)) { $before[$key] } else { @() })
        $b = @(if ($after.Contains($key)) { $after[$key] } else { @() })
        $changes += @($a | Where-Object { $b -notcontains $_ } | ForEach-Object { "${key}: removed/changed $(($_ -split '\|')[0])" })
        $changes += @($b | Where-Object { $a -notcontains $_ } | ForEach-Object { "${key}: added/changed $(($_ -split '\|')[0])" })
    }
    return ,$changes
}

function Get-InventoryDigest($inventory) {
    $text = ($inventory.Keys | ForEach-Object { $_ + "`n" + (@($inventory[$_]) -join "`n") }) -join "`n--`n"
    $hasher = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($hasher.ComputeHash([Text.Encoding]::UTF8.GetBytes($text)))).Replace('-', '').ToLowerInvariant() }
    finally { $hasher.Dispose() }
}

function Get-KingmakerProcesses { return @(Get-Process -Name Kingmaker -ErrorAction SilentlyContinue) }

function Assert-RuntimePreflight($lab) {
    foreach ($lock in $script:ForeignRuntimeLocks) {
        if (Test-Path -LiteralPath $lock) { throw "Another lab holds a runtime lock: $lock" }
    }
    if (Test-Path -LiteralPath $lab.Lock) { throw "A Flight run is in progress or was interrupted (recover first): $($lab.Lock)" }
    if (Test-Path -LiteralPath $lab.Journal) { throw "An interrupted Flight run journal exists (recover first): $($lab.Journal)" }
    $running = @(Get-KingmakerProcesses)
    if ($running.Count -gt 0) { throw "A Kingmaker process is already running (pid $(@($running | ForEach-Object Id) -join ', ')); runs never share the game." }
}

function Enter-RuntimeLock($lab, [string] $runId) {
    [IO.Directory]::CreateDirectory($lab.State) | Out-Null
    $stream = [IO.File]::Open($lab.Lock, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try {
        $bytes = [Text.Encoding]::UTF8.GetBytes((@{ runId = $runId; pid = $PID; createdUtc = (Get-Date).ToUniversalTime().ToString('o') } | ConvertTo-Json -Compress))
        $stream.Write($bytes, 0, $bytes.Length)
    }
    finally { $stream.Dispose() }
}

function Exit-RuntimeLock($lab) {
    if (Test-Path -LiteralPath $lab.Lock) { Remove-Item -LiteralPath $lab.Lock -Force }
}

# The copy's own staged mods folder: only what a run installs, emptied afterwards.
function Clear-CopyMods($lab) {
    $mods = Join-Path $lab.GameCopy 'Mods'
    Assert-GameCopy $lab
    if (Test-Path -LiteralPath $mods) { Get-ChildItem -LiteralPath $mods -Force | Remove-Item -Recurse -Force }
    else { New-Item -ItemType Directory -Path $mods | Out-Null }
}
