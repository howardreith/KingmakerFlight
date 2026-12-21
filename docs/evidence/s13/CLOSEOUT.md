# Sprint 13 candidate 4

> [Candidate 5 corrections and focused qualification](CORRECTIONS.md) supersede this historical build.

**Lab only, 0.1.3.** The Wizard can cast Fly on a wingless ally. The recipient chooses when to take off. A dispel or expired spell brings the flyer down under control. Standalone learned Fly still requires the mod to load the character. Use only disposable profiles, keep the pre-learning archive and see [practice](PRACTICE.md).

## Source and qualification

[Integrated source](https://github.com/howardreith/KingmakerFlight/tree/0d76b141b146c1e495d6ebcd18fb7e5c774d0728) contains published #36 `8c8ec76`, #37 `1e6225d`, #38 `102f6c1` and #39 `7e14d79`. The last two shared `2db3547` and diverged by 15 and 37 commits. The recovered D branch `f8d318f` already included C through `eb10de7`. Integrating C `08766c5` and both missing history tips preserved the later fixes on both sides. All six tips are ancestors. The clean integration checkpoint `352e963` passed 672 behavior tests, 7 build checks and 92 transaction and verdict checks.

The frozen build passed 676 behavior tests, 7 build checks and 92 transaction and verdict checks. [The sanitized manifest](qualification.json) records attempts individually, links cold readers to writers and includes measured values and hashes. `qualified` selects passing runs from the frozen build. An absent run records the paired build identity and `absent: true`. Only the harness and requested provider were present in that process. All runs used the pinned fast-start fixture, checked the protected inventory and restored and released the copy. The provider was Call of the Wild 1.14.4c-2.1.

Of 103 takeover launches, 91 passed, five failed a measured check and seven exited before a scenario result. Of these, 73 passes on the frozen source cover 65 different scenario and stack combinations, with 1,008 of 1,008 checks. Flight alone contributed 34 passes across 30 cases and 483 checks. Call of the Wild contributed 39 passes across 35 cases and 525 checks. The count includes separate writers for removal, rehearsals, retries and owner practice. Earlier builds and unsuccessful attempts stay in the manifest outside the qualified set. All qualified results were replayed with the stricter validators and 21 sanitized native fixtures supply regression cases. Changes after the writer commit are confined to validation scripts, fixtures and documentation. The three build hashes match.

In the untouched five-minute rehearsals, both aisle labels appeared on 16,916 of 16,916 draws and 15,408 of 15,408 draws. Standalone Fly began with 293.685 s and expired naturally. Its recipient was on the floor before teardown. Call of the Wild began with 294.001 s and still had 1.759 s at the real-time cutoff. Teardown landed that recipient. Both runs verified all three characters on the ground.

| SHA-256 | Value |
|---|---|
| Product | `8899a00430e857e3729402a9a216b125589e7f2d7e2468e5db91313a6543edfc` |
| Harness | `7c40f0000aaada207295f3d096e79a4c1159ff49f3b51df5aa3772736d2e466e` |
| Info.json | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` |
| Reopened private ZIP | `1750c097b7e548954a6429e2ab5838107cf01e820daa06d2f8bb8f478d63c25b` |

## Findings and measured outcomes

All times in the table are UTC on December 20. Figures in paired cells give Flight alone first, then Flight with Call of the Wild. Game commands, save transfers and positions are native. The harness supplies character setup, staged encounters, key and mouse events, and controller action reads.

| Case | Expected and observed |
|---|---|
| Cast and resources | Both Wizard casts consumed 1 of 1 preparations. Both Sorcerer self casts consumed one use. Neither spell automatically lifted the target. Normal provider casting without a lab request remained non-spatial. |
| Speed and price | Light, medium, light load gave 60, 40, 60 ft. A 1 m climb cost 2 m. Moving 6 m and climbing 1 m cost 8 of 12 m with the pilot off and 7 of 12 m with it on. Both first wheel and keyboard orders arrived at 1.5 m, with one settlement and 4 or 5 m left. |
| Controls and sources | Both wrong-source clicks continued to 4.50 m. The actual Fly Land press held at 2.417 and 2.484 m. Controller Land from 2.5 m spent 1.25 m of flight movement. Ground remainders were 2.375 and 3.167 m at the respective ground speeds. The saved control records reject wrong caster, actor, instance, stack, approval, spend, remainder, settlement or arrival. |
| Lost source, paid order | 045101 and 050654 dispelled a climb quoted at 10 m. Native walk plus earned extra was 3.2819 + 0.7973 and 3.4143 + 0.8114 m. Each settled once. Both left the same turn, zero standard cooldown and no later debit or movement. The UI predicted use while the action remained available. |
| Expiry, dispel, recast | 045313 and 050929 shortened the remaining duration for a timed expiry from 9 m. Contact took 2.953 and 2.970 game seconds at 3.048 m/s. Separate Dispel Magic casts used forced low and high rolls, grounding from 6 m in 2.005 and 2.003 seconds. Recast released the old binding. The turn test uses the dispel rule with its check skipped. The five-minute practice observation below leaves duration untouched. |
| Replacement move and cleanup | Deterministic ordering exercises a foreign command before the next leg poll and during callbacks. The cancelled leg settles its earned cost once. No interruption, later height write or extra debit goes to the replacement. The native fear controller issued no compulsory move out of combat. That timing remains unobserved. The probe neither sets panic nor clears unrelated commands or buffs. Owned conditions and pauses have targeted undo tests. |
| Effect identity | Actual serial maps, one fresh Wings click, distinct source and flight serials. Mutations reject an old toolbar token with the control map and a paid serial reused under a different hash. Consistent hash recycling with a distinct serial passes. |
| Chandelier | 053343 and 055332, outbound and return. Four 5.5 m clicks refused before any dispatch, roll, settlement or charge. At 0.5 m the same paths crossed with 4 outbound and 5 return footprint samples per stack. Maximum error 2.08 cm above the low ray. Both landed and walked. The gamepad's injected roof check is separate. |
| Real-time fallback | 053503 and 055514 ended an active order and grounded the flyer at combat start. After switching to turn-based and back, the same combat included a supported 2.974 and 2.960 m walk. AI control was restored. |
| Cast on resume | Version 1 stays intact. The checked party graph supplies the exact saved caster and level. Self and ally casts, another valid caster, 5 to 6 on one row, expired, suppressed, overloaded and ambiguous sources are covered by offline acceptance and refusal tests. A refusal leaves the affected unit grounded without an altitude write. Independent Wings keep their own eligibility. |
| Cold party | 052403 to 052459 and 052643 to 052759 restored Fly at 2.5 m and Wings at 1.5 m with the Wizard grounded. 053024 to 053141 to 053242 loaded without Flight, walked, saved and returned grounded. The same Wizard kept a spent Fly preparation, a spent and an available Mage Armor preparation and one usable shortcut. The recipient's Fly action disappeared on removal and returned once. Every member was checked against floor support. |
| Save refusal | 052548 and 052909 separately requested a save while descending. One refused probe, zero save requests and zero prepared slots there. Each grounded retry then issued one request and prepared one slot. |
| Removal boundary | The learned standalone character failed to load without Flight. That control passed by detecting the exception with the input unchanged. Landing does not solve this dependency. With Call of the Wild, the learned character loaded, walked, resaved and returned. |

## Retained attempts and limitations

040204 reached the bay but turned outside the measured footprint. Facing the target before both requests corrected the setup. 040629 could not find the intended protective spell and wrote no slot. The harness now selects Mage Armor by verified identity and uses the native shortcut. 044253 read a predicted action as spent. The current check reads the unit, current ability and cooldown as well as the forecast. The earlier run stays failed. The first two standalone practice windows (065728 and 070519) restored the party but drew no paired aisle labels. Both failed. The later rehearsals used fresh writers and unchanged code. A pointer at the edge can move the camera in this path. The earlier camera position was not recorded. Pre-harness startup exits with a missing Steam library have no scenario result. The copy and inventory were verified before each retry. A fresh indoor pair replaced the interrupted transfer.

Physical mouse delivery, Ctrl flashing, controller delivery, first visible frame and pose remain open. No controller approval or physical acceptance is claimed.

## Historical count

[Receipt reconciliation](history.json) keeps the prior window separate. The prior figure of 54 omitted ten controls. The combined table has 50 IDs, the controls add ten and the separate producers add four. Checking the actual 64 distinct receipts on `4713e6f` gave 64 passes with 861 of 861 checks. These are historical, outside the current qualification. The earlier index plus the 014947 bent-route run gave 17 failures and two interrupted attempts with unknown verdicts, 005121 and 005608. The separate 040559 launch had no result. The later 123453 and 123628 probes failed. Prior timing questions remain in the original histories. The takeover ran under separate prospective authorization.
