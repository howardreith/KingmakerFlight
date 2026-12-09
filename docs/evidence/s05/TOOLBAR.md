# S05-2 evidence: the Wings icon takes off and lands

## What the player gets

The character's own **Wings** ability on the action bar becomes Flight's control. The game places it there when the
character gains Wings.

**Takeoff.** A grounded click takes off to 3 m. If the Wings are off, the same click turns them on through the game's
own toggle and takes off. The toggle keeps the ability's restrictions.

**Landing.** An airborne click lands at the quoted cost. The Wings stay on.

**The light.** The icon's animated border is lit exactly while Flight holds the character airborne. The game draws that
border from the toggle, so Flight sets it after the slot's own update.

**The hover hint.** It shows the next click's order and cost, or the refusal reason. The game's tooltip stays as it is.

**Refusals.** A refusal says why and changes nothing.

**Busy.** Each accepted order makes the icon busy for 0.6 s, so a double click never takes off and lands at once.

**The held press.** A press is bound to what the icon showed when the button went down: the order a click would give,
the character's height and the cost. The click that ends it orders nothing, and says so, if any of these changed while
the button was held:
- the selection (this applies whenever the gesture touches a Wings action at either end);
- the button itself (it now holds anything other than that Wings ability, another ability of the same character
  included);
- the order (a key took the character off meanwhile, so the click would now land);
- whether the order was shown as allowed (a press that showed a refusal never carries the order out because the
  refusal cleared meanwhile: real-time combat ended, or the movement came back);
- the height or the cost (a key changed the height meanwhile).

A landing by pointer click is ordered from the height the press showed, so the command path's own stale-plan check
applies as it does for the panel. The movement left is still checked by the order itself. Hotkeys have no press and
decide at the key.

**One command path.** Every order goes through `FlightApi.ExecuteTo`, the same path the panel and the controller use.

**What is unchanged.** Other abilities, characters the player does not control, and Flight disabled all keep the game's
behaviour. Granting the feature, loading and redrawing never take off.

## Native evidence

Runs `20261209T173009Z-s05-toolbar-open` (Flight alone) and `20261209T175236Z-s05-toolbar-open` (with Call of the Wild
1.14.4c-2.1) passed all 20 checks on both stacks, on build `05453d6`, DLL `edd6c217…`. Earlier builds passed the checks
they had:
- `051e651` (DLL `9b9dec28…`), the rebound button: `20261209T154521Z` and `161131Z`, 19 of 19 each;
- `4584e7b` (DLL `45c65635…`), the owner review's finding on the held press: `20261209T134336Z` and `143418Z`, 18 of
  18 each;
- `ae01682` (DLL `3dbf3700…`): `20261209T003539Z` and `003745Z`.

The screenshots are from run `20261209T002015Z` on `e2ff9c2`; the rendering code is unchanged since. Every check
passed:

- **Setup.** The game placed both Wings icons on the bar itself. Granting the ability and redrawing the bar took nobody
  off. The loaded stack matches the staging receipt.
- **Grounded.** With the Wings on, the icon is unlit. The drawn hint reads "Click to take off to 3.0 m. Free out of
  combat."
- **Takeoff and landing.** A click took A off to a measured 3 m and lit the icon, whose hint then offered "land from
  3.0 m". The next click landed A, unlit, with the Wings still on.
- **Wings off.** One click turned them on and took off:
  - outcome: "turning the Wings on to take off...";
  - a second click in the same frame was busy: "already taking off; wait for it to finish";
  - exactly one takeoff.
- **B independently.** B's own icon took B off and landed it while A stayed grounded.
- **Held press.** A press on A's icon was held while the selection changed to B, and B's Wings had been placed in the
  same bar position. The release ordered nobody ("the selection changed while the Wings button was held; nothing was
  done"). No move order was issued and nothing moved.
- **Held press from another ability.** A press on another of A's abilities, held while the selection changed to B's
  Wings in that position, ordered nobody either. It changed no toggle of A's or B's.
- **Held press, same character (owner review, finding 1).** Both runs:
  - pressed while grounded, then the key command took A off to 3.0 m: the release did not land (A stayed at 3.0 m);
  - pressed while flying at 3.0 m, then the key command climbed to 4.0 m: the release did not land (A stayed at 4.0 m);
  - each release was refused with "what the Wings button would do changed while it was held; nothing was done. Click
    it again", with no move order and no movement;
  - a fresh, unchanged press then landed A, with the Wings still on.
- **Held press that showed a refusal (owner review 2, finding 1).** In turn-based combat, flying at 3.0 m with 1.5 m of
  movement left, the icon showed "Click to land from 3.0 m. Refused: not enough movement left". The button went down;
  while it was held the turn's movement was raised to 6.0 m (the engine's own movement cooldown, test setup), so the
  hint read "Click to land from 3.0 m. Costs 9.8 ft of movement; 19.7 ft left this turn". The order, height, charge
  and cost were the same as at the press. The release did not land: "what the Wings button would do changed while it
  was held; nothing was done", A stayed at 3.0 m and the movement was unchanged.
- **Held press, the button rebound.** A press on A's Wings icon; while it was held, the bar position and the physical
  button were given another of A's abilities, with the same selection. The release triggered nothing: "the button
  changed while the Wings button was held; nothing was done", no command started, no toggle changed, A stayed on the
  ground. The bar does not redraw from its settings without a selection change, so the harness rebound the button
  itself.
- **Turn-based combat, on A's turn:**
  - the drawn hint read "Click to take off to 3.0 m. Costs 9.8 ft of movement; 40 ft left this turn.";
  - the click spent exactly 1.476 s, the quote at the live speed.
- **Too little movement.** After walking, the hint read "land from 3.0 m … Refused: not enough movement left: 9.8 ft of
  altitude needs 9.8 ft of movement, 4.9 ft left". The click refused with the same reason. Height, light and movement
  were unchanged.
- **Fresh turn.** The landing, quoted "Costs 9.8 ft of movement; 40 ft left this turn.", landed A and spent exactly the
  quote. The icon was unlit afterwards.
- **Every click** was the game's UGUI event sequence (pointer down, up, click) on the slot's own button. Each was released
  and dispatched once, with no move order and no movement.

**Input tier.** UGUI events sent through the game's event system to the real slot button. No physical mouse.

**Screenshots.**
- `toolbar-t01-hover-takeoff.png`: grounded, with the hint.
- `toolbar-t02-airborne-lit.png`: airborne.
- `toolbar-t03-landed-in-combat.png`: landed on a fresh turn.

Enlarged action bars are in `toolbar-*-bar.png`. Slot 7, the Wings, is unlit on the ground and lit in the air. In these
runs the hint is drawn at the screen centre, because the harness doesn't move the real pointer.

## Review

Codex, read-only and confined to the worktree:

| Round | Blocking | Medium | Low | Answered in |
|---|---|---|---|---|
| 1 | 2 | 4 | 3 | `82be779` |
| 2 | 1 | 3 | 3 | `8ef67f8` |
| 3 | 1 | 2 | 1 | `e2ff9c2` |
| 4 | 0 | 2 | 2 | `ae01682` |

Owner review (2026-12-09), one medium finding, answered in `4584e7b`: a held Wings press could change from takeoff to
landing, or land from another height. The key command in the test is Flight's own key path, called by the harness.

Codex after the owner review, one medium finding on this PR, answered in `ebf7aa1`: a held Wings press whose button is
rebound to a non-Wings action dispatched the replacement.

Owner review 2 (2026-12-09), one medium finding on this PR, answered in `05453d6`: a held press that showed a refusal
could still carry the order out. The press now records whether the order it showed was allowed.

Native findings fixed on the way:
- the hover patch's parameter name, which made the install fail (`1ae8b05`);
- the same-frame turn-on takeoff, followed by a second click that landed, fixed by the transition (`82be779`);
- the game drawing the lit border from the toggle, so it now follows Flight's airborne state (`24d296e`).

## Limits

- The refusal that cleared while held was a movement refusal in turn-based combat. Real-time combat ending while the
  button is held is the same comparison and was not exercised natively.
- No physical mouse or hotkey press. Hotkeys are expected to reach the same slot click; not observed. The held-press
  cases used the game's UGUI pointer events on the slot's own button and Flight's key command path, not a physical
  Page Up.
- The console UI's action bar (gamepad mode) was not exercised. The panel and D-pad flight mode remain the controller
  path.
- The ability's own restrictions were exercised offline only: a resource-limited or blocked toggle refuses.
- The mutagen Wings have no toggle, so they keep the panel, keys and controller only.
