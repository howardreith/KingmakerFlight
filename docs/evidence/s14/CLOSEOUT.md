# Sprint 14 candidate 3

> [Candidate 4 corrections and focused qualification](CORRECTIONS.md) supersede this historical build.

**Experimental, isolated play only, version 0.1.3.** While grounded, enable **Spell flight (experimental)** in Unity Mod Manager. Leave the pilot and destination options off for the first flight. A level 5 Wizard can learn, prepare and cast Fly on a wingless ally. A level 6 Sorcerer can cast it on themselves. Select the recipient and click their timed Fly command. Landing does not spend another spell. See the [rehearsal](PRACTICE.md).

**Keep the pre-learning save.** Standalone Fly still requires Flight after landing or changing the option. Reinstall this build to load an untouched save, or go back to the pre-learning save. A later provider does not convert learned spells. No supported lossless removal for characters with Flight's own spell was demonstrated.

## Source and qualification

[Player source](https://github.com/howardreith/KingmakerFlight/tree/0f10195a8f2392cdcff9c23a987b6dd936e92a93) builds on the [Sprint 13 closeout](../s13/CLOSEOUT.md) at `69ca250` and includes the four unpublished player commits through `d35d091`. The Windows gate passed 681 behavior tests, 7 build checks and 95 runtime transaction and verdict tests. The [sanitized manifest](qualification.json) separates attempts and qualifying passes by exact commit, binary hashes and stack. Provider runs used Call of the Wild 1.14.4c-2.1. Flight-absent runs show the paired build and `absent: true`.

Of 165 attempts, 156 passed, 3 failed a measured check and 6 exited before a result. The frozen subset passed 1,067/1,067 checks in 76 runs across 71 scenario/stack combinations. Flight alone contributed 34 passes across 32 cases and 495 checks. With the provider, 42 passes across 39 cases supplied 572 checks. Counts include separate writers for the transfer chains and practice. Every qualifying result passed replay. Each attempt has a checked restoration, protected inventory and reservation release. The only changes since the native writer are test fixtures, their loader and documentation.

| SHA-256 | Value |
|---|---|
| Product | `c88dcc0247667e55ef81f61e5bd3ce6c782684868c8f8f35a9e17a05305b6b43` |
| Harness | `50d58ee46982fda4c49267a282593c11b45c907a581d3cd8ec91795daabb8829` |
| Info.json | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` |
| Reopened private ZIP | `c61c111fb3e13bf050bc46123381340d2bde7819fef64a5c3deb3543d35bae62` |

## Learning, settings and saves

Times below are UTC on December 20. Setup, settings, inputs, encounters and controlled dispels were driven by the harness. The game supplied the level-up choices, prepared slots, spell uses, buff instances, movement, saves and loads. Only the library inventory and survey use special spell switches. The playable trials use the normal settings method, with readback from the disposable settings file. The option is off by default. Its text warns about removal before learning.

| Test | Result |
|---|---|
| 173347 and 173741 | Both started with Flight's IDs resolvable, the option off and spell flight unavailable. Enabling gave one choice. The level-up controller offered and selected Fly. Casting left the recipient grounded. Both tooltips showed 4:58. Takeoff reached 0.5 m. Disable was refused in the air. Landing, a second takeoff, a second landing and restoring the option worked. |
| 173544 and 174023 | A cancelled cast kept the prepared use. The Wizard's touch spent 1 of 1 available CL 5 casts. The CL 6 Sorcerer self-cast took uses from 4 to 3. Direct buff injection without a cast was rejected. |
| 174152, 174244, 174344 | Both grounded casters saved their learned spells and shortcuts, including a spent and a usable Wizard preparation. Removing Flight produced a load exception. Exactly the project ability and buff were unresolved. Only the load counter changed. Zero save requests. Reinstalling allowed a cold load with the option off, a 1.477 m walk and re-enabling on the original cast. |
| 174427 | Loading that same standalone writer after adding the provider retained the old cast and spent slots. The only new choice was the provider Fly with the option both off and on. The old cast powered a 0.5 m takeoff. The reader walked 1.471 m. |
| 174533, 174645, 174744 | The provider-only learned spell loaded both without Flight and with it reinstalled. Both readers walked. The installed reader also cycled the option. |
| 174849, 174953, 175053 | Without Flight, the provider character walked 1.479 m and saved a new slot. A second cold process still without Flight loaded it and walked 1.419 m. Returning Flight loaded the same slot, walked 1.421 m and flew on the provider effect. The provider stayed installed throughout. |
| 175159 and 175243 | Both stacks loaded their respective pinned Sprint 13 archives from 054015 and 060415 with the new build. The whole party, shortcuts, uses and preparations matched. No save rewrite. |

## Library boundaries

With Flight's definitions suppressed, 173501 and 173918 scanned 81,301 and 104,392 blueprints respectively. Both reported zero unreadable entries. The standalone scan found no listed flight spells. The provider scan found nine listed flight-granting abilities. Sharing a buff alone never makes a spell eligible.

| Spell | Flight alone | With the provider | Spatial support |
|---|---|---|---|
| Fly | Project transmutation at level 3 when enabled | Verified `FlyAbility`, Wizard 3, minutes per level | One source per cast |
| Mass Fly | Absent | `FlyMassAbility`, Wizard 7, ten-minute units | Deferred |
| Overland Flight | Absent | `OverlandFlightAbility`, Wizard 5, hours | Deferred |

173305 found exactly one entry on each of eight eligible standalone lists, including the five compatible Thassilonian schools. 173637 found zero entries for the project spell beside the verified provider. Both ordinary runs checked the actual item book independently. The [rules](../../FLY-SPELL.md) cover provider graph verification. Incompatible providers and occupied project IDs have deterministic refusal tests. No third provider was staged. Other spells, creature classification and AI remain future work.

## Movement and persistence


Paired values give Flight alone first, then Flight with Call of the Wild.

| Trial | Expected and observed |
|---|---|
| Timed flight | 175348 to 175446 and 175700 to 175820 restored the same spell at 2.5 m and independent Wings at 1.5 m. The grounded Wizard kept the original cast and unrelated preparations. |
| Descent refusal | 180053 and 175934 saw zero requested or prepared slots while descending. The retry on supported ground issued one save request and prepared one slot each. |
| Provider airborne chain | 180150 to 180311 to 180415. Without Flight the party loaded grounded, walked and saved. On return the Wizard retained a spent Fly, both spent and available Mage Armor preparations and one available use on its shortcut. The recipient's command returned once. |
| Prices and input | 180519, 180822, 181126 and 181452 all started each price row with 12 m. Level, combined climb, vertical climb, vertical descent and combined descent quoted 4/8/4/2/5 m normally and 4/6/4/2/4 m with the pilot. Cancelled previews cost nothing. The 4 m descent actually spent 2 m. In the separate 6 m forward, 1 m up trial the two modes spent 8 and 7 m with 4 and 5 m remaining. First wheel and key inputs used injected events. |
| Source controls | 181817 and 184017 let both wrong-source presses reach 4.50 m. A real landing hold kept its order at 2.498 m on both stacks. The controller trials used injected action reads. The full action bar case tested the product's command placement and activation. |
| Paid interruption | 182623 and 184851 lost a spell during a 10 m order. Each settled once. Walked plus earned extra were 3.6576 + 0.8534 and 3.3471 + 0.7955 m. Both recorded zero further movement and zero remaining legs. |
| Expiry, recast and dispel | 182212 and 184453 shortened the clock deliberately. The timed 9 m descents took 2.982 and 2.975 game seconds. A separate Dispel Magic test with controlled rolls brought each flyer down from 6 m in 1.988 and 1.995 seconds. Recasting released the old binding. The turn interruption uses a dispel with its check skipped. |
| Chandelier | 183002 and 185318 used the real aisle in both directions. Every high order at 5.5 m was refused without dispatch, charge or roll. All four 0.5 m crossings reached the far side, with four samples under the fixture per crossing. The injected roof check is separate. |
| Real-time fallback | 182839 and 185129 ended the active order and grounded the flyer in combat. The subsequent supported walks measured 2.986 and 2.978 m in those same sessions. |

Both unattended five-minute windows allowed the spell clock to run untouched. With Flight alone, 194517 drew both labels on 17,372 of 17,372 frames. The spell began with 293.734 seconds left. It expired during the window. With Call of the Wild, 195317 drew both labels on 17,420 of 17,420 frames. The spell began with 293.544 seconds left. It expired during the window. Both teardowns verified all three participants on supported ground.

## Attempts requiring follow-up

| Attempt | What changed |
|---|---|
| 153736, 2/3 | Adding the provider changed the whole-party baseline. Comparison against an independent provider start identified five feature grants, two abilities and one toggle. The reader now checks those exact grants and still requires all other state to match. |
| 162600, 23/24 | The price probe inherited 36.576 m from the preceding turn and failed without a route or charge. The harness now starts a fresh flyer turn after the native click and rejects stale budgets. Both pilot states on both stacks now check the actual 12 m available. |
| 170208 and 172703 | A passing option test still listed Armag's Blade. Its item has a real spellbook. Restricting ownership to direct class and archetype references excluded it but initially lost five school books. The old survey expected the shared list alone. It passed 13 of 14 checks. The product now follows feature replacements and the gate checks the entire inventory against eight expected lists. The ordinary trial reads the actual item book separately. |
| 151230, 153852, 175540, 175616, 182547, 193618 | These processes exited during startup with a Steam library error and produced no trial result. Each was checked for writes, cleanup and reservation release before proceeding. |


Candidate 1 predates the budget probe correction. Candidate 2 still offered Fly on the item. Neither is the play build. The manifest retains the original verdicts and excludes those earlier builds from the qualified set.

Physical mouse and keyboard delivery, Ctrl cursor flashing, hardware controller delivery, pose and the first visible frame remain open. The forced replacement handoff has deterministic protection from Sprint 13. Native fear did not produce a moving replacement in that experiment. No human acceptance or controller approval is claimed.
