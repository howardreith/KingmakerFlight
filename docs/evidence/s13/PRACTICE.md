# Sprint 13 · The owner's practice: exact-commit procedure and demonstration checklist

This page describes how the owner's ten-minute practice runs against the candidate, and what the demonstration covers. The ZIP, the saves, the clips, the raw logs and every machine path stay private in the lab; paths below are placeholders.

## Which commit the practice runs on

A cold reader may only load a save made by the same clean build: the save-trial transfer rules refuse a writer whose commit, build commit, DLL or harness differs from the reader's (`scripts/runtime/FlightSaveTrials.ps1`, the writer receipt check). The practice therefore runs from a practice checkout **at the tested commit that produced its practice writers**, not at a later documentation commit, even when the DLL and harness are byte-identical.

| | Value |
|---|---|
| Tested commit (the practice checkout's commit) | `4713e6f` |
| Practice writers (unread, made for the owner on that commit) | Flight alone `20261219T045803Z-s13-air-write`; Call of the Wild `20261219T045858Z-s13-air-write` |
| Their build | DLL `d6bcf61a…`, harness `0378c57d…` (equal to candidate 3's members) |
| The practice trial on that commit | `20261219T045222Z-s13-air-practice` (9/9), reading its own producer `20261219T045125Z-s13-air-write` |

The candidate ZIP is packed from the documentation head `3f0d7c0`, whose DLL and Info.json are the tested build's; a practice checkout at `3f0d7c0` would be refused by the transfer check, so it must be `4713e6f` (or fresh writers must be made on the checkout's own commit).

## The guarded procedure (about ten minutes)

1. Confirm the lab is idle: no `runtime-state/flight-runtime.lock`, no `active-run.json`, no shared reservation.
2. In the practice checkout (`<lab>/worktrees/s13-practice`): `git status --porcelain` is empty and `git rev-parse HEAD` is the tested commit; build with `scripts/Test.ps1` and compare `artifacts/bin/Release/KingmakerFlight/KingmakerFlight.dll` with the writer's DLL hash.
3. Run the practice reader on one unused practice writer, from the practice checkout:
   `powershell -File scripts/runtime/Invoke-NativeGate.ps1 -Scenario s13-air-practice -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks -WriterRunId <practice writer run id>` (add `-WithMods CallOfTheWild` for the Call of the Wild writer).
   The gate stages the isolated test copy with a fresh profile, loads the writer's exact archive cold, checks the lit Fly command, then hands the game to the owner for five minutes with the clock drawn. Nothing is driven by the harness during the window.
4. In the window: the recipient is aloft on the Fly spell at 2.5 m (the Wings companion at 1.5 m). Use the Fly command, Ctrl aim, Shift step and the height keys; pass under the chandelier; let the spell end and watch the controlled descent; land the companion.
5. When the window closes, the gate restores the copy, the profile and the loader settings, verifies the owner inventory against its baseline and releases the lock and the reservation. Expected: verdict passed, "restored and released".
6. Rollback: if anything is interrupted, run `scripts/runtime/Invoke-NativeScenario.ps1 -RecoverOnly` from the same checkout before anything else. Never repeat a write whose outcome is uncertain.

A practice writer is used once; each reader run consumes it.

## Owner practice is not the retry probe

`s13-air-retry-write` is a qualification cell, not owner practice: on the spell at 2.5 m the spell's end is made to arrive (test setup) and a save requested during the descent is refused before any slot is prepared; it then saves on the ground. It is credited in the qualification table and never handed to the owner.

## Demonstration checklist

| Clip (private, in the run's evidence) | Covers | Recorded on the tested build |
|---|---|---|
| `s13-demo-cast-and-takeoff.gif` | A Wizard learns, prepares and casts Fly on a wingless companion; the companion stays on the floor until the Fly command takes off | Yes: Flight alone `20261219T043748Z` (46 frames), Call of the Wild `20261219T044204Z` (43 frames) |
| `s13-demo-resume-and-descent.gif` | After a cold restart: resumed at 2.5 m on the same spell, the pass under the chandelier, the spell's end and the controlled descent, the companion landing | Yes: Flight alone `20261219T043845Z` (47 frames), Call of the Wild `20261219T044322Z` (46 frames) |
| A separate dispel | A Dispel Magic ending the spell in flight and the controlled descent that follows | **Not recorded yet.** The dispel is measured natively (`s13-fly-descent-open`, forced dice, both stacks) but no clip is captured. Next action: add a captioned clip to the dispel cell of `s13-fly-descent-open` and requalify that cell |

Owner observations that no clip or run replaces: physical keyboard, mouse and controller delivery, the real Ctrl cursor flashing, the Shift step, the first visible frame and pose.
