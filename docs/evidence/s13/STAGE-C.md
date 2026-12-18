# Sprint 13 · Stage C results: the spell's end in flight

Tested source `f2583d8` (round 2), stacked on Stage B (merged at its round-4 evidence `977f6b0`). The product DLL `ed059fb3…`, harness `d1e4df31…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 652 behavior tests, 7 build-input checks, 88 runtime-lab checks (89 at the head, with the Stage C verdict self-test). Both experimental options stay off. Machine-readable record: [STAGE-C.json](STAGE-C.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md) (When the spell ends in flight).

Round 2 corrects Codex's R1-F1..F12. The branch head adds only Stage C's round-2 sanitized records as gate fixtures, the Stage C verdict self-test (set aside at the tested commit, whose fixtures predated round 2's fields) and these documents; the product, harness and verdicts are the tested ones.

Every run used the isolated game copy and the fast-start fixture, and each was restored with its lock and reservation released. A Wizard recruit learns, prepares and casts Fly through the game's own operations. Test setup, named where used: an effect's end time shortened (its expiry); the Wizard's own Dispel Magic with forced dice (1, then 20); in turn-based combat the game's Dispel Magic rule with no check; the game's Slowed, CantMove and Paralyzed conditions; the harness writing the carrier height as another writer would. Every descent is sampled each frame from before the removal through the release: frame, the game's frame delta, the game clock, position, the carrier, the owned height, the height above the support, the flight's serial, and the pause state. Durations are summed from those samples (paused frames count no time). No physical input.

## Real time (`s13-fly-descent-open`, 15/15 on each stack)

| | Flight alone (`20261218T160155Z`) | Call of the Wild (`…160624Z`) |
|---|---|---|
| Expiry from 9 m, with a 1 s pause midway | 9.00 m to contact in 2.965 s of game time (expected 2.953 s), last owned height 0.083 m, drift 0.000 m, 138 samples (31 before the removal); nothing moved in the 25 paused frames; orders refused ("the Fly spell has ended: the character is drifting down to the ground"); the command shows the descent | 9.00 m to contact in 2.982 s of game time (expected 2.953 s), last owned height 0.020 m, drift 0.000 m, 146 samples (33 before the removal) |
| Expiry from 0.5 m (the lowest flight) | 0.50 m to contact in 0.199 s of game time (expected 0.164 s), last owned height 0.020 m, drift 0.000 m, 41 samples (31 before the removal): continuous through the last half metre, no stop and drop | 0.50 m to contact in 0.185 s of game time (expected 0.164 s), last owned height 0.049 m, drift 0.000 m, 42 samples (32 before the removal) |
| Dispel Magic (the Wizard's, forced dice) | die 1: failure, flight held; die 20: success; the rule seen on the bound effect each time; then 6.00 m to contact in 1.967 s of game time (expected 1.968 s), last owned height 0.083 m, drift 0.000 m, 76 samples (17 before the removal) | die 1: failure, flight held; die 20: success; 6.00 m to contact in 1.979 s of game time (expected 1.968 s), last owned height 0.070 m, drift 0.000 m, 77 samples (18 before the removal) |
| A recast while airborne | The old flight released free ("Other|released (no descent)"), on the ground; the command takes off on the new effect | The same |
| A second Wizard's Fly | Different casters; the flight on the first's effect released free (no descent, no transfer), on the ground; the command takes off on the second caster's effect | The same |
| Wings also on | The spell's expiry descends on the spell: 3.00 m to contact in 1.009 s of game time (expected 0.984 s), last owned height 0.017 m, drift 0.000 m, 67 samples (33 before the removal); the Wings stay on and take off after | The same |
| Controls during a descent | A move underway at the expiry stops at the removal (0.00 m after it); a new move is refused (1) and moves nothing; a direct height change and the ascend command are refused with the descent's reason; landed; then a 2.0 m walk | The same: 0.00 m after the removal |
| A loss of all actions | CantMove (movement only) leaves the flight up; Paralyzed on a live effect: released free to the ground ("LostAllActions|released (no descent)"), no descent, the same effect (no new spell); recovered, the command takes off on it again | The same |
| Another writer mid-descent | The harness writes the carrier (1.25 m): Flight never overwrites it, lets the flight go, and reports "released by another cause", not a landing; the harness undoes its own write; a walk | The same |

## Turn-based combat (`s13-fly-descent-turn-open`, 10/10 on each stack)

The game clock stands still during a turn and moves between turns; each frame still passes game time as a move does.

| | Flight alone (`20261218T155958Z`) | Call of the Wild (`…160430Z`) |
|---|---|---|
| A 10 m order dispelled mid-order on the flyer's turn | Ends at once: 0.00 m moved after the removal, no further leg; settled once ("walked=3.3021 route=8.0000 base=10.0000 extra=2.0000 charged=0.7956 arrivalWalk=0.0000 bends=0.0000 p=0.3978 v=0.3978 residual=0.0000"); remaining movement 4.350 s before the removal, 4.249 s at the settlement and after landing (nothing debited later); the standard action unchanged; the clock still | 0.00 m after the removal; settled once |
| Its descent, on that turn | 3.40 m to contact in 1.136 s of game time (expected 1.115 s), last owned height 0.110 m, drift 0.000 m, 38 samples (3 before the removal), the clock still | 3.38 m to contact in 1.126 s of game time (expected 1.107 s), last owned height 0.077 m, drift 0.000 m, 40 samples (3 before the removal) |
| Recast by the cast rule, to 3 m, the effect runs out between turns | 3.00 m to contact in 0.923 s of game time (expected 0.984 s), last owned height 0.024 m, drift 0.000 m, 155 samples (124 before the removal) | 3.00 m to contact in 0.913 s of game time (expected 0.984 s), last owned height 0.098 m, drift 0.000 m, 153 samples (124 before the removal) |
| The flyer's next turn | On the ground, no Fly command, the takeoff refused, the turn ends normally | The same |

## The pilot during a descent (Codex R1-F4)

The pilot's turn-end capture, its settlement and its queued landings skip a flight in the Fly spell's descent (`FlightPilot.OnTurnEnding`, `Settle`, `Tick`). This was reviewed in the source and is not observed natively in this round: the descent scenarios run with the pilot off, and the pilot cannot be switched on in combat.

## The regression matrix on the same build

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s13-spell-inventory` | `20261218T161125Z`, 11/11 | `…163508Z`, 11/11 |
| `s13-spell-survey` | `20261218T161205Z`, 14/14 | `…163608Z`, 14/14 |
| `s13-spell-cast` | `20261218T161245Z`, 13/13 | `…163708Z`, 13/13 |
| `s13-learn-write` | `20261218T161336Z`, 12/12 | `…163819Z`, 12/12 |
| `s13-learn-read` | `20261218T161423Z`, 6/6 | `…163927Z`, 6/6 |
| `s13-learn-absent` | `20261218T161500Z`, 5/5 | `…164023Z`, 7/7 |
| `s13-learn-absent-write` | (Call of the Wild only) | `…164119Z`, 8/8 |
| `s13-learn-return` | (Call of the Wild only) | `…164218Z`, 6/6 |
| `s13-fly-play-open` | `20261218T161558Z`, 19/19 | `…164314Z`, 19/19 |
| `s13-fly-budget-open` | `20261218T161754Z`, 21/21 | `…164532Z`, 21/21 |
| `s13-fly-budget-pilot-open` | `20261218T162045Z`, 27/27 | `…164857Z`, 27/27 |
| `s07-travel-open` | `20261218T162437Z`, 16/16 | `…165317Z`, 16/16 |
| `s13-fly-unrequested-open` | (Call of the Wild only) | `…165512Z`, 7/7 |
| `s12-late-write` | `20261218T162612Z`, 20/20 | `…165643Z`, 20/20 |
| `s03-hover-unload` | `20261218T162701Z`, 6/6 | `…165753Z`, 6/6 |
| `s07-budget-open` | `20261218T162745Z`, 11/11 | `…165857Z`, 11/11 |
| `s08-aim-steady-open` | `20261218T163050Z`, 12/12 | `…170223Z`, 12/12 |
| `s09-destinations-loss-open` | `20261218T163350Z`, 8/8 | `…170545Z`, 8/8 |

## Failures kept

| Run | Scenario | Stack | Build | Checks | First problem |
|---|---|---|---|---|---|
| `20261218T040556Z` | `s13-fly-descent-open` | Flight alone | `43a72e9` | 8/10 | check failed: fly descent recast: a recast while airborne replaces the effect; the flight on the old one takes the existing free release (no descent), and the n |
| `20261218T040751Z` | `s13-fly-descent-turn-open` | Flight alone | `43a72e9` | 0/0 | no runtime result |
| `20261218T041657Z` | `s13-fly-descent-turn-open` | Flight alone | `c535b85` | 6/7 | check failed: fly descent turn: the spell expiring mid-order ends the order at once (no further leg, no sideways move beyond its stop), its charge is settled on |
| `20261218T045414Z` | `s13-fly-descent-turn-open` | Flight alone | `03d798f` | 5/9 | check failed: fly descent turn dispel: a dispel mid-order on the flyer's turn ends the order at once (no further leg, no sideways move), settles its charge once |
| `20261218T050155Z` | `s13-fly-descent-turn-open` | Flight alone | `6fedd0c` | 0/0 | no runtime result |
| `20261218T050213Z` | `s13-fly-descent-turn-open` | Flight alone | `6fedd0c` | 7/9 | check failed: fly descent turn expiry: the spell running out between turns drifts the flyer down at 60 ft per round of game time, straight down, to the ground |
| `20261218T053224Z` | `s13-fly-descent-turn-open` | Flight alone | `26bd1cd` | 8/9 | check failed: fly descent turn after: the flyer's next turn comes and completes normally after the descents (no frozen turn), on the ground |
| `20261218T053805Z` | `s13-fly-descent-turn-open` | Flight alone | `bc96163` | 8/9 | check failed: fly descent turn after: the flyer's next turn comes and completes normally after the descents (no frozen turn), on the ground with no Fly command |
| `20261218T122540Z` | `s13-fly-descent-turn-open` | Flight alone | `08c1f02` | 0/0 | no runtime result |
| `20261218T152521Z` | `s13-fly-descent-open` | Flight alone | `40fde7c` | 8/12 | check failed: fly descent expiry: when the spell expires the flyer keeps its owner and drifts down at 60 ft per round of game time to the ground (the samples' g |
| `20261218T152721Z` | `s13-fly-descent-turn-open` | Flight alone | `40fde7c` | 8/10 | check failed: fly descent turn dispel descent: on the flyer's own turn (the game's clock still) it drifts straight down at 60 ft per 6 s of the turn's game time |
| `20261218T152856Z` | `s13-fly-descent-open` | Call of the Wild | `40fde7c` | 8/12 | check failed: fly descent expiry: when the spell expires the flyer keeps its owner and drifts down at 60 ft per round of game time to the ground (the samples' g |
| `20261218T153640Z` | `s13-fly-descent-open` | Flight alone | `2ecc38d` | 11/12 | check failed: fly descent expiry: when the spell expires the flyer keeps its owner and drifts down at 60 ft per round of game time to the ground (the samples' g |
| `20261218T154353Z` | `s13-fly-descent-open` | Flight alone | `dd30849` | 13/15 | check failed: fly descent expiry: when the spell expires the flyer keeps its owner and drifts down at 60 ft per round of game time to the ground (the samples' g |
| `20261218T155124Z` | `s13-fly-descent-turn-open` | Flight alone | `6b46660` | 10/10 | descent: the turn's dispel was not bound to the recorded effect |
| `20261218T160136Z` | `s13-fly-descent-open` | Flight alone | `f2583d8` | 0/0 | no runtime result |

Round 2's own corrections were found by these runs: the descent stopped at the floor's clearance before contact (now contact); the dispel's forced die was cleared before the spell resolved; a paused game still advanced the descent (now none); the paused frames' reported delta was counted (now not); the helpless check sat only on the command-time source check (now also per frame); a verdict variable shadowed its parameter (PowerShell names are not case-sensitive). Not covered: physical input and controller delivery; the pilot during a descent (source only); saves during a descent (Stage D).
