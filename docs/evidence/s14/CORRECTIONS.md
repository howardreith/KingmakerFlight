# Sprint 14 candidate 4 correction evidence

**Draft #41, version 0.1.3, isolated play only.** Spell flight, the maneuverability pilot and destination controls still default off. Use the [matched practice setup](PRACTICE-4.md). See the [per-attempt manifest](correction.json) and [shared corrections](../s13/CORRECTIONS.md).

**Keep the pre-learning save.** Disabling Flight leaves the original definitions in the running game. Removing it can still make a standalone save unloadable. Adding Call of the Wild later can give an existing learner two distinct Fly spells. Avoid spending another spell choice on Fly in that situation.

## F1. Disabling and unloading Flight

Before the fix, the new isolated harness at `61b889e56dba249f179501535427209e60fa967a` loaded the exact candidate 3 DLL (`c88dcc0247667e55ef81f61e5bd3ce6c782684868c8f8f35a9e17a05305b6b43`). In run `20261221T000454Z`, a disabled Wizard 5 and Sorcerer 6 both selected standalone Fly through actual level-up selections. Eight raw lists and all eight filtered lists still offered it. The same entries survived a successful unload.

Activation now gates learning and flight separately from compatibility registration. Loading the library while inactive retains the eligible lists for Enable. Both changing the option and changing activation recompute the offer. Disable and unload withdraw only Flight's own ability and invalidate the filtered rows. The user preference, spellbooks, other entries and registered definitions remain intact.

| Fresh process | Flight alone | With Call of the Wild |
|---|---|---|
| Saved on, disabled before registration | 010628Z | 012507Z |
| Saved on, active through registration | 010736Z | 012645Z |
| Defaults, setting, real learned cast and recipient commands | 010849Z | 012823Z |
| Learned writer and cold reader | 011008Z to 011104Z | 013009Z to 013132Z |

Run suffixes on this page refer to December 21 UTC. The saved-on cases stage a minimal settings file in the disposable copy. The ordinary cases start with no file and exercise the real settings writer. The lifecycle cases checked UMM activation twice each way, then the registered unload callback. On Flight alone there were zero offers while inactive, exactly one per eligible list after each enable, and none after unload. Both classes had a level-three choice and neither could select standalone Fly during disable. The provider's one choice stayed selectable. Both registered definitions remained. The cold readers compared every party book and stored bar at all four activation steps, including preparations and spent uses.

The trials use the game's filtered list and level-up controller. They do not inspect rendered pixels. The inactive resolution rule also covers a library already available before Main enables Flight. That load order is covered by the Core test and code path. The native early-disable trial exercised library completion after disabling.

## Late provider

Run `011155Z` cold-loaded the standalone writer with Call of the Wild. The active spell, known spells, preparations, uses and shortcuts survived. After rest the Wizard recast the original spell, reducing prepared copies from 2 to 1. The Sorcerer recast it, reducing uses from 4 to 3. Both effects resolved to the original Flight buff and correct caster. At Wizard 6 and Sorcerer 7, each same character could select the provider's Fly and then knew both IDs. The selection was tested after the preservation checks in a read-only consumer. No conversion, per-character choice filter or provider modification was made.

## F2 and F3. Landing and replay

The four supplied probes on reviewed tip `5ed876ec19a540d7aaa0ebf746c2a65419188bde` exposed two failed holds (683/685 behavior tests). All four pass now. See the [shared test design](../s13/CORRECTIONS.md). The new integrated runs used a three-metre route from 7.5 m to 8.5 m. Each order settled exactly once, without a late landing.

| Stack and source | Movement left at denied drag / click | Height, no input / drag / click | Charge for each | Affordable hold height / charge |
|---|---:|---:|---:|---:|
| Flight, Fly | 2.683 / 2.587 | 8.5 / 8.5 / 8.5 | 5 | 7.979 / 3.958 |
| Flight, Wings | 2.193 / 2.279 | 8.5 / 8.5 / 8.5 | 4 | 7.971 / 3.471 |
| Provider, Fly | 2.737 / 2.696 | 8.5 / 8.5 / 8.5 | 5 | 7.965 / 3.997 |
| Provider, Wings | 2.241 / 2.170 | 8.5 / 8.5 / 8.5 | 4 | 7.961 / 3.461 |

All values are metres. The provider Fly hold includes a measured native walk overrun of 0.068 m. In both runs (`011317Z`, `013248Z`) pointer down and release were injected. During the move the button did not call the command, so the harness invoked the mechanic slot on that frame and verified one real insufficient-movement refusal. Hardware input remains unverified. Wrong-source, late key, effect expiry and dispel controls passed.

Turn-based replay accepts the same raw hash with different reconciled serials on both fixtures and rejects a reused serial or a dispel detached from the order. The ordinary replay now requires the complete matching effect from the original cast and four successful command reports for the measured recipient. After full-bar takeoff and landing, slot 139 retained the same usable stored action under the temporary command on each stack. Transfer negatives cover missing and changed actions with the overlay appearing and disappearing.

## Build and accounting

| Artifact | SHA-256 or revision |
|---|---|
| [Frozen source](https://github.com/howardreith/KingmakerFlight/tree/288184bdedcf539b2f9a929fec7f8aa49ab27cee) | `288184bdedcf539b2f9a929fec7f8aa49ab27cee` |
| Product | `16193d3e5d34a3e4bed5c6c6167e249db3a7b5541e5e3bcb84f60c90bac16e67` |
| Harness | `e695593dd94820f9dab0fbc6f9444006a1e5652fb887ee193c1b203e0ac339ae` |
| Info.json | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` |
| Private candidate 4 ZIP | `a3536fb53a7f7aefa20728f63c07ba154bc4fbac2f33d568736a6b0847ecb7c5` |

The Windows gate passed 686 behavior, 7 build and 97 runtime tests on the development and detached practice checkouts. Reopening the private archive yielded only the tested DLL and unchanged Info.json, byte for byte. The manifest marks only passes at the frozen source as qualified. The absent writer records the paired DLL hash while the product itself was absent.

All 33 qualifying runs passed (422 checks). Another five earlier passes used the same product at `517a264beed91b9e5274c6c89c60878745e3ebb1` with an earlier test harness. All 38 passes replayed. Three exclusions cover the original disabled-learning reproduction and two read-only starts (`011733Z` and `011955Z`) that exited before a result with a steam_api64 load error. After confirmed restoration and release, both scenarios passed. All 41 attempts restored the disposable copy, matched the protected inventory without owner writes and released the reservation and Flight lock.

The 76 historical qualified runs at `0f10195a8f2392cdcff9c23a987b6dd936e92a93` replayed separately. No full new matrix is claimed. The correction leaves persistence, travel pricing, settlement and the movement writer unchanged. The new practice sessions verified setup and teardown with no human input. Physical button timing, cursor flicker, first visible frame, visual pose and a moving native fear replacement remain unverified.
