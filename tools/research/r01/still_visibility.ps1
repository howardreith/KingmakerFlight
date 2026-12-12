# KF-RESEARCH-01: the visible fraction of each game-camera still in a points run, measured exactly as the harness does
# from the r01 correction on (32 x 18 samples over the central 60% of the frame, clear of the HUD; a sample is visible
# when its brightest channel exceeds 0.03). Used to quantify the first run's black stills, which the harness did not check.
# Usage: powershell -NoProfile -File still_visibility.ps1 <points-run-dir> [-Threshold 0.25]
param([Parameter(Mandatory = $true)][string] $RunDirectory, [double] $Threshold = 0.25)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$rows = foreach ($file in Get-ChildItem -LiteralPath $RunDirectory -Filter 'r01-*-game.png' | Sort-Object Name) {
    $image = [System.Drawing.Bitmap]::FromFile($file.FullName)
    try {
        $seen = 0; $total = 0
        for ($gy = 0; $gy -lt 18; $gy++) {
            for ($gx = 0; $gx -lt 32; $gx++) {
                $x = [int]($image.Width * (0.2 + 0.6 * ($gx + 0.5) / 32))
                $y = [int]($image.Height * (0.2 + 0.6 * ($gy + 0.5) / 18))
                $c = $image.GetPixel($x, $y)
                $total++
                if ([Math]::Max($c.R, [Math]::Max($c.G, $c.B)) / 255.0 -gt 0.03) { $seen++ }
            }
        }
        [pscustomobject]@{ Still = $file.Name; VisibleFraction = [Math]::Round($seen / $total, 3); Dark = ($seen / $total) -lt $Threshold }
    }
    finally { $image.Dispose() }
}
$rows | Format-Table -AutoSize | Out-String -Width 200
$dark = @($rows | Where-Object Dark)
"{0} of {1} game-camera stills below {2} visible" -f $dark.Count, @($rows).Count, $Threshold
