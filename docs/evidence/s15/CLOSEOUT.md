# Sprint 15 · direct flight and mixed parties

> This report covers the first pass through `84def21`. See [PR #42 corrections](CORRECTIONS.md) for the follow-up changes and current qualification status.

**Last qualified download** [Kingmaker Flight 0.1.4](https://github.com/howardreith/KingmakerFlight/releases/tag/v0.1.4). The new branch has offline evidence only. No Sprint 15 playable ZIP, practice saves, game run IDs, moving captures or physical acceptance. The manifest remains 0.1.4. All three experimental options default to off.

## What to watch first

1. Start the [mixed take](../../VALIDATION.md#sprint-15-movement) with Wings already moving, an ordinary Fly recipient and the caster walking. Draw a box, send the group forward and reverse course before arrival. Edit height, redirect during the climb, interrupt one member and land. Watch the walker and both heights throughout.
2. On a real turn compare the 1.25 to 3.50 m rise, the climb to 4 m and the landing with the price actually debited. Repeat with the pilot. The trial fixes relevant rolls at 20. It cannot demonstrate the natural distribution of failures.
3. Compare [the moving body](../../HOVER-POSE.md#sprint-15-travel-pose) with the earlier product using identical body, costume, route, camera distance, angle and playback rate. Use side and three-quarter views. Check adjacent frames around launch, reversal, deceleration, casting, contact and return to idle. Verify shoulders, robe, weapon, feet, head and the camera. A measured spine angle alone cannot decide this.

None of these takes exists yet. The procedures below are for a future isolated run on the exact candidate. Do not try them in a campaign. **Keep a separate save before learning standalone spells.** Disabling an option or landing leaves a learned spell dependent on its defining build.

## Ten minutes of owner practice

These are proposed check IDs, independent of harness run IDs. There are **no fresh practice IDs or saves** from this session. Use a newly verified isolated fixture for each stack. D is Experimental destination controls, P is Maneuverability pilot and S is Spell flight.

| Time | Check | D / P / S | What to try |
|---|---|---|---|
| 0–2 min | S15-A | off / off / off | Select Wings alone. PageUp once. Click a clear patch, then another behind you. Zoom and box-select while moving. Watch the native cursor, rectangle and projected endpoint. No extra walk after release. |
| 2–4 min | S15-B | off, then on / off / off | Hold Ctrl over a floor point and move vertically with no button. Release, move a few pixels, then move deliberately and click. Try 1.37, 2.65 and 4.20 m. Hold Ctrl through a click and check that it cannot repeat. Escape a preview, then use Stop during a climb. End lands. |
| 4–6 min | S15-C | both / off / on | With Wings at 1.37 m, ordinary Fly at 3.50 m and a walker, do the mixed take. Aim at 2.65 m. Repeat on a slope and under a low obstruction. Note who stopped, why, and whether individual control returned. |
| 6–8 min | S15-D | off / both / on for Fly | Inspect prices first. Gain 2.25 m for 4.50 m of movement. Land from 4 m for 4 m with Wings or 2 m with Fly. Verify shift steps, a stopped climb, a short balance and a changed quote. |
| 8–9 min | S15-E | on / off / off | Unlink one flyer. Hold D-pad right for 0.5 s. D-pad up, confirm, release. Tap or hold up to edit. Move the left stick, let it settle and confirm. B or Circle cancels. Y or Triangle lands. Check physical delivery. |
| 9–10 min | S15-F | off / off / on | Check the matched side and oblique clips at real speed, then frame by frame. Record visible drift, shake, clipping and recovery. |

## Evidence and exclusions

The baseline is `v0.1.4` at `0d265ac85cb9062cdcfe38257feba6e81fe06293`. The older family experiment at `6198f807b9cffdf43b5935683223b48bc71b0e60` was preserved separately. It adds work beyond this revision's scope. No Overland Flight or NPC behavior was brought into the candidate.

Automatic approval review stopped the guarded baseline attempt before launch because verification of source, package, protected continuity and dry run was incomplete. It then stopped the no-launch dry run at the protected profile and save inventory read. The owner forbids touching the campaign or profile. The guarded lane needs that comparison. No comparison was skipped and no alternate launcher was used. No game, fixture handoff, live deployment, reservation or recovery resulted from these requests.

### Source diagnosis against the starting build

| Report | Where to reproduce | What was established |
|---|---|---|
| Selection interference, height steps and camera conflict | Wings, D off and on, P and S off | The legacy gesture rounded height. Destination editing used the wheel. Press interception preceded native drag arbitration. The replacement observes the press and waits for a completed eligible ground click. |
| A second click fails to steer | Running or pending move with D on, then Ctrl steering with D off | The old pending and leg guards refused a replacement. A new request now has distinct ownership. Its release must still leave another actor's command alone. |
| Busy or flickering cursor | Sweep reachable terrain and hold over a single point | Preview and execution requests have separate counters. Moving the endpoint invalidates stale answers. A stable combat or stick preview can ask once. The game may still predict movement independently. |
| Teleporting height or landing | Page keys, panel, icon, controller and own-footprint aim | The direct change and landing branches wrote their destination immediately. The timed path now moves the mechanical carrier, checks clearance and tracks actual movement spent. |
| Ground cursor and marker | Plain unpaused exploration click from rest with D off | The native movement-start handler projects its marker down. The default path retains the native command and uses a short airborne confirmation. The Flight overlay uses a ring, thin guide and faint footprint. Native turn feedback and physical appearance still need observation. |
| Group routing and travel jitter | D off and on, Wings and ordinary Fly, S on, P off | The earlier aim chose one flyer. Each slot now has independent route state. Measured movement drives the body blend. Final formation, following and animation quality remain unobserved. |

These are source findings and owner reports. The settings above are proposed reproductions. The owner's original settings are unknown.

### What the two DLLs did offline

With the same scaled mouse displacement starting at 0.50 m, the released product returned 2.50, 4.50 and 7.50 m across three screen sizes. The new DLL returned 2.65 m at each size. At the midpoint of a simulated 1.25 to 3.50 m climb, the controller placed the flyer at 2.375 m and had spent 2.25 m. See the [two-build comparison and timed orders](MEASUREMENTS.md) and [quarter-second samples](MOTION.tsv). No screenshot, animation or in-game result is inferred from this trace.

### Stack matrix

| Case | Flight alone | Flight with Call of the Wild 1.14.4c-2.1 | Evidence available |
|---|---|---|---|
| Wings with D off and on, selection, marker, replacement and vertical travel | Not run | Not run | Offline math, control decisions, movement controller, synthetic receipts |
| Cast Fly, multiple heights and walker, combat pricing with P off and on, pose and controller | Not run | Not run | Compiled scenarios and synthetic receipts |
| Stable fractional hover, indoor rejection, exit and cold restore | Not run | Not run | Save contracts and negative transfer checks |
| Provider Mass Fly with integration withheld | Inapplicable | Not run | Prior provider metadata only |
| Mass Fly learning, cancellation, cast, separate bindings, group reversal, turns, expiry, dispel and cold saves | Not run | Not run | [Shared spell work](INVENTORY.md#mass-fly), game-independent decisions and synthetic receipts |
| Fall protection and 3D spell effects | Not run | Not run | [Cause table, geometry and targeting test plan](RESEARCH.md) |
| Creature flight and Overland Flight | No new live inventory | No new live inventory | [Direct asset references and prior inventory](INVENTORY.md) |

Keep Mass Fly isolated until both stacks show a genuine cast and correct restoration. Learning, ordinary play, area highlighting, exclusion, metamagic, provider changes and duplicate-choice behavior all remain open. The [validation guide](../../VALIDATION.md#sprint-15-movement) separates native pointer samples, direct handler calls, controlled dice, rule injection, diagnostic setup and virtual gamepad input. Rendered UI, human controller delivery, wheel zoom, flicker, cursor feel, drag selection and visual quality all remain open. A stale callback replay in a unit test proves no engine timing. Check the last-frame and between-corner replacements, invalid redirect, Stop, newer native action, blocked member, real-time fallback, death and actual load and unload before distributing. Recheck changed DLLs.

For later staggered formations, record each flyer's height relative to a designated anchor at issue time. Preserve that difference on each member's local floor. Preview and price each slot separately. If a proposed layer exceeds a ceiling, leave the affected member on its safe course and show the obstruction. Offer a lower common height only on explicit approval. No editor or automatic descent is included.

## Offline history

Counts are behavior / build / lab. Lab checks include synthetic records and do not imply gameplay. Each row is a clean gate on the listed commit. The table ends with the last game harness change. The subsequent offline trace and handoff use the same product. See the draft for the exact final gate and head. The project retained private diagnostic snapshots separately from the last qualified ZIP.

| Checkpoint | Commit | Passed | Product SHA-256 |
|---|---|---|---|
| Released baseline | `0d265ac85cb9062cdcfe38257feba6e81fe06293` | 687/7/98 | `5C67C70482462C8BC139964A7F1D2D5C147C7BF8CF89012CA8BA751D5156F44E` |
| Baseline with direct trial | `3081485ffc41e0ae073a7c2b3c992ed11c5e36dc` | 687/7/98 | `5C67C70482462C8BC139964A7F1D2D5C147C7BF8CF89012CA8BA751D5156F44E` |
| Mouse, pricing and timed motion | `795bbbbd5ee0bdda38c25cd036fe6db472bc1feb` | 692/7/98 | `BB98B289394021B569DC9AC089C8A923D7468706D08A0F3323B20A5AB73B5253` |
| Formation and pose | `49a143b60952752af4c8644d06422ab5c9feb0ea` | 697/7/98 | `95A62C8EDDEBA2BBF5C2061B212E1E452EA74C7FA975D620B125E46DD5F8927A` |
| Stops, refused landing and observation | `c4ca256c94da607096ad8a3e2fd483aa731271c2` | 699/7/100 | `FB458796F5E005F0994233E7F1579DC796004481D0ED97BF2F0D73382554A49B` |
| Movement checkpoint before Mass Fly | `65b38223a2eae92fb7a2d51bcfc7f15f2deb7dfd` | 700/7/102 | `6584DE0FFF68898D91E0D13D71F020D1BEFD258C533F190D74767A2EEEB4E89A` |
| Isolated Mass Fly | `eb5223b3945047748329c8fdfac059a2792d1ae9` | 708/7/103 | `57F2F054B2388CBAD37F53FE5E7206EE8C61445CEE8C2E5F37209D6F62BA99F5` |
| Research and inventory | `d0ec4d93e39b0538402dc724b6adc6e194a1f07d` | 712/7/104 | `57F2F054B2388CBAD37F53FE5E7206EE8C61445CEE8C2E5F37209D6F62BA99F5` |
| Pause, route timing and pointer replay | `33b18ab19926cc98861474a5487cf4052cc813b8` | 714/7/104 | `EFD5F7B4F7CFC74A7C0D273EB5996D54508477BCB5BE44465509331469A53CCD` |
| Restart trials | `e141ed6dc5d1e6bcce3e439f0a934b5932f486ca` | 714/7/106 | `EFD5F7B4F7CFC74A7C0D273EB5996D54508477BCB5BE44465509331469A53CCD` |
| Landing balance and recovery | `ed749c1811e8d385ff8cef9ec0eec0f9c8d5bf6c` | 719/7/106 | `BD6BEC660427BB2A84A390129E148DC1CA67C179E55B9CD7108E9F4C997013F8` |
| Shared turn and dispel | `619a896876d8e701db45451be64447fc3063a9b7` | 719/7/106 | `BD6BEC660427BB2A84A390129E148DC1CA67C179E55B9CD7108E9F4C997013F8` |
| Controller and native level redirect | `ad13f82da66d67ed3882d57ab652022ed97d86f1` | 719/7/107 | `4E50E4DB861EF6B16FB663F75ACDD25F59CA67C027A6AFF28FE99E21C3BB3DAC` |
| Minimum takeoff charge | `2e68fe553e672b10482207a11730ffea3296b6a7` | 720/7/107 | `AB52F778AC6D00EA1799D8480FE22ED127C30BE9320CB1D4571E265AA1D87A3D` |
| Shared group reversal | `6b763e959056a75e0bb5a520382daa291c3b1166` | 720/7/107 | `AB52F778AC6D00EA1799D8480FE22ED127C30BE9320CB1D4571E265AA1D87A3D` |
| Level quote, world pin and moving Page climb | `f8420aae636099decd2c73563d1bc0d9a8ad0178` | 722/7/107 | `234B7B614C9E53B20E97B4BA0CB54D641E511DD80511B85F0D3699AEA5180E75` |
| Wheel and zoom observation | `86a453091cfd6715689059bec537853b7e5d69fd` | 722/7/107 | `234B7B614C9E53B20E97B4BA0CB54D641E511DD80511B85F0D3699AEA5180E75` |

The first price test had ten outdated Wings expectations. The first pose build had a delimiter error, then the capture harness needed an extension-method import. Three focused shared-buff or cast comparisons failed before the identity change. One more check initially expected the requested height in the marked native carrier. Four new landing tests exposed rounding, short-balance and unpaid terminal movement. One more exposed loss of custody below hover. The high takeoff case then showed 0.3906249 m billed at 0.234375 m gained. It now charges the first 0.50 m separately and doubles only the excess. Each defect was fixed and rerun. An intermediate uncommitted aim gate passed 687/7/98. It and the focused checks are excluded from the clean-gate table. The initial comparison also sampled 129 scaled pixels, which is 2.566667 m in this build. The 2.65 m row uses 134 scaled pixels.

The next evidence needed is the guarded baseline and current `s15-direct-open` pair, starting only with the required inventory authority and a free verified lab. Preserve failed attempts and match the product and harness hashes to the recorded sources. Continue with the mixed take and turns on each stack before considering a private playtest ZIP. [Draft PR 42](https://github.com/howardreith/KingmakerFlight/pull/42) tracks the published head.
