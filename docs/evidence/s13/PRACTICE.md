# Practice on candidate 4

Version 0.1.3, lab only. Leave the pilot and destination options off. Keep the original pre-learning archive. A character that has learned standalone Fly can fail to load if Flight is removed even after landing. Practice uses only the isolated profile.

## Build and transfer

Use a clean detached practice checkout at `0d76b141b146c1e495d6ebcd18fb7e5c774d0728`. The [tested hashes](CLOSEOUT.md#source-and-qualification) must match. The reader checks both the exact writer commit and the two binaries. Even a later documentation-only head cannot read this pair through the guard. Keep the protected fixture and the reservation protocol intact.

| Stack | Rehearsed writer | Rehearsed reader | Separate unused writer |
|---|---|---|---|
| Flight alone | `20261220T144446Z-s13-air-write` | `20261220T144555Z-s13-air-practice` | `20261220T145134Z-s13-air-write` |
| Call of the Wild | `20261220T145236Z-s13-air-write` | `20261220T145405Z-s13-air-practice` | `20261220T150011Z-s13-air-write` |

From that checkout, verify `git status --porcelain` is empty and `git rev-parse HEAD` matches. Run the Windows gate if the build needs to be reverified. With the lane clear, use the separate unused writer for your stack and the pinned fast-start fixture.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/runtime/Invoke-NativeGate.ps1 -Scenario s13-air-practice -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks -WriterRunId 20261220T145134Z-s13-air-write
```

For Call of the Wild, replace that run ID with the unused provider writer and append `-WithMods CallOfTheWild`. Stop if another session holds the lane. Use a fresh matched writer for another attempt. The retry probe tests a refusal during descent and a separate grounded save. It cannot supply practice.

## Ten minutes

1. Spend two minutes checking the checkout and starting the gate. Keep the pointer near the center of the game window. Wait for the aisle clock. If necessary, pan until both South and North are visible. Two earlier rehearsals missed the pair and failed. The five-minute practice window is read-only. Leave settings untouched. Do not save, load, travel or open the campaign menu.
2. Check the Fly recipient at 2.5 m, the Wings companion at 1.5 m and the grounded Wizard. Read the spell timer. Tap PageDown twice, separately, to reach 0.5 m. Click the central carpet beyond the hanging light. Watch the feet cross the floor seam.
3. At the far bay, try PageUp and a short aimed move. Point at a clear patch, hold Ctrl, move the mouse vertically to set height and click to fly. Release Ctrl before clicking to cancel. Check cursor flicker and the first visible frame. Land on the recipient's own command and walk. Take off again while the spell lasts. Watch the controlled descent when the spell ends. Select the companion separately and land with End.
4. Allow the clock to close the session. Reserve the last few minutes for restoration, the protected inventory check and reservation release. If interrupted, follow [the guarded recovery procedure](../../VALIDATION.md) from this checkout before another run. Never repeat an uncertain write.

## Private demonstration

| Clip | Flight frames | Provider frames | What to watch |
|---|---:|---:|---|
| `s13-demo-cast-and-takeoff.gif` | 106 | 105 | Prepared cast, no automatic lift, recipient command |
| `s13-demo-resume-and-descent.gif` | 81 | 81 | Cold resume, low passage, shortened expiry, controlled descent and separate Wings landing |
| `s13-demo-dispel.gif` | 23 | 22 | Separate Dispel Magic trial with controlled dice and descent |

The unattended practice window does not establish physical keyboard, controller or mouse delivery, Ctrl flashing, pose or first visible frame. These are owner checks.
