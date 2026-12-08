# Sprint 04: physical mouse check for the flight panel (owner)

About 5 minutes, on the combined corrected build (#10's head, which carries #9). It covers what no harness run could:
a real mouse the game follows, and whether a click on the panel reaches the world.

**Use a disposable profile and save.** This build can reload a character saved while airborne at a height Flight can
no longer clear. Do not play this on a campaign save you want to keep.

The game in mouse mode (not gamepad). A party character with the Wings toggle on, selected, so the panel shows, and
standing on open, walkable ground.

| Step | Do | Pass |
|---|---|---|
| 1 | Positive control: hide the panel (select a character without Wings, or turn the Wings off), then left-click open ground a few metres away. | The character walks there. This is the ground used below. |
| 2 | Show the panel again (the character with Wings, selected, on the ground). Pan the camera so that the ground from step 1 lies under the panel. | The panel shows the character. |
| 3 | Click **Take off** once. | One action: the panel plans a takeoff to 3.0 m ("Take off to 3.0 m?"). Nobody moves; no move order. |
| 4 | Click **Cancel**. | The plan is gone; nothing changed; in turn-based combat no movement is spent. Nobody moves. |
| 5 | Click the panel's **background** (an empty area of the panel, not a button), over the ground from step 1. | Nothing happens: no move order, nobody moves. |

Record a pass or fail per step and anything unexpected. If that ground cannot be brought under the panel, click its
background anywhere: any walk from a click on the panel is a fail.
