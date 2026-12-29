# Sprint 21 · block receipts

Sanitized from each block's private outputs: the exact-commit `scripts/Test.ps1` gate result lines, the protected no-launch preflight (`Test-NativePreflight.ps1 -WhatIf`) on Flight alone and with Call of the Wild, and the provider identity each guarded Call of the Wild run recorded. Private paths are removed.

## s21-base

Gate (`09151d1`): RESULT total=916 passed=916 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 09151d1238799e2809effa764979f5f3fce386e2 db15ad668e4f6201e98d5f186c79a0dc9b8cfe154dbfbbe94270abe2a39ce970
    Package PASS product=04633b83720dd272f340f16621c9d546bea3642e1771fd3b30972ccd592ad56b harness=f07dd0bdfd4ce2730db33614a3cf1fde130f6b6709eddf0b8c0eecbd1b692397 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T200441Z-s16-gather-open unchanged saves since run 20261229T200441Z-s16-gather-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 09151d1238799e2809effa764979f5f3fce386e2 db15ad668e4f6201e98d5f186c79a0dc9b8cfe154dbfbbe94270abe2a39ce970
    Package PASS product=04633b83720dd272f340f16621c9d546bea3642e1771fd3b30972ccd592ad56b harness=f07dd0bdfd4ce2730db33614a3cf1fde130f6b6709eddf0b8c0eecbd1b692397 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T200441Z-s16-gather-open unchanged saves since run 20261229T200441Z-s16-gather-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

## s21-1

Gate (`203d023`): RESULT total=919 passed=919 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 203d023e45f344a16a75e446e1f7ab4525bfacec 20542b0b5d84418c7d383729308393698184ee749924100f9036284032fe0393
    Package PASS product=5eaedc7d1a2a57f1e00bd1794c75d96df57cfc5e8242b91665bd99f6415a9855 harness=f07dd0bdfd4ce2730db33614a3cf1fde130f6b6709eddf0b8c0eecbd1b692397 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T202358Z-s21-interrupt-open unchanged saves since run 20261229T202358Z-s21-interrupt-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 203d023e45f344a16a75e446e1f7ab4525bfacec 20542b0b5d84418c7d383729308393698184ee749924100f9036284032fe0393
    Package PASS product=5eaedc7d1a2a57f1e00bd1794c75d96df57cfc5e8242b91665bd99f6415a9855 harness=f07dd0bdfd4ce2730db33614a3cf1fde130f6b6709eddf0b8c0eecbd1b692397 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T202358Z-s21-interrupt-open unchanged saves since run 20261229T202358Z-s21-interrupt-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T203223Z-s21-interrupt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s21-2

Gate (`0c89baf`): RESULT total=919 passed=919 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 0c89baf5f7d54063e8445cabd60c794db8463218 39d803f59415f964dfab146ca9b931ce8f43622df14c7d7d74074d6c56a354d1
    Package PASS product=5eaedc7d1a2a57f1e00bd1794c75d96df57cfc5e8242b91665bd99f6415a9855 harness=4761354ba4f0daac6dbc801627364012f7550df846c42cd884d8336274f61b7d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T203223Z-s21-interrupt-open unchanged saves since run 20261229T203223Z-s21-interrupt-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 0c89baf5f7d54063e8445cabd60c794db8463218 39d803f59415f964dfab146ca9b931ce8f43622df14c7d7d74074d6c56a354d1
    Package PASS product=5eaedc7d1a2a57f1e00bd1794c75d96df57cfc5e8242b91665bd99f6415a9855 harness=4761354ba4f0daac6dbc801627364012f7550df846c42cd884d8336274f61b7d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T203223Z-s21-interrupt-open unchanged saves since run 20261229T203223Z-s21-interrupt-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T204302Z-s21-interrupt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261229T204447Z-s17-disable-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s21-3

Gate (`937434f`): RESULT total=919 passed=919 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 937434f72f1c932f15a0c2ddcb9773c65ed8c711 e7df8b68cf766b71c684e2485d4b2cd54d95f410401dce0fdc679b5ec2a62996
    Package PASS product=52e22568c2a2488736ad16cb97e7f221010a861ef5b46da63af91e84a759d021 harness=9685ea799ecb2ddd92f1e229fce920305c173ee1b77007dec835688a7a43bc0d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T204447Z-s17-disable-open unchanged saves since run 20261229T204447Z-s17-disable-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 937434f72f1c932f15a0c2ddcb9773c65ed8c711 e7df8b68cf766b71c684e2485d4b2cd54d95f410401dce0fdc679b5ec2a62996
    Package PASS product=52e22568c2a2488736ad16cb97e7f221010a861ef5b46da63af91e84a759d021 harness=9685ea799ecb2ddd92f1e229fce920305c173ee1b77007dec835688a7a43bc0d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T204447Z-s17-disable-open unchanged saves since run 20261229T204447Z-s17-disable-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T211542Z-s21-interrupt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261229T211725Z-s17-disable-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s21-4

Gate (`f0117e6`): RESULT total=920 passed=920 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS f0117e6a53df52db249a97f44d3c0e427d274491 3d027b06f6722541ea70a39a6293026d85b040ae68233ed0f703b7c758f1c106
    Package PASS product=4bf751be17658834888b0a90d52ed0aa9d86a42aeb68d7f5b931f4956036eb52 harness=96be60bac0872df31bb98eb3c095e375ec77979f51c07feac77da679325d96a2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T214011Z-s18-formation-open unchanged saves since run 20261229T214011Z-s18-formation-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS f0117e6a53df52db249a97f44d3c0e427d274491 3d027b06f6722541ea70a39a6293026d85b040ae68233ed0f703b7c758f1c106
    Package PASS product=4bf751be17658834888b0a90d52ed0aa9d86a42aeb68d7f5b931f4956036eb52 harness=96be60bac0872df31bb98eb3c095e375ec77979f51c07feac77da679325d96a2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T214011Z-s18-formation-open unchanged saves since run 20261229T214011Z-s18-formation-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T215115Z-s21-interrupt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s21-5

Gate (`d5df846`): RESULT total=921 passed=921 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS d5df846029e33d60c1d9987de2041d5c9be9b948 d4765a524df2a2400bb4d5d41d9089ff139899772d5b26aa1cae8b0d16b3a971
    Package PASS product=1993b192845fd04a09333a2934e33d01a1349f34a7dcdab815dcd02248e29a17 harness=96be60bac0872df31bb98eb3c095e375ec77979f51c07feac77da679325d96a2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T221234Z-s22-formation-open unchanged saves since run 20261229T221234Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS d5df846029e33d60c1d9987de2041d5c9be9b948 d4765a524df2a2400bb4d5d41d9089ff139899772d5b26aa1cae8b0d16b3a971
    Package PASS product=1993b192845fd04a09333a2934e33d01a1349f34a7dcdab815dcd02248e29a17 harness=96be60bac0872df31bb98eb3c095e375ec77979f51c07feac77da679325d96a2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261229T221234Z-s22-formation-open unchanged saves since run 20261229T221234Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s21-interrupt-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261229T222541Z-s21-interrupt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261229T222735Z-s17-disable-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`
