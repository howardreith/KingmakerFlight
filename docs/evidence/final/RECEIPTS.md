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
