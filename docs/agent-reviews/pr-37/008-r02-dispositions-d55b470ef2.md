<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r02-dispositions-d55b470ef2 part=1/1 sha256=d55b470ef2ba2ee03d2843cc33d6409675cf97122b19f01c8ea68e69094fcca0 -->
### Claude — finding dispositions — round 2

Candidate after corrections: `eed63ac19c4eed845ed7f33c7e98755e8503ab30`

- **R1-F3** — `fixed` — commits: `41a47f83b5`
  Product: OrderTerms by the bound source in the air; PanelView.Terms; PendingConfirmation.Terms. Native: the panel Confirm held across a same-price recast and redraw does nothing, a fresh press takes off on the new effect (play, both stacks); the climb key previews again after a speed change with nothing spent or rolled, then rolls at the restricted price (pilot, both stacks); the stale approval with the restriction kept in force for the fresh order. Offline: PanelView.Changed on terms.
- **R1-F9** — `fixed` — commits: `41a47f83b5`, `eed63ac19c`, `4980cd2ba5`
  Verdicts read the UI actor, the engine's load speed, exact and short budgets and arrival, the drawn corner and sustain rolls, the effect and caster read again after the second takeoff, and every round-3 cell. Negatives through Get-RunVerdict for each named change, on round-3 fixtures of both stacks.
- **R1-F11** — `fixed` — commits: `41a47f83b5`
  FullMove orders the whole budget less 1 mm and keeps the acting turn's last readings: 18.287 m at 60 ft and 12.191 m at 40 ft travelled exactly, nothing usable left, the engine's movement time 3.0 s, both stacks and both pilot settings; the verdict rejects a shortened order presented as full.
- **R2-F1** — `fixed` — commits: `41a47f83b5`
  FlightSpeedMps uses the engine's effective speed. Native, both stacks and pilot settings, under Slowed: engine and flight speed 3.048 m/s, the fresh 3 m order charged 0.988 s and travelled 3 m, the grounded takeoff charged 0.164 s, the pilot's threshold for a turn begun Slowed 9.144 m; the stale approval refused; the unrestricted 60/40 ft and ground-start cases retained.
- **R2-F2** — `fixed` — commits: `41a47f83b5`
  TurnTravel.FlightBegan(normal, onSpell). Offline: AWingsFlightKeepsItsTurnsThreshold. Native (s07-travel-open, both stacks): a Wings landing and retakeoff after a 30 to 40 ft change keeps the turn's 9.144 m threshold, its forecast and the distance flown; the spell ground-start threshold 18.288 m and sustain retained.
- **R2-F3** — `fixed` — commits: `41a47f83b5`
  FlightControls.ExecuteTo gates the climb above 0.5 m under the pilot. Offline: AHigherSpellTakeoffMeetsThePilotsClimbRules. Native pilot, both stacks: the 0.5 m takeoff rolls nothing; 1.5 m rolls DC 20 and is charged 0.4101 s; a forced 1 fails with nothing spent and grounded; the retry is refused without a roll; pilot off rolls nothing and the price is unchanged.
- **R2-F4** — `fixed` — commits: `41a47f83b5`, `eed63ac19c`, `4980cd2ba5`
  STAGE-B.md, FLY-SPELL.md and VALIDATION.md label each cell (drawn UI, command path, internal reading, drawn readout), mark the drawn full bar unobserved, give the stack-specific ground speeds, the fresh-click conditions and forced dice; the corner and sustain rolls are now required in the drawn readout.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 646 behavior, 7 build-input and 88 runtime-lab self-tests (87 at the tested commit; the extended Stage B verdict self-test at the head) on eed63ac19c4eed845ed7f33c7e98755e8503ab30. |
| Invoke-NativeGate.ps1 s13-fly-budget-pilot-open, s13-fly-budget-open, s13-fly-play-open, s07-travel-open, s13-spell-cast, s12-late-write, s03-hover-unload, s07-budget-open, s08-aim-steady-open on both stacks; s13-fly-unrequested-open on Call of the Wild | no | pass | about 95 min | 41a47f83b5646c630aa0ea16826c7cccf273f58e. Injected UGUI events, the command path and injected aiming input; forced dice; test-setup load, Slowed and speed changes. No physical input. Run IDs in docs/evidence/s13/STAGE-B.md and STAGE-B.json; failed attempts kept. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
