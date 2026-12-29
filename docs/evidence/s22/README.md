# Sprint 22 · finish the party controls · evidence

Draft PR #51 on `claude/flight-s22-party`, stacked on Sprint 21's draft (#50, `claude/flight-s21-recovery`). Version 0.1.6 and
the defaults unchanged (the owner's launch instruction keeps the existing version). Native runs: the isolated DESKTOP lab, fixture
`FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks` (sha256 `4735a069…f4d7`), Flight alone (FA) and the pinned Call of the Wild
1.14.4c-2.1 (CotW); each block's gate, both no-launch preflights and the provider pin are in [`RECEIPTS.md`](RECEIPTS.md).
Sanitized per-run records are in [`records/`](records/). Readings are kept apart as before (harness assertion, guarded verdict,
observed behaviour); inputs are injected; physical mouse and controller input are not tested.

This checkpoint is a partial S22: D3's verifier and site, and D1's Shift diagnostic. No product behaviour changes; one lab reading
is added to the product (`FlightApi.LegSlotOf`, the formation slot a unit's order holds).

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
arrival, the final correction, the charge); it is proposed for review, not made in this checkpoint.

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
