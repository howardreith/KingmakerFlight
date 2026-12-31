# FINAL · qualification of the stacked candidate

This page records the end-of-window qualification of the stacked drafts #48–#57 (S19–S28, none merged). The owner-facing page is
[PLAYTEST-CANDIDATE.md](../../PLAYTEST-CANDIDATE.md). Version stays 0.1.6, all experimental options stay off by default, and there
is no release action.

## K1 · source

| Item | Value |
|---|---|
| Fallback (installed release) | 0.1.6, release merge `9b5cb3c`, DLL `65371d46…` |
| Stack tip before integration | S28 `2c05d55` (draft #57, parked) |
| Integration | `c0950a9` merges `origin/claude/flight-s21-recovery` (`24bbb265`) into the S28 tip. S22 was branched from S21 at `5cc0946`, before S21's round-3 correction `d5df846` (a cutscene's control lock is an interruption; observers verified), so S22–S28 lacked it. The merge was clean (11 files) and has no conflict resolution. |
| Candidate source | `e63cf9a` (integration plus the K3 documents); product DLL on this host `b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5` |
| Later commits | harness and documents only: the owner combat practice `s19-practice-open` (`11a1f89`) and its setup correction (`0091b8b`). Every later run reports the same product DLL. |

The drafts' own review state is unchanged: S20 is blocked and S19, S21–S28 are paused, each with the owner decisions on its draft.
Nothing here grants their open findings.

## K2 · batteries

| Block | Source | Product DLL | Runs | Result |
|---|---|---|---|---|
| `final-1` | `94a3790` (S28 tip before the merge) | `91763a42…` | 46 scheduled (the Call of the Wild save reader was mistyped and skipped) | every failure retained or known; `s22-formation` Take failed once (`20261230T200019Z`) |
| `final-2` | `94a3790` | `91763a42…` | the Call of the Wild save writer and reader | pass → pass |
| `final-3` | `94a3790` | `91763a42…` | `s22-formation-open` Flight alone, second attempt | Take passes; the known S22 three fail. Take is an intermittent, first failure kept |
| `final-k2` | `e63cf9a` (candidate) | `b1dd9255…` | 56 scheduled plus one relaunch (`20261231T003209Z` returned no result: Steam's start-up check failed before the harness loaded; relaunched once as the no-result rule allows) | every failure retained or known; none new |
| `final-k3` | `11a1f89` | `b1dd9255…` | the two practice sessions on both stacks | all four failed in the setup: see K3 |
| `final-k3b` | `0091b8b` | `b1dd9255…` | the same four | all pass |

The per-feature table and the retained failures are on the playtest page. Records: [records](records) (sanitized, one per run of
`final-k2`, `final-k3` and `final-k3b`). Gate and preflight receipts: [RECEIPTS.md](RECEIPTS.md).

## K3 · the playtest

- [CONTROLS.md](../../CONTROLS.md) now separates the installed release from this candidate. [FLY-SPELL.md](../../FLY-SPELL.md)
  corrects the Mass Fly and Overland Flight qualification statements.
- [PLAYTEST-CANDIDATE.md](../../PLAYTEST-CANDIDATE.md) holds the verdict, toggles, saves, recovery, two guarded practice commands
  with their first frames, a ten-minute sheet, coverage and retained failures.
- **Practice rehearsal, first failure kept.** `final-k3` on `11a1f89`:
  - `r01-world-practice` (`20261231T011853Z`, `20261231T011957Z`) failed "Gallery ready". The flyer was still at 0.5 m 17
    frames after its take-off. The setup waited a fixed 8 frames for the landing, which held when it last passed in S12 (landing
    was then immediate).
  - `s19-practice-open` (`20261231T012119Z`, `20261231T012758Z`) passed its setup, ready check, five-minute timer and calm end,
    but failed the flight-source check. That check requires a take-off bound to the Wings, and the harness made none.
- **The correction.** `0091b8b` awaits each setup step (at most 3 s) and gives the combat practice the movement practice's bound
  launch and landing. On the flyer's first turn that costs 1.0 m (12.19 m to 11.19 m), with the standard action kept. The ready
  conditions are unchanged.
- **The rehearsal after it.** `final-k3b`: `20261231T014248Z`, `20261231T015109Z`, `20261231T015948Z` and `20261231T020632Z`
  all pass. These certify setup, timers and a calm end; no hands were on the controls.

## Not delivered

- No real controller delivery and no owner input on any cell.
- No owner approval of any draft, and no release, tag or installation.
- The charter's party bar is not met: formation cells fail on both stacks.
- The S27 research and the S28 lab pilot stay lab-only.
