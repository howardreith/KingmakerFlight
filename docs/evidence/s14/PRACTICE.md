# Practice on Sprint 14 candidate 3

Version 0.1.3, isolated and experimental. The rehearsal enables **Spell flight (experimental)** through the normal settings method and restores it afterward. Leave the pilot and destination options off. Keep the original pre-learning archive. A character that has learned standalone Fly can fail to load if Flight is removed even after landing. Practice uses only the isolated profile.

## Build and transfer

Use a clean detached practice checkout at `0f10195a8f2392cdcff9c23a987b6dd936e92a93`. The [tested hashes](CLOSEOUT.md#source-and-qualification) must match. The reader checks both the exact writer commit and the two binaries. Even a later documentation-only head cannot read this pair through the guard. Keep the protected fixture and the reservation protocol intact.

| Stack | Rehearsed writer | Rehearsed reader | Separate unused writer |
|---|---|---|---|
| Flight alone | `20261220T194418Z-s13-air-write` | `20261220T194517Z-s13-air-practice` | `20261220T195056Z-s13-air-write` |
| Call of the Wild | `20261220T195156Z-s13-air-write` | `20261220T195317Z-s13-air-practice` | `20261220T195918Z-s13-air-write` |

From that checkout, verify `git status --porcelain` is empty and `git rev-parse HEAD` matches. Run the Windows gate if the build needs to be reverified. With the lane clear, use the separate unused writer for your stack and the pinned fast-start fixture.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/runtime/Invoke-NativeGate.ps1 -Scenario s13-air-practice -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks -WriterRunId 20261220T195056Z-s13-air-write
if ($LASTEXITCODE -ne 0) { throw 'Inspect the result and restoration before proceeding' }
```

For Call of the Wild, replace that run ID with the unused provider writer and append `-WithMods CallOfTheWild`. Stop if another session holds the lane. Use a fresh matched writer for another attempt. The retry probe tests a refusal during descent and a separate grounded save. It cannot supply practice.

## Ten minutes

1. Spend two minutes checking the checkout and starting the gate. Keep the pointer near the center while the scene opens to avoid edge scrolling. Wait for the aisle clock. The five-minute practice window is read-only. Leave settings untouched. Do not save, load, travel or open the campaign menu.
2. Check the Fly recipient at 2.5 m, the Wings companion at 1.5 m and the grounded Wizard. Read the spell timer. Tap PageDown twice, separately, to reach 0.5 m. Click the central carpet beyond the hanging light. Watch the feet cross the floor seam.
3. At the far bay, try PageUp and a short Ctrl-aimed move. Check cursor flicker and the first visible frame. Land on the recipient's own command and walk. Take off again while the spell lasts. Watch the controlled descent when the spell ends. Select the companion separately and land with End.
4. Allow the clock to close the session. Reserve the last few minutes for restoration, the protected inventory check and reservation release. If interrupted, follow [the guarded recovery procedure](../../VALIDATION.md) from this checkout before another run. Never repeat an uncertain write.

## Private demonstration

| Clip | Flight frames | Provider frames | What to watch |
|---|---:|---:|---|
| `s13-demo-cast-and-takeoff.gif` | 60 | 61 | Prepared cast, no automatic lift, recipient command |
| `s13-demo-resume-and-descent.gif` | 46 | 47 | Cold resume, low passage, shortened expiry, controlled descent and separate Wings landing |
| `s13-demo-dispel.gif` | 17 | 22 | Separate Dispel Magic trial with controlled dice and descent |

The unattended practice window does not establish physical keyboard, controller or mouse delivery, Ctrl flashing, pose or first visible frame. These are owner checks.
