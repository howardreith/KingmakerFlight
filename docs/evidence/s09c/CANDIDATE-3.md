# Sprint 09C candidate 3 · Level flight after travel

A fixed hit can change from the flyer's own column to a reachable point, or vice versa. The passive mouse preview now compares the original snapped point with the moving flyer. It resolves again on a change of classification. An equivalent vertical hover follows the flyer's feet without another search. The 0.5 m inclusive radius, deliberate retarget threshold, first wheel edit, explicit pins, controller, approval and settlement paths retain their previous rules.

[Source delta](https://github.com/howardreith/KingmakerFlight/compare/6642a3af7d498596f145ca14eaa6231f9df61f42...249e828c12f3da0114e169ec31ba07048e64c77e) · [Product](https://github.com/howardreith/KingmakerFlight/blob/249e828c12f3da0114e169ec31ba07048e64c77e/src/KingmakerFlight/Native/FlightDestinations.cs) · [Native assertions](https://github.com/howardreith/KingmakerFlight/blob/249e828c12f3da0114e169ec31ba07048e64c77e/tools/RuntimeHarness/MovingColumn.cs) · [Selected samples](PASSIVE-SAMPLES.json) · [Physical checklist](#physical-checklist)

## Ordinary click with no height gesture

The harness supplies one world hit during a native 4 m flight and holds it through arrival. The flyer is at 0.5 m. Destinations on, pilot off, one selected flyer with its own Wings. The injected sample goes through the product input reader. Actual orders, movement, balance and pose come from the game. The fixture is reset between trials. The absence of a preview before deliberate input and a genuine busy refusal after it are both required.

Hit is horizontal distance to the snapped hit after travel. Generation follows the moving, settled and pre-confirmation samples. Cost is the displayed quote before the confirming input. The remaining columns cover that input alone. Offset is final horizontal error relative to the intended return or stationary point. Exploration has no combat budget. All distances, debits and costs are metres. CotW denotes Flight with Call of the Wild.

### Before · same product bytes as candidate 2

Both **14/18**. Four ordinary-click assertions failed per stack. The distant target stayed refused. Clicking inside the radius walked the flyer. Both wheel directions and both preview sweeps passed in each mode tested.

| UTC | Stack | Case | Hit m | Passive | Generation | Shown cost | Orders | Walks | Spent | Walk debit | Altitude | Offset |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 213839 | Flight | exploration leave | 3.4161 | refused | 7 → 7 → 7 | 0.0000 | 0 | 0 | 0.0000 | 0.0000 | 0.5000 | 3.4161 |
| 213839 | Flight | exploration enter | 0.4808 | allowed | 9 → 9 → 9 | 0.0000 | 1 | 1 | 0.0000 | 0.0000 | 0.5000 | 0.4564 |
| 213839 | Flight | turn leave | 3.2183 | refused | 22 → 22 → 22 | 0.0000 | 0 | 0 | 0.0000 | 0.0000 | 0.5000 | 3.2183 |
| 213839 | Flight | turn enter | 0.4800 | allowed | 24 → 24 → 24 | 0.4800 | 1 | 1 | 0.4535 | 0.4535 | 0.5000 | 0.4800 |
| 214218 | CotW | exploration leave | 3.3883 | refused | 7 → 7 → 7 | 0.0000 | 0 | 0 | 0.0000 | 0.0000 | 0.5000 | 3.3883 |
| 214218 | CotW | exploration enter | 0.4805 | allowed | 9 → 9 → 9 | 0.0000 | 1 | 1 | 0.0000 | 0.0000 | 0.5000 | 0.4634 |
| 214218 | CotW | turn leave | 3.2655 | refused | 22 → 22 → 22 | 0.0000 | 0 | 0 | 0.0000 | 0.0000 | 0.5000 | 3.2655 |
| 214218 | CotW | turn enter | 0.4800 | allowed | 24 → 24 → 24 | 0.4800 | 1 | 1 | 0.4824 | 0.4824 | 0.5000 | 0.4800 |

### After · candidate 3

The far target is allowed **before** clicking. A fresh click starts one level order, with spending equal to native walking in combat. A 0.48 m target is neutral and agrees with a new hover after leaving and returning. A click there produces zero orders, walks and spend.

| UTC | Stack | Case | Hit m | Passive | Generation | Shown cost | Orders | Walks | Spent | Walk debit | Altitude | Offset |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 214808 | Flight | exploration leave | 3.4138 | allowed | 7 → 8 → 8 | 0.0000 | 1 | 1 | 0.0000 | 0.0000 | 0.5000 | 0.0159 |
| 214808 | Flight | exploration enter | 0.4864 | neutral | 10 → 11 → 11 | 0.0000 | 0 | 0 | 0.0000 | 0.0000 | 0.5000 | 0.0000 |
| 214808 | Flight | turn leave | 3.2887 | allowed | 24 → 25 → 25 | 3.2887 | 1 | 1 | 3.3290 | 3.3290 | 0.5000 | 0.0000 |
| 214808 | Flight | turn enter | 0.4800 | neutral | 27 → 28 → 28 | 0.0000 | 0 | 0 | 0.0000 | 0.0000 | 0.5000 | 0.0000 |
| 215140 | CotW | exploration leave | 3.4194 | allowed | 7 → 8 → 8 | 0.0000 | 1 | 1 | 0.0000 | 0.0000 | 0.5000 | 0.0299 |
| 215140 | CotW | exploration enter | 0.4828 | neutral | 10 → 11 → 11 | 0.0000 | 0 | 0 | 0.0000 | 0.0000 | 0.5000 | 0.0000 |
| 215140 | CotW | turn leave | 3.2146 | allowed | 24 → 25 → 25 | 3.2146 | 1 | 1 | 3.2081 | 3.2081 | 0.5000 | 0.0000 |
| 215140 | CotW | turn enter | 0.4800 | neutral | 27 → 28 → 28 | 0.0000 | 0 | 0 | 0.0000 | 0.0000 | 0.5000 | 0.0000 |

In all 16 corrected trials the original hit stayed fixed. We replayed a duplicate of the outbound route's callback with a constructed path. It was discarded. During 12 more inspection frames the generation, search count, pose, order count, balance and roll count stayed stable. A moving return requires a fresh approval search. The endpoint tolerance is 0.15 m for a walk and 1 mm for no walk. The combat level check compares actual spending with the engine's own time debit as well as allowing 0.15 m of walking variation from the quote. No inspection charges or rolls.

## First Ctrl + wheel edit, then Enter

The same hit receives one upward detent after arrival. A distant target gives one diagonal order. A near one gives only a vertical ascent. An already correct passive preview can reuse its route. The first edit still has to classify the current hit.

### Before

| UTC | Stack | Case | Hit m | Passive | Generation | Shown cost | Orders | Walks | Spent | Walk debit | Altitude | Offset |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 213839 | Flight | exploration leave | 3.3162 | refused | 12 → 12 → 13 | 0.0000 | 1 | 1 | 0.0000 | 0.0000 | 1.5000 | 0.0290 |
| 213839 | Flight | exploration enter | 0.4832 | allowed | 15 → 15 → 16 | 0.0000 | 1 | 0 | 0.0000 | 0.0000 | 1.5000 | 0.0000 |
| 213839 | Flight | turn leave | 3.2421 | refused | 27 → 27 → 28 | 4.2421 | 1 | 1 | 4.2421 | 3.2921 | 1.5000 | 0.0000 |
| 213839 | Flight | turn enter | 0.4800 | allowed | 30 → 30 → 31 | 1.0000 | 1 | 0 | 1.0000 | 0.0000 | 1.5000 | 0.0000 |
| 214218 | CotW | exploration leave | 3.4036 | refused | 12 → 12 → 13 | 0.0000 | 1 | 1 | 0.0000 | 0.0000 | 1.5000 | 0.0122 |
| 214218 | CotW | exploration enter | 0.4801 | allowed | 15 → 15 → 16 | 0.0000 | 1 | 0 | 0.0000 | 0.0000 | 1.5000 | 0.0000 |
| 214218 | CotW | turn leave | 3.2119 | refused | 27 → 27 → 28 | 4.2119 | 1 | 1 | 4.2119 | 3.2319 | 1.5000 | 0.0000 |
| 214218 | CotW | turn enter | 0.4800 | allowed | 30 → 30 → 31 | 1.0000 | 1 | 0 | 1.0000 | 0.0000 | 1.5000 | 0.0000 |

### After

| UTC | Stack | Case | Hit m | Passive | Generation | Shown cost | Orders | Walks | Spent | Walk debit | Altitude | Offset |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 214808 | Flight | exploration leave | 3.2270 | allowed | 14 → 15 → 15 | 0.0000 | 1 | 1 | 0.0000 | 0.0000 | 1.5000 | 0.0187 |
| 214808 | Flight | exploration enter | 0.4800 | neutral | 17 → 18 → 18 | 0.0000 | 1 | 0 | 0.0000 | 0.0000 | 1.5000 | 0.0000 |
| 214808 | Flight | turn leave | 3.1933 | allowed | 31 → 32 → 32 | 4.1933 | 1 | 1 | 4.1933 | 3.2171 | 1.5000 | 0.0000 |
| 214808 | Flight | turn enter | 0.4800 | neutral | 34 → 35 → 35 | 1.0000 | 1 | 0 | 1.0000 | 0.0000 | 1.5000 | 0.0000 |
| 215140 | CotW | exploration leave | 3.1757 | allowed | 14 → 15 → 15 | 0.0000 | 1 | 1 | 0.0000 | 0.0000 | 1.5000 | 0.0009 |
| 215140 | CotW | exploration enter | 0.4850 | neutral | 17 → 18 → 18 | 0.0000 | 1 | 0 | 0.0000 | 0.0000 | 1.5000 | 0.0000 |
| 215140 | CotW | turn leave | 3.2227 | allowed | 31 → 32 → 32 | 4.2227 | 1 | 1 | 4.2227 | 3.1756 | 1.5000 | 0.0000 |
| 215140 | CotW | turn enter | 0.4800 | neutral | 34 → 35 → 35 | 1.0000 | 1 | 0 | 1.0000 | 0.0000 | 1.5000 | 0.0000 |

## Stability and compatibility

80 required phases with fresh caption evidence, including recovery from a real refusal. A caption has to be observed on screen within the required bounds. Unity pointer span measures the cursor in the game, independently of the injected samples. [Per-phase observations](CAPTIONS-3.json).

| UTC | Sweep | Phases | Fresh / visible | Stable green | False red | New searches | Genuine red | Recovery | Unity span px |
|---|---|---|---|---|---|---|---|---|---|
| 214808 | drag-open | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 22 | 0.0000 |
| 214808 | wheel-open | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |
| 214808 | drag-turn | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 22 | 0.0000 |
| 214808 | wheel-turn | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |
| 215140 | drag-open | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 22 | 0.0000 |
| 215140 | wheel-open | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |
| 215140 | drag-turn | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 22 | 0.0000 |
| 215140 | wheel-turn | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |

The two stacks also exercised level, vertical and combined orders, first wheel targeting, fresh confirmation, interruptions and changed approval with both pilot settings. The Flight-only legacy run exercises the original aiming path. Posting 300 moves to the game window displaced the Unity cursor by 0 px on both axes. These are narrow reruns. [Candidate 2](CANDIDATE-2.md) retains the wider controller and interrupted-cost evidence on its own build. Existing uneven-ground and displacement limits still apply.

## Build and all attempts

Windows `scripts/Test.ps1` on `249e828c12f3da0114e169ec31ba07048e64c77e` passed 580 behavior, 7 build-input and 85 transaction tests. Gate log SHA-256 `144df2532ff9dc6ebdf4122e67847243862e55c6a45f49ae2fcec4f8d9ab86a3`. Manifest 0.1.3, both experiments default off. 7 passing final runs, 132 checks. All attempts used the disposable copy. Inventories, copy restoration and reservation release verified. The baseline changed only harness and required checks. Private logs, captures and profiles remain local.

| Native run (UTC) | Source | Stack | Checks | Verdict |
|---|---|---|---|---|
| `20261216T213839Z-s09-destinations-preview-open` | 5ced40f | Flight | 14/18 | failed |
| `20261216T214218Z-s09-destinations-preview-open` | 5ced40f | CotW | 14/18 | failed |
| `20261216T214808Z-s09-destinations-preview-open` | 249e828 | Flight | 18/18 | passed |
| `20261216T215140Z-s09-destinations-preview-open` | 249e828 | CotW | 18/18 | passed |
| `20261216T215528Z-s09-destinations-open` | 249e828 | Flight | 21/21 | passed |
| `20261216T215805Z-s09-destinations-open` | 249e828 | CotW | 21/21 | passed |
| `20261216T220102Z-s09-destinations-pilot-open` | 249e828 | Flight | 21/21 | passed |
| `20261216T220338Z-s09-destinations-pilot-open` | 249e828 | CotW | 21/21 | passed |
| `20261216T220636Z-s08-aim-steady-open` | 249e828 | Flight | 12/12 | passed |

| Commit | DLL SHA-256 | Harness SHA-256 |
|---|---|---|
| 5ced40f | 9b1fe5dee61f429020933ac25b5efa7eea2cc82cb55c2d32e16497ed648552a4 | 306827fd8c0ce05df36005538cd9c6f55d3bd8f7b20102b1a27521b73b440f90 |
| 249e828 | 943e10b33ac1553b6531ebc08c968c800c2a91c859334d6bf348cb0f1cc5a013 | 306827fd8c0ce05df36005538cd9c6f55d3bd8f7b20102b1a27521b73b440f90 |

## Physical checklist

**Hardware delivery and the original red/green flashing report remain open.** Use open, level ground in a disposable test. Avoid VT6 on this build. It contains no indoor protection.

1. With both options off, use Wings and Ctrl + drag. Sweep over legal ground and past a real obstruction, then cancel. Note any false red or disappearing caption.
2. Enable experimental destinations only. Click about 4 m away at minimum hover. Leave the pointer alone. There should be no immediate busy marker on the accepted target.
3. During a new flight deliberately aim just under the moving flyer. Keep the pointer and camera still. Wait for arrival and an allowed return. Click once without Ctrl or keys. Expect one level trip back.
4. Repeat aiming just inside half a metre of the endpoint. Expect a neutral mark and no short walk. Try Ctrl + wheel over both near and far marks. Release Ctrl and check the retained height before Enter.
5. Repeat the same floor sweep as step 1 with the wheel gesture. Check plain zoom, Page Up over a toolbar, Escape and landing. Record a short clip of unexpected color changes with both settings and the mod stack visible.
