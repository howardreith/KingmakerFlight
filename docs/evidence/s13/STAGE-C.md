# Sprint 13 · Stage C results: the spell's end in flight

Tested source `ae22874` (round 4), stacked on the final head of Stage B (`32fcfcb`, merged). The product DLL `5df7e3e9…`, harness `6c67daba…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 654 behavior tests, 7 build-input checks, 88 runtime-lab checks (89 at the head, with the Stage C verdict self-test). Both experimental options stay off. Machine-readable record: [STAGE-C.json](STAGE-C.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md) (When the spell ends in flight).

Round 4 corrects Codex's open R1-F2, R1-F6, R1-F9, R1-F11 and R2-F1 (round 3 verified R1-F12 and R2-F2; round 2 R1-F1, F3, F4, F5, F7, F8 and F10). The branch head adds only Stage C's round-4 sanitized records as gate fixtures, the Stage C verdict self-test with round 4's negatives (set aside at the tested commit, whose fixtures predated round 4's fields) and these documents; the product, harness and verdicts are the tested ones.

Every run used the isolated game copy and the fast-start fixture, and each was restored with its lock and reservation released. A Wizard recruit learns, prepares and casts Fly through the game's own operations. Test setup, named where used: an effect's end time shortened (its expiry); the Wizard's own Dispel Magic with forced dice (1, then 20); in turn-based combat the game's Dispel Magic rule with no check; the game's Slowed, CantMove and Paralyzed conditions; the harness writing the carrier height as another writer would. Every descent is sampled each frame from before the removal through the release: frame, the game's frame delta, the game clock, position, the carrier, the owned height, the height above the support, the flight's serial, and the pause state. Each sample's frame delta drives the drop to the next sample (the preceding-delta rule, from the removal observation; the last owned sample's own delta covers the final partial step; the release sample's delta is unused); paused frames count no time and move nothing. No physical input.

## Real time (`s13-fly-descent-open`, 17/17 on each stack)

| | Flight alone (`20261218T215034Z`) | Call of the Wild (`…215542Z`) |
|---|---|---|
| Expiry from 9 m, with a 1 s pause midway | 9.00 m at the removal to 0.032 m, 8.968 m in 2.942 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 2.982 s (expected 2.953 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 139 samples (32 before the removal, no frame gaps); nothing moved in the 25 paused frames; orders refused ("the Fly spell has ended: the character is drifting down to the ground"); the command shows the descent | 9.00 m at the removal to 0.070 m, 8.930 m in 2.930 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 2.970 s (expected 2.953 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 148 samples (35 before the removal, no frame gaps) |
| Expiry from 0.5 m (the lowest flight) | 0.50 m at the removal to 0.020 m, 0.480 m in 0.157 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 0.196 s (expected 0.164 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 42 samples (32 before the removal, no frame gaps): continuous through the last half metre, no stop and drop | 0.50 m at the removal to 0.059 m, 0.441 m in 0.145 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 0.185 s (expected 0.164 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 45 samples (35 before the removal, no frame gaps) |
| Dispel Magic (the Wizard's, forced dice) | die 1: failure, flight held; die 20: success; the rule seen on the bound effect each time; then 6.00 m at the removal to 0.025 m, 5.975 m in 1.960 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 1.983 s (expected 1.968 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 73 samples (17 before the removal, no frame gaps) | die 1: failure, flight held; die 20: success; 6.00 m at the removal to 0.030 m, 5.970 m in 1.958 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 1.995 s (expected 1.968 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 79 samples (18 before the removal, no frame gaps) |
| A recast while airborne | The old flight released free ("Other|released (no descent)"), on the ground; the command takes off on the new effect | The same |
| A second Wizard's Fly | Different casters; the flight on the first's effect released free (no descent, no transfer), on the ground; the command takes off on the second caster's effect | The same |
| Wings also on | The spell's expiry descends on the spell: 3.00 m at the removal to 0.086 m, 2.914 m in 0.956 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 0.996 s (expected 0.984 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 67 samples (34 before the removal, no frame gaps); the Wings stay on and take off after | The same |
| Controls during a descent | A move underway at the expiry stops at the removal (0.00 m after it); a new move is refused (1) and moves nothing; a direct height change and the ascend command are refused with the descent's reason; landed; then a 2.0 m walk | The same: 0.00 m after the removal |
| A Ctrl aim during a descent, no source left | Paused at 4.0 m: a fresh level aim stays up and shows "the Fly spell has ended: the character is drifting down to the ground"; its click is refused (0 committed, 1 refused), no leg, 0.00 m moved, no roll, no settlement; landed; a 2.0 m walk | The same |
| A Ctrl aim during a descent, Wings on | Paused at 4.0 m in the descent: a fresh level aim shows "the Fly spell has ended: the character is drifting down to the ground" and its click is refused (0 committed, 1 refused), no leg, 0.00 m moved, no roll; landed; then the Wings take off normally | The same |
| A loss of all actions | CantMove (movement only) leaves the flight up; Paralyzed on a live effect: released free to the ground ("LostAllActions|released (no descent)"), no descent, the same effect (no new spell); recovered, the command takes off on it again | The same |
| Another writer mid-descent | The harness writes the carrier (1.25 m): Flight never overwrites it, lets the flight go, and reports "released by another cause (released: ForeignWriter wrote 1.25; a write by another writer was observed (1.25))", not a landing; the harness undoes its own write; a walk | The same |

## Turn-based combat (`s13-fly-descent-turn-open`, 10/10 on each stack)

The game clock stands still during a turn and moves between turns; each frame still passes game time as a move does.

| | Flight alone (`20261218T214850Z`) | Call of the Wild (`…215341Z`) |
|---|---|---|
| A 10 m order dispelled mid-order on the flyer's turn | Ends at once: 0.00 m moved after the removal, no further leg; settled once ("walked=3.4221 route=8.0000 base=10.0000 extra=2.0000 charged=0.8282 arrivalWalk=0.0000 bends=0.0000 p=0.4141 v=0.4141 residual=0.0000"); remaining movement 4.326 s before the removal, 4.224 s at the settlement and after landing (nothing debited later); the standard action unchanged; the clock still | 0.00 m after the removal; settled once |
| Its descent, on that turn | 3.41 m at the removal to 0.047 m, 3.367 m in 1.105 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 1.141 s (expected 1.120 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 39 samples (3 before the removal, no frame gaps), the clock still | 3.39 m at the removal to 0.068 m, 3.320 m in 1.089 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 1.120 s (expected 1.111 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 41 samples (3 before the removal, no frame gaps) |
| Recast by the cast rule, to 3 m, the effect runs out between turns | 3.00 m at the removal to 0.008 m, 2.992 m in 0.982 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 1.022 s (expected 0.984 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 198 samples (169 before the removal, no frame gaps) | 3.00 m at the removal to 0.081 m, 2.919 m in 0.958 s of applied game time (3.048 m/s, each step within 0.0001 m of the rate times its preceding frame), contact in 0.998 s (expected 0.984 s), support 0.00 m and carrier 0 at release, drift 0.000 m, 90 samples (59 before the removal, no frame gaps) |
| The flyer's next turn | On the ground, no Fly command, the takeoff refused, the turn ends normally | The same |

## The pilot during a descent (Codex R1-F4)

The pilot's turn-end capture, its settlement and its queued landings skip a flight in the Fly spell's descent (`FlightPilot.OnTurnEnding`, `Settle`, `Tick`). This was reviewed in the source and is not observed natively in this round: the descent scenarios run with the pilot off, and the pilot cannot be switched on in combat.

## Regressions of the round-4 product change, on the same build

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s13-fly-play-open` | `20261218T220138Z`, 19/19 | `…221425Z`, 19/19 |
| `s13-fly-budget-pilot-open` | `20261218T220337Z`, 27/27 | `…221649Z`, 27/27 |
| `s07-travel-open` | `20261218T220729Z`, 16/16 | `…222123Z`, 16/16 |
| `s08-aim-steady-open` | `20261218T220910Z`, 12/12 | `…222325Z`, 12/12 |
| `s09-destinations-loss-open` | `20261218T221220Z`, 8/8 | `…222659Z`, 8/8 |
| `s03-hover-unload` | `20261218T221341Z`, 6/6 | `…222841Z`, 6/6 |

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
| `20261218T203947Z` | `s13-fly-descent-open` | Flight alone | `2c5ed2c` | 0/0 | no runtime result |
| `20261218T204254Z` | `s13-fly-descent-turn-open` | Flight alone | `2c5ed2c` | 9/10 | check failed: fly descent turn settlement: the ended order is settled once at its removal (one receipt, charged within its quote), nothing is debited after it,  |
| `20261218T213633Z` | `s13-fly-descent-open` | Flight alone | `f4b16e8` | 15/17 | check failed: fly descent aim: with the Wings still on, a fresh level Ctrl aim started and confirmed during the descent (the game paused) is refused with the de |
| `20261218T214144Z` | `s13-fly-descent-open` | Call of the Wild | `f4b16e8` | 15/17 | check failed: fly descent aim: with the Wings still on, a fresh level Ctrl aim started and confirmed during the descent (the game paused) is refused with the de |
| `20261218T220119Z` | `s13-fly-play-open` | Flight alone | `ae22874` | 0/0 | no runtime result |

Round 4's own runs found one fault of its own: on its first build (`f4b16e8`) the aim during a descent was cancelled outright instead of refused, so neither aim cell saw a refusal (15/17 on both stacks, kept above); the aim now stays up and its quote refuses it with the descent's reason (`ae22874`). The full matrix of the earlier rounds passed on round 3's build (`5fad418`) and, merged into Stage D, on `2c5ed2c`; round 4 reran the aim, pilot, command, travel and unload scenarios its change touches. Not covered: an unsafe or missing floor below 0.15 m and a takeover during a pending placement (none in the open area; source only); physical input and controller delivery; the pilot during a descent (source only); saves during a descent (Stage D).
