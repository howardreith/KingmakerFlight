[CmdletBinding()]
param(
    # Create the copy with robocopy when it is absent (read-only from the owner's install; about 38 GB).
    [switch] $CreateIfMissing
)

# Prepares and verifies the disposable game copy. Idempotent. Never writes to the owner's installation.
#  1. Optionally copies the owner's install (excluding Mods and DigitalRewards) into <lab>\game-copy\PathfinderKingmaker.
#  2. Gives the copy its own Unity company identity (globalgamemanagers 'Owlcat Games' -> 'KMFlightTest', same length), so
#     persistentDataPath, PlayerPrefs (registry) and the player log never resolve to the owner's.
#  3. Writes steam_appid.txt so the copy runs directly and Steam does not relaunch the owner's installed game.
#  4. Quiets the copy's loader (no update check, no manager window on start) and empties its Mods folder.
. (Join-Path $PSScriptRoot 'FlightLab.Common.ps1')
$lab = Get-LabPaths
# Copy preparation is a runtime transaction like a scenario: same exclusive lock, same checks, before any change.
$held = Enter-RuntimeTransaction $lab 'initialize-copy'
try {

if (-not (Test-Path -LiteralPath (Join-Path $lab.GameCopy 'Kingmaker.exe'))) {
    if (-not $CreateIfMissing) { throw "No game copy at $($lab.GameCopy); rerun with -CreateIfMissing." }
    Assert-CopyDestination $lab  # before the first byte is written
    New-Item -ItemType Directory -Force -Path $lab.GameCopy | Out-Null
    Assert-CopyDestination $lab
    & robocopy.exe $lab.OwnerInstall $lab.GameCopy /E /COPY:DAT /DCOPY:T /R:1 /W:1 /XD (Join-Path $lab.OwnerInstall 'Mods') (Join-Path $lab.OwnerInstall 'DigitalRewards') /NFL /NDL /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed (exit $LASTEXITCODE)." }
}
Assert-GameCopy $lab

# 2. Company identity.
$ggm = Join-Path $lab.GameCopy 'Kingmaker_Data\globalgamemanagers'
$bytes = [IO.File]::ReadAllBytes($ggm)
function Find-LengthPrefixed([byte[]] $Data, [string] $Text) {
    # Latin-1 maps every byte to one char, so string offsets are byte offsets.
    $haystack = [Text.Encoding]::GetEncoding(28591).GetString($Data)
    $hits = @()
    $i = $haystack.IndexOf($Text, [StringComparison]::Ordinal)
    while ($i -ge 0) {
        if ($i -ge 4 -and [BitConverter]::ToInt32($Data, $i - 4) -eq $Text.Length) { $hits += $i }
        $i = $haystack.IndexOf($Text, $i + 1, [StringComparison]::Ordinal)
    }
    return ,$hits
}
$owner = Find-LengthPrefixed $bytes $script:OwnerCompanyName
$test = Find-LengthPrefixed $bytes $script:TestCompanyName
if ($owner.Count -eq 1 -and $test.Count -eq 0) {
    $replacement = [Text.Encoding]::ASCII.GetBytes($script:TestCompanyName)
    [Array]::Copy($replacement, 0, $bytes, $owner[0], $replacement.Length)
    [IO.File]::WriteAllBytes($ggm, $bytes)
    Write-Host "Company identity patched at 0x$('{0:x}' -f $owner[0]): '$($script:OwnerCompanyName)' -> '$($script:TestCompanyName)'"
}
elseif (-not ($owner.Count -eq 0 -and $test.Count -eq 1)) {
    throw "globalgamemanagers has $($owner.Count) owner and $($test.Count) test company strings; expected exactly one of either."
}

# 2b. app.info (company and product, one per line) is a second identity source: Unity derives the player log path from it.
$appInfo = Join-Path $lab.GameCopy 'Kingmaker_Data\app.info'
$lines = [IO.File]::ReadAllText($appInfo).Split("`n")
if ($lines[0] -ne $script:TestCompanyName) {
    if ($lines[0] -ne $script:OwnerCompanyName) { throw "app.info names an unexpected company '$($lines[0])'." }
    $lines[0] = $script:TestCompanyName
    [IO.File]::WriteAllText($appInfo, ($lines -join "`n"), (New-Object Text.UTF8Encoding $false))
    Write-Host "app.info company: '$($script:OwnerCompanyName)' -> '$($script:TestCompanyName)'"
}

# 3. Direct launch identity.
Set-Content -LiteralPath (Join-Path $lab.GameCopy 'steam_appid.txt') -Value '640820' -NoNewline -Encoding ASCII

# 4. Loader parameters and an empty Mods folder.
$params = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Params.xml'
if (Test-Path -LiteralPath $params) {
    [xml] $xml = Get-Content -LiteralPath $params -Raw
    $xml.Param.CheckUpdates = '0'
    $xml.Param.ShowOnStart = '0'
    $mods = $xml.Param.SelectSingleNode('ModParams')
    if ($mods) { $mods.RemoveAll() }
    $xml.Save($params)
    # The prepared loader settings are the baseline every run's restoration returns the copy to.
    Assert-WritableDestination $lab.State $lab.ParamsBaseline 'Loader-settings baseline'
    Copy-Item -LiteralPath $params -Destination $lab.ParamsBaseline -Force
}
$ummLog = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed\UnityModManager\Log.txt'
if (Test-Path -LiteralPath $ummLog) { Clear-Content -LiteralPath $ummLog }
Clear-CopyMods $lab

$managed = Join-Path $lab.GameCopy 'Kingmaker_Data\Managed'
$identity = [ordered]@{
    game_copy = $lab.GameCopy
    company_name = $script:TestCompanyName
    globalgamemanagers_sha256 = Get-Sha256 $ggm
    app_info_sha256 = Get-Sha256 $appInfo
    kingmaker_exe_sha256 = Get-Sha256 (Join-Path $lab.GameCopy 'Kingmaker.exe')
    assembly_csharp_sha256 = Get-Sha256 (Join-Path $managed 'Assembly-CSharp.dll')
    unity_mod_manager = Get-AssemblyIdentity (Join-Path $managed 'UnityModManager\UnityModManager.dll') 'installed loader runtime (copy)'
    harmony12 = Get-AssemblyIdentity (Join-Path $managed 'UnityModManager\0Harmony12.dll') 'installed Harmony12 runtime (copy)'
    doorstop = Test-Path -LiteralPath (Join-Path $lab.GameCopy 'winhttp.dll')
    steam_appid = [string] [IO.File]::ReadAllText((Join-Path $lab.GameCopy 'steam_appid.txt'))
    verified_utc = (Get-Date).ToUniversalTime().ToString('o')
}
Write-JsonFile (Join-Path $lab.State 'game-copy-identity.json') $identity
$identity | ConvertTo-Json -Depth 4
}
finally { Exit-RuntimeLock $lab $held }
