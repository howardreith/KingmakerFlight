# Sprint 26 · block receipts

Sanitized from each block's private outputs: the exact-commit `scripts/Test.ps1` gate result lines, the protected no-launch preflight (`Test-NativePreflight.ps1 -WhatIf`) on Flight alone and with Call of the Wild, and the provider identity each guarded Call of the Wild run recorded. Private paths are removed.

## s26-0

Gate (`5633b00`): RESULT total=947 passed=947 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=118 passed=118 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 5633b00b83452f0c122a632df7e5fe620464832e f6745251d18d294a573c9f5786914ad985df87c012853b4cf136e74931d477b7
    Package PASS product=379a99da5c0597254f74c2684701ca3135309badd3d0f54c3b9c999e4938e683 harness=f53d72cbf8b4912b416b07c13874b31ad2f6feff7d2219fa765bc3702415321e manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T105001Z-s25-overland-open unchanged saves since run 20261230T105001Z-s25-overland-open=True
    Protected continuity PASS. WhatIf s15-dust-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 5633b00b83452f0c122a632df7e5fe620464832e f6745251d18d294a573c9f5786914ad985df87c012853b4cf136e74931d477b7
    Package PASS product=379a99da5c0597254f74c2684701ca3135309badd3d0f54c3b9c999e4938e683 harness=f53d72cbf8b4912b416b07c13874b31ad2f6feff7d2219fa765bc3702415321e manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T105001Z-s25-overland-open unchanged saves since run 20261230T105001Z-s25-overland-open=True
    Protected continuity PASS. WhatIf s15-dust-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T113206Z-s15-dust-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s26-1

Gate (`17bce6e`): RESULT total=950 passed=950 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=118 passed=118 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 17bce6e60fdd8785ad877f662f3811667ad6029d 96512e24df1c48cafb226afcf556836721d9f21b61291672c3810b2a76e119b1
    Package PASS product=9c1593d97a1dddb6724f26cf6d3393d7d7bac7441ac300a9081846e4a38c1794 harness=0672d8bcabcab6822a5fd6314e1df275a2ea5a0e9c0c30e7993cd1b58bfeccb1 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T113206Z-s15-dust-open unchanged saves since run 20261230T113206Z-s15-dust-open=True
    Protected continuity PASS. WhatIf s26-dust-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 17bce6e60fdd8785ad877f662f3811667ad6029d 96512e24df1c48cafb226afcf556836721d9f21b61291672c3810b2a76e119b1
    Package PASS product=9c1593d97a1dddb6724f26cf6d3393d7d7bac7441ac300a9081846e4a38c1794 harness=0672d8bcabcab6822a5fd6314e1df275a2ea5a0e9c0c30e7993cd1b58bfeccb1 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T113206Z-s15-dust-open unchanged saves since run 20261230T113206Z-s15-dust-open=True
    Protected continuity PASS. WhatIf s26-dust-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T120100Z-s26-dust-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T120435Z-s16-realtime-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s26-2

Gate (`082aa2e`): RESULT total=950 passed=950 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=119 passed=119 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 082aa2e3bdaf050587dbccafe5eec437e2c6ab3f 339a0d669c0363ba587232d14e8d483948ab0fc3eb2c75f74115f5d203302278
    Package PASS product=9eb1d89a0ff0429147eaf04cf091b288e7b393795dda3c735fd16206c705e23d harness=247a9cc4e368f1fa4652d9751a3fad53e813e4d360db39f5fb27083a2c05c0a1 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T120435Z-s16-realtime-open unchanged saves since run 20261230T120435Z-s16-realtime-open=True
    Protected continuity PASS. WhatIf s26-dust-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 082aa2e3bdaf050587dbccafe5eec437e2c6ab3f 339a0d669c0363ba587232d14e8d483948ab0fc3eb2c75f74115f5d203302278
    Package PASS product=9eb1d89a0ff0429147eaf04cf091b288e7b393795dda3c735fd16206c705e23d harness=247a9cc4e368f1fa4652d9751a3fad53e813e4d360db39f5fb27083a2c05c0a1 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T120435Z-s16-realtime-open unchanged saves since run 20261230T120435Z-s16-realtime-open=True
    Protected continuity PASS. WhatIf s26-dust-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T124846Z-s26-dust-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s26-3

Gate (`0f99c7d`): RESULT total=950 passed=950 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=119 passed=119 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 0f99c7dc8fc3e3bc1b81fd719047a4560c40f120 39eddaff7d1c4a8d9c842540f215516914a2502f8452393fb1733d7018839115
    Package PASS product=9d57bac5e90c0a98a075daeef482d164775935a919a3549c4f9d465104ff628c harness=1cf420e55766502c557257918042dd2a72e1b3fa81d251ff84760c981427f43f manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T124846Z-s26-dust-open unchanged saves since run 20261230T124846Z-s26-dust-open=True
    Protected continuity PASS. WhatIf s26-dust-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 0f99c7dc8fc3e3bc1b81fd719047a4560c40f120 39eddaff7d1c4a8d9c842540f215516914a2502f8452393fb1733d7018839115
    Package PASS product=9d57bac5e90c0a98a075daeef482d164775935a919a3549c4f9d465104ff628c harness=1cf420e55766502c557257918042dd2a72e1b3fa81d251ff84760c981427f43f manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T124846Z-s26-dust-open unchanged saves since run 20261230T124846Z-s26-dust-open=True
    Protected continuity PASS. WhatIf s26-dust-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T132141Z-s26-dust-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`
