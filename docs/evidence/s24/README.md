# Sprint 24 · Mass Fly as a normal player spell · evidence

Draft PR #53 on `claude/flight-s24-mass-fly`, stacked on Sprint 23's draft (#52, `claude/flight-s23-falling` at `eef0a5f3`).
Version 0.1.6 and the defaults unchanged: spell flight, experimental destinations and maneuverability stay off by default. Native
runs: the isolated DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`, Flight alone (FA) and the pinned
Call of the Wild 1.14.4c-2.1 (CotW); each block's gate, both no-launch preflights and the provider pin are in
[`RECEIPTS.md`](RECEIPTS.md). Sanitized per-run records are in [`records/`](records/). Inputs are the game's own level-up, an
injected `UnitUseAbility` cast, the recipients' Fly bar clicks through the slot's own click, the game's selection and ground-click
handler, and a targeted `RuleDispelMagic`; physical input is not tested.

## The old result first (F1)

Sprint 15 built the Mass Fly experiment and its scenarios but never ran them. Block s24-0 ran them on Sprint 23's head (`eef0a5f3`,
no product change) on both stacks:

| Scenario | FA | CotW |
|---|---|---|
| `s15-mass-baseline-open` (provider, no request: the control) | — | passes |
| `s15-mass-open`, `-dispel-open`, `-turn-open`, `-formation-open` | each fails first at "mass cast" | the same |

The failure was the fixture's, not the spell's: the cast itself was correct on both stacks (Wizard 13, one prepared seventh-level
slot spent, 1 to 0; the 130-minute effect from the caster on A, B and the caster within 30 ft; the unit 14 m away untouched; A's
Fly command shown), but B's action bar had never been built (`UISettings.TryToInitialize`, which the game calls when the UI first
shows a character and the other spell scenarios already call), so its Fly command read as absent.

## Fixture corrections, each from a run's evidence

| Block | What the run showed | Correction |
|---|---|---|
| s24-0 | B's bar unbuilt | each recipient's bar built as on selection (`9b481762`) |
| s24-1 | A's landing correct (A to 0.0, B at 3.5 bound, A's bar offering takeoff), but `LandedState` also requires nobody airborne | the shared cast's recipient judged landed by itself (`RecipientLanded`) |
| s24-2 | cast and dispel pass every check, the guarded verdict wants every recipient's command and the caster (a recipient) had no bar; the shared turn never reached combat (opponent's AI off at the start, no delay); the formation's A 2.7 m short of its slot at the fixed 4.5 s sample | every party bar built; the opponent given a second and its AI until turn-based combat runs (the S19 reliability pattern); the formation measured to arrival (at most 15 s, the 0.5 m tolerance unchanged) |
| s24-3 | the formation's verifier saw 0.00-0.33 m in the 1 s after the order and no turn in the 0.85 s after the redirect | windows of 2.5 s and 2 s, thresholds unchanged |
| s24-4 | the shared turn's A: paid landing, dispel at 1.11 m, protected descent to 0.0, order refused while drifting, B at 4.5 m: all correct, but `LandedState` again | `RecipientLanded` there too |

## Results so far

| Scenario | FA | CotW |
|---|---|---|
| `s15-mass-open` (learn, cancel, cast, four independent steps, natural loss) | s24-3 `053225Z` passes, verdict passed | s24-3 `053853Z` passes, verdict passed |
| `s15-mass-dispel-open` (A dispelled lands, B flies on with its own effect) | s24-3 `053357Z` passes, verdict passed | s24-3 `054048Z` passes, verdict passed |
| `s15-mass-turn-open` (B climbs on its own turn; A's paid landing interrupted by a dispel, protected; B again) | s24-5 `060812Z` passes, verdict passed | s24-5 `061002Z` passes, verdict passed |
| `s15-mass-formation-open` | open (below) | open (below) |
| `s24-mass-ordinary-open` (no lab request: option off, option on, then the cast cells) | s24-7 `065124Z` passes, verdict passed | s24-7 `065257Z` passes, verdict passed |
| `s15-mass-open` on the graduated build (the lab request still works) | s24-6 `062255Z` passes, verdict passed | s24-6 `063028Z` passes, verdict passed |

**Formation, open.** Both heights hold through the outbound order, the redirect, Stop and the fresh order, and every member reaches
its slot within 0.5 m (s24-3: by 5.4 s). The reversal test does not pass: in s24-4, with Flight alone A and B turned back within
2 s of the redirect but the walking caster did not; with Call of the Wild none of the three had turned within 2 s, the caster
(on the game's own move) included. The cause is not established; the windows were not widened further.

## F1 · graduation

`FlySpell.MassEnabled` replaces the lab-only gate where Mass Fly is resolved, re-offered, recognized as a cast source and previewed:
Mass Fly now resolves whenever Flight's own Fly registers. Flight's standalone Mass Fly reaches the seventh-level lists only under
the same spell-flight option (off by default) and activation, and a provider's Mass Fly is recognized as a flight source only under
the same admission. The lab's isolated request still forces it; a lab run that suppresses Flight's Fly or requests it alone keeps
it out. No spell or buff identity changes; no save migration.

`s24-mass-ordinary-open` makes no lab request: with the player's option off Flight offers no Mass Fly and admits no spell flight;
with it on, the stack's one Mass Fly is on the seventh-level list and admitted; then the s15 cast cells. Measured (s24-7): with
Flight alone, option off: not on the Wizard 7 list, not admitted, "definitions only"; option on: on the list, admitted, "standalone
graph verified" (`e0b0e560`). With Call of the Wild, option off: the provider's Mass Fly on the list (its own spell), not admitted;
option on: admitted, "provider graph verified" (`fc8b0064`). Then on each stack a Wizard 13 learns, prepares and casts it with one
slot; A, B and the caster receive the 130-minute effect; the four independent steps and the natural loss pass.

## F3 · four cold processes per stack

The prescribed chain (`docs/SAVE-LIFECYCLE.md`, Sprint 15 restart trials) on one build per stack (`8e4d84c7`, round 1's
corrections), each a fresh guarded process with the writer's run passed to the reader:

| Step | FA | CotW |
|---|---|---|
| `s15-mass-pair-write`: A at 1.5 m and B at 3.5 m on one cast, saved | s24-10 `075611Z` passes, verdict passed | `080341Z` passes, verdict passed |
| `s15-mass-pair-read` (reads P): both original effects resolved, each moves independently, lands and walks | `075735Z` passes, verdict passed | `080526Z` passes, verdict passed |
| `s15-mass-one-write` (reads the original P again): A dispelled lands safely while B stays at 3.5 m, saved once (S) | `075823Z` passes, verdict passed | `080634Z` passes, verdict passed |
| `s15-mass-one-read` (reads S): A grounded without the effect; B with its original cast, height, binding and controls moves, lands and walks | `075908Z` passes, verdict passed | `080739Z` passes, verdict passed |

Each reader also passes "only the load counter changed" and "bounded operations". The transfer receipts (Codex R1-F1) are in
[`records/chain/`](records/chain/): per run, the guard's writer reference, transfer digest, fixture and binary identities, the saved
per-recipient observations (unit, carrier, the Mass Fly effect instance and binding, caster, ability, buff, level, end clock,
book), restoration and release, and the harness's trial record (the writer, first and companion observations, the cast's spent
preparation, the selective dispel's attempts and result, the surviving binding, each move, landing and walk). Summary (a reader's
columns are the writer's save as the guard transferred it; the writers' own observations are in their records):

| Stack | Run | Step | Writer | Transfer | First recipient (A) in the save | Second recipient (B) in the save | Verdict |
|---|---|---|---|---|---|---|---|
| FA | `20261230T075611Z` | pair-write | `-` | `-` | - | - | passed |
| FA | `20261230T075735Z` | pair-read | `20261230T075611Z` | `38fbdd111b31` | 6d7ff5bd… 1.50 m, effect #1 bound #1, caster 40561636…, end 510517900000 | 96903126… 3.50 m, effect #2 bound #2, caster 40561636…, end 510517900000 | passed |
| FA | `20261230T075823Z` | one-write | `20261230T075611Z` | `38fbdd111b31` | 6d7ff5bd… 1.50 m, effect #1 bound #1, caster 40561636…, end 510517900000 | 96903126… 3.50 m, effect #2 bound #2, caster 40561636…, end 510517900000 | passed |
| FA | `20261230T075908Z` | one-read | `20261230T075823Z` | `56749259c5e6` | 6d7ff5bd… 0.00 m, effect #0 bound #0, caster -…, end None | 96903126… 3.50 m, effect #2 bound #2, caster 40561636…, end 510517900000 | passed |
| CotW | `20261230T080341Z` | pair-write | `-` | `-` | - | - | passed |
| CotW | `20261230T080526Z` | pair-read | `20261230T080341Z` | `ecb81cea554a` | 6d7ff5bd… 1.50 m, effect #1 bound #1, caster ea3d8ca5…, end 510518560000 | 96903126… 3.50 m, effect #2 bound #2, caster ea3d8ca5…, end 510518560000 | passed |
| CotW | `20261230T080634Z` | one-write | `20261230T080341Z` | `ecb81cea554a` | 6d7ff5bd… 1.50 m, effect #1 bound #1, caster ea3d8ca5…, end 510518560000 | 96903126… 3.50 m, effect #2 bound #2, caster ea3d8ca5…, end 510518560000 | passed |
| CotW | `20261230T080739Z` | one-read | `20261230T080634Z` | `eb84392f34b6` | 6d7ff5bd… 0.00 m, effect #0 bound #0, caster -…, end None | 96903126… 3.50 m, effect #2 bound #2, caster ea3d8ca5…, end 510518560000 | passed |

Both consumers of the pair save read the same transfer (FA `38fbdd111b31`, CotW `ecb81cea554a`); the survivor save holds A grounded
without the effect and B with its original effect (#2), caster and end clock. The first attempt (s24-9, before round 1's
correction) had the pair writers pass on both stacks and the readers time out on the old landed predicate (Codex R1-F1).

## Controls (round 1)

- `s15-mass-baseline-open` on Call of the Wild is now the option-off control: the player's option turned off on the ground, no
  admission, the provider's Mass Fly cast with no Flight recognition and no Flight command (s24-10 `080843Z`, verdict passed).
- `s24-mass-ordinary-open` with the verdict reading the recorded option facts and both identities' counts in the Wizard's actual
  seventh-level row (FA `075953Z`, CotW `081017Z`, verdicts passed).
- The Wings-only default path: `r01-floor-guard` with spell flight, destinations, the pilot and the override recorded and off, a
  granted Wings flyer (FA `080125Z`, CotW `081211Z`, verdicts passed).

## Regressions

| Scenario | FA | CotW |
|---|---|---|
| `s16-realtime-open` (Wings, the default source) | s24-8 `070026Z` passes, verdict passed | `070939Z` passes, verdict passed |
| `s16-realtime-spell-open` (Fly spell, real time) | `070306Z` passes, verdict passed | `071241Z` passes, verdict passed |
| `s13-fly-descent-open` (Fly spell's protected descent) | `070553Z` passes, verdict passed | `071547Z` passes, verdict passed |

First tried and set aside: `s14-fly-ordinary-open` (the verdict's four "not a successful command" problems) and `s03-hover-open`
(the leg pose checks) fail identically on Sprint 23's head without this change (s24-7base, FA `063842Z`/`064001Z`, CotW
`064207Z`/`064347Z`): pre-existing, not regressions of this draft.

## Not delivered yet

F2's Sorcerer cast, the per-level target cap and pairwise spacing cases with elevation and a tie, the provider's own selector,
the 130-minute natural end through the clock, a new cast after rest; the casting book's identity in the decision and simultaneous
or staggered sources on one recipient; F3's ordinary acquisition cases (option off/on cold, an interrupted cast, changing stacks
after standalone learning, the two-ID case, a second book, reinstallation recovery); the formation reversal.

## The no-result launch `20261230T045028Z` (s24-1, Flight alone, `s15-mass-turn-open`)

Its own transaction record (the guard's run summary, sanitized): commit `9b481762`, launched, exit code 0, not terminated, no
contention; verdict failed with the single problem "no runtime result" (the harness wrote no result). Restoration clean, the owner
digest after equal to the digest before, no leak, no owner file written, the copy's mods emptied and its launch parameters
restored; the Flight lock and the reservation released. Retried once under the launch rule as `045049Z` (an observed gameplay
failure at the time, kept separate); not rerun again.

Every run of every block has its sanitized record in [`records/`](records/) (Codex R1-F10: the early blocks' records, s24-0 to
s24-4, are included, the first failures and the provider baseline among them).

## Runs

| Block | Commit | Runs | Result |
|---|---|---|---|
| s24-0 | `eef0a5f3` (S23 head) | the s15 mass suite, FA and CotW, and the provider baseline | every scenario fails first at "mass cast" (the fixture); the baseline passes |
| s24-1 | `9b481762` | the suite, FA and CotW | cast passes; the landing step fails (`LandedState`) |
| s24-2 | landed fix | the suite | open and dispel pass every check (verdict: the caster's bar); turn: no combat; formation: A short at 4.5 s |
| s24-3 | bars, opponent, arrival | the suite | open and dispel pass with verdicts passed on both stacks; turn and formation fail later |
| s24-4 | windows, conditions | turn and formation | turn fails on `LandedState`; formation reversal open |
| s24-5 | turn landed fix | turn | passes on both stacks, verdicts passed |
| s24-6 | `d3de0a17` (graduation) | ordinary, `s14-fly-ordinary-open`, `s03-hover-open`, `s15-mass-open`, FA and CotW | ordinary: every cast cell passes, the off/on cells' values right but a null token misread and the verdict in the generic branch; `s15-mass-open` passes with verdicts passed |
| s24-7base | `eef0a5f3` | `s14-fly-ordinary-open`, `s03-hover-open`, FA and CotW | the same failures without this change |
| s24-7 | null read, own-check list | ordinary, FA and CotW | passes, verdicts passed |
| s24-8 | the same | `s16-realtime-open`, `s16-realtime-spell-open`, `s13-fly-descent-open`, FA and CotW | every run passes, verdicts passed |
| s24-9 | `0dffcf81` | the four-process chain, FA and CotW | pair writers pass; readers time out on the old landed predicate (R1-F1); the last reader refused at the gate (its writer failed) |
| s24-10 | round 1 corrections | the chain, the ordinary rehearsal, `r01-floor-guard`, FA and CotW, and the provider baseline control | every run passes, verdicts passed |
