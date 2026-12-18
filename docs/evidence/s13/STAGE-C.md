# Sprint 13 · Stage C results: the spell's end in flight

Tested source `5fad418` (round 3), stacked on the final head of Stage B (`32fcfcb`, merged). The product DLL `78f619f6…`, harness `cd0e45ed…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 652 behavior tests, 7 build-input checks, 88 runtime-lab checks (89 at the head, with the Stage C verdict self-test). Both experimental options stay off. Machine-readable record: [STAGE-C.json](STAGE-C.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md) (When the spell ends in flight).

Round 3 corrects Codex's open R1-F2, R1-F6, R1-F9, R1-F11, R1-F12, R2-F1 and R2-F2 (round 2 verified R1-F1, F3, F4, F5, F7, F8 and F10). The branch head adds only Stage C's round-3 sanitized records as gate fixtures, the Stage C verdict self-test (set aside at the tested commit, whose fixtures predated round 3's fields) and these documents; the product, harness and verdicts are the tested ones.

Every run used the isolated game copy and the fast-start fixture, and each was restored with its lock and reservation released. A Wizard recruit learns, prepares and casts Fly through the game's own operations. Test setup, named where used: an effect's end time shortened (its expiry); the Wizard's own Dispel Magic with forced dice (1, then 20); in turn-based combat the game's Dispel Magic rule with no check; the game's Slowed, CantMove and Paralyzed conditions; the harness writing the carrier height as another writer would. Every descent is sampled each frame from before the removal through the release: frame, the game's frame delta, the game clock, position, the carrier, the owned height, the height above the support, the flight's serial, and the pause state. Durations are summed from those samples (paused frames count no time). No physical input.

## Real time (`s13-fly-descent-open`, 16/16 on each stack)

| | Flight alone (`20261218T184238Z`) | Call of the Wild (`…184719Z`) |
|---|---|---|
| Expiry from 9 m, with a 1 s pause midway | 9.00 m at the removal to 0.025 m, 8.975 m in 2.945 s of applied game time (3.048 m/s), contact in 2.979 s (expected 2.953 s), carrier 0 at release, drift 0.000 m, 148 samples (33 before the removal, no frame gaps); nothing moved in the 25 paused frames; orders refused ("the Fly spell has ended: the character is drifting down to the ground"); the command shows the descent | 9.00 m at the removal to 0.062 m, 8.938 m in 2.929 s of applied game time (3.052 m/s), contact in 2.963 s (expected 2.953 s), carrier 0 at release, drift 0.000 m, 150 samples (34 before the removal, no frame gaps) |
| Expiry from 0.5 m (the lowest flight) | 0.50 m at the removal to 0.076 m, 0.423 m in 0.142 s of applied game time (2.991 m/s), contact in 0.178 s (expected 0.164 s), carrier 0 at release, drift 0.000 m, 44 samples (34 before the removal, no frame gaps): continuous through the last half metre, no stop and drop | 0.50 m at the removal to 0.040 m, 0.460 m in 0.151 s of applied game time (3.048 m/s), contact in 0.177 s (expected 0.164 s), carrier 0 at release, drift 0.000 m, 43 samples (33 before the removal, no frame gaps) |
| Dispel Magic (the Wizard's, forced dice) | die 1: failure, flight held; die 20: success; the rule seen on the bound effect each time; then 6.00 m at the removal to 0.066 m, 5.934 m in 1.943 s of applied game time (3.053 m/s), contact in 1.983 s (expected 1.968 s), carrier 0 at release, drift 0.000 m, 76 samples (17 before the removal, no frame gaps) | die 1: failure, flight held; die 20: success; 6.00 m at the removal to 0.070 m, 5.930 m in 1.952 s of applied game time (3.038 m/s), contact in 1.982 s (expected 1.968 s), carrier 0 at release, drift 0.000 m, 77 samples (17 before the removal, no frame gaps) |
| A recast while airborne | The old flight released free ("Other|released (no descent)"), on the ground; the command takes off on the new effect | The same |
| A second Wizard's Fly | Different casters; the flight on the first's effect released free (no descent, no transfer), on the ground; the command takes off on the second caster's effect | The same |
| Wings also on | The spell's expiry descends on the spell: 3.00 m at the removal to 0.079 m, 2.921 m in 0.947 s of applied game time (3.084 m/s), contact in 0.987 s (expected 0.984 s), carrier 0 at release, drift 0.000 m, 66 samples (33 before the removal, no frame gaps); the Wings stay on and take off after | The same |
| Controls during a descent | A move underway at the expiry stops at the removal (0.00 m after it); a new move is refused (1) and moves nothing; a direct height change and the ascend command are refused with the descent's reason; landed; then a 2.0 m walk | The same: 0.00 m after the removal |
| A Ctrl aim during a descent, Wings on | Paused at 4.0 m in the descent: a fresh level aim shows "the Fly spell has ended: the character is drifting down to the ground" and its click is refused (0 committed, 1 refused), no leg, 0.00 m moved, no roll; landed; then the Wings take off normally | The same |
| A loss of all actions | CantMove (movement only) leaves the flight up; Paralyzed on a live effect: released free to the ground ("LostAllActions|released (no descent)"), no descent, the same effect (no new spell); recovered, the command takes off on it again | The same |
| Another writer mid-descent | The harness writes the carrier (1.25 m): Flight never overwrites it, lets the flight go, and reports "released by another cause", not a landing; the harness undoes its own write; a walk | The same |

## Turn-based combat (`s13-fly-descent-turn-open`, 10/10 on each stack)

The game clock stands still during a turn and moves between turns; each frame still passes game time as a move does.

| | Flight alone (`20261218T184107Z`) | Call of the Wild (`…184527Z`) |
|---|---|---|
| A 10 m order dispelled mid-order on the flyer's turn | Ends at once: 0.00 m moved after the removal, no further leg; settled once ("walked=3.0200 route=8.0000 base=10.0000 extra=2.0000 charged=0.7000 arrivalWalk=0.0000 bends=0.0000 p=0.3500 v=0.3500 residual=0.0000"); remaining movement 4.426 s before the removal, 4.311 s at the settlement and after landing (nothing debited later); the standard action unchanged; the clock still | 0.00 m after the removal; settled once |
| Its descent, on that turn | 3.35 m at the removal to 0.067 m, 3.283 m in 1.081 s of applied game time (3.037 m/s), contact in 1.121 s (expected 1.099 s), carrier 0 at release, drift 0.000 m, 40 samples (3 before the removal, no frame gaps), the clock still | 3.40 m at the removal to 0.028 m, 3.371 m in 1.107 s of applied game time (3.046 m/s), contact in 1.139 s (expected 1.115 s), carrier 0 at release, drift 0.000 m, 42 samples (3 before the removal, no frame gaps) |
| Recast by the cast rule, to 3 m, the effect runs out between turns | 3.00 m at the removal to 0.108 m, 2.892 m in 0.869 s of applied game time (3.329 m/s), contact in 0.909 s (expected 0.984 s), carrier 0 at release, drift 0.000 m, 107 samples (77 before the removal, no frame gaps) | 3.00 m at the removal to 0.090 m, 2.910 m in 0.875 s of applied game time (3.328 m/s), contact in 0.914 s (expected 0.984 s), carrier 0 at release, drift 0.000 m, 57 samples (27 before the removal, no frame gaps) |
| The flyer's next turn | On the ground, no Fly command, the takeoff refused, the turn ends normally | The same |

## The pilot during a descent (Codex R1-F4)

The pilot's turn-end capture, its settlement and its queued landings skip a flight in the Fly spell's descent (`FlightPilot.OnTurnEnding`, `Settle`, `Tick`). This was reviewed in the source and is not observed natively in this round: the descent scenarios run with the pilot off, and the pilot cannot be switched on in combat.

## The regression matrix on the same build

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s13-spell-inventory` | `20261218T185233Z`, 11/11 | `…191628Z`, 11/11 |
| `s13-spell-survey` | `20261218T185314Z`, 14/14 | `…191729Z`, 14/14 |
| `s13-spell-cast` | `20261218T185354Z`, 13/13 | `…191829Z`, 13/13 |
| `s13-learn-write` | `20261218T185445Z`, 12/12 | `…191941Z`, 12/12 |
| `s13-learn-read` | `20261218T185533Z`, 6/6 | `…192049Z`, 6/6 |
| `s13-learn-absent` | `20261218T185609Z`, 5/5 | `…192148Z`, 7/7 |
| `s13-learn-absent-write` | (Call of the Wild only) | `…192246Z`, 8/8 |
| `s13-learn-return` | (Call of the Wild only) | `…192347Z`, 6/6 |
| `s13-fly-play-open` | `20261218T185707Z`, 19/19 | `…192445Z`, 19/19 |
| `s13-fly-budget-open` | `20261218T185904Z`, 21/21 | `…192704Z`, 21/21 |
| `s13-fly-budget-pilot-open` | `20261218T190201Z`, 27/27 | `…193029Z`, 27/27 |
| `s07-travel-open` | `20261218T190557Z`, 16/16 | `…193445Z`, 16/16 |
| `s13-fly-unrequested-open` | (Call of the Wild only) | `…193643Z`, 7/7 |
| `s12-late-write` | `20261218T190731Z`, 20/20 | `…193815Z`, 20/20 |
| `s03-hover-unload` | `20261218T190820Z`, 6/6 | `…193929Z`, 6/6 |
| `s07-budget-open` | `20261218T190904Z`, 11/11 | `…194034Z`, 11/11 |
| `s08-aim-steady-open` | `20261218T191210Z`, 12/12 | `…194404Z`, 12/12 |
| `s09-destinations-loss-open` | `20261218T191510Z`, 8/8 | `…194733Z`, 8/8 |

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

Round 2's own corrections were found by these runs: the descent stopped at the floor's clearance before contact (now contact); the dispel's forced die was cleared before the spell resolved; a paused game still advanced the descent (now none); the paused frames' reported delta was counted (now not); the helpless check sat only on the command-time source check (now also per frame); a verdict variable shadowed its parameter (PowerShell names are not case-sensitive). Round 3: the aim admission refuses during a descent; contact only within 0.15 m of the support and landing only after a confirmed placement; each frame's delta aligned with the drop it produced; the harness claims and restores only its own temporary changes. Not covered: an unsafe or missing floor below 0.5 m (none in the open area) and a takeover during a pending placement (source only); physical input and controller delivery; the pilot during a descent (source only); saves during a descent (Stage D).
