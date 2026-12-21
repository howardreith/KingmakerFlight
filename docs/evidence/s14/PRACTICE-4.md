# Candidate 4 practice

Use the dedicated isolated Flight lab only. [Tested build and limits](CORRECTIONS.md). The rehearsal switches Spell flight on through its ordinary settings call and restores it at the end. Do not change settings, save, load, travel, or use an existing campaign. Keep a pre-learning archive. The standalone spell needs Flight installed.

## Match the build

Use the clean detached practice checkout at `288184bdedcf539b2f9a929fec7f8aa49ab27cee`. The guard requires this exact commit, DLL, harness, fixture and mod stack. The documentation head will not match. The following run IDs are local to the isolated test machine.

| Stack | Rehearsed writer | Rehearsed reader | New unused writer |
|---|---|---|---|
| Flight | `20261221T015247Z-s13-air-write` | `20261221T015355Z-s13-air-practice` | `20261221T015942Z-s13-air-write` |
| Call of the Wild | `20261221T020049Z-s13-air-write` | `20261221T020217Z-s13-air-practice` | `20261221T020825Z-s13-air-write` |

Both rehearsals passed 10 checks. Both new writers separately passed receipt, archive and transfer verification. With the lab free, run the following from the matching checkout for Flight alone.

```powershell
if ((git rev-parse HEAD) -ne '288184bdedcf539b2f9a929fec7f8aa49ab27cee' -or (git status --porcelain)) { throw 'Wrong practice checkout' }
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/runtime/Invoke-NativeGate.ps1 -Scenario s13-air-practice -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks -WriterRunId 20261221T015942Z-s13-air-write
if ($LASTEXITCODE -ne 0) { throw 'Check restoration and the run result before continuing' }
```

For Call of the Wild, substitute its unused writer in the table and append `-WithMods CallOfTheWild` to the gate command. Stop on contention or an unexpected prompt. After an interruption use the [guarded recovery procedure](../../VALIDATION.md). Never repeat an uncertain write.

## Five-minute read-only window

1. Center the pointer while the aisle loads. Check the recipient at 2.5 m, the companion on Wings at 1.5 m, and the Wizard on foot. Look for the timer and any first-frame jump.
2. With the recipient selected, tap PageDown twice, separately, to reach 0.5 m. Click the central carpet beyond the hanging light. Watch the feet at the floor seam.
3. Try PageUp and a short Ctrl-aimed climb. Watch for cursor flicker. Try a press on the other source's icon if present. An unavailable command should leave the climb alone.
4. Land with the recipient's timed Fly command, walk, then take off again before expiry. Watch the controlled descent. Select the Wings companion and land with End.
5. Let the timer finish. Allow time for the copy to restore and the reservation to release. Confirm the native gate passed. The outdoor turn-based landing budget experiment is separate from this practice.
