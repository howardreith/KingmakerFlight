<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r10-request part=1/1 sha256=aa2b19b36bb6906618bb99eaf062b489d7202eed1379d68ecaea78cf95e1efcc -->
### Claude — review request — round 10 — candidate `ef15df5d96`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r10-159613` |
| Checkpoint | `final` (final) |
| Candidate H | `ef15df5d962214eb8303f618d0c67687539ddfbe` |
| Target B (`main`) | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Merge base M | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Mission | `mission` sha256 `5cb9532556` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 1, sha256 `d6a8922045a21c8be2ed9810d3844a1cf6c06f9d1c2def753d407f13a234cd9c` |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 10 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 18, round 10 on ef15df5 under owner amendment 1. Fixes R9-F1, R9-F2 and R9-F3. R9-F1 (97aefda4): a reversal must commit exactly its offer's DC (20 with the pilot, none without); DC 19 is now rejected beside DC 21, and the evidence text no longer says lower is lawful. R9-F2 (97aefda4): the second-click return gets the Wings turn's climbing geometry and setup (0.5 to 1.5 m, outbound and short-of-endpoint at least 1 m, in-time G = walk + 2 - quote within 0.2 m); a 2.52 m walk is rejected. Retained in-time samples: G -0.032 to +0.042 m, debit equal to the commitment within 0.0001 m. R9-F3 (a308a7be): the ownership transitions moved to Core.WalkOwnership and WalkIdentity, which the native adapter calls. NativeWalkOwnershipTests drives them through descent and resumption, replacement, Stop, landing and every other invalidation; restoring the unconditional drop fails exactly the descent test. The arch stays blocked, not retried. Block s18-p3a (cdc40a36, DLL 65371d46, 16 runs): turn variants and both passage scenarios pass on both stacks; the walk-owner verifier is clean (status failed only by the two blocked descent cells); the pad stops at its known paused-trial predicate. Lock and reservation released on every run. New private ZIP a308a7be and practice sheet; earlier packages kept; version 0.1.5.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | Behaviour tests (889, incl. the four NativeWalkOwnershipTests), build-input checks and runtime-lab self-tests (115) on ef15df5d962214eb8303f618d0c67687539ddfbe. |
| mutation check: WalkOwnership.Retire's condition removed locally, unit tests run, restored | no | pass | about 3 min | 888 of 889 with the mutation (the descent test failing as intended), 889 of 889 restored; not committed. |
| qualification block s18-p3a (cdc40a36, product a308a7be) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 45 min | 16 runs on DLL 65371d46: the four turn variants and both passage scenarios pass on both stacks; s18-walk-owner-open's verifier is clean, status failed only by the two blocked descent cells (not shown); s15-pad-open stops at 'bad combat pad pending' (setup). Recorded fail for those two. Lock and reservation released, restoration clean on every run. |

**Evidence delta (new since the previous review):**
- `source` scripts/runtime/FlightLab.Common.ps1:4852 (R9-F1) — The committed DC must equal the offer's.
- `source` tests/runtime/Test-RuntimeLab.ps1:3719-3720 (R9-F1) — dc=19 rejected on every turn variant.
- `source` scripts/runtime/FlightLab.Common.ps1:4074-4080 (R9-F2) — The second-click return's climbing geometry, height change and distances.
- `source` tests/runtime/Test-RuntimeLab.ps1:3572-3575 (R9-F2) — returnWalk 2.52 and the other geometry mutations rejected.
- `source` src/KingmakerFlight/Core/NativeWalkOwnership.cs:41-123 (R9-F3) — The production ownership transitions, game-free.
- `source` src/KingmakerFlight/Native/FlightDestinations.cs:514 (R9-F3) — The adapter's retirement through WalkOwnership.Retire.
- `source` tests/KingmakerFlight.Tests/NativeWalkOwnershipTests.cs:1-121 (R9-F3) — Descent, replacement, Stop, landing and invalidation through the production transitions.
- `source` docs/evidence/s18/README.md:77-139 (R9-F1, R9-F2, R9-F3) — Round-9 section: corrections, replay table, regression, runs and receipts.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s18/README.md
- prepared under owner amendments revision 1 sha256 d6a8922045a21c8be2ed9810d3844a1cf6c06f9d1c2def753d407f13a234cd9c

**Prior findings to assess:** `R9-F1`, `R9-F2`, `R9-F3`

**Owner amendments to the mission — revision 1, captured-source sha256 `d6a8922045a21c8be2ed9810d3844a1cf6c06f9d1c2def753d407f13a234cd9c`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-12-28T20:34:47Z; message sha256 fe81466b81c04f900c74b02ff133e775e0949211aa100b9fbbfed933feaa0b18) -----
# Kingmaker Flight · Sprint 18 review and correction brief

**Decision for Howie · December 28, 2026**  
Keep [draft #46](https://github.com/howardreith/KingmakerFlight/pull/46) open for two focused corrections. Keep the accepted work. The two issues concern changing course a second time and the evidence for the price of a reversal. Neither establishes that a player was overcharged in the recorded runs.

I reviewed the source, lab rules, test fixtures, published evidence and [round 8](https://github.com/howardreith/KingmakerFlight/pull/46#issuecomment-8141292293). I recalculated the examples below. I did not run the Windows gate or Kingmaker, inspect the private raw captures or independently hash the candidate ZIP.

## Revision and evidence

- Base `main` at `33091ee`. The [reviewed source](https://github.com/howardreith/KingmakerFlight/tree/6681d9fb1c1163ae67252d61bc73c4e3c04cd11b) is followed by [the review archive](https://github.com/howardreith/KingmakerFlight/compare/6681d9fb1c1163ae67252d61bc73c4e3c04cd11b...143186096de4dc48fe63e93cc62c16b794e13023) at `143186096de4dc48fe63e93cc62c16b794e13023`.
- [Changes since the candidate](https://github.com/howardreith/KingmakerFlight/compare/77b3fddce1ed5aca0d1585f7a27914e01fbd51b6...143186096de4dc48fe63e93cc62c16b794e13023) leave product source unchanged. The published [private package record](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L194-L198) names `77b3fdd`, version 0.1.5 and DLL `09bf0971…`. The broad [first test block](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L10-L21) and [cold reloads](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L64-L73) used the earlier `ad31f098…` DLL. Keep them credited to that build.
- I accept the direct-climb and lockout fixes for the [observed keyboard and aimed cases](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L151-L158). The lock clears when the flyer completes its current round. The two readings were 6.033 and 6.030 game seconds from the start of the carried round. They do not establish a fresh six-second countdown at failure.
- I accept the [moving-stick results in exploration](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L92-L98) and the [individual formation controls](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L124-L131). The [dialogue interruption](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L394-L405) accounts for the four original crossing cases. Keep the separate 0.93 m miss, the strict formation check and the [other outstanding cases](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L477-L501) open. Retain the distinction between an incorrect slot assignment and an interrupted approach.

## F1 · Medium · A later turn-based reversal can lose the current walk

With the pilot and destination controls off, the default ground click should leave navigation to Kingmaker. Flight still needs to remember which player walk is active when a later Ctrl order replaces it. I found two ways that record can go missing.

1. **A second plain click.** Start an ordinary walk A on the flyer's turn. While A occupies the command list, give another plain ground click B. [Capture requires an empty list](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightDestinations.cs#L266-L280). If Kingmaker accepts a distinct B, the [command hook clears A](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightAim.cs#L514-L519) and the [postfix has no capture](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightHandoff.cs#L41-L52) with which to register B. Verify that B really becomes current in this setup. A click the game ignores is a separate control.
2. **The same walk after an automatic descent.** Use a ceiling where a lower hover fits, leaving the flyer airborne. [HoldFor](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightAim.cs#L3833-L3846) keeps the existing walk while [starting the descent](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/VerticalOrders.cs#L92-L110). [RetireCourse](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightDestinations.cs#L501-L529) correctly skips the stop, yet clears `nativeWalk` even in this case. The resumed walk gets no fresh ground click to restore its identity. The published [arch trial](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L299-L300) never reached this branch.

**Why the player can notice.** Ctrl-click back toward the origin at a different height while the walk continues. [MovingOwner](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightHandoff.cs#L64-L83) cannot return the walk. [Path comparison](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightHandoff.cs#L230-L257) then uses the stationary 10 cm limit. A 40 ms delay at 3.048 m/s means 12.192 cm of progress. On an otherwise legal paid return the game can [ask for confirmation again](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Core/AimConfirmation.cs#L442-L469) with [no walk to hold](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Core/AimConfirmation.cs#L187-L193). An immediate acceptance also skips the new native-agent stop. This is a source-level gap in the fix. Whether the game reaches these states and how much extra motion occurs remain unmeasured.

**Correction and acceptance**

- Preserve the same still-valid tracked player walk over an internal descent. For a genuine replacement, establish the actual current player command after the click and verify the unit, real command list, flight and acting turn. An unchanged or rejected click must not transfer ownership. Exclude prediction, queue-only calls, AI, forced movement and five-foot steps. Clear on landing, Stop, invalidation or another owner. Avoid freezing arbitrary commands or widening the distance tolerance.
- Run both paths with the two switches off, a long clear return, enough movement, and two delayed responses within the existing window. Record the old and current command identities before the redirect. Check that the walk continues while looking, holds with no motion or debit during review, and yields to exactly one accepted return before the old endpoint. The first moving tick must head home. Confirm one settlement and reconcile the final balance.
- Keep the in-time, late and untaken cases. On expiry the correct old walk must resume with no replacement, extra request, roll or Flight debit. Keep landing and a real Stop as negative controls. If plain B cannot replace A on the target build, retain a trace of the engine decision. If the native arch still cannot be arranged, exercise the same ownership transitions in a regression and keep native coverage unobserved.

## F2 · Medium · The price check trusts a preview even when the recorded order disagrees

The [harness](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/tools/RuntimeHarness/RedirectScenario.cs#L315-L333) records `approved` from the revised preview. The [commit event](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightAim.cs#L2394-L2404) records the order's own cost, DC, speed, unit and move. The [level verifier](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/scripts/runtime/FlightLab.Common.ps1#L4690-L4738) binds speed, unit and move, but reads price and DC from the preview row. The [climbing verifier](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/scripts/runtime/FlightLab.Common.ps1#L4639-L4687) uses the event's move and the preview's price.

The existing [positive fixture](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/tests/runtime/Test-RuntimeLab.ps1#L3515-L3529) already contains a counterexample. Set the loop's pilot flag true.

| Field | Expected by the test row | Recorded in its commit event |
|---|---:|---:|
| Reversal cost | 4.050 + 3.048 = 7.098 m | 4.050 m |
| Fly check | DC 20, one roll | none |
| Spend | 4.000 + 3.048 = 7.048 m | No debit field in event |

The [test expects this record to pass](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/tests/runtime/Test-RuntimeLab.ps1#L3608-L3624). The committed cost includes [turn fees](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Core/PilotRules.cs#L708-L715) through the [turn quote](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Core/AimPlan.cs#L928-L935). Even with the 0.1524 m level allowance and 0.001 m rounding, a 4.050 m commitment permits only 4.2034 m. The contradiction is in the synthetic evidence. It says nothing by itself about a real game's balance.

**Correction and acceptance**

- Use the matching commit event for both checks. Parse a finite, valid cost and a valid DC or explicit `none`. Verify the committed terms were allowed by the last confirmed offer. Keep a lawful cheaper revalidation possible. Reconcile the actual roll and charged movement against what committed. Keep the level allowance only on level arrival. Keep the independent climb geometry check against the displayed quote and the existing rounding rules. Expired clicks must never commit a return.
- Make the pilot-on success fixture internally consistent, including the committed cost, DC and charged fee. Keep the current contradictory row as a rejection. Starting with otherwise valid records, also change only the event's cost, remove or change only its DC, and delete only its cost. In the pilot-off 4.20 m positive control, substitute a 4.00 m committed cost while the preview still reads 4.05 m. This must fail. In the in-time climbing row use a 4.00 m commitment, a 4.05 m preview and a 4.05 m debit. This must also fail. Require the untouched controls to pass.
- Replay the retained records before new gameplay. Keep prior verdicts and state explicitly which records contain the necessary data and what the new checks conclude. Investigate genuine disagreements without changing historical inputs.

## Instructions for Claude

Continue the existing Sprint 18 work on DESKTOP from `claude/flight-s18-movement`. Verify the remote and preserve newer work. Use the project's supported continuation process for the finalized review, the approved guarded publication path and Codex as iterative reviewer. Keep the original review archive intact. Address F1 and F2 in one correction pass.

1. Reproduce first. Begin F2 with the existing positive row. For F1 record whether a second native click replaces the moving command, and independently test the automatic descent path. Fix only demonstrated paths and preserve the protections above.
2. Correct the [sampling paragraph](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L80-L85) per [R8-F1](https://github.com/howardreith/KingmakerFlight/pull/46#issuecomment-8141292293). [ChargeSampler](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/tools/RuntimeHarness/ChargeSampler.cs#L35-L70) takes a start-to-finish difference for Flight and sums positive game cooldown changes on sampled frames. The [cancel mutations](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/tests/runtime/Test-RuntimeLab.ps1#L3314-L3319) cover both debit sources. The missing-reading and failed-read mutations are on redirect rows. In the handoff, call the [0.47 m figure](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s18/README.md#L420-L425) the difference between native walk plus 2 m and the quote. The [prior ledger](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/docs/evidence/s17/FREEZE-2.md#L487-L501) shows why a large difference can coexist with an exact total. The controlled post-fix observations were +0.020 m and −0.032 m.
3. Keep follow-ups bounded. If already exercising mode switches, compare a direct and aimed order after a five-foot step and a switch to real time. A retained turn can expose old flags through [NativeStepSelected](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightDestinations.cs#L122-L122) and [StepRefusal](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FlightPilot.cs#L663-L670). If already exercising the stopping step, pair the normal case with a forced tick in the same direction. [FloorGuard](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Native/FloorGuard.cs#L142-L176) checks force mode for review holds, while the [step filter](https://github.com/howardreith/KingmakerFlight/blob/143186096de4dc48fe63e93cc62c16b794e13023/src/KingmakerFlight/Core/StoppingStep.cs#L28-L34) uses direction and distance. These are conditional risks. Neither is a demonstrated game failure or a separate merge condition.
4. Run the clean `scripts/Test.ps1` gate. For product changes use the approved, isolated preflight and native gate on Flight alone and pinned Call of the Wild 1.14.4c-2.1. Prioritize the changed handoffs, movement accounting, passage and the four Wings/Fly turn variants. Observe the existing two-attempt rule. Respect owner processes, saves, locks and the reservation. No reset, protection bypass or repeated attempts for a favorable outcome.
5. Publish sanitized evidence, including failed attempts and any skipped checks. Identify the exact tested DLL and the source and review heads. If the product changed, preserve the previous package, make and verify a new private candidate and update its short practice sheet. Keep earlier qualification claims attached to the binaries that actually ran. Keep version 0.1.5 and all defaults. Leave #46 in draft for Howie. No merge, release, live installation or new sprint in this correction pass.
----- END OWNER AMENDMENT 1 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
