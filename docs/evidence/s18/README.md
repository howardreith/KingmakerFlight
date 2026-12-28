# Sprint 18 · changing course in flight · evidence

Draft PR #46 on `claude/flight-s18-movement`, from `main` at `33091ee` (the owner merged #44 and #45 on 2026-12-27; the
mission's "if the stack has merged" branch applies). Version 0.1.5, the three defaults, R29 (b), Q4 (b) and the save
protections unchanged. Native runs: the isolated DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`
(sha256 `4735a069…f4d7`), Flight alone (FA) and Call of the Wild 1.14.4c-2.1 (CotW), through the guarded launcher after the
gate and the no-launch preflight on both stacks. Run folders, logs and saves stay private; this page cites run IDs and
readings only.

**Frozen candidate `9dd4f75`** (product DLL sha256 `ad31f098dde298a6bea3525a1a3004a82801d681c903752e660d14eb6e8c8796`, MVID
`475a0e58-8b3c-4b12-a96e-614084c7e4ae`; harness sha256 `f9ad76f2925be59186ba544c66e30cc923ec34579d14c8102aca486b8241e249`).
Its product source is identical to `09ccc4e` (`9dd4f75` changes one harness file). Block `s18-freeze1` is the frozen
two-stack block below; the A-D sections give the targeted blocks that led to it. After Codex rounds 2 and 3 the product changed
again: the latest, the round-4 candidate (DLL `09bf0971…`), is in "Codex review round 4", with the round-5 to round-7 runs
on the same product in "Codex review round 5", "round 6" and "round 7"; earlier candidates in "Codex review round 3" and "round 2". After Pro's
review of 2026-12-28 the product changed twice more: the corrected candidate (DLL `7972a9b8…`) is in "Pro's review of 2026-12-28",
and the current one, the round-9 candidate (DLL `65371d46…`), in "Codex review round 9".
Nothing here is a release qualification.

## Frozen block `s18-freeze1` · `9dd4f75`

17 scenarios, each once per stack, clean commit, the same DLL and harness on every run. Every run released its reservation,
reported no leak, and left the owner profile digest unchanged (`868cac4d…e566` before and after on all 34; restoration
clean, no owner file written).

| Scenario | FA | CotW | Reading |
|---|---|---|---|
| `s18-climb-checks-open` (A) | `20261227T182005Z` fail | `190427Z` fail | Every check passes except "lock to real time aimed" (the real-time Ctrl aim never became active: not shown, as on every earlier run). Passing: exploration, real-time offer, stale offer, real-time success, two selected, panel, real-time failure with delivery to the combat log, second flyer, lock to turn-based, lock to real time, panel after lock. |
| `s18-formation-open` (C) | `182232Z` fail | `190716Z` fail | Side cells (off-side, on-side), stop one and replace one pass on both. The four original cells fail on the game's `KressleDialogue` cutscene lock (see C). |
| `s15-pad-open` (B) | `182545Z` fail | `191043Z` fail | Every harness check passes on both, including reverse, column, stop and cancel while moving. Verifier, in its own order (opposite edits, recording, routing and moving Land first, then the moving-stick trials, then the two controller turns): FA passes up to trial 1 (the column) and stops at "bad moving stick timing 1": its 0.25 s observation landed at 0.748 s (frames 1601 to 1607 took 0.75 s); not reached: the rest of trial 1, the stop trial and both controller turns. CotW passes everything up to controller turn 2 and stops at its pending flag ("bad combat pad pending": the paused paid trial, see B); not reached: that trial's pause readings, its edit's origin and price and its paid landing. |
| `s09-pad-edges-open` (moving landing, refused Land) | `182920Z` pass | `191447Z` pass | `pad moving land` (ascent, descent) and `pad short land` (the refused Land keeps its height and budget) pass on both. |
| `s09-pad-supersede-open` | `183118Z` pass | `191704Z` pass | |
| `s16-passage-turn` (low passage) | `183334Z` pass | `191918Z` pass | FA attempt `183312Z` never reached the harness (launch failure) and was retried. |
| `s16-passage-turn-off` | `183639Z` pass | `192228Z` pass | |
| `s15-turn-wings-open` (D) | `183928Z` fail | `192540Z` fail | The harness's `pending` sample is not shown (a check with a precondition, R40: listed, neither pass nor fail, and the run does not pass): its precondition is a press on a frame drawing the searching cue within 0.4 s of an allowed offer with the outbound still the flyer's running move; on both records the outbound was no longer running at the press (`oldActiveAtPress` false, owner "no leg of Flight's (no native walk)"; the cue part held on FA, not on CotW). Every other check passes. The movement verifier ran on both records (it runs whatever the harness checks say) and reported nothing (in time, late, untaken, level reversal, Q4). |
| `s15-turn-wings-pilot-open` | `184327Z` pass | `193001Z` pass | |
| `s15-turn-spell-open` | `184536Z` pass | `193232Z` pass | |
| `s15-turn-spell-pilot-open` | `184742Z` pass | `193454Z` pass | |
| `s16-realtime-open` | `184942Z` pass | `193715Z` pass | |
| `s16-realtime-spell-open` | `185218Z` pass | `194015Z` pass | |
| `s17-disable-open` (disable) | `185504Z` pass | `194321Z` pass | |
| `s17-lifecycle` | `185704Z` fail | `194542Z` fail | "fallen wing hit" and "unconscious in combat" fail, as on every Sprint 17 run (blocked there after two attempts: the downed flyer is not up again within the cell's window). Every other lifecycle check passes. |
| `s07-checks-open` | `190013Z` fail | `194913Z` fail | The aimed orders never become active, the key-failure check reads the height while the climb is still settling (3.997 m), and the turn-end cases follow. Identical on the base (`c2334b1`, product DLL `fc1f1aa0…` from `main`; run `20261227T200141Z` FA): the same 13 checks pass and the same 5 fail. The Sprint 7 harness last ran on 2026-12-15 and predates the later aim and settlement rules; not a Sprint 18 change. Carried forward. |
| `s16-orders-open` | `190207Z` fail | `195128Z` fail | "orders lockout" fails, as on every Sprint 16-17 run (blocked there); every other orders check passes. |

**Moving landing, glide and refused Land in the frozen block** (Codex R2, R1-F13; metres of turn movement, read from the
records' own settlement lines). A moving Land pressed during a climbing or descending pad order: the order's glide is
settled on its own (walked, plus its charge for the height earned), then the landing at its shown price; the turn's spend
equals walk + glide charge + landing.

| Trial | Stack · run | Land pressed at | Glide: walked / charged (earned height) | Landing: quote / charged | Spent = sum | Budget left |
|---|---|---|---|---|---|---|
| `pad moving land: ascent` (0.5 to 2.5 m) | FA `182920Z` | 1.283 m | 2.4307 / 1.5827 (0.7829) | 1.2829 / 1.2829 | 5.2963 = 5.2963 | 6.7037 of 12 |
| `pad moving land: descent` (2.5 to 0.5 m) | FA `182920Z` | 1.759 m | 2.2611 / 0.7407 (0.7407) | 1.7593 / 1.7593 | 4.7611 = 4.7611 | 7.2389 of 12 |
| `pad moving land: ascent` | CotW `191447Z` | 1.282 m | 2.4065 / 1.5742 (0.7821) | 1.2821 / 1.2821 | 5.2628 = 5.2628 | 6.7372 of 12 |
| `pad moving land: descent` | CotW `191447Z` | 1.750 m | 2.2493 / 0.7502 (0.7502) | 1.7498 / 1.7498 | 4.7493 = 4.7493 | 7.2507 of 12 |

Refused Land, `pad short land` (FA `182920Z`, CotW `191447Z`): "Landing: refused: not enough movement left: 1.6 ft of
altitude needs 1.6 ft of movement, 0.3 ft left"; height kept at 0.5 m and the balance at 0.1000 m on both. A Land refused
while moving, `pad moving refusal` (`s09-pad-supersede-open`, FA `183118Z`, CotW `191704Z`): refused at 5.207 / 5.229 m
("not enough movement left"), no landing (`lands` 0); the order kept its legal glide to its shown 6.0 m and point; spent
4.8462 / 5.0200 against quotes of 4.8462 / 5.0200, its single settlement walked 2.8902 / 3.0832 plus 1.9559 / 1.9368 for
the height, reconciled. `pad waiting: land` (both stacks): the landing pressed while the order waits for its route retires
the wait, lands once, no order, move or marker, 5.0 m spent of 8.

**Cold load** (block `s18-freeze1-saves`, `9dd4f75`, the same DLL and harness; the Sprint 17 writer and reader pairs:
the writer saves at rest, its reader is a fresh process that loads that slot cold with the writer's run ID):

| Pair | FA | CotW |
|---|---|---|
| `s17-save-passage-write` / `-read` (a planned passage ending at an unstepped height; loaded cold airborne at that height, unchanged before input, then landed on the saved floor) | pass `20261227T200909Z` / pass `201023Z` | pass `201334Z` / pass `201512Z` |
| `s17-save-fight-write` / `-read` (a real-time fight at 1.5 m, saved at rest after it; loaded cold out of combat, landed on the saved floor) | pass `201128Z` / pass `201254Z` | pass `201621Z` / pass `201811Z` |

FA fight writer attempt `201106Z` never reached the harness (launch failure) and was retried. Owner profile unchanged and
restoration clean on all eight.

## Codex review round 9 · the round-9 candidate

Round 9 on `caf98d3` verified R8-F1 and asked for three corrections under owner amendment 1; none suggested that a player was
overcharged in the recorded runs. Product source now `a308a7be`; product DLL sha256
`65371d463ecad831a9450d930d5e52798d17d11af64a8a0194664032bfd7ec43` in every run of block `s18-p3a`. The `b88e8ade` runs
(`s18-p2a`, DLL `7972a9b8…`) stay credited to that build.

- R9-F1: a reversal commits exactly its offer's DC. The reversal's check is fixed by its maneuver (DC 20 with the pilot, none
  without), so "or a lower one" was wrong. A commit at DC 19 is now rejected beside DC 21; the untouched controls and the
  cheaper same-DC commitment pass.
- R9-F2: the second-click return gets the Wings turn's climbing geometry and setup. It must climb from 0.5 m to 1.5 m, be at
  least 1 m along the outbound and 1 m short of the old endpoint, and in time have G = walk + 2 m − quote within 0.2 m.
  Rejected: the walk alone set to 2.52 m against the 4.05 m control (G 0.47 m), a different target, a short outbound or
  remaining distance, another starting height. Retained second-click samples, in time, the geometry apart from the debit:

  | Run | Stack | G = walk + 2 − quote | Debit − commitment | Verdict |
  |---|---|---|---|---|
  | `20261228T210623Z` (`s18-p1a`) | FA | +0.0417 m | +0.0001 m | walk-owner verifier: nothing |
  | `211234Z` (`s18-p1a`) | CotW | +0.0326 m | 0.0000 m | nothing |
  | `212529Z` (`s18-p1b`) | FA | +0.0351 m | 0.0000 m | the second click passes; the blocked descent reports "missing shown" |
  | `212754Z` (`s18-p1b`) | CotW | +0.0315 m | 0.0000 m | as FA |
  | `214818Z` (`s18-p2a`) | FA | +0.0114 m | +0.0001 m | nothing |
  | `215003Z` (`s18-p2a`) | CotW | +0.0397 m | 0.0000 m | nothing |
  | `231216Z` (`s18-p3a`) | FA | +0.0162 m | 0.0000 m | nothing |
  | `231401Z` (`s18-p3a`) | CotW | −0.0322 m | 0.0000 m | nothing |

  The 25 retained turn records (the 17 above and `s18-p2a`'s 8) give the same verdicts as before.
- R9-F3: the ownership's transitions are production code that runs without the game: `Core.WalkOwnership` and
  `WalkIdentity` (`a308a7be`). The native adapter only reads the game's state into them. `NativeWalkOwnershipTests` drives
  them with controlled identities for the unit, turn, command list and moves:
  - a click's current walk is tracked, and a click with no current walk tracks nothing;
  - the passage's descent keeps the same walk through its resumption, and the return then drops it;
  - another unit's retirement leaves it, and a retirement that replaces it drops it;
  - it is dropped by the game's Stop (the move finished), landing (the flight's serial gone), another turn or flight,
    another running move, a forced path, an AI command, a move not the player's, the unit gone, a newer command on its list,
    its unit's flight order ending, and a reset;
  - its own move run again keeps it.

  With the former unconditional drop restored in `Retire`, exactly one test fails, the descent sequence (888 of 889). The
  arch stays blocked after its two attempts; no further attempt was made.

**Runs** (`s18-p3a` at `cdc40a36`, product `a308a7be`, 16 runs; each summary records the Flight lab lock released and the
neutral reservation released after a clean restoration with the owner profile unchanged):

| Scenario | FA | CotW | Reading |
|---|---|---|---|
| `s18-walk-owner-open` | `20261228T231216Z` | `231401Z` | The walk-owner verifier reports nothing: the game kept A; in time A retired and stopped, commit 5.5204 / 5.8034 m, charged the same; late A resumed with no order. Status failed only by the two descent cells, not shown (blocked). |
| `s15-turn-wings-timeout-open` | `231608Z` | `231938Z` | Pass. Reversal commit 2.7434 / 2.6217 m, charged 2.7046 / 2.5954 m. |
| `s15-turn-wings-pilot-open` | `232328Z` | `232536Z` | Pass. Commit 5.7573 / 5.7882 m with DC 20, one roll; charged 5.7410 / 5.7518 m. |
| `s15-turn-spell-open` | `232806Z` | `233009Z` | Pass. Commit 4.0211 / 4.0424 m, charged 4.1883 / 3.9978 m. |
| `s15-turn-spell-pilot-open` | `233232Z` | `233436Z` | Pass. Commit 7.0577 / 6.8541 m with DC 20, one roll; charged 7.0141 / 6.8072 m. |
| `s16-passage-turn-off` | `233700Z` | `233950Z` | Pass on both. |
| `s16-passage-turn` | `234308Z` | `234606Z` | Pass on both, the turn-based sill included. |
| `s15-pad-open` | `234918Z` | `235253Z` | Harness pass on both. The verifier stops at its first failing predicate, "bad combat pad pending" (the paused trial, setup), as before. Not reached: that turn's pause readings, its controller edit's origin and price, its paid landing. |

**Owner receipts**: private ZIP `KingmakerFlight-0.1.5-s18-candidate-a308a7be.zip`, sha256
`12fc52accbac0ef914b328ed63c788a82205b92f38d7ef76bf2e79402bc850a8`, reopened:
- `KingmakerFlight/Info.json`: 307 bytes, the branch's blob `792050f7…`, Version 0.1.5;
- `KingmakerFlight/KingmakerFlight.dll`: 739 328 bytes, sha256 `65371d46…ec43`, equal to every `s18-p3a` run's.

The earlier S18 packages, `b88e8ad`'s included, are kept. Practice sheet `SPRINT_18_PRACTICE_2026-12-28-a308a7be.md`,
sha256 `0569c33cfd0dfb57ae9d8b7ba54e882a914550db476b3609cab825ce34360d80`; the earlier sheets are kept.

## Pro's review of 2026-12-28 · F1 and F2 · the corrected candidate

Pro's review of the reviewed source `6681d9f` (review archive `1431860`, kept unchanged) asked for two corrections, applied
as owner amendment 1 to this enrollment. Product source now `b88e8ade`: one change, F1's descent path below. Product DLL
sha256 `7972a9b818f99061ef2d8b73f1ccbe2816d6a11aa32ed5e25b6dc176ec69416f` in every run of block `s18-p2a`. Earlier claims stay
with the binaries that ran them: the frozen block and the cold reloads with `ad31f098…`, rounds 4-7 and the F1 reproduction
(`s18-p1a`, `s18-p1b`) with `09bf0971…`.

**F2 · a reversal's price and check are its commit event's.** The level reversal read its price and DC from the preview row,
and the in-time climbing return its price; both now read the matching commit event's cost and DC (a finite, non-negative cost;
a whole DC or the explicit `none`). The committed terms must be allowed by the last confirmed offer (the price to the commit's
4-decimal rounding, a cheaper revalidation lawful; exactly the offer's DC, since the reversal's check is fixed by its maneuver:
DC 20 with the pilot, none without; Codex R9-F1 rejected "or a lower one"); the rolls must be the committed check's; the
spend is judged against the commitment (the level allowance still only on level arrival; the climb's geometry still against the
displayed quote); an expired click must carry no commit event.
- Reproduced first (`056536c4`): the unchanged verifier accepted the first new rejection, a commitment above its offer.
- The pilot-on success fixture is now consistent (commit cost 4.050 m + 3.048 m fees, DC 20, one roll); its old contradiction
  (4.050 m, no check) is a rejection. Also rejected: the event's cost alone raised or lowered, deleted or `NaN`; its DC removed,
  invalid, harder or lower than the offer (DC 21, DC 19) or `none` against a roll; the pilot-off 4.20 m control with a 4.00 m commitment while the
  preview reads 4.05 m; the in-time climbing row with a 4.00 m commitment, a 4.05 m preview and a 4.05 m debit; a check
  committed with the pilot off; an expired late or untaken click carrying a commit. A 0.03 m cheaper commitment passes; the
  untouched controls pass.
- Replay before new gameplay: the 17 retained turn records that carry commit events (`20261227T214056Z` to `20261228T032613Z`;
  earlier records have no commit event and are not re-judged) give the same verdicts before and after. The 8 that pass reach
  every new check that applies to them and pass it (the level reversal's on all 8; the in-time climbing return's and the
  expired clicks' on the two pilot-off Wings records, `20261228T030745Z` and `032613Z`); the other 9 stop at the same earlier predicates as before (8 at "native outbound inTime held
  or retired another command (events)", one at "native outbound late missing shown") and do not reach them. Read directly,
  every record's last commit event equals its preview's price to 4 decimals and its DC (20 on the four pilot records, `none`
  elsewhere): no genuine disagreement.

**F1 · which walk a later return replaces.** New scenario `s18-walk-owner-open` (pilot and destination controls off, a Wings
flyer on its own turn, the native samples' delayed route answers), its own verifier and fixtures.
- A second plain click, reproduced on `09bf0971…` in four runs (`s18-p1a` `20261228T210623Z` FA, `211234Z` CotW; `s18-p1b`
  `212529Z` FA, `212754Z` CotW): click B, through the game's pointer on the ground handler 0.70-0.93 m into walk A, went to
  the game, which kept A (the same command, unfinished, its target unchanged, nothing queued, no AI command); Flight tracked
  A before and after. The in-time return then held A and replaced it (`retire native=1 … stopped=1 moving=0`, one commit
  equal to its offer, one settlement) and the late one resumed A with no order and no Flight debit. Plain B does not replace A
  on this build, so this path has no product change; the verifier requires that a click the game keeps transfers nothing,
  and (fixture) that one it takes transfers ownership to B.
- The automatic descent: **blocked after two attempts**. `s18-p1a`: the fight at Vordakai's arch never began (not in combat
  for 45 s; the opponent 12 m away beyond the arch). `s18-p1b`, the opponent 6 m behind the start: the flyer's turn came at
  2.5 m, but by the walk's click the game's turn was scrolling on to another unit; Flight saw no flyer to aim for and no walk
  started. Native coverage of this path stays unobserved and on the practice sheet. The source gap is fixed (`b88e8ade`):
  retiring a course drops the tracked walk only when the course replaces it, so Flight's own descent or landing for a low
  passage (and the walk to an exit) keeps it; regression `NativeWalkOwnershipTests`. The scenario no longer runs the arch
  (both samples listed not shown).
- Not exercised in this pass (Pro's bounded follow-ups): no mode switch after a five-foot step and no forced stopping tick
  ran, so neither conditional risk was compared.

**Runs** on the corrected product (`s18-p2a` at `395d6f9a`, product `b88e8ade`, 17 runs including one launch failure retried
under the launch rule; each summary records the Flight lab lock released and the neutral reservation released after a clean
restoration with the owner profile unchanged, as do the four `s18-p1` runs):

| Scenario | FA | CotW | Reading |
|---|---|---|---|
| `s18-walk-owner-open` | `20261228T214818Z` | `215003Z` | The walk-owner verifier reports nothing: the game kept A on both; in time A retired and stopped, commit 5.8507 / 5.4582 m, charged 5.8508 / 5.4582 m, one settlement; late A resumed, no order, charged its walk. Run status failed only by the two descent cells, not shown (blocked). |
| `s15-turn-wings-timeout-open` | `215205Z` | `215517Z` | Pass (in time, late, untaken, level reversal, Q4, three prices). Reversal commit 2.5626 / 2.2150 m, charged 2.6231 / 2.1920 m. |
| `s15-turn-wings-pilot-open` | `215859Z` | `220058Z` | Pass. Commit 5.5304 / 5.3889 m with DC 20, one roll; charged 5.5792 / 5.3998 m. |
| `s15-turn-spell-open` | `220338Z` | `220534Z` | Pass (FA `220318Z` never reached the harness: launch failure, retried). Commit 3.1765 / 3.5897 m, charged 3.1362 / 3.7389 m. |
| `s15-turn-spell-pilot-open` | `220748Z` | `220941Z` | Pass. Commit 6.4600 / 6.5974 m with DC 20, one roll; charged 6.4834 / 6.5901 m. |
| `s16-passage-turn-off` | `221154Z` | `221438Z` | Pass on both (the native passage holds, a held landing and the second click after a Stop). |
| `s16-passage-turn` | `221740Z` | `222220Z` | CotW pass. FA: every check passes except "passage sill", not shown: the flyer's own turn did not come for the sill trial (`ownTurn` false at 1.18 m, the indoor limit; no movement read at the turn). |
| `s15-pad-open` | `222535Z` | `222854Z` | Harness pass on both; the verifier stops at its first failing predicate "bad combat pad pending" (the paused trial, setup), as before; not reached: that turn's pause readings, its controller edit's origin and price, its paid landing. |

**Owner receipts**: private ZIP `KingmakerFlight-0.1.5-s18-candidate-b88e8ad.zip`, sha256
`b3e6c2def3b947d539a2cf6793277486710957cd16880ba60708cc4aa0b311ff`, reopened: `KingmakerFlight/Info.json` (307 bytes, the
branch's blob `792050f7…`, Version 0.1.5) and `KingmakerFlight/KingmakerFlight.dll` (736 256 bytes, sha256 `7972a9b8…416f`,
equal to every `s18-p2a` run's). The earlier S18 packages are kept. Practice sheet `SPRINT_18_PRACTICE_2026-12-28.md`, sha256
`5449d0fe9cebbb35da8b687754404262b627660e6dd66ffa2f9248283e675001` (the round-4 sheet is kept).

## Codex review round 7 · harness and verifier only

Round 7 on `b1f6246` verified R1-F8 and R6-F1. The product is unchanged (DLL `09bf0971…`; the round-4 candidate and its
private ZIP stand). `01bc63b3`, `0b38cb66` and `03fe488a` change the harness, the verifier, the fixtures and this page:

- Moving pad (R1-F6): the movement actually debited across each trial and the cancel, from before the old order's launch to
  the end, by two sources read differently. Flight's own debit is one start-to-finish difference of its total
  (`FlightSpentSeconds`, read when the trial starts and when it stops). The game's is the sum of the positive changes of the
  flyer's move-action cooldown, where the game itself charges movement, between consecutive sampled frames. A frame counts
  only when every reading on it succeeded; failed reads are counted apart. The verdict requires no debit of either kind and no
  failed read, beside no combat, no turn and no settlement. Rejecting fixtures: on the redirect trials, a positive Flight
  debit and a positive game debit (each with a zero consumed price and clean turn samples), a failed read and a missing
  game-debit reading; on the cancel, a positive Flight debit, a positive game debit, a missing charge record, a settlement
  and turn frames. (Corrected on 2026-12-28 per R8-F1: this paragraph said both sources were measured on every frame and
  that the cancel had the same fixtures as the trials.)
- Moving pad timing: the controlled observation is the end of the latest frame inside the unchanged 0.20-0.30 s window
  (attempt 1 below took it at 0.221 s, before 0.5 m along).
- Every row that stops at the paused trial now names its first failing predicate, "bad combat pad pending" (controller turn
  2's pending flag: the game not holding the requested pause), and what it left unevaluated: that turn's pause readings,
  its controller edit's origin and price, and its paid landing.

**Runs** (`s18-r7a` at `0b38cb66`, `s18-r7b` at `03fe488a`, DLL `09bf0971…`, 3 runs; each summary records the Flight lab
lock released and the neutral reservation released after a clean restoration with the owner profile unchanged):

| Block | Scenario | FA | CotW | Reading |
|---|---|---|---|---|
| `s18-r7a` | `s15-pad-open` | `20261228T054837Z` | `055217Z` | FA: every moving-stick clause passes and every trial and the cancel show no debit of either kind (71-123 frames each, no failed read, no combat, no turn, no settlement); first failing predicate "bad combat pad pending" (the paused trial, setup); not reached: that turn's pause readings, its edit's origin and price, its paid landing. CotW: the same zero debit on every trial and the cancel, but first failing predicate "bad moving stick timing 2": the stop trial's observation at 0.221 s was 0.42 m along (more than 0.5 m required); not reached: the rest of the stop trial, the cancel's accounting and both controller turns. Attempt 1. |
| `s18-r7b` | `s15-pad-open` | - | `20261228T060230Z` | Every moving-stick clause passes (timing observations at 0.260-0.275 s, 0.65-0.89 m along) and every trial and the cancel show no debit of either kind (74-132 frames each, no failed read, no combat, no turn, no settlement); first failing predicate "bad combat pad pending" (the paused trial, setup); not reached: that turn's pause readings, its edit's origin and price, its paid landing. Attempt 2. |

## Codex review round 6 · harness and verifier only

Round 6 on `3d15566` verified R1-F5 and R1-F11 and found that the shared dispatch check failed the original
`s15-formation-open` cells, which never install the probe (R6-F1). The product is unchanged (DLL `09bf0971…`; the round-4
candidate and its private ZIP stand). `5397137a`, `c88c24bb` and `45648a24` change the harness, the verifier, the fixtures
and this page:

- R6-F1: the per-member dispatch checks run only where the probe runs (`s18-formation-open`); `s15-formation-open` keeps its
  own conditions.
- Formation (R1-F8): each main cell reconciles every member's dispatches through the whole cell: exactly one move before the
  pause, to its slot of the outbound order; none while paused (the queued orders wait); exactly one from the resume on, to
  its slot of the order in force; every dispatch row (target, selection, caller) is kept in the record, in the main cells and
  in the one-member controls, which also keep each member's original row in its issuance.
- Moving pad (R1-F6): every frame of each trial and of the cancel, from before the old order is launched to the end, is
  observed: frames in combat, frames with a turn under way (the only state in which movement is charged) and settlements
  recorded; the verdict requires none of each over at least 30 frames, beside the zero consumed price and the tick rows; the
  cancel record is required.
- Moving pad timing: the controlled observation is now taken from 0.22 s so its frame end lands in the unchanged 0.20-0.30 s
  window (attempt 1 below landed at 0.303 s).

**Lab release** (Codex R7-F1): every native run since round 2 (57 runs, `20261227T213523Z` to `20261228T051916Z`, the five
below included, failed scenarios included) records in its summary the Flight lab lock released (`flight_lock_released`
true) and the neutral reservation released, after a clean restoration with the owner profile unchanged.

**Runs** (`s18-r6a` at `c88c24bb`, `s18-r6b` at `45648a24`, DLL `09bf0971…`, 5 runs, all restored with the owner profile
unchanged):

| Block | Scenario | FA | CotW | Reading |
|---|---|---|---|---|
| `s18-r6a` | `s15-pad-open` | `20261228T045803Z` | `050142Z` | FA: every moving-stick clause, the whole-trial charge (131 / 84 / 76 frames: no combat, no turn, no settlement) and the cancel (109 frames, the same) pass; stops at its first failing predicate "bad combat pad pending" (controller turn 2's pending flag: the paused trial, the game not holding the requested pause; setup); not reached: that turn's pause readings, its controller edit's origin and price, and its paid landing. CotW: first failing predicate "bad moving stick timing 0": the timing observation landed at 0.3029 s (window 0.20-0.30 s; first green 0.199 s, 0.67 m along); not reached: the rest of trial 0, trials 1 and 2, the cancel's accounting and both controller turns. Attempt 1. |
| `s18-r6b` | `s15-pad-open` | - | `051916Z` | Every moving-stick clause, the whole-trial charge and the cancel pass; stops at its first failing predicate "bad combat pad pending" (controller turn 2's pending flag: the paused trial, the game not holding the requested pause; setup); not reached: that turn's pause readings, its controller edit's origin and price, and its paid landing. Attempt 2. |
| `s18-r6a` | `s18-formation-open` | `050543Z` | `050930Z` | Side cells pass on both with every member's dispatches reconciled: one outbound move, none while paused, one after the resume, each to its slot (misses ≤ 0.001 m), clover gone; every one-member control passes with its full dispatch rows kept. The four original cells fail on the cutscene. The take's own verifier fails ("stationary member"); not reached behind it: the take's remaining phase-sequence, selection, member, height-ownership and leg checks and its closing change-of-course, Stop and landing heights. |

## Codex review round 5 · harness and verifier only

Round 5 on `63df18d` kept R1-F5, F6, F8, F11 and F12 open. The product is unchanged (DLL `09bf0971…`, the round-4
candidate and its private ZIP stand); `65632744` and the following commits change the harness, the verifier and the
fixtures only:

- Climb (R1-F5): the game's move-order counter is installed in this scenario; from just before each aimed click to half a
  second after it a frame sampler records the flyer's greatest drift and every move order dispatched for it, and the verdict
  requires none and under 1 cm; A's clear may not be earlier than six seconds after its carried round began (timestamp
  precision 1 ms).
- Moving pad (R1-F6): the price Flight consumed must be zero and no traced movement tick may carry a turn's movement or
  balance (exploration: nothing charged at any tick, Stop included); the cancel trial records its own Confirm count, orders,
  exploration and ticks (one Confirm and one order, the old order's own; nothing for the cancelled offer; no turn reading).
- Formation (R1-F8): each dispatch carries the selection and the caller; the main paused cells keep their dispatches and
  require, from the resume on, exactly one move per member to its slot of the order in force and the order clover gone; in
  the one-member controls every member, the affected one included, runs exactly one move of the group's order.
- Handoff (R1-F11): `stopped=1` is the stop request; the observed outcome `moving=0` is required; the first move after the
  decision is judged along the outbound's own heading: back after an in-time commit, onward after an expiry.

**Runs** (`s18-r5a` at `65632744`, DLL `09bf0971…`, 6 runs, all restored with the owner profile unchanged):

| Scenario | FA | CotW | Reading |
|---|---|---|---|
| `s18-climb-checks-open` | `20261228T040409Z` | `040643Z` | Every check passes on both stacks except the controller cell (not shown: input not available). Both aimed clicks: sampled 28-29 frames from before the click, drift 0, no move order dispatched. A's clear 6.033 / 6.030 s after its carried round began. |
| `s15-pad-open` | `040938Z` | `041314Z` | Every harness check passes. Recorded verifier: first failing predicate "moving pad cancel acted or left exploration": the verifier expected no Confirm and no order in the cancel trial, but the trial counts from before it launches the old order (one Confirm, one order, the old order's own); the expectation was corrected to that (`a5323d47`) and both records replay through every moving-stick clause and the cancel's accounting to the paused trial (setup, as before). Not reached in the original verdict: the cancel's own tick checks and both controller turns. |
| `s18-formation-open` | `041707Z` | `042100Z` | Side cells pass with one dispatch per member after the resume, each to its slot (miss ≤ 0.001 m), clover gone; every one-member control passes with exact per-member counts. The four original cells fail on the cutscene. The take's own verifier fails ("stationary member") on both; not reached behind it: the take's remaining phase-sequence, selection, member, height-ownership and leg checks and its closing change-of-course, Stop and landing heights. |

The round-4 turn-Wings records (`030745Z`, `032613Z`) replay clean under the round-5 handoff rules (retirement `moving=0`,
first move home after the commit); the round-3 records fail them, their product's retirement event not yet naming the walk.

## Codex review round 4 · the round-4 candidate

Round 4 on `e075b8f` kept R1-F5, F6, F8, F11 and F12 open. The product changed in lab readings only (`77b3fddc`): the
retirement event names the retired walk with its stop outcome, and the individual order clover and the flight panel's
candidate can be read. Product DLL sha256 `09bf0971c773ac377126f66f29e96d6c150a17e0d010256c7a5373cdbb112f71` in every
round-4 run; product source unchanged from `77b3fddc` through the branch head.

**Verifier and harness** (`139f1626`, `bd93d809`): the last outbound tick, every tick held and the retirement name the outbound
recorded at the click, and an in-time retirement stopped its agent (R1-F11); the target Flight approved at its consuming poll
equals the displayed target and the height flown to, the trial stays in exploration, and its final position matches the
product's last movement tick (R1-F6); each formation member's move is recorded as it is issued, its target the member's
slot, the affected member's issued move followed to the intervention, no unaffected member reissued, exactly two group
orders, one replacement move, the order clover gone (R1-F8); each aimed click raises the refusal count by one, issues no game
move, and leaves the flyer still (within 1 cm, no other command) for half a second, and A's clear is no more than 0.05 s
before the round's end (R1-F5). Rejecting offline fixtures cover the verifier's clauses (handoff identities, the consumed
target, exploration and the tick reconciliation); the climb and formation conditions are harness checks judged in the run,
with no offline fixture.

**Runs** (DLL `09bf0971…`; every run restored with the owner profile unchanged, 12 runs: 8 in `s18-r4a` at `aed07425`, 4 in
`s18-r4b` at `bd93d809`):

| Block | Scenario | FA | CotW | Reading |
|---|---|---|---|---|
| `s18-r4a` | `s18-climb-checks-open` | `20261228T024303Z` | `024529Z` | Every check passes on both stacks except the controller cell (not shown: the controller's input is not available in this cell, `GamepadAvailable` false, no panel candidate). Both aimed clicks: refusal count +1, no game move, still for 0.5 s (drift 0). A's clear 6.016 / 6.027 s after the start of its carried round. |
| `s18-r4a` | `s15-pad-open` | `024823Z` | `025200Z` | First failing predicate "moving stick final position not reconciled with its ticks 0" on both: the harness's filter for the tick trace did not match the event layout and recorded no ticks (corrected in `bd93d809`). Before it, trial 0's observation clauses passed (the Confirm as Flight consumed it, the consumed target, exploration). Not reached: the rest of trial 0 (timing, the trial's own checks, the delayed handoff and Stop reconciliation), trials 1 and 2 (column, stop), both controller turns. Attempt 1. |
| `s18-r4b` | `s15-pad-open` | `031840Z` | `032216Z` | Every moving-stick clause passes on both, including the target Flight consumed equal to the one displayed and flown, exploration throughout, and the final position matching the last movement tick; stops at its first failing predicate "bad combat pad pending" (controller turn 2's pending flag: the paused trial, the game not holding the requested pause; setup); not reached: that turn's pause readings, its controller edit's origin and price, and its paid landing, as before. Attempt 2. |
| `s18-r4a` | `s18-formation-open` | `025559Z` | `025940Z` | Stop one and replace one, destinations off and on, pass on both with per-member issuance (one move each, to its own slot; the affected member's issued move the one at the intervention; one replacement move; clover gone). FA: the take's own verifier fails ("stationary member"), as on every retained take; not reached behind it: the take's remaining phase-sequence, selection, member, height-ownership and leg checks and its closing change-of-course, Stop and landing heights. CotW: the take's verifier passes; `formation off-side` fails: the Fly recipient's move finished "Interrupt" 0.93 m short of its slot (sent to exactly its slot; no Stop, cutscene lock or interruption from any recorded caller), the first such miss in every off-side run. |
| `s18-r4b` | `s18-formation-open` | - | `033017Z` | Off-side passes (the miss did not repeat); every one-member control passes; the take's own verifier fails ("stationary member"); not reached behind it: the take's remaining phase-sequence, selection, member, height-ownership and leg checks and its closing change-of-course, Stop and landing heights. |
| `s18-r4a` | `s15-turn-wings-open` | `030347Z` | `030745Z` | CotW: passes the whole movement verifier with the outbound named at the baseline, the held ticks and the retirement ("cmd=..., stopped=1"). FA: first failing predicate "native outbound late missing shown" (the late sample's preview had not started its search at the click, as in `s18-r2b`); in time passed before it; not reached: the rest of late, untaken, the level reversal with Q4 (b), the three turn prices and the balance between orders, the moving climb's deferred launch, handoff and redirect accounting, and the timed keys. |
| `s18-r4b` | `s15-turn-wings-open` | `032613Z` | - | Passes the whole movement verifier. Attempt 2 on FA. |

**Owner receipts**: private ZIP `KingmakerFlight-0.1.5-s18-candidate-77b3fdd.zip`, sha256
`1cd426cf72793e8f4e81bd75816e0b71e1fd66a10553eae4dc8fd1f94f5a762d`, reopened: `KingmakerFlight/Info.json` (the branch's blob,
Version 0.1.5) and `KingmakerFlight/KingmakerFlight.dll` (736 256 bytes, sha256 `09bf0971…2f71`, equal to every round-4
run's). It replaces the earlier S18 packages. Practice sheet `SPRINT_18_PRACTICE_2026-12-27.md`, sha256
`1ddff15ee34b361031c5ee34ddf3da174bfd696f30bf7c2be66376ace39be146`.

## Codex review round 3 · the round-3 candidate

Round 3 on `43e1a62` verified R1-F1, R1-F9, R1-F13, R1-F14 and R2-F1. The product changed once more, in readings kept for
the lab only (`e0325ac2`): a flyer's real-time round and lockout ("elapsed|start|now|locked"), the game time of each
lockout clear, and the last controller Confirm Flight's own pad poll consumed (frame, flyer, selection, running command,
order owner, whether its leg still ran, the aim's target and price, approved). Product DLL sha256
`08c7f041adf9c4d8e9f885b16c3619d0dd90259be98ab7f5ac83473f16e86ab1` in every round-3 run; product source unchanged from
`e0325ac2` through the branch head.

**Verifier and harness** (`7fb1b54b`, `576de1cf`):

- Handoff hold (R1-F11): its baseline is the last movement tick that ended before the review began; from the review's first
  held tick to the decision no event shows the flyer more than 1 mm from that tick's end or a change of the turn's
  movement or balance, so motion or a debit at the review's entry fails; a late or untaken click must end in the product's
  own expiry event (a cancellation is not an expiry); an in-time click must retire the running outbound before its commit.
- Moving pad (R1-F6): each trial binds the press to the Confirm Flight's own pad poll consumed, in the read frame or the
  next: exactly one, the flyer alone selected, the command and order owner running at first green, its leg still
  running, approved; the press held until the confirmation was decided; the delayed Stop leaves the flyer within 0.3 m of
  where the Stop found it and at least 1 m from the old order's own point.
- Formation (R1-F8): at each one-member intervention, after the selection change, the very command the group's order
  issued (its target the member's own slot, within 0.5 m) still runs unfinished and no interruption touched the member
  since; both flyers keep their sources and heights, the walker stays grounded; the main cells also count markers and
  clovers; FormationTake's own verifier (`Assert-FormationTake`, from `s15-formation-open`) now judges this scenario's take.
- Climb (R1-F5): the failure moves and charges nothing; A alone selected after the switch; a genuine pause (paused in all
  16 samples over 8 s, A's round clock unchanged across it); A still locked when B confirms; A's clear at A's own round
  boundary: within 0.3 s of six game seconds after the start of the round A carried (its last locked reading); the
  real-time aimed click needs its own refusal, no move and no height change.

**Runs** (DLL `08c7f041…`; every run released its reservation with the owner profile unchanged and restoration clean, 10
runs: 8 in `s18-r3a`, 2 in `s18-r3b`):

| Block · commit | Scenario | FA | CotW | Reading |
|---|---|---|---|---|
| `s18-r3a` · `a9b82611` | `s18-climb-checks-open` | `20261228T012103Z` | `012346Z` | Fail "lock to real time" on both, from the harness: B was still selected beside A at the key (the game's change out of turn-based combat re-selected it a few frames on), and the clock was read from A's round after it had already rolled over. On the same records: failure 0 balance and height change, no move; pause genuine (16/16); A locked at B's confirm; A's clear 6.031 / 6.030 s after the start of its carried round. Attempt 1. |
| `s18-r3b` · `576de1cf` | `s18-climb-checks-open` | `020422Z` | `020656Z` | Every check passes on both stacks except the controller cell (not shown; blocked). **The real-time aimed climb under the lock is shown and passes on both**: with A alone selected the Ctrl aim became active, its label names the round, the click is refused "cannot fly there: a failed steep climb cannot be tried again until this flyer completes a round of combat time", no move, no height change, nothing committed (in every earlier run both flyers were selected and the aim never started). Lock to real time: A's clear 6.038 / 6.021 s after the start of its carried round. Attempt 2. |
| `s18-r3a` · `a9b82611` | `s15-pad-open` | `012649Z` | `013032Z` | Every moving-stick clause passes on both, including the Confirm as Flight consumed it, the decided hold and the delayed Stop's reconciliation; stops at its first failing predicate "bad combat pad pending" (controller turn 2's pending flag: the paused trial, the game not holding the requested pause; setup); not reached: that turn's pause readings, its controller edit's origin and price, and its paid landing, as before. |
| `s18-r3a` · `a9b82611` | `s18-formation-open` | `013443Z` | `013845Z` | Harness: stop one and replace one, destination controls off and on, pass on both stacks with the intervention bound to the group's command, the party's sources and heights kept and no marker or clover left (stop one with destinations on: shown here for the first time, in a materially different setup after its two blocked attempts); the four original cells fail on the cutscene; the take's own harness check passes. **Original verifier (at `a9b82611`)**: 'Formation take: The term 'Read-FlightNumber' is not recognized' on both: the shared take verifier called a reader local to another function and stopped before its first numeric predicate; no movement predicate of the take was evaluated. **Replay under the corrected verifier (`576de1cf`)**: 'stationary member' on FA (the walker moved 0.19 m between two snapshots against more than 0.2 m required; not reached behind it: the take's remaining phase-sequence, selection, member, height-ownership and leg checks and its closing change-of-course, Stop and landing heights) and 'wrong change of course, Stop or landing' on CotW (the Fly recipient had not yet descended when the diagonal was sampled). The same replay rejects every retained take back to 2026-12-25, including the earlier product's `s15-formation-open` runs (whose original verdicts stopped at the cutscene cells before the take) and `s18-r2a`/`r2b` (whose original verdicts never applied it): it has never passed on this game and harness. Bounds unchanged; carried forward. |
| `s18-r3a` · `a9b82611` | `s15-turn-wings-open` | `014301Z` | `014714Z` | Pass the whole movement verifier on both under the round-3 hold rules (pending sample not shown, as on every run). The ten round-2 turn records also replay clean under them. |

**Owner receipts**: private candidate ZIP `KingmakerFlight-0.1.5-s18-candidate-e0325ac.zip`, sha256
`fb9fb5b5c3e76f2fd6da751588d9997c4b15bdf53abf855700034afe1dba7675`, reopened after writing: `KingmakerFlight/Info.json`
(307 bytes, sha256 `6ab44cc4…70c8`, the same Git blob as the branch's `Info.json`; Version 0.1.5) and
`KingmakerFlight/KingmakerFlight.dll` (735 744 bytes, sha256 `08c7f041…6ab1`, equal to every round-3 run's DLL). It
replaces the `9ccfc2a` package (`0c721d6a…3245`, DLL `8663600d…`). The private practice sheet for it,
`SPRINT_18_PRACTICE_2026-12-27.md`, sha256 `de44dc5ffb8867a49fc4480a752a8cf607e25a009d9f18ee9a43ad1bbdc75ca5`.

## Codex review round 2 · the round-2 candidate

Round 2 on `3aa7e1b` verified R1-F2, F3, F4, F7, F10 and F15 and found a regression in R1-F10's repair (R2-F1). The product
changed once more (`4436f15d`); every round-2 run below uses that product.

**Round-2 candidate**: product source as `4436f15d` (unchanged since through `5d9b5216`), DLL sha256
`8663600dcdd421000f0b3bb505f091c94d20abc87130c82782b525d49c60e8d6` (MVID `3cfdb82e-70fb-4960-8d7e-2d7496e4abcb`) in every
round-2 run. The frozen block above (`9dd4f75`, DLL `ad31f098…`) is the previous product; it is not rerun in full (the
reviewer asked for targeted evidence, not the whole matrix again). The changes since it:

- R2-F1: the handoff stop of a running native walk (R1-F10) applies only to a genuine replacement. A descent or landing that
  adapts the same move (a low passage's hold, the walk to an area exit: `keepingWalk`) leaves the walk going.
- R1-F1: a Flight order that replaces the flyer's course (a new order, a formation slot, a height change) lapses a climb
  offer made before it, even after that order has finished; a held panel press acts only if no command, replacing order or
  mode change came between press and release (`PanelView.Situation`; tests in `PanelViewTests`).
- R1-F9, R1-F11 (diagnostics, off unless the lab turns them on): the committed order's record carries its unit, serial,
  approved speed and launched move; an ordered handoff event trace records each movement tick with its command, position,
  review hold and pending confirmation, the ticks the review held back, the aim's notes, expiry, cancellation, commit and
  retirement. Formation markers and slot clovers are counted.

**Verifier and harness** (`9cb275b1`, `9ccfc2ac`, `5d9b5216`):

- Q4 (b) takes the approved speed from the commit event that ends the hold (the record's own reading can be a frame early),
  checks its unit, and requires the first moving tick after it to run the move it launched; the allowance is derived from
  that speed. The observed speed stays an independent check within 5% (the frozen records differ by up to 4.5%: 2.975 to
  3.064 m/s at 3.048, 5.824 to 6.089 at 6.096).
- The handoff hold runs from the first review-held frame or event to the decision: no tick moves the flyer or changes the
  turn's movement or balance; the first moving tick after an expiry runs the outbound, after an in-time click the committed
  move. The first click's own route search is pending without a hold (the outbound goes on, as `request.advance > 0`
  requires).
- Moving pad: the press observed inside the product's own read of it; the timing observation strictly 0.20-0.30 s; the
  order owner and the selected character by identity; the column mark along the flyer's measured step vector; the press
  held until the confirmation is decided.
- Formation: each one-member control from a member shown travelling on the group's order, with destination controls off
  and on, a material replacement (3 m or more from its group slot, reached by one order), markers and clovers counted, the
  selection asserted; a cutscene lock during a trial is a failed setup; FormationTake also runs here.
- Climb: both flyers' offers displayed; the turn-based aimed click's own refusal with no move and no change of balance or
  height; the flight serial read before the first switch; the game clock from the switch into real time to A's clear
  bounded by a round; a controller cell through gamepad flight mode.

**Runs** (all on DLL `8663600d…`; every run released its reservation with the owner profile unchanged and restoration
clean, 24 runs: 10 in `s18-r2a`, 12 in `s18-r2b`, 2 in `s18-r2c`):

| Block · commit | Scenario | FA | CotW | Reading |
|---|---|---|---|---|
| `s18-r2a` · `9cb275b1` | `s18-climb-checks-open` | `20261227T213523Z` | `213800Z` | Every check passes on both, including the new ones (both offers shown; aimed click refused "cannot fly there: a failed steep climb", no move, balance change 0; flight serial unchanged from before the switch; switch to clear 4.75 / 4.73 s of game time). Not shown: the controller cell (gamepad flight mode did not open: the game was in mouse controller mode) and the real-time aimed attempt. |
| `s18-r2b` · `9ccfc2ac` | `s18-climb-checks-open` | `230755Z` | `231042Z` | As r2a. The controller cell, now in the game's gamepad controller mode, still not shown: the flight-mode button opened nothing in real-time combat. **Blocked after two attempts**; on the practice sheet. |
| `s18-r2a` · `9cb275b1` | `s15-turn-wings-open` | `214056Z` | `214503Z` | Harness: every check passes except the pending sample, not shown (outbound no longer running at the press). Recorded verifier, first failing predicate "inTime moved or was charged during its hold (events)": the hold was taken to start at the first click's route search, during which the outbound legitimately moves (corrected in `9ccfc2ac`); not reached: the rest of in time, late, untaken, the level reversal with Q4 (b), the three turn prices and the balance between orders, the moving climb's deferred launch, handoff and redirect accounting, and the timed keys. Replayed with the corrected verifier: both records pass the whole movement verifier (in time, late, untaken, level reversal, Q4 from the commit event). |
| `s18-r2b` · `9ccfc2ac` | `s15-turn-wings-open` | `232209Z` | `232619Z` | First failing predicate "native outbound late missing shown": the late sample's return preview had not started its route search when the harness clicked (eight frames after the aim began; six or seven elsewhere); not reached: the rest of late, untaken, the level reversal with Q4 (b), the three turn prices and the balance between orders, the moving climb's deferred launch, handoff and redirect accounting, and the timed keys. In time passes with the events. Attempt 1 of 2. |
| `s18-r2c` · `5d9b5216` | `s15-turn-wings-open` | `20261227T235835Z` | `20261228T000248Z` | Attempt 2: every check passes except the pending sample (not shown, as on every run); the movement verifier reports nothing on both: in time, late, untaken, level reversal and Q4, with the hold judged on the product's events and the approval on its commit event. |
| `s18-r2b` · `9ccfc2ac` | `s15-turn-wings-pilot-open`, `s15-turn-spell-open`, `s15-turn-spell-pilot-open` | `233051Z`, `233549Z`, `234033Z` | `233307Z`, `233802Z`, `234243Z` | Pass on both stacks, with Q4 bound to the commit event and its launched move. |
| `s18-r2a` · `9cb275b1` | `s15-pad-open` | `214937Z` | `215324Z` | Every harness check passes; the verifier passes everything up to controller turn 2, including every moving-stick clause under the R2 rules (press at its poll, timing inside 0.20-0.30 s, owner and selection identities, column vectors), and stops at the paused trial ("bad combat pad pending": not paused by the game), as before. |
| `s18-r2a` · `9cb275b1` | `s18-formation-open` | `215732Z` | `220129Z` | Pass on both: side cells, stop one (destinations off: the Wings flyer stops where it is, the others reach their slots), replace one off and on (one order, the Fly recipient at its new point, the others in their slots, no marker or clover), FormationTake. Fail: the four original cells (cutscene); stop one with destinations on: the game's `KressleDialogue` locked controls and interrupted all three during the trial (setup). |
| `s18-r2b` · `9ccfc2ac` | `s18-formation-open` | `231347Z` | `231744Z` | Stop one off, side cells and FormationTake pass. Stop one on and replace one off and on fail: both trials were sent to the same point (harness, `9ccfc2ac`), so the affected member never travelled. Stop one with destinations on is **blocked after two attempts**; the replace-one readings of r2a stand; the corrected harness (`5d9b5216`) has not run. |
| `s18-r2a` · `9cb275b1` | `s16-indoor` | `220549Z` | `220816Z` | Every check passes except "indoor arch turn", not shown as in Sprint 17 (the click was not on the flyer's own turn). It is the only lab cell that reaches R2-F1's path (a ground-click native walk held for a passage on the flyer's turn, destination controls off); it recorded no handoff stop (`nativeWalksStoppedDuring` 0) but never reached the hold. R2-F1's repair is therefore shown in code and unobserved natively; on the practice sheet. |

**Owner receipts (R1-F14)**: private candidate ZIP `KingmakerFlight-0.1.5-s18-candidate-9ccfc2a.zip`, sha256
`0c721d6ad7fb812daa425f62937bf02ec1d983f73afde98717fc69b6078e3245`, reopened after writing: two entries,
`KingmakerFlight/Info.json` (307 bytes, sha256 `6ab44cc428484db71b44fa820124bc82a82e7426f0515f87cdfcf458f61370c8`, the same
Git blob as `Info.json` at `9ccfc2ac` and `5d9b5216`; Id KingmakerFlight, Version 0.1.5, entry `KingmakerFlight.Main.Load`)
and `KingmakerFlight/KingmakerFlight.dll` (734 208 bytes, sha256 `8663600d…e8d6`, equal to every round-2 run's DLL). It
replaces the `9dd4f75` package (sha256 `ba448322…4255`, DLL `ad31f098…`). The private ten-minute practice sheet for this
package, `SPRINT_18_PRACTICE_2026-12-27.md`, sha256 `4d6a921469385a86f8f85ae14d9c1a6a675b668e672db9feeb79c5e8247c6bec`.

## A · the same Fly checks for direct and aimed climbs

**Reproduced on the base** (`claude/flight-s18-base-repro` at `c2334b1`: base product `33091ee` plus the lab cell; run
`20261227T144240Z`, FA):

- A1: in real-time combat, with the pilot on and destination controls off, the first Page Up was accepted at once
  ("altitude pending"): no offer, no roll.
- A2: after a direct climb failed on the flyer's turn-based turn (one roll, one failure), the climb key in real time was
  accepted with no refusal and no roll: the failure did not lock across the switch.
- Attempt 1 on the base (`20261227T142250Z`) was a lab setup failure (the fight ended before the first press; the Ctrl aim
  never started) and is not a reading. The rest of attempt 2 is not a reading either (see "Lab corrections").

**Cause** (code): the direct control context supplied the climb gate only on the flyer's own turn-based turn; a failed
direct climb marked only the turn record, not the cross-mode lockout; one pending key confirmation was kept for all flyers,
so a press over two selected flyers overwrote the first flyer's offer; a confirmation was not bound to the combat mode.

**Change** (`13469e7`, `1ca4771`, `d6afb62`, `969231f`, `1c088b6`):

- One eligibility rule for the pilot's checks (Core `ManeuverEligibility`): the flyer's own turn-based turn or real-time
  combat. Keys, the flight panel and the controller through it, and aimed orders all ask it. Turn budgets, five-foot steps
  and native-move suppression keep their turn-based scope (`PilotAppliesTo`).
- A failed direct climb records the cross-mode lockout as an aimed failure does. In real time the refusal, the aimed
  label and the combat log say "until this flyer completes a round of combat time"; in turn-based combat, "next turn".
- Key offers per flyer (Core `ClimbConfirmations`), bound to flight, terms, combat mode, turn, height, rise, risk, the
  order they were offered over, the unit's command epoch (any command run or interrupted that Flight did not issue) and
  the mode epoch (any mode change in between); tests in `ClimbConfirmationTests`.
- The flight panel records a climb as offered only on frames where the climb gate would allow it; a frame shown refused
  never counts as the earlier frame a confirmation needs.
- A climb confirmed over a moving walk follows that walk's own stopping step (Core `StoppingStep`: once, within the
  frame's step, along the walk's heading) instead of ending as a 5 cm sideways move.

**Cell** `s18-climb-checks-open` (two Wings flyers, pilot on, destination controls off, Flight's own checks on fixed dice,
real-time combat against an acting enemy, the flyers' party AI held by skipping its brain tick):

| Block · commit | Runs | Reading |
|---|---|---|
| `s18-c2` · `922071f` | `20261227T145419Z` FA, `145628Z` CotW | Pass: exploration unchanged, real-time offer (old walk kept moving), two selected (two own offers, two rolls), panel, failure (one log line), second flyer, lock to turn-based. Fail: real-time success (climb ended by the walk's stopping step); lock to real time (key part matched, real-time Ctrl aim never appeared). |
| `s18-c3` · `1f26d1f` | `152015Z` FA, `152227Z` CotW | Real-time success passes on both. Lock to real time failed on FA and lock to turn-based on CotW (each passed on the other stack): cause not recorded, so lockout-clear causes were added. |
| `s18-c4` · `9c0b72e` | `154050Z` FA, `154340Z` CotW | All behaviour cells pass on both, including the lock in both directions with its clearing cause (a real-time failure cleared when A's turn-based turn ends; a turn-based failure survives 8 s of pause with no round counted and is cleared by A's own real-time round). The lock-to-real-time check misreported (lab, `ad86966`). |
| `s18-c5` · `feecf17` | `172123Z` FA, `172338Z` CotW | Stale offer passes on both (walk A replaced by walk B: the next press offers again, no roll, B keeps walking). Panel after lock not made (A's lock had cleared during B's control; lab, moved to its own stage). |
| `s18-c6` · `09ccc4e` | `180413Z` FA | Every check passes, including stale offer and panel after lock (planned while locked; the confirm in the frame the lock clears is not rolled; the next confirm rolls once and climbs). |
| `s18-freeze1` · `9dd4f75` | `182005Z` FA, `190427Z` CotW | As c6 on both stacks. |

The real-time aimed attempt under the lock was not shown on any run up to `s18-r3a` (both flyers stayed selected after the
switch, and the Ctrl aim never started); with A alone selected it is shown and passes on both stacks in `s18-r3b` (see
"Codex review round 3"). A mode round trip inside the 5 s window is not reachable natively (the switch outlasts
it) and is unit-tested through the mode epoch.

## B · redirect with the controller while the old order moves

**Cause** (retained `s15-pad-open` runs `20261225T193720Z`, `211928Z`, `230329Z`, `20261226T004816Z`): the moving order had
no owner ("exploration walk not at the flyer (broken: moved 0.105-0.151 m between ticks (over 0.101-0.131 m))"), so no
route was requested (`requests` 0). The game's movement controller copies the agent's position into the unit's only after
`TickMovement` returns; Flight's tick hooks read the unit's position, so the whole step appeared between ticks and was
judged against the next frame's delta. The per-tick trace (`a2fd644`, now off by default) shows it: at each tick's end the
agent is one step ahead of the unit's data position (0.099-0.152 m), and with the fix the next tick begins with no gap.

**Change**: the walk's tick is judged on the agent's own position (`922071f`); the column's height change follows the
walk's stopping step (A).

**Measurement** (`09ccc4e`): for each trial, first green as it happens, a timing observation at 0.20-0.30 s after release
(more than 0.5 m along), and the press, each with the running command's identity, its owner and the selection; the flyer
still moving on the command that was running at first green; the old endpoint at least 1 m away. The column's mark may
trail the flyer by the recorded step of that frame's movement tick plus 0.01 m. The paid landing is ordered by frame. The
paused paid trial requires the game's own pause at the shown frame and at the press.

| Block · commit | Runs | Reading |
|---|---|---|
| `s18-c2` · `922071f` | `20261227T145859Z` FA | Reverse, column, stop pass the cell's checks (first since Sprint 15): one request each, first green 0.21 and 0.23 s while moving with 4.7-6.1 m to go. Column arrived at 2.47 m, not 3.47 m. |
| `s18-c3` · `1f26d1f` | `152503Z` FA, `152647Z` CotW | Same; column "moved 0.152 m sideways" (a second path bypassed the stopping step). |
| `s18-c4` · `9c0b72e` | `154651Z` FA, `155013Z` CotW | Every check of the cell passes on both, including the column (3.47 m), landing, recording and the controller turns. |
| `s18-c5` · `feecf17` | `172611Z` FA, `172952Z` CotW | Cancel while moving passes (B dismisses the new offer; the old order arrives at its own point; nothing else committed). FA: the stop trial's old 0.45 s observation at 0.506 s (restructured). CotW: paused trial not paused (below). |
| `s18-c6` · `09ccc4e` | `180640Z` FA | Every moving-stick clause passes (timing 0.25-0.27 s, 0.52-0.90 m along, same command at first green, timing and press, one selected). Only "bad combat pad pending". |
| `s18-freeze1` · `9dd4f75` | `182545Z` FA, `191043Z` CotW | See the frozen block: FA one long frame; CotW as c6. |

**Open: the paused paid trial.** On every run that recorded it (`172952Z`, `180640Z`, `191043Z`) the game was not paused at
the shown frame or at the press although the harness requested it: the game does not hold a requested pause in the lab's
turn-based acting turn. The climb then moves and is charged (0.21-0.23 m), which says nothing about motion under a real
pause. This is a setup failure, not a reading; two candidate attempts used. On the practice sheet.

Not shown: physical controller delivery (the lab drives the pad by virtual input).

## C · a mixed formation after the player changes selection

**Cause** (`s18-formation-open`, `20261227T152852Z` FA; `155422Z` FA and `155720Z` CotW): in all four original cells
(destination controls off and on, selection swapped to the walker and held) the area's dialogue cutscene `KressleDialogue`
runs its "Lock controls" command at one point of the travel back past the start: the game sets its cutscene lock and on the
next frame interrupts the commands of every controllable character, the walker included, and releases the lock two frames
later. The walker misses its slot by 1.8-4.1 m, the flyers by 0.37-2.7 m. The selection change is irrelevant (held and
swapped cells are identical). Flight stops the flyers as the game stops the walker; no product change. This accounts for
the Sprint 15-17 formation misses (up to 3.29 m) recorded in `docs/evidence/s17/FREEZE-2.md`.

**Away from the trigger** (cells redirecting sideways): `formation off-side` and `formation on-side` pass on both stacks
in `s18-c4`, `s18-c5` and `s18-freeze1`: the walker keeps its native slot and both flyers reach their own slots at the legal
heights after the selection swap, every member within 0.05 m, no member interrupted, and no movement, search or
replacement during pause.

**One member** (`37f1f00`, `09ccc4e`): `formation stop one` (Stop on one flyer while the group travels: it stops; the
others keep their slots; no stale order returns to it) and `formation replace one` (a new destination for the Fly
recipient alone, with it alone selected: it goes there; the Wings flyer and the walker keep their own slots; one order; no
leg or marker left) pass on both stacks in `s18-freeze1` (stop one also in `s18-c5`).

## D · what the player spent

- D1: the reversal's verifier derives Q4 (b) itself (`ecf4162`, `981e2f0`): the allowance max(0.10 m, 0.05 s x speed)
  from the speed in the accepted order's approved terms, which must equal the charge's speed reading, the flight speed
  read after the movement and the speed observed over the return's sampled frames; the charge no more than the quote plus
  that allowance. Rejected in the tests: the pilot-off sample (quote 4.05 m, charge 4.45 m, reported 0.41 m), an inflated
  allowance whose spend fits, a missing, invalid or foreign speed, a correlated wrong speed (3.5 m/s on both live reads)
  and a speed changed after acceptance; a 4.20 m charge with the correct 0.1524 m is accepted.
- D2: the climbing return after an ordinary native walk. The per-frame trace (`61db941`, run `20261227T150141Z`) showed the
  game agent's own reversal: the new command's first tick stepped 0.112 m outward on the old heading and the next charged
  0.107 m with no motion, G = walk + 2 - quote = 0.47 m against the unchanged 0.2 m bound. **Fixed** (`f9c80bf`): when a
  Flight order replaces a running native walk in turn-based combat, the walk's agent is stopped, as Sprint 16's R34 does
  for Flight's own legs. After the fix G = 0.020 m (`20261227T173859Z` FA) and -0.032 m (`174243Z` CotW); both records, and
  both `s18-freeze1` records, pass the whole movement verifier.
- Expired holds (`981e2f0`, `09ccc4e`): the handoff is sampled every frame from before the hold, with the product's own
  pending state. Late and untaken requests are judged frame by frame: no motion or charge on any frame while the
  confirmation is pending, then the original command. The in-time click keeps the old drift, held-time and held-debit
  clause.

## Codex review round 1 · corrections

Round 1 on `969231f` required fifteen corrections. Each is addressed on this branch:

| Finding | Correction |
|---|---|
| R1-F1 offers survive replaced commands and mode changes | Command and mode epochs on every offer (`1c088b6`); stale-offer cell (`feecf17`). |
| R1-F2 a refused panel climb recorded as allowed | Panel offers recorded only on frames the climb gate allows (`1c088b6`); panel-after-lock cell (`feecf17`, `09ccc4e`). |
| R1-F3 real-time risk hidden, log says next turn | Real-time label carries DC, chance and the round wording; the log's blocked line names the mode (`1c088b6`). |
| R1-F4 stopping step too permissive | Followed once, inside the movement tick, within that frame's step, along the walk's heading (`1c088b6`). |
| R1-F5 climb cell incomplete | Stale offer, combat-log delivery, panel after lock as its own stage, A's own clear (`feecf17`, `09ccc4e`); the real-time aimed attempt remains not shown (A). |
| R1-F6 moving-pad timing | Three observations with command identity (`09ccc4e`); B. |
| R1-F7 paused trial | Observed pause required (`981e2f0`); still open as a setup failure (B). |
| R1-F8 formation one-member controls | Stop one and replace one (`37f1f00`, `09ccc4e`, `9dd4f75`); C. |
| R1-F9 Q4 from live reads | Approved terms and observed speed (`981e2f0`); D1. |
| R1-F10 climbing return over the bound | Product fix (`f9c80bf`); D2. |
| R1-F11 handoff trace too late | Frame sampler from before the hold with the product's pending state (`981e2f0`, `09ccc4e`). |
| R1-F12 retained-record accounting | The table below. |
| R1-F13 frozen block | `s18-freeze1` above. |
| R1-F14 owner handoff | Private candidate ZIP verified against this DLL and manifest, private practice sheet; carry-forward below. |
| R1-F15 diagnostics allocate per tick | The walk-tick trace is off unless the lab turns it on (`1c088b6`). |

## Verifier changes reproduced on retained records (R1-F12)

Each changed clause was first run on the retained records that motivated it; historical verdicts are not re-judged and
stay as recorded. The verifier runs on every record whatever the harness checks say, in a fixed order, and stops at its
first failing predicate: "original reading" is that recorded predicate, "replay" a reading made later with the changed
rules, and "not reached" the independent checks after the first failure.

| Clause (change) | Records | Original reading | Corrected rule on the same record |
|---|---|---|---|
| Moving stick: first green 0.20-0.30 s and 0.5 m along at that instant (now: first green after the 0.15 s dwell for route trials, a separate 0.20-0.30 s timing observation with 0.5 m along, and the press, each on the same running command) | Retained `s15-pad-open` 20261225T193720Z, 211928Z, 230329Z, 20261226T004816Z | First failing predicate `missing moving controller trials`: the harness recorded the reverse trial and then stopped at its failed check, so the record holds one trial of the three the verifier requires (reverse: route requests 0, preview never shown in 1.52 s, the old order active, owner none: "exploration walk not at the flyer (broken: moved 0.105-0.151 m between ticks (over 0.101-0.131 m))"). Not reached: every moving-stick clause and both controller turns. | Not evaluable on these records: the one recorded trial never showed a preview (no first green), and the other two were never run. New measurements: `20261227T145859Z` .. `180640Z`. |
| Moving stick, column trial: the same dwell | `20261227T154651Z` FA, `155013Z` CotW | First failing predicate `bad moving stick trial 1`: first green 0.000 s (the column's D-pad edit searches no route); not reached: the column mark, the stop trial, both controller turns. | Passes on replay (the dwell applies to route trials). |
| Column mark within 0.05 m of the flyer (then: within the recorded step + 0.01 m; now, Codex R2: behind the flyer along its own measured step vector in that tick, by at most that step + 0.01 m, within 0.01 m of its line) | same | Replay with the dwell repaired: `vertical mark left behind`, 0.1524 m = 3.81 m/s x 0.04 s | Passed on replay under the step-length rule (an assumed step; these runs predate the field); the vector rule needs the new vectors: not evaluable on these records. |
| Paid landing ends later in game time (now: in a later frame; the landing path still shows the descent) | same; game clock checked on every retained controller turn back to 20261224T020736Z (14 records) | Replay with the two rows above repaired: `missing paid moving Y` at controller turn 1 (press and end at the same game time: the turn-based clock stands still during the turn; the same in all 14 retained turns) | Passes on replay; it then stops at controller turn 2's pending flag (the paused trial, below). |
| Paused paid trial (now: the game's own pause observed at the shown frame and the press) | `20261227T172952Z` CotW, `180640Z` FA | First failing predicate `bad combat pad pending` at controller turn 2 (requested pause only; drift 0.21-0.23 m, debit 0.41-0.46 m, not pending), after the opposite edits, routing, moving Land, every moving-stick clause and controller turn 1 passed (they run first) | Fails as a setup on replay: `pausedAtShown` and `pausedAtPress` false. Not reached: that trial's edit origin and price and its paid landing. |
| Q4 (b): positive allowance from the product (now: the allowance derived from the approved order's speed, equal to the charge's speed reading, the later flight speed and the observed speed) | 40 retained s15-turn records with a speed, 20261226T073044Z .. 20261227T032613Z | Recorded allowance = product's figure | Every recorded allowance equals max(0.10, 0.05 x speed); every charge within it (largest +0.181 m on the spell). These records have no approved terms or observed speed (new fields): not evaluable under the full rule. |
| Climbing return, in time: abs(walk + 2 - quote) <= 0.2 m (unchanged) | `20261227T150141Z` (before R1-F10) | First failing predicate `unverified in-time default redirect` (0.472 m); not reached: the late and untaken samples, the level reversal with Q4 (b), the three turn prices and the balance between orders, the moving climb's deferred launch, handoff and redirect accounting, and the timed keys (readings present for late, untaken and the reversal, not judged) (late: held 0/0/0, no order or settlement, answer 0.020 s after the deadline; untaken: 0.117 m drift read after expiry, no order; level reversal 2.648 m charged on a 2.691 m quote, Q4 allowance 0.152 m) | Still fails on that record (the bound is unchanged). After R1-F10: `20261227T173859Z` 0.020 m, `174243Z` -0.032 m, both records replay clean through the whole movement verifier. |
| Expired holds: drift, heldTime, heldDebit <= 0.001 (now: frame-by-frame, no motion or charge while the product's confirmation is pending, then the original command; the in-time click keeps the old clause) | `20261227T173859Z`, `174243Z` | First failing predicate `unverified native outbound untaken` (drift 0.119 / 0.107 m, heldTime 0.039 / 0.035 s); not reached: the level reversal with Q4 (b), the three turn prices and the balance between orders, the moving climb's deferred launch, handoff and redirect accounting, and the timed keys | Passes on replay of the sampled frames (zero motion and charge on every pending frame, then the original outbound). Codex R2 tightened it again: at least two held rows, and the product's own ordered events from before the first click (review hold through expiry: no tick moves the flyer or changes the turn's movement or balance; the first moving tick after it is the outbound's); these records have no events: not evaluable under it. |

In the frozen block's failing records: `s15-pad-open` FA `182545Z` and CotW `191043Z` as in the frozen table (their first
failing predicate and what was not reached); the c6 record `180640Z` on the same product passes everything up to the
paused trial. The s18 cells, `s15-turn-wings-open`, `s17-lifecycle`, `s07-checks-open` and `s16-orders-open` evaluate
every harness check (none stops at the first failure); on the two `s15-turn-wings-open` records the movement verifier ran
and reported nothing.

## Carried forward, unresolved

- Moving and spent Acid Splash.
- Outdoor gathering.
- Call of the Wild Shift.
- True controller doorway traversal.
- Real-time cancellation after disable.
- Saving during the grounded passage walk.
- The paused paid controller edit in turn-based combat (the game does not hold the lab's pause there).
- The original formation cells past the dialogue trigger (the game's cutscene lock; not Flight).
- The original controller confirmation of a climb in real-time combat (blocked: in this cell the controller's input is
  not available to Flight, `GamepadAvailable` false).
- One formation off-side miss on CotW (`s18-r4a`): the Fly recipient's move ended "Interrupt" 0.93 m short with no recorded
  cause; not repeated in `s18-r4b`.
- FormationTake's own verifier (from `s15-formation-open`): it rejects every retained take back to 2026-12-25 on this game
  and harness except one ("stationary member"; once "wrong change of course"; it passed once, `s18-r4a` CotW `025940Z`); the
  harness's own take check passes.
- R2-F1's held native walk through a passage on the flyer's turn (shown in code; the only lab cell that reaches it, the
  turn-based arch, never gets the flyer's turn), and with it Pro F1's return after the passage's descent (fixed in
  `b88e8ade`, organised as Core.WalkOwnership in `a308a7be`, with an offline regression; the native arch blocked after
  two attempts, `s18-p1a`, `s18-p1b`).
- Pro's bounded follow-ups, not exercised: a direct and an aimed order after a five-foot step and a switch to real time; a
  forced stopping tick in the same direction as the normal one.
- From Sprint 16-17, still blocked: the fallen wing hit and knock-out in combat (`s17-lifecycle`), the orders lockout
  (`s16-orders-open`).
- The Sprint 7 `s07-checks-open` harness (fails identically on the base and the candidate; predates the later aim and
  settlement rules).
- Product sensitivity, not changed: Flight's interrupt hook ends a vertical order on any `InterruptAll`, even a predicated
  one that touches none of the unit's commands (reached in the lab only through an inactive party brain).

Not in this sprint: controller teleport targeting, Mass Fly, falling, monster AI, 3D spell targeting.

## Lab corrections in this sprint (not product changes)

- Base attempt 2: an inactive party brain makes the game's brain tick call `InterruptAll` on the unit, which ended every
  real-time climb; the cell now skips the flyers' brain tick.
- The pilot's roll counter includes round-end hover and wing-hit checks; the climb cell counts maneuver rolls only.
- s18 scenarios use the later sprints' own-checks verdict branch; s18-formation-open chooses the Fly spell option.
- In turn-based combat the game clock stands still during the acting turn (equal at press and end in every retained
  controller turn since Sprint 17): the paid landing's end is ordered by frame.
- The panel-after-lock cell is its own stage after a fresh lock (in c5 A's lock cleared during B's control).
- The replace-one marker reading counts drawn lines (an all-zero reading is no marker).
