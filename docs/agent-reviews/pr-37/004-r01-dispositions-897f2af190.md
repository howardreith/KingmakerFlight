<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r01-dispositions-897f2af190 part=1/1 sha256=897f2af190a1960f035072a3e8407da4d9f48f6ca05562677ff09f98a8edd985 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `9fc105b4546ffc69ddd46bdfc886c4e286439486`

- **R1-F1** — `fixed` — commits: `8326b7d556`, `83548de604`, `d01dd0bf4a`, `dc1502eb7f`, `e1cc1f59b9`
  FlightApi.FlightSpeedMps, TurnBudget.SpeedMetresPerSecond, FlightControls.TakeoffMetres, TryTakeOff on the spell through ExecuteTo; FlySpellFlightTests; STAGE-B.md ground-start takeoffs (0.08202 s, 0.4101 s, exact, short, overload) both stacks.
- **R1-F2** — `fixed` — commits: `83548de604`, `e1cc1f59b9`
  TurnTravel.FlightBegan, FlyReadings.NormalMoveMetres at the flight speed; offline 6 m below/at/above half; native threshold 18.288 m and the slow-flight forecast and check under the pilot, both stacks.
- **R1-F3** — `fixed` — commits: `8326b7d556`, `83548de604`, `d01dd0bf4a`, `dc1502eb7f`, `e1cc1f59b9`
  FlightApi.OrderTerms, AimQuote/AimApproval.Terms, WingsPress.Terms, FlightPanel shownPlanTerms; offline negatives; native stale approval after 60 to 40 ft (nothing spent, fresh click carried out) and holds across order, selection, effect and turn changes.
- **R1-F4** — `fixed` — commits: `8326b7d556`, `83548de604`, `d01dd0bf4a`, `dc1502eb7f`, `e1cc1f59b9`
  FlightSourceRegistry.WithWingsOnly over the Wings action, WingsClickState.OtherSourceFlight, icon lit only on the Wings, panel status names the bound source; native Wings toolbar beside the spell on both stacks.
- **R1-F5** — `fixed` — commits: `8326b7d556`, `83548de604`, `d01dd0bf4a`, `dc1502eb7f`, `e1cc1f59b9`
  FlyActionBar.IndexFor with the full-bar overlay, EndDragPrefix, place-change redraw; native one-free and full bar on both stacks, stored shortcuts unchanged.
- **R1-F6** — `fixed` — commits: `8326b7d556`, `83548de604`, `d01dd0bf4a`, `dc1502eb7f`, `e1cc1f59b9`
  FlySpell.FlightAdmitted in ActiveSources, IsActive and CommandFor; native s13-fly-unrequested-open on Call of the Wild 7/7.
- **R1-F7** — `fixed` — commits: `83548de604`, `e1cc1f59b9`
  FlightControls.Quote affordability altitude for a landing; FlySpellFlightTests.AnUnaffordableLandingNamesItsWholeDropAndItsHalfCost.
- **R1-F8** — `fixed` — commits: `83548de604`, `e1cc1f59b9`
  FlightApi.TrySetAltitude availability and unit checked before the controller or rates.
- **R1-F9** — `fixed` — commits: `50d489c9c7`, `e1cc1f59b9`
  Get-FlyPlayProblems, Get-FlyBudgetProblems, Get-FlyUnrequestedProblems; tests/runtime/fixtures/s13b; the Stage B verdict self-test negatives through Get-RunVerdict.
- **R1-F10** — `fixed` — commits: `8326b7d556`, `d01dd0bf4a`, `dc1502eb7f`, `e1cc1f59b9`
  tools/RuntimeHarness/FlyUiScenario.cs (UI slot, sprite, light, drawn hover, UGUI press/release, holds, drag, shortcuts, bars, Wings toolbar); the drawn pilot roll in the corner and sustain cells.
- **R1-F11** — `fixed` — commits: `8326b7d556`, `d01dd0bf4a`, `dc1502eb7f`, `e1cc1f59b9`
  tools/RuntimeHarness/FlyBudgetRound2.cs FullMove, StopCase, CornerCase; STAGE-B.md full moves, stop and corner both stacks.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 644 behavior, 7 build-input and 87+1 runtime-lab (88) self-tests on 9fc105b4546ffc69ddd46bdfc886c4e286439486. |
| Invoke-NativeGate.ps1 s13-spell-cast, s13-fly-play-open, s13-fly-budget-open, s13-fly-budget-pilot-open, both stacks; s13-fly-unrequested-open on Call of the Wild | no | pass | about 30 min | e1cc1f59b9db78a1bb65427ec1eb251fe26a3925. Injected game operations and UI events; no physical input. |
| Invoke-NativeGate.ps1 s12-late-write, s03-hover-unload, s07-budget-open, s08-aim-steady-open, both stacks | no | pass | about 15 min | e1cc1f59b9db78a1bb65427ec1eb251fe26a3925. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
