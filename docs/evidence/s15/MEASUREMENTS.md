# Offline movement measurements

**No native game input or animation.** Both measurements below use the product code.
The synthetic inputs, level support and budgets are controlled. The test runner's
copy of the product matched the Release DLL byte for byte by SHA-256.

## Same displacement against two builds

The [comparison script](../../../scripts/Compare-FlightControls.ps1) reads the published
0.1.4 product from its two-entry ZIP and the current product from a clean Release build.
It checks both hashes before calling either assembly's Core methods. The product
hashes used here are `5C67C70482462C8BC139964A7F1D2D5C147C7BF8CF89012CA8BA751D5156F44E`
and `234B7B614C9E53B20E97B4BA0CB54D641E511DD80511B85F0D3699AEA5180E75`.

Start at 0.50 m. Apply one upward cursor displacement, scaled in proportion to the
height of the screen. The cursor starts one third of the way up the screen and
does not hit the edge. The table gives target heights in metres in 720 / 1080 /
2160 pixel order. The inputs include fractional pixels to exercise continuous
math. Actual hardware precision, DPI scaling and feel still need a player.

| Displacement at 1080 px | 0.1.4 | Sprint 15 |
|---|---|---|
| 5 px | 0.50 / 0.50 / 0.50 | 0.50 / 0.50 / 0.50 |
| 57.2 px | 1.50 / 2.50 / 3.50 | 1.37 / 1.37 / 1.37 |
| 134 px | 2.50 / 4.50 / 7.50 | 2.65 / 2.65 / 2.65 |
| 227 px | 4.50 / 6.50 / 9.00 | 4.20 / 4.20 / 4.20 |

These are calls to `AimGesture.Advance` and `TargetHeight`. They measure the
earlier Ctrl motion path. The former experimental Ctrl-wheel scheme was a
different input and is outside this comparison.

## Quoted metres

| Movement | Wings 0.1.4 → Sprint 15 | Fly 0.1.4 → Sprint 15 |
|---|---|---|
| Pilot off, up from 1.25 to 3.50 | 2.25 → 4.50 | 4.50 → 4.50 |
| Pilot off, 4 across and 2 up | 6 → 8 | 8 → 8 |
| Pilot off, down from 4 to ground | 4 → 4 | 2 → 2 |
| Pilot on, 2 up in place | 4 → 4, DC 20 | 4 → 4, DC 20 |
| Pilot on, 4 across and 2 up | 6 → 6, no climb check | 6 → 6, no climb check |

The comparison calls `FlightRates.Ordinary` and `ManeuverCost.Of` with no
bends. The steeper maneuver triggers the check independently of the price.
No roll or game cooldown was issued.

## Vertical travel

The [120 samples](MOTION.tsv) exercise `FlightControls`, `VerticalMotion` and
`FlightController` against an offline body with a floor at 10 m. Each order starts
on an independent synthetic turn with 18 m remaining and a 3 m/s speed for both
sources. This isolates the price difference. The actual source and load will set
the speed in the game. The file shows every quarter second and the first frame
at contact or arrival. Height is the mechanical carrier and placement is elevation
minus the floor. Neither is a measurement of rendered feet. Single-precision
arithmetic can differ in the last displayed digits.

| Action | First terminal frame at 24 / 60 / 144 fps | Debit in metres, Wings / Fly |
|---|---|---|
| Launch to 0.50 m | 11 / 27 / 65 | 0.50 / 0.50 |
| Climb from 1.25 to 3.50 m | 36 / 90 / 216 | 4.50 / 4.50 |
| Land from 4 m | 54 / 134 / 320 | 4 / 2 |

At 60 fps the climb reached 2.375 m at 0.75 s, with 2.25 m spent. It reached
3.50 m at 1.50 s, with 4.50 m spent. At 2.00 s of descent the carrier remained
0.112 m off the floor. Touchdown followed at 2.233 s. A blocked surface, another
writer, interaction with the real turn controller, slope and loss of a source
still require native checks.

## Replay

Run from the checked-out branch. Set `$BaselineZip` to the published
[0.1.4 archive](https://github.com/howardreith/KingmakerFlight/releases/tag/v0.1.4).

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test.ps1
if ($LASTEXITCODE -ne 0) { throw 'Offline gate failed' }
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Compare-FlightControls.ps1 -BaselineZip $BaselineZip
if ($LASTEXITCODE -ne 0) { throw 'Comparison failed' }
$rows = & ./artifacts/tests/Release/KingmakerFlight.Tests.exe --sample-vertical
if ($LASTEXITCODE -ne 0) { throw 'Trace failed' }
Compare-Object (Get-Content docs/evidence/s15/MOTION.tsv) $rows -SyncWindow 0
```
