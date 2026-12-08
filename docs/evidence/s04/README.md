# Sprint 04 evidence: the flight panel

Native run `20261208T174041Z-s04-ui-panel-open`:
- **Where:** the isolated copy, in the qualified open area.
- **Product:** head `518af33` (the fixes for Pro's rereview of `4274303`), DLL SHA-256
  `1fd497b3a960a0c4fa2dab2ac6a5dae9b46f048498c8793144c2784158324c97`.
- **Verdict:** 18/18 checks, clean restoration.
- **Character:** the fixture's human ("Flight Tester"), given the vanilla Red Draconic Wings in the copy. The game names
  the toggle "Wings". For the held-press check the ally ("Baron") was given the same Wings, then had them removed.
- **Earlier passes:** `20261208T045029Z` (16/16, `d1858c8`, after Codex round 14), `20261208T034411Z` (16/16,
  `436a1e4`) and `20261207T230731Z` (16/16, `353a0b8`) cover planning, cost, refusal, recovery, cancel and landing.
  They predate the held-press checks. The screenshots below are from the newest run.

| Screenshot | What it shows |
|---|---|
| `panel-01-panel-discovered.png` | The selected flyer with Wings on: the panel appears, says "Wings: can fly." and offers Take off. Before the Wings it was hidden. |
| `panel-04-climb-refused.png` | Turn-based, the flyer's turn, at 3.0 m with 11.1 ft of movement left: a planned climb to 7.0 m is shown refused in red with the reason. Confirm refused it and spent nothing. |
| `panel-05-climb-recovered.png` | After Lower: a climb to 6.0 m that "Costs 9.8 ft of movement; 11.1 ft left this turn". Confirm spent exactly that. |
| `panel-06-landing-shown.png` | The next turn, at 7.0 m after the held-press check's climb: "Landing: Costs 23 ft of movement; 36.7 ft left this turn." The readout above it still shows the held press's refusal: "Flight: the character's height changed while the button was held; nothing was done. Press it again." |
| `panel-07-landed.png` | Landed: 23 ft spent, 13.8 ft left. The panel shows the grounded flyer again. |

## A held click acts only on what its press began on (Pro S04-9-F1)
- **Fix:** a mouse press on a panel button records what the panel showed for that button: the character, its height,
  the plan, and the cost line the button acts on. The click that ends the press acts only if the panel still shows
  the same. Otherwise it is refused: "... while the button was held; nothing was done. Press it again." The
  execution-time checks (affordability, a stale plan) stay.
- **How it was exercised:** with the game's own UGUI event sequence sent to the Land button through the game's event
  system: pointer down, then the change, the panel's refresh (30 frames), then pointer up and the click. No mouse input
  was involved. Calling only the click handler could not reproduce the gap.
- **Selection change, out of combat:** Land was pressed on the flyer at 3 m. The airborne ally (also at 3 m) was then
  selected, and the panel showed "Flight: Baron" before the release. The click was refused as "the selection changed";
  both stayed at 3.0 m.
- **Height change, on the flyer's turn:** Land was pressed at 6.0 m. The flyer then climbed to 7.0 m by the ascend
  key's command, which cost 0.492 s of movement. The click was refused as "the character's height changed". The flyer
  stayed at 7.0 m, and exactly the climb was spent (0.492126 s against 0.492126 s); no landing was billed.
- **Positive control:** a fresh, unchanged press and release on Land, as the same UGUI events, landed the flyer and
  spent exactly the quoted 23 ft (3.445 s), once.
- **Takeoff read (Pro's rereview):** when a grounded character's height cannot be read, the takeoff now refuses with the
  same reason its quote shows. Before, the read threw and the native guard landed every flyer. This is covered offline
  only (`AnUnreadableHeightRefusesTheTakeoffWithoutFaultingTheOtherFlyer`: the other flyer stays airborne and nobody
  spends movement; it fails without the fix).

## Input
- **Kind:** of the 13 panel actions in the run, 12 reached their buttons through each button's own click handler, and
  the final Land through the UGUI event sequence above. Each click's record names its kind and why. The two held-press
  checks also used the UGUI event sequence.
- **Mouse path:** for 7 clicks the game window held the foreground, so the harness posted calibrated mouse moves to it.
  Unity's pointer stayed at the screen centre after every move, so it never reached a button and no press was posted.
  For the other 5 clicks the window lacked the foreground, so no mouse event was posted at all. Every such click fell
  back to the button's handler, and the record says so.
- **Click-through:** the check that no panel action issued a move order (counted at dispatch) covers the panel's own
  actions. It is not evidence that a real mouse click on the panel never reaches the world. That is the separate
  physical mouse check in `MOUSE-PLAYTEST.md`.

## Observation
- **Movement bar fill:** in run `230731Z` the game's yellow movement line above the action bar matched the panel's
  "movement left": about a quarter at 11.4 ft, about half at 20.3 ft. This run's screenshots were not measured for it.
- **Movement bar number:** the bar's number ("29 / 40", "40 / 40") did not follow the movement left. Neither run
  establishes what it counts.
