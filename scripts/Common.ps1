Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Shared build/validation helpers. Adapted from the owner's KingmakerSkipCinematic scripts (MIT).
$script:RepositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$script:ProductId = 'KingmakerFlight'

function Get-RepositoryRoot { return $script:RepositoryRoot }

# Exact ordinal string equality (PowerShell's -ceq uses culture rules).
function Test-OrdinalEqual([string] $A, [string] $B) { return [string]::Equals($A, $B, [StringComparison]::Ordinal) }

function Assert-FileExists([string] $Path, [string] $Label) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "$Label was not found: $Path" }
}

function Get-Sha256([string] $Path) {
    Assert-FileExists $Path 'Hash input'
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Write-JsonFile([string] $Path, [object] $Value) {
    $parent = Split-Path -Parent $Path
    if ($parent) { [IO.Directory]::CreateDirectory($parent) | Out-Null }
    $Value | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $Path -Encoding UTF8
}

# The game install the build references: GamePath.props when present, otherwise the lab's disposable copy two levels
# above the repository (the same rule as Directory.Build.props).
function Get-KingmakerConfiguration([string] $PropsPath = (Join-Path $script:RepositoryRoot 'GamePath.props')) {
    $install = $null
    $props = $PropsPath
    if (Test-Path -LiteralPath $props) {
        # The override is data, never imported into MSBuild: exactly one PropertyGroup holding exactly one
        # KingmakerInstallDir element (no other property, import, item, target or condition), so it cannot change the
        # compiler baseline or the derived managed directory.
        [xml] $xml = Get-Content -LiteralPath $props -Raw
        $elements = @($xml.DocumentElement.ChildNodes | Where-Object { $_.NodeType -eq 'Element' })
        $children = if ($elements.Count -eq 1 -and $elements[0].LocalName -eq 'PropertyGroup') { @($elements[0].ChildNodes | Where-Object { $_.NodeType -eq 'Element' }) } else { @() }
        $conditioned = @(@($elements) + @($children) | Where-Object { $_.Attributes -and $_.Attributes['Condition'] }).Count -gt 0
        if ($xml.DocumentElement.LocalName -ne 'Project' -or $elements.Count -ne 1 -or $children.Count -ne 1 -or $children[0].LocalName -ne 'KingmakerInstallDir' -or $conditioned) {
            throw 'GamePath.props may set only KingmakerInstallDir (one PropertyGroup, one property, no conditions); the managed directory and compiler settings are fixed by the build.'
        }
        $install = [Environment]::ExpandEnvironmentVariables([string] $children[0].InnerText)
    }
    if (-not $install) { $install = Join-Path $script:RepositoryRoot '..\..\game-copy\PathfinderKingmaker' }
    $install = [IO.Path]::GetFullPath($install)
    $managed = Join-Path $install 'Kingmaker_Data\Managed'
    Assert-FileExists (Join-Path $managed 'Assembly-CSharp.dll') 'Kingmaker Assembly-CSharp.dll (see GamePath.props.example)'
    return [pscustomobject]@{ InstallDir = $install; ManagedDir = $managed }
}

# --- pinned loader references (scripts\reference-pins.json) ---------------------------------------------------------
$script:ReferencePinsPath = Join-Path $script:RepositoryRoot 'scripts\reference-pins.json'

function Get-PinnedReferenceDefinitions([string] $Path = $script:ReferencePinsPath) {
    Assert-FileExists $Path 'Reference pin manifest'
    return @((Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json).references)
}

function Get-PinnedDeclaredIdentity($Pin) {
    $v = [version][string]$Pin.Version
    return '{0}, Version={1}.{2}.{3}.{4}, Culture=neutral, PublicKeyToken=null' -f $Pin.Name, $v.Major, $v.Minor, [Math]::Max($v.Build, 0), [Math]::Max($v.Revision, 0)
}

# One read of a pinned file: its SHA-256 must be the pin's and the CLR identity in the same bytes the declared one.
function Assert-PinnedReferenceBytes([string] $Path, $Pin) {
    $bytes = [IO.File]::ReadAllBytes($Path)
    $hasher = [Security.Cryptography.SHA256]::Create()
    try { $hash = ([BitConverter]::ToString($hasher.ComputeHash($bytes))).Replace('-', '').ToLowerInvariant() } finally { $hasher.Dispose() }
    if (-not (Test-OrdinalEqual $hash ([string]$Pin.Sha256))) { throw "The pinned file $Path does not match its pin." }
    $identity = [Reflection.Assembly]::ReflectionOnlyLoad($bytes).GetName().FullName
    $declared = Get-PinnedDeclaredIdentity $Pin
    if (-not (Test-OrdinalEqual $identity $declared)) { throw "The pinned file $($Pin.File) is $identity, not the declared $declared." }
    return $hash
}

function Get-PinnedReferenceDirectory { return (Join-Path $script:RepositoryRoot 'artifacts\references') }

# Ensures every pinned loader reference is present and byte-exact. An existing mismatching file is refused, never replaced.
function Initialize-PinnedReferences {
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $directory = Get-PinnedReferenceDirectory
    [IO.Directory]::CreateDirectory($directory) | Out-Null
    foreach ($reference in (Get-PinnedReferenceDefinitions)) {
        $target = Join-Path $directory $reference.File
        if (Test-Path -LiteralPath $target) {
            if ((Get-Sha256 $target) -ne $reference.Sha256) { throw "Cached pinned reference $target does not match its pin; remove it explicitly before retrying." }
            continue
        }
        $download = Join-Path $directory ($reference.Name + '.download')
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -Uri $reference.Url -OutFile $download -UseBasicParsing
        try {
            if ($reference.ArchiveEntry) {
                if ((Get-Sha256 $download) -ne $reference.ArchiveSha256) { throw "Archive hash mismatch for $($reference.Url)" }
                $archive = [IO.Compression.ZipFile]::OpenRead($download)
                try { [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry($reference.ArchiveEntry), $target, $true) }
                finally { $archive.Dispose() }
            }
            else { Copy-Item -LiteralPath $download -Destination $target -Force }
        }
        finally { Remove-Item -LiteralPath $download -Force -ErrorAction SilentlyContinue }
        if ((Get-Sha256 $target) -ne $reference.Sha256) {
            Remove-Item -LiteralPath $target -Force
            throw "Pinned reference $($reference.File) does not match its expected SHA-256."
        }
    }
    return $directory
}

# --- qualified game reference (references\game-identity.json) -------------------------------------------------------
function Get-GameIdentityDefinition {
    $path = Join-Path $script:RepositoryRoot 'references\game-identity.json'
    Assert-FileExists $path 'Game identity manifest'
    return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
}

# The local game assemblies the product compiles against must be the qualified build's bytes.
function Assert-GameReferences($Game) {
    $definition = Get-GameIdentityDefinition
    foreach ($assembly in @($definition.assemblies)) {
        $path = Join-Path $Game.ManagedDir $assembly.file
        $hash = Get-Sha256 $path
        if (-not (Test-OrdinalEqual $hash ([string]$assembly.sha256))) {
            throw "$($assembly.file) at $path has SHA-256 $hash; the qualified game reference ($($definition.game)) is $($assembly.sha256)."
        }
    }
}

function Get-AssemblyIdentity([string] $Path, [string] $Role) {
    return [ordered]@{
        role = $Role
        file = [IO.Path]::GetFileName($Path)
        assembly_version = [Reflection.AssemblyName]::GetAssemblyName($Path).Version.ToString()
        sha256 = Get-Sha256 $Path
    }
}

function Get-BuildReferenceIdentities($Game) {
    $identities = @()
    $pinnedDirectory = Get-PinnedReferenceDirectory
    foreach ($reference in (Get-PinnedReferenceDefinitions)) {
        $identity = Get-AssemblyIdentity (Join-Path $pinnedDirectory $reference.File) 'pinned loader reference'
        $identity.source = $reference.Url
        $identities += $identity
    }
    foreach ($assembly in @((Get-GameIdentityDefinition).assemblies)) {
        $identities += Get-AssemblyIdentity (Join-Path $Game.ManagedDir $assembly.file) 'local game reference'
    }
    return $identities
}

# Builds with the validated game install and the fixed compiler baseline as global properties, which no project or
# imported file can override: C# 7.3, deterministic output, warnings as errors.
function Invoke-MSBuildChecked([string] $Project, [string] $Configuration) {
    $game = Get-KingmakerConfiguration
    $arguments = @($Project, '/nologo', '/m', '/t:Rebuild', "/p:Configuration=$Configuration", '/p:Platform=AnyCPU',
        "/p:KingmakerInstallDir=$($game.InstallDir)", '/p:LangVersion=7.3', '/p:Deterministic=true', '/p:TreatWarningsAsErrors=true')
    $output = & dotnet msbuild @arguments 2>&1
    $exitCode = $LASTEXITCODE
    $output | ForEach-Object { Write-Host $_ }
    $warnings = @($output | Where-Object { $_ -match ': warning [A-Z]+\d+:' }).Count
    $errors = @($output | Where-Object { $_ -match ': error [A-Z]+\d+:' }).Count
    if ($exitCode -ne 0 -or $warnings -ne 0 -or $errors -ne 0) {
        throw "Build of $Project failed or emitted diagnostics (exit=$exitCode warnings=$warnings errors=$errors)."
    }
}

function Get-ProductInfo { return Get-Content -LiteralPath (Join-Path $script:RepositoryRoot 'Info.json') -Raw | ConvertFrom-Json }

function Get-GitMetadata {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $commit = (& git -C $script:RepositoryRoot rev-parse --verify --quiet HEAD 2>$null)
        $status = (& git -C $script:RepositoryRoot status --porcelain 2>$null) -join "`n"
    }
    finally { $ErrorActionPreference = $previous }
    if (-not $commit) { $commit = 'UNBORN' }
    return [pscustomobject]@{ Commit = ([string] $commit).Trim(); Dirty = [bool] $status }
}

# Manifest/loader consistency: Info.json names this product and the pinned loader version.
function Assert-ProductManifest {
    $info = Get-ProductInfo
    if ($info.Id -ne $script:ProductId -or $info.AssemblyName -ne "$($script:ProductId).dll" -or $info.EntryMethod -ne "$($script:ProductId).Main.Load") {
        throw 'Info.json product identity is inconsistent.'
    }
    $loader = @(Get-PinnedReferenceDefinitions | Where-Object { $_.Name -eq 'UnityModManager' })
    if ($loader.Count -ne 1 -or -not (Test-OrdinalEqual ([string]$info.ManagerVersion) ([string]$loader[0].Version))) {
        throw "Info.json ManagerVersion $($info.ManagerVersion) disagrees with the pinned UnityModManager reference."
    }
    if (-not (Test-OrdinalEqual ([string]$info.GameVersion) ([string](Get-GameIdentityDefinition).game_version))) {
        throw "Info.json GameVersion $($info.GameVersion) disagrees with references\game-identity.json."
    }
}

# Rejects binaries, saves, logs and personal or installed-game absolute paths anywhere in the tracked source tree.
function Assert-RepositoryHygiene {
    $root = $script:RepositoryRoot
    $files = Get-ChildItem -LiteralPath $root -File -Recurse -Force | Where-Object {
        $_.FullName -notmatch '[\\/](\.git|artifacts|bin|obj)([\\/]|$)' -and $_.Name -notin @('GamePath.props', '.git')
    }
    foreach ($file in $files) {
        if ($file.Extension -in @('.dll', '.exe', '.zks', '.zip', '.sav', '.save', '.log', '.pdb', '.assets')) {
            throw "Forbidden repository file: $($file.FullName)"
        }
        if ($file.Length -lt 2MB -and $file.Extension -in @('.cs', '.ps1', '.md', '.json', '.props', '.csproj', '.targets', '.txt')) {
            $text = Get-Content -LiteralPath $file.FullName -Raw
            if ($text -and $text -match '(?i)C:\\Users\\') { throw "Personal absolute path found in $($file.FullName)" }
            if ($text -and $file.Name -ne 'GamePath.props.example' -and $text -match '(?i)steamapps\\common\\Pathfinder Kingmaker') {
                throw "Installed-game absolute path found in $($file.FullName)"
            }
        }
    }
}
