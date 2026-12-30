# Sprint 28 · block receipts

Sanitized from each block's private outputs: the exact-commit `scripts/Test.ps1` gate result lines, the protected no-launch preflight (`Test-NativePreflight.ps1 -WhatIf`) on Flight alone and with Call of the Wild, and the provider identity each guarded Call of the Wild run recorded. Private paths are removed.

## s28-1

Gate (`3298924`): RESULT total=956 passed=956 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=121 passed=121 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 329892498877f8db00b884403bcf49aad0356c17 a4514a1817ed5af4a74e696d740258d41e79fe7ee7cfbc0783552109124f3ff5
    Package PASS product=64a0ee590975e0d154b4622fa309e97bfe74972fc041828ad7d7c3b7448fddca harness=ca37684eac02e329e609a9bbbcda1552b4e3692bbc9e982efcc25ab8e6db69ff manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T162350Z-s27-observe-open unchanged saves since run 20261230T162350Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 329892498877f8db00b884403bcf49aad0356c17 a4514a1817ed5af4a74e696d740258d41e79fe7ee7cfbc0783552109124f3ff5
    Package PASS product=64a0ee590975e0d154b4622fa309e97bfe74972fc041828ad7d7c3b7448fddca harness=ca37684eac02e329e609a9bbbcda1552b4e3692bbc9e982efcc25ab8e6db69ff manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T162350Z-s27-observe-open unchanged saves since run 20261230T162350Z-s27-observe-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

## s28-2

Gate (`21d35b6`): RESULT total=956 passed=956 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=121 passed=121 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 21d35b6c3dcbac8ad38cb1436fa2554d923be6ac 8b0f1ad5ac88b47ac447fccf3e5791f40b569e8a090d350f9817b0aae1608c0b
    Package PASS product=64a0ee590975e0d154b4622fa309e97bfe74972fc041828ad7d7c3b7448fddca harness=d23cdb41673aee0f93e2c8c4e41c27988ad136688e0e056fc8a107fd0345043d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T164246Z-s28-pilot-open unchanged saves since run 20261230T164246Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 21d35b6c3dcbac8ad38cb1436fa2554d923be6ac 8b0f1ad5ac88b47ac447fccf3e5791f40b569e8a090d350f9817b0aae1608c0b
    Package PASS product=64a0ee590975e0d154b4622fa309e97bfe74972fc041828ad7d7c3b7448fddca harness=d23cdb41673aee0f93e2c8c4e41c27988ad136688e0e056fc8a107fd0345043d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T164246Z-s28-pilot-open unchanged saves since run 20261230T164246Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

## s28-3

Gate (`34aedd4`): RESULT total=956 passed=956 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=121 passed=121 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 34aedd438c2c0a661786da7c266ef1dca1b21a3a 6eb86f2d9e4aa318bc74f9e340920f636d84801d214c23d7dc27ea6807ed20d4
    Package PASS product=76058e3a9d1cc91aac3a0e5c1d13b7ccb9e2499521687e5e38d2096bb9dbc4a0 harness=87a221a581673a111c98c3d8e7e9c074103e3c5e167046ecc8825e4c42d1cf85 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T165057Z-s28-pilot-open unchanged saves since run 20261230T165057Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 34aedd438c2c0a661786da7c266ef1dca1b21a3a 6eb86f2d9e4aa318bc74f9e340920f636d84801d214c23d7dc27ea6807ed20d4
    Package PASS product=76058e3a9d1cc91aac3a0e5c1d13b7ccb9e2499521687e5e38d2096bb9dbc4a0 harness=87a221a581673a111c98c3d8e7e9c074103e3c5e167046ecc8825e4c42d1cf85 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T165057Z-s28-pilot-open unchanged saves since run 20261230T165057Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

## s28-4

Gate (`b1c9a3e`): RESULT total=957 passed=957 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=121 passed=121 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS b1c9a3ea1c3af7ce926d9de2e2de1c42f6fcc5ed ff55b30993539dc2c99ac91cbfd948607a3c55d0708491fa1ce22a337561fedb
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=937ee609dc5240d1d702432a669056a794da22fd57bf955319b424f1d3d0a914 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T170340Z-s28-pilot-open unchanged saves since run 20261230T170340Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS b1c9a3ea1c3af7ce926d9de2e2de1c42f6fcc5ed ff55b30993539dc2c99ac91cbfd948607a3c55d0708491fa1ce22a337561fedb
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=937ee609dc5240d1d702432a669056a794da22fd57bf955319b424f1d3d0a914 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T170340Z-s28-pilot-open unchanged saves since run 20261230T170340Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

## s28-5

Gate (`f9bbfc8`): RESULT total=957 passed=957 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=121 passed=121 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS f9bbfc8a06a4536deef15a5f28f2454dec275dfd 81632040b9281de11e39bebf84431a97130e9e566f89fa79046b7a88bf2bb2fe
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T171721Z-s28-pilot-open unchanged saves since run 20261230T171721Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS f9bbfc8a06a4536deef15a5f28f2454dec275dfd 81632040b9281de11e39bebf84431a97130e9e566f89fa79046b7a88bf2bb2fe
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T171721Z-s28-pilot-open unchanged saves since run 20261230T171721Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

## s28-6

Gate (`f9bbfc8`): RESULT total=957 passed=957 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=121 passed=121 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS f9bbfc8a06a4536deef15a5f28f2454dec275dfd a774d81276c9d3a1dc78de2d6bc127791dddd3947b8e312ca297409847b7d89c
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T172452Z-s28-pilot-open unchanged saves since run 20261230T172452Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS f9bbfc8a06a4536deef15a5f28f2454dec275dfd a774d81276c9d3a1dc78de2d6bc127791dddd3947b8e312ca297409847b7d89c
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T172452Z-s28-pilot-open unchanged saves since run 20261230T172452Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T173400Z-s28-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s28-7

Gate (`51cdfba`): RESULT total=957 passed=957 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 51cdfbaf4001ea32bd795c14ab19c2608f5f4f7a df08b0832c6af4f3f755e15abfc95436fc681ce65a23aaf3f458a87b80c022a1
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T173400Z-s28-pilot-open unchanged saves since run 20261230T173400Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 51cdfbaf4001ea32bd795c14ab19c2608f5f4f7a df08b0832c6af4f3f755e15abfc95436fc681ce65a23aaf3f458a87b80c022a1
    Package PASS product=91763a42d9d8eaae342aa8d05e35fb6b0704a4e9faafb81f32b50516d7c3fff2 harness=e74e3f3e74689056cb9462a54ba88b37c9980672199fedb85894555602f76e59 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T173400Z-s28-pilot-open unchanged saves since run 20261230T173400Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T174816Z-s28-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`
