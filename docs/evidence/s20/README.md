# Sprint 20 · fly through rooms and leave with the party · evidence

Draft PR #49 on `claude/flight-s20-passage`, stacked on Sprint 19's draft (#48, `claude/flight-s19-combat`, merged in at
`1d707a7d`). Version 0.1.6 and the defaults unchanged (spell flight, experimental destinations and the maneuverability pilot
off); R29 (b), Q4 (b) and the save protections unchanged in this checkpoint. Native runs: the isolated DESKTOP lab, fixture
`FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks` (sha256 `4735a069…f4d7`), Flight alone (FA) and Call of the Wild
1.14.4c-2.1 (CotW), through the guarded launcher after the exact-commit gate and the no-launch preflight on both stacks. Run
folders, logs and saves stay private; sanitized per-run records are in [`records/`](records/).

**Version.** The mission text says to keep 0.1.5; the owner released 0.1.6 (#47, main `9b5cb3c`) after the packet was written,
and the owner's launch instruction for this program says to "preserve the existing project safeguards, version and
experimental defaults". The existing version is 0.1.6; it is kept, and nothing here changes it (Codex R1-F14).

**Provenance per block.** Each block: the run worktree detached at the commit, the exact-commit `scripts/Test.ps1` gate
(s20-1/2: 910/7/115, s20-3..6: 913/7/115, s20-7/8: 915/7/115, all passed), the protected no-launch preflight
(`Test-NativePreflight.ps1 -WhatIf`) passing on Flight alone and with Call of the Wild, then the harness build and the guarded
runs. Call of the Wild is the pinned 1.14.4c-2.1 (its assembly and settings hashes are checked by the launcher's roster rule
and recorded in each CotW run's summary).

Readings are kept apart as in Sprint 19: the **harness assertion** (pass, fail, or not shown when its precondition was not
met), the **guarded verdict** (the launcher's outcome, which is *failed* for any run with a check not shown), and the
**observed behaviour** (the recorded readings). Plain clicks go through the game's pointer (hover, press, release; injected
input); the exit is clicked on its map overtip through the game's UI event system (an injected UI event, below); Ctrl motion
and route answers for the returns are injected as in `s18-walk-owner-open`. Physical mouse and controller input are not
tested.

## What the player gets

- A plain turn-based click beyond a doorway or arch, with the pilot and destination controls off, is the game's own walk.
  Where the opening is too low for the flyer's height, Flight holds that walk once while the flyer descends (or lands where
  no hover fits) and the same walk goes on through; it stays the player's walk, so a Ctrl return during it, Stop and other
  units' commands behave as on open ground. Where the opening clears the height, nothing is held.
- Leaving by an outdoor exit with flyers in the party: the flyers now actually reach the minimum hover while the party
  converges on the exit. Before, each exit descent was ended within two frames by the rule that stops a height change once
  something moves the flyer sideways, and re-issued every tick, so the flyers sank only asymptotically.
- The combat log line for such a hold now names the movement Flight charges for the descent or landing in turn-based combat
  ("Flight Tester descends to 1.25 m to pass the low passage (1.3 ft of movement for the descent)."); the walk is the game's
  own and charged by it. Out of combat the line is as in 0.1.6.

## Product change (against Sprint 19's head)

| File | Change |
|---|---|
| `Core/PassageNotice.cs` (new) | The low-passage log line: descent or landing, any stop short and where, and the movement charged. |
| `Native/FlightAim.cs` (`HoldFor`), `Native/VerticalOrders.cs` (`BindSettled`) | The line is written once Flight's descent or landing for the hold settles, from the order's own outcome and charge (Codex R1-F1: the pending result's receipt was empty, so round 1's line never named a cost natively). |
| `Core/VerticalAnchor.cs` (new) | When sideways movement ends a height change: past 5 cm, except for a descent following the game's walk to an exit, which may move by a walk's step per tick (twice the speed over the tick plus 10 cm). |
| `Native/VerticalOrders.cs`, `Native/FlightAim.cs` (`ExitGatherPostfix`) | A descent (or landing) the exit gather starts records that unit's own transition walk of that exit (Codex R1-F2); it follows only while that command is unfinished on the unit, by walk steps only; once the walk is over, the 5 cm rule applies from where the flyer stands. |
| `docs/CONTROLS.md` | The low-openings paragraph says the log names the cost in turn-based combat. |

Offline: `PassageNoticeTests` (descent with its charge, a landing due later and charged, free out of combat in the 0.1.6
wording); `VerticalAnchorTests` (an ordinary height change ends just past 5 cm and at the walk's 7 cm per-tick drift; an exit
descent follows a 7 cm drift and a 12 m walk).

## B1 · the walk through the threshold (`s20-passage`)

Each cell is a turn-based fight of its own: a Wings flyer alone selected, the pilot and destination controls off, its own turn,
the pointer on empty floor (the game's hit test returns `ClickGroundHandler`) beyond the opening.

**Tavern doorway (TV5 → doorway → TV6).** TV3 is an estimated point; s20-1 showed the walk crossing about 1 m beside it, so the
opening and the wall are measured (horizontal rays every 10 cm across ±3 m at 1 m height, from both sides; the open run nearest
the estimate is the opening, the crossing plane midway between the wall faces, and an upward ray gives the lintel). From the
room's indoor limit (1.1 m; 1.2–1.6 m are refused as unverified indoors):

| Start | Observed |
|---|---|
| 2.2 m before the estimated TV3 (s20-1 `20261229T161412Z`) | the path ran along the jamb; Flight found no clearance at any hover and landed at once on the near side ("lands to walk through the low passage"); the same game walk went on through to the clicked point; Flight stopped tracking it when the flight ended (as designed); a fresh takeoff was accepted |
| 2.2 m before the measured opening's centre (s20-2 onward) | no hold: the same walk went through at 1.1 m, its positions entry side → inside the opening (lateral 0.82 m of a 1.1 m half-width) → exit side, ending on the clicked point; a fresh order accepted |

So from the indoor limit this doorway needs a landing only for a path along the jamb; the check accepts one hold where one
happens or none at an unchanged height, and requires the ordered crossing, the end within 0.6 m and the fresh order.

**Vordakai's arch from 2.5 m (South → North).** A lower hover fits under the arch, so the walk is held for a descent and
goes on airborne. This is the cell Sprint 18 could not reach (s18-p1a, s18-p1b: the arch's fight never reached the flyer's
turn by the walk's click). The materially new setup: the surprise window settled before the opponent appears and before the
fight (as the tavern fights of `s16-passage-turn`), the flyer's second turn taken, the turn required to stay the flyer's for a
second before the click, and (from s20-4) the flyer required to be directly controllable in the game's default mode before
each fight. Observed in s20-3 FA (`20261229T164522Z`, every passage check passing):

- (s20-9 CotW `193652Z` passes every passage check, so the arch walk is shown on both stacks.)
- The walk: one player's move from the click to the end, held once for a descent (2.50 → 1.08 m, no landing), tracked by
  Flight as that walk and current at every walking reading up to the exit side, ordered south / under / north, lower under
  the arch than at the start, ending on the clicked point; a fresh order accepted.
- The Ctrl return during the walk going on after the descent (s18-walk-owner's native samples, delayed route answers): in
  time and late, both passing their existing native checks.
- Stop during the continuing walk ends it there; Flight no longer tracks it; nothing more is carried out; a new order is
  taken. Another party member's command during the walk leaves it the flyer's, tracked, carried on to the clicked point.

**Not shown or open in B1.** A genuine gamepad stick aim and Confirm through the doorway (`s17-pad-passage` exists; not
re-run with the ordered crossing); a second ordinary click during the arch walk (shown on open ground in s18, not here); a
real accepted replacement of the walk (the game ignores a second plain click in turn-based combat, s18); the arch's raised
floor clearance and final cost are covered by `s16-indoor`'s arch cell, not re-run.

## B2 · the room

The existing headroom label, clamp and refusals (Sprint 16's `s16-indoor` indoor cap, `s16-passage-turn`) are unchanged.
New: the low-passage combat log line names Flight's charge (above). The "land on the near side and continue on the ground"
outcome is observed natively in s20-1 (tavern, jamb path): one landing, the same walk through, the flyer stays grounded.

## B3 · leaving by the game's exit (`s16-gather-open`)

The old result (s20-1 `20261229T161622Z`, as every pass since Sprint 16): the world pointer finds only ground at the exit, so
the harness fell back to a scripted start, which began no walk. The game clicks an exit on its map overtip
(`AreaTransitionController.OnClick` → `StartAreaTransition`). The harness now raycasts the game's UI at the overtip's own
screen point and, when this exit's overtip is the topmost hit, executes the click on it through the UI event system as the
input module does. In s20-2 (`20261229T163456Z`) that click started the game's `UnitAreaTransition` walk for all three
members (two Wings flyers at 1.32 m and 0.96 m and a walker), and the cancelled-exit cell passed.

The exit lay in the fog of war from the 14 m start (s20-5: the overtip's own state read fog, not visible, alpha 0), so its
icon was hidden, as it would be for a player. The harness now walks the party toward the exit in 2 m group moves until the
icon shows, stopping at least 8 m away (s20-6: shown after one step, at 12.6 m). Then the click started the transition walks
for all three members and the area changed once (`changedArea` in s20-6 on both stacks).

**Product defect found and corrected.** In s20-6 the flyers sank only asymptotically while converging (A 1.27 → 0.52 m over
8 m; 123 and 99 exit descents counted in one exit) and never both reached the minimum hover farther than 6.5 m from the exit.
The player log shows 163 vertical orders ended "moved … sideways": a height change ends once the flyer is moved 5 cm from where
it began, and the exit gather lets the game's walk continue during its descent. The descent the gather starts now follows its
walk (`Core.VerticalAnchor`); other height changes keep the rule.

The precondition of the ordinary and cancelled cells is a move clear of obstacles: on CotW a pine (layer 14, outside the ground
mask the site search uses) stood on a member's formation line and Flight's low-passage rule landed that flyer (correctly). A
low-passage hold during those moves leaves the cell not shown, recorded; widening the site search to that layer chose a start
where the second flyer could not take off (s20-4).

Also found: the scripted re-placement of airborne flyers between cells left Flight unable to verify their floor ("cannot verify
the supporting floor here") and the climbs back were refused; the flyers now land before being placed again. This reproduces
Sprint 19's open observation (`20261229T085221Z`) as a harness-relocation effect.

## B4 · saving on the grounded part

Flight's save guard (`FlightPersistence.Preflight`) steps aside when no unit is airborne, so a save during the grounded walk
is the game's own; Flight's static walk and passage state is not serialized. Round 1 did not deliver B4. The trial for it is
now prepared and, as the mission requires for a change to the save protections, is submitted for review before any run uses
it:

- **Writer `s20-save-walk-write`** (new producer, slot `FLIGHT_S20_WALK`): a Wings flyer at the tavern's indoor limit flies the
  s20-1 jamb path toward the back room with destination controls off; it must be landed by Flight for the passage (one
  landing), walking on in the same move, nobody airborne, the hold still listed; then one manual save. The request's snapshot
  rule for this producer only: grounded, on its floor, view and entity together, carrier at 0, **moving** (the at-rest rule
  of every other save is unchanged); no one may take off before the archive settles (custody, recorded); the archive must hold
  **no** `kmflight.resume` member.
- **Reader `s20-save-walk-read`** (fresh process, fixed pairing): grounded with nothing resuming (no owned height, no Flight
  legs, no unfinished command, no hold, no tracked walk, not moving, out of combat), unchanged for two seconds, then a 2 m
  ground move and a takeoff.
- **Transfer rule:** the loaded position must lie within 0.1 m of the walked segment between the writer's snapshot before
  the request and its snapshot after the archive settled, with the same unit, area, scene and surface, grounded; the exact
  5 cm rule stays for every other pair. The writer's settled snapshot travels with the transfer (`savedAfter`).
- **Verifier and self-tests:** `Get-S20SaveProblems` (writer: the landing, the same move, moving, nobody owned, no airborne
  frame, the archive name; reader: nothing resumed, the snapshots, the move and takeoff); negative self-tests for each
  field, the pairing (another writer, a reused writer) and the position rule (off the segment, past its end, airborne, another
  area, no settled snapshot).

Not covered by this trial: the hovering second member as a control (with one flyer owned, Flight's own capture rules decide),
and the next idle save in the same process.

## Runs

| Block | Commit | Product DLL | Runs | Result |
|---|---|---|---|---|
| s20-1 | `95cc845` | `d891f1af` | FA `161412Z`, `161622Z` | tavern landed on the jamb path; gather old result |
| s20-2 | `7ebc9c2` | `d891f1af` | FA `163046Z`, `163456Z` | arch walk, Stop, other unit pass (new setup reaches the turn); reversals missed (harness read the hold after the click); overtip click starts the exit |
| s20-3 | `106d1e2` | `e72f4735` | FA `164522Z` (all pass), `164927Z`; CotW `165120Z`, `165528Z` | FA passage passes; CotW first arch fight lost the turn and cascaded; gather exit cells not shown (overtip not hit) |
| s20-4 | `a20c977` | `e72f4735` | FA `170509Z`, `170904Z`; CotW `171023Z`, `171434Z` | arch window without control on both stacks; gather site moved by a lane rule, setup failed |
| s20-5 | `88daeed` | `e72f4735` | FA `172246Z` (passage all pass), `172914Z`; CotW `173107Z`, `173749Z` | FA passage passes; CotW all but the first arch setup (the turn taken by the ally within the held second); gather ordinary passes on both stacks; exit cells not shown: the exit lay in the fog of war, its overtip hidden |
| s20-6 | `f4273f5` | `e72f4735` | FA `174616Z`, `175006Z`; CotW `175204Z`, `175632Z` | tavern, Stop, other unit and the late return pass on both stacks; the first arch fight and the in-time setup lost the turn on both; the exit clicked on its overtip after one approach step, transitions started, area changed; carried failed on the asymptotic descent (the product defect above) |
| s20-7 | `1df4343` | `4c877b6e` | FA `180617Z`, `181052Z`; CotW `181245Z`, `181741Z` | the exit descents follow the walk: two descents, both flyers at the minimum hover more than 12 m out, the area changed once; CotW's carried exit passes (the first time since Sprint 16); FA's failed only the harness's walk test (A's transition ended with Success inside its 4 m approach radius of its slot, now judged by its result); at the arch the settling fight and the next lost the turn, the four later fights passed on both stacks |
| s20-8 | `75803cc` | `4c877b6e` | FA `182646Z`, `183254Z`; CotW `183449Z`, `184108Z` | **gather: every cell passes on FA** (ordinary, cancelled, carried: two descents, both flyers at 0.5 m 12.2 m out, both walks ended with Success, one area change); CotW: carried and cancelled pass, ordinary not shown (a passage hold); passage: tavern, both returns, Stop and other unit pass on both stacks; the settling fight and the arch walk lost the turn on both, after a 90 s paused settle (so not time since load) |
| s20-9 | `14cafe4` | `04633b83` | FA `192756Z`, `193457Z`; CotW `193652Z` (**passage: every check passes**, the arch walk on CotW the first time), `194401Z` | the round-1 corrections: the tavern landing case passes on both stacks; FA passage all but the arch setup; the combat log names the settled charge natively (4.7 ft for the 1.42 m descent, 3.6 ft for the landing); carried read every member after the transition interrupted their walks (harness, corrected) |
| s20-10 | `bd4678a` | `04633b83` | FA `195250Z`, CotW `195441Z` | ordinary and cancelled pass on both stacks; carried: one member per stack read farther than 6 m from a 0.2 s sample (corrected to every frame) |
| s20-11 | `1b9d401` | `04633b83` | FA `200246Z`, CotW `200441Z` | **carried passes on both stacks** with every member observed (finished in success or walking within 6 m at the change), two descents, each flyer low more than 11.8 m out, one area change; FA ordinary and cancelled pass, CotW cancelled passes and ordinary is not shown (a passage hold); the verdict fails only by the world-map teardown observation |

Every run released its reservation, reported no leak and left the owner profile unchanged.

**Guarded verdicts.** Every s20-passage run's verdict is failed except s20-3 FA and s20-5 FA, which passed (the others have
the arch setup missed). Every gather run's verdict is failed: until s20-7 by its failed or unshown cells; in s20-7 and s20-8
by "teardown did not leave the unit grounded and released". That teardown reading fails because the party is on the world
map after the carried exit and the teardown's observation of the unit throws (a null reference: no unit views there); Flight's
own events show both flyers released on the area unload at altitude 0 (`released … (AreaUnloading)`). The teardown has no
reading for a run that ends on the world map; it is a harness limitation, not shown as a product result.

**The arch walk on CotW and the first fights.** The arch walk cell passed on FA in s20-3 and s20-5 and was never reached on
CotW: the first fight at the arch, and in s20-6..s20-8 the second too, lost the flyer's turn before the click (no unit acting,
the ally, or the opponent taking it), while the later fights at the arch held it in every run but one. Neither a 90 s paused
settle nor a settling fight changed that, so the cause is not time since load; it is open. The cells after it (both returns,
Stop, another unit) pass on both stacks in s20-5..s20-8.
