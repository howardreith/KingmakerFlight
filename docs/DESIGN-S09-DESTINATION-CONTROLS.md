# Sprint 09A destination controls

This experimental mouse and keyboard option gives one selected, player-controlled airborne flyer a destination and an optional destination height. It defaults to off, separately from the maneuverability pilot. The owner’s isometric flight and swimming research favors familiar horizontal movement, a stable destination while editing height, and a vertical-only shortcut.

| Input | Intended result |
|---|---|
| Hover empty floor | Preview level travel at the current height. A neutral current-position mark is a no-op. |
| Left-click a valid world move | Confirm the order shown before this press. A refused order shows the reason. |
| Ctrl + wheel | Pin the current world column on the first height edit. Each wheel step edits height by the existing increment within the existing altitude limits. Releasing Ctrl keeps the preview. |
| PageUp / PageDown in flight | Start at the flyer’s own horizontal position if there is no explicit plan, even over the toolbar. Further presses edit the plan. Grounded PageUp and Wings retain their takeoff behavior. |
| Enter | Confirm a previously displayed explicit plan in ordinary play. Hover feedback alone leaves Enter with the game. |
| Escape | Cancel an explicit plan or pending confirmation. That press belongs to Flight through release. A new Escape can open the menu. |
| End or Wings | Use existing explicit landing controls. Empty-floor movement preserves flight. |

### Preview and input ownership

An explicit plan keeps its altitude when the destination moves. Retargeting requires more than **6 screen pixels** of intentional movement from the latched sample. Camera motion with a stationary pointer preserves a latched world column. On return from UI the first world sample establishes a new pointer baseline. An input-mode change clears the plan. Plain wheel zoom, tactical pause, Shift step/selection, native contextual clicks and gamepad controls use their existing paths.

Use the game's selected click handler to distinguish a real ground move from an attack, interaction or ability. Only a Flight confirmation owns the mouse through release. The game’s pointer tick continues to run during passive feedback. Keyboard ownership is limited to an explicit plan or pending confirmation. Text fields and modal screens retain normal key handling. Observing a canceled plan’s key-up prevents the same press from confirming another game action.

The DESKTOP game assembly dispatches mouse clicks through `PointerController.SelectClickObject` and the selected click handler. `ClickGroundHandler` handles movement and the other handlers own units, map objects and selected abilities. `KeyboardAccess.Binding.InputMatched` tests the individual bound key and its press or release. `EscHotkeyManager` listens for the `EscPressed` binding. The game’s UI input module inherits Unity's standalone submit/cancel handling. The pinned desktop input metadata maps `Submit_PC` and `Submit` to Enter, and `Cancel_PC` and `Cancel` to Escape. The examined `globalgamemanagers` SHA-256 was `536ad8ceb28188bfe87c4821a5b9353396f88884a50a60656dd0c8529ee717fe`. Camera wheel input is read by `CameraZoom.UpdateInputFromMouse`. These boundaries permit narrow ownership without suppressing an entire keyboard, UI or camera tick.

### Orders and evidence

The destination adapter supplies the world point and target height to Flight's existing aim state. The same approved route, quote, Fly check, execution, command cancellation and settlement serve all three intents. The preview shows endpoint, faint ground footprint, vertical cue, height, price and applicable pilot risk. Pending/unavailable is neutral, refusal is red with a reason, and allowed is green. The route line stays tactical-only. No budget or die roll is spent on preview. An allowed quote and its risk must have been shown before confirmation. A changed route, price, check or turn needs fresh approval.

A plan belongs to its selection, actor, active flight, turn and input context. Replace its route generation on retarget or invalidation. Late callbacks compare the state and request identity before publishing a route. When an order is busy, display its refusal without starting another search on its movement agent. Subsequent real nonflight commands retain cancellation authority.

Keep physical acceptance separate from controller-side input injection. Inspect native receipts for option and pilot state, actual game commands, movement and balances, mod stack, loaded hashes and restoration. Record whether Unity actually receives a posted desktop input message. Physical acceptance requires the owner to use their mouse and keyboard.

The [DESKTOP qualification record](evidence/s09a/DESKTOP.md) reports the measured orders, input ownership, pilot settings and retained failures on both mod stacks.

### Research decisions

Ctrl is the owner's chosen height modifier. Enter completes toolbar-to-vertical keyboard operation. This slice retains ground-relative height, existing units and increments, ordinary camera controls, supported game modes and explicit landing. Five-foot height increments, a world-space level across ravines, falls, ceilings, choosing stacked surfaces and free-air routes are deferred. Group movement, enemy flight, persistent flight, new sources and comprehensive maneuverability changes are also outside this slice. Sprint 09B controller destination orders would be a separately reviewed follow-on.

## Ten-minute owner playtest

Use the isolated Flight test copy and a disposable fixture. Start with one selected actor with its own active Wings. Record the pilot setting, input device and any unexpected native action. This checklist is pending physical execution.

| Time | Physical action | What to observe |
|---|---|---|
| 0–2 min | With destination controls off, try the existing Ctrl aim and altitude keys. Take off from the ground. Enable the destination option and hover ordinary terrain. | Minimum takeoff is 0.5 m. Level feedback follows valid ground. A normal click flies the shown order, once. Empty floor never lands the flyer. |
| 2–4 min | Ctrl + wheel up, release Ctrl, pan the camera, then move the mouse a few pixels and finally move it deliberately. Try plain wheel and a Shift step separately. | Height persists. The first three actions keep the latched world column. Deliberate movement retargets at that height. Plain wheel zooms, Shift keeps its native meaning. Watch for the original real-mouse flashing. |
| 4–6 min | Hover the toolbar, press PageUp, then Enter. Start another plan, press Escape, release and press Escape again. | The vertical preview starts over the flyer and causes no movement until Enter. One allowed order changes height without walking. The first Escape cancels for free, the second opens the game menu. |
| 6–8 min | In turn-based combat inspect a combined order, a higher-risk order or an unaffordable order. Cancel once, then confirm an affordable order. | Read the quote, available movement and risk. Preview/cancel spends nothing and rolls nothing. A refusal is red, pending is neutral, one confirmed order has one appropriate cost and roll. |
| 8–10 min | Start a plan and switch selection, open inventory or enter ability targeting. Try an attack, an interactable and a UI button. Land with Wings or End. | Stale plans disappear. The game receives contextual actions, normal submit/cancel outside a plan and the explicit landing. Confirm using real keyboard and mouse with the diagnostic panel hidden. |
