<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r14-dispositions-686989aa9c part=1/1 sha256=686989aa9cf32192165c1c7594180ed023250e084bf028aa3c32f6914f8f10c5 -->
### Claude — finding dispositions — round 14

Candidate after corrections: `758101e8c725f3c527b2675657a815bb34dbbafe`

- **R13-F2** — `fixed` — commits: `758101e8`
  DisableAndWatch samples position and held command types every 0.1 s across the disabled interval (disabledPath, commandsSeen); PacedOrder requires a sampled interval, no sample 0.3 m nearer the order's point than at the disable, and no move command at any sample, keeping the override, landing and recovery checks. TheDisabledPacedOrderEndsAndFlightRecovers: an order running on toward its point before an attack moves the flyer away fails; interrupted then attacked passes; no interval fails; a move command at one sample fails. The retained s17-r14b records lack the interval: the paced cancellation is published as not shown, without another attempt.
- **R13-F3** — `fixed` — commits: `758101e8`
  DoorwayCrossing.Traversal is the cell's throughDoorway and the tests' rule: crossing toward the back room plus a grounded overhead of 1.6 m or less within 1 m of the crossing, from the same samples. ThePadPassageNeedsTheCursorInTheBackRoomAndACrossingOfTheDoorway: a valid traversal passes; a path round the opening with a low grounded overhead elsewhere, no crossing, no lintel observed, and the lintel only while airborne fail; the cursor-miss cases remain. The retained readings stay unshown and the cell blocked.
- **R13-F4** — `fixed` — commits: `758101e8`
  Get-S17SaveProblems requires an arrival witness: arrivalSupport, or for older records arrived[1] - aboveFloor recorded at arrival; it must equal the saved support, lie on the intended floor and be 0.6 m or more from the source; missing witness is a problem. Self-tests: a legacy record giving the reached floor passes, one on the start floor and one without a witness fail. FREEZE-2 publishes the per-pair reconciliation for 043811Z (4e4d697) / 043938Z, 051612Z (1776e5c) / 051744Z and 052516Z (1776e5c) / 052712Z: source 0.853, intended 0.189, arrival 0.189 (2.189 - 2.000), saved 0.189, loaded 0.189, landed 0.189, replay pass.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (including the revised HarnessVerdictTests), build-input checks and runtime-lab self-tests (with the R13-F4 legacy-witness cases) on 758101e8c725f3c527b2675657a815bb34dbbafe, and the harness build. No native run in this round. |
| Offline replay of the retained teleport writers with the committed verdict (Get-S17SaveProblems on their trial records) | no | pass | under 1 min | 20261227T043811Z, 051612Z, 052516Z: no problems; arrival witness 2.189 - 2.000 = 0.189 equal to the saved support, intended 0.189, source 0.853. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
