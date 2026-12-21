# Candidate 5 practice · Fly after adding Call of the Wild

Use only the disposable Flight lab. Keep the untouched pre-learning fixture. Flight must remain installed for books with standalone Fly, even after landing. There is no save migration or removal guarantee. A book that already contains both IDs keeps both.

## Replay the choice

On the lab machine use the clean detached candidate 5 checkout at `d4e13e5e10d5f19082c5b2e7999f3d1ad9e9c4ea`. The guard checks the exact source, binaries, stack and fixture. Each invocation reserves the lab and uses a separate profile. Stop for unexpected dialogs, restore errors or failed receipts. Use only the guarded entry point.

The following command uses the already verified standalone writer `20261221T035247Z-s13-learn-write`. It loads a copy with the pinned provider and runs a read-only level-up trial with Spell flight off.

```powershell
if ((git rev-parse HEAD) -ne 'd4e13e5e10d5f19082c5b2e7999f3d1ad9e9c4ea' -or (git status --porcelain)) { throw 'Wrong checkout' }
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/runtime/Invoke-NativeGate.ps1 -Scenario s13-learn-added -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks -WriterRunId 20261221T035247Z-s13-learn-write -WithMods CallOfTheWild
if ($LASTEXITCODE -ne 0) { throw 'Check the run and restoration before continuing' }
```

Look for both successful recasts, a refusal with no slot spent, and another spell learned in the very same slot. The Wizard's separate Sorcerer book still learns provider Fly. The automated trial calls the controller and inspects choice data. Let it finish without input.

For a read-only cold check of the already saved results use the same checkout, fixture and provider arguments, replacing the scenario and writer together.

| Spell flight at selection | Scenario | Matching writer |
|---|---|---|
| Off | `s13-learn-pair-off-read` | `20261221T035606Z-s13-learn-pair-off-write` |
| On | `s13-learn-pair-on-read` | `20261221T035846Z-s13-learn-pair-on-write` |

Both loads start with the normal default-off setting in a fresh process. The option in the table describes the earlier choice. The books should contain standalone Fly and the alternate spell. Expect both stored shortcuts and spell resources to match the writer.

## Human checks still open

Rendered desktop and gamepad choice rows, focus order and pointer delivery require a human session with an appropriate isolated level-up fixture. The expected behavior is no second Fly for the original Wizard or Sorcerer book and one provider offer for a fresh book. A fully disabled Flight leaves provider choices to the game. Avoid learning a second ID while disabled.

For fixed-stack flight practice use the [candidate 4 sheet](PRACTICE-4.md) with its own exact checkout and its own writers. Keep those two stacks separate. Pose, cursor flicker and first visible frame remain human checks.
