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
- It turns only the thigh and lower-leg bones under the character avatar.
- If an animation crouches the hips so low that the hanging feet would sink below the unit's own height, it raises the
  `Pelvis` bone, by at most 0.8 m, so the feet stay at least 5 cm above that height. The turn-based combat stance does
  this.
- It never writes the entity, its position, the view or avatar root, or the carrier. A body with simulated physics under its
  pelvis (a joint, a rigidbody the physics engine moves, or a collider attached to one) is not posed at all (rechecked
  every second), because a pelvis lift or leg turn would push it. Plain colliders and kinematic rigidbodies on the bones
  follow their transforms. The fixture has six cape colliders on the `ClothCollider` layer on its legs, torso and pelvis,
  and in combat a drawn weapon in the hand. They move with the stance exactly as they move with every animation frame,
  and their count, layers and kinematic bodies are reported in the stance's status. Mechanical height, reach, area membership and movement cost therefore come from the entity exactly as before.
- Each bone keeps the animator's last pose, rotation and position separately. If the animator skipped a frame (culled or
  paused), a channel still holding the stance's write is reset to that pose before the stance is applied again, so
  nothing compounds. Channels still holding the stance's writes are restored when the stance stops, and a failure part
  way through a frame undoes that frame's writes.

Supported bodies have a character avatar with unique, active `Pelvis`, `L_/R_Up_leg`, `L_/R_leg` and `L_/R_foot` bones,
each leg a chain under the pelvis. The chain is rechecked every frame. Any other body is left alone and reported as
unsupported.

## Native evidence

Run `20261206T200034Z-s03-hover-open`, on head `da7ff85` (product DLL `52493c55…`), in ThornRiverCamp at the qualified
open spot, passed 16/16. The flyer is a Human Fighter with the vanilla `FeatureWingsDraconicRed`, granted in the isolated
copy. Everything was measured on every captured frame after the stance was applied.

| Phase | Feet above the floor | Knee bend | Feet relative to hips | Legs relative to pelvis |
|---|---|---|---|---|
| Grounded idle | 0.095–0.098 m | 18° | — | — |
| Hover idle at 0.5 m, stance on | 0.649–0.653 m | 45° | trailing by 0.111 m | still to 0.002 m |
| Hover idle at 0.5 m, stance off | 0.601 m | 17° | 0.085 m ahead | — |
| Travel 3 m out and back at 0.5 m | 0.55–0.65 m | 45° | trailing | at most 0.059 m: no walk cycle |
| Attack at 0.5 m (combat crouch, pelvis lifted) | 0.55 m | 45° | trailing | — |
| After landing | 0.099–0.100 m | — | not trailing | stance released (`not posed`) |

Mechanics with the stance on and off:
- **Height and position:** entity and view positions identical, and the carrier's exact bits identical (the marked
  0.5 m value).
- **Reach:** distance to the target 1.300 m both ways.
- **Movement:** a 1 m climb charged 0.492 s both ways, by the product and by the engine's own move cooldown.

The attack started and its rule fired (a hit at 1.30 m).

## Review clips

From run `20261206T200034Z`, in `docs/evidence/s03/`. Each is cropped around the flyer from the game's camera, zoomed
fully in at its fixed angle. Baron, grounded, stands beside the flyer for comparison.

| Clip | Shows |
|---|---|
| `01-grounded-idle.gif` | The ordinary standing stance |
| `02-hover-idle.gif` | The stance at the lowest airborne height (0.5 m) |
| `03-hover-pose-off.gif` | The same hover without the stance (straight, standing legs), for comparison |
| `04-hover-travel.gif` | 3 m out and back at 0.5 m: legs held, no running in place |
| `05-hover-attack.gif` | An attack in native turn-based combat: the upper body animates, the legs keep the stance |
| `06-landing-grounded.gif` | Landing and the return to the grounded stance |

## Limits

- One body was checked (the fixture's human), in light armour with a weapon and shield. Robes, other races and body
  proportions, polymorph shapes and the inventory doll are not covered.
- The camera's fixed pitch shows the floor gap less directly than a side view would. The measurements are the record of
  clearance.
- There is no travel lean or idle bob. Both are allowed by the charter, but neither is needed for the stance.
