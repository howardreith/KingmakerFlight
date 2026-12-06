# Hover stance (Sprint 03, charter M2 part 1)

## What it is

At any airborne height, a humanoid Flight holds in the air hangs its legs in a relaxed stance instead of standing or
walking:
- the thighs tilt 15° forward from straight down;
- the lower legs trail 30° back, so the knees bend 45°;
- the legs part 4° each.

The stance blends in over the first 0.3 s of flight. It is defined against the character's own axes and bone lengths,
so it is the same every frame. While travelling, the legs hold it rather than running in place. The upper body keeps
its animation, so attacks and casting look as they normally do.

The stance is presentation only:
- `HoverPoseOverlay` runs in `LateUpdate` at execution order 32000, after animation.
- It writes only the rotations of the two thigh and two lower-leg bones under the character avatar. The pelvis, the upper
  body and anything it holds keep exactly the animation's pose.
- If an animation crouches the hips so low that the relaxed legs would hang below the unit's own height, the legs fold up
  instead, by as little as reaches the target of the feet 5 cm above that height. The fold stops at full: the target is
  not guaranteed in a crouch deeper than full fold can answer. At full fold the lower legs tilt 80° back and the thighs up
  to 60° forward (knees bent up to 140°); the thigh tilt is capped from the measured bone lengths so the feet always
  trail the hips by at least 2 cm. The turn-based combat stance needs this. An earlier version
  raised the pelvis, which moved the whole upper body and a held weapon's collider with it.
- It never writes the entity, its position, the view or avatar root, or the carrier. Both legs are checked every frame
  before writing: a body with any joint, rigidbody, or collider other than one on the game's cosmetic `ClothCollider`
  layer anywhere in a leg is not posed. The fixture's legs carry four cape colliders on that layer, reported in the
  stance's status. Mechanical height, reach, area membership and movement cost therefore come from the entity exactly as
  before.
- On unload, the product restores every still-owned leg rotation and forgets every rig synchronously, before its host is
  destroyed, so a paused or culled animator needs no further tick. A rotation another writer changed since is kept.
- Each written bone keeps the animator's last rotation, compared exactly. If the animator skipped a frame (culled or
  paused), a bone still holding the stance's write is reset to that rotation before the stance is applied again, so
  nothing compounds. Bones still holding the stance's writes are restored when the stance stops, and a failure part way
  through a frame undoes that frame's writes.

Supported bodies have a character avatar with unique, active `Pelvis`, `L_/R_Up_leg`, `L_/R_leg` and `L_/R_foot` bones,
each leg a chain under the pelvis. The chain is rechecked every frame. Any other body is left alone and reported as
unsupported.

## Native evidence

Run `20261206T213446Z-s03-hover-open`, on head `edfe6eb` (product DLL `a7a893a2…`), in ThornRiverCamp at the qualified
open spot, passed 16/16 with a clean verdict. The flyer is a Human Fighter with the vanilla `FeatureWingsDraconicRed`,
granted in the isolated copy. Everything was measured on every captured frame after the stance was applied, and each
clip's per-frame record is saved beside it in the run's evidence.

| Phase | Feet above the floor | Knee bend | Feet relative to hips | Legs relative to pelvis |
|---|---|---|---|---|
| Grounded idle | 0.098 m | 23° | — | — |
| Hover idle at 0.5 m, stance on | 0.649–0.653 m | 45° | trailing by 0.111 m | still to 0.002 m |
| Hover idle at 0.5 m, stance off | 0.601 m | 17° | 0.085 m ahead | — |
| Travel 2.99 m out and back (to 0.039 m) at 0.5 m | 0.55–0.65 m, each direction | 45° | trailing | at most 0.059 m: no walk cycle |
| Attack at 0.5 m (21 swing frames and the first frame after the strike) | 0.45–0.55 m | 45° or more (legs folded up to full in the lunge) | trailing | — |
| After landing | 0.099 m | — | not trailing | stance released (`not posed`) |

The stance's status lists two cape colliders on the `ClothCollider` layer in the legs, which move with them. Nothing
else is written.

Mechanics with the stance on and off:
- **Stance state:** confirmed for the flyer at each measurement: posed and advancing (161 frames) while on, frozen (0
  frames) while off.
- **Height and position:** entity and view positions identical, and the carrier's exact bits identical (the marked
  0.5 m value).
- **Reach:** the engine's own `IsReach` in both directions is true, with distance 1.30 m against a limit of 1.61 m, at
  0.5 m and at 1.5 m, both ways. At this horizontal spacing the engine's mechanics distance doesn't change with the
  1 m climb.
- **Movement:** a 1 m climb charged 0.492 s both ways, by the product and by the engine's own move cooldown.

The attack was the window's only attack rule, and it hit.

Earlier runs on this PR record the problems found on the way:
- the stance refused for the cape colliders (`203111Z`, `203606Z`);
- the drawn weapon switching the stance off mid-attack (`204146Z`);
- the camera drifting off the flyer (`203606Z`–`204806Z`);
- checks the runner still required by their old names (`205246Z`);
- after the pelvis lift was replaced by the leg fold, two over-strict harness tests (`212243Z`, `213023Z`).

## Review clips

From run `20261206T213446Z`, in `docs/evidence/s03/`. Each is cropped to half the screen around the flyer from the game's camera, kept on the flyer and zoomed
fully in at its fixed angle. Baron, grounded, stands beside the flyer for comparison.

| Clip | Shows |
|---|---|
| `01-grounded-idle.gif` | The ordinary standing stance |
| `02-hover-idle.gif` | The stance at the lowest airborne height (0.5 m) |
| `03-hover-pose-off.gif` | The same hover without the stance (straight, standing legs), for comparison |
| `04-hover-travel.gif` | 3 m out and back at 0.5 m: legs held, no running in place |
| `05-hover-attack.gif` | An attack in native turn-based combat: the upper body animates; in the lunge the legs fold up to keep the feet clear |
| `06-landing-grounded.gif` | Landing and the return to the grounded stance |

## Limits

- One body was checked (the fixture's human), in light armour with a weapon and shield. Robes, other races and body
  proportions, polymorph shapes and the inventory doll are not covered.
- The camera's fixed pitch shows the floor gap less directly than a side view would. The measurements are the record of
  clearance.
- There is no travel lean or idle bob. Both are allowed by the charter, but neither is needed for the stance.
