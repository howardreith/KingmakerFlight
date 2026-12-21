# Try the cold reload in ten minutes

Use the clean DESKTOP Sprint 12 worktree and a **candidate 4** writer run ID from the private handoff. Start with Flight alone. For a separate modded session, change to the matching modded writer ID and add `-WithMods CallOfTheWild` to the command. Never mix stacks or revisions. Keep the ZIP closed. The gate uses the disposable copy, checks the master and target roster, takes the shared reservation and restores the copy. Allow startup and shutdown time outside the five-minute practice window.

## Before the restart

Close other Kingmaker instances. Check the handoff's images. The first shows a real 2.5 m hover and a lit Red Draconic Wings slot on the southern carpet. The archive belongs to a completed run whose game process has exited. The source archive stays private and unchanged.

From the exact worktree in PowerShell, set `$writer` to the **matching indoor writer run ID** in the handoff. Do not pass a file or a profile. Run

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\runtime\Invoke-NativeGate.ps1 -Scenario s12-practice -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks -WriterRunId $writer
```

If a gate refuses the writer, keep the evidence. Do not copy the save yourself. A new build needs its own successful `s12-indoor-write` run. Never rerun an uncertain write. An interrupted transaction needs [normal recovery](../../NATIVE-RESERVATION.md).

## During the countdown

Wait for **Flight lab / Aisle / resumed**. Both experimental options should be off. This is a read-only play session. Leave the loader settings alone. Do not save, quickload, change areas or open the campaign menu.

1. **First minute.** Before moving, look for a ground pop, unexpected walking or an unlit Wings icon. The flyer should already hover over South with a relaxed pose. Select the companion, then the flyer. The companion should stay grounded.
2. **Next two minutes.** Press PageDown twice, separately, to descend from 2.5 m to 0.5 m. Unpause if needed. Click the carpet at North under the far label. Watch the feet and movement through the hanging light. Press PageUp twice after stopping.
3. **Fourth minute.** Still at North, press PageDown twice, separately, and check the flyer is back at 0.5 m. Then fly back beneath the light toward South and stop there with the flyer still airborne. Select the flyer. Hold **Ctrl** over a separate, reachable patch of clear carpet on the same side of the light, sweep the mouse slowly up and down between legal heights, then release Ctrl without clicking. A brief pale search cue is expected. Once the route is ready, note any repeated red/green alternation separately from flight height or pricing. Ordinary cursor movement without Ctrl does not test this. Leave both options off in this session. A Ctrl + wheel check belongs in a separate session with destination controls enabled.
4. **Last minute.** Click Wings to land, confirm the active mark goes dark and walk away along the carpet. Close any menus and stop moving with at least 15 seconds remaining.

Wait for the game to exit and the gate to report restoration and release. The automated practice result checks the starting state, labels, safe end and cleanup. The owner judges visibility, real input and comfort. Real controller delivery remains a separate manual check. Keep valuable saves out of the experiment.
