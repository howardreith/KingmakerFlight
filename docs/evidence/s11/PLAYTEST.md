# Try the hall and the low crossing in ten minutes

Use the guarded DESKTOP practice scenario on the **gated Sprint 11C worktree**. It runs the candidate DLL in the isolated copy and prepares both starting points in a disposable profile. Leave the ZIP closed. No campaign save or installation is needed. Close other game instances and allow the runner to reserve the copy. From the worktree root in PowerShell run

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\runtime\Invoke-NativeGate.ps1 -Scenario r01-world-practice -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks
```

Allow for startup and restoration around seven timed minutes. Use the game window and leave the runner open. Wait for **Flight lab** at the top. The setup performs a short automatic Wings check and starts you on the ground, with one selected flyer. The countdown uses real time even during pause. Stay in the area. **Do not save.** When 30 seconds remain, land, stop, close Flight and menus and unpause. A further 45 seconds is available for cleanup if necessary. Wait for the automatic change of scene or the runner to finish. A pass verifies setup and safe exit only.

## Gallery · 180 seconds · both options off

- On the red carpet in Irovetti's palace, press PageUp once for a 0.5 m hover. Press twice more, separately, for 2.5 m. With these controls each press takes effect directly.
- With the starting camera, click along the middle of the carpet toward the lower left, past the nearest fountain toward the double doors. Aim about 8 m along the carpet. Stay on the runner. Watch for drops or pops in flight. Try Ctrl + drag on the carpet. Release Ctrl before clicking to cancel.
- Press End to land. Walk a few paces farther along the carpet. Check for normal steps with no lingering floating model. Stop short of the closed door. Leave the flyer grounded for the switch.

## Watchtower · 240 seconds · destinations on, pilot off

- The flyer starts between the tower and the carts, just inside the palisade. The wall can hide the grounded model. Press PageUp once and release. Move over the toolbar, press PageUp twice more and check that the **preview** reads 2.5 m. Press Enter. Check for one climb in place.
- Point to **bare grass** just left of the tower in the starting view, inside the fence past the four supports. The route is about 6 m. Look for a red instruction to descend before crossing. A click should leave you in place. If the ground is hidden, adjust the camera and aim again. Avoid clicking the structure or the cart.
- With the pointer over the toolbar, press PageDown twice. Confirm 0.5 m with Enter. Aim at the same grass again. Click once on green, wait for arrival, then climb back to 2.5 m with two PageUp presses and Enter. Try the return the same way if time permits.
- **Original flashing check.** On clear grass keep the physical mouse steady. Hold Ctrl, wheel down one notch then up, pause between detents and release Ctrl. Look for alternating red and green, a disappearing label, unexpected zoom or a drifting footprint. Note the location, direction and height if it happens. Press Escape once to cancel. Check that plain wheel still zooms. Land with End and walk a few steps.

## Optional checks while time allows

- **Controller.** Use one unlinked flyer. Hold D-pad right for half a second and release. If grounded, D-pad up and A / Cross take off. Aim with the left stick, let it rest, then edit height with the D-pad. Try a red crossing, cancel with B / Circle, and confirm a green correction with a fresh A / Cross. Y / Triangle lands. B cancels a plan, then B closes. Release all controls.
- **Pilot.** Only while grounded and out of combat, if the mod manager is available, use Ctrl+F10 to check the separate maneuverability setting and return it to off. Leave time to close the manager. The timed exercise is exploration. The separate guarded `s09-pad-pilot-open` and `s09-destinations-pilot-open` scenarios exercise actual turn pricing and rolls with injected controls. Do not seek combat in the practice area.

Record physical results separately, including whether Enter, Escape, clicks and pad buttons reach only their intended owner. Land before saving in any future disposable session. Airborne persistence remains unsupported. See the [controls](../../CONTROLS.md) and [qualification limits](QUALIFICATION.md).
