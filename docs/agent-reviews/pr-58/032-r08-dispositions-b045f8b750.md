<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r08-dispositions-b045f8b750 part=1/1 sha256=b045f8b750f36df993c871eab1161be3789a20fe3cfe528d45bb36e9eb0415fc -->
### Claude — finding dispositions — round 8

Candidate after corrections: `c2dd9056b483c03daf08eb17c873e03c048166bf`

- **R4-F2** — `fixed` — commits: `c2dd9056b4`
  PLAYTEST: restart table rows split (the arch setup/walk and arch reversals: 75803cc0; the tavern walk: 7ebc9c22; the cancelled gather: f4273f5a; the ordinary gather: none); gather prose separates the ordinary (diagnostic: S20 161622Z, 163456Z FA; 165528Z, 175632Z CotW), cancelled (credited: since f4273f5a one CotW failure 175632Z, none FA) and carried (credited after 1b9d401c) histories, the teardown verdict separate; S22 prose: off, off-held, on, off-side diagnostic on both stacks, on-held diagnostic on Flight alone only, Call of the Wild's on-held credited (one S22 failure); coverage markers regenerated (no cancelled-gather or CotW on-held marker); the records table excludes the pre-S19 sprint-blocked cells (lockout, indoor arch, pad passage, climb controller, walk-owner reversals, S18 formation cells and verifier Take, lifecycle), which stay in the sprint-page table with 'no later record gives them a fresh start'.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | about 300 s | Offline gate on c2dd9056: 965 / 7 / 123. No native run. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
