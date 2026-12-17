# Sprint 11 · candidate 2

**Play the central carpet in Jamandi’s throne room.** The continuous indoor crossing uses one human with genuine Red Draconic Wings. It starts on the carpet, climbs, refuses a high order beneath the chandelier, descends and crosses, then repeats in reverse, lands and walks away. The gallery and outdoor tower are separate demonstrations.

[Ten-minute guarded practice](PLAYTEST.md) · [Measurements by run](FINAL.json) · [Ownership regressions](../s10/TAKEOVER.md) · [Bounds and interval tests](INTERVALS.md) · [Door and threshold work](DOOR.md) · [Candidate 1](QUALIFICATION.md)

This is a local experimental build. The manifest remains 0.1.3. Both experimental settings still default off. The crossing exercise enables destinations only. **Land before saving.** This sprint has no airborne persistence.

## Build and scope

- Final product SHA-256 `9b486d2bb4d429e3701e90b567b21a41ce16a058c58dc6e6a1b7008ec25a348c`. Manifest SHA-256 `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7`.
- Gallery returns, door, landings and floor guard at `671f9a46a15af771e9bd88597c5d384fa33fb410`, harness `b9f3d67411ead7473924663e3e2887ac864089017e6eae79cbdc8a7aedd41079`.
- Continuous crossings, walk controls, input, practice, room and support checks at `94133435639d8c8a7e77120aa31733f8ddb93e43`, harness `f466fe1d69eae3aec6a637eeee58efe66228cd2b62d0be67bdb5535ea1bb34df`. These source trees agree on the entire product. The final documentation commit is gated separately. The draft records its head and package hashes.
- All measurements use the guarded DESKTOP fast-start fixture, Flight alone or Flight plus Call of the Wild 1.14.4c-2.1 (CotW). Screens and full logs remain private. This is injected product input with real game commands. The fixture sets up the actor before takeoff. No relocation, reset, path substitution by the harness or door operation occurs between the two legs.
- Pro identified the release, intersection and evidence issues on candidate 1. The owner-designated independent review of candidate 2 remains open. No merge, live installation or release.

## Supported-area inventory

| Location | Tested behavior | Boundary |
|---|---|---|
| Jamandi’s throne room, central red carpet | 5.5 m in the two bays, both high clicks refused, cross at 0.5 m | High grants only inside the measured patches. The east wall has no high grant. |
| Irovetti’s palace, main gallery | 2.5 m, landing and a forward walk | The reverse walk to the former start misses. The west door stayed closed. |
| Palace atrium | Stationary 2.5 m in the western bay | The former eastern target no longer permits high travel. |
| Vordakai’s Tomb, level one | Climb on the two approaches | Raised sill exceeds 5 cm. Excluded from qualified crossings. |
| Tomb level two, VT6 | High rebase refused. Low motion and ridge landing checked | No high grant or unrestricted passage. |
| Throne room, TR2 | Reject the original high target. Check low movement and release separately | Walk toward X 24 is a separate exit. Preserve misses toward X 26.5. |
| Stag Lord fort, outdoor tower | High order refused and low flight in both directions | Only the measured platform. No seam claim. |
| Stag Lord interior, Old Sycamore level one, tavern common room | Low hover, refusal at 2.5 m, release | Interior point SI048 via SL1 loader. The tavern stair restricts by actual support, upstairs stays provisional. No room-wide grants. |
| Verified open sky | 9 m and ground control | No new free-air pathfinding. |

Uncovered interior spans use a provisional 3 m cap on **body top**, including native lift. The tested body has a 0.5 m radius and 1.8 m height. Live contact and geometry can veto a catalog result. [The coordinate record](INTERVALS.md) supersedes older grants.

## Indoor crossing and controls

On the central carpet the low ray sees about 1.41 m world Y. At 5.5 m above support the head reaches about 8.71, above the suspended ring. The visual triangle at X 20.5, Z 13.125 sits at Y 8.66013 even though the physical capsule test reported clear. Both directions require a real frame with that triangle inside the horizontal footprint. The paired series includes the nearest frame. The displayed red click leaves the same altitude, zero travel, zero orders and zero rolls. These are unpaused exploration trials with no combat account to debit.

Each trip uses seven accepted orders after takeoff. Five PageUp edits and Enter make one climb. PageDown five times and Enter bring the flyer back to 0.5 m. A new click confirms a green level order. Rise at the far end, test the reverse, descend, return and rise. Then land, check the cleared carrier and use a normal walking command. The same view and area must survive. A separate held-height test grades the 5 cm vertical standard even where arrival succeeds.

Values are metres. Arrival is XZ distance. The last column separates landing distance from post-landing walk error. Each row gives the highest absolute height error against the central ray and independently against sphere contact.

| Stack | Route | Leg | Orders | Travel | Arrival | Ray | Sphere | Land / walk |
|---|---|---|---:|---:|---:|---:|---:|---:|
| Flight | throne-crossing | out | 1 | 6.5656 | 0.0038 | 0.016926 | 0.000001 | — |
| Flight | throne-crossing | back | 1 | 6.8884 | 0.0151 | 0.015817 | 0.000001 | 0.0151 / 0.0320 |
| CotW | throne-crossing | out | 1 | 6.5122 | 0.0482 | 0.022454 | 0.000000 | — |
| CotW | throne-crossing | back | 1 | 6.8306 | 0.0337 | 0.019112 | 0.000000 | 0.0337 / 0.0241 |
| Flight | gallery-input | gallery | 1 | 8.2483 | 0.0142 | 0.000000 | 0.000000 | 0.0142 / 0.0351 |
| CotW | gallery-input | gallery | 1 | 8.2279 | 0.0172 | 0.000000 | 0.000000 | 0.0172 / 0.0434 |
| Flight | watchtower | out | 1 | 6.1121 | 0.0178 | 0.007980 | 0.007893 | — |
| Flight | watchtower | back | 1 | 6.2914 | 0.0256 | 0.008514 | 0.003175 | 0.0256 / 0.0171 |
| CotW | watchtower | out | 1 | 6.0869 | 0.0449 | 0.007964 | 0.007893 | — |
| CotW | watchtower | back | 1 | 6.2783 | 0.0175 | 0.008514 | 0.003175 | 0.0176 / 0.0207 |
| Flight | crossing | out | 1 | 5.5719 | 0.0194 | 0.094160 | 0.000002 | — |
| Flight | crossing | back | 1 | 5.5767 | 0.0476 | 0.086757 | 0.000002 | 0.0476 / 0.0344 |
| CotW | crossing | out | 1 | 5.5934 | 0.0023 | 0.098772 | 0.000003 | — |
| CotW | crossing | back | 1 | 5.6192 | 0.0227 | 0.092074 | 0.000001 | 0.0227 / 0.0093 |

Both stacks rechecked the unchanged turn, keyboard, mouse and pad paths. The interruption case retains Stop, blocked placement, active Wings loss and one settlement. The pilot trials exercise price and roll counts. Native step and attack checks exercise the handlers with fixture input and primed prediction. They cannot establish hardware delivery.

| Scenario | Flight | CotW |
|---|---:|---:|
| s10-floor-turn-open | 13/13 | 13/13 |
| s09-pad-floor-open | 20/20 | 20/20 |
| s09-destinations-preview-open | 18/18 | 18/18 |
| s09-destinations-pilot-open | 21/21 | 21/21 |
| s09-pad-pilot-open | 21/21 | 21/21 |

The practice trial witnesses setup, both floor labels, its timers and cleanup. It cannot certify physical input. Check the original red/green flicker, mouse motion, wheel, keys and gamepad on actual hardware.

## Closed door, placement and ownership

The old door test accepted an unfinished command after a timeout in a negative replay. The corrected test freezes its decision before cleanup, tracks the furthest of entity and view, latches opening and rejects a queued or moving command.

| Stack | Closed | Door X | Furthest X | Ended | Moving | Queued | Needed cleanup |
|---|---|---:|---:|---|---|---|---|
| Flight | True | -48.6940 | -50.9343 | True | False | False | False |
| CotW | True | -48.6940 | -50.9169 | True | False | False | False |

Release now checks for a changed carrier or observed foreign write before asking whether the view can place. Unknown state remains pending without a timeout discard. The native takeover trial leaves 1.75 m intact. A separate ordinary replacement restores placement, releases once and unloads. The earlier CotW walk after unload missed by 0.050520 m and the unchanged rerun passed at 0.047040 m. Both are retained.

The 0.050894 m airborne atrium miss repeated at 0.057980 m. The eastern metre was withdrawn. Current trials hold at X −61.5 and issue the same high move toward X −60, which must refuse without motion. The short never-flown atrium control is recorded separately. The larger survey does not extend the grant.

| Stack | Strip | Travel | Peak | Arrival | Landing | Carrier | Ended |
|---|---|---:|---:|---:|---:|---:|---|
| Flight | Gallery | 8.01417 | 0.000000 | 0.014168 | 0.014168 | 0.00000 | True |
| Flight | Atrium hover | 0.00000 | 0.000000 | 0.000000 | 0.000184 | 0.00000 | True |
| CotW | Gallery | 7.99393 | 0.000000 | 0.006065 | 0.006065 | 0.00000 | True |
| CotW | Atrium hover | 0.00000 | 0.000000 | 0.000000 | 0.000184 | 0.00000 | True |

## After landing

The game receives the same requested point after release as in a separate fresh-profile, never-flown trial. No test character is moved during a walk. Controls begin at the measured release point to 0.1 mm recording precision and require measured agreement within 1 mm. “Supplied” repeats the original two-point path. “Native” uses the game’s route. The JSON records source run IDs, actual starts, target, snap, last path point, final stops and the separate landing. An absent historical path endpoint is left blank.

| Stack | Case | Start | Target | Snap | Path end | Actual stop | Miss |
|---|---|---|---|---|---|---|---:|
| Flight | Gallery | [-44.0142, 1.44, -2.85] | [-36.0, 1.44, -2.85] | [-36.0, 1.44, -2.85] | [-36.0, 1.6612, -2.9053] | [-36.0141, 1.44, -2.9052] | 0.05697 |
| CotW | Gallery | [-43.9939, 1.44, -2.85] | [-36.0, 1.44, -2.85] | [-36.0, 1.44, -2.85] | [-36.0, 1.6612, -2.9053] | [-36.0085, 1.44, -2.9052] | 0.05588 |
| Flight | TR2-low | [25.5072, 1.3822, 4.5] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4334, 1.3815, 4.5] | 0.06663 |
| Flight | TR2-ordinary | [25.5049, 1.3822, 4.5] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4608, 1.3815, 4.5] | 0.03917 |
| Flight | TR2-exit | [25.5042, 1.3822, 4.5] | [24.0, 1.3827, 4.5] | [24.0, 1.3827, 4.5] | [24.0, 1.623, 4.5] | [24.0198, 1.384, 4.5] | 0.01981 |
| CotW | TR2-low | [25.5326, 1.3822, 4.4999] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4293, 1.3815, 4.5] | 0.07073 |
| CotW | TR2-ordinary | [25.5107, 1.3822, 4.5] | [26.5, 1.3827, 4.5] | [26.5, 1.3827, 4.5] | [26.4644, 1.6393, 4.5] | [26.4595, 1.3815, 4.5] | 0.04049 |
| CotW | TR2-exit | [25.5206, 1.3822, 4.4999] | [24.0, 1.3827, 4.5] | [24.0, 1.3827, 4.5] | [24.0, 1.623, 4.5] | [24.0159, 1.384, 4.5] | 0.01589 |

Old denotes candidate 1. Current denotes the final DLL. Previous denotes the narrowed atrium build, wide the original broader one. Release, first and baseline mark additional development controls, with exact pair identities in JSON. The extra baseline gallery uses the solo start on both stacks. The short atrium observation compares airborne and grounded travel, not a post-landing walk.

| Stack | Pair | Original miss | Never flown | Original path miss | Control path miss |
|---|---|---:|---:|---:|---:|
| Flight | old gallery | 0.07161 | 0.05815 | 0.05530 | 0.05530 |
| Flight | current gallery | 0.05697 | 0.06133 | 0.05530 | 0.05530 |
| Flight | old supplied | 0.06030 | 0.04331 | — | 0.03560 |
| Flight | current supplied | 0.06663 | 0.05270 | 0.03560 | 0.03560 |
| Flight | old native | 0.06258 | 0.05816 | — | 0.03560 |
| Flight | current native | 0.03917 | 0.06523 | 0.03560 | 0.03560 |
| Flight | current exit | 0.01981 | 0.02430 | 0.00000 | 0.00000 |
| Flight | atrium (short control) | 0.05089 | 1.04927 | 0.03510 | 0.03510 |
| Flight | wide gallery | 0.05961 | 0.05638 | 0.05530 | 0.05530 |
| Flight | baseline gallery | 0.05534 | 0.05798 | 0.05530 | 0.05530 |
| Flight | wide native | 0.06801 | 0.06091 | 0.03560 | 0.03560 |
| Flight | wide supplied | 0.05660 | 0.07216 | 0.03560 | 0.03560 |
| Flight | first supplied | 0.04198 | 0.04077 | 0.03560 | 0.03560 |
| Flight | first native | 0.06198 | 0.05434 | 0.03560 | 0.03560 |
| Flight | release supplied | 0.05549 | 0.05034 | 0.03560 | 0.03560 |
| Flight | release native | 0.04854 | 0.04185 | 0.03560 | 0.03560 |
| Flight | previous gallery | 0.07184 | 0.07244 | 0.05530 | 0.05530 |
| Flight | previous native | 0.05981 | 0.06233 | 0.03560 | 0.03560 |
| Flight | previous supplied | 0.03841 | 0.05511 | 0.03560 | 0.03560 |
| Flight | previous exit | 0.01881 | 0.03505 | 0.00000 | 0.00000 |
| CotW | old gallery | 0.05768 | 0.05643 | 0.05530 | 0.05530 |
| CotW | current gallery | 0.05588 | 0.05533 | 0.05530 | 0.05530 |
| CotW | old supplied | 0.07767 | 0.04059 | — | 0.03560 |
| CotW | current supplied | 0.07073 | 0.03618 | 0.03560 | 0.03560 |
| CotW | old native | 0.07935 | 0.05781 | — | 0.03560 |
| CotW | current native | 0.04049 | 0.05161 | 0.03560 | 0.03560 |
| CotW | current exit | 0.01589 | 0.02965 | 0.00000 | 0.00000 |
| CotW | atrium (short control) | 0.04442 | 1.05282 | 0.03510 | 0.03510 |
| CotW | wide gallery | 0.07153 | 0.06937 | 0.05530 | 0.05530 |
| CotW | baseline gallery | 0.05534 | 0.05741 | 0.05530 | 0.05530 |
| CotW | wide native | 0.08506 | 0.05479 | 0.03560 | 0.03560 |
| CotW | wide supplied | 0.05740 | 0.05394 | 0.03560 | 0.03560 |
| CotW | first supplied | 0.06118 | 0.03832 | 0.03560 | 0.03560 |
| CotW | first native | 0.04118 | 0.05393 | 0.03560 | 0.03560 |
| CotW | release supplied | 0.07281 | 0.05521 | 0.03560 | 0.03560 |
| CotW | release native | 0.05817 | 0.03590 | 0.03560 | 0.03560 |
| CotW | previous gallery | 0.05544 | 0.05613 | 0.05530 | 0.05530 |
| CotW | previous native | 0.05847 | 0.04481 | 0.03560 | 0.03560 |
| CotW | previous supplied | 0.05223 | 0.04820 | 0.03560 | 0.03560 |
| CotW | previous exit | 0.00892 | 0.03200 | 0.00000 | 0.00000 |

All four candidate 1 TR2 misses have controls. The never-flown control reproduced the two native-path misses and stopped within tolerance in both old supplied-path cases. Those two observations alone cannot explain the historical difference. For the new supplied-path starts, the unflown solo control also missed. In all these new comparisons the final path point lies 3.56 cm from the target on both sides of the comparison. A small remaining distance at command completion can put the final stop on either side of the threshold. No new Flight command, residual height or post-release position correction was observed. These are not guaranteed landing-adjacent walk targets. X 24 passed in all four current observations, after landing and without a flight.

Both old and current gallery reverse commands have the same 5.53 cm path error before the last movement step, including the never-flown controls. The fresh forward walk passes. The atrium ground control ended early and failed the observation distance. No causal inference relies on that row. The withdrawn high endpoint stays excluded. No movement rule or 5 cm threshold was changed.

## Retained sill failure

Every direction was measured on foot before any takeoff and again in low flight. The original four misses of 8.94–9.78 cm stand. The support sphere reaches the lip while the low centre ray can still see the slab. The position follows that contact even on foot. We did not lower the actor through geometry or substitute a sphere-relative tolerance. Heights at peak ray error are world Y. See the JSON for decimated traces, carrier and support labels.

| Stack | Direction | Height | Frames | XZ miss | Ray peak | Sphere peak | Ray Y | Sphere Y | Entity Y | View Y | Body top Y |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Flight | northbound | 0.0 | 52 | 0.00278 | 0.092245 | 0.00000224 | -7.96386 | -7.87162 | -7.87160 | -7.87160 | -6.07162 |
| Flight | northbound | 0.5 | 54 | 0.02960 | 0.099015 | 0.00000304 | -7.96386 | -7.86485 | -7.36480 | -7.36480 | -5.56485 |
| Flight | southbound | 0.0 | 56 | 0.02312 | 0.098659 | 0.00000143 | -7.96386 | -7.86520 | -7.86520 | -7.86520 | -6.06520 |
| Flight | southbound | 0.5 | 56 | 0.02780 | 0.093876 | 0.00000218 | -7.96386 | -7.86998 | -7.37000 | -7.37000 | -5.56999 |
| CotW | northbound | 0.0 | 52 | 0.00394 | 0.092312 | 0.00000152 | -7.96386 | -7.87155 | -7.87150 | -7.87150 | -6.07155 |
| CotW | northbound | 0.5 | 54 | 0.02250 | 0.094462 | 0.00000116 | -7.96386 | -7.86940 | -7.36940 | -7.36940 | -5.56940 |
| CotW | southbound | 0.0 | 58 | 0.01108 | 0.099794 | 0.00000238 | -7.96386 | -7.86407 | -7.86410 | -7.86410 | -6.06407 |
| CotW | southbound | 0.5 | 56 | 0.02581 | 0.090130 | 0.00000182 | -7.96386 | -7.87373 | -7.37370 | -7.37370 | -5.57373 |

## Attempt ledger

Counts are distinct run IDs across #30–33 in this correction cycle. **81 attempts, 39 passes, 37 failures and 5 incomplete launches.** The original 60 world-integration attempts remain in their earlier records (28 passes, 24 failures, 8 incomplete). No-result launches provide no gameplay evidence. Every attempt below passed restoration, owner-state comparison, lock and reservation release. Checks, receipt digests and exact binaries are indexed in [FINAL.json](FINAL.json).

### Final product

32 attempts, 21 passes, 10 failures and 1 incomplete launches. A red attempt stays red even when an independent subcheck is informative.

| Run | Stack | Source | Checks | Result |
|---|---|---|---:|---|
| 20261217T074420Z-r01-galleries | Flight | 671f9a4 | 19/20 | failed access: landing |
| 20261217T074552Z-r01-galleries | CotW | 671f9a4 | 19/20 | failed access: landing |
| 20261217T074745Z-r01-floor-guard | Flight | 671f9a4 | 0/0 | incomplete  |
| 20261217T074818Z-r01-floor-guard | Flight | 671f9a4 | 20/22 | failed floor: TR2-ground, floor: TR2-low |
| 20261217T075027Z-r01-floor-guard | CotW | 671f9a4 | 20/22 | failed floor: TR2-ground, floor: TR2-low |
| 20261217T075535Z-r01-throne-crossing | Flight | 9413343 | 19/19 | passed  |
| 20261217T075700Z-r01-throne-crossing | CotW | 9413343 | 19/19 | passed  |
| 20261217T075846Z-r01-walk-replay | Flight | 9413343 | 28/44 | failed pair: old native, pair: wide supplied, pair: wide native, pair: first native, pair: release supplied, pair: previous supplied, pair: current supplied, pair: previous native, pair: current native, control: atrium, pair: atrium, pair: old gallery, pair: wide gallery, pair: baseline gallery, pair: previous gallery, pair: current gallery |
| 20261217T080029Z-r01-walk-replay | CotW | 9413343 | 31/44 | failed pair: old native, pair: wide supplied, pair: wide native, pair: first native, pair: release supplied, pair: current native, control: atrium, pair: atrium, pair: old gallery, pair: wide gallery, pair: baseline gallery, pair: previous gallery, pair: current gallery |
| 20261217T080235Z-r01-gallery-input | Flight | 9413343 | 11/11 | passed  |
| 20261217T080348Z-r01-gallery-input | CotW | 9413343 | 11/11 | passed  |
| 20261217T080523Z-r01-watchtower | Flight | 9413343 | 19/19 | passed  |
| 20261217T080651Z-r01-watchtower | CotW | 9413343 | 19/19 | passed  |
| 20261217T080841Z-r01-crossing | Flight | 9413343 | 17/19 | failed passage: out height, passage: back height |
| 20261217T081006Z-r01-crossing | CotW | 9413343 | 17/19 | failed passage: out height, passage: back height |
| 20261217T081153Z-r01-other-rooms | Flight | 9413343 | 11/11 | passed  |
| 20261217T081322Z-r01-other-rooms | CotW | 9413343 | 11/11 | passed  |
| 20261217T081513Z-r01-arch-audit | Flight | 9413343 | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T081627Z-r01-arch-audit | CotW | 9413343 | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T081803Z-r01-throne-survey | Flight | 9413343 | 12/12 | passed  |
| 20261217T081902Z-r01-throne-survey | CotW | 9413343 | 12/12 | passed  |
| 20261217T082021Z-s10-floor-turn-open | Flight | 9413343 | 13/13 | passed  |
| 20261217T082211Z-s10-floor-turn-open | CotW | 9413343 | 13/13 | passed  |
| 20261217T082423Z-s09-pad-floor-open | Flight | 9413343 | 20/20 | passed  |
| 20261217T082616Z-s09-pad-floor-open | CotW | 9413343 | 20/20 | passed  |
| 20261217T082829Z-s09-destinations-preview-open | Flight | 9413343 | 18/18 | passed  |
| 20261217T083204Z-s09-destinations-preview-open | CotW | 9413343 | 18/18 | passed  |
| 20261217T083555Z-s09-destinations-pilot-open | Flight | 9413343 | 21/21 | passed  |
| 20261217T083834Z-s09-destinations-pilot-open | CotW | 9413343 | 21/21 | passed  |
| 20261217T084134Z-s09-pad-pilot-open | Flight | 9413343 | 21/21 | passed  |
| 20261217T084332Z-s09-pad-pilot-open | CotW | 9413343 | 21/21 | passed  |
| 20261217T084551Z-r01-world-practice | Flight | 9413343 | 9/9 | passed  |

### Earlier builds

49 attempts, 18 passes, 27 failures and 4 incomplete launches. The exploratory east aisle returned short. Its first multi-point diagnostic also passed airborne Y to the support probe and recorded zero valid height samples. It failed and provides no height evidence. A corrected probe starts from a measured low ray. The central carpet low-only survey preceded the final grants.

| Run | Stack | Source | Checks | Result |
|---|---|---|---:|---|
| 20261217T055320Z-r01-floor-guard | Flight | b9947e7 | 19/22 | failed floor: TR2-ground, floor: TR2-ordinary, floor: TR2-exit |
| 20261217T055725Z-r01-floor-guard | Flight | 0bb1f17 | 20/22 | failed floor: TR2-ground, floor: TR2-low |
| 20261217T055934Z-r01-floor-guard | CotW | 0bb1f17 | 20/22 | failed floor: TR2-low, floor: TR2-ordinary |
| 20261217T060205Z-s10-floor-turn-open | Flight | 0bb1f17 | 13/13 | passed  |
| 20261217T060355Z-s10-floor-turn-open | CotW | 0bb1f17 | 13/13 | passed  |
| 20261217T061017Z-r01-arch-audit | Flight | b6a537b | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T061130Z-r01-throne-survey | Flight | b6a537b | 4/4 | passed  |
| 20261217T061221Z-r01-room-baseline | Flight | b6a537b | 15/16 | failed access: landing |
| 20261217T061913Z-r01-throne-survey | Flight | eaa084f | 7/7 | passed  |
| 20261217T062004Z-r01-throne-survey | CotW | eaa084f | 7/7 | passed  |
| 20261217T062622Z-r01-galleries | Flight | 28e232c | 0/0 | incomplete  |
| 20261217T062655Z-r01-galleries | Flight | 28e232c | 18/19 | failed access: landing |
| 20261217T062824Z-r01-galleries | CotW | 28e232c | 17/19 | failed access: landing, room: atrium flight |
| 20261217T063015Z-r01-floor-guard | Flight | 28e232c | 19/22 | failed floor: TR2-ground, floor: TR2-low, floor: TR2-ordinary |
| 20261217T063227Z-r01-floor-guard | CotW | 28e232c | 20/22 | failed floor: TR2-low, floor: TR2-ordinary |
| 20261217T063501Z-r01-other-rooms | Flight | 28e232c | 11/11 | passed  |
| 20261217T063630Z-r01-other-rooms | CotW | 28e232c | 11/11 | passed  |
| 20261217T063822Z-r01-arch-audit | Flight | 28e232c | 0/0 | incomplete  |
| 20261217T063855Z-r01-arch-audit | Flight | 28e232c | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T064009Z-r01-arch-audit | CotW | 28e232c | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T064144Z-r01-throne-survey | Flight | 28e232c | 7/7 | passed  |
| 20261217T064235Z-r01-throne-survey | CotW | 28e232c | 7/7 | passed  |
| 20261217T064538Z-r01-galleries | Flight | d514d83 | 19/20 | failed access: landing |
| 20261217T064710Z-r01-galleries | CotW | d514d83 | 19/20 | failed access: landing |
| 20261217T064904Z-r01-floor-guard | Flight | d514d83 | 20/22 | failed floor: TR2-ground, floor: TR2-ordinary |
| 20261217T065113Z-r01-floor-guard | CotW | d514d83 | 19/22 | failed floor: TR2-ground, floor: TR2-low, floor: view replacement |
| 20261217T065345Z-r01-other-rooms | Flight | d514d83 | 11/11 | passed  |
| 20261217T065514Z-r01-other-rooms | CotW | d514d83 | 11/11 | passed  |
| 20261217T065705Z-r01-arch-audit | Flight | d514d83 | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T065819Z-r01-arch-audit | CotW | d514d83 | 8/12 | failed sill: ground northbound, sill: ground southbound, arch: northbound, arch: southbound |
| 20261217T065954Z-r01-throne-survey | Flight | d514d83 | 7/7 | passed  |
| 20261217T070045Z-r01-throne-survey | CotW | d514d83 | 7/7 | passed  |
| 20261217T070149Z-r01-floor-guard | CotW | d514d83 | 20/22 | failed floor: TR2-low, floor: TR2-ordinary |
| 20261217T070903Z-r01-throne-crossing | Flight | 6135896 | 14/16 | failed passage: back arrival, passage: back height |
| 20261217T071023Z-r01-throne-crossing | CotW | 6135896 | 14/16 | failed passage: back arrival, passage: back height |
| 20261217T071204Z-r01-walk-replay | Flight | 6135896 | 26/36 | failed pair: wide native, pair: first native, pair: release supplied, pair: current native, pair: old gallery, control: atrium, pair: atrium, pair: wide gallery, pair: baseline gallery, pair: current gallery |
| 20261217T071339Z-r01-walk-replay | CotW | 6135896 | 25/36 | failed pair: wide supplied, pair: wide native, pair: first native, pair: current supplied, pair: current native, pair: old gallery, control: atrium, pair: atrium, pair: wide gallery, pair: baseline gallery, pair: current gallery |
| 20261217T071737Z-r01-throne-survey | Flight | 100c1cf | 8/8 | passed  |
| 20261217T072107Z-r01-throne-crossing | Flight | 2cd0fc5 | 9/11 | failed passage: out arrival, passage: out height |
| 20261217T072212Z-r01-throne-crossing | CotW | 2cd0fc5 | 9/11 | failed passage: out arrival, passage: out height |
| 20261217T072338Z-r01-walk-replay | Flight | 2cd0fc5 | 25/36 | failed pair: wide native, pair: first supplied, pair: first native, pair: release supplied, pair: current native, control: atrium, pair: atrium, pair: old gallery, pair: wide gallery, pair: baseline gallery, pair: current gallery |
| 20261217T072514Z-r01-walk-replay | CotW | 2cd0fc5 | 25/36 | failed pair: old native, pair: wide supplied, pair: first native, pair: release supplied, pair: current supplied, control: atrium, pair: atrium, pair: old gallery, pair: wide gallery, pair: baseline gallery, pair: current gallery |
| 20261217T072901Z-r01-aisle-track | Flight | 173d58e | 5/37 | failed passage: probe-1 arrival, passage: probe-1 height, passage: probe-2 arrival, passage: probe-2 height, passage: probe-3 arrival, passage: probe-3 height, passage: probe-4 arrival, passage: probe-4 height, passage: probe-5 arrival, passage: probe-5 height, passage: probe-6 arrival, passage: probe-6 height, passage: probe-7 arrival, passage: probe-7 height, passage: probe-8 arrival, passage: probe-8 height, passage: probe-9 arrival, passage: probe-9 height, passage: probe-10 arrival, passage: probe-10 height, passage: probe-11 arrival, passage: probe-11 height, passage: probe-12 arrival, passage: probe-12 height, passage: probe-13 arrival, passage: probe-13 height, passage: probe-14 arrival, passage: probe-14 height, passage: probe-15 arrival, passage: probe-15 height, passage: probe-16 arrival, passage: probe-16 height |
| 20261217T073347Z-r01-throne-survey | Flight | 505e1ce | 9/9 | passed  |
| 20261217T073446Z-r01-carpet-track | Flight | 505e1ce | 0/0 | incomplete  |
| 20261217T073520Z-r01-carpet-track | Flight | 505e1ce | 21/21 | passed  |
| 20261217T073928Z-r01-throne-survey | Flight | 756787c | 0/0 | incomplete  |
| 20261217T074001Z-r01-throne-survey | Flight | 756787c | 11/11 | passed  |
| 20261217T074053Z-r01-throne-survey | CotW | 756787c | 11/11 | passed  |

## Verification

The Windows gate at `94133435639d8c8a7e77120aa31733f8ddb93e43` passed 608 / 7 / 85 behavior, input identity and transaction checks. Gate log SHA-256 `6bf159f022a1d7d4b94a4f122428fc2c175795cf6a5120b4902f7de1726efeda`. The input runs use the same pinned source and carrier protections as the world scenarios. The ledger retains earlier failed qualifications alongside the checks on this DLL. Only the explicit candidate is packaged. The harness, game and saves stay out of the archive.
