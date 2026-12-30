# Sprint 27 · block receipts

Sanitized from each block's private outputs: the exact-commit `scripts/Test.ps1` gate result lines, the protected no-launch preflight (`Test-NativePreflight.ps1 -WhatIf`) on Flight alone and with Call of the Wild, and the provider identity each guarded Call of the Wild run recorded. Private paths are removed.

## s27-1

Gate (`cfa6472`): RESULT total=950 passed=950 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=119 passed=119 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS cfa64724ad1a015c7cf52764f846981d3093f53e ffbc6186d8ca8bc57fd95c3da7b9cce7ece2a592bb4bfb6cf5aa0fd9974f55f9
    Package PASS product=9d57bac5e90c0a98a075daeef482d164775935a919a3549c4f9d465104ff628c harness=1b90c4b2851bb0e2eca5deb666d93e185398ddb66572a0f4f24819ab234348e1 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T132141Z-s26-dust-open unchanged saves since run 20261230T132141Z-s26-dust-open=True
    Protected continuity PASS. WhatIf s27-observe-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS cfa64724ad1a015c7cf52764f846981d3093f53e ffbc6186d8ca8bc57fd95c3da7b9cce7ece2a592bb4bfb6cf5aa0fd9974f55f9
    Package PASS product=9d57bac5e90c0a98a075daeef482d164775935a919a3549c4f9d465104ff628c harness=1b90c4b2851bb0e2eca5deb666d93e185398ddb66572a0f4f24819ab234348e1 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T132141Z-s26-dust-open unchanged saves since run 20261230T132141Z-s26-dust-open=True
    Protected continuity PASS. WhatIf s27-observe-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T134637Z-s27-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`
