# FINAL · block receipts

Sanitized from each block's private outputs: the exact-commit `scripts/Test.ps1` gate result lines, the protected no-launch preflight (`Test-NativePreflight.ps1 -WhatIf`) on Flight alone and with Call of the Wild, and the provider identity each guarded Call of the Wild run recorded. Private paths are removed.

## final-1

Gate (`94a3790`): RESULT total=957 passed=957 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 94a37907e928885bd1c75d3cab56dfd78389c547 89f8201285554084269ecb889af9747c4a3bca432ff6e1bae9df0a56ca1b6784
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T174816Z-s28-pilot-open unchanged saves since run 20261230T174816Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s19-combat-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 94a37907e928885bd1c75d3cab56dfd78389c547 89f8201285554084269ecb889af9747c4a3bca432ff6e1bae9df0a56ca1b6784
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T174816Z-s28-pilot-open unchanged saves since run 20261230T174816Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s19-combat-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T180531Z-s16-realtime-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T181210Z-s13-fly-descent-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T181748Z-s18-walk-owner-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T182906Z-s19-combat-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T184217Z-s19-combat-rt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T185056Z-s19-next-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T190013Z-s19-height-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T191434Z-s19-combat-spell-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T192726Z-s18-climb-checks-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T193207Z-s17-cost-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T193632Z-s15-direct-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T194128Z-r01-floor-guard`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T194629Z-s16-indoor`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T195041Z-s17-pad-passage`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T195612Z-s18-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T200400Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T200938Z-s21-interrupt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T201342Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T201748Z-s24-mass-ordinary-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T202104Z-s25-overland-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T202600Z-s26-dust-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T203135Z-s17-save-fight-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-2

Gate (`94a3790`): RESULT total=957 passed=957 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 94a37907e928885bd1c75d3cab56dfd78389c547 9ae30087ddcb67898361c75e13e1acce97dc194a49cf7ba51e0370a770b67d03
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T203135Z-s17-save-fight-write unchanged saves since run 20261230T203135Z-s17-save-fight-write=True
    Protected continuity PASS. WhatIf s17-save-fight-write [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 94a37907e928885bd1c75d3cab56dfd78389c547 9ae30087ddcb67898361c75e13e1acce97dc194a49cf7ba51e0370a770b67d03
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T203135Z-s17-save-fight-write unchanged saves since run 20261230T203135Z-s17-save-fight-write=True
    Protected continuity PASS. WhatIf s17-save-fight-write [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T203855Z-s17-save-fight-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T204033Z-s17-save-fight-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-3

Gate (`94a3790`): RESULT total=957 passed=957 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 94a37907e928885bd1c75d3cab56dfd78389c547 2497348df2967e6cb62f8a3f584d83d91014347ddaff3f33259cc2db09ea243e
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T212028Z-s28-pilot-open unchanged saves since run 20261230T212028Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s22-formation-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 94a37907e928885bd1c75d3cab56dfd78389c547 2497348df2967e6cb62f8a3f584d83d91014347ddaff3f33259cc2db09ea243e
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T212028Z-s28-pilot-open unchanged saves since run 20261230T212028Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s22-formation-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

## final-k2

Gate (`e63cf9a`): RESULT total=960 passed=960 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS e63cf9a956149f7d5f60505cb725a6bdf3a04b4b fcb65556f1d9fd8871c182f5f265ea76dba4bca47d2b8e710011beed069eca19
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=d21a3da656eb8701938d443ef4ab21bb82fa2cb5ad8e69cac65ce792866fa5fa manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T221943Z-s28-pilot-open unchanged saves since run 20261230T221943Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s15-direct-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS e63cf9a956149f7d5f60505cb725a6bdf3a04b4b fcb65556f1d9fd8871c182f5f265ea76dba4bca47d2b8e710011beed069eca19
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=d21a3da656eb8701938d443ef4ab21bb82fa2cb5ad8e69cac65ce792866fa5fa manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T221943Z-s28-pilot-open unchanged saves since run 20261230T221943Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s15-direct-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T223138Z-s15-direct-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T223657Z-s16-realtime-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T224238Z-s16-realtime-spell-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T224920Z-s13-fly-descent-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T225540Z-r01-floor-guard`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T230739Z-s19-combat-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T232056Z-s19-combat-rt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T232938Z-s19-next-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T233859Z-s19-height-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T234608Z-s18-climb-checks-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T235050Z-s17-cost-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T235533Z-s04-gamepad-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T000013Z-s18-walk-owner-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T000431Z-s16-indoor`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T001352Z-s20-passage`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T002301Z-s16-gather-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T002831Z-s26-dust-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T003403Z-s21-interrupt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T003759Z-s17-disable-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T004407Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T005019Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T005426Z-s24-mass-ordinary-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T005744Z-s25-overland-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T010113Z-s16-winghit-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T010519Z-s17-save-fight-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T010657Z-s17-save-fight-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T011013Z-s15-mass-pair-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T011159Z-s15-mass-pair-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-k3

Gate (`11a1f89`): RESULT total=960 passed=960 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 11a1f890eb3a43e756e3f40ceae1efa66c35c56d 113506399b0a6003604c45bcbc6980f658bf65420235454034a22dda9d6f609c
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=0694d5edd6ec4836c664c08ef62d0ba4afae9a3e1714caa6814effd8580bf7b5 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T011159Z-s15-mass-pair-read unchanged saves since run 20261231T011159Z-s15-mass-pair-read=True
    Protected continuity PASS. WhatIf s19-practice-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 11a1f890eb3a43e756e3f40ceae1efa66c35c56d 113506399b0a6003604c45bcbc6980f658bf65420235454034a22dda9d6f609c
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=0694d5edd6ec4836c664c08ef62d0ba4afae9a3e1714caa6814effd8580bf7b5 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T011159Z-s15-mass-pair-read unchanged saves since run 20261231T011159Z-s15-mass-pair-read=True
    Protected continuity PASS. WhatIf s19-practice-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T011957Z-r01-world-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T012758Z-s19-practice-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-k3b

Gate (`0091b8b`): RESULT total=960 passed=960 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 0091b8bd8697dae5afbfdf7d5e5c8c2d3d168126 2162f5ca8d8645285103ff814f4742862032945b73220e3e2260a7629c56ba64
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=c2008aeef1f5c61cbd358df8281cbf219f0a8eda25ebc1a09b03e7d8cc5d990e manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T012758Z-s19-practice-open unchanged saves since run 20261231T012758Z-s19-practice-open=True
    Protected continuity PASS. WhatIf s19-practice-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 0091b8bd8697dae5afbfdf7d5e5c8c2d3d168126 2162f5ca8d8645285103ff814f4742862032945b73220e3e2260a7629c56ba64
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=c2008aeef1f5c61cbd358df8281cbf219f0a8eda25ebc1a09b03e7d8cc5d990e manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T012758Z-s19-practice-open unchanged saves since run 20261231T012758Z-s19-practice-open=True
    Protected continuity PASS. WhatIf s19-practice-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T015109Z-r01-world-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T020632Z-s19-practice-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r1a

Gate (`922eeb8`): RESULT total=960 passed=960 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 922eeb837392d6b2e100d57a773fbe43295eb5ce a7c75d49569f340439b890ddb55730070db020865d2a9961e8d9dad5abf99317
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=8d2d3bbefd45a76938916c8115f38400e153a70a28e328f9550e61da038c084e manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T020632Z-s19-practice-open unchanged saves since run 20261231T020632Z-s19-practice-open=True
    Protected continuity PASS. WhatIf final-confirm-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 922eeb837392d6b2e100d57a773fbe43295eb5ce a7c75d49569f340439b890ddb55730070db020865d2a9961e8d9dad5abf99317
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=8d2d3bbefd45a76938916c8115f38400e153a70a28e328f9550e61da038c084e manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T020632Z-s19-practice-open unchanged saves since run 20261231T020632Z-s19-practice-open=True
    Protected continuity PASS. WhatIf final-confirm-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T031419Z-final-confirm-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T031731Z-final-lock-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r1b

Gate (`f694f5c`): RESULT total=960 passed=960 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS f694f5c951994368734c775203816af85c53af00 ce50acabfff34c51959908142c156554ce7ca5675e8e540b44329efbd8842d14
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=db5f852f0f9ae25bff75f0b7869d44e42998372c3a47dc5ecac20f0f1f122297 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T031731Z-final-lock-open unchanged saves since run 20261231T031731Z-final-lock-open=True
    Protected continuity PASS. WhatIf final-confirm-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS f694f5c951994368734c775203816af85c53af00 ce50acabfff34c51959908142c156554ce7ca5675e8e540b44329efbd8842d14
    Package PASS product=b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 harness=db5f852f0f9ae25bff75f0b7869d44e42998372c3a47dc5ecac20f0f1f122297 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T031731Z-final-lock-open unchanged saves since run 20261231T031731Z-final-lock-open=True
    Protected continuity PASS. WhatIf final-confirm-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T034401Z-final-confirm-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T034743Z-final-lock-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r1c

Gate (`94dda59`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 94dda590139320b40ded10dbcc4da7301bb59600 5c1d7326ca72736cc0c574ffa48e977802fb083995d03854bb7577ba5d3f22d7
    Package PASS product=81c543fb8567c1c30858f734ffae37f88371f7e80280136d79bc55f59a71eb88 harness=db5f852f0f9ae25bff75f0b7869d44e42998372c3a47dc5ecac20f0f1f122297 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T034743Z-final-lock-open unchanged saves since run 20261231T034743Z-final-lock-open=True
    Protected continuity PASS. WhatIf final-confirm-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 94dda590139320b40ded10dbcc4da7301bb59600 5c1d7326ca72736cc0c574ffa48e977802fb083995d03854bb7577ba5d3f22d7
    Package PASS product=81c543fb8567c1c30858f734ffae37f88371f7e80280136d79bc55f59a71eb88 harness=db5f852f0f9ae25bff75f0b7869d44e42998372c3a47dc5ecac20f0f1f122297 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T034743Z-final-lock-open unchanged saves since run 20261231T034743Z-final-lock-open=True
    Protected continuity PASS. WhatIf final-confirm-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T035645Z-final-confirm-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r1d

Gate (`58304fb`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 58304fbc624bffe8dffe7a20c68fb79369acadec 6d319dfd1d3a1e3594e9c4144189fb950993cc532ffe221dcffce59d79db29cf
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=db5f852f0f9ae25bff75f0b7869d44e42998372c3a47dc5ecac20f0f1f122297 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T035645Z-final-confirm-open unchanged saves since run 20261231T035645Z-final-confirm-open=True
    Protected continuity PASS. WhatIf final-confirm-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 58304fbc624bffe8dffe7a20c68fb79369acadec 6d319dfd1d3a1e3594e9c4144189fb950993cc532ffe221dcffce59d79db29cf
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=db5f852f0f9ae25bff75f0b7869d44e42998372c3a47dc5ecac20f0f1f122297 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T035645Z-final-confirm-open unchanged saves since run 20261231T035645Z-final-confirm-open=True
    Protected continuity PASS. WhatIf final-confirm-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T040653Z-final-confirm-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T041034Z-final-lock-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r2

Gate (`3ed9ca9`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 3ed9ca9b8d195cea5bf6d6c18da77dc7e89b8288 082b50d146ba65ebd6361e96eb161dcdefe719ce8febde90c3faf03ef297919f
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=ef48fc02c8e499045f68a79db2f9a6c521232e2a397a84030a256d86d849b724 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T041034Z-final-lock-open unchanged saves since run 20261231T041034Z-final-lock-open=True
    Protected continuity PASS. WhatIf s17-cost-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 3ed9ca9b8d195cea5bf6d6c18da77dc7e89b8288 082b50d146ba65ebd6361e96eb161dcdefe719ce8febde90c3faf03ef297919f
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=ef48fc02c8e499045f68a79db2f9a6c521232e2a397a84030a256d86d849b724 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T041034Z-final-lock-open unchanged saves since run 20261231T041034Z-final-lock-open=True
    Protected continuity PASS. WhatIf s17-cost-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T042045Z-final-confirm-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T042427Z-final-lock-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T042824Z-s15-direct-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T043343Z-s16-realtime-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T043934Z-s16-realtime-spell-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T044625Z-s13-fly-descent-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T045248Z-r01-floor-guard`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T050452Z-s19-combat-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T051806Z-s19-combat-rt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T053122Z-s19-combat-spell-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T054638Z-s19-next-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T055558Z-s19-height-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T060724Z-s19-practice-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T061852Z-r01-world-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T063008Z-s18-climb-checks-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T063509Z-s17-cost-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T064006Z-s04-gamepad-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T064442Z-s18-walk-owner-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T064905Z-s16-indoor`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T065813Z-s20-passage`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T070704Z-s16-gather-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T071231Z-s26-dust-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T071739Z-s21-interrupt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T072135Z-s17-disable-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T072743Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T073533Z-s18-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T074106Z-s17-pad-passage`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T074503Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T074906Z-s24-mass-ordinary-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T075223Z-s25-overland-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T075553Z-s16-winghit-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T075924Z-s02-movement-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T080333Z-s16-orders-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T080911Z-s16-passage-turn`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T081439Z-s15-turn-wings-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T081759Z-r01-throne-crossing`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T082106Z-s09-pad-edges-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T082517Z-s09-pad-supersede-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T082822Z-s17-save-motion-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T083026Z-s20-save-walk-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T083450Z-s17-lifecycle`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T084023Z-s17-save-fight-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T084202Z-s17-save-fight-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T084517Z-s15-mass-pair-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T084702Z-s15-mass-pair-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T085047Z-s12-indoor-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T085155Z-s12-slots`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T085607Z-s12-indoor-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T085714Z-s12-absent-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T090027Z-s13-learn-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T090142Z-s13-learn-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T090445Z-s13-air-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T090607Z-s13-air-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T090857Z-s12-exit-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T091010Z-s12-exit-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T091116Z-s13-air-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T091238Z-s13-air-absent-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r2b

Gate (`abe095b`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS abe095b98e7b03842f986609a3a4b32699c36553 be6e01a5bedd2ccadbf418c84e864946100141de7beadc3d1b2766a0563fec55
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=ce6f359b596550506d64f9dfdb73e03f04816bfbf5a705fff9173c6b48439f7f manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Interrupted run 20261231T091400Z-s13-air-return-read recovered: 6396312af1a03762279fc84a1215152193b01353c2e538e835168e61daec25b6
    Interrupted run 20261231T091353Z-s13-air-return-read recovered: 0a9b9c531344f753b57e28abd61b359d2eed91fd754e2759dc7b04b24736357a
    Interrupted run 20261231T091346Z-s13-air-return-read recovered: cc92005cf59b6f782177f5632baccd7fec4652ef110d87a02ac39b5ea4bed0f9
    Interrupted run 20261231T091338Z-s13-air-return-read recovered: 10681ff76a3ae7e946df6c98f031dac8b9527c1d5b3f46ffd4edf2c8ade92578
    Protected inventory stable across both transaction checks. Prior run=20261231T091238Z-s13-air-absent-write unchanged saves since run 20261231T091238Z-s13-air-absent-write=True
    Protected continuity PASS. WhatIf s17-cost-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS abe095b98e7b03842f986609a3a4b32699c36553 be6e01a5bedd2ccadbf418c84e864946100141de7beadc3d1b2766a0563fec55
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=ce6f359b596550506d64f9dfdb73e03f04816bfbf5a705fff9173c6b48439f7f manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Interrupted run 20261231T091400Z-s13-air-return-read recovered: 6396312af1a03762279fc84a1215152193b01353c2e538e835168e61daec25b6
    Interrupted run 20261231T091353Z-s13-air-return-read recovered: 0a9b9c531344f753b57e28abd61b359d2eed91fd754e2759dc7b04b24736357a
    Interrupted run 20261231T091346Z-s13-air-return-read recovered: cc92005cf59b6f782177f5632baccd7fec4652ef110d87a02ac39b5ea4bed0f9
    Interrupted run 20261231T091338Z-s13-air-return-read recovered: 10681ff76a3ae7e946df6c98f031dac8b9527c1d5b3f46ffd4edf2c8ade92578
    Protected inventory stable across both transaction checks. Prior run=20261231T091238Z-s13-air-absent-write unchanged saves since run 20261231T091238Z-s13-air-absent-write=True
    Protected continuity PASS. WhatIf s17-cost-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T092858Z-s17-cost-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T093537Z-r01-world-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T094110Z-r01-throne-crossing`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T094330Z-s20-save-walk-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T094713Z-s12-indoor-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T094821Z-s12-absent-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T094928Z-s12-return-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T095226Z-s13-air-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T095350Z-s13-air-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T095646Z-s12-exit-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T095759Z-s12-exit-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T095904Z-s13-air-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T100028Z-s13-air-absent-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T100135Z-s13-air-return-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r2c

Gate (`cde5410`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS cde541003d130667112a30b7cb47e5b17f036bb4 982f7a610854aa7bb7655163f4e1a95d9ae43288865c9a353e29dd6c13b9c254
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=ed03299ba9067e7ec07165350a2b70b8508bd1507cf170719a02687fee8ee2db manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T100135Z-s13-air-return-read unchanged saves since run 20261231T100135Z-s13-air-return-read=True
    Protected continuity PASS. WhatIf r01-world-practice [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS cde541003d130667112a30b7cb47e5b17f036bb4 982f7a610854aa7bb7655163f4e1a95d9ae43288865c9a353e29dd6c13b9c254
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=ed03299ba9067e7ec07165350a2b70b8508bd1507cf170719a02687fee8ee2db manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T100135Z-s13-air-return-read unchanged saves since run 20261231T100135Z-s13-air-return-read=True
    Protected continuity PASS. WhatIf r01-world-practice [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T102324Z-r01-world-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T103403Z-s20-save-walk-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T103524Z-s20-save-walk-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r2d

Gate (`a2b7708`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS a2b77088c2c8d5706e7ff36a079b5a98703427e6 1438580b2786734a7a56a9901b04ae082fad040bf2ab07843b56604b50ec64af
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=2f7c34f4c042960f491fdb4e74c5c4b04283ad32f7377768e87728926ea589e7 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T103524Z-s20-save-walk-read unchanged saves since run 20261231T103524Z-s20-save-walk-read=True
    Protected continuity PASS. WhatIf s20-save-walk-write [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS a2b77088c2c8d5706e7ff36a079b5a98703427e6 1438580b2786734a7a56a9901b04ae082fad040bf2ab07843b56604b50ec64af
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=2f7c34f4c042960f491fdb4e74c5c4b04283ad32f7377768e87728926ea589e7 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T103524Z-s20-save-walk-read unchanged saves since run 20261231T103524Z-s20-save-walk-read=True
    Protected continuity PASS. WhatIf s20-save-walk-write [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T105517Z-s20-save-walk-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T105639Z-s20-save-walk-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T110602Z-r01-world-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T111624Z-s19-practice-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r2e

Gate (`d132b71`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS d132b716bf5aac9df5ea190b21db77e8ee66af67 3dfa73d97a24cc61694d03085442018c454bceada6b127511339084a0404f41d
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=4af2f3ff20248db105e0f23f68e55aa3e6a8e75a7b8cc1ecfcd987d60c5ccc8a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T111624Z-s19-practice-open unchanged saves since run 20261231T111624Z-s19-practice-open=True
    Protected continuity PASS. WhatIf s19-practice-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS d132b716bf5aac9df5ea190b21db77e8ee66af67 3dfa73d97a24cc61694d03085442018c454bceada6b127511339084a0404f41d
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=4af2f3ff20248db105e0f23f68e55aa3e6a8e75a7b8cc1ecfcd987d60c5ccc8a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T111624Z-s19-practice-open unchanged saves since run 20261231T111624Z-s19-practice-open=True
    Protected continuity PASS. WhatIf s19-practice-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T113759Z-r01-world-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T115322Z-s19-practice-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-k3d

Gate (`959b8d0`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 959b8d0fa9f43807d7ab2ee8c414df19085dbea7 743984e6aa3f820ab68e5389ebb3f5b34fa9b11a04838585e6fe99fd1fddac91
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=4af2f3ff20248db105e0f23f68e55aa3e6a8e75a7b8cc1ecfcd987d60c5ccc8a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T115322Z-s19-practice-open unchanged saves since run 20261231T115322Z-s19-practice-open=True
    Protected continuity PASS. WhatIf s13-air-write [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 959b8d0fa9f43807d7ab2ee8c414df19085dbea7 743984e6aa3f820ab68e5389ebb3f5b34fa9b11a04838585e6fe99fd1fddac91
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=4af2f3ff20248db105e0f23f68e55aa3e6a8e75a7b8cc1ecfcd987d60c5ccc8a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T115322Z-s19-practice-open unchanged saves since run 20261231T115322Z-s19-practice-open=True
    Protected continuity PASS. WhatIf s13-air-write [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T122152Z-s13-air-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T122313Z-s13-air-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r3a

Gate (`67ed4c9`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 67ed4c9b9932b7f6f3043c53d7c469533ce4cda8 aab183f4deeb68e94eab9ffcae8c0ff482feb0bf004408dadfaa38ab448f6be3
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=94f21d846c0fbd89d0ea17afde5159f2c93407e6f257f45c627a6f90c803882a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T122313Z-s13-air-practice unchanged saves since run 20261231T122313Z-s13-air-practice=True
    Protected continuity PASS. WhatIf final-confirm-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 67ed4c9b9932b7f6f3043c53d7c469533ce4cda8 aab183f4deeb68e94eab9ffcae8c0ff482feb0bf004408dadfaa38ab448f6be3
    Package PASS product=8adb27a0b202d236f883f03088af16c22e12dd5e4c5b767e0b234db0a631afc8 harness=94f21d846c0fbd89d0ea17afde5159f2c93407e6f257f45c627a6f90c803882a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T122313Z-s13-air-practice unchanged saves since run 20261231T122313Z-s13-air-practice=True
    Protected continuity PASS. WhatIf final-confirm-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T124300Z-final-confirm-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r3b

Gate (`e1ee6e8`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS e1ee6e88b433472ecb5ed922aa0321facf5a370b fd5379a8e6bd3289da2cec9a7b3782d6eb935921a99de0daad770bd4f974fbcc
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=94f21d846c0fbd89d0ea17afde5159f2c93407e6f257f45c627a6f90c803882a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T124300Z-final-confirm-open unchanged saves since run 20261231T124300Z-final-confirm-open=True
    Protected continuity PASS. WhatIf final-confirm-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS e1ee6e88b433472ecb5ed922aa0321facf5a370b fd5379a8e6bd3289da2cec9a7b3782d6eb935921a99de0daad770bd4f974fbcc
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=94f21d846c0fbd89d0ea17afde5159f2c93407e6f257f45c627a6f90c803882a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T124300Z-final-confirm-open unchanged saves since run 20261231T124300Z-final-confirm-open=True
    Protected continuity PASS. WhatIf final-confirm-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T125437Z-final-confirm-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T125900Z-final-lock-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-k3e

Gate (`e1ee6e8`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS e1ee6e88b433472ecb5ed922aa0321facf5a370b 965e2577b317404864f5b7889b70b3c274723a33f831ddedc743defe25dfb3be
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=94f21d846c0fbd89d0ea17afde5159f2c93407e6f257f45c627a6f90c803882a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T125900Z-final-lock-open unchanged saves since run 20261231T125900Z-final-lock-open=True
    Protected continuity PASS. WhatIf s19-practice-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS e1ee6e88b433472ecb5ed922aa0321facf5a370b 965e2577b317404864f5b7889b70b3c274723a33f831ddedc743defe25dfb3be
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=94f21d846c0fbd89d0ea17afde5159f2c93407e6f257f45c627a6f90c803882a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T125900Z-final-lock-open unchanged saves since run 20261231T125900Z-final-lock-open=True
    Protected continuity PASS. WhatIf s19-practice-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T131426Z-r01-world-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T132948Z-s19-practice-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T134334Z-s13-air-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T134457Z-s13-air-practice`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r4

Gate (`2436054`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 2436054c45ab1b7c420dd0cf0a02b5afd26dac35 04b6630594a38f4336abcbc8ed16ef3d2c3000851dfce3750f83e7de2937fd87
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=98bb643e05bf9599aec284808f37d78ef2487637c1ee1bb7f35564dab4ab3529 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T134457Z-s13-air-practice unchanged saves since run 20261231T134457Z-s13-air-practice=True
    Protected continuity PASS. WhatIf s17-cost-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 2436054c45ab1b7c420dd0cf0a02b5afd26dac35 04b6630594a38f4336abcbc8ed16ef3d2c3000851dfce3750f83e7de2937fd87
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=98bb643e05bf9599aec284808f37d78ef2487637c1ee1bb7f35564dab4ab3529 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T134457Z-s13-air-practice unchanged saves since run 20261231T134457Z-s13-air-practice=True
    Protected continuity PASS. WhatIf s17-cost-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T143626Z-s15-direct-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T144120Z-r01-floor-guard`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T144636Z-s16-realtime-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T145223Z-s16-realtime-spell-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T150446Z-s19-combat-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T151753Z-s19-combat-rt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T152628Z-s19-next-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T153617Z-s19-height-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T154322Z-s16-orders-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T154811Z-s15-turn-wings-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T155227Z-s16-winghit-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T155711Z-s18-climb-checks-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T160246Z-s04-gamepad-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T160745Z-s09-pad-edges-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T161157Z-s09-pad-supersede-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T161805Z-s22-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T162344Z-s21-interrupt-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T163228Z-s20-passage`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T164229Z-s16-passage-turn`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T164711Z-s02-movement-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T165210Z-s26-dust-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T165739Z-s16-gather-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T170339Z-s13-fly-descent-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T170948Z-s17-disable-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T171346Z-s24-mass-ordinary-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T171704Z-s25-overland-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T172052Z-s17-cost-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T172403Z-s17-save-motion-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T174121Z-s20-save-walk-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T174241Z-s20-save-walk-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T174347Z-s17-save-fight-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T174523Z-s17-save-fight-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T174625Z-s15-mass-pair-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T174810Z-s15-mass-pair-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T174920Z-s13-learn-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T175034Z-s13-learn-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T175141Z-s13-air-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T175303Z-s13-air-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T175420Z-s12-exit-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T175533Z-s12-exit-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T175641Z-s12-indoor-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T175747Z-s12-slots`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T180005Z-s12-indoor-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T180113Z-s12-absent-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T180219Z-s12-return-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T180322Z-s13-air-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T180444Z-s13-air-absent-write`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T180550Z-s13-air-return-read`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r4b

Gate (`2436054`): RESULT total=961 passed=961 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 2436054c45ab1b7c420dd0cf0a02b5afd26dac35 270a565e7dc1cef751e28cee3b53ea96b366432e7434a79ac719a466db285910
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=98bb643e05bf9599aec284808f37d78ef2487637c1ee1bb7f35564dab4ab3529 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T180550Z-s13-air-return-read unchanged saves since run 20261231T180550Z-s13-air-return-read=True
    Protected continuity PASS. WhatIf s19-combat-spell-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 2436054c45ab1b7c420dd0cf0a02b5afd26dac35 270a565e7dc1cef751e28cee3b53ea96b366432e7434a79ac719a466db285910
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=98bb643e05bf9599aec284808f37d78ef2487637c1ee1bb7f35564dab4ab3529 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T180550Z-s13-air-return-read unchanged saves since run 20261231T180550Z-s13-air-return-read=True
    Protected continuity PASS. WhatIf s19-combat-spell-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T181403Z-r01-throne-crossing`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T182501Z-s19-combat-spell-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T183700Z-s18-walk-owner-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T184237Z-s18-formation-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T184900Z-s16-indoor`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T185304Z-s17-pad-passage`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T185700Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261231T190242Z-s17-lifecycle`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## final-r4c

Gate (`25db071`): RESULT total=965 passed=965 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=123 passed=123 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 25db07120e9f2698a8decf453f4706e4ae08cab7 09f605c6bb9a1fd8eec890c8989e6b5e175c9ba365085de514af4e35e79f5e27
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=3a137c504f458377abf26befcdfd85eef4664c825b00cff150b044073b2c1a4a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T190242Z-s17-lifecycle unchanged saves since run 20261231T190242Z-s17-lifecycle=True
    Protected continuity PASS. WhatIf s16-orders-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 25db07120e9f2698a8decf453f4706e4ae08cab7 09f605c6bb9a1fd8eec890c8989e6b5e175c9ba365085de514af4e35e79f5e27
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=3a137c504f458377abf26befcdfd85eef4664c825b00cff150b044073b2c1a4a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261231T190242Z-s17-lifecycle unchanged saves since run 20261231T190242Z-s17-lifecycle=True
    Protected continuity PASS. WhatIf s16-orders-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261231T193043Z-s16-orders-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## The no-result launch `20261231T003209Z-s21-interrupt-open`

From its own guarded run summary (private paths and the process ID removed). It was the `final-k2` block's first launch of
`s21-interrupt-open` on Flight alone. The batch relaunched it once under the existing no-result launch rule as `20261231T003231Z`,
whose result is in `records/`. The original failure is kept.

    commit e63cf9a956149f7d5f60505cb725a6bdf3a04b4b (clean), build commit the same
    dll sha256 b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5 (mvid a7077a10-7046-43c8-85a3-99373a5a9e53), harness sha256 d21a3da656eb8701938d443ef4ab21bb82fa2cb5ad8e69cac65ce792866fa5fa
    fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks sha256 4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7 (staged copy identical), third-party mods none
    exit: launched True, terminated False, exit code 0, no contention (finished 00:32:24Z)
    cause (player log): the game copy's steam_api64 plugin failed to load ("The specified module could not be found"), then System.DllNotFoundException: steam_api64 in SteamManager.Awake, before any mod loaded
    verdict: failed, outcome fail, problem "no runtime result", window input missing
    restoration: owner digest before = after (868cac4d6bbd860fe937cf116255315182c65ba478b9ddf3b273776e437ae566), leak False, no remaining differences, owner files written False, no owner snapshot, copy mods empty, copy parameters restored, no contention during restoration, clean, owner matches baseline
    profile saves after: the fixture only (Manual_1_FLIGHT_FIXTURE.zks)
    release: Flight lock released, reservation released

## The pre-launch refusals (`final-r2`, `final-r2b`)

Fourteen reader launches were refused by the guarded launcher before any game process started, each because its writer had failed and
left no writer receipt (`FlightSaveTrials.ps1`: the writer's receipt missing). Each left its own recovery record, sanitized here:

    phase inventory, launch recorded False, owner baseline recorded False, game copy verified unstaged True
    owner comparison: unmeasured (the launcher stopped before taking an owner baseline; it never reached a launch or the profile)

| Block | Reader | Refusals (run IDs, 31 December) |
|---|---|---|
| `final-r2` | `s12-return-read`, Flight alone | `085538Z`, `085545Z`, `085553Z`, `085600Z` |
| `final-r2` | `s12-return-read`, Call of the Wild | `085814Z`, `085821Z`, `085828Z`, `085835Z` |
| `final-r2` | `s13-air-return-read`, Call of the Wild | `091338Z`, `091346Z`, `091353Z`, `091400Z` |
| `final-r2b` | `s20-save-walk-read`, both stacks | `094323Z`, `094452Z` |

In `final-r2` the private batch tool counted a refusal as a failed launch and repeated it three more times, 7 s apart; from
`final-r2b` on it records a refusal once. The next guarded run of each block started normally (no lock or reservation held).

## Two blocks that stopped before any launch (operator errors)

- `final-r2c`, first start: the run worktree's checkout refused a mistyped commit; the block stopped before the gate, the preflight
  or any launch. It was restarted with `cde54100`.
- `final-r2d`, first start: the protected preflight was given the reader scenario, which needs a writer run ID, and stopped before
  any launch. It was restarted with the writer scenario.

## The practice recipe's no-launch part, run verbatim (31 December, after `final-k3e`)

The guarded sequence printed in PLAYTEST-CANDIDATE.md was run as written in the lab's run worktree at `e1ee6e88`, up to (not
including) any launch: `git status --porcelain` printed nothing after the checkout and again after the gate; the gate log
`gate-e1ee6e8.txt`, outside the checkout, ended "Gate passed."; and every preflight printed:

    Source PASS e1ee6e88b433472ecb5ed922aa0321facf5a370b
    Package PASS product=f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 harness=94f21d846c0fbd89d0ea17afde5159f2c93407e6f257f45c627a6f90c803882a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected continuity PASS. ... copy identity, loader baseline and immutable fixture verified. No game started.
    WhatIf PASS

for `r01-world-practice` and `s19-practice-open` on Flight alone and with Call of the Wild, `s13-air-write` on Flight alone, and
`s13-air-practice` with the rehearsal writer `20261231T133647Z-s13-air-write`. A second, accidental start of the same dry run was
stopped during its gate, before any preflight; it held no lock or reservation and left the worktree clean.
