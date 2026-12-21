<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r02-dispositions-a91f28d801 part=1/1 sha256=a91f28d801ea2dc077b7ff7d8077bc3a7fa6ad118f4d168b877f72aa7eecc48e -->
### Claude — finding dispositions — round 2

Candidate after corrections: `9d9162eb44d9eaa432ad21ebfe050bd8e6523e3b`

- **R1-F2** — `fixed` — commits: `3183eb4b7e`, `fc187bdd2e`
  tools/RuntimeHarness/FlySpellInventory.cs (the Wings identity check and controls); STAGE-A.json inventory.wings on both stacks (14 declared, 14 resolved, 14 recognized, ordinary buff rejected); the gate rejects an empty or incomplete set (tests/runtime/Test-RuntimeLab.ps1).
- **R1-F4** — `fixed` — commits: `3183eb4b7e`, `fc187bdd2e`
  src/KingmakerFlight/Core/SpellSources.cs (StandardAction, DurationRankIsCasterLevel); src/KingmakerFlight/Native/FlySpell.cs (the facts, RankIsCasterLevel, ExistingFacts); SpellSourcesTests negatives (a swift, move or free action; a full-round cast; minutes per another rank); the inventory's existing-Fly facts on Call of the Wild.
- **R1-F5** — `fixed` — commits: `3183eb4b7e`, `fc187bdd2e`
  tools/RuntimeHarness/SpellTrial.cs (listener before the archive, typed lines, shortcut identity and binding, effect state); tools/RuntimeHarness/SpellStateCheck.cs (LoadProblem, six-field effects); SpellStateCheckTests negatives; the writer baseline in Get-SpellBaselineProblems; fresh chains on both stacks in STAGE-A.json.
- **R1-F7** — `fixed` — commits: `3183eb4b7e`, `fc187bdd2e`
  scripts/runtime/FlightLab.Common.ps1 Get-SpellProblems and Get-SpellBaselineProblems; scripts/runtime/Invoke-NativeScenario.ps1 and FlightSaveTrials.ps1 (fixture bytes pinned for S13); tests/runtime/Test-RuntimeLab.ps1 (named negatives, the verdict path, substituted fixture bytes).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 631 behavior, 7 build-input and 86+1 runtime-lab (87) self-tests on 9d9162eb44d9eaa432ad21ebfe050bd8e6523e3b. |
| Invoke-NativeGate.ps1 s13-spell-inventory, s13-spell-survey, s13-spell-cast, both stacks | no | pass | about 10 min | fc187bdd2e9991d3c2d50ca61aef4785b83772d7. Injected game operations. |
| Invoke-NativeGate.ps1 s13-learn-write -> s13-learn-read / s13-learn-absent; with CotW also s13-learn-absent-write -> s13-learn-return | no | pass | about 12 min | fc187bdd2e9991d3c2d50ca61aef4785b83772d7, fresh matching writers per stack. |
| Invoke-NativeGate.ps1 s12-late-write and s03-hover-unload, both stacks | no | pass | about 6 min | fc187bdd2e9991d3c2d50ca61aef4785b83772d7. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
