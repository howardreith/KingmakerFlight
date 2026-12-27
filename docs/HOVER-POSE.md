# Hover stance (charter 1.2)

## Sprint 15 travel pose

This is a visual experiment awaiting native comparison. Horizontal velocity comes from the unit's actual X/Z displacement in game time. A 75 ms filter, a short speed dead band and eased travel weight bridge a brief stall. Heading rotates at up to 360 degrees per second. The lean reaches 66 degrees from vertical and the bank is bounded at 16 degrees. The legs trail in a frame pitched up to 54 degrees. A vertical move supplies no horizontal speed. A discontinuity discards the previous samples.

On a supported humanoid the overlay steadies the spine and clavicles, raises the gaze along travel and aims the arms back with a slight elbow bend. It yields the upper body to attacks, spellcasting, equipment changes, hits and other non-locomotion actions. It leaves unknown upper rigs to native animation. The leg overlay still checks the complete feet for clearance. The rig preserves the animated pose of the torso locator read by the game's soft collider and restores its own rotations before simulation. The root, carrier and pelvis remain native.

Review side and three-quarter views on the same body, camera and route. Check low hover, robe and weapon clearance, a reversal, arrival, attack or cast and the first frame after release. A filter test cannot establish the quality of those frames.

## Earlier hover stance and evidence

At any airborne height, a humanoid Flight holds in the air lets its legs hang beneath its hips instead of standing or
walking (Sprint 06; it replaces the Sprint 03 stance, whose 45° knees and folded legs the owner read as sitting):
- the thighs point almost straight down: 4° forward on the right leg, 7° on the left;
- the knees are only slightly relaxed: the lower legs trail 10° and 16° back, so the knees bend 14° and 23°;
- the legs part 3° each, and the feet hang with the toes 20° below level;
- the feet stay below the knees and trail the hips by about 5 to 7 cm.

While the character travels (0.5 m/s or faster) the legs sweep modestly rearward, easing in and out over 0.35 s of game
time: the thighs swing 10° back and the lower legs trail 12° further, so the feet trail the hips by about 22 cm. The legs
do not cycle. The torso and the hips are not turned: there is no added body lean. Since Sprint 16 (owner item 2) the
pelvis's height above the root follows a slow average (0.45 s of game time) of its animated height while travelling, so
the walking stride's rise and fall (about 12 cm) no longer bobs the gliding body; its sway and every other bone stay as
animated, and the animated value is restored before the next simulation.

The legs are drawn up only for clearance. Each frame the stance takes the reference surface (the ground the flight's
altitude is measured from: the unit's own height less its altitude) and keeps the lowest point of each foot, toes
included, at least 5 cm above it:
- at comfortable altitudes nothing is near, so the legs hang free whatever the animation does with the hips;
- at the 0.5 m minimum the hanging feet are still about 0.4 m above the ground while the hips are at standing height;
- only when an animation lowers the hips far enough (a melee lunge at 0.5 m lowers them about 0.6 m) are the legs drawn
  up, by as little as the clearance needs. The lower legs trail back first and the thighs come forward late, so a small
  correction never looks seated. The limit is thighs 35° forward and lower legs 85° back; the feet always stay below the
  knees and behind the hips.
- the 5 cm is a rule, not a target. When even that limit cannot keep both feet clear (hips within about half a metre of
  the surface), the stance writes nothing for that frame: the legs stay exactly as the animation has them, the pelvis is
  never moved to make room, and the stance blends in again once the hips are high enough. What is written is also
  measured every frame, both complete feet (the ankle, every bone below it as it then is, however far below, and the
  sole), with no tolerance: a written pose whose feet are not 5 cm clear is undone before the frame is shown. So that
  rounding never decides it, the stance is solved for 5.5 cm. If the feet as written still measure short (toes the
  animation moved, a bone the solve did not know), up to two more are tried in that frame: the full stance instead of
  a blend, then a fold deeper by what was measured short. If none measures clear, nothing is written. A stance that
  was withheld is not tried again for a quarter of a second, so the legs cannot flicker between the two.

The stance blends in over 0.3 s from the first frame it can pose; after any release and rebuild during a flight, or when it is
switched back on, it blends in again from the animated legs. It is defined against the character's own axes and bone lengths,
so it is the same every frame. The upper body keeps its animation, so attacks and casting look as they normally do.

The stance is presentation only:
- `HoverPoseOverlay` runs in `LateUpdate` at execution order 32000, after animation.
- It writes only the rotations of the two thigh, two lower-leg and two foot bones under the character avatar. Each is
  first brought to its reference orientation in the character's own frame (the animator's pose when the stance began),
  so neither the legs' twist nor the ankles follow a walk or run cycle or the pelvis's sway. The thigh and lower leg are
  then aimed at the stance's targets, and the foot is drooped. The pelvis, the upper body and anything it holds keep
  exactly the animation's pose.
- It never writes the entity, its position, the view or avatar root, or the carrier. Both legs are checked every frame
  before writing: a body with any joint, rigidbody, or collider other than one on the game's cosmetic `ClothCollider`
  layer anywhere in a leg is not posed. Mechanical height, reach, area membership and movement cost therefore come from
  the entity exactly as before; the feet may hang below the unit's own height, which changes none of them.
- Landing and unload give the legs back to the animator, not to a stored pose. Each written bone keeps the animator's
  last rotation, compared exactly: a bone the animator has rewritten is left as it is, and only a bone still holding the
  stance's own last write (the animator did not run: culled or paused) is put back to the animator's last output. On
  unload this happens synchronously for every rig, before the host is destroyed. A rotation another writer changed since
  is kept. A failure part way through a frame undoes that frame's writes.

Supported bodies have a character avatar with unique, active `Pelvis`, `L_/R_Up_leg`, `L_/R_leg` and `L_/R_foot` bones,
each leg a chain under the pelvis. The chain is rechecked every frame. Any other body is left alone and reported as
unsupported.

## Native evidence (Sprint 06)

Final candidate `683a7d5`, product DLL `4552a409…`; run identities, both stacks and the stills and clips for visual
acceptance are in `docs/evidence/s06/README.md`. The stance scenarios passed on Flight alone and with Call of the Wild
1.14.4c-2.1: `s03-hover-open` 18 of 18 (`20261210T023649Z`, `20261210T030343Z`), `s03-hover-unload` 6 of 6
(`20261210T023829Z`, `20261210T030552Z`), `s06-pose-bodies-open` 9 of 9 (`20261210T033304Z`, `20261210T032542Z`).

Measured in `20261210T023649Z` (a man in scale mail with flail and shield):

| Phase | Thighs from straight down | Knee bend | Feet trail the hips | Lowest foot bone above the ground | Drawn up |
|---|---|---|---|---|---|
| Hover idle at 0.5 m | at most 7.6° | 14° and 23° | 5 to 7 cm | 0.42 m | no |
| Hover idle at 3 m | at most 7.6° | 14° and 23° | 5 to 7 cm | 2.89 m | no |
| Travel at 0.5 m, sweep fully in (20 and 30 frames) | at most 6.7° | 16° and 25° | 20 to 22 cm | 0.34 m | no; feet from hips 0.0 cm, leg bones turn 0.0°: no walk cycle |
| Attack at 0.5 m, turn-based (19 frames while the attack ran) | at most 23° | up to 91° in the lunge | up to 25 cm | 0.09 m | up to 0.76 of the limit: the lunge lowers the hips to 0.34 m above the unit |

- **Takeoff:** the takeoff itself reaches 0.5 m; the blend turned the legs without a jump over 0.3 s of game time.
- **Stance off and on:** entity, view, carrier bits and owned altitude identical; every stance-off frame holds the
  animator's own six rotations, each written by the animator that frame; switched back on it blends in again.
- **Combat:** the engine's reach decision (both ways, at 0.5 m and 1.5 m) and the movement charged for a 1 m climb are
  the same with the stance on and off.
- **Landing and unload:** all six leg bones hold the animator's rotations on 5 of 5 frames after landing; the unload
  restored the still-owned bones and tracked no rig afterwards.
- **Other bodies** (`s06-pose-bodies-open`): a female pregenerated ranger in the outfit she arrives in and in a robe, and
  a male pregenerated sorcerer in a robe, each posed by the same rig at 0.5 m and 3 m with the measurements of the idle
  rows above, and released on landing.

## Sprint 03 record (the earlier stance)

This section is the record of the Sprint 03 stance (thighs 15° forward, lower legs 30° back, folded to keep the feet above
the unit's own height). Its measurements and clips describe that stance, not the current one; the mechanical findings
(what the stance writes, what it never writes, restoration, the blend) still hold and were run again in Sprint 06.

Every run was in the isolated copy, with a clean verdict and clean restoration.

**Round-25 corrections and Codex rounds 26–31 (`c339db8`–`52e21a5`):** every corrected head was run once, and each passed
hover 16/16 and unload 6/6:

| Tested head | Product DLL | Hover | Unload | Stance-off frames equal to the animator |
|---|---|---|---|---|
| `c339db8` | `54684380…` | `20261207T131458Z` | `20261207T131654Z` | 40/40 |
| `a7abab0` | `1e07cdfe…` | `20261207T132038Z` | `20261207T132219Z` | 28/28 |
| `d07a6e8` | `3b5bf193…` | `20261207T132604Z` | `20261207T132747Z` | 28/28 |
| `df2d5c2` | `9a6c9501…` | `20261207T133120Z` | `20261207T133302Z` | 43/43 |
| `9c5fb54` | `bd54c072…` | `20261207T133825Z` | `20261207T134016Z` | 30/30 |
| `52e21a5` | `348b0ea1…` | `20261207T174044Z` | `20261207T174237Z` | 30/30, each written by the animator that frame |

On `df2d5c2`:
- **Blends:** at most 2.8° between frames on takeoff, and 0.7° when the stance is switched back on. Both match 0.3 s of
  game time.
- **Feet:** 0.65 m above the floor in hover and 0.60 m with the stance off.
- **Landing:** 5 grounded frames hold the animator exactly.
- **Unload:** the controlled landing restored the 5 owned bones exactly.

The head `52e21a5` adds round 30's proof that the animator wrote every stance-off bone, with round 31's frame-order fix.
Its product code is that of `f0c16b1`: round 30's check under the incoming avatar. Its run `20261207T174044Z` held all 30
stance-off frames at the animator's own six rotations, each bone written by the animator that frame and none holding the
stance's last rotation; the takeoff and re-enable blends stayed within 2.9° between frames over 0.3 s.

The runs below are on product DLL `83647556…`, built from `56f827b` (with #7's corrections merged). The harness's later
checks (`9f05092`–`cdbd497`) leave the product unchanged.

**Head `cdbd497`:** `20261207T071429Z-s03-hover-open` 16/16 and `20261207T071309Z-s03-hover-unload` 6/6.
- **Takeoff blend:** 44 consecutive frames, at most 2.9° between frames. Every weight equals the elapsed game time over
  0.3 s, capped at 1.
- **Re-enable blend:** after the stance was switched back on, 44 consecutive frames, at most 3.1° between frames, the
  weight rising again from 0 over 0.3 s.
- **Controlled landing:** the five bones the stance itself recorded as owned went back to the known base exactly on the
  release frame. The sixth had been rewritten and kept its value.
- **Measurements and clips:** they match the run below, `064307Z`, on the same product DLL.

**`20261207T064307Z-s03-hover-open`: 16/16, ThornRiverCamp at the qualified open spot.**
- **Setup:** the flyer is a Human Fighter with the vanilla `FeatureWingsDraconicRed`, granted in the isolated copy.
- **Measurements:** every credited frame carries the rig's own same-frame stamp, and each clip's per-frame record is
  saved beside it in the run's evidence.
- **Takeoff blend:** from the last grounded frame, 38 consecutive frames over 1 s. The rig's own weight, applied on each
  sampled frame, rose from 0 through intermediate values to 1. The legs turned at most 2.9° between frames.

| Phase | Foot bones above the surface beneath the unit | Knee bend | Feet relative to hips | Leg movement |
|---|---|---|---|---|
| Grounded idle | 0.094–0.120 m | — | — | — |
| Hover idle at 0.5 m, stance on | 0.649–0.653 m | 45° | trailing by 0.111 m | feet from hips 0.0 m; leg bones and feet turn 0.0° |
| Hover idle at 0.5 m, stance off | 0.601 m | 17° or more | 0.085 m ahead | feet from hips 0.9 cm; leg bones turn up to 2° (the idle's own motion varies between runs) |
| Travel 2.95 m away from the camera and 2.96 m back (to 0.003 m), 31 and 32 frames while moving | 0.55–0.65 m, each direction | 45° | trailing | feet from hips at most 1.4 cm; leg roll at most 2.4°; feet 0.0°: no walk cycle |
| Attack, side-on, at 0.5 m (all 21 frames captured while the issued attack ran, follow-through included, with the stance held on each; one rule, matched to the issued attack under the fixture's conditions (not an attack of opportunity; the issued attack the flyer's only attack command, and running; nothing else issued), a hit, with the flyer at 0.50 m as it began and as it resolved; the command's recorded result `Interrupt`) | 0.45–0.56 m | 45° or more (legs fold in the lunge) | trailing | feet 0.0° |
| After landing | 0.100–0.101 m | — | leading foot 0.31 m ahead, the other 0.29 m back (the game's combat-ready stance) | stance released (`not posed`); all six leg bones hold the animator's own rotations at the end of each of 5 frames (and differed from them on each of 3 hovering frames) |

Mechanics with the stance on and off:
- **Stance state:** this flyer's own rig is posed, owns its leg rotations, and advances (58 frames) while on. While
  off it is frozen, with nothing owned. Ownership is read at the end of the frame.
- **Height and position:** entity and view positions identical, and the carrier's exact bits identical (the marked
  0.5 m value).
- **Reach:** the engine's own `IsReach` in both directions is true and equal at 0.5 m and at 1.5 m.
- **Movement:** a 1 m climb charged 0.492 s both ways, by the product and by the engine's own move cooldown.
- **Attack:** the window's only attack rule, a hit. This command's recorded result was `Interrupt`.

**`20261207T071309Z-s03-hover-unload`: 6/6** (on `cdbd497`; `064440Z` on `56f827b` passed the earlier five checks).

A controlled landing came first:
- **Setup:** with the flyer's animators disabled, a probe gave the stance known base rotations. It then held each leg
  bone at the stance's last write, as an animator that does not key the legs would.
- **Result:** on the frame the landing released the rig, all six rotations were back at the known base exactly.

Then the flyer took off again and the unload was tested. The flyer's animators were disabled. A controlled animator set known leg
rotations just before the stance every frame. At the end of a frame:
- all six written bones (thighs, lower legs, feet) differed from the known rotations and were owned by the stance;
- one lower leg was then changed by "another writer";
- the registered unload ran in that same frame.

Afterwards the other five were back at the known rotations exactly, the changed one kept its value, and no rig was
tracked.

Earlier runs on this PR record the problems found on the way:
- the stance refused for the cape colliders (`203111Z`, `203606Z`);
- the drawn weapon switching the stance off mid-attack (`204146Z`);
- the camera drifting off the flyer (`203606Z`–`204806Z`);
- checks the runner still required by their old names (`205246Z`);
- over-strict harness tests after the leg fold (`212243Z`, `213023Z`);
- a mid-frame ownership reading (`221428Z`);
- unload checks that read a base when no single reading is every bone's base (`215738Z`, `221349Z`, `222839Z`). With
  the animators disabled, some leg bones are still rewritten each frame by another writer and one is not;
- the feet still turning 25° in travel with the pelvis's sway, before the reference was held in the character's frame
  (`224607Z`);
- a dispel-attempt cap too low for four failed rolls, an "active move" tag that never set, and a pelvis-relative
  walk measure that counted the pelvis's sway (`20261207T001543Z`, `001647Z`, `002531Z`);
- a landing check that required the rearmost grounded foot within 5 cm of the hip, which the game's own combat-ready
  stance does not meet (`20261207T062732Z`, `063539Z`: 0.28 m back with the stance off, both feet on the floor). It
  now requires both feet at the floor and the six rotations back at the animator's own values.

## Review clips

From run `20261207T064307Z`, in `docs/evidence/s03/`. Each is cropped to half the screen around the flyer from the game's camera, kept on the flyer and zoomed
fully in at its fixed angle. Baron, grounded, stands beside the flyer for comparison.

| Clip | Shows |
|---|---|
| `01-grounded-idle.gif` | The ordinary standing stance |
| `02-hover-idle.gif` | The stance at the lowest airborne height (0.5 m) |
| `03-hover-pose-off.gif` | The same hover without the stance (straight, standing legs), for comparison |
| `04-hover-travel.gif` | 3 m away from the camera and back at 0.5 m: legs held, no running in place |
| `05-hover-attack.gif` | A side-on attack in native turn-based combat: the upper body animates; in the lunge the legs fold up to keep the feet clear |
| `06-landing-grounded.gif` | The hover, then the landing and the return to the grounded stance (the clip opens on at least two hover frames before the landing is issued) |

## Limits

- Bodies: see the Sprint 06 evidence above for the bodies and outfits flown. Other races and body proportions,
  polymorph shapes and the inventory doll are not covered.
- The camera's fixed pitch shows the floor gap less directly than a side view would. The measurements are the record of
  clearance.
- There is no body lean in travel and no idle bob. The charter allows both, but the torso and hips are left to the
  game's animation; the travel sweep is in the legs only.
- The legs' twist and the ankles take their reference from the animated pose on the first frame the stance can pose (as
  since Sprint 03). A takeoff in mid-stride therefore keeps that stride's ankle pitch, with the 20° droop added, for the
  flight; the thighs' and lower legs' directions are the stance's own and do not depend on it.
- One fold amount serves both legs. While the stance is withheld (no fold can keep the feet clear) the legs are the
  animation's own, which Flight does not judge: an animation that itself puts a foot through the ground at 0.5 m shows
  as the game plays it. Entering that state is a one-frame change of the legs, not a blend.
- With the legs hanging, the feet are below the unit's own height by design. Where an animation lowers the hips at a
  comfortable altitude the feet hang further below it; nothing mechanical reads them.
- The stance-on/stance-off comparison used to measure the legs against the most extreme stance-off frame. That frame
  comes from the game's own idle animation, which varies. Since Codex round 25 the check compares each frame's six leg
  rotations with the animator's own on that same frame instead: all six must be equal on every stance-off frame, with the
  six bones resolved live on each frame, and none may still hold the stance's last rotation from before it was switched off. Each stance-off frame also proves
  the animator wrote all six bones: the harness marks them in `Update`, before animation, and the mark must be gone just
  before the stance runs. That all six differ on the stance-on frames is recorded. The knee, foot and clearance extremes
  are still recorded. The two failures below are kept. On an earlier head (`6fec7f0`), run `20261207T031501Z` failed that
  comparison and only it (15/16). Over its 2 s stance-off clip, with the stance disabled, the idle animation moved the
  free feet smoothly from 8 cm forward to 12 cm back, so stance-on feet trailing 11 cm were not 10 cm further back. The
  mechanical part of the check passed in that run: entity, view, carrier bits and owned altitude were identical with the
  stance on and off. The rerun on the same head, unchanged, `20261207T031757Z`, passed 16/16.
  It happened again on `cdbd497`. Run `20261207T071132Z` failed only that comparison: the clip shows the idle's arm-raised
  fidget, with the free feet 12 cm behind the hips. All its mechanical checks and both blend checks passed. The
  unchanged rerun, `071429Z`, passed 16/16.
- A rig whose leg segments move against their bones, change length or lose their uniform scale (an animated spacer
  between thigh and lower leg, or lower leg and foot, or an animated scale) is not supported. The stance is released once the movement passes 1% of
  a segment and stays off for the rest of
  that flight, unless that leg's bones are replaced (a spacer removed between the same named bones keeps it off; a view or
  avatar rebuild that carries any of those bones over keeps it off too, judged by the bones' identity). A slowly moving spacer can therefore show the stance briefly, once per flight, before it is released. The
  fixture has no such spacer.
- A rig whose reference leg bones point more than 135° from their stance targets, at any fold, is not supported. There
  the aim's shortest arc would be ambiguous. Standing reference poses are far inside that bound. Each frame's own
  corrections are checked too, before any write: past 150°, the stance is released and the rig rebuilt at the retry.
  The references are taken from the animated pose when the rig is built, so a rig built from a deeply bent pose
  can be refused (runs `20261207T065633Z` and `070051Z`: references taken from the posed stance itself were refused). The legs
  then stay animated, and the rig is retried every 60 frames.
