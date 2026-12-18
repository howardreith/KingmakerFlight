<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r01-dispositions-5a764e2975 part=1/1 sha256=5a764e2975fbc8444ab60eb5057df6079e653611ab68edc8d381b2de8a4b1e31 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `68f07577a6259086b1b6035e6ca3d80d437e7020`

- **R1-F1** — `fixed` — commits: `95c7f21990`
  src/KingmakerFlight/Native/FlySpell.cs RequestFromLab; Main.cs and FlightSettings.cs (option removed); docs/FLY-SPELL.md recovery configuration; inventory run shows registration Off with no request.
- **R1-F2** — `fixed` — commits: `95c7f21990`
  tools/RuntimeHarness/FlySpellInventory.cs; docs/evidence/s13/STAGE-A.md inventory rows on both stacks.
- **R1-F3** — `fixed` — commits: `95c7f21990`
  src/KingmakerFlight/Core/SpellSources.cs FlightFlyLists; survey lists [WizardSpellList@3] on Flight alone, none with CotW.
- **R1-F4** — `fixed` — commits: `95c7f21990`
  Core FlyGraph.Problem, ExistingFly, FlySpellRules.Plan; tests SpellSourcesTests.AnExistingFlyIsVerifiedOnlyWithItsWholeBehaviour and RegistrationIsForLabRuns...; native verdicts Absent / Verified.
- **R1-F5** — `fixed` — commits: `95c7f21990`
  tools/RuntimeHarness/SpellTrial.cs SpellState; SpellStateCheck.Difference with SpellStateCheckTests; trial records in STAGE-A.json.
- **R1-F6** — `fixed` — commits: `95c7f21990`
  SpellTrial.cs refused branch; SpellStateCheck.RefusalProblem with negatives; fresh refused record in STAGE-A.json.
- **R1-F7** — `fixed` — commits: `95c7f21990`
  scripts/runtime/FlightLab.Common.ps1 Get-SpellProblems; FlightSaveTrials.ps1 Assert-SpellRun; tests/runtime/Test-RuntimeLab.ps1 Sprint 13 verdict case.
- **R1-F8** — `fixed` — commits: `95c7f21990`, `9e16008b15`
  FlySpell.cs hooks scoped to registration and unload; inventory/survey hook checks before and after unload on both stacks; regressions pass.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 630 behavior, 7 build-input and 86+1 runtime-lab (87) self-tests on 68f07577a6259086b1b6035e6ca3d80d437e7020. |
| Invoke-NativeGate.ps1 s13-spell-inventory, s13-spell-survey, s13-spell-cast, both stacks | no | pass | about 10 min | 9e16008b157554a296b86347b17e8823713936b9. Injected game operations. |
| Invoke-NativeGate.ps1 s13-learn-write -> s13-learn-read / s13-learn-absent; with CotW also s13-learn-absent-write -> s13-learn-return | no | pass | about 12 min | 9e16008b157554a296b86347b17e8823713936b9, fresh matching writers per stack. |
| Invoke-NativeGate.ps1 s12-late-write and s03-hover-unload, both stacks | no | pass | about 6 min | 9e16008b157554a296b86347b17e8823713936b9 (the unload sequence now removes the spell hooks). |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
