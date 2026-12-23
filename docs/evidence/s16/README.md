# Sprint 16 · Make a flight order feel like a normal Kingmaker order

**Draft candidate on `claude/flight-s16-playtest`. Not released; keep 0.1.5 for play.** Version stays 0.1.5 with the three
current defaults (spell flight, destination controls and the maneuverability pilot off).

All game runs below used the guarded native gate on the disposable, profile-isolated lab copy with
`-Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`. Every run restored the copy, compared the protected inventory
before and after (no difference), and released its lock and reservation. Run IDs name the private evidence folders; clips,
stills, logs and saves stay private. The baseline comparison runs the same Sprint 16 harness on the unchanged 0.1.5
product source (`worktrees/s16-baseline2`, product source byte-identical to `3ee2e2f`).

## What changed, by owner item

| Item | Change | Native scenario |
|---|---|---|
| 6 · move again on the same turn | A drawn level offer stays on its floor point within the 6 px retarget tolerance, so a wobble or the click's own mouse-down hit no longer replaces it with an unseen offer; an order from rest flies the drawn route once the fresh search confirms it; a still pointer previews again after an arrival; an offer drawn in the last frames of an ended order counts as an order from rest. A failed maneuver's refusal names what still flies and when it clears. | `s16-orders-open` |
| 8 · readable Fly decisions | Every pilot roll is one entry in Kingmaker's Combat log channel with actor, maneuver, die, signed modifier, total, DC, result and consequence; the tooltip itemizes the modifier (untrained Fly; no Mobility ranks). A refusal caused by a failed maneuver is explained once per turn. Hits to physical wings under the pilot: one DC 10 check per damage rule; a failure drops 10 ft (or touches down below 0.5 m), free. | `s16-orders-open`, `s16-winghit-open` |
| 4 · enemy click with Acid Splash | Verified, no product change needed outdoors: the auto-use approach is the game's own and Flight leaves it alone. Indoors it benefits from items 10 and 9. | `s16-attack-open` |
| 10 · usable altitude | One headroom decision (airspace, body, support lift, 2 cm margin; ground-only when even 0.5 m does not fit) for Ctrl drag, Page edits, controller, level clicks, each formation slot and the climb keys; a quiet "1.18 m · indoor limit" label. | `s16-indoor` |
| 9 · low passages | A refused straight height change is planned through the passage: one monotonic descent finished before it (at most 4:1), checked by the full capsule sweep, priced as any descent. If even the lowest hover does not fit, the order flies to the near side, lands and walks the rest of its own ground route; the quote covers flight, landing and walk. | `s16-indoor` |
| 3 · gather to leave | When the game's exit gather is complete, flyers above 0.5 m descend first; the exit waits at most 6 s. | not run (see gaps) |
| 1 · the clover after a click | The accepted order shows a per-order copy of Kingmaker's own click pointer (its four pieces, textures and layout read from the running game) drawn flat at the aerial endpoint, with the game's fade and alpha rule, removed with the order. | `s16-orders-open` |
| 2 · bouncing | Measured: the root is steady to 0.1 mm; the walking animation moved the pelvis 11.5–11.8 cm per stride. While travelling, the pelvis's height above the root follows a 0.45 s average of its animated height. | `s16-bounce-open` |
| 5 · teleports | A native point teleport of a held flyer to a floor far above or below is followed: the new floor becomes the support, the height above it is kept within its headroom, a ground-only destination lands. | `s16-teleport-open` |
| 7 · real time with pause | Combat start and mode switches land nobody; real-time orders and height changes take game time with no turn budget; a level real-time route is one native move marked as the player's (between pieces the party AI took the idle flyer), an order whose height follows its route keeps its pieces and can be taken over by the AI between them (it then ends, keeping its height and settling what it earned); the pilot judges each flyer once per 6 s round of game time. | `s16-realtime-open` |

## Measurements

C2, steady middle of four 7 m level passes, detrended (least-squares line on travel removed):

| Pass | Before (run 20261223T054731Z) pelvis vs carrier, p2p / RMS | After (run 20261223T060321Z) | Root vs carrier |
|---|---|---|---|
| 0.5 m | 0.1173 / 0.0412 m | 0.0287 / 0.0085 m | ≤ 0.0001 m |
| 3 m | 0.1159 / 0.0418 m | 0.0232 / 0.0076 m | ≤ 0.0001 m |
| 0.5 m | 0.1177 / 0.0405 m | 0.0270 / 0.0082 m | ≤ 0.0001 m |
| 3 m | 0.1148 / 0.0418 m | 0.0237 / 0.0077 m | ≤ 0.0001 m |

A reduction of about 78 % (peak to peak) and 80 % (RMS). Visual judgement of the matched clips is the owner's.

RESULTS_TABLE

## Launch failures

Intermittently the game copy exits by itself about 13 s after launch (exit code 0) with `DllNotFoundException: steam_api64` in
`SteamManager.Awake`, before Unity Mod Manager loads: no harness result, restoration clean. These are counted as launch
failures, not product results, and the scenario is run again: LAUNCH_FAILURES.

## Not covered or deviations

- Shift (school ability) and a 3D Ctrl target while point-targeting are not implemented: a point teleport keeps the current
  height above the destination floor. Mass Fly stays isolated.
- A passage descent does not climb back after the passage; order the climb on arrival.
- Formation members never land and walk: such a slot is refused with a reason.
- Real-time combat: maneuver checks for turns and steep climbs stay turn-based; switching mode does not reset a real-time
  round, but a failed turn-based maneuver does not restrict real-time flight.
- Exit gather, a cancelled exit and a real area transition with flyers were not run in game. Magical Fly's hit exemption is
  covered by code and the bound-source rule only.
- Physical mouse, controller, cursor feel and every visual judgement remain owner checks.
