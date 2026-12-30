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

## s27-2

Gate (`99078e7`): RESULT total=955 passed=955 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=119 passed=119 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 99078e73e8d7ca5efda4f0f16a32555c3763d14f 9a58a06f215ac4800178248f8633c240efd51726970e2a2634c2a94c1522c132
    Package PASS product=e8239ef63f57c4fdfa8c4bfdda8958fcfd13f1d23a0e69fa33a8a497a7fdb277 harness=3f6ca5805050611a9245a04b9aa92b652293ee5fc06190e3d89a8ff9d303aaf2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T134637Z-s27-observe-open unchanged saves since run 20261230T134637Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s27-observe-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 99078e73e8d7ca5efda4f0f16a32555c3763d14f 9a58a06f215ac4800178248f8633c240efd51726970e2a2634c2a94c1522c132
    Package PASS product=e8239ef63f57c4fdfa8c4bfdda8958fcfd13f1d23a0e69fa33a8a497a7fdb277 harness=3f6ca5805050611a9245a04b9aa92b652293ee5fc06190e3d89a8ff9d303aaf2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T134637Z-s27-observe-open unchanged saves since run 20261230T134637Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s27-observe-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T142934Z-s27-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s27-3

Gate (`9becd97`): RESULT total=956 passed=956 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=119 passed=119 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 9becd97223e201a609980d68c9f07e7463d7431b 8e32008839699009b828cbe5da2c48fd7e15eda107fa15f46a6fbbd17aaa07a8
    Package PASS product=e38e8053f66ccbaf38835930cd01a14744121e3c50970f0e2cfda50186693f69 harness=322225b07e8ba65fcdbb4e37b3238f172997862b77c65eb9e244e1e04ea836e7 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T142934Z-s27-observe-open unchanged saves since run 20261230T142934Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s27-observe-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 9becd97223e201a609980d68c9f07e7463d7431b 8e32008839699009b828cbe5da2c48fd7e15eda107fa15f46a6fbbd17aaa07a8
    Package PASS product=e38e8053f66ccbaf38835930cd01a14744121e3c50970f0e2cfda50186693f69 harness=322225b07e8ba65fcdbb4e37b3238f172997862b77c65eb9e244e1e04ea836e7 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T142934Z-s27-observe-open unchanged saves since run 20261230T142934Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s27-observe-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T150558Z-s27-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s27-4

Gate (`f6687c9`): RESULT total=956 passed=956 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=120 passed=120 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS f6687c97b194d6e763d1662ad3babe8beb2f3974 63768c153592acfb143ffa6fc34728d544fd420a11d9977e93782c2fb1c930bd
    Package PASS product=64a0ee590975e0d154b4622fa309e97bfe74972fc041828ad7d7c3b7448fddca harness=720a288971dee210e0678dee43f0f491fe06b410fe9351554f540a5d0d470cfc manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T150558Z-s27-observe-open unchanged saves since run 20261230T150558Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s27-observe-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS f6687c97b194d6e763d1662ad3babe8beb2f3974 63768c153592acfb143ffa6fc34728d544fd420a11d9977e93782c2fb1c930bd
    Package PASS product=64a0ee590975e0d154b4622fa309e97bfe74972fc041828ad7d7c3b7448fddca harness=720a288971dee210e0678dee43f0f491fe06b410fe9351554f540a5d0d470cfc manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T150558Z-s27-observe-open unchanged saves since run 20261230T150558Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s27-observe-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T153452Z-s27-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s27-5

Gate (`b34afe2`): RESULT total=956 passed=956 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=121 passed=121 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS b34afe2767d9850d72edfa4ae8ed8af508d97b5d 34f35d1d386ccb32a771a48bcec9391239b0fbda3da0c10cbe048ef844163f34
    Package PASS product=b896f043d89f5872c02abc7aeec249b8202710c66980e58fecf66292c2640ac2 harness=720a288971dee210e0678dee43f0f491fe06b410fe9351554f540a5d0d470cfc manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T153452Z-s27-observe-open unchanged saves since run 20261230T153452Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s27-observe-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS b34afe2767d9850d72edfa4ae8ed8af508d97b5d 34f35d1d386ccb32a771a48bcec9391239b0fbda3da0c10cbe048ef844163f34
    Package PASS product=b896f043d89f5872c02abc7aeec249b8202710c66980e58fecf66292c2640ac2 harness=720a288971dee210e0678dee43f0f491fe06b410fe9351554f540a5d0d470cfc manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T153452Z-s27-observe-open unchanged saves since run 20261230T153452Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s27-observe-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T162350Z-s27-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`
