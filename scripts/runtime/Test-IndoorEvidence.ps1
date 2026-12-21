# Offline replay of the measured heights. This script reads only the
# sanitized evidence. It does not start the game or change a gate result.
param([Parameter(Mandatory)][string] $evidencePath)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$raw = Get-Content -Raw -LiteralPath $evidencePath -Encoding UTF8

function Measure-IndoorRecord($record) {
    $expected = @{ TR2 = 9; VT6 = 5; SL1 = 9; 'SL1-local' = 9 }
    # Replay this receipt, not hypothetical future trials. Counts and start
    # frames come from the independent native trace, not the JSON summaries.
    if ($record.run -cne '20261216T060244Z-r01-airborne-floor') { throw 'Wrong receipt' }
    $start = @{ TR2 = 640; VT6 = 971; SL1 = 1329; 'SL1-local' = 1605 }
    $travel = @{ TR2 = 0; VT6 = 33; SL1 = 173; 'SL1-local' = 30 }
    $seen = @{}
    $within = @{}
    foreach ($point in $record.points) {
        $id = $point.id
        if (!$expected.ContainsKey($id) -or $seen.ContainsKey($id)) { throw 'Unknown or duplicate point' }
        $seen[$id] = $true
        # SL1 missed its endpoint in this receipt. It has a trace, but
        # its native observation verdict must remain incomplete.
        if ($point.observed -isnot [bool] -or $point.observed -ne ($id -ne 'SL1') -or
            $point.released -isnot [bool] -or !$point.released -or
            $point.within -isnot [bool] -or $point.within -ne ($id -eq 'TR2')) {
            throw "Missing observation, release or wrong individual verdict at $id"
        }
        if ($point.requested -ne $expected[$id]) { throw 'Unexpected command' }
        $phases = @('takeoff') + (@('hold') * 60)
        if ($travel[$id]) { $phases += (@('travel') * $travel[$id]) + (@('arrival') * 20) }
        if ($id -ne 'SL1') { $phases += 'induced' }
        if ($point.rows.Count -ne $phases.Count) { throw "Incomplete phase coverage at $id" }
        $index = 0
        $supports = 0
        $maxError = 0.0
        $hold = 0
        $last = -1
        # Only induced placement shares the last natural frame.
        foreach ($row in $point.rows) {
            if ($row.Count -ne 14 -or $null -in $row[0..9]) { throw 'Incomplete sample' }
            if ($row[1] -cne $phases[$index] -or
                ($index -eq 0 -and $row[0] -ne $start[$id])) { throw "Wrong phase or start at $id/$index" }
            $index++
            foreach ($column in @(10, 12)) {
                if (($null -eq $row[$column]) -ne ($null -eq $row[$column + 1]) -or
                    ($null -ne $row[$column] -and [string]::IsNullOrWhiteSpace($row[$column]))) {
                    throw 'Incomplete cast'
                }
            }
            $errorMetres = [double]$row[5] - [double]$row[4] - $point.requested
            if ([Math]::Abs($errorMetres - $row[9]) -gt 0.00001 -or
                [Math]::Abs($row[5] - $row[6]) -gt 0.00001 -or
                [Math]::Abs($point.requested - $row[7]) -gt 0.002 -or
                [Math]::Abs($point.requested - $row[8]) -gt 0.002) { throw 'Inconsistent heights' }
            # An explicit placement follows the last sampled frame.
            # It has a separate finding and cannot change the hold result.
            if ($row[1] -eq 'induced') {
                if ($row[0] -ne $last -or !$row[10] -or
                    ($id -eq 'TR2' -and ($row[10] -cne 'luster_04' -or $errorMetres -lt 7.65)) -or
                    ($id -eq 'VT6' -and $row[10] -cne 'Black_Plane')) { throw 'Induced placement mismatch' }
                continue
            }
            # The initial travel frame is stationary. The following 32 actual
            # steps each have a low-floor reference and two movement hits.
            # Empty casts on holds and arrival cannot stand in for these.
            if ($id -eq 'VT6' -and $row[1] -eq 'travel' -and $row[0] -gt 1032) {
                if ($row[10] -cne 'Black_Plane' -or $row[12] -cne 'Black_Plane' -or
                    $row[11] - $row[4] -lt 5.8 -or $row[13] -lt 0 -or $row[13] -gt 0.25001 -or
                    [Math]::Abs($row[5] - $row[7] - $row[11] - 0.25 + $row[13]) -gt 0.00001) {
                    throw "Missing or inconsistent VT6 movement support at $($row[0])"
                }
                $supports++
            }
            if ($last -ge 0 -and $row[0] -ne ($last + 1)) { throw 'Missing frame' }
            $last = $row[0]
            if ($row[1] -eq 'hold') { $hold++ }
            $maxError = [Math]::Max($maxError, [Math]::Abs($errorMetres))
        }
        # Independent route surveyed for this receipt. A correct Y trace
        # repeated at the takeoff X/Z cannot prove an actual movement.
        if ($id -eq 'VT6') {
            $a = $point.rows[0]
            $b = $point.rows[-2]
            $dx = $b[2] - $a[2]
            $dz = $b[3] - $a[3]
            $move = [Math]::Sqrt($dx*$dx + $dz*$dz)
            if ([Math]::Abs($a[2]+5.5) -gt 0.001 -or [Math]::Abs($a[3]+61.9) -gt 0.001 -or
                [Math]::Abs($move - 2) -gt 0.05) { throw 'VT6 travel mismatch' }
            foreach ($sample in $point.rows) {
                if ($sample[1] -cne 'arrival') { continue }
                $dx = $sample[2] + 5.5
                $dz = $sample[3] + 59.9
                if ([Math]::Sqrt($dx*$dx + $dz*$dz) -gt 0.05) { throw 'Missed VT6 target' }
            }
        }
        if ($id -eq 'VT6' -and $supports -ne 32) { throw 'VT6 movement was not observed' }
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
foreach ($change in @('missing', 'duplicate', 'height', 'gap', 'false-pass', 'hold-only', 'no-support', 'unobserved', 'phase', 'wrong-plane', 'induced', 'frozen', 'wrong-direction')) {
    $copy = ConvertFrom-Json $raw
    switch ($change) {
        'missing'    { $copy.points = $copy.points[0..2] }
        'duplicate'  { $copy.points[1].id = $copy.points[0].id }
        'height'     { $copy.points[1].rows[4][5] += 1.0 }
        'gap'        { $copy.points[0].rows[8][0] += 2 }
        'false-pass' { $copy.points[2].within = $true }
        'hold-only'  {
            $vt = $copy.points[1]
            $vt.rows = $vt.rows[0..60]
            $vt.maxError = [Math]::Abs($vt.rows[60][9])
            $vt.within = $true
        }
        'no-support' { foreach ($row in $copy.points[1].rows) { 10..13 | ForEach-Object { $row[$_] = $null } } }
        'unobserved' { $copy.points[0].observed = $false }
        'phase'      { $copy.points[1].rows[68][1] = 'arrival' }
        'wrong-plane'{ $copy.points[1].rows[68][10] = 'Floor' }
        'frozen' { foreach ($r in $copy.points[1].rows) { $r[2] = -5.5; $r[3] = -61.9 } }
        'wrong-direction' { foreach ($r in $copy.points[1].rows) { $r[3] = -123.8 - $r[3] } }
        'induced'    { $copy.points[0].rows[-1][1] = 'hold' }
    }
    $rejected = $false
    try { $null = Measure-IndoorRecord $copy } catch { $rejected = $true }
    if (!$rejected) { throw "Accepted bad evidence ($change)" }
    Write-Output "Rejected $change"
}
