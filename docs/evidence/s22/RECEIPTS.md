# Sprint 22 · block receipts

Sanitized from each block's private outputs: the exact-commit `scripts/Test.ps1` gate result lines, the protected no-launch preflight (`Test-NativePreflight.ps1 -WhatIf`) on Flight alone and with Call of the Wild, and the provider identity each guarded Call of the Wild run recorded. Private paths are removed.

## s22-base

Gate (`26a9a1e`): RESULT total=919 passed=919 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 26a9a1ebf51d966f115bb42d8dd26f24de5eb32c 6d2ecbd1e22fb13d6ccab8e2efb3a431b295bfff26bba24532a1030916110f30
    Package PASS product=52e22568c2a2488736ad16cb97e7f221010a861ef5b46da63af91e84a759d021 harness=9685ea799ecb2ddd92f1e229fce920305c173ee1b77007dec835688a7a43bc0d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T211725Z-s17-disable-open unchanged saves since run 20261229T211725Z-s17-disable-open=True
    Protected continuity PASS. WhatIf s18-formation-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 26a9a1ebf51d966f115bb42d8dd26f24de5eb32c 6d2ecbd1e22fb13d6ccab8e2efb3a431b295bfff26bba24532a1030916110f30
    Package PASS product=52e22568c2a2488736ad16cb97e7f221010a861ef5b46da63af91e84a759d021 harness=9685ea799ecb2ddd92f1e229fce920305c173ee1b77007dec835688a7a43bc0d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T211725Z-s17-disable-open unchanged saves since run 20261229T211725Z-s17-disable-open=True
    Protected continuity PASS. WhatIf s18-formation-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T213742Z-s16-teleport-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261229T214011Z-s18-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s22-1

Gate (`e1ca6ec`): RESULT total=920 passed=920 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS e1ca6ec29922938c46fed07fa88a026b545637c4 3ad974e7aa02e75db73857930bb294def1753aac80fb248f1d6341aca36428a6
    Package PASS product=4bf751be17658834888b0a90d52ed0aa9d86a42aeb68d7f5b931f4956036eb52 harness=1f7073aa28010a204603ddbd2c6ae75a008006f2354e4dfe8034c05993e79d81 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T215115Z-s21-interrupt-open unchanged saves since run 20261229T215115Z-s21-interrupt-open=True
    Protected continuity PASS. WhatIf s22-formation-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS e1ca6ec29922938c46fed07fa88a026b545637c4 3ad974e7aa02e75db73857930bb294def1753aac80fb248f1d6341aca36428a6
    Package PASS product=4bf751be17658834888b0a90d52ed0aa9d86a42aeb68d7f5b931f4956036eb52 harness=1f7073aa28010a204603ddbd2c6ae75a008006f2354e4dfe8034c05993e79d81 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T215115Z-s21-interrupt-open unchanged saves since run 20261229T215115Z-s21-interrupt-open=True
    Protected continuity PASS. WhatIf s22-formation-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T221004Z-s16-teleport-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261229T221234Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s22-2

Gate (`c020373`): RESULT total=922 passed=922 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS c0203730210d7deb9d9d0274bed715f4ddeaca6a a903a95682a6b5e4a47c544190dc30d0ceb3cf3fe6c0e47896b068f744b67c02
    Package PASS product=8d8602a7317227c0a2a89755991bfa104c23427ff66aeb16ed375295f61a72b7 harness=d04857f9d7d975af7e7482b47542334b01b940f01bc49ed00904fefe8094d726 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T222735Z-s17-disable-open unchanged saves since run 20261229T222735Z-s17-disable-open=True
    Protected continuity PASS. WhatIf s22-formation-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS c0203730210d7deb9d9d0274bed715f4ddeaca6a a903a95682a6b5e4a47c544190dc30d0ceb3cf3fe6c0e47896b068f744b67c02
    Package PASS product=8d8602a7317227c0a2a89755991bfa104c23427ff66aeb16ed375295f61a72b7 harness=d04857f9d7d975af7e7482b47542334b01b940f01bc49ed00904fefe8094d726 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T222735Z-s17-disable-open unchanged saves since run 20261229T222735Z-s17-disable-open=True
    Protected continuity PASS. WhatIf s22-formation-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T223924Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s22-3

Gate (`9e45f15`): RESULT total=922 passed=922 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 9e45f151bdf71ba9b8fb39fb1a688ab7b5b9b27d b10102eee1a16fd76b71a81d772ef44a53679ddcd8a14c00d1d71a80f7b4c97a
    Package PASS product=8d8602a7317227c0a2a89755991bfa104c23427ff66aeb16ed375295f61a72b7 harness=bb2ed6a53ff11402f08cb24b795a041dfa77126bbad76177f6c363cceeacc263 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T223924Z-s22-formation-open unchanged saves since run 20261229T223924Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s22-formation-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 9e45f151bdf71ba9b8fb39fb1a688ab7b5b9b27d b10102eee1a16fd76b71a81d772ef44a53679ddcd8a14c00d1d71a80f7b4c97a
    Package PASS product=8d8602a7317227c0a2a89755991bfa104c23427ff66aeb16ed375295f61a72b7 harness=bb2ed6a53ff11402f08cb24b795a041dfa77126bbad76177f6c363cceeacc263 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T223924Z-s22-formation-open unchanged saves since run 20261229T223924Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s22-formation-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T225313Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s22-4

Gate (`7762fdc`): RESULT total=923 passed=923 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 7762fdc48a36ae8117d95e0c0a5498ad6d302f8b 92ef09d2a9fe6fa2401b5facd90bf2e927996f54dfb0e4e3872e2fe08abbafd6
    Package PASS product=c899be08a9a7d297e2565932ec64fa0877edee582855fd07c3220e468712c705 harness=bb2ed6a53ff11402f08cb24b795a041dfa77126bbad76177f6c363cceeacc263 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T225313Z-s22-formation-open unchanged saves since run 20261229T225313Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s22-formation-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 7762fdc48a36ae8117d95e0c0a5498ad6d302f8b 92ef09d2a9fe6fa2401b5facd90bf2e927996f54dfb0e4e3872e2fe08abbafd6
    Package PASS product=c899be08a9a7d297e2565932ec64fa0877edee582855fd07c3220e468712c705 harness=bb2ed6a53ff11402f08cb24b795a041dfa77126bbad76177f6c363cceeacc263 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T225313Z-s22-formation-open unchanged saves since run 20261229T225313Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s22-formation-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T232942Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s22-4base

Gate (`24bbb26`): RESULT total=921 passed=921 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 24bbb265ac969444de21e6b41c0806613edae9ce bc6fe076c4ae3e8b8714cef5270b45392b1fd361a0dc56920f814aae23a2e91f
    Package PASS product=1993b192845fd04a09333a2934e33d01a1349f34a7dcdab815dcd02248e29a17 harness=96be60bac0872df31bb98eb3c095e375ec77979f51c07feac77da679325d96a2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T234023Z-s16-passage-turn-off unchanged saves since run 20261229T234023Z-s16-passage-turn-off=True
    Protected continuity PASS. WhatIf s09-destinations-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 24bbb265ac969444de21e6b41c0806613edae9ce bc6fe076c4ae3e8b8714cef5270b45392b1fd361a0dc56920f814aae23a2e91f
    Package PASS product=1993b192845fd04a09333a2934e33d01a1349f34a7dcdab815dcd02248e29a17 harness=96be60bac0872df31bb98eb3c095e375ec77979f51c07feac77da679325d96a2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T234023Z-s16-passage-turn-off unchanged saves since run 20261229T234023Z-s16-passage-turn-off=True
    Protected continuity PASS. WhatIf s09-destinations-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

## s22-5

Gate (`6ca1688`): RESULT total=923 passed=923 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 6ca1688dcbde549545a3bc10da83717a8093c16e 9e13964b5f69baa687da7f079450f8d4487a5e2d4f81951fc9a0edea1c582ef2
    Package PASS product=c899be08a9a7d297e2565932ec64fa0877edee582855fd07c3220e468712c705 harness=9a282e0ba56f49990b006e4f62c99687c04eced976d0243349977b7fb6465dba manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T235129Z-s16-passage-turn-off unchanged saves since run 20261229T235129Z-s16-passage-turn-off=True
    Protected continuity PASS. WhatIf s22-formation-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 6ca1688dcbde549545a3bc10da83717a8093c16e 9e13964b5f69baa687da7f079450f8d4487a5e2d4f81951fc9a0edea1c582ef2
    Package PASS product=c899be08a9a7d297e2565932ec64fa0877edee582855fd07c3220e468712c705 harness=9a282e0ba56f49990b006e4f62c99687c04eced976d0243349977b7fb6465dba manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T235129Z-s16-passage-turn-off unchanged saves since run 20261229T235129Z-s16-passage-turn-off=True
    Protected continuity PASS. WhatIf s22-formation-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T000354Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s22-6

Gate (`06600c7`): RESULT total=923 passed=923 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 06600c7f674ed9a8d4a278eebd4e615e215804fe 86ee368eb6e1a471b74c79f4b0a040a9e8f93f1826f84894d29bd2c4c46ccfba
    Package PASS product=2252dfaa93e8c9fc37e349f9e3a7c7d918ec013671d46c313b3a0ce789508b6e harness=9a282e0ba56f49990b006e4f62c99687c04eced976d0243349977b7fb6465dba manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T000354Z-s22-formation-open unchanged saves since run 20261230T000354Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s22-formation-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 06600c7f674ed9a8d4a278eebd4e615e215804fe 86ee368eb6e1a471b74c79f4b0a040a9e8f93f1826f84894d29bd2c4c46ccfba
    Package PASS product=2252dfaa93e8c9fc37e349f9e3a7c7d918ec013671d46c313b3a0ce789508b6e harness=9a282e0ba56f49990b006e4f62c99687c04eced976d0243349977b7fb6465dba manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T000354Z-s22-formation-open unchanged saves since run 20261230T000354Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s22-formation-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T004130Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`
