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
