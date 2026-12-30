# Sprint 22 · finish the party controls · evidence

Draft PR #51 on `claude/flight-s22-party`, stacked on Sprint 21's draft (#50, `claude/flight-s21-recovery`). Version 0.1.6 and
the defaults unchanged (the owner's launch instruction keeps the existing version). Native runs: the isolated DESKTOP lab, fixture
`FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks` (sha256 `4735a069…f4d7`), Flight alone (FA) and the pinned Call of the Wild
1.14.4c-2.1 (CotW); each block's gate, both no-launch preflights and the provider pin are in [`RECEIPTS.md`](RECEIPTS.md).
Sanitized per-run records are in [`records/`](records/). Readings are kept apart as before (harness assertion, guarded verdict,
observed behaviour); inputs are injected; physical mouse and controller input are not tested.

This checkpoint is a partial S22: one product correction (formation and other Flight moves arriving within their own approach
radius, Codex R1-F6), D3's verifier and site, and D1's Shift diagnostic. One lab reading is added to the product
(`FlightApi.LegSlotOf`, the formation slot a unit's order holds).

## Product change (against Sprint 21's head)

| File | Change |
|---|---|
| `Core/Trajectory.cs` | `NativeArrivalMetres` (0.3 m): the approach radius Flight issues its native moves with, and how far from its point a move the game ended on its own still arrived. |
| `Native/FlightAim.cs` | Flight's leg moves use it as their approach radius (unchanged value); a route point and the end count as reached when the game itself finished the move without failing it within it (Codex R2-F1: the still-frame fallback for an unfinished move and a failed move keep 0.15 m; a planned landing's wider approach keeps its own radius; the corner credit uses the same radius) (nothing else run for the unit; the connector check still keeps a stop short of a corner from cutting across it); the glide's final correction uses the same radius, still bounded to 25 cm of height and charged as before. Corner crediting keeps 0.15 m. |

Offline: `TrajectoryTests.AFormationEndInsideTheMovesApproachRadiusCompletesTheClimb` (the s22-3 case reaches 2.65 m by a bounded
change; the 0.15 m rule left it short; a flyer 30 cm behind still gets no catch-up). Gate 923/7/116.

## Old results (s22-base, on S21's head `26a9a1eb`)

| Scenario | FA | CotW |
|---|---|---|
| `s16-teleport-open` | every check passes (`213156Z`) | every check but Shift (`213742Z`): the probes' pointer met no click handler at all, so no floor point was found for the cast |
| `s18-formation-open` (Thorn River Camp) | off, off-held, on, on-held fail; side, stop-one, replace-one and take pass (`213402Z`) | the same (`214011Z`) |

At the camp the failing cells' legs were cancelled at the camp's dialogue cutscene ("cancelled: stopped"; the S18 carried-forward
note); that run is kept as the interruption's control (KressleDialogue is not suppressed).

## D3 · formation on a clear site (`s22-formation-open`)

The same cells, with Sprint 19's site rules (the camp last, the combat footprint): Nettles Crossing on both stacks.

**The verifier's stale expectation (s22-1, `220609Z`).** Every member reached its slot after the redirect within 0.5 m, but the
outbound verdict required each member's single dispatch before the pause to go straight to its slot. A flyer's order is issued
by Flight segment by segment along its route: the Wings flyer's first segment ended at (-5.000, 15.000), 5.19 m from its slot,
while its order held that very slot. The verdict now judges a flyer by the slot its order holds at the pause (`LegSlotOf`) and its
dispatches being Flight's own route, a walker by its one native move to its slot (`FormationRules.OutboundMiss`, linked into the
tests), and fails a stationary member, a stale command, an early stop, a wrong slot, a foreign move and a wrong outgoing heading
(`FormationRulesTests`). In s22-2 every member's outbound reading passes except one stationary member in `on-side` (FA).

**Open: the ordered height on uneven ground.** In s22-2 the remaining failing term is the Wings flyer's final height: 2.616 m
(FA, four cells) and 2.537 m (CotW `off-held`) against the 2.65 m ordered, while the Fly recipient reaches 2.650 m and CotW's off,
on and on-held cells pass. Flight's glide ties the climb to the course's confirmed progress and, by the owner amendment of
2026-12-14 (F2), a flight that ends short of its course's end keeps the height it reached and says so ("the height reached
stands"). The cells' exact-height term matched the camp's flat ground; on Nettles Crossing it meets that designed outcome. This
is not loosened here.

**Traced in s22-3 (`224915Z` FA, `225313Z` CotW): a product gap.** Each short height comes with Flight's own report "the move was
interrupted; the rest of the flight was not made (the height reached stands) (move Interrupt, 0.15–0.18 m from the point)". Flight
issues its formation moves as `UnitMoveTo(…, 0.3f)` (a 0.3 m approach radius) but counts a finished move as an arrival only within
the leg's `ArrivalRadius` of 0.15 m (set from arrivals of 0.004–0.05 m in Sprint 9), and the glide's arrival correction has its own
radius. On Nettles Crossing's crowded, uneven slots the game finishes the Wings flyer's move 0.15–0.18 m from its point, inside the
move's own approach radius, with no other command; Flight then abandons the rest of the diagonal climb. The Fly recipient's moves
end closer and reach 2.65 m. A correct repair touches move completion and the glide's accounting together (which radius counts as
arrival, the final correction, the charge); it was proposed for review in round 1, and made after it (Codex R1-F6, above).

**After the correction (s22-4 `232545Z` FA, `232942Z` CotW; s22-5 `000008Z` FA, `000354Z` CotW).** The four ordinary cells (off,
off-held, on, on-held) pass on both stacks with the Wings flyer at 2.650 m. With the resumed order judged like the outbound (every
dispatch Flight's own route, the last at its slot; s22-4 showed one flyer's side redirect in three segments), off-side passes too:
8 of 11 formation checks pass on both stacks in s22-5. Still failing: on-side, where the Wings flyer's outbound was never dispatched
(no move, travel 0, three orders committed of four; the reason is not yet read), and stop-one and replace-one with destination
controls on. Regressions on the corrected product: `s16-passage-turn-off` passes every check (an order through the doorway charged
what it was quoted); `s09-destinations-open` fails the same nine checks on the candidate and on S21's head (`s22-4base`), a
pre-existing state; the camp's `s18-formation-open` shows the cutscene interruption as before.

## D1 · Shift (diagnostic)

The Teleportation school Shift on CotW is granted as a fact in this cell, which the mission counts as a diagnostic only (the real
class grant is the next probe: a disposable Teleportation-school progression). The camera is now brought over the flyer before
the probes; s22-1 still found no click handler under them (`221004Z`). The controller height targeting and the cast lifecycle of
D1, D2's controller observations and D4's visual polish are not exercised in this checkpoint.

## Runs

| Block | Commit | Product DLL | Runs | Result |
|---|---|---|---|---|
| s22-base | `26a9a1e` (S21) | S21 | FA `213156Z`, `213402Z`; CotW `213742Z`, `214011Z` | the old results above |
| s22-1 | site and camera | S21 + reading | FA `220609Z`; CotW `221004Z`, `221234Z` | Nettles Crossing; the outbound segment expectation found; Shift still without a handler |
| s22-2 | `c020373` | | FA `223540Z`, CotW `223924Z` | the outbound verdict passes but for one stationary member; the height term open |
| s22-3 | diagnostics | | FA `224915Z`, CotW `225313Z` | the short heights traced to the 0.15 m arrival radius against the moves' 0.3 m approach radius (Flight's own reports); CotW off-held and on-held pass |
| s22-4 | `7762fdc` (R1-F6) | corrected | FA `232545Z`, CotW `232942Z`, regressions FA `233350Z` (camp), `233735Z` (s09), passage-turn-off | the four ordinary cells pass on both stacks at 2.650 m; regressions as above |
| s22-4base | `24bbb26` (S21) | S21 | FA s09-destinations-open, s16-passage-turn-off | the base comparison: the same nine s09 failures; passage-turn-off passes |
| s22-5 | resumed rule | corrected | FA `000008Z`, CotW `000354Z` | 8 of 11 formation checks pass on both stacks |
| s22-6 | R2 (AcceptRadius) | corrected | FA `003733Z`, CotW `004130Z`, passage-turn-off FA `004531Z` | the wider radius only for a move the game finished without failing, corner credit by the same radius: every height exact (2.650 m for both flyers in every cell on both stacks, on-side included); 8 of 11 formation checks pass on both stacks; passage-turn-off passes every check |
