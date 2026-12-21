# Offline model. Use a fresh process per build to avoid assembly unification.
# No Unity calls. The review path is an explicit model of the native call site.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $Directory,
    [Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{64}$')][string] $ProductHash,
    [Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{64}$')][string] $RunnerHash,
    [Parameter(Mandatory)][ValidateSet('WalkOnly','ExactOrder')][string] $Offer
)
$ErrorActionPreference = 'Stop'
[Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::InvariantCulture
function Read-CheckedAssembly($Name, $Hash) {
    $path = (Resolve-Path -LiteralPath (Join-Path $Directory $Name)).Path
    if ((Get-FileHash -LiteralPath $path).Hash -ne $Hash) { throw "Unexpected $Name" }
    [Reflection.Assembly]::LoadFrom($path)
}
$product = Read-CheckedAssembly 'KingmakerFlight.dll' $ProductHash
$tests = Read-CheckedAssembly 'KingmakerFlight.Tests.exe' $RunnerHash
$fixture = $tests.GetType('KingmakerFlight.Tests.VerticalMotionTests+Flight', $true)
$quote = $product.GetType('KingmakerFlight.Core.AimPlan', $true).GetMethods() |
    Where-Object { $_.Name -eq 'Quote' -and $_.GetParameters().Count -eq 8 }

function Get-Offer([float]$Height, [float]$Target, [float]$Route) {
    $quote.Invoke($null, @($Height, $Target, $Route, $null, [KingmakerFlight.Core.CombatMode]::TurnBased, $true, [float]18, $null))
}

"offer`tfps`tfrom_m`troute_m`tshown_m`tanswer1_m`tread_m`tanswer2_m`tpartial_m`treview_debit_m`tdecision"
foreach ($rate in 24,60,144) {
    foreach ($from in 2,4) {
        foreach ($length in 0,3) {
            $f = $fixture.GetConstructors()[0].Invoke(@([float]$from, [float]18, $false, $true))
            $f.Fly([float](6-$from))
            $motion = $f.Order
            $review = [KingmakerFlight.Core.RouteWindow]::new(0)
            $motion.Tick($motion.Duration/2, $false)
            $shown = Get-Offer $motion.Height $from $length
            $motion.Tick((1.0/$rate), $false)
            $next = Get-Offer $motion.Height $from $length
            $first = [KingmakerFlight.Core.AimApproval]::Of($shown).RedirectRefusal($next, $motion.Height, $false, $true, $false)
            if (!$first -or !$next.Allowed) { throw 'Expected an affordable higher price requiring approval' }
            $partial = $motion.SpentMetres
            # Neither the route nor continuing ownership is observed here.
            # Model the reviewed walk-only filter or a matching vertical order.
            if ($Offer -eq 'ExactOrder') { $review.Offer($motion, .1) }
            $motion.Tick(.2, $review.Reviewing($motion, .3))
            $read = Get-Offer $motion.Height $from $length
            $review.Recheck($motion, .3)
            $motion.Tick((1.0/$rate), $review.Reviewing($motion, (.3+1.0/$rate)))
            $last = Get-Offer $motion.Height $from $length
            $second = [KingmakerFlight.Core.AimApproval]::Of($read).RedirectRefusal($last, $motion.Height, $false, $true, $false)
            $decision = if ($second) { 'refused' } else { 'accepted' }
            $values = $shown.CostMetres, $next.CostMetres, $read.CostMetres, $last.CostMetres, $partial, ($motion.SpentMetres-$partial)
            $numbers = @($values | ForEach-Object { $_.ToString('F6') })
            (@($Offer,$rate,$from,$length) + $numbers + $decision) -join "`t"
        }
    }
}
