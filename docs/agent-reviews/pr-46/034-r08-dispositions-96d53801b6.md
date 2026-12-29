<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r08-dispositions-96d53801b6 part=1/1 sha256=96d53801b68974fcb7311078cfcee23d057e42d2ba7e3c0fabf57058b788298b -->
### Claude — finding dispositions — round 8

Candidate after corrections: `caf98d3624994244cf55bcc966ae436bc6579c16`

- **R8-F1** — `fixed` — commits: `395d6f9a`
  docs/evidence/s18/README.md (moving pad paragraph in the round-7 section): Flight's debit is one start-to-finish difference of FlightSpentSeconds; the game's is the sum of positive move-action cooldown changes between sampled frames; the redirect trials' fixtures (positive Flight and game debits, a failed read, a missing game-debit reading) and the cancel's (positive Flight and game debits, a missing charge record, a settlement, turn frames) are stated separately, with the correction noted.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | Behaviour tests (887, incl. NativeWalkOwnershipTests), build-input checks and runtime-lab self-tests (115, incl. the F2 mutations and the walk-owner fixtures) on caf98d3624994244cf55bcc966ae436bc6579c16. |
| reproduction blocks s18-p1a (00e974b1) and s18-p1b (5846bbf4) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 25 min | 4 runs on the unchanged product DLL 09bf0971: the second-click samples pass the walk-owner verifier on all four; the arch descent failed its setup twice (no fight; turn gone before the click) and is blocked. |
| qualification block s18-p2a (395d6f9a, product b88e8ade) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 45 min | 17 runs on DLL 7972a9b8 (one launch failure retried): s15-turn-wings-timeout/-pilot, s15-turn-spell/-pilot and s16-passage-turn-off pass on both stacks; s16-passage-turn passes on CotW (FA: sill not shown); s18-walk-owner-open's verifier passes, status failed only by the two blocked descent cells; s15-pad-open stops at the known paused-trial predicate. Recorded fail for those three. Lock and reservation released, restoration clean on every run. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
