<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r09-dispositions-f35002257d part=1/1 sha256=f35002257dde69c4719920cfdf7174e76efe2827b1f5856939c1ba4fceb329b7 -->
### Claude — finding dispositions — round 9

Candidate after corrections: `ef15df5d962214eb8303f618d0c67687539ddfbe`

- **R9-F1** — `fixed` — commits: `97aefda4`
  scripts/runtime/FlightLab.Common.ps1:4852 requires the committed DC to equal the offer's (the reversal's maneuver fixes it: 20 with the pilot, none without; the existing dc and rolls checks stay). Test-RuntimeLab.ps1:3719-3720 rejects dc=19 on every variant beside dc=21; the untouched controls and the 0.03 m cheaper same-DC commitment pass. README round-9 section and Pro section corrected. The 25 retained turn records keep their verdicts.
- **R9-F2** — `fixed` — commits: `97aefda4`
  scripts/runtime/FlightLab.Common.ps1:4074-4080: the second-click sample must climb 0.5 to 1.5 m, be at least 1 m along the outbound and 1 m short of the old endpoint, first and revised quotes as the Wings samples, and in time |walk + 2 - quote| <= 0.2 m; the descent keeps its own scope. Test-RuntimeLab.ps1:3572-3575 rejects returnWalk 2.52 (G 0.47 m), another target, a short outbound or remainder and another start height; the untouched row passes. Replay of the 8 retained second-click samples (s18-p1a, p1b, p2a, p3a, both stacks): G +0.0417, +0.0326, +0.0351, +0.0315, +0.0114, +0.0397, +0.0162, -0.0322 m; debit minus commitment 0.0000-0.0001 m; verdicts unchanged (README round-9 table).
- **R9-F3** — `fixed` — commits: `a308a7be`
  src/KingmakerFlight/Core/NativeWalkOwnership.cs: WalkReading, WalkIdentity (the walk's currency), WalkOwnership (AfterClick, Retire, Command, Refresh, Clear); the native adapter (FlightHandoff.cs NativeWalk reads the game into WalkReading; FlightAim.cs:518, 950, 3536, 3942 and FlightDestinations.cs:514 call the transitions). tests/KingmakerFlight.Tests/NativeWalkOwnershipTests.cs: descent keeps the same walk through resumption and the return drops it; another unit's retirement leaves it; Stop, landing, another turn or flight, another move, a forced path, an AI command, not the player's, the unit gone, a newer command, the unit's order ending and a reset drop it. With Retire's condition removed (the former unconditional drop) the run is 888/889, the descent test failing. Gate test#ee23aed1c6 passes on ef15df5d; no arch attempt.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | Behaviour tests (889, incl. the four NativeWalkOwnershipTests), build-input checks and runtime-lab self-tests (115) on ef15df5d962214eb8303f618d0c67687539ddfbe. |
| mutation check: WalkOwnership.Retire's condition removed locally, unit tests run, restored | no | pass | about 3 min | 888 of 889 with the mutation (the descent test failing as intended), 889 of 889 restored; not committed. |
| qualification block s18-p3a (cdc40a36, product a308a7be) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 45 min | 16 runs on DLL 65371d46: the four turn variants and both passage scenarios pass on both stacks; s18-walk-owner-open's verifier is clean, status failed only by the two blocked descent cells (not shown); s15-pad-open stops at 'bad combat pad pending' (setup). Recorded fail for those two. Lock and reservation released, restoration clean on every run. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
