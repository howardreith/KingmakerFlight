# Two bounded gameplay investigations

No game process started for these investigations. The observations below
come from installed metadata and source inspection. All geometry and impact
examples in [FlightResearchTests](../../../tests/KingmakerFlight.Tests/FlightResearchTests.cs)
are synthetic. There is no damage or area-targeting change in the product.

## When to count a fall

The [Fly skill](https://aonprd.com/Skills.aspx?ItemName=Fly) distinguishes
wing damage, maneuver failure and a collision. The [spell](https://aonprd.com/SpellDisplay.aspx?ItemName=Fly)
gives a slow descent on ending or dispelling, with a separate antimagic
exception. Use a positive cause and the first measured safe surface.

| Event or signal | Authority and protection | Movement and endpoint | Impact candidate |
|---|---|---|---|
| Ordinary Land accepted | Player order, continuous floor check | Earn the source's descent price to touchdown. A refused Land leaves a legal order intact. | Never |
| Stop above the minimum | Command interruption | Pay for completed progress and hover. Below minimum during landing finish safe contact. | Never |
| Timer reached or matching successful dispel | Removal of the bound effect, classified by FlyDescent. A different running rule cannot prove expiry. | Settle earned travel once and float at 3.048 m/s without a further fee. | Only a verified drop remaining after protection |
| Damage while winged | A separate DC 10 check may lose 3.048 m. Damage alone supplies no fall authority. | Involuntary loss has no new movement fee. Measure support. | No automatic impact |
| Winged maneuver failed by five or more while already flying, confirmed physical wing loss, qualifying collision | Require the exact maneuver, result, physical source and absence of protection. The current pilot's failed-check landing is insufficient evidence. | Stop owned movement, retain earned cost and measure to first contact. | Investigate only |
| Failed departure, voluntary Wings toggle, death, suppressed or unreadable source | No confirmed involuntary physical loss | Use ordinary refusal or safe release. Never infer distance from the render pose. | Never |
| Antimagic | Distinct negation required. No identified suppression event here. | Do not guess from a disappearance. | Unresolved |
| Recovery, another writer, disable, unload, save/load, travel, cutscene, real-time fallback, failed placement or unknown support | Administrative or uncertain | Preserve ownership and recovery rules. No new flight charge or fall ticket. | Never |

At 60 feet per round even a one-round grace covers 18.288 m. A 9 m
level-surface descent takes 2.953 s. The tabletop window is 1d6 rounds.
The current bound makes the first round sufficient on level ground. Do not
roll or invent an impact for that case.

The [fall rules](https://aonprd.com/Rules.aspx?ID=328) give one die per
complete ten feet, capped at 20, and prone on **lethal damage**. Synthetic
dice at 3.000, 3.047999, 3.048, 6.095999, 6.096, 9.000, 9.143999 and
9.144 m were respectively 0, 0, 1, 1, 2, 2, 2 and 3. A drop from 9 m to a
raised floor at 5 m counts one die. The model consumes an event even on an
already handled or protected landing. Interruption and reload invalidate
pending authority. This checks cancellation in memory only.

**Recommendation** Keep impact damage out. The base library has an Antimagic
encyclopedia page. The bounded name checks did not identify a corresponding
ability or FeatherFall spell. Names cannot rule out differently implemented
mitigation. Observe one verified loss at each threshold on an isolated fixture,
log any existing damage rule, prone and combat log before acting, then repeat
with [Feather Fall](https://aonprd.com/SpellDisplay.aspx?ItemName=Feather%20Fall),
native mitigation, forced replacement and a cold restart after contact. Do
not add a second impact. If eventually enabled, use a single native damage
event with a cause and distance in the combat log. Real losses, protection,
damage, prone and replay across game processes remain unmeasured.

## Glitterdust

The [spell](https://aonprd.com/SpellDisplay.aspx?ItemName=Glitterdust)
distinguishes dust from blindness. A [spread](https://www.legacy.aonprd.com/coreRulebook/magic.html)
can travel around a corner within its distance limit.

Using the same two pinned metadata files as the [inventory](INVENTORY.md),
the installed base Wizard 2 spell `ce7dad2b25acf85429b6c9550787b2d9`
has an AbilityTargetsAround component for any unit, 10 feet. Its run action
applies `GlitterdustBuff` (`03457e519288aad4085eae91918a76bf`). That effect
has a saving throw branch applying `GlitterdustBlindnessBuff`
(`52e4be2ba79c8c94d907bdbaf23ec15f`) and a conditional later save path to
remove blindness. Verify the actual loaded graph separately on each stack.

In this build the selected ability handler can take a point from a unit view's
position. Native prediction through AbilityData.WouldCurrentlyTarget uses
IsUnitInRange for the radius. Actual AbilityTargetsAround selects around a
point or a unit's eye via GameHelper.GetTargetsAround. Both paths can reach
the same range test. The threshold includes the unit view's corpulence.
MechanicsDistance ignores vertical differences up to 1.5 m. Above that it
takes the larger of horizontal distance and half the absolute vertical
difference. The selector also checks direct sight. These are likely sources
of divergence from a sphere or corner-following spread. No runtime origin
flattening or elevated pointer hit has been established.

| Point example in metres | Sphere of radius 3.048 | Predicted game range at zero body radius and clear sight |
|---|---|---|
| Across 2, up 2 | Inside | Inside |
| Across 2, up 2.5 | Outside | Inside |
| Directly up 3.5 | Outside | Inside |
| Across 3.25, level | Outside | Outside, but 0.30 m of body radius would admit it |
| Origin at 3.5, same column on ground | Outside | Inside |

For a selected flyer use the ordinary ability handler and let movement yield.
At each display plane draw a circle of radius
`sqrt(3.048² - (planeY - originY)²)` when the square root is real.
An origin at 2 m has a 2.300 m floor circle and a 3.048 m circle at target
height. At 3.5 m there is no floor circle. This is an aiming sketch only.

Run `s15-dust-open` on each stack. The lab prepares the native spell, injects
a floor control, two offset heights, an overhead point and a unit-view target.
Its passive selector probe compares requested, chosen, cast and actual anchor
coordinates. Retain the two bodies' positions, sizes, predictions, line of
sight, application, saves, buffs and blindness separately. Verify measured
offsets before using the table. The requested point may be remapped. No
physical pointer or rendered-preview result is implied.

Repeat with measured walls, a sealed upper floor, overlapping columns and
open corner paths of 1.4 + 1.5 m and 1.6 + 1.5 m. Only the first detour fits.
The open trial does not create these fixtures. Keep a sphere as the open
reference, a traversable path for spread, explicit surface membership for
Grease and the native shape for rays and cones. GroundHazardGuard filters
persistent area membership for known hazards. It says nothing about the
instant selector. Change no global distance or target API. Consider a
spell-local prediction and application adjustment only after paired casts.
