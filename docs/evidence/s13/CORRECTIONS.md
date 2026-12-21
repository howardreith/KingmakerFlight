# Sprint 13 candidate 5 correction evidence

**Draft #40, lab only.** Version 0.1.3 and defaults are unchanged. The integrated player build is in draft #41. This page supplements the [candidate 4 record](CLOSEOUT.md). See the [per-attempt manifest](correction.json) for both successful and excluded runs.

## What changed

- F2. The four supplied tests ran against `69ca250567778f2a6cb113506d7139b19c43cab3` on Windows. Two denied presses captured a hold and the two legal holds passed (678/680 overall). All four now pass. The original one-metre Core probe is retained in `ReviewSpellHoldTests.cs`. An allowed Land on the active source alone can hold. The click still rechecks the original offer, including affordability. A denied or stale toolbar landing cannot replace the approved height instruction. The separate key path can still replace it, even on refusal.
- F3. Both turn fixtures previously rejected expiry using the order's raw hash and a distinct mapped effect serial. They now pass. Dispel must name the original order token. One comparison of the order and expiry uses mapped serials, with the existing fallback for old unmapped observations. The negative cases include an unbound dispel and different hashes that reuse one serial. The source tokens and flight serials must still differ.
- The shortcut recorder now separates the temporary command from the stored action at every index. The transfer check compares the latter even at position 139. Removing or changing that action during removal or return fails the replay. Both native full bars recorded a rendered command and the same usable stored ability underneath.

## Turn results

Native testing used a three-metre course to leave enough frames for the pointer gesture, a climb from 7.5 to 8.5 m and the pilot off. The approved budgets were the quote plus 0.25 m or 12 m for the legal hold. All values below are metres. Each cell includes one settlement. The last altitude was sampled one second after release or arrival.

| Stack and active source | Left at denied drag / click | Final height with no press / drag-off / refused click | Charge in each case | Legal hold height / charge |
|---|---:|---:|---:|---:|
| Flight, Fly | 2.600 / 2.610 | 8.5 / 8.5 / 8.5 | 5 | 7.980 / 4.009 |
| Flight, Wings | 2.251 / 2.273 | 8.5 / 8.5 / 8.5 | 4 | 7.967 / 3.467 |
| Provider, Fly | 2.660 / 2.748 | 8.5 / 8.5 / 8.5 | 5 | 7.955 / 3.946 |
| Provider, Wings | 2.196 / 2.164 | 8.5 / 8.5 / 8.5 | 4 | 7.964 / 3.464 |

The landing prices near halfway were about 4 m for Fly and 8 m for Wings. The legal holds kept their press height. Fly's two held charges include measured native walk overruns of 0.049 and 0.037 m. The cost rules and settlement code did not change. No delayed landing or height supersession occurred. The trial injects UGUI down/up events. During movement the button received a click but did not dispatch it. The harness invoked the same mechanic slot's click on that frame and verified one refusal from the recipient. This proves handler behavior. Physical pointer delivery remains open.

## Build and audit

| Artifact | SHA or count |
|---|---|
| [Frozen source](https://github.com/howardreith/KingmakerFlight/tree/1dc20d35119ac4a666d6ea07108d24de1d148358) | `1dc20d35119ac4a666d6ea07108d24de1d148358` |
| Product | `542188eb7e1c3d11fdc332e3a0606e220d620b059fe2566bc7030c2ce34c51d6` |
| Harness | `b6d7a4e9d614628faaa99d6b8ce895021bb81c7c4d1fec9ec701159526b2cf14` |
| Private candidate 5 ZIP | `25c204ea3bbc8e31825c4011e375868b86f70d11954327d975c925f394676866` |
| Windows gate | 680 behavior, 7 build, 93 runtime |
| Frozen native subset | 4 passes, 55/55 checks |

The frozen runs cover both landing stacks and the pilot-off and pilot-on settlement controls. The accepted and refused late keys retained their intended behavior. Another 15 passes from `3dfa187132eb6d983f9e88a86687d5b79b91eb0f` used the same product and the previous harness. These include both stacks' wrong icons, full bars, turn descents and cold transfers plus the provider removal/return chain. Only the older combat scenario and offline tests changed afterward. All 19 passes replayed, totaling 248 checks. The 73 original qualified records at `0d76b141b146c1e495d6ebcd18fb7e5c774d0728` also replayed and are counted separately.

The three excluded attempts remain visible. Starting combat at 7.5 m failed to engage, so the encounter now starts at 3 m before the test budget is set. A second trial exposed missing click dispatch. Two Sprint 8 controls still expected an unaffordable hold near 7.55 m of travel. They now verify a legal press at 4 m and retain the late Stop, arrival, measured overrun and exact debit checks.

Every attempt restored the disposable copy, matched the protected inventory without owner writes and released both locks. Reopening the private archive verified exactly the tested product DLL and unchanged Info.json. No saves, game files, logs or packages are included here.
