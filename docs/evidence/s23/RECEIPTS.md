# Sprint 23 · block receipts

Sanitized from each block's private outputs: the exact-commit `scripts/Test.ps1` gate result lines, the protected no-launch preflight (`Test-NativePreflight.ps1 -WhatIf`) on Flight alone and with Call of the Wild, and the provider identity each guarded Call of the Wild run recorded. Private paths are removed.

## s23-1

Gate (`f4a9b38`): RESULT total=925 passed=925 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS f4a9b380439d40b316ae09779eac39eca3c73e30 616d25aac465c6fe9c8c3532253c6dba85ae54f431e31743fbbacf046b2b7349
    Package PASS product=e9d10dcaec3541901f5f7d8a6990cfbaac7a87c84e3804c54c13b073241f7e6e harness=4c086be35624b4772ca3a17598243f52b039719802da8f4e54759eeec1b53f1f manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T004531Z-s16-passage-turn-off unchanged saves since run 20261230T004531Z-s16-passage-turn-off=True
    Protected continuity PASS. WhatIf s23-observe-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS f4a9b380439d40b316ae09779eac39eca3c73e30 616d25aac465c6fe9c8c3532253c6dba85ae54f431e31743fbbacf046b2b7349
    Package PASS product=e9d10dcaec3541901f5f7d8a6990cfbaac7a87c84e3804c54c13b073241f7e6e harness=4c086be35624b4772ca3a17598243f52b039719802da8f4e54759eeec1b53f1f manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T004531Z-s16-passage-turn-off unchanged saves since run 20261230T004531Z-s16-passage-turn-off=True
    Protected continuity PASS. WhatIf s23-observe-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T010707Z-s23-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`
