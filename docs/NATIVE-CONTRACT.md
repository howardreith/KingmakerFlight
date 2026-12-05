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
- **Attribution of a same-value write (R3-F3, open by decision).** Ownership is recognised by the engine's two
  other writers being inactive (`UnitPartInPit` absent, no running `AbilityCustomFly` ability: `NativeWriterActive`)
  and by the carrier holding exactly Flight's value. A writer outside the engine (another mod, a console command)
  that writes *exactly* Flight's current value, with neither marker, is indistinguishable from Flight's own value and
  is treated as Flight's: a later landing restores the takeoff baseline over it. `FlyHeight` is a compiler-generated
  auto-property (`get_FlyHeight`/`set_FlyHeight` over a backing field), so attributing such a write needs a hook
  on `set_FlyHeight`; a trivial setter like this can be inlined by the Mono JIT into its callers, where a Harmony
  prefix would not see it. Such a hook is only acceptable with native proof that every engine call site is
  observed, which could not be produced in this sprint (no native lane). Until then this limit is the stated support
  boundary: Flight is compatible with the engine's own height writers, not with a foreign mod writing the carrier at
  exactly Flight's value.
