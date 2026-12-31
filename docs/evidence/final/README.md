# FINAL · qualification of the stacked candidate

This page records the end-of-window qualification of the stacked drafts #48–#57 (S19–S28, none merged). The owner-facing page is
[PLAYTEST-CANDIDATE.md](../../PLAYTEST-CANDIDATE.md). Version stays 0.1.6 (see [Owner decisions](../../PLAYTEST-CANDIDATE.md#owner-decisions)),
all experimental options stay off by default, and there is no release action.

## K1 · source

**The qualified selection is withheld.** No draft in the stack is owner-approved. The newest owner-accepted source is still `main`
`9b5cb3c` (release 0.1.6, tag `v0.1.6`, DLL `65371d46…`), and it stays the fallback. The candidate below is an experimental
composite for practice on the disposable fixture. Its evidence is kept, but it grants no draft its open findings.

### Draft graph

Each draft is stacked on the previous one; none is merged. "Last reviewed" is the head Codex last reviewed in that draft's own
enrollment, and "remote tip" is the head verified with `gh` when the draft was parked.

| PR | Sprint | Base | Last reviewed (decision) | Remote tip | Controller state | Unreviewed after the last review |
|---|---|---|---|---|---|---|
| #48 | S19 combat | `main` | `835797ea` (changes required) | `1d707a7d` | PAUSED | `0e951f1d` (round-3 corrections), evidence |
| #49 | S20 passage | #48 | `742003ce` (changes required) | `08894ec3` | BLOCKED | `14cafe4e` (round-1 corrections), harness fixes, evidence |
| #50 | S21 recovery | #49 | `5cc09462` (changes required) | `24bbb265` | PAUSED | `d5df8460` (round-3 corrections), `24bbb265` (evidence) |
| #51 | S22 party | #50 at `5cc09462` | `c04cc878` (changes required) | `774c5b3d` | PAUSED | `06600c7f` (round-2 corrections), evidence |
| #52 | S23 falling | #51 | `97d0c5fb` (changes required) | `eef0a5f3` | PAUSED | `01b0397d` (harness corrections), evidence |
| #53 | S24 Mass Fly | #52 | `2d337de3` (changes required) | `2d337de3` | PAUSED | – |
| #54 | S25 Overland | #53 | `da05f3bb` (changes required) | `5633b00b` | PAUSED | `5633b00b` (round-3 verifier corrections) |
| #55 | S26 effects | #54 | `00a404f1` (changes required) | `815a03eb` | PAUSED | `0f99c7dc` (round-2 corrections), evidence |
| #56 | S27 creatures | #55 | `1d841d87` (changes required) | `1d841d87` | PAUSED | – |
| #57 | S28 pilots | #56 | `ba0b5cfa` (changes required) | `2c05d55b` | PAUSED | F7, F12 fixes (`157a2b87`), evidence |
| #58 | FINAL | #57 | `63d54615` (round 1, changes required) | this round's head | ACTIVE | this round's corrections |

There are no per-draft archives: each branch tip is its archive. The open findings and owner decisions are on each draft's review
page and status comment.

### Integration

`c0950a9e` merges `origin/claude/flight-s21-recovery` (`24bbb265`) into the S28 tip `2c05d55b`: a clean two-parent merge of 11
files with no conflict resolution.
- **Why the merge.** S22 was branched from S21 at `5cc09462`, which is S21's last reviewed head. S21's later round-3 corrections
  (`d5df8460`: a cutscene control lock is an interruption, the empty-interruption rule only with both observers verified,
  observation only on lists with Flight work) were therefore in none of S22–S28.
- **What it brought in.** Those corrections had not been reviewed independently. FINAL's round 1 is their first review, and it
  found the pending-confirmation regression corrected below.

### Builds

| Build | Source | Product DLL | What it contains |
|---|---|---|---|
| Fallback | `9b5cb3c` (tag `v0.1.6`) | `65371d46…` | release 0.1.6, accepted by the owner |
| Earlier S28 prototype | `94a37907` | `91763a42…` | an earlier S28 head, tested by `final-1` to `final-3`; eleven S28 commits lie between it and the S28 tip (`git log 94a37907..2c05d55b`), and their only product change is `Core/AerialShadow.cs` (the shadow plan used by S28's lab-only enemy pilot), plus harness and verifier corrections |
| S28 tip, the merge parent | `2c05d55b` (the same product source as the parked `157a2b87`) | `85e27e43…` (S28's own receipts) | S19–S28 as parked, S21 without its round-3 corrections |
| Round-1 candidate | `e63cf9a9`: merge `c0950a9e` of `2c05d55b` and S21's `24bbb265`, plus documents (reviewed as `63d54615`) | `b1dd9255…` | the S28 tip plus S21's round-3 corrections |
| Round-2 candidate | `58304fbc` (reviewed as `959b8d0f`) | `8adb27a0…` | the round-1 candidate plus R1-F3 (`94dda590`) and R1-F4 (`58304fbc`) |
| Round-3 candidate | `e1ee6e88`; its successors change only documents | `f582c0f5…` | the round-2 candidate plus R2-F3 |

## Round 1 corrections (product)

- **R1-F3, a regression S21's round 3 introduced.** S21's round 3 narrowed observation to lists carrying Flight work, but the test
  of that left out a key climb offer still in its window and the risk the panel shows.
  - The fault: an empty AI-only interruption of an idle flyer's list (the inactive brain's `InterruptAll(cmd => cmd.AiAction != null)`)
    was then handled as genuine. It bumped the command epoch the offer is bound to, so the second press only offered again.
  - The fix (`94dda590`): `FlightPilot.ConfirmationWaiting` now counts such an offer as Flight work, through the unit test
    `ClimbConfirmationTests.AnOfferWaitsOnlyWithinItsWindowAndUntilItIsUsed`.
- **R1-F4, the control lock.** The game's `CommandLockControls.OnRun` sets the cutscene lock and only *schedules* the party's
  `InterruptAll(c => !c.Cutscene)` (`Game.ScheduleAction`). That interruption runs on a later tick, after S21's hook around `OnRun`
  has returned, so the hook never saw it.
  - A height order was still ended, but by Flight's ordinary-play rule: the lock puts the game in its Cutscene mode (old result
    below).
  - With R1-F3, a waiting confirmation would have survived the lock. `58304fbc` treats the predicated interruption as genuine control
    loss while the game's `CutsceneLock` is held, or within two frames of `OnRun`.

### Old result, discriminating builds and new result

Every block ran both stacks through the guarded gate, with the reservation released.

| Block | Source | Product | `final-confirm-open` | `final-lock-open` |
|---|---|---|---|---|
| `final-r1a` | `922eeb83` (first harness) | round-1 candidate | all cells failed: key empty (the offer re-offered, nothing ignored), plus two harness faults (a leftover offer carried into the next cell; the panel shows its risk again every frame, so a Stop several frames before Confirm is legitimately re-shown) | the climb ended by the ordinary-play rule ("not ordinary play: Cutscene"); the cell failed only on its demand for a counted interruption |
| `final-r1b` | `f694f5c9` (corrected harness) | round-1 candidate | key empty and panel empty fail on both stacks (the old result: the offer re-offered, the panel refused; nothing ignored); key Stop, key lock and panel Stop pass (`20261231T034155Z`, `034401Z`) | every cell passes: the climb ends under the lock by the ordinary-play rule; the empty interruption leaves it running (`20261231T034628Z`, `034743Z`) |
| `final-r1c` | `94dda590` | + R1-F3 only | every cell passes, but in the key lock cell the lock's two scheduled interruptions were ignored as empty (`emptyIgnored` 2); the offer lapsed only because the real-time round ended (`20261231T035437Z`, `035645Z`) | – |
| `final-r1d` | `58304fbc` | + R1-F3 and R1-F4 | every cell passes; the lock's interruptions are handled as genuine (`emptyIgnored` 0) (`20261231T040444Z`, `040653Z`) | every cell passes (`20261231T040921Z`, `041034Z`) |

After `final-r1c`, the key lock cell requires the lock's interruptions not to be ignored (`3ed9ca9b`), which `final-r1c`'s build fails and `final-r1d`'s passes. Run IDs are in the [attempt ledger](LEDGER.md) and records in [records](records).

## Round 2 correction (product)

- **R2-F3, a held panel press.** R1-F3 covered a key climb offer and the risk the panel shows. A mouse press held on the panel's
  Land, or on Confirm for a step lower, has neither, yet its release compares the order terms, which include the command epoch.
  An empty AI-only interruption of the idle flyer's list was therefore still handled as genuine and voided the held press
  ("another order or combat mode began while the button was held; nothing was done").
  - The fix (`e1ee6e88`): `FlightPanel.HoldsOrderPress` counts a press held on Land or Confirm (or ending this frame) as Flight
    work on the shown character's list. A Stop, a replacing command or a control lock still changes the terms and voids it.
  - The cells (`67ed4c9b`, added to `final-confirm-open`): a real press through Unity pointer events on the panel's own button
    (down, the interruption five frames later, then up and click in one frame), so the held-press comparison runs, unlike the
    direct invocation of R1-F3's panel cells.

| Block | Source | Product | held land / lower, empty interruption | held land / lower, Stop |
|---|---|---|---|---|
| `final-r3a` | `67ed4c9b` | round-2 product (`8adb27a0…`) | both fail on both stacks: the release did nothing and said the panel changed while held (`20261231T124011Z`, `124300Z`) | both pass: nothing done, the same message |
| `final-r3b` | `e1ee6e88` | + R2-F3 (`f582c0f5…`) | both pass on both stacks: Lower descends to 0.5 m, Land lands; the interruption ignored as empty (`20261231T125149Z`, `125437Z`) | both pass: nothing done, the same message; `final-lock-open` also passes (`125746Z`, `125900Z`) |

## Round 1 corrections (harness and verifier)

- **R1-F11.** The combat practice's calm end now needs nothing moving and no Flight order, aim, preview, commit, descent, release,
  Wings takeoff or gamepad flight mode. The setup's launch and landing must charge exactly their 1 m (± 0.05).
  - `Get-PracticeProblems` re-judges the recorded end state and balance from the run record, before cleanup.
  - "practice combat: ready" and "practice combat: clear" are now required separately.
  - The gate's negative controls cover a duplicated ready in place of the clear, an end during an aim edit or a vertical order,
    and a wrong balance.
- **New scenarios.** `final-confirm-open` and `final-lock-open` are the cells above. The new negative controls also caught that
  `final-*` scenarios were judged as elevation runs; they now join the open-scenario family.
- **R1-F9.** The cost probe records the flying window's distance flown and its route and preview requests per order. It adds a
  10 s idle window with Flight disabled through the mod's own switch. Its first run (`final-r2`) showed that every flying window
  since S17 had replaced each order before its route was answered; see [Performance](#performance-r1-f9).

## Round 2 harness corrections (found by `final-r2`)

The product is unchanged from `58304fbc` in all of these (`abe095b9`, `cde54100`, `a2b77088`, `d132b716`). Each correction names the run that exposed it;
the failed runs are kept and counted in the [attempt ledger](LEDGER.md).

| Exposed by | Fault | Correction |
|---|---|---|
| `s17-cost-open` `063307Z`, `063509Z` | the flying window gave the next order on the frame after a click, before its route was answered (19 and 18 orders, 6.5 m and 6.3 m flown) | an order counts as flying while its commit is pending and for 1 s after its click; every order but the last must reach its end |
| `r01-world-practice` `061432Z`, `final-r2b` `093119Z`, `093537Z` | the setup landed while the takeoff's last leg was still running; the product refused "wait for a safe height" | the setup records each step's outcome and waits until the takeoff has settled (`cde54100`) |
| `r01-throne-crossing` `081708Z`, `081759Z` | a fixed 2 s wait for a 5 m climb (3.66 m reached and still rising) | the climb is awaited, at most 4 s more |
| `s12-absent-write` `085458Z`, `085714Z`; `s13-air-absent-write` `091238Z` | a read of the product, added on 21 December after their last passing runs, threw with Flight removed | read only when the product is present |
| `s13-air-read` `090352Z`, `090607Z`; `s12-exit-read` `090812Z`, `091010Z` | fixed 6–8 frame waits for a landing that now takes about 0.75 s | the landing is awaited |
| `s20-save-walk-write` `082932Z`, `083026Z`, then `final-r2b` `094224Z`, `094330Z` | the trial's first runs ever: the companion, outside the party after the tavern visit, was judged as a trial actor | the companion outside the party is recorded, not judged (`cde54100`) |
| `s20-save-walk-read` `final-r2c` `103324Z`, `103524Z` | the reader required a companion, and the walking save holds the flyer alone | a reader with no companion in the party is taken as such (`a2b77088`) |
| `s19-practice-open` `final-r2d` `111442Z`, `111624Z` | as in the world practice: a landing during the takeoff's last leg, only the takeoff charged | the setup waits until the takeoff has settled and records the landing's outcome (`d132b716`) |
| the readers after a failed writer (`final-r2`: three readers) | the private batch tool repeated a pre-launch refusal three more times (no game launched; each refusal left its recovery receipt) | a refusal is recorded once and not repeated |

## K2 · batteries

| Block | Source | Product DLL | Runs | Result |
|---|---|---|---|---|
| `final-1` | `94a37907` (the earlier prototype: a comparison with it holds for cells the S28 pilot's shadow plan does not reach) | `91763a42…` | 46 scheduled; the Call of the Wild save reader was skipped (its writer spec mistyped) | every failure retained or known; `s22-formation` Take failed once |
| `final-2` | `94a37907` | `91763a42…` | the Call of the Wild save writer and reader | pass → pass |
| `final-3` | `94a37907` | `91763a42…` | `s22-formation-open` Flight alone, run again (beyond the S22 cells' attempts: diagnostic) | Take passes, a diagnostic result (Take was exhausted by S22 `224915Z` and `final-1`); the known S22 three fail, blocked in S22 |
| `final-k2` | `e63cf9a9` | `b1dd9255…` | 56 scheduled plus one relaunch | every failure retained or known |
| `final-k3`, `final-k3b` | `11a1f890`, `0091b8bd` | `b1dd9255…` | the practice sessions on both stacks | k3 failed in its setup (kept); k3b passed |
| `final-r2` | `3ed9ca9b` | `8adb27a0…` | 115 scheduled: 112 launched, three readers refused before launch (their writers had failed) | every FINAL cell passes; each other failure is retained or a harness fault corrected above |
| `final-r2b` | `abe095b9` | `8adb27a0…` | 27 scheduled: 25 launched, two readers refused before launch | the cost probe and every save chain pass on both stacks; see the corrections above |
| `final-r2c` | `cde54100` | `8adb27a0…` | 6: the world practice on both stacks, two walking-save pairs | the world practice passes on both stacks; both walking-save writers pass; both readers stopped in the harness (no companion in the saved party) |
| `final-r2d` | `a2b77088` | `8adb27a0…` | 8: two walking-save pairs, both practices on both stacks | the walking-save pairs pass on both stacks; the world practice passes; the combat practice's setup failed on both (its landing during the takeoff's last leg) |
| `final-r2e` | `d132b716` | `8adb27a0…` | 4: both practices on both stacks | all four pass; the practice source and the identities in [PLAYTEST-CANDIDATE.md](../../PLAYTEST-CANDIDATE.md#private-practice-on-the-disposable-fixture) |
| `final-k3d` | `959b8d0f` | `8adb27a0…` | 4: the cold-restored Fly practice (writer and practice) on both stacks | all pass |
| `final-r3a` | `67ed4c9b` | `8adb27a0…` | 2: `final-confirm-open` with the held-press cells, both stacks | the held empty cells fail on the round-2 product (the old result); the Stop cells pass |
| `final-r3b` | `e1ee6e88` | `f582c0f5…` | 4: `final-confirm-open` and `final-lock-open`, both stacks | all pass |
| `final-k3e` | `e1ee6e88` | `f582c0f5…` | 8: the three practices (world, combat, cold Fly writer and practice) on both stacks, the practice source | all pass |
| `final-r4` | `2436054c` (the frozen product; the harness adds the sharp-turn price check) | `f582c0f5…` | 93: every journey of the coverage table but the eight in `final-r4b`, both stacks, each save chain writer → reader | 77 pass; every failure repeats a retained failure (none new); the price check and every save chain pass on both stacks; results of cells beyond their attempts, counted across each cell's sprint and FINAL, are diagnostic only, passes included (PLAYTEST, attempts beyond two) |
| `final-r4b` | `2436054c` | `f582c0f5…` | 16: the throne crossing, the Fly-boundary approaches, the owner's walk, the S18 formation, the indoor room, the controller passage, falling and the lifecycle, both stacks | falling passes on both; the indoor arch turn passes on Call of the Wild (a diagnostic observation: the cell's attempts were used; it failed in every earlier FINAL run); every failure repeats a retained failure; the knock-out record repeats round 2's |
| `final-r4c` | `25db0712` (the price rules moved to `PriceRules`, tested offline) | `f582c0f5…` | 2: `s16-orders-open`, both stacks | the price check passes on both; the real-time lockout fails on both (retained) |

**The no-result launch** `20261231T003209Z-s21-interrupt-open` (Flight alone, `final-k2`) has its own transaction in
[RECEIPTS.md](RECEIPTS.md#the-no-result-launch-20261231t003209z-s21-interrupt-open). The game copy's `steam_api64` plugin failed to
load (`DllNotFoundException` in `SteamManager.Awake`) before any mod loaded. The restoration was clean and the reservation was
released. It was relaunched once as `20261231T003231Z`.

**Comparisons with history.** Each retained failure in the playtest page names the earlier run it repeats. Where the earlier
per-stack record is not in this repository's FINAL records, the sprint's own evidence page holds it (named per row).

## Performance (R1-F9)

From `s17-cost-open` in `final-r4` (`2436054c`, the frozen product, DLL `f582c0f5…`): Flight alone `20261231T171849Z`, Call of the
Wild `172052Z`. The round-2 product's runs (`final-r2b` `092656Z`, `092858Z`) were within 0.025 ms per frame of these in every
window. Each window is 10 s of real time on the lab machine's software-rendered game copy, so the game's own frame time (about 46–49 ms) is
the lab's, not a player's. Flight's own cost is its systems' measured time per frame and the bytes they allocate; "heap" is the
managed heap's change over the window, the whole game's, not Flight's.

| Window | Frames (sampled) | Game frame mean / p95 (ms) | Gen-0 collections | Heap change (MB) | Flight ms per frame | Flight bytes per frame | Largest systems (ms per frame) |
|---|---|---|---|---|---|---|---|
| Grounded idle | 204 / 217 | 49.2 / 58.8 · 46.2 / 56.9 | 0 · 0 | 0.5 · 2.4 | 0.091 · 0.091 | 0 · 1315 | readout 0.030, orders 0.025, action bars 0.015 |
| Hovering idle at 2 m | 206 / 207 | 48.6 / 59.6 · 48.4 / 60.0 | 1 · 1 | −0.7 · −34.6 | 0.185 · 0.185 | 435 · 1103 | readout 0.101, controller 0.042 |
| Flying (12 m legs, destinations on) | 212 (204) / 219 (211) | 47.4 / 59.3 · 45.9 / 57.3 | 0 · 0 | 36.0 · 36.6 | 0.388 · 0.408 | 1404 · 707 | orders 0.20, readout 0.11, controller 0.043 |
| Idle with Flight disabled (mod switch) | 204 / 211 | 49.1 / 59.5 · 47.5 / 59.5 | 0 · 0 | 0.9 · 1.4 | 0.009 · 0.009 | 201 · 272 | controller only, 0.009 |

(Each cell: Flight alone · Call of the Wild.)

- **Flying work.** Two orders in each window, the first flown to its 12 m end and the second under way when the window closed:
  22.1 m and 22.8 m flown, one route request per order, no preview requests.
- **Hovering idle.** No route or preview asked for again, and the readout built nothing again while its text was unchanged.
- **The quote's own cost** (the pointer resting 3 s over a destination, quoting every frame): 64 and 63 quotes, 0.049 and 0.059 ms
  each.
- **After disabling: what was measured.** Flight inactive, nothing owned, no route or preview asked for during the 10 s window. The
  frame-cost probe times only the calls inside its markers; while disabled, the only marked call left is the host's `Tick`
  ("controller", 0.009 ms and about 200–270 bytes per frame). The rest of `FlightHost.Update` runs outside that marker and was not timed:
  the save timeout check, closing the gamepad flight mode, retrying Wings rollbacks and hiding the panel.
- **After disabling: what stays installed, not measured.** Disabling stops accepting flight and releases every flyer; it does not
  unhook Flight from the game (that happens only when the mod is unloaded, `FlightApi.Shutdown`). Remaining while disabled:

  | Kept | What it can still do | Its guard while disabled |
  |---|---|---|
  | `FallObserver` (a global damage handler) | records damage to a flyer held in the air, or released within the last 5 s | none of its own: a flyer released by the disable is still observed for 5 s |
  | `WingHits` (a global damage handler) | queues a wing-hit check | only for a flyer the pilot covers that Flight still holds in the air, so nothing once all are released |
  | `FlightTravel`, `FlightPilot` (turn start and end) | begin a turn's travel record; end a lockout of a landed flyer with its turn; note the acting unit's command list | travel only with the pilot on; the lockout and list notes run on every turn start or end |
  | `FlightHost`, `FlightPoseReset`, `HoverPoseHost` (per-frame components) | the host's update (above); restoring and applying hover poses | the pose components iterate the rigs and owned flyers, empty once all are released |
  | `AreaWatcher` (`Main.cs`: scene, party-combat and turn-based-mode events; subscribed at the first enable, removed only at unload) | on combat start or a mode change, Flight's landing rules; on an area's unload, `FlightApi.OnAreaBeginUnloading` resets the turn, travel and pilot records, cancels aim, action-bar, descent and gamepad work and releases every flyer; on an area's load, the save-resume step | no Active check of its own: the unload cleanup and its diagnostics run while disabled too (with nothing owned they release nothing) |
  | `FlyDescent`'s buff listener (`FlyDescent.Subscribe`, installed when the mod loads, removed at unload) | classifies a removed Fly buff and may start a spell's end-of-flight descent | its removal callback returns when Flight is inactive |
  | The game hooks (Harmony patches) | each hook runs on its game call | most return at once when Flight is inactive; they were not inventoried one by one here |

  The disabled window saw no damage, no turn change, no combat or mode change and no area change, so these event paths did no work
  there; their cost when they fire is not measured.
- **Owned flyers and pending releases.** The probe ordered a landing from 2 m, waited 2 s, disabled Flight, waited 2 s more and
  then sampled: Flight inactive and owning nobody (`disabledOwned` 0). When that landing finished, before or after the switch, was
  not recorded. A disable with a flyer still in the air returns its pending releases (logged "release(s) pending"); the host's
  `Tick` (`FlightApi.Tick`, then `Controller.Tick`) retries them on later frames inside the "controller" marker, so that work would
  be timed there; the 10 s window began after the sample, with nothing owned. Not timed: the switch itself (`SetEnabled(false)`,
  which stops flight and releases every flyer in its own frame) and the host's cleanup outside the marker (listed above).
- **Earlier flying figures withdrawn.** Every flying window before this block (S17 through `final-r2`) gave the next order on the
  frame after a click, before its route was answered, so the flyer was redirected about every 0.3 s (18–20 orders, about 6.5 m).
  Those windows measured repeated re-ordering, not flight. The harness now counts an order as flying while its commit is pending and
  for 1 s after its click, and the check requires every order but the last to reach its end.
- No time budget is imposed; the heap's change includes the game's own allocations, and its 4–8 KB steps make single-window
  byte counts coarse.

## K3 · the playtest

- [CONTROLS.md](../../CONTROLS.md) separates the installed release from this candidate. Its recovery steps now state what
  disabling resets and keeps, and when Flight refuses a save.
- [FLY-SPELL.md](../../FLY-SPELL.md) corrects the Mass Fly and Overland Flight qualification statements.
- [PLAYTEST-CANDIDATE.md](../../PLAYTEST-CANDIDATE.md) holds:
  - the verdict, the owner decisions and the toggles;
  - the save dependencies and recovery;
  - the guarded practice sequence with the identities to compare;
  - a session-by-session checklist, the coverage and the retained failures.

## Not delivered

- **Never observed:** real controller delivery, owner input on any cell, Overland Flight across a save and load, and a flyer
  killed in the air.
- **Observed, not judged:** a flyer knocked out in real-time combat stayed held in the air by Flight 4.5 s after the hit and was
  not revived within 6 s after its damage was cleared (`s17-lifecycle` `083142Z`, `083450Z`; its cell's prerequisite failed). Flight
  has no rule for an unconscious flyer; the account and the next probe are in the playtest page's coverage notes.
- **Not given:** owner approval of any draft, and any release, tag or installation.
- **The charter's party bar is not met:** formation cells fail on both stacks.
- **Lab-only:** the S27 research and the S28 lab pilot.
