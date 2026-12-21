[CmdletBinding()]
param([Parameter(Mandatory=$true)][string] $Product, [Parameter(Mandatory=$true)][string] $Sha256)
# Run each product in a fresh PowerShell process. Supply a trusted build and
# its independently verified hash. These are Core replays without Kingmaker.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$bytes = [IO.File]::ReadAllBytes((Get-Item -LiteralPath $Product).FullName)
$stream = [IO.MemoryStream]::new($bytes, $false)
try { $actual = (Get-FileHash -InputStream $stream).Hash.ToLowerInvariant() }
finally { $stream.Dispose() }
if ($actual -ne $Sha256) { throw 'Product hash mismatch' }
$assembly = [Reflection.Assembly]::Load($bytes)
$quote = [KingmakerFlight.Core.AimPlan].GetMethods() | Where-Object { $_.Name -eq 'Quote' -and $_.GetParameters().Count -eq 8 }
function Get-LevelOffer([single]$Metres) {
    $quote.Invoke($null, @([single]1,[single]1,$Metres,$null,[KingmakerFlight.Core.CombatMode]::TurnBased,$true,[single]18,$null))
}
function Write-Reading($Metric,$Value) {
    "$Metric`t$Value"
}
function Format-Reading([double]$Value) {
    $Value.ToString('0.000000',[Globalization.CultureInfo]::InvariantCulture)
}
Write-Reading 'product' $actual
$hasReview = $null -ne [KingmakerFlight.Core.RouteWindow].GetMethod('Offer')
$hasTrace = $null -ne $assembly.GetType('KingmakerFlight.Core.WalkTrace')
foreach ($fps in 24,60,144) {
    $walk = [object]::new()
    $window = [KingmakerFlight.Core.RouteWindow]::new(0)
    $price = 4.0
    $now = 0.0
    # First click. One 3 m/s tick before the answer. If refused, simulate
    # 200 ms to read it, then one advancing frame per later route answer.
    foreach ($click in 1..4) {
        $approval = [KingmakerFlight.Core.AimApproval]::Of((Get-LevelOffer $price))
        if ($hasReview) { $window.Recheck($walk,$now) }
        $now += 1.0/$fps
        if (!$hasReview -or !$window.Reviewing($walk,$now)) { $price += 3.0/$fps }
        $next = Get-LevelOffer $price
        if (!$next.Allowed) { throw 'Unexpected unaffordable offer' }
        $refusal = $approval.RedirectRefusal($next,[single]1,$false,$true,$true)
        Write-Reading "R1 $fps click $click answer m" (Format-Reading $next.CostMetres)
        if (!$refusal) { break }
        if ($hasReview) { $window.Offer($walk,$now) }
        $now += .2
        # The most recently rendered price, including motion before this click.
        if (!$hasReview -or !$window.Reviewing($walk,$now)) { $price += .6 }
    }
    Write-Reading "R1 $fps accepted within four" (!$refusal)
    Write-Reading "R1 $fps held after two seconds" ($hasReview -and $window.Reviewing($walk,$now+2))

    $window = [KingmakerFlight.Core.RouteWindow]::new(0)
    $pad = [KingmakerFlight.Core.PadDestinationInput]::new()
    [void]$pad.Sample(0,$false,$false,$false,$false,$false,$false)
    $x = $last = 20.0
    if ($hasTrace) { $trace = [KingmakerFlight.Core.WalkTrace]::new($x,-12) }
    $requested = -1
    for ($frame=1; $frame -le $fps/4; $frame++) {
        $time = $frame/[double]$fps
        if ($hasTrace) { $trace.Begin($x,-12,$true) }
        $x += 3.0/$fps
        if ($hasTrace) { $trace.End($x,-12,(3.0/$fps+.01)) }
        if ($x-$last -gt .1 -and $requested -lt 0) {
            # On the reviewed adapter exploration had no continuing owner.
            $window.StartMoved($time,($hasTrace -and $trace.At($x,-12)))
            $last=$x
        }
        if ($window.PreviewDue($time,$true,$true)) {
            $requested = $frame
            [void]$window.Begin()
        }
    }
    # Model a valid answer one frame after the request.
    [void]$pad.Sample(0,$true,$false,$false,$true,($requested -gt 0 -and $requested -lt $frame-1),$false)
    Write-Reading "R2 $fps requested frame (-1 absent)" $requested
    Write-Reading "R2 $fps stick can confirm by 250 ms" $pad.Confirm
    $mouse = [KingmakerFlight.Core.RouteWindow]::new(0)
    Write-Reading "R2 $fps exploration mouse requested" $mouse.PreviewDue(.25,$true,$false)
}

$mark = [KingmakerFlight.Core.DestinationPlan]::new([single]1.37,[long]1,'A',$null)
if ($mark.GetType().GetMethod('MarkWithStick')) { $mark.MarkWithStick() }
$mark.Nudge(1.37,1,[KingmakerFlight.Core.FlightDefaults]::Limits)
Write-Reading 'R3 plan follows actor after stick then D-pad' $mark.OverFlyer
Write-Reading 'R3 edited altitude m' (Format-Reading $mark.Height)
if ($assembly.GetType('KingmakerFlight.Core.WingsLaunch')) {
    $list = [object]::new()
    $launch = [KingmakerFlight.Core.WingsLaunch]::new($list)
    Write-Reading 'R4 prediction consumes launch' $launch.Claim([object]::new())
    Write-Reading 'R4 Stop consumes launch' $launch.Claim($list)
    Write-Reading 'R4 late recognition consumes launch again' $launch.Claim($list)
}
