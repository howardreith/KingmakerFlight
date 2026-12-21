[CmdletBinding()]
param([Parameter(Mandatory=$true)][string] $BaselineZip)

# Read the two products in memory. Only call game-independent public Core methods.
# Use a clean Release build and the published 0.1.4 archive. No staging or game load.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path $PSScriptRoot -Parent
$build = Get-Content -LiteralPath (Join-Path $root 'artifacts/qualification/build.json') -Raw | ConvertFrom-Json
$head = git -C $root rev-parse HEAD
if ($LASTEXITCODE -or $build.status -ne 'passed' -or $build.dirty -or $build.commit -ne $head -or $build.configuration -ne 'Release') {
    throw 'A clean current Release build is required.'
}

function Read-Product([byte[]] $Bytes, [string] $Expected) {
    $stream = [IO.MemoryStream]::new($Bytes, $false)
    try { $sha = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
    finally { $stream.Dispose() }
    if ($sha -ne $Expected) { throw "Unexpected product hash $sha" }
    return [Reflection.Assembly]::Load($Bytes)
}

$archive = [IO.Compression.ZipFile]::OpenRead((Get-Item -LiteralPath $BaselineZip).FullName)
try {
    $buffer = [IO.MemoryStream]::new()
    $entry = $archive.GetEntry('KingmakerFlight/KingmakerFlight.dll')
    if ($archive.Entries.Count -ne 2 -or !$entry -or $entry.Length -gt 1MB) { throw 'Unexpected archive.' }
    $inputStream = $entry.Open()
    try {
        $inputStream.CopyTo($buffer)
        $before = Read-Product $buffer.ToArray() '5c67c70482462c8bc139964a7f1d2d5c147c7bf8cf89012ca8ba751d5156f44e'
    } finally { $inputStream.Dispose(); $buffer.Dispose() }
} finally { $archive.Dispose() }
$after = Read-Product ([IO.File]::ReadAllBytes((Join-Path $root 'artifacts/bin/Release/KingmakerFlight/KingmakerFlight.dll'))) $build.dll_sha256
if ($before.ManifestModule.ModuleVersionId -eq $after.ManifestModule.ModuleVersionId) { throw 'Same product.' }

function Measure-Controls([Reflection.Assembly] $Product) {
    $gesture = $Product.GetType('KingmakerFlight.Core.AimGesture', $true)
    $limits = $Product.GetType('KingmakerFlight.Core.FlightDefaults', $true).GetField('Limits').GetValue($null)
    $advance = $gesture.GetMethod('Advance')
    $height = $gesture.GetMethod('TargetHeight')
    $result = [ordered]@{}
    # Same normalized displacement on each display, from the same 0.50 m start.
    foreach ($screen in 720,1080,2160) {
        foreach ($delta in 5,57.2,134,227) {
            $pixels = [single]($delta * $screen / 1080)
            $offset = $advance.Invoke($null, @([single]0, $pixels, [single]($screen/3 + $pixels), [single]$screen, [single]0.016, [single]0.5, $limits))
            $result["aim $screen px / $delta"] = $height.Invoke($null, @([single]0.5,$offset,$limits))
        }
    }
    $rates = $Product.GetType('KingmakerFlight.Core.FlightRates', $true)
    $maneuver = $Product.GetType('KingmakerFlight.Core.ManeuverCost', $true)
    $plan = $Product.GetType('KingmakerFlight.Core.BendPlan', $true)
    $pilot = $maneuver.GetMethod('Of',[type[]]@([single],[single],[single],$plan,[single]))
    foreach ($source in 'Wings','FlySpell') {
        $instance = $rates.GetField($source).GetValue($null)
        $cost = $rates.GetMethod('Ordinary')
        $result["$source rise"] = $cost.Invoke($instance, @([single]0,[single]1.25,[single]3.5))
        $result["$source 4 across 2 up"] = $cost.Invoke($instance, @([single]4,[single]1.5,[single]3.5))
        $result["$source 4 down"] = $cost.Invoke($instance, @([single]0,[single]4,[single]0))
        $share = $rates.GetProperty('DescentShare').GetValue($instance)
        foreach ($h in 0,4) {
            $order = $pilot.Invoke($null, @([single]$h,[single]1.5,[single]3.5,$null,$share))
            $result["$source pilot $h across 2 up"] = $maneuver.GetProperty('TotalMetres').GetValue($order)
            $result["$source pilot $h across 2 up DC"] = $maneuver.GetProperty('CheckDc').GetValue($order)
        }
    }
    return $result
}

$a = Measure-Controls $before
$b = Measure-Controls $after
"0.1.4 to $head ($($build.dll_sha256))"
foreach ($key in $a.Keys) {
    [pscustomobject]@{ Input=$key; Baseline=$a[$key]; Candidate=$b[$key] }
}
