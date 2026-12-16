# Offline replay of the measured heights. This script reads only the
# sanitized evidence. It does not start the game or change a gate result.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$evidencePath = Join-Path $PSScriptRoot '../../docs/evidence/r01/placement.json'
$raw = Get-Content -Raw -LiteralPath $evidencePath -Encoding UTF8

function Measure-IndoorRecord($record) {
    $expected = @{ TR2 = 9; VT6 = 5; SL1 = 9; 'SL1-local' = 9 }
    $seen = @{}
    $within = @{}
    foreach ($point in $record.points) {
        $id = $point.id
        if (!$expected.ContainsKey($id) -or $seen.ContainsKey($id)) { throw 'Unknown or duplicate point' }
        $seen[$id] = $true
        if ($point.requested -ne $expected[$id]) { throw 'Unexpected command' }
        $maxError = 0.0
        $hold = 0
        $last = -1
        $indices = @{}
        foreach ($row in $point.rows) {
            if ($row.Count -ne 14 -or $null -in $row[0..9]) { throw 'Incomplete sample' }
            $index = "$($row[0])/$($row[1])"
            if ($indices.ContainsKey($index)) { throw 'Duplicate sample' }
            $indices[$index] = $true
            $errorMetres = [double]$row[5] - [double]$row[4] - $point.requested
            if ([Math]::Abs($errorMetres - $row[9]) -gt 0.00001 -or
                [Math]::Abs($row[5] - $row[6]) -gt 0.00001 -or
                [Math]::Abs($point.requested - $row[7]) -gt 0.002 -or
                [Math]::Abs($point.requested - $row[8]) -gt 0.002) { throw 'Inconsistent heights' }
            # An explicit placement follows the last sampled frame.
            # It has a separate finding and cannot change the hold result.
            if ($row[1] -eq 'induced') { continue }
            if ($last -ge 0 -and $row[0] -ne ($last + 1)) { throw 'Missing frame' }
            $last = $row[0]
            if ($row[1] -eq 'hold') { $hold++ }
            $maxError = [Math]::Max($maxError, [Math]::Abs($errorMetres))
        }
        if ($hold -ne 60 -or [Math]::Abs($maxError - $point.maxError) -gt 0.00001 -or
            ($maxError -le 0.05) -ne $point.within) { throw 'Summary mismatch' }
        $within[$id] = $point.observed -and $point.released -and ($maxError -le 0.05)
    }
    if ($seen.Count -ne $expected.Count) { throw 'Missing point' }
    [pscustomobject]@{
        NamedControlQualified = $within.SL1
        AllNamedPassed = $within.TR2 -and $within.VT6 -and $within.SL1
        AdjacentQualified = $within['SL1-local']
    }
}

$measurement = Measure-IndoorRecord (ConvertFrom-Json $raw)
if ($measurement.NamedControlQualified -or $measurement.AllNamedPassed -or $measurement.AdjacentQualified) {
    throw 'Unexpected clearance on the retained negative controls'
}
$measurement
foreach ($change in @('missing', 'duplicate', 'height', 'gap', 'false-pass')) {
    $copy = ConvertFrom-Json $raw
    switch ($change) {
        'missing'    { $copy.points = $copy.points[0..2] }
        'duplicate'  { $copy.points[1].id = $copy.points[0].id }
        'height'     { $copy.points[1].rows[4][5] += 1.0 }
        'gap'        { $copy.points[0].rows[8][0] += 2 }
        'false-pass' { $copy.points[2].within = $true }
    }
    $rejected = $false
    try { $null = Measure-IndoorRecord $copy } catch { $rejected = $true }
    if (!$rejected) { throw "Accepted bad evidence ($change)" }
    Write-Output "Rejected $change"
}
