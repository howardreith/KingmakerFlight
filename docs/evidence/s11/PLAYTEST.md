# Try the gallery and chandelier crossing in ten minutes

Use the guarded DESKTOP practice scenario on the **gated Sprint 11C worktree**. It runs the candidate DLL in the isolated copy and prepares both starting points in a disposable profile. Leave the ZIP closed. No campaign save or installation is needed. Close other game instances and allow the runner to reserve the copy. From the worktree root in PowerShell run

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\runtime\Invoke-NativeGate.ps1 -Scenario r01-world-practice -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks
```

Allow for startup and restoration around seven timed minutes. Use the game window and leave the runner open. Wait for **Flight lab** at the top. The setup performs a short automatic Wings check and starts you on the ground, with one selected flyer. The countdown uses real time even during pause. Stay in the area. **Do not save.** When 30 seconds remain, land, stop, close Flight and menus and unpause. A further 45 seconds is available for cleanup if necessary. Wait for the automatic change of scene or the runner to finish. A pass verifies setup and safe exit only.

## Gallery · 180 seconds · both options off

- On the red carpet in Irovetti's palace, press PageUp once for a 0.5 m hover. Press twice more, separately, for 2.5 m. With these controls each press takes effect directly.
- With the starting camera, click along the middle of the carpet toward the lower left, past the nearest fountain toward the double doors. Aim about 8 m along the carpet. Stay on the runner. Watch for drops or pops in flight. Try Ctrl + drag on the carpet. Release Ctrl before clicking to cancel.
- Press End to land. Walk a few paces farther along the carpet. Check for normal steps with no lingering floating model. Stop short of the closed door. Leave the flyer grounded for the switch.

## Mansion aisle · 240 seconds · destinations on, pilot off

- In Jamandi’s throne room begin under the **South** caption. The two dark captions are disposable practice aids. Aim just below the centre of a caption, about 11 screen pixels below the box. The north and south bays are 6.5 m apart. Rotate or zoom if the chandelier or a person covers the target. Use empty floor.
- Tap PageUp and release. Hover at 0.5 m with no extra climb queued. Move over a toolbar, tap PageUp five more times and check for a **5.5 m preview** with no movement yet. Enter confirms a climb in place. Try Escape on a separate explicit preview.
- Point just below **North**. Expect red and a chandelier warning even though the far bay has headroom. A click should leave you hovering. If the message describes an unverified space, centre the pointer again. Do not force a path.
- Cancel an outstanding plan if necessary. From the toolbar, tap PageDown five times, check the 0.5 m preview and press Enter. Point just below **North** again. Look for a steady green endpoint. Click once and let the flyer finish. Watch for flashing or an unexpected landing.
- Rise to 5.5 m in the north bay and repeat toward **South**. First check refusal, then descend to 0.5 m and fly back. Rise again. Press End to land, then walk a few steps along the carpet away from the light. If a climb is unavailable, check the footprint against the caption before trying again. Stay grounded for cleanup.

## Optional checks while time allows

- **Controller.** Use one unlinked flyer. Hold D-pad right for half a second and release. If grounded, D-pad up and A / Cross take off. Aim with the left stick, let it rest, then edit height with the D-pad. Try a red crossing, cancel with B / Circle, and confirm a green correction with a fresh A / Cross. Y / Triangle lands. B cancels a plan, then B closes. Release all controls.
- **Pilot.** Only while grounded and out of combat, if the mod manager is available, use Ctrl+F10 to check the separate maneuverability setting and return it to off. Leave time to close the manager. The timed exercise is exploration. The separate guarded `s09-pad-pilot-open` and `s09-destinations-pilot-open` scenarios exercise actual turn pricing and rolls with injected controls. Do not seek combat in the practice area.

Record physical results separately, including whether Enter, Escape, clicks and pad buttons reach only their intended owner. Land before saving in any future disposable session. Airborne persistence remains unsupported. See the [controls](../../CONTROLS.md) and [qualification limits](FINAL.md).
