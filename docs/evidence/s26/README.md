# Sprint 26 · Height counts for Glitterdust · evidence

Draft PR #55 on `claude/flight-s26-effects`, stacked on Sprint 25's draft (#54, `claude/flight-s25-overland` at `5633b00b`).
Version 0.1.6 and the defaults unchanged. Native runs: the isolated DESKTOP lab, fixture
`FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`, Flight alone (FA) and the pinned Call of the Wild 1.14.4c-2.1 (CotW);
each block's gate, both no-launch preflights and the provider pin are in [`RECEIPTS.md`](RECEIPTS.md). Sanitized per-run records
are in [`records/`](records/). Inputs: a Wizard 3 with the base game's Glitterdust (`ce7dad2b…`) prepared through the native
level-up, the native ability handler's target for a point (or a unit view), an injected cast command, and the flyer's height set
through Flight's own call; physical input and the rendered decal are not tested (the highlight is read through the same
`AbilityData.WouldCurrentlyTarget` the game's decal uses).

## H1 · the installed game first (s26-0)

`s15-dust-open` on Sprint 25's head (`5633b00b`, no change; FA `112848Z`, CotW `113206Z`, both passing). Two Medium bodies
(corpulence 0.5, eye 1 m above the feet): the flyer A and a grounded control B. The engine previews and dusts every body in every
case, including A in the overhead case: 3.5 m straight above the point, where its range test (vertical differences up to 1.5 m
ignored, above that the larger of the horizontal distance and half the vertical) gives 1.75 m. A true 10 ft (3.048 m) spread does
not reach A's space there under any body convention. Every other case agrees with the spread once a body is the space it occupies.

Correction (Codex R1-F6): in the raised case the handler gives a **point at A's feet** (chosen, context target and resolved centre
at A's feet height; `originUnit` and `anchorUnit` false in every record), not A's eye and not a unit anchor; no unit-eye anchor is
exercised in this draft.

## H2 · one shape

A sphere of the spell's radius around the effect's centre (the anchor unit's eye or the point, as the engine selects); a body is
the vertical segment from its feet to its eye with its corpulence as radius, inside when the nearest point of that space is within
the radius (`Core/SpreadShape.cs`). With a point body it gives the mission's reference cases: (2 across, 2 up) inside, (2, 2.5) and
(0, 3.5) outside, a 2.300 m section at an offset of 2 m (`SpreadShapeTests`). Open space only: walls, floors and corner paths
remain the engine's line-of-sight test, which this does not replace.

## H3 · the smallest fix

`Native/SpreadGuard.cs`: two postfixes, on `AbilityTargetsAround.Select` (the units the cast affects) and on
`AbilityData.WouldCurrentlyTarget` (the highlight while aiming), remove only a **Glitterdust** target that Flight holds
**airborne** and whose space lies outside the spread. Grounded bodies, units Flight does not hold, other spells, line of sight,
conditions, saves and resources stay the engine's (no-flyer parity is exact). Installed and removed like the ground hazard guard;
unload is refused until it is removed.

## Membership before and after

| Case (centre) | Body | Offset (across, up) | Engine range | Before: preview / cast (s26-0) | After: preview / cast (s26-1) | Spread |
|---|---|---|---|---|---|---|
| floor (2 m beside A) | A at 0 m | 2.00, 0.00 | 2.00 | yes / yes | yes / yes | inside |
| | B grounded | 0.50, −0.02 | 0.50 | yes / yes | yes / yes | inside |
| low | A at 2 m | 2.00, 2.00 | 2.00 | yes / yes | yes / yes | inside |
| high | A at 2.5 m | 2.00, 2.50 | 2.00 | yes / yes | yes / yes | inside (its body reaches in) |
| **overhead** (under A) | **A at 3.5 m** | **0.00, 3.50** | **1.75** | **yes / yes** | **no / no** | **outside** |
| | B grounded | 1.50, −0.02 | 1.50 | yes / yes | yes / yes | inside |
| raised (a point at A's feet) | A at 3.5 m | 0.00, 0.00 | 0.00 | yes / yes | yes / yes | inside |
| | B grounded | 1.50, −3.52 | 1.76 | yes / yes | yes / yes | inside (its eye within the spread) |

B in the low and high cases and both stacks' rows are identical (FA `115501Z`, CotW `120100Z`; s26-1 on `17bce6e6`). Dust,
blindness saves and buffs on the included bodies stay native (recorded per cast in the records).

`s26-dust-open` checks per cast that the preview equals the cast's selection for every body and that an airborne body is inside
exactly when its space meets the spread (the harness's own computation from the recorded bodies and centre); `Get-SpreadProblems`
re-verifies each cast and requires the overhead flyer excluded from preview and cast. The Wings regression `s16-realtime-open` passes
on both stacks in the same block (FA `115819Z`, CotW `120435Z`).

## Round 1 corrections (Codex)

| Finding | Correction |
|---|---|
| R1-F2 | Under a centre in mid-air (no floor within the engine's 1.5 m vertical tolerance below it, by the engine's ground raycast; only a point on a flyer gives that) every recipient is judged by the space it occupies, grounded ones included; a centre on the floor keeps the engine's answer for grounded bodies. The harness and the verifier judge a grounded body under a centre more than 1.5 m above its feet. |
| R1-F4 | Removal is confirmed only when neither owned postfix remains, each target unpatched on its own; readiness needs both; a partial installation is undone, and the postfixes act only while the guard is ready. |
| R1-F5 | The S26 verdict runs the S15 prerequisites (subjects, heights, origins, selector observations, the grounded hit) and then `Get-SpreadProblems`: both subjects in order, the application equal to the selection, every recipient dusted, blindness exactly with its own failed save, the shape for every judged body, the overhead flyer excluded; the harness check also requires the application, the dust and the blindness-by-save; PowerShell replay tests reject each contradiction. |
| R1-F6 | The raised case's centre corrected above (a point at A's feet). |
| R1-F10 | The version: the mission text says keep 0.1.5; the owner released 0.1.6 (#47) after the packet was written and the launch instruction is to keep the existing version and defaults, so this draft keeps 0.1.6 unchanged. No owner amendment through the controller exists for this; the conflict is recorded here for the owner. |

s26-2 (`082aa2e3`; FA `124528Z`, CotW `124846Z`) passes every check with verdicts passed under the corrected guard and the
strengthened verdict (the S15 prerequisites, the application, dust and blindness by save, the shape for judged bodies): the same
membership as s26-1; in the raised case the grounded B is now judged by its space under the mid-air centre and stays inside.

## Round 2 corrections (Codex)

| Finding | Correction |
|---|---|
| R2-F1 | The guard filters only while Flight is active; the mid-air branch also needs a flyer Flight holds. |
| R1-F2 | A centre counts as in mid-air more than 0.25 m above the floor below it (the s26 floor centres sit 0.00-0.02 m above it, the raised one 3.50 m), so a low flyer's point is judged too; the harness and the verifier use the same threshold. |
| R1-F4 | A failed installation is always recorded (removal uncertain, retried on unload), even when its rollback throws. |
| R1-F5 | The verifier binds each case's centre and the flyer's height (beside A on the floor, under A on the floor, at A's feet), rejects any save, effect or blindness on an excluded body and reconciles the buff events with the recipients and their saves; replay negatives for each; the real s26-1, s26-2 and s26-3 records replay clean. |

s26-3 (`0f99c7dc`; FA `131826Z`, CotW `132141Z`) passes every check with verdicts passed and the same membership.

## Status (parked for the owner)

After two review rounds the round 1 and 2 defects are corrected (the round 2 corrections not yet reviewed); R1-F6 is accepted. What
remains is H1-H3 scope not delivered in this draft: the height gesture and visible slices (R1-F1), obstruction and cross-floor cases
(R1-F3), the remaining Glitterdust and blindness lifecycle (R1-F7), combat targeting, interruption and economy (R1-F8), the hazard, ray
or touch and unrelated area controls (R1-F9), and the owner's confirmation of the version (R1-F10).

## Not delivered yet

The aiming slices and a height gesture in the targeting context (H2), body sizes other than Medium, walls, a sealed floor, an
open stair and measured corner paths, a visually obscured target, caster or target movement after the preview, a cancel, an
interrupted spell, a recast, both combat modes, one genuine persistent surface hazard, one ray or touch and an unrelated area
control (H3), and the annotated clip.

## Runs

| Block | Commit | Runs | Result |
|---|---|---|---|
| s26-0 | `5633b00b` (S25 head) | `s15-dust-open`, FA and CotW | passes on both stacks (the before table) |
| s26-1 | `17bce6e6` | `s26-dust-open`, `s16-realtime-open`, FA and CotW | every run passes, verdicts passed (the after table) |
| s26-2 | `082aa2e3` (round 1 corrections) | `s26-dust-open`, FA and CotW | every check passes, verdicts passed |
| s26-3 | `0f99c7dc` (round 2 corrections) | `s26-dust-open`, FA and CotW | every check passes, verdicts passed |
