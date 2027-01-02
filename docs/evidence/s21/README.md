# Sprint 21 · prevent invisible lockouts and recover cleanly · evidence

Draft PR #50 on `claude/flight-s21-recovery`, stacked on Sprint 20's draft (#49, `claude/flight-s20-passage` at `08894ec3`).
Version 0.1.6 and the defaults unchanged (spell flight, experimental destinations and the maneuverability pilot off; the
owner's launch instruction keeps the existing version). Native runs: the isolated DESKTOP lab, fixture
`FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks` (sha256 `4735a069…f4d7`), Flight alone (FA) and the pinned Call of the
Wild 1.14.4c-2.1 (CotW), each block after the exact-commit gate and the protected no-launch preflight on both stacks. Run
folders, logs and saves stay private; sanitized per-run records are in [`records/`](records/). Readings are kept apart as in
Sprints 19-20: harness assertion, guarded verdict (failed for any run with a check not shown), observed behaviour. Inputs are
injected through the game's own handlers and calls; physical input is not tested.

## What the player gets

- A Flight height change in progress is no longer cancelled by an interruption that touched nothing. The game interrupts a
  character's AI commands on some ticks (an inactive brain's tick, a cutscene starting: `cmd => cmd.AiAction != null`); with no
  AI command on the character that interrupt matches nothing, yet it ended Flight's climb or descent where it was. Stop, a new
  order, a cutscene's control lock and the plain interruption still end it.

## Product change (against Sprint 20's head)

| File | Change |
|---|---|
| `Core/InterruptRule.cs` (new) | Whether an interruption is handled as one: the plain one always; a predicated one when it actually removed a command of the character or ran inside the player's Stop. |
| `Native/FlightAim.cs` | The predicated `UnitCommands.InterruptAll(Func<UnitCommand, bool>)` gets a recording prefix and a postfix (Codex R2: Flight runs no game predicate and fabricates no command). The prefix records the list's unfinished commands; after the game's own interruption the postfix counts those removed or finished. One that removed a command, or ran inside the player's Stop (`SelectionManagerBase.Stop`, hooked to mark it), goes to the ordinary interruption handling, so every kind of pending Flight work (height order, leg, course, a click awaiting its route, a Wings launch) is treated as before; one that removed nothing and was neither the player's Stop nor a cutscene's control lock (`CommandLockControls.OnRun`, hooked likewise) touches no Flight work. That rule applies only while Flight is active, the list carries Flight work, and both observers are verified installed; otherwise every predicated interruption is handled as before Sprint 21. Per-character counters (`FlightApi.InterruptsSeen`, `EmptyInterruptsFor`). The hooks are removed and checked on unload. The plain `InterruptAll` and `InterruptMove` keep the old prefix. |

Offline: `InterruptRuleTests` (plain interruptions; Stop and a control lock with nothing to match; the empty AI-only tick, and the
same with an AI command).

## C3 · an interrupt against an empty predicate (`s21-interrupt-open`)

A Wings flyer in exploration climbs from 0.5 m to 1.5 m on the height key (Flight's own height order, no native walk); during
each climb one event, once the climb is under way (about 0.65 m):

| Event | S20 product (`202358Z`, FA) | S21 candidate (`203100Z` FA, `203223Z` CotW) |
|---|---|---|
| The inactive brain's interrupt `cmd => cmd.AiAction != null`, called as the game calls it, no AI command on the flyer (a scripted reproduction of the game's own call) | **the climb stopped at 0.649 m** ("stopped by … InterruptAll") | the climb reaches 1.5 m; one empty interruption ignored |
| The flyer's brain switched off during the climb (the natural path) | reaches 1.5 m: in exploration the game issued no such interrupt here (a matched control) | the same |
| The game's Stop (`SelectionManager.Stop`, a predicated interrupt of unstarted commands) | ends the climb where it is | the same |
| A replacing ground order (the game's ground handler) | ends the climb, the move made | the same |
| A scripted (not the player's) move | ends the climb (recorded; the 0.1.6 rule ends a height change on any command but an AI decision's) | the same |
| The plain `InterruptAll()` | ends the climb | the same |

From s21-3 each verdict needs fresh evidence of its own event for this flyer (Codex R1-F3): the empty interrupt counted once and
no interruption handled, the climb reaching 1.5 m with no new vertical end; Stop and the plain interrupt counted once each with a
new vertical end; the replacement and the scripted move with a new vertical end. The climb is Flight's height command through its
API as the key handler issues it (not a key press). The brain-off row is shown only where the game's own empty interrupt is
observed: in exploration it is not (s21-3: none counted), so it stays a control, not shown. The scenario runs under the source
watch (its check passes). The flyer's brain is restored to its prior value.

Not shown: a compelled move and a natural occurrence of the empty interrupt (a cutscene starting during a climb; S18 recorded
the inactive-brain trigger in real-time combat).

## C1 · disabling Flight during a paced real-time order (`s17-disable-open`)

The existing cell, with the identities the mission asks for now recorded (`DisableRecoveryScenario`): in real-time combat a
Ctrl order 2 m ahead and 4 m up that Flight paces ("3.88 m priced 11.88 m: 0.327 of the speed"), Flight disabled while it is
paced, the disabled interval sampled every 0.1 s, then Flight enabled again.

| Reading | FA `204102Z` | CotW `204447Z` |
|---|---|---|
| The order's move at the disable | `UnitMoveTo#…` (the player's) | the same |
| How that move ended | Interrupt | Interrupt |
| Identity check (s21-3: own move ended and never seen again, only AI commands after, no override, no leg) | passes (`211342Z`) | passes (`211725Z`) |
| Speed override at the disable → after | 0.664 → none | 0.665 → none |
| Commands seen while disabled | the party AI's `UnitAttack` on the opponent (its natural replacement) | the same |
| Flight legs while disabled | 0 | 0 |
| Progress toward the order's point while disabled | under 0.3 m at every sample (the verdict's rule) | the same |

The other cells pass on both stacks: a hovering flyer lands in place and takes off again after re-enabling; a flight order ends
and lands near where it was with nothing run after; a teleport arrival pin is dropped.

Not shown in C1: the case with no AI replacement (an opponent the party AI does not attack), an active lockout and a pending
source activation cancelled by the disable, and the subsequent height writes and settlement (no settlement line is written for
an order ended by the disable: `settlementAfter` is empty).

## Not delivered in this checkpoint

C2 (recovery without an extra action: damaged winged unit, unconscious and death, source loss, dispel, the DC 10 hit check and
the turn/climb failure families) and C4 (rest, dialogue, area change, view rebuild, party removal, quicksave and slot
replacement, standalone spell removal) are not exercised; `s07-checks-open`'s outdated expectations are not reconciled.

## Runs

| Block | Commit | Product DLL | Runs | Result |
|---|---|---|---|---|
| s21-base | `09151d1` | `04633b83` (S20) | FA `202358Z` | the old result: the empty interrupt stops the climb; the other cells as expected |
| s21-1 | `203d023` | `5eaedc7d` | FA `203100Z`, CotW `203223Z` | every interrupt check passes on both stacks; the verdict failed on a contract requirement the scenario never checks (removed) |
| s21-2 | `0c89baf` | `5eaedc7d` | FA `203939Z`, `204102Z`; CotW `204302Z`, `204447Z` | **every run passes, guarded verdicts passed**: the interrupt cells and the four disable cells on both stacks |
| s21-3 | `937434f7` | `52e22568` | FA `211220Z`, `211342Z`; CotW `211542Z`, `211725Z` | the round-1 corrections: every interrupt check passes on both stacks with fresh per-character evidence (the brain-off control not shown, so those verdicts read failed); the disable runs pass with the new identity check, guarded verdicts passed |
| s21-4 | `f0117e6` | `4bf751be` | FA `214940Z`, CotW `215115Z` | the round-2 design (postfix, the player's Stop hooked): every interrupt check passes on both stacks with fresh evidence (the empty interrupt ignored, the climb at 1.5 m; Stop and plain handled once each); the exploration brain-off control and the new real-time brain cell are not shown (in real-time combat the height command's climb did not get under way) |
| s21-5 | `d5df846` | `1993b192` | FA `222204Z`, `222340Z`; CotW `222541Z`, `222735Z` | the round-3 corrections (a cutscene's control lock hooked like the player's Stop; the empty-interruption rule only with both observers verified, the log reading "empty interruptions told apart"; observation only on active lists with Flight work): every interrupt check passes on both stacks, the two brain controls not shown; every disable check passes, guarded verdicts passed |

Every run released its reservation, reported no leak and left the owner profile unchanged. Each block's gate result lines, both
preflight outputs and the pinned provider identity are in [`RECEIPTS.md`](RECEIPTS.md) (Codex R1-F12).
