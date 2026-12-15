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

The DESKTOP game assembly dispatches mouse clicks through `PointerController.SelectClickObject` and the selected click handler. `ClickGroundHandler` handles movement and the other handlers own units, map objects and selected abilities. `KeyboardAccess.Binding.InputMatched` tests the individual bound key and its press or release. `EscHotkeyManager` listens for the `EscPressed` binding. The game’s UI input module inherits Unity's standalone submit/cancel handling. Camera wheel input is read by `CameraZoom.UpdateInputFromMouse`. These boundaries permit narrow ownership without suppressing an entire keyboard, UI or camera tick.

### Orders and evidence

The destination adapter supplies the world point and target height to Flight's existing aim state. The same approved route, quote, Fly check, execution, command cancellation and settlement serve all three intents. The preview shows endpoint, faint ground footprint, vertical cue, height, price and applicable pilot risk. Pending/unavailable is neutral, refusal is red with a reason, and allowed is green. The route line stays tactical-only. No budget or die roll is spent on preview. An allowed quote and its risk must have been shown before confirmation. A changed route, price, check or turn needs fresh approval.

A plan belongs to its selection, actor, active flight, turn and input context. Replace its route generation on retarget or invalidation. Late callbacks compare the state and request identity before publishing a route. When an order is busy, display its refusal without starting another search on its movement agent. Subsequent real nonflight commands retain cancellation authority.

Keep physical acceptance separate from controller-side input injection. Inspect native receipts for option and pilot state, actual game commands, movement and balances, mod stack, loaded hashes and restoration. A posted desktop input message is evidence of hardware behavior only if Unity actually receives the input and responds as expected.

### Research decisions

Ctrl is the owner's chosen height modifier. Enter completes toolbar-to-vertical keyboard operation. This slice retains ground-relative height, existing units and increments, ordinary camera controls, supported game modes and explicit landing. Five-foot height increments, a world-space level across ravines, falls, ceilings, choosing stacked surfaces and free-air routes are deferred. Group movement, enemy flight, persistent flight, new sources and comprehensive maneuverability changes are also outside this slice. Sprint 09B controller destination orders would be a separately reviewed follow-on.
