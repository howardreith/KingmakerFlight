# Maneuverability (Sprint 07)

This maps each Pathfinder First Edition Fly rule to what this build does with it, its scope and its evidence. Rules
source: the PF1 Fly skill (Archives of Nethys, *Core Rulebook* skills; d20pfsrd, Fly). The charter's §4 adapts the
rules to a real-time computer game; the choices marked **pilot** below are Sprint 07's provisional CRPG adaptations for
the owner's evaluation, not settled rules.

The maneuverability pilot is **off by default**. With it off, flight behaves as in 0.1.2: no Fly checks, no turn fees,
ascent and descent at one metre of movement per metre of height.

## The untrained Fly check

| Pathfinder | This build | Evidence |
|---|---|---|
| Fly = ranks + Dex + armor check penalty + size + maneuverability + bonuses | **Untrained Fly** (charter §4, until a real Fly skill exists): d20 + Dexterity modifier + signed armor check penalty + size modifier + the profile's maneuverability modifier + verified source bonuses, each counted once. No ranks, no Mobility, no Athletics, no AC bonuses | `FlyModifier.Compose`; `ManeuverabilityTests`; native `s07-rules-open` |
| Dexterity modifier | The attribute's own bonus (`ModifiableValueAttributeStat.Bonus`) | `s07-rules-open`: flyer Dex 15 → +2, ally Dex 12 → +1 |
| Armor check penalty (armor, shield, load) | Read from the game as it applies it: only the penalty modifiers the body armour and the shield's armour component added themselves (their own modifier lists) and the encumbrance part's load modifier, each on `SkillMobility`, combined by the game's own stacking rules (`ApplyModifiersFiltered`). An enchantment's bonus on the armour is not among them | `s07-rules-open`: scale mail −4 and light shield −1 (−5 as worn); standard chain mail alone −5 (its own penalty); with a standard heavy shield −7 (−5 −2). The game's load penalty is −3 (medium) or −6 (heavy) as its own modifier; no loaded character was measured (0 in every run) |
| Size: Fine +8 … Medium +0 … Colossal −8 | `FlyRules.SizeModifier`, from `UnitState.Size` | Unit test for all nine; native: Medium only |
| Maneuverability: Clumsy −8, Poor −4, Average +0, Good +4, Perfect +8 | `FlyRules.Modifier` | Unit test |
| A tie succeeds | Total ≥ DC succeeds | Unit test |
| Unavailable input | If any reading cannot be made the modifier is **unavailable**: an order that needs a check is refused with that reason. Nothing is filled in | Unit test (`AMissingReadingMakesTheModifierUnavailableNotZero`) |

## Source profiles

Every recognized source has a profile (`ManeuverProfiles`, charter §4). None of the Wings states a fly speed,
maneuverability, hover ability or Fly bonus, so these values are adaptations:

| Field | The 13 toggled Wings | The mutagen's Wings |
|---|---|---|
| Status | Red Draconic: **qualified** (played natively); the other twelve: **profiled** by identity (same verified component graph and toggle settings), not played themselves | **Unqualified**: no toggle applies it; what grants and ends it was not traced. The pilot does not apply to a flight on it (0.1.2 rules) |
| Propulsion | Winged | Winged |
| Fly speed | The character's effective movement rate (**adaptation**: the Wings state none) | — |
| Load restrictions | None stated by the source; load still enters the check through the armor check penalty | — |
| Maneuverability | Average (+0) (**adaptation**: the charter's default when the source states none) | — |
| Automatic hover | No | — |
| Minimum forward movement | More than half of one normal move to stay aloft without a check | — |
| Turning | Pilot table below | — |
| Ascent / descent | Ascent at half speed (2 m of movement per metre risen), descent at normal speed (1 per metre) | — |
| Source bonus | None | — |
| Duration | While the Wings toggle is on (a class feature with no duration of its own; Red played in S03) | Not traced |
| Loss | The flight's free source-lost landing (Sprint 03) | Not traced; Flight releases a flight whose source ends |
| Winged damage | With the pilot on (Sprint 16): one DC 10 check per damaging event; a failure drops 10 ft, or touches down safely below the minimum hover (see [Sprint 16 adaptations](#sprint-16-adaptations)) | — |
| Unsupported | Collision (DC 25), wind, falling damage | — |

**Several active sources.** With the pilot on, a takeoff chooses the first active recognized source in the canonical
order (`FlightSources.Supported`, `SourceChoice`), never the order buffs are stored in. With the pilot off, the first in
storage order, exactly as in 0.1.2. The flight stays bound to that exact
buff instance. If it ends, the flight ends with it (the free landing) even while another recognized source is still
active; the profile does not transfer and profiles never stack. A new takeoff chooses again. Native: `s07-rules-open`
gives the flyer the mutagen's Wings first and Red Wings second; with the pilot off the mutagen's are chosen (0.1.2), with
it on Red (Qualified); the takeoff binds Red; ending Red lands the flyer although the mutagen's Wings remain, and the
grounded profile is then the mutagen's (Unqualified), which gives no Fly modifier. The Wings toggles
share an activatable group, so two toggled Wings cannot be on together; the mutagen's buff can coexist with one.

## Turns and movement, as the engine has them

- **A new acting turn** is `CombatController.StartTurn(unit)`, which builds a new `TurnController` for every turn and
  assigns it as the current turn. **A turn ends** in `TurnController.End()` (manual end, automatic end when the unit has
  nothing left, and forced ends all arrive there). Native (`s07-rules-open`, both stacks): every turn of five or four was
  a new turn object, each ended through `End`, and every current-turn assignment came from `StartTurn`; no turn object
  was replaced otherwise in those rounds. The game's click prediction builds no turn object.
- **One normal move** is the current effective speed (`CurrentSpeedMps`, which reflects conditions such as
  entanglement) over one move action, which the engine counts as 3 s (`TurnController.TickMovement`). Native: 2.032 m/s
  × 3 s = 6.096 m = Speed 20 ft (in scale mail), the game's own move-action range at the start of the turn; a fresh turn
  holds 6 s of movement, 12.19 m (a move action and the standard action used as a move). The threshold is sampled once,
  when the turn is first seen (PR B).
- **A turn taken away without `End`** (the current turn cleared or replaced outside `StartTurn`, as delaying initiative
  does) is recorded as closed without end and announced to consumers as the turn's close.

## Switching the pilot

The pilot is an option in the mod manager's window for Flight: **Maneuverability pilot (experimental)**. It is off by
default and saved with the other options. It can be changed only out of combat, with nobody airborne and no flight order
under way; otherwise the toggle does not move and the reason is shown under it. A saved "on" is applied when the game
loads (out of combat). The option is written to the settings file when it is changed. The pilot is not switched on when
the turn hooks or flight aiming are unavailable (their end-of-turn checks and priced orders depend on them): the reason
is shown, and ordinary flight is unchanged. Native: `s07-pilot-open` (fresh
profile loads off; on and off out of combat, each written to the settings file; refused airborne and in combat). A saved
"on" read at a fresh game start is not exercised natively (the playtest's step 1.1 reopens the window, step 1.4
restarts).

The pilot's checks, costs and travel rules apply only in the game's turn-based combat, on the flyer's own turn, to a
flight on a qualified or profiled source. A flight on the mutagen's Wings (unqualified) follows 0.1.2 entirely: no check,
and a climb at one metre per metre. With the pilot on, the canonical choice among several active sources applies to every
takeoff, in combat or not. With the pilot off, flight follows 0.1.2.

## The pilot rules (Sprint 07, off by default)

### Travel accounting

The pilot counts each flyer's **actual voluntary horizontal airborne distance in its own turn** (`FlightTravel`).
Frames count when the engine's own movement time for the turn (`TurnController.TimeMoved`) grew while Flight held the
flyer airborne at the start of the interval. In such a frame the flyer's actual horizontal displacement is added, but
never more than that time at the flyer's speed plus 10 cm. A teleport, a knockback, the game's click prediction, the
camera, a climb and a turn charge never count, except that displacement from a knockback in the same frame as the
flyer's own movement can be added up to that cap (and can set the next heading; **pilot** limit). A five-foot step does
count: it is the flyer's own movement. The record belongs to the turn and is made when the game starts the turn
(`CombatController.StartTurn`), with one normal move sampled then; a turn object that replaces the current one outside
`StartTurn` continues the same record (travel, bend, failed maneuvers). An unreadable normal move is unknown, never zero:
any flight short of none then needs slow flight (DC 10). A landing or a
new takeoff clears the incoming heading and any bend to continue; the distance flown stays. Native: `s07-travel-open`,
four straight routes, the record within 5 cm of the harness's own displacement measurement for each.

**The game's own move order** for the acting airborne flyer under the pilot is refused before it starts
(`UnitCommands.Run`), because its route would be neither priced nor checked; a per-frame stop remains as a backstop. It is
refused only for the player's own orders: a flyer that is not under direct control (frightened, panicked, confused)
moves as the game makes it, its compulsory flight from fear included (`s07-review-open`), and its flight is not counted as its own travel and does not set its heading. The game's click prediction (a
temporary command list) and every move Flight issued (also one queued and run later) are never touched; the acting
flyer's own command list is taken as its turn starts. On this branch a pilot level click goes through the priced path with either mouse setting. Ctrl adjusts height. The destination option also supports gamepad aiming. A refused order moves and spends nothing. Earlier native checks follow.
`s07-review-open` (three game move orders on a fresh stationary turn: no movement, no charge, no travel, no heading, still
a hover check), `s07-pad-open` (the controller's message, nothing moved). A **five-foot step** (the turn's own step mode)
goes through: it is the game's legal step, counts as flight (`s07-review-open`: the turn's end then needs slow flight),
and, as the game allows no other movement after it, every flight order after it is refused before the click, and no
takeoff, climb or descent is made (keys, panel and its quote, vertical aim, and the public `TryTakeOff` and
`TrySetAltitude`); a landing is still possible (**pilot** decision, recorded
here). While the step mode is on, flight orders are refused too.
An attack's approach move is the game's own; it counts as travel for the end-of-turn rule but its bends are not priced
(**pilot** limit).

### Bends, climbs and their cost

Bends are measured on the accepted route's horizontal course (`PilotRules.Plan`):

- Zero-length pieces are dropped, and route points within 15 cm of the line through their neighbours are smoothing, not
  corners (navigation noise).
- With an earlier order this turn, the first piece is measured against the heading the flyer arrived with. The heading
  is the direction of the flyer's own last movement over at least 25 cm, or, when a Flight order arrives, the last piece
  of the same simplified course its bends were measured on (a few centimetres of path correction at the end never become
  a heading). A first order's heading is free.
- A change of heading under 2° is no turn at all: it neither joins nor restarts a bend, so straight continuations carry
  the distance since the last real turn on (splitting straight travel cannot refresh an old bend).
- Turns reached within 5 ft of each other are one bend (a rounded corner, an arc). The spacing is measured along the
  actual approved pieces (every route point), as the flyer flies them and as the travel record counts them; the headings
  come from the simplified course. A bend is measured as the **largest heading change between any two of its headings**,
  its starting heading included: the farthest left less the farthest right its heading went. An individual corner and
  the turning from the start both count (owner review of candidate 3): +25° then −50° within 5 ft is a 50° sharp turn
  (DC 15 at the second corner, one 5 ft fee), not a 25° bend; so is a return split over smaller corners (−25°, +25°,
  +25°). The bend keeps the **highest class it reaches** along its course: a later return never erases a sharp turn or a
  reversal (a +50°/−50° jog is a sharp turn: 5 ft and DC 15 at its first corner, shown and checked before the order is
  committed, refused after a failed sharp turn, and named "50°"). The same measure decides the quote, the corner where a
  check falls due, the history after each reached turn, the bend carried into the next order and the label. Only a
  shallow jog (a swing of no more than 45°, back to within 5° of its course: a 45° jog) is exempt. A swing of exactly 45°
  is a bend. Every angle threshold allows 0.0005° of measuring error, the same in the quote, the carried bend and its
  settlement (owner review of candidate 4): a heading worked out from rotated or moved coordinates can miss an exact
  angle by a few millionths of a degree, so 20°, 60° and 170° (and the 2° turn floor) are met from that far under them,
  a return of exactly 5° stays exempt, and 45° becomes sharp only beyond it. Real differences of a hundredth of a degree
  still count (two opposite 60° corners cost two fees at any heading; a 170° turn is a reversal wherever it is flown;
  19.99° is straight travel). A reversal turns through a sharp turn on its way: its check (DC 20) also covers the sharp turn, a failure blocks
  both, and a failed sharp turn refuses it. Two opposite turns of 60° or more are two genuine corners (around an obstacle),
  never cancelled: each is its own bend (**pilot**: two right angles 1.2 m apart cost 5 ft each and DC 15). Opposite
  corners are judged on the single turns, the same way within one order and across two. Under 20° is straight travel
  (**pilot**). Splitting a bend between orders changes nothing: +35°, +35°, −35° in one order and the same turns over
  two orders are both a 70° sharp turn, DC 15, with one fee; and a +25° bend left by one order and continued by a −50°
  turn in the next is a 50° sharp turn, refused after a failed sharp turn and not charged again (its fee was paid).
- The **bend history** (the bend the flyer is in, what was paid, the check already required, and the distance actually
  flown since its last turn) changes only as the flyer reaches each turn of its route, and the distance grows with the
  flight itself. Accepting, stopping or cancelling an order does not clear it. The next order continues the bend if it
  starts within 5 ft of that turn: it pays only what the whole bend costs beyond what was paid, and needs a check only if
  the whole bend needs a harder one. Splitting a route at a corner can neither avoid a check nor pay twice; stopping
  before a turn leaves the earlier bend to be continued. A reached turn also makes its course the incoming heading, so
  retrying the same course after a stop is not measured against the old heading again.
- An earlier bend that the next order does not continue with a turn of its own (or that lies more than 5 ft back, the
  flyer having moved on by other means) is settled as that order begins: what its turning made and was not paid or
  checked is charged and required then: a bend whose turning was not priced when it was made (the game's own movement
  in between, an attack's approach) pays its fee and needs its check at the next order. A jog stopped after its first
  corner owes nothing more: under the highest-class rule that corner was paid and checked as it was reached. A bend made
  and left at the very end of a turn, with no further order, is not charged (**pilot** limit).
- Charges follow the turns reached: at each turn, the increase of its bend's fee for the class its turning has reached so
  far, never beyond the class of the bend's whole turning (5 ft at the first turn that makes it a bend, 5 ft more where
  it becomes a reversal); the bend's check sits at the turn where it first reaches its final class. A bend at the start
  (and an earlier bend settled) is charged once the order's own move has started: still the same flight, still the turn
  the order was given in, and the engine's own movement time for that turn has grown since the order. A displacement
  alone (a knockback while the move stays queued), a move that is rejected or cancelled before it begins, costs nothing
  (`s07-review-open`: a move held by the game's CantMove condition while the flyer is displaced 20 cm: no charge). A flyer stopped before a turn is not charged for it.

| Situation | Movement | Fly check |
|---|---|---|
| Meaningful bend, 20° up to 45° | 5 ft | None |
| More than 45°, less than a reversal | 5 ft | DC 15 |
| Reversal, from 170° (**pilot**: 180° within the measurement tolerance) | 10 ft instead | DC 20 |
| Climb with a move: rise V up to the route H (45° or less; exactly 45° is not steep) | H + V in all (Sprint 08) | None |
| Climb steeper than 45° (V > H), or a vertical-only climb (a climb key, the panel, a vertical aim) | 2V in all (H ≤ V) | DC 20 |
| Descent with a move: drop V | max(H, V) in all | None |
| Vertical-only descent | 1 m per metre | None |
| Takeoff to the minimum height (0.5 m) | 0.5 m | None |

**One continuous flight, priced once (Sprint 08).** A move with a height change is flown as one continuous flight (the
height follows the distance flown along the route: `Trajectory`), so it is priced as one: with H the approved route's
horizontal length and V the absolute height change, before bend fees,

| Flight | Pilot off | Pilot on | Pilot ascent check |
|---|---:|---:|---|
| Level | H | H | None |
| Climb | H + 2V | max(H, V) + V | DC 20 if the rise exceeds H |
| Descent | H + V | max(H, V) | None |

| Forward | Change in height | Pilot off | Pilot on | Pilot ascent check |
|---|---:|---:|---:|---|
| 4 m | +2 m | 8 m | 6 m | None |
| 4 m | +4 m | 12 m | 8 m | None |
| 2 m | +4 m | 10 m | 8 m | DC 20 |
| 0 m | +4 m | 8 m | 8 m | DC 20 |
| 4 m | −2 m | 6 m | 4 m | None |
| 2 m | −4 m | 6 m | 4 m | None |

Sprint 15 applies twice the rise to Wings with the pilot off. A 3 m walk with a 1 m climb costs 5 m with it off and 4 m with it on before turns. The pilot compares unrounded rise with H and adds no second multiplier. Maneuverability changes the Fly check independently of price. For the spell substitute V/2 for V in the descent row. See [the full price table](CONTROLS.md#turn-based-prices) and [Fly](FLY-SPELL.md#height-prices).

**Charging a continuous order in turn-based combat.** The confirming click fixes the route and its quote. Let H be the
route length, h the fraction of it travelled, and v the fraction of the requested height change made. Before bend fees,
the cost earned so far is H × h + (base − H) × v. Holding Wings pauses the height change while the native walk continues.
With the pilot off, travelling 7 m and gaining 2 m toward an 8 m route with a 4 m rise earns 11 m of the 16 m quote.

The game charges the walk as it happens. Flight charges the height component as it is earned and keeps part of the
extra for settlement so it can absorb a late walk overrun: 0.05 s of travel at the order's speed, at least 10 cm (about
10 cm for Wings at 30 ft, about 30 cm on the Fly spell at 60 ft, whose stopping frame runs up to about 19 cm). At a successful arrival the game's movement timer can
also show slightly less travel than the flyer actually covered. Flight settles that confirmed, unpaid distance once and
records it separately as `arrivalWalk`. Distance used only to finish the altitude calculation is excluded. Stopping
early leaves the flyer at the height reached. Bend fees apply as each bend is reached, using the roll made at the click.

- The walk is counted by the engine's own movement time for the order's turn (`TurnController.TimeMoved`): movement spent
  on anything else (another action, an unrelated debit) is never part of it and never absorbed.
- A walk that runs over is absorbed by a smaller extra charge, as far as the extra still to charge allows. A shallow pilot
  descent has no extra (max(H, V) = H): an overrun there is the order's **residual**, recorded with its account
  (`FlightApi.LastSettlement`: walked, route, base, extra, charged, bends, progress, residual, outcome), never waived from
  anything else. This is the engine limit the claim is scoped to: the order costs its quote plus any such residual.
- A speed change during the order ends the reconciling: the extra is then charged in proportion to the height change made, and arrival adds no walk settlement.
- Not enough movement left for the extra just earned (something else spent the movement meanwhile) ends the order where
  the flyer is, at the height reached.

Out of combat nothing is charged and no routine check is made.

### Checks

- **One roll per order, at commitment**, against its highest DC, with the game's own d20 (`RuleRollD20` through the
  Rulebook): an aimed order at the click; a climb by key at the confirming press; a climb from the flight panel or the
  original gamepad scheme at the panel's confirmation. A gamepad destination confirms the displayed aim with A / Cross. The order's own flight (its height following the route included) is never rolled again. A roll is
  never spent on an order refused for another reason (out of range, not affordable, outdated).
- **The click approves the risk it was shown**: the eligibility, the Fly modifier, the DC, the maneuvers a failure would
  block and the projected turn end after the order (its kind and chance; a worse forecast needs a fresh click, a cheaper
  order with the same forecast stands; a refused order shows no forecast; a forecast within 15 cm of half a move says the
  actual flight decides). A risky quote not on screen before its click approves nothing (Ctrl and the click together). If revalidation at the click finds a lower modifier (a worse chance), a higher DC, or a failure that would
  block a maneuver the label did not name, the order needs a fresh look and click; the roll uses the revalidated
  decision. The same holds for Page Up (its confirmation is for the modifier and DC its preview showed, for the same
  flight, turn and height) and the panel's or controller's Confirm (for the risk the panel first showed for that plan,
  flight and turn, and the risk it showed on its latest frame: a risk worse than either is shown and the next
  confirmation rolls it). Under the pilot the panel's and the controller's Confirm carries out only the plan that was on
  screen, allowed, on an earlier frame (the same unit, starting height and target), for climbs, descents and takeoffs
  alike, with or without a check (owner review of candidate 3): an edit and a confirmation in one poll (D-pad up or down
  and A together, also on a blank plan or on the ground), or a refusal that becomes affordable on the confirming frame,
  only show it, with no height change, no spend and no roll; a fresh A then carries it out once (`s07-pad-open`). Land
  and the pilot-off confirmation are unchanged. A held panel Confirm compares the climb's risk line from the press as well. Under the pilot a plan does not survive the acting turn it was made in, also with the same
  flyer selected throughout; a new plan's risk is recorded afresh.
- **A failure**: the order is not carried out (the flyer stays as it was, nothing is charged), and that maneuver (sharp
  turn, reversal or steep climb, whatever its angle or place) cannot be tried again in the same turn by any input: it is
  refused before the click with that reason, and no roll is made. The failures belong to the turn; disabling and
  enabling Flight does not clear them.
- **A check that cannot be made** (an input missing) refuses a risky order; no modifier is made up. (An unqualified
  profile's flight is outside the pilot: 0.1.2 rules.)
- **A risky key command** (a climb from the air by key) is previewed first: its movement cost (twice the rise), the DC,
  the modifier, the chance, and what a failure does and blocks; nothing changes (it is not a height instruction). A
  second press within 5 s, for the same flight, turn, height and risk, rolls it.
- **A rolled failure is a decision consumed**: the press of Ctrl it was made under stays Flight's until released, so a
  second click under it neither reaches the game nor starts a new aim (`s07-review-open`, on the flyer's next turn, so
  the harness clears no failure of the turn: owner review of candidate 4). A refusal before any roll can still be revised
  under the same press.
- **A roll is printed once.** The check rolled for a command goes before its result unless the result already quotes
  that roll (a failed climb's refusal does), and the pinned roll is not repeated over a message that carries it; a
  different message that follows still gets the roll above it (`PilotMessageTests`; native `s07-checks-open` counts the
  rolls in the player's message for a key climb's success and failure, `s07-pad-open` for the controller's Confirm).
- **End of the flyer's turn** (`TurnController.End`): what staying aloft needs is settled on the next frame, while
  turn-based combat goes on, once per turn, for the flight the turn ended with:

| Actual horizontal flight this turn | End of turn |
|---|---|
| Zero | Hover, DC 15 (no source grants hover) |
| More than zero, up to exactly half of one normal move | Slow flight, DC 10 (**pilot**: exactly half is DC 10) |
| More than half | Routine, no roll |
| Landed, flight ended, or combat over | No check |

  On a failure, or if the check cannot be made, the flyer makes a **controlled landing**: the ordinary release, as
  `FlyCheckFailed`, free of movement. Nothing is rolled for a flight that is no longer held (a lost source's release may
  be pending) or once combat is over. A turn cleared without its end (delaying) is not checked; the delayed turn is
  checked when it ends. An automatic end after the last action is an end like any other.
- **Feedback.**
  - During normal play (panel hidden, controller overlay closed or open) the readout carries one line for the acting
    flyer: "Valerie · Hover · DC 15 · 40% to stay up · failure lands here", "Slow flight · DC 10 · …" or "Routine flight
    · no check at turn end", recomputed from the actual travel (also after a Stop).
  - Before an order: the aim label (cost breakdown, DC, reasons, chance, what a failure blocks) and, on its own line,
    the projected turn end after the order ("after this order, turn end: …"); long labels wrap within the screen (the
    readout wraps only under the pilot with the panel hidden, so it never grows into the panel). The
    key preview. The flight panel's pilot row (shown only when it has something to show; otherwise it takes no room).
  - After: every roll is shown with the command's own result ("Fly check: … Fly d20 12 +2 = 14 vs DC 15: failure …")
    and written to the log; for its time the roll stays first, and any later message (an aim cancelled as the actor
    changes, a release) goes under it.
  - The Wings icon only takes off and lands, and is never rolled for.

Native (`s07-checks-open`, both stacks; the harness fixes the die where a case needs an outcome, with a postfix in the
harness only, and records every forced value):

- A straight order: no roll.
- A right angle with a 1: not carried out, nothing charged, told the roll; the same maneuver again: refused, no roll.
- A reversal with a 20: carried out.
- A climb key: previewed, then rolled at the second press (with a 20: 1 m for 2 m); with a 1: not made, not charged, and
  refused afterwards.
- The game's own move: refused before it starts.
- Turn ends: after more than half a move, no check; after none, hover with a 20: aloft; after a short flight, slow
  flight with a 1: landed.

Native (`s07-review-open`, both stacks): one roll left to the game's own d20 reported with its own result, the order
following it; Page Up confirmed after a Dexterity penalty shown again, not rolled; a panel climb confirmed after the same
penalty refused once, then rolled; a plan left at a turn's end gone in the next; two flyers each with their own readout
line and check; an automatic end after the last action settled (the next actor's budget its own); a turn ended while a
Ctrl aim was shown, with a failed hover check: landed, the roll readable over the release; a flyer's Wings lost inside
the end of its turn: no roll, no pilot message, the source-lost landing. `s07-pad-open`: in the game's gamepad mode the
closed readout names the risk, the open panel's pilot row shows the turn's need and the climb's check, the controller's
Confirm rolls it.

**No forced-roll control is shipped.** The product has no way to fix a die.

## Sprint 16 adaptations

- **Winged damage (Core `WingHitRules`).** With the pilot on, a flyer whose bound source is physical wings makes one
  DC 10 Fly check per resolved damaging event (all its components together), in or out of its own turn, in either combat
  mode. A failure drops it 10 ft (3.048 m) with no movement spent and no attack of opportunity. **Adaptation:** a drop
  that would end below the minimum hover is a safe touchdown with no falling damage, and failing by five or more has no
  further effect; falling stays with a separate project. Travel under way ends, settled for what it earned (a paid ascent
  is charged only for the height climbed). A flyer bound to the Fly spell is exempt, whatever Wings it also has. Zero
  damage rolls nothing.
- **Real-time rounds (Core `RoundClock`, `ManeuverLockout`, `RealTimePace`).** Kingmaker has no per-creature round in
  real time, so the pilot uses an explicit game-time equivalent: six game seconds of real-time combat per creature, the
  clock standing still while paused or turn-based. Slow flight or hover is judged once per completed round, and each order
  rolls one check for its hardest maneuver, as on a turn. A failed maneuver stays locked out until the creature completes
  a round in either mode; switching modes completes none. An order's height and turns are paid in elapsed game time at
  its turn-based price. **Adaptation (turns):** a turn needs a heading, and a real-time flyer has one only while it
  moves: a new order that replaces a moving order is judged from that order's heading where the flyer is (so a reversal
  given as a new order is checked), while an idle, hovering flyer turns freely. Turns within one order are judged as in
  turn-based combat.
- **Approaches under the pilot.** An approach to attack or cast is the game's own move: it is not priced as a flight and
  has no turn check (the game pays it from the turn's movement as a walk would be). Only its passage through a low opening
  is Flight's: the move waits while the flyer descends, or lands, at a height key's price.
- **Low passages.** A planned course's descents and climbs are priced as any descent or climb of the same size along its
  route; a landing at the source's descent share; a walk at its length. Formation members follow the same plan, out of
  combat only. A climb back after the passage goes as high as the passage allows, which can be a little under the
  requested height (a flyer at the indoor limit over a sill or ramp): the flyer crosses in one order without landing, and
  one press of the climb key afterwards reaches the limit again. The exact rule is in [NATIVE-CONTRACT](NATIVE-CONTRACT.md).
- **Deadlines.** Every deadline an order keeps (a native move held for a passage's descent or landing, a planned
  landing, the window in which a point teleport places its units, the exit's wait for descents) runs on the game's clock,
  which a pause stops.

## Not in this build

Fly ranks or a Fly skill, Hover, Wingover and Flyby Attack, collision, wind, falling damage, enemy flyers and general 3D
routing.
