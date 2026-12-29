# Fixed producer/consumer pairs. No input path, general save permission or selectable roster.
$script:SeedHash = '4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7'
$script:SaveWriters = @('s15-mass-pair-write','s15-mass-one-write','s15-hover-write','s12-quick-write','s12-exit-write','s12-indoor-write','s12-absent-write','s12-ground-write','s12-open-write','s12-party-write','s12-late-write','s13-learn-write','s13-learn-absent-write','s13-learn-pair-off-write','s13-learn-pair-on-write','s13-air-write','s13-air-absent-write','s13-air-retry-write','s17-save-motion-write','s17-save-passage-write','s17-save-teleport-write','s17-save-fight-write','s20-save-walk-write')
# Runs with Flight removed from the copy (the harness alone, with the same third-party roster).
$script:FlightAbsentTrials = @('s12-absent-write','s13-learn-absent','s13-learn-absent-reload','s13-learn-absent-write','s13-air-absent-write')
$script:SaveReaders = @{
    's15-mass-pair-read' = 's15-mass-pair-write'
    's15-mass-one-write' = 's15-mass-pair-write'
    's15-mass-one-read' = 's15-mass-one-write'
    's15-hover-read' = 's15-hover-write'
    's12-practice' = 's12-indoor-write'
    's12-quick-read' = 's12-quick-write'
    's12-exit-read' = 's12-exit-write'
    's12-slots' = 's12-indoor-write'
    's12-indoor-read' = 's12-indoor-write'
    's12-absent-write' = 's12-indoor-write'
    's12-return-read' = 's12-absent-write'
    's12-open-read' = 's12-open-write'
    's12-ground-read' = 's12-ground-write'
    's12-party-read' = 's12-party-write'
    's13-learn-read' = 's13-learn-write'
    's13-learn-added' = 's13-learn-write'
    's13-learn-pair-off-write' = 's13-learn-write'
    's13-learn-pair-on-write' = 's13-learn-write'
    's13-learn-pair-off-read' = 's13-learn-pair-off-write'
    's13-learn-pair-on-read' = 's13-learn-pair-on-write'
    's13-learn-upgrade' = 's13-learn-write'
    's13-learn-absent' = 's13-learn-write'
    's13-learn-absent-write' = 's13-learn-write'
    's13-learn-return' = 's13-learn-absent-write'
    's13-learn-absent-reload' = 's13-learn-absent-write'
    's13-air-read' = 's13-air-write'
    's13-air-practice' = 's13-air-write'
    's13-air-absent-write' = 's13-air-write'
    's13-air-return-read' = 's13-air-absent-write'
    # Sprint 17 · S17-2: cold reloads after a passage ending at an unstepped height, a teleport to another floor and a real-time fight.
    's17-save-passage-read' = 's17-save-passage-write'
    's17-save-teleport-read' = 's17-save-teleport-write'
    's17-save-fight-read' = 's17-save-fight-write'
    # Sprint 20 · B4: a cold reload of a save made on the grounded part of a passage walk, nobody airborne.
    's20-save-walk-read' = 's20-save-walk-write'
}
$script:SaveTrials = @($script:SaveWriters + @($script:SaveReaders.Keys) | Sort-Object -Unique)

# Sprint 20 · B4: the walking save's own record. The writer landed for the tavern doorway on the jamb path and saved once while
# that same walk went on with nobody airborne (no Flight record in the archive); the reader found the flyer grounded with
# nothing resuming, still for two seconds, then took a new move and a takeoff. Read optionally; never throws.
function Get-S20SaveProblems([string] $Scenario, $Trial) {
    if (-not $Trial) { return @('missing trial record') }
    try {
        function V([string[]] $Path) { Get-OptionalValue $Trial $Path }
        $problems = @()
        $writer = $Scenario -cin $script:SaveWriters
        $want = if ($writer) { 1 } else { 0 }
        if ((V @('requests')) -ne $want -or (V @('prepared')) -ne $want -or (V @('denied')) -ne 0) { $problems += 'unexpected save operations' }
        if ($writer) {
            if ((V @('walk', 'landings')) -ne 1 -or (V @('walk', 'sameMove')) -ne $true -or (V @('walk', 'moving')) -ne $true -or (V @('walk', 'owned')) -ne 0) { $problems += 'not saved on the grounded walk' }
            if ((V @('before', 'groundedWalking')) -ne $true -or $null -ne (V @('before', 'owned'))) { $problems += 'not walking grounded at the request' }
            if ($null -ne (V @('airborneDuringSave'))) { $problems += 'airborne before the archive settled' }
            if ([string](V @('archive', 'file')) -cne 'Manual_2_FLIGHT_S20_WALK.zks') { $problems += "unexpected archive '$(V @('archive', 'file'))'" }
        }
        else {
            if ($null -ne (V @('restored', 'owned')) -or (V @('restored', 'ownedCount')) -ne 0 -or (V @('restored', 'legs')) -ne 0 -or (V @('restored', 'moving')) -ne $false -or
                @(V @('restored', 'commands')).Where({ $null -ne $_ }).Count -ne 0 -or [string](V @('restored', 'tracked')) -cne 'none' -or [string](V @('restored', 'heldNow'))) { $problems += 'something resumed after the load' }
            foreach ($key in @('first', 'idle', 'still')) { if ((V @($key, 'ok')) -ne $true) { $problems += "cold snapshot '$key' failed" } }
            if (-not ([double](V @('newMove', 'moved')) -ge 1.2) -or -not ([double](V @('newMove', 'toTarget')) -lt .6)) { $problems += 'no new move after the load' }
            if ((V @('takeoff', 'accepted')) -ne $true) { $problems += 'no takeoff after the load' }
        }
        $problems
    }
    catch { @("S20 save record unreadable: $($_.Exception.Message)") }
}

# Sprint 17 · S17-2: an S17 save trial's own record. A writer saved once, at rest, at the height it recorded, after its state
# (four refusals in motion; an unstepped passage height; 2 m over another floor; a won real-time fight that refused a save).
# A reader found the flyer airborne out of combat and landed it on the saved floor. Every field is read optionally and the
# function never throws: a trial that stopped early is a list of problems, and the run is still resolved (s17-s2a).
function Get-S17SaveProblems([string] $Scenario, $Trial) {
    if (-not $Trial) { return @('missing trial record') }
    try {
        function V([string[]] $Path) { Get-OptionalValue $Trial $Path }
        function N([string[]] $Path) { $x = V $Path; if ($null -eq $x) { [double]::NaN } else { [double]$x } }
        $problems = @()
        $writer = $Scenario -cin $script:SaveWriters
        $want = if ($writer) { 1 } else { 0 }
        if ((V @('requests')) -ne $want -or (V @('prepared')) -ne $want -or (V @('denied')) -ne 0) { $problems += 'unexpected save operations' }
        if ($writer) {
            $height = N @('savedHeight')
            if (-not ($height -ge .49)) { $problems += 'no saved height' }
            foreach ($key in @('before', 'after')) { if ((V @($key, 'ok')) -ne $true) { $problems += "save snapshot '$key' not at rest" } }
            if ($null -eq (V @('before', 'heightBits')) -or (V @('before', 'heightBits')) -ne (V @('after', 'heightBits'))) { $problems += 'height changed across the save' }
            if (-not ([Math]::Abs((N @('before', 'owned')) - $height) -le .001)) { $problems += 'saved at another height' }
            $expected = @{ 's17-save-motion-write' = 'FLIGHT_S17_REST'; 's17-save-passage-write' = 'FLIGHT_S17_PASSAGE'; 's17-save-teleport-write' = 'FLIGHT_S17_TELEPORT'; 's17-save-fight-write' = 'FLIGHT_S17_FIGHT' }[$Scenario]
            if ([string](V @('archive', 'file')) -cne "Manual_2_$expected.zks") { $problems += "unexpected archive '$(V @('archive', 'file'))'" }
            switch -CaseSensitive ($Scenario) {
                's17-save-motion-write' {
                    $probes = @(V @('probes') | Where-Object { $null -ne $_ })
                    $states = @($probes | ForEach-Object { [string](Get-OptionalValue $_ @('state')) })
                    if (($states -join ',') -cne 'climbing,travelling,descending,landing') { $problems += "motion probes '$($states -join ',')'" }
                    foreach ($probe in $probes) {
                        if ((Get-OptionalValue $probe @('probes')) -ne 1 -or ([string](Get-OptionalValue $probe @('message'))) -notlike '*before saving*') { $problems += "probe '$(Get-OptionalValue $probe @('state'))' not refused" }
                    }
                    if (-not ([Math]::Abs($height - .5) -le .001)) { $problems += 'not at rest at 0.5 m' }
                }
                's17-save-passage-write' {
                    if ((V @('passage', 'committed')) -ne 1 -or -not ((N @('passage', 'offStep')) -gt .02) -or -not ((N @('passage', 'lowest')) -lt 2.4) -or
                        -not ((N @('passage', 'rest')) -lt .6) -or -not ([Math]::Abs((N @('passage', 'final')) - $height) -le .001)) { $problems += 'the passage did not end at its unstepped height' }
                }
                's17-save-teleport-write' {
                    if ((V @('teleport', 'casts')) -ne 1 -or -not ((N @('teleport', 'floorDelta')) -ge .6) -or -not ([Math]::Abs((N @('teleport', 'owned')) - 2) -le .02) -or
                        -not ([Math]::Abs($height - 2) -le .001)) { $problems += 'not 2 m over another floor' }
                    # The floor reached, not the one aimed at (R13-F4): an arrival witness is required, the observed arrival support
                    # (or, in records before it, the arrival point less its height above the floor beneath, both recorded at
                    # arrival), and it and the saved snapshot's support are the intended floor, at least 0.6 m from the start.
                    $saved = N @('before', 'support')
                    $arrived = N @('teleport', 'arrivalSupport')
                    if ([double]::IsNaN($arrived)) {
                        $point = @(V @('teleport', 'arrived'))
                        $above = N @('teleport', 'aboveFloor')
                        $arrived = if ($point.Count -eq 3 -and $null -ne $point[1]) { [double]$point[1] - $above } else { [double]::NaN }
                    }
                    if ([double]::IsNaN($arrived)) { $problems += 'no arrival witness' }
                    elseif (-not ([Math]::Abs($saved - (N @('teleport', 'toFloor'))) -le .05) -or -not ([Math]::Abs($saved - (N @('teleport', 'fromFloor'))) -ge .6) -or
                        -not ([Math]::Abs($arrived - $saved) -le .05)) { $problems += 'the floor reached is not the other floor' }
                }
                's17-save-fight-write' {
                    if ((V @('fight', 'inCombat')) -ne $true -or (V @('fight', 'turnBased')) -ne $false -or (V @('fight', 'saveAllowed')) -ne $false -or
                        -not ((N @('fight', 'foes')) -ge 1) -or -not ([Math]::Abs($height - 1.5) -le .001)) { $problems += 'no refused save in a won real-time fight at 1.5 m' }
                }
            }
        }
        else {
            foreach ($key in @('first', 'idle', 'landed')) { if ((V @($key, 'ok')) -ne $true) { $problems += "cold snapshot '$key' failed" } }
            if ($null -eq (V @('first', 'heightBits')) -or (V @('first', 'heightBits')) -ne (V @('idle', 'heightBits'))) { $problems += 'height changed before input' }
            if ((V @('restored', 'inCombat')) -ne $false -or -not ((N @('first', 'owned')) -ge .49)) { $problems += 'not restored airborne out of combat' }
            if (-not ([Math]::Abs((N @('first', 'support')) - (N @('landed', 'support'))) -le .05) -or -not ([Math]::Abs((N @('first', 'x')) - (N @('landed', 'x'))) -le .05) -or
                -not ([Math]::Abs((N @('first', 'z')) - (N @('landed', 'z'))) -le .05)) { $problems += 'landed off the saved floor' }
        }
        $problems
    }
    catch { @("S17 save record unreadable: $($_.Exception.Message)") }
}

function Assert-TransferPair([string] $Scenario, [string] $Writer, [string] $Fixture) {
    if ($Scenario -cnotin $script:SaveTrials) {
        if ($Writer -or $Scenario -like 's12-*') { throw 'Unsupported save trial or writer.' }
        return
    }
    if ($Fixture -cne 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks') { throw 'Expected the verified fast-start fixture.' }
    $producer = $script:SaveReaders[$Scenario]
    if ($producer) {
        if ($Writer -cnotmatch ('\A[0-9]{8}T[0-9]{6}Z-' + [regex]::Escape($producer) + '\z')) { throw 'Missing or mismatched writer run ID.' }
    }
    elseif ($Writer) { throw 'This trial cannot take a writer.' }
}

function Assert-SaveRoster($Mods, [string[]] $Requested) {
    $roster = @($Mods | Where-Object { $null -ne $_ })
    if ($roster.Count -ne @($Requested).Count -or $roster.Count -gt 1) { throw 'Save trial roster differs.' }
    if ($roster.Count -eq 1 -and ($Requested[0] -cne 'CallOfTheWild' -or $roster[0].id -cne $Requested[0] -or
        $roster[0].version -cne '1.14.4c-2.1' -or $roster[0].assembly_sha256 -ne '4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915' -or
        $roster[0].settings_sha256 -ne '24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8')) { throw 'Unverified Call of the Wild build or settings.' }
}

# Sprint 13 qualifies only the verified fast-start fixture and the pinned Call of the Wild build (or no third-party mod).
function Assert-SpellRun([string] $Scenario, [string] $Fixture, $Mods, [string[]] $Requested, [string] $FixtureSha256) {
    if ($Fixture -cne 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks') { throw 'Sprint 13 scenarios need the verified fast-start fixture.' }
    if ($FixtureSha256 -cne $script:SeedHash) { throw 'Sprint 13 scenarios need the verified fast-start fixture''s own bytes.' }
    Assert-SaveRoster $Mods $Requested
}

function Assert-TrialArchive($Root, $Archive, $Scenario) {
    $file = [string]$Archive.file
    $pattern = if ($Scenario -ceq 's12-absent-write') { '\AManual_[0-9]+_FLIGHT_S12_RETURN\.zks\z' } else { '\AManual_[0-9]+_FLIGHT_S12\.zks\z' }
    if ($Scenario -ceq 's12-quick-write') { $pattern = '\AQuick_[0-9]+\.zks\z' }
    if ($Scenario -ceq 's12-exit-write') { $pattern = '\AAuto_[0-9]+\.zks\z' }
    if ($Scenario -ceq 's12-slots') { $pattern = '\AManual_[0-9]+_FLIGHT_S12_PAIR\.zks\z' }
    if ($Scenario -ceq 's12-late-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S12_LATE\.zks\z' }
    if ($Scenario -ceq 's13-learn-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S13\.zks\z' }
    if ($Scenario -ceq 's13-learn-absent-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S13_RETURN\.zks\z' }
    if ($Scenario -ceq 's13-learn-pair-off-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S13_PAIR_OFF\.zks\z' }
    if ($Scenario -ceq 's13-learn-pair-on-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S13_PAIR_ON\.zks\z' }
    if ($Scenario -ceq 's13-air-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S13_AIR\.zks\z' }
    if ($Scenario -ceq 's13-air-absent-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S13_AIR_RETURN\.zks\z' }
    if ($Scenario -ceq 's13-air-retry-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S13_RETRY\.zks\z' }
    if ($Scenario -ceq 's15-mass-pair-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S15_PAIR\.zks\z' }
    if ($Scenario -ceq 's15-mass-one-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S15_ONE\.zks\z' }
    if ($Scenario -ceq 's15-hover-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S15_HOVER\.zks\z' }
    if ($Scenario -ceq 's17-save-motion-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S17_REST\.zks\z' }
    if ($Scenario -ceq 's17-save-passage-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S17_PASSAGE\.zks\z' }
    if ($Scenario -ceq 's17-save-teleport-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S17_TELEPORT\.zks\z' }
    if ($Scenario -ceq 's17-save-fight-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S17_FIGHT\.zks\z' }
    if ($Scenario -ceq 's20-save-walk-write') { $pattern = '\AManual_[0-9]+_FLIGHT_S20_WALK\.zks\z' }
    if ($file -cnotmatch $pattern -or $Archive.sha256 -notmatch '\A[0-9a-f]{64}\z') { throw 'Unrecognized trial save.' }
    $path = Join-Path $Root $file
    Assert-WritableDestination $Root $path 'Save artifact'
    if ((Get-Item -LiteralPath $path).Length -ne $Archive.bytes -or (Get-Sha256 $path) -ne $Archive.sha256) { throw 'Trial bytes differ.' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        $names = @($zip.Entries | ForEach-Object { $_.FullName })
        if ($names.Count -ne @($names | Sort-Object -Unique).Count) { throw 'Duplicate archive member.' }
        foreach ($name in @('header.json','player.json','party.json','statistic.json')) {
            if ($names -cnotcontains $name -or $zip.GetEntry($name).Length -lt 2) { throw "Absent member $name" }
        }
        $air = $Scenario -cin @('s15-mass-pair-write','s15-mass-one-write','s15-hover-write','s12-quick-write','s12-exit-write','s12-indoor-write','s12-open-write','s12-party-write','s12-late-write','s13-air-write','s17-save-motion-write','s17-save-passage-write','s17-save-teleport-write','s17-save-fight-write')
        if (($names -ccontains 'kmflight.resume') -ne $air) { throw 'Wrong optional record state.' }
        foreach ($entry in $zip.Entries) {
            if ($entry.FullName -cnotmatch '\A[a-zA-Z0-9._ -]+\z' -or $entry.FullName -in @('.', '..')) { throw 'Unexpected member path.' }
        }
    }
    finally { $zip.Dispose() }
}

function Assert-ColdPosition($Before, $After) {
    foreach ($key in 'unit','area','surface','scene') {
        if (-not $Before.$key -or $Before.$key -cne $After.$key) { throw "Changed identity: $key" }
    }
    $dx = [double]$Before.x - [double]$After.x
    $dz = [double]$Before.z - [double]$After.z
    if ($dx*$dx + $dz*$dz -gt 0.0025) { throw 'Changed horizontal position.' }
    foreach ($key in 'x','z','support') {
        if ($null -eq $Before.$key -or $null -eq $After.$key -or [Math]::Abs([double]$Before.$key - [double]$After.$key) -gt 0.05) { throw "Changed position: $key" }
    }
}

# Sprint 20 · B4: the reader grounded on the writer's walk: the same unit, area, scene and surface as the snapshot before the
# request, grounded (no owned height, no carrier height) and within 0.1 m of the walked segment from that snapshot to the one
# after the archive settled.
function Assert-WalkPosition($Before, $After, $Loaded) {
    foreach ($key in 'unit','area','surface','scene') {
        if (-not $Before.$key -or $Before.$key -cne $Loaded.$key) { throw "Changed identity: $key" }
    }
    if (-not $After -or $After.unit -cne $Before.unit -or $After.area -cne $Before.area) { throw 'No settled walk snapshot.' }
    if ($null -ne $Loaded.owned -or [Math]::Abs([double]$Loaded.carrier) -gt 0.001) { throw 'Not grounded after the load.' }
    $ax = [double]$Before.x; $az = [double]$Before.z; $bx = [double]$After.x; $bz = [double]$After.z
    $px = [double]$Loaded.x; $pz = [double]$Loaded.z
    $dx = $bx - $ax; $dz = $bz - $az; $len = $dx*$dx + $dz*$dz
    $t = if ($len -gt 0) { [Math]::Max(0.0, [Math]::Min(1.0, (($px - $ax)*$dx + ($pz - $az)*$dz) / $len)) } else { 0.0 }
    $ex = $ax + $t*$dx - $px; $ez = $az + $t*$dz - $pz
    if ($ex*$ex + $ez*$ez -gt 0.01) { throw 'Loaded off the saved walk.' }
}

function Assert-SaveResult($Lab, $Summary, $Result, $Profile, $InputName, $Writer) {
    if (-not $Result -or $Result.runId -cne $Summary.runId -or $Result.scenario -cne $Summary.scenario -or
        $Result.trial.pid -ne $Summary.pid -or $Result.trial.harness -ne $Summary.harness_sha256 -or
        [string]$Result.trial.writer -cne $Writer) { throw 'Trial identity differs.' }
    $requests = if ($Summary.scenario -cin @('s12-slots','s12-late-write')) { 3 } elseif ($Summary.scenario -cin $script:SaveWriters) { 1 } else { 0 }
    if ($Result.trial.requests -ne $requests -or $Result.trial.prepared -ne $requests -or $Result.trial.denied -ne 0) {
        throw 'Unexpected operation count.'
    }
    $folder = Join-Path $Profile 'Saved Games'
    if ($InputName -cne $(if ($Writer) { 'Manual_1_FLIGHT_TRANSFER.zks' } else { 'Manual_1_FLIGHT_FIXTURE.zks' })) { throw 'Unexpected input name.' }
    $initial = Join-Path $folder $InputName
    Assert-WritableDestination $Lab.Profiles $initial 'Save input'
    $hash = if ($Writer) { $Summary.transfer_sha256 } else { $script:SeedHash }
    if ($Result.trial.inputSha256 -ne $hash -or $Result.trial.countedHash -notmatch '^[a-f0-9]{64}$' -or (Get-Sha256 $initial) -ne $Result.trial.countedHash) { throw 'Save input changed.' }
    if ($Writer) {
        if ($Summary.scenario -cin @('s13-learn-pair-off-read','s13-learn-pair-on-read')) {
            $producer = (Get-Content -Raw -LiteralPath (Join-Path (Join-Path $Lab.Evidence $Writer) 'runtime-result.json') | ConvertFrom-Json).trial
            if ((ConvertTo-Json $producer.cycle.laterProvider -Depth 12 -Compress) -cne
                (ConvertTo-Json $Result.trial.writerChoices -Depth 12 -Compress)) { throw 'Wrong pair writer choices.' }
            foreach ($before in $producer.postChoice.party) {
                $after = @($Result.trial.state.party | Where-Object { $_.unit -ceq $before.unit })
                if ($after.Count -ne 1) { throw 'Lost or repeated party member on pair reload.' }
                foreach ($field in 'books','bar') {
                    if ((ConvertTo-Json -InputObject $before.$field -Depth 12 -Compress) -cne
                        (ConvertTo-Json -InputObject $after[0].$field -Depth 12 -Compress)) { throw "Pair reload changed $field." }
                }
            }
        }
        if ($Summary.producerStart -eq $Result.trial.startUtc) { throw 'Reused process.' }
        # Sprint 20 · B4: a save made while its subject walked holds a position on the walk between the writer's snapshots
        # before the request and after the archive settled; every other trial keeps the exact saved position.
        if ($Summary.scenario -ceq 's20-save-walk-read') { Assert-WalkPosition $Summary.saved $Summary.savedAfter $Result.trial.first }
        elseif ($Summary.scenario -cnotlike 's13-learn-*') { Assert-ColdPosition $Summary.saved $Result.trial.first }
        if ($Summary.scenario -cin @('s15-mass-pair-read','s15-mass-one-write','s15-mass-one-read')) {
            Assert-ColdPosition $Summary.other $Result.trial.companion
            Assert-SharedTransfer $Summary.saved $Result.trial.first
            Assert-SharedTransfer $Summary.other $Result.trial.companion
        }
        if ($Summary.scenario -ceq 's15-hover-read') {
            if (!$Summary.saved.heightBits -or $Result.trial.first.heightBits -ne $Summary.saved.heightBits) { throw 'Changed fractional hover.' }
            Assert-ColdPosition $Summary.other $Result.trial.companion
        }
        # S17-2: the exact saved height (an unstepped passage height, 2 m over the other floor, the fight's height) on the saved floor.
        if ($Summary.scenario -clike 's17-save-*' -and (!$Summary.saved.heightBits -or $Result.trial.first.heightBits -ne $Summary.saved.heightBits)) { throw 'Changed saved height.' }
        if ($Summary.scenario -cin @('s12-party-read','s13-air-read','s13-air-practice','s13-air-absent-write','s13-air-return-read')) { Assert-ColdPosition $Summary.other $Result.trial.companion; Assert-ColdPosition $Summary.third $Result.trial.third }
        # Stage D round 4 (Codex R1-F3): a round-4 reader's unrelated state against its writer's.
        if ($Summary.scenario -clike 's13-air-*' -and (Get-OptionalValue $Result.trial @('dRound')) -eq 4) { Assert-UnrelatedTransfer $Summary.scenario $Summary.unrelated (Get-OptionalValue $Result.trial @('unrelatedAtLoad')) }
    }
    $expected = @($InputName)
    if ($Summary.scenario -cin $script:SaveWriters -or $Summary.scenario -ceq 's12-slots') {
        Assert-TrialArchive $folder $Result.trial.archive $Summary.scenario
        $Summary.archive = $Result.trial.archive
        $expected += $Summary.archive.file
    }
    $names = @(Get-ChildItem -LiteralPath $folder -Force | ForEach-Object { $_.Name })
    if (Compare-Object $names $expected -CaseSensitive) { throw 'Unexpected save folder contents.' }
}

# An instance number is process-local. The exact held save member and the native
# effect reference, caster, owner, spell and end clock travel between processes.
function Assert-SharedTransfer($Before,$After) {
    if (!$Before.unit -or $Before.unit -cne $After.unit -or $Before.heightBits -ne $After.heightBits) { throw 'Shared save recipient or height changed.' }
    $old = $Before.mass
    $new = $After.mass
    foreach ($name in 'caster','owner','level','ability','buff','end','admitted') {
        if ($old.$name -cne $new.$name) { throw "Shared effect changed $name" }
    }
    if ((ConvertTo-Json -InputObject $Before.archive -Depth 12 -Compress) -cne
        (ConvertTo-Json -InputObject $After.archive -Depth 12 -Compress)) { throw 'Shared saved references changed.' }
    if ($old.end -and ($new.seconds -le 0 -or $new.seconds -gt $old.seconds + .001 -or
        [math]::Abs(($old.seconds-$new.seconds) - (($new.clock-$old.clock)/10000000.0)) -gt .001)) { throw 'Shared effect clock changed.' }
}

function Assert-SharedSave([string] $Scenario,$Trial,[bool] $Provider,$Cast) {
    $ability = if ($Provider) { 'fc8b00640b5d409abce2f12678e9a9ac' } else { 'e0b0e5601bd3402fb2025ba9935c2fb6' }
    $buff = if ($Provider) { 'bc91b41bb7ff4e7b886dc96c171dd5fb' } else { '4b06cfe9f2484ec0973658834ffd4a2c' }
    $writes = $Scenario -cin @('s15-mass-pair-write','s15-mass-one-write')
    $cold = $Scenario -cne 's15-mass-pair-write'
    $single = $Scenario -ceq 's15-mass-one-read'
    $seed = 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks'
    if ($Scenario -cnotin $script:SaveTrials -or $Scenario -cnotlike 's15-mass-*') { throw 'Unknown shared save.' }
    Assert-TransferPair $Scenario ([string]$Trial.writer) $seed
    function Measure-Shared($Row, $Key) {
        $v = Get-RawProperty $Row $Key
        if (($v -isnot [int] -and $v -isnot [long] -and $v -isnot [single] -and $v -isnot [double] -and $v -isnot [decimal]) -or
            [double]::IsNaN($v) -or [double]::IsInfinity($v)) { throw "Missing or invalid $Key" }
        return $v
    }
    function Confirm-Member($row, $height) {
        $s = $row.mass
        $refs = Get-SpellArray $row.archive 'effects'
        $units = Get-SpellArray $row.archive 'units'
        if (!$row.unit -or $null -eq $refs -or $units.Count -ne 1 -or $units[0].unit -cne $row.unit -or
            (Measure-Shared $units[0] 'flyHeight') -ne 0 -or [math]::Abs((Measure-Shared $row 'carrier')-$height) -gt .001 -or
            $s.admitted -isnot [bool] -or $s.admitted -ne ($height -gt 0)) { throw 'Wrong recipient or archive height.' }
        if ($height -eq 0) {
            if ($null -ne $row.owned -or $s.bar -or $s.ability -or $refs.Count -ne 0 -or
                (Measure-Shared $s 'instance') -ne 0 -or (Measure-Shared $s 'bound') -ne 0) { throw 'Removed effect returned.' }
            return
        }
        if ([math]::Abs((Measure-Shared $row 'owned')-$height) -gt .001 -or
            (Measure-Shared $row 'heightBits') -ne [BitConverter]::ToInt32([BitConverter]::GetBytes([single]$row.owned),0) -or
            !$s.caster -or $s.owner -cne $row.unit -or $s.ability -cne $ability -or $s.buff -cne $buff -or
            (Measure-Shared $s 'level') -ne 13 -or (Measure-Shared $s 'bound') -le 0 -or
            (Measure-Shared $s 'instance') -ne $s.bound -or $s.bar -cnotlike '*|Fly|*|True' -or
            (Measure-Shared $s 'seconds') -le 0 -or (Measure-Shared $s 'seconds') -gt 7800.001 -or
            [math]::Abs(((Measure-Shared $s 'end')-(Measure-Shared $s 'clock'))/10000000.0-$s.seconds) -gt .001 -or
            $refs.Count -ne 1 -or !$refs[0].reference -or $refs[0].ability -cne $ability -or
            $refs[0].caster -cne $s.caster -or (Measure-Shared $refs[0] 'casterLevel') -ne 13) { throw 'Stale or unbound shared effect.' }
        foreach ($book in @($s.book,$row.archive.spellbook)) {
            if ($book.owner -cne $s.caster -or (Measure-Shared $book 'known') -ne 1 -or
                (Measure-Shared $book 'slots') -ne 1 -or (Measure-Shared $book 'available') -ne 0) { throw 'Changed shared spell slot.' }
        }
    }
    function Confirm-Pair($a,$b,$alone) {
        if ($a.unit -ceq $b.unit) { throw 'Same recipient twice.' }
        Confirm-Member $a $(if ($alone) { 0 } else { 1.5 })
        Confirm-Member $b 3.5
        if (!$alone -and ($a.mass.instance -eq $b.mass.instance -or $a.mass.caster -cne $b.mass.caster -or
            $a.archive.effects[0].reference -ceq $b.archive.effects[0].reference)) { throw 'Missing distinct shared effects.' }
    }
    if ($cold) { Confirm-Pair $Trial.first $Trial.companion $single }
    if ($writes) {
        Confirm-Pair $Trial.before $Trial.other $cold
        foreach ($pair in @(@($Trial.before,$Trial.after),@($Trial.other,$Trial.afterOther))) {
            if ($pair[0].unit -cne $pair[1].unit -or $pair[0].heightBits -ne $pair[1].heightBits -or
                $pair[0].mass.instance -ne $pair[1].mass.instance) { throw 'Changed during save.' }
        }
        if (!$cold) {
            $actors = Get-SpellArray $Cast 'actors'
            if ($actors[0] -cne $Trial.before.unit -or $actors[1] -cne $Trial.other.unit) { throw 'Changed cast actors.' }
            foreach ($row in @($Trial.before,$Trial.other)) {
                $effect = @(Get-SpellItems $Cast 'recipients' | Where-Object { $_.id -ceq $row.unit })
                if ($effect.Count -ne 1 -or $effect[0].instance -ne $row.mass.instance -or $effect[0].end -ne $row.mass.end -or
                    $effect[0].caster -cne $row.mass.caster) { throw 'Lost original recipient.' }
            }
        } else {
            if ($Trial.diceInstalled -isnot [bool] -or !$Trial.diceInstalled -or (Measure-Shared $Trial 'forced') -lt 1) { throw 'Missing dispel roll.' }
            $rule = $Trial.attempts[-1].boundRule
            if ($rule.success -isnot [bool] -or !$rule.success -or $rule.resolved -isnot [bool] -or !$rule.resolved -or
                $rule.target -cne $Trial.first.unit -or $rule.instance -ne $Trial.first.mass.instance -or
                $rule.initiator -cne $Trial.first.mass.caster -or $Trial.before.unit -cne $Trial.first.unit -or
                $Trial.other.unit -cne $Trial.companion.unit -or $Trial.other.mass.end -ne $Trial.companion.mass.end -or
                $Trial.other.mass.instance -ne $Trial.companion.mass.instance) { throw 'Misdirected dispel or sibling changed.' }
        }
        return
    }
    $moves = Get-SpellArray $Trial 'moves'
    $actors = if ($single) { ,@($Trial.companion) } else { ,@($Trial.first,$Trial.companion) }
    if ($moves.Count -ne $actors.Count) { throw 'Missing shared movement.' }
    for ($i=0; $i -lt $moves.Count; $i++) {
        $step = $moves[$i]
        $row = $actors[$i]
        $other = if ($row.unit -ceq $Trial.first.unit) { 3.5 } else { 0 }
        if ($step.id -cne $row.unit -or (Measure-Shared $step 'bound') -ne $row.mass.instance -or
            [math]::Abs((Measure-Shared $step 'from')-$row.owned) -gt .001 -or
            [math]::Abs((Measure-Shared $step 'arrival')-$row.owned) -gt .001 -or
            [math]::Abs((Measure-Shared $step 'other')-$other) -gt .001 -or
            (Measure-Shared $step 'metres') -le 1 -or (Measure-Shared $step 'miss') -ge .4 -or
            (Measure-Shared $step 'walk') -le 1 -or $step.land -cnotlike '*|Land|*' -or $step.bar -cnotlike '*|Fly|*|False') {
            throw 'Independent move, landing or walk missing.'
        }
    }
}

# Two read-only experiments. The upgrade accepts ONLY the two frozen
# qualification receipts. All ordinary transfers still require identical
# builds. The added-provider reader takes an identical-build solo writer.
function Get-LearningProducer($Scenario, $Writer, $Proof, $Build, [string[]] $Requested) {
    if ($Scenario -cin @('s13-learn-pair-off-read','s13-learn-pair-on-read') -and
        ($Requested.Count -ne 1 -or $Requested[0] -cne 'CallOfTheWild')) { throw 'Pair reload requires the provider.' }
    if ($Scenario -cin @('s13-learn-added','s13-learn-pair-off-write','s13-learn-pair-on-write')) {
        if ($Requested.Count -ne 1 -or $Requested[0] -cne 'CallOfTheWild') { throw 'Adding the provider requires the pinned Call of the Wild reader.' }
        return @{ build = $Build; roster = [string[]]@() }
    }
    if ($Scenario -cne 's13-learn-upgrade') { return @{ build = $Build; roster = $Requested } }
    $cotw = $Requested.Count -eq 1 -and $Requested[0] -ceq 'CallOfTheWild'
    if ($Requested.Count -and -not $cotw) { throw 'Unexpected upgrade roster.' }
    $expected = if ($cotw) {
        @('20261220T060415Z-s13-learn-write','36d2f27c23f3c5d97a265f19c05aa7b5367e98cdafca40d3f75797079d09c75a','4208fe5fe9e2846bf2395ce1e176b09eaff45a09daf82700ee206e077a6cc499')
    } else {
        @('20261220T054015Z-s13-learn-write','0fa4a593f2b629f72c62744bc80feaa056ff9da2902a47d9cecebe83c97a3656','dc2b85fbf3dd4cdcad105407f873b5be31e111cb289dbd322a48b74233de63ee')
    }
    if ($Writer -cne $expected[0] -or $Proof.summary -cne $expected[1] -or $Proof.sha256 -cne $expected[2]) {
        throw 'Upgrade requires the frozen Sprint 13 learned save for this stack.'
    }
    return @{ roster = $Requested; build = @{
        commit = '0d76b141b146c1e495d6ebcd18fb7e5c774d0728'
        dll_sha256 = '8899a00430e857e3729402a9a216b125589e7f2d7e2468e5db91313a6543edfc'
        harness_sha256 = '7c40f0000aaada207295f3d096e79a4c1159ff49f3b51df5aa3772736d2e466e'
    }}
}

function Get-VerifiedTransfer($Lab, $Scenario, $Writer, $Build, [string[]] $Requested) {
    Assert-TransferPair $Scenario $Writer 'FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks'
    if (-not $Writer) { throw 'No writer.' }
    $dir = Join-Path $Lab.Evidence $Writer
    $profile = Join-Path $Lab.Profiles $Writer
    Assert-RunDirectory $Lab $profile 'Writer profile' @('Saved Games','Areas')
    foreach ($name in @('writer-receipt.json','run-summary.json','runtime-result.json','request.json')) {
        Assert-WritableDestination $Lab.Evidence (Join-Path $dir $name) 'Writer evidence'
    }
    $proof = Get-Content -LiteralPath (Join-Path $dir 'writer-receipt.json') -Raw | ConvertFrom-Json
    $summaryPath = Join-Path $dir 'run-summary.json'
    $resultPath = Join-Path $dir 'runtime-result.json'
    $requestPath = Join-Path $dir 'request.json'
    if ($proof.runId -cne $Writer -or $proof.summary -ne (Get-Sha256 $summaryPath) -or
        $proof.result -ne (Get-Sha256 $resultPath) -or $proof.request -ne (Get-Sha256 $requestPath)) { throw 'Writer receipt changed.' }
    $w = Get-Content -LiteralPath $summaryPath -Raw | ConvertFrom-Json
    $r = Get-Content -LiteralPath $resultPath -Raw | ConvertFrom-Json
    $q = Get-Content -LiteralPath $requestPath -Raw | ConvertFrom-Json
    $producer = Get-LearningProducer $Scenario $Writer $proof $Build $Requested
    if ($w.runId -cne $Writer -or $w.scenario -cne $script:SaveReaders[$Scenario] -or $w.outcome -cne 'final' -or
        $w.dirty -or $w.commit -cne $producer.build.commit -or $w.build_commit -cne $producer.build.commit -or
        $w.dll_sha256 -ne $producer.build.dll_sha256 -or $w.harness_sha256 -ne $producer.build.harness_sha256 -or
        $q.runId -cne $Writer -or $q.scenario -cne $w.scenario -or $w.fixture_sha256 -ne $script:SeedHash -or
        $w.fixture_staged_sha256 -ne $script:SeedHash -or -not $w.verdict.passed -or $w.result -cne 'passed' -or
        -not $w.release.flight_lock_released -or $w.release.reservation -cne 'released' -or -not $w.restoration.clean -or
        $w.restoration.leak -or $w.restoration.owner_digest_before -ne $w.restoration.owner_digest_after -or
        $w.archive.sha256 -ne $proof.sha256 -or $w.archive.sha256 -ne $r.trial.archive.sha256) { throw 'Writer unsuccessful, stale or mismatched.' }
    Assert-SaveRoster $w.third_party_mods $producer.roster
    $verdict = Get-RunVerdict $w.scenario $r $w.exit $w.restoration $producer.build.dll_sha256 @{ TestData = $Lab.TestData; Evidence = $dir; Profile = $profile } -StagedMods @($w.third_party_mods)
    if (-not $verdict.passed) { throw 'Writer evidence does not pass replay.' }
    Assert-SaveResult $Lab $w $r $profile $q.save $q.writer
    return @{ third = Get-OptionalValue $r.trial @('third'); observation = Get-OptionalValue $r.trial @('before'); after = Get-OptionalValue $r.trial @('after'); other = Get-OptionalValue $r.trial @('other'); unrelated = Get-OptionalValue $r.trial @('unrelatedAtSave'); process = $r.trial.startUtc; path = Join-Path (Join-Path $profile 'Saved Games') $w.archive.file; sha256 = $proof.sha256 }
}

# Stage D round 4 (Codex R1-F3): what the save left untouched, the writer's record just before its save request against its
# cold reader's right after loading that archive: the same party roles; each role's unrelated spells (known, prepared with
# their state, spontaneous uses) the same; each role's stored shortcuts other than its flight actions the same, each still
# usable or not as before; the flight actions the same for an ordinary reader. Across the removal chain (Flight absent,
# then restored) the Fly command may leave or return, but no role ever holds a flight action twice (checked on each record).
function Assert-UnrelatedTransfer([string] $Scenario, $Saved, $Loaded) {
    if ($null -eq $Saved -or $null -eq $Loaded) { throw "Unrelated state: the writer's record before its save or the reader's after the load is missing." }
    function Items($o, [string] $Name) { return @(Get-SpellItems $o $Name | ForEach-Object { [string] $_ }) }
    $party = @(Items $Saved 'party' | Sort-Object); $loadedParty = @(Items $Loaded 'party' | Sort-Object)
    if (($party -join ',') -cne ($loadedParty -join ',')) { throw "Unrelated state: the party roles changed ($($party -join ',') -> $($loadedParty -join ','))." }
    foreach ($role in $party) {
        if ((Get-OptionalValue $Saved @('ids', $role)) -cne (Get-OptionalValue $Loaded @('ids', $role))) { throw "Unrelated state: changed character for $role." }
        $a = @(Items (Get-RawProperty $Saved 'spells') $role | Sort-Object); $b = @(Items (Get-RawProperty $Loaded 'spells') $role | Sort-Object)
        if (($a -join ';') -cne ($b -join ';')) { throw "Unrelated state: $role's spells changed through the save." }
        # Compare every stored shortcut, including the slot under a temporary
        # command. Only legacy rendered records have a FlyCommandSlot row.
        $barA = @(Items (Get-RawProperty $Saved 'toolbar') $role | Where-Object { $_ -cnotmatch '^\d+\|FlyCommandSlot\|' } | Sort-Object)
        $barB = @(Items (Get-RawProperty $Loaded 'toolbar') $role | Where-Object { $_ -cnotmatch '^\d+\|FlyCommandSlot\|' } | Sort-Object)
        if (($barA -join ';') -cne ($barB -join ';')) { throw "Unrelated state: $role's shortcuts changed through the save." }
        if ($Scenario -cin @('s13-air-read', 's13-air-practice')) {
            $fa = @(Items (Get-RawProperty (Get-RawProperty $Saved 'flightActions') $role) 'actions' | Sort-Object); $fb = @(Items (Get-RawProperty (Get-RawProperty $Loaded 'flightActions') $role) 'actions' | Sort-Object)
            if (($fa -join ';') -cne ($fb -join ';')) { throw "Unrelated state: $role's flight actions changed through the save." }
        }
    }
}
