# Sprint 04: physical mouse check for the flight panel (owner)

About 5 minutes, on the combined corrected build (#10's head, which carries #9). It covers what no harness run could:
a real mouse the game follows, and whether a click on the panel reaches the world.

**Use a disposable profile and save.** This build can reload a character saved while airborne at a height Flight can
no longer clear. Do not play this on a campaign save you want to keep.

The game in mouse mode (not gamepad). One party character with the Wings toggle, standing on open, walkable ground at
a starting spot, **S**. Turn-based combat is not needed.

**Keep the camera fixed from step 1 to the end.** A click that leaks through the panel would order a walk to the ground
under it. That is only visible if the character stands somewhere else when the click comes.

| Step | Do | Pass |
|---|---|---|
| 1 | Select the character and turn its Wings on, so the panel shows. Place the camera so that open, walkable ground lies under the panel's **Take off** button (call that spot **P1**) and under an empty part of its background (**P2**). Note both spots, then turn the Wings off: the panel hides. | The panel hides with the Wings off. |
| 2 | Positive control: with the panel hidden, left-click P1. | The character walks to P1. |
| 3 | Left-click S. | The character walks back to S. |
| 4 | Positive control: left-click P2, then left-click S again. | It walks to P2, then back to S. |
| 5 | Turn the Wings on. The panel shows over P1 and P2, with the character standing at S. Check that nobody stands at P1 or P2. | The panel shows the character, "Wings: can fly." and Take off. |
| 6 | Click **Take off** once (over P1). | One action: the panel plans "Take off to 3.0 m?". The character stays at S; no walk toward P1. |
| 7 | Click **Cancel**. | The plan is gone and nothing changed. The character stays at S. |
| 8 | Click the panel's **background** over P2 (an empty area, not a button). | Nothing happens. The character stays at S; no walk toward P2. |

Record a pass or fail per step, and anything unexpected. Any walk toward P1 or P2 in steps 6–8 is a click-through fail.
If step 2 or 4 does not walk, the control failed: choose other spots and start again.
