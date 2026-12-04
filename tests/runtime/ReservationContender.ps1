[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string] $LabFile,
    [Parameter(Mandatory = $true)][string] $Name,
    [Parameter(Mandatory = $true)][string] $Signals,
    # Announce <Name>.ready, then wait at the shared start barrier (<Signals>\start) before admission.
    [switch] $Barrier
)

# A disposable contender for tests/runtime/Test-RuntimeLab.ps1: a separate process that runs Flight's actual admission
# (Enter-RuntimeTransaction) against a stand-in lab, then passes through its prepare, run and restore mutation sections.
# Each section writes its marker on entry and is left only when the test signals it, so a test can hold the winner in
# any section while a loser tries to enter. A refusal is written as <Name>.refused with its message.
. (Join-Path $PSScriptRoot '..\..\scripts\runtime\FlightLab.Common.ps1')
$lab = Get-Content -LiteralPath $LabFile -Raw | ConvertFrom-Json

function Write-Signal([string] $What, [string] $Text = '') {
    Set-Content -LiteralPath (Join-Path $Signals "$Name.$What") -Value $Text
}

if ($Barrier) {
    Write-Signal 'ready'
    $until = (Get-Date).AddSeconds(60)
    while (-not (Test-Path -LiteralPath (Join-Path $Signals 'start'))) {
        if ((Get-Date) -gt $until) { Write-Signal 'refused' 'no start signal'; exit 4 }
        Start-Sleep -Milliseconds 1
    }
}
try { $held = Enter-RuntimeTransaction $lab "contender $Name" -RunId "contender-$Name" }
catch {
    Write-Signal 'refused' $_.Exception.Message
    exit 3
}
try {
    foreach ($phase in @('prepare', 'run', 'restore')) {
        Set-Content -LiteralPath (Join-Path $lab.GameCopy "Mods\$Name.$phase") -Value 'mutation section entered'
        Write-Signal $phase
        $go = Join-Path $Signals "$Name.$phase.go"
        $until = (Get-Date).AddSeconds(90)
        while (-not (Test-Path -LiteralPath $go)) {
            if ((Get-Date) -gt $until) { throw "no signal to leave $phase" }
            Start-Sleep -Milliseconds 50
        }
    }
    Get-ChildItem -LiteralPath (Join-Path $lab.GameCopy 'Mods') -Filter "$Name.*" | Remove-Item -Force
}
finally { [void] (Exit-RuntimeLock $lab $held) }
Write-Signal 'released'
exit 0
