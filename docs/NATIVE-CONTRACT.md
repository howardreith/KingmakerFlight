# Native position contract (Sprint 1, PR A)

Game: Pathfinder: Kingmaker 2.1.7b, Unity 2018.4.10f1, `Assembly-CSharp.dll` SHA-256 `3b6450ff…5afb` (MVID
`07fa1e4d-…`, the same build the TRE aerial research recorded). Source statements below come from local inspection of
that installed assembly (not committed); native statements come from the S01-A harness runs listed in
`docs/evidence/` and the PR's review records.

## Axes, units and the four quantities

Unity's **Y axis is up** and world units are **metres** (`Feet.Meters` = feet × 0.3048). Product logic calls vertical
distance *altitude* and keeps four quantities separate:

| Quantity | Meaning | Where it lives |
|---|---|---|
| Reference surface | Ground under the unit found by the engine's own placement raycast (layer mask 2097409) | Computed by the engine on placement |
| Mechanical altitude | Metres above the reference surface that gameplay uses | `UnitEntityData.FlyHeight`, owned by the Flight controller |
| World position | Entity position = reference surface + altitude | `UnitEntityData.Position` (gameplay) and the view transform |
| Cosmetic offset | Presentation-only displacement (future bob/pose) | Not used in PR A; never written to the carrier |

## Who writes position

- **`UnitEntityData.FlyHeight`** (`float`, `[JsonProperty]`, so it is saved). Native readers:
  `UnitMovementAgentBase.Move` and `MoveChecked` (moving units), `UnitEntityView.ForcePlaceAboveGround` (standing
  placement, teleports, spawn), and the turn-based movement simulation. Native writers besides Flight:
  `AbilityCustomFly` (one-shot jump/flight delivery; resets to 0 when done) and `UnitInPitController` (pits).
- **Moving:** `UnitMoveController.Tick` advances the view's movement agent; `Move` raycasts the ground and adds
  `FlyHeight`; the entity position then copies the view transform.
- **Standing:** the view transform copies the entity position; when the agent and entity differ,
  `ForcePlaceAboveGround` re-places both at ground + `FlyHeight`.

So `FlyHeight` is the engine's own single carrier for "this unit is above its surface": setting it and re-placing the
view moves gameplay position and the rendered model together, and ordinary movement keeps it.

## Selected approach (PR A)

One authoritative `FlightController` per game session owns the carrier for participating units and is its only
writer while it owns them: takeoff writes the altitude and calls the engine's own placement; landing writes the
carrier value found at takeoff and re-places. It never takes off over a non-zero foreign value and yields (without
writing) if another writer changes the carrier, including in the gap after a failed placement. Every release path
restores exactly what Flight wrote: landing, loader disable, unload, area unloading, an exception in a Flight
operation (including a placement that fails after writing), a missing view (the carrier is restored on the surviving
entity and placement follows when a view returns) and a unit leaving the game. A release keeps its record until both
the carrier and the placement are restored, and the product's own per-frame host retries it; unloading the mod is
refused while one is pending. No Harmony patch is needed for elevation itself.

Native observation (run `20261128T051934Z`): raised to 3 m, carrier, entity and view agree to 0.0001 m, the rendered
model's lowest point rises from −0.13 m to 2.89 m above the surface, and the only position writer during takeoff,
sweep and landing is the engine placement called by Flight (`UnitFlightBody.Place`); the 6 s idle hold has no writer
call at all; grounded moves are written by the native agent (`UnitMovementAgent.TickMovement`). On this area's planar
navmesh, `ObstacleAnalyzer.GetNearestNode` keeps the query's height, so the nearest-node anchor of the raised unit is
at its raised Y rather than on the ground.

## Attack/range query path

`UnitEngagementExtension.IsReach` (melee reach, used by engagement/threat and attack-of-opportunity checks) →
`UnitEntityData.DistanceTo` → `GeometryUtils.MechanicsDistance(a, b)`: horizontal distance when |Δy| ≤ 1.5 m,
otherwise `max(horizontal, |Δy| / 2)`. Mechanical altitude therefore already reaches this query through the entity
position, with a native rule that counts vertical separation at half weight above a 1.5 m dead band. Measured natively (two medium
humanoids 1.3 m apart, 5-ft melee weapons, reach limit 1.61 m): in reach in both directions up to 3 m of altitude
(mechanics distance 1.51 m), out of reach from 4 m (2.01 m) through 8 m; see `docs/evidence/S01-A-NATIVE.md`. Whether to keep the native half-weight rule or substitute an
explicit occupied-space/reach model is a later rules decision (Sprint 2 / M1); the credible route is a single
spatial query used by reach, approach and targeting, scoped to participating units, rather than a global distance
rewrite. PR A does not claim that every attack, range, area or line-of-sight query consumes altitude correctly.

## Combat (Sprint 2): mode, reach and targeting

- **Combat mode.** Turn-based combat (`SettingsRoot.Instance.EnableTurnBasedMode`;
  `CombatController.IsInTurnBasedCombat()`) and, since Sprint 16, real-time combat with pause. Flyers stay airborne when
  combat starts in either mode, and a switch between them (`ITurnBasedModeEnabledHandler`) lands nobody. Real time has
  no turn budget: an order pays its turn-based price in elapsed game time (its route paced through the movement agent's
  `MaxSpeedOverride`, released with the leg; the game ignores `UnitCommand.SpeedLimit` in combat). Under the pilot a
  real-time round is six game seconds per creature (Core `RoundClock`), and a failed maneuver is locked out until the
  creature completes a round in either mode (Core `ManeuverLockout`). The party AI (`AiBrainController`) selects an
  action for a flyer only when all its commands are finished or AI-interruptible, as for any unit.
- **Reach.** An attack command may start only when `GeometryUtils.SqrMechanicsDistance(target, attacker) <=
  ApproachRadius²` (`UnitCommand.IsUnitEnoughClose`, plus a 2D line-of-sight test from the attacker's eye). For a
  `UnitAttack` the radius is both corpulences plus the weapon range: about 1.61 m for medium units with 5-ft weapons.
  The attack rules (`RuleAttackWithWeapon`, `RuleAttackRoll`) never re-check distance. Flight keeps that rule.
- **Refusal.** When a height difference alone keeps the target out of reach from every horizontal position (`|dy| >
  1.5 m` and `|dy| / 2 > radius`), the engine would still walk the attacker underneath. In turn-based combat that
  approach then ends as a "success" with no attack, and in real time a player's command waits indefinitely. Flight's
  `ReachGuard` (a Harmony prefix on `UnitCommand.TickApproaching`) refuses such an attack before it moves, if Flight
  holds the attacker or the target airborne. The command is interrupted, and in combat the target is added to the
  attacker's `CombatAiData.UnreachableUnits` (the engine's own record of a failed approach, cleared each round), so the
  AI picks another target. Attacks the engine would allow are never refused; attacks between grounded units are never
  examined. For a player's own order the reason is shown on Flight's display ("attack refused, target is beyond vertical
  reach ..."); AI refusals go only to the log. Takeoff is refused unless the guard is installed, and unload removes it
  (confirmed, retryable).
  **Terrain scope.** The refusal uses the current height difference. On the qualified level ground that is what walking
  keeps: the attacker's own height cannot change, so no approach can bring the target into reach. On slopes, stairs or
  stacked floors walking can change the attacker's height, so a refused attack might have become possible from higher
  ground. That case is not qualified, and the refusal is claimed only on level terrain.
- **AI scoring.** The AI rates an attack option in `AiAction.ScorePath`: it paths to the target, then multiplies the
  option's score by 1e-5 when the straight-line (3D) distance from the path's end to the target exceeds the action's
  range plus 0.5 m. That is the one place the AI does not use the mechanics distance. Against a flyer at 3 m, a melee
  attack the rules allow (3 m counts as 1.5 m) scored as worthless, and a grounded enemy's AI never chose the flyer: in
  runs `20261206T005857Z` and `20261206T012606Z` it walked to a grounded ally 10 m and 17 m away instead. The reach guard
  also installs a transpiler that measures that one distance with `GeometryUtils.MechanicsDistance`, only when Flight
  holds the AI unit or its target airborne. The guard counts as installed only when that one site is found. Beyond reach,
  when the height alone keeps the target out of the action's range (the attack the guard would refuse), the option is
  scored 0, as the engine scores an option it has no path for. The 1e-5 factor alone left the impossible attack able to
  outscore every real option: in runs `20261206T033905Z` and `20261206T034840Z` a warrior under a flyer at 5 m chose it,
  was refused, and ended its turn without acting, three rounds in a row, with a grounded ally in reach. The refusal
  above remains the backstop.
  - Scope: `AiBrainController.SelectAction` (the only caller) runs `ScorePath` for every unit-targeted AI action in
    turn-based combat, spells and touches included. Both changes apply only to an option the pinned engine carries out
    as a `UnitAttack`: a `BlueprintAiAttack` (whose `CreateCommand` casts an available auto-use ability instead) with no
    magus spell queued before the attack (`UnitAttack.CreateAttackCommand`). Every other action keeps the engine's
    distance and score (`FlightApi.AiOtherActionsUnchanged` counts them).
- **Ranged.** Range uses the same distance. Line of sight is 2D (`LineOfSightGeometry.HasObstacle`): only the
  attacker's eye height is compared with blocker heights, and the target's height is ignored. A ranged attack on a
  flyer therefore works wherever one on a grounded unit at the same map position would. The engine caches line of
  sight by horizontal distance (`UnitSightCache`). A change of altitude alone does not refresh it, which matters only
  near blockers; the qualified open area has none in play.
- **Not changed.** Engagement and attacks of opportunity use the same distance (`IsReach`), so rising out of an
  enemy's reach may provoke as leaving a threatened area does. That is native behaviour and is not altered.

## Combat (Sprint 2): movement cost and ground hazards

- **One combat signal.** The keys and the public `TryTakeOff` / `TrySetAltitude` use the same classification
  (`FlightInput.CurrentCombatMode`).
  - Out of combat (`Player.IsInCombat` false): changes are free.
  - Native turn-based combat (`CombatController.IsInTurnBasedCombat()`): each change needs the unit's own live turn,
    in status preparing or acting, and remaining movement that covers it. A missing budget is a refusal, never free
    altitude.
  - Real-time combat (Sprint 16): no turn budget is charged; the change takes its price's time (a climb at half
    speed, a descent at full speed, a combined order's route paced to its price).
- **Cost (experimental rule).** The engine budgets turn-based movement in seconds. A move action is 3 s and a
  standard action spent moving another 3 s (`TurnController.GetRemainingTime()`). A change of `m` metres spends
  `m / CurrentSpeedMps` seconds, added to `CombatState.Cooldown.MoveAction` as `TurnController.TickMovement` does,
  and the displayed distance is refreshed (`ActionsState.UpdateMoveDistance`).
- **What is charged.** A command landing in turn-based combat carries a `DescentCharge` bound to the ordering unit
  and its turn (the live `TurnController`; `CombatController.StartTurn` constructs one per turn). The controller
  settles it exactly once, when its own restore write puts the ground value in the carrier: in the command, or on a
  later frame after a write that threw (stored then threw, or threw before storing). It is spent only while that same
  turn of that same unit is current; completed after the turn ended, it charges no turn (`Forfeited`, reported as a
  `charge-forfeited` event). The write counts only if no other writer called the setter during it and the carrier
  then reads back the ground value; a store the gate withheld (a nested copy-back) is a takeover, not a descent. A
  prevented descent (another writer, the entity gone) cancels it. Until the outcome is
  known the command reports `Pending`, not done. Emergency release (disable, unload, a lost source, the API's `Land`) is
  free.
- **Ground hazards.** Area-effect membership (`AreaEffectEntityData.ShouldUnitBeInside`) uses a cylinder 100 m tall,
  so a raised unit is "inside" every floor effect below it. `GroundHazardGuard` (a postfix) answers "outside" for a
  unit Flight holds airborne, but only for the area blueprints named in `GroundHazards` (pinned by GUID from the
  installed game). The unit then never enters, or leaves on the next membership update, so the area's enter, round
  and buff components skip it. Other area effects and grounded units are unchanged. The Sprint 02 claim is
  membership; immunity from the hazard's gameplay effect is claimed only where a run recorded the effect evaluated
  for the grounded control and not for the flyer.

## Rejected or deferred alternatives

- **View-only offset** (moving the model without the entity): rejected; gameplay position would disagree with the
  model, which the charter forbids.
- **`AbilityCustomFly` as the flight state:** rejected; it is a one-shot delivery that resets the carrier.
- **Navigation anchor plus separate altitude:** not needed for PR A. Movement re-adds the carrier above the ground the
  agent's own raycast finds, so ordinary navigation keeps working while airborne. `ObstacleAnalyzer.GetNearestNode`
  only selects a navigation node: on this fixture's planar navmesh its `clampedPosition` kept the query's height (3.275
  at 3 m altitude over a 0.275 surface), so it is not a ground-height position; the reference surface comes from the
  placement raycast (`entity Y − carrier`). Stacked floors and large heights near other walkable surfaces may select a
  different node; PR B constrains airspace.

## Known limits after PR A

- The carrier is saved with the unit. Flight releases it on area unload, and Sprint 1 never saves; airborne
  persistence is later scope (M3).
- No airspace/ceiling restriction yet: overhead clearance is measured and recorded, not enforced (PR B).
- No player controls, altitude feedback, movement-cost accounting, combat-mode coverage or pose (PRs B–D).
- **Attribution of every carrier write (R3-F3).** Ownership is recognised by the engine's two other writers being
  inactive (`UnitPartInPit` absent, no running `AbilityCustomFly` ability: `NativeWriterActive`), by the carrier
  holding exactly the bit pattern Flight wrote, and by no write from another writer having been observed. Two
  mechanisms, both required:
  - *Marked value.* Flight writes a marked carrier value (`FlightController.CarrierValue`): the requested altitude
    with the lowest bit of its IEEE-754 representation flipped, one unit in the last place away (about 2.4e-7 m at
    3 m, far below placement and rendering resolution); the owned altitude it reports is the requested value. Any
    write that changes the bits is seen by value alone on the next tick or request.
  - *Setter hook.* `CarrierWriteHook` puts a Harmony prefix on `UnitEntityData.set_FlyHeight` (a compiler-generated
    auto-property setter, 8 bytes of IL, called in `Assembly-CSharp` only by `UnitInPitController.TickOnUnit`,
    `UnitInPitController.TickTransition` and `AbilityCustomFly`'s delivery). The Mono JIT would inline so small a
    setter into its callers, where a detour of the setter is never reached, so at mod load, before gameplay compiles
    any caller, Flight sets the method's `NoInlining` implementation flag: it first confirms the runtime's method
    layout (the attribute and implementation flags read where reflection reports them), writes the flag, and confirms
    it through reflection. The prefix reports every call to `FlightController.ObserveCarrierWrite`. Exactly one
    report is Flight's own: the first call during Flight's own write, on that unit, with exactly the bits it is
    writing. Every other call is another writer's, whatever its value: a call outside Flight's writes, a second call
    with the same bits made from inside Flight's setter call (a nested copy-back), and a call on another unit during
    Flight's write. So a copy-back of the carrier's own bits and an independent write of exactly the marked bits are
    both attributed. From the observation on, the unit is no longer reported as owned (`IsAirborne`,
    `OwnedAltitude`), although the record remains until the next tick. A takeoff or altitude change whose own write
    saw such a call places nothing and reports a refusal, not success. Flight then yields on its next tick, landing,
    altitude change or release: it writes and places nothing, and the foreign value stays (also while a landing's
    placement is pending). Takeoff and every control command except landing are refused while the hook is not ready
    (prefix and store gate installed, inlining verifiably disabled), so flight never runs on attribution by value alone.
  - *Store gate (before-store ordering).* Another writer can call the setter from inside Flight's own setter call
    before the outer call stores: a callback running ahead of the store (another prefix, in any order relative to
    Flight's) reads the still-current carrier and writes it back. That nested value is stored first, so the outer
    store of Flight's value would overwrite it. A Harmony transpiler therefore places a gate in the setter's body,
    immediately before its single store of the backing field: `FlightController.AllowCarrierStore`. The body runs
    after every prefix, so the gate sees every such nested call. It withholds only Flight's own store, while Flight's
    write is in progress, when the most recent other-writer call on that unit during the write carried different bits.
    The foreign bits stay in the carrier, nothing is written back, and the write reports the takeover as above (no
    placement, no success, no later restoration). Every other store proceeds: another writer's, and Flight's own when
    no other writer called or the other writer stored exactly Flight's bits. A callback running after the store (a
    postfix) writes after Flight, and its value stays without a gate. The hook is ready only when the gate was placed
    ahead of exactly one store and Harmony lists both patches.
  - *Hook removal.* Removal is part of unload success (`CarrierHookLifecycle`, `UnloadSequence`). The loader's unload
    is refused while any release is pending, since the hook stays to attribute writes until releases finish. After
    that it is refused until Flight's own patches (prefix and store-gate transpiler, this owner) are confirmed absent
    from the setter's Harmony patch record. A removal that threw, or whose presence cannot be read, leaves the hook "removal not
    confirmed": new flight stays unavailable, the refusal can be retried, and a later attempt succeeds only once the
    patches are confirmed absent. A hook that was never installed is reported as absent, distinct from an uncertain
    removal.

  Native evidence on DATA: before the marker (run `20261205T060255Z`), a direct assignment of exactly 3 m over
  Flight's 3 m was overridden by the landing; with the marker and hook (round 6, `docs/evidence/S01-A-NATIVE.md`)
  the plain 3 m (`0x40400000`), a copy-back of the carrier (`0x40400001`) and an independent write of the marked
  bits (`0x40400001`) were each observed by the hook, ownership dropped to zero before the landing request, the
  landing returned false, the foreign bits survived and Flight placed nothing; the ordinary landing from 3 m is the
  control. **Remaining limits:** a write that bypasses the property setter (reflection or IL storing directly into
  the private compiler-generated backing field) is seen only if it changes the bits; a caller compiled before Flight
  loaded (none in the game's own code: its three callers run only in gameplay) would keep an inlined copy of the
  setter; a runtime other than Mono, or an unrecognised method layout or setter body, leaves the hook not ready and
  flight refused. **Demonstrated compatibility (Sprint 01):** in game, direct foreign writes (a plain 3 m, a copy-back
  of the carrier and an independent write of the marked bits) and the tested single nested copy-back made before
  Flight's climb store and before its landing store. The after-store nested case and the second-unit case are covered
  by offline tests only. Flight does not promise that arbitrary or recursively nested third-party writers preserve
  the last completed foreign store: with several foreign writes inside one Flight write, the most recent callback
  observed need not be the last store to complete. Flight still withholds its own store and reports the takeover,
  but which foreign value remains is not specified.
  Before Sprint 12, saves retained this marked value. The [exploration experiment](SAVE-LIFECYCLE.md)
  now projects the verified ground state into the archive and keeps flight data in an optional entry.
  See the [measured limits](evidence/s12/QUALIFICATION.md) before testing.

## Sprint 17 contracts

- **Flight-source identity, kept for up to 30 frames.** An airborne flyer's source is checked every frame: the buff or
  feature instance is still present, active and unsuppressed. The blueprint identity check (its components and the
  Airborne feature's components compared with the published signatures) is cached per source while the same blueprint,
  component array, components and Airborne feature array are in place, and rebuilt in full every 30 frames
  (`FlightSourceRegistry.IdentityRecheckFrames`). A source removed or suppressed is therefore seen on the next frame; a
  component's fields changed in place, without a new object, is seen within 30 frames.
- **The lab's input sample (`FlightApi.SetRawInput`).** Public for the lab harness only; the product never calls it.
  While a sample is set, Flight's own input path reads that sample instead of the player's devices (the game's own pointer
  and click still follow the real mouse). `ClearRawInput` gives the devices back. Flight also clears it when it is
  disabled and when an area begins to unload (`FlightAim.Reset`), so a sample never outlives a disable or a transition.
- **Ground-click patches.** Flight's prefix and postfix on the game's ground click never let an error reach the game's
  click: on any error the game's own click runs unchanged, and the error is counted for the lab
  (`GroundClickErrors`).
- **Height changes and the party AI.** A command the party AI decides for a character does not end that character's
  height change under way; the player's commands, the game's Stop and a script's command do. A takeoff that ends below
  the minimum hover lands the character and says so.
- **A course's climb back after a low passage (Q2 as answered).** The climb back is planned to the requested height under
  the sampled ceilings first, the route check judging it; refused, 5 cm under the sampled ceilings; where neither fits, the
  course keeps the passage height to its end, and the landing stays the last resort. Beside a step (any sample reading a
  support lift over 5 mm, or a change of floor level over 5 mm) the ceilings are sampled every 2.5 cm (`HeadroomSampling`). A course may
  therefore end lower than the requested height; the player-facing rule is one order, no landing, as high as the route
  check accepts, and one climb-key press back to the limit.
- **A recheck is never a second opinion (continuation 2, R44).** A recheck of a running order answers a changed world
  or a changed order. It is never a second opinion on the route the quote accepted. The quote's route sweep and the
  running leg's recheck take the same stations by the same rule: every 0.2 m along the route, and every 2.5 cm between
  two stations beside a step. The quote, and a planned course's own sweeps, judge the body 5 mm higher than a recheck
  does (`HeadroomSampling.QuoteStrictness`). That covers what still differs between two sets of stations: the recheck
  starts its stations wherever the flyer is. Where the unverified band is met, the record names the first place, its
  height and the cap there (`FloorProbe.LastRefusal`). Refused rechecks are counted for the lab (`RecheckRefusals`).
  Every support check (the caps, the route sweep and the check of each native step) casts its contact ray from the same
  height over the floor point: the minimum hover plus 2 m (R32). The body's own clearance is the capsule sweep's.
- **Support sampling and placement prediction are separate (second freeze review, R2-F1).** Support sampling reads the
  floor and its lift, from one low origin for every check (above). Placement prediction asks where the game's own
  movement will put the character. Its placement ray starts 2 m above the raised body, so a surface above the swept
  capsule but below that origin (a thin beam, an upper floor's edge) would become the new floor. The route sweep refuses
  a station where that ray meets anything before the floor (from the higher of the previous station and the body, plus
  2 m), and so does the check of each shifted write. The caps include the same limit: the lowest placement-mask surface
  over the point, less 2 m, binds like a solid surface. `d2633d7` had dropped the prediction with the contact origins;
  it is restored.
