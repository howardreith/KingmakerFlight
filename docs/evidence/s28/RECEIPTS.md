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

## s28-8

Gate (`c4b758b`): RESULT total=958 passed=958 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS c4b758b7358f2564a5fba9fd599cccc67ffb0d4a 69594a18a4cb20c363d539ee791a8f8dfaebe1a31761b8e9c36deddb22e704a5
    Package PASS product=fe31d7f1c51c73a52d0b68d79f7884887ac30ef716ed64c3bc38a4e19c9cd68e harness=69e46bb12bb5c2ed55f443b2db0b73899fc3bf7c4178791a1ce56d3bc3577904 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T204033Z-s17-save-fight-read unchanged saves since run 20261230T204033Z-s17-save-fight-read=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS c4b758b7358f2564a5fba9fd599cccc67ffb0d4a 69594a18a4cb20c363d539ee791a8f8dfaebe1a31761b8e9c36deddb22e704a5
    Package PASS product=fe31d7f1c51c73a52d0b68d79f7884887ac30ef716ed64c3bc38a4e19c9cd68e harness=69e46bb12bb5c2ed55f443b2db0b73899fc3bf7c4178791a1ce56d3bc3577904 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T204033Z-s17-save-fight-read unchanged saves since run 20261230T204033Z-s17-save-fight-read=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T204900Z-s28-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s28-9

Gate (`74b3b5f`): RESULT total=958 passed=958 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 74b3b5fcd1d60127d8a7403e07830c0a85f5a171 3d2f623da0aaabc9eaeedf80a0e49bba3e1dc1e8be97ef09debf7871232f2c6c
    Package PASS product=b27dde01500bb39ea0bddee6780bfac3dd020245462130757bc7c77bb6474223 harness=3b2aa273f7829624d3265704861074f5517f375e7f6a70e54cbb68bdd7ec726b manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T204900Z-s28-pilot-open unchanged saves since run 20261230T204900Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 74b3b5fcd1d60127d8a7403e07830c0a85f5a171 3d2f623da0aaabc9eaeedf80a0e49bba3e1dc1e8be97ef09debf7871232f2c6c
    Package PASS product=b27dde01500bb39ea0bddee6780bfac3dd020245462130757bc7c77bb6474223 harness=3b2aa273f7829624d3265704861074f5517f375e7f6a70e54cbb68bdd7ec726b manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T204900Z-s28-pilot-open unchanged saves since run 20261230T204900Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T210020Z-s28-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s28-10

Gate (`580d5bd`): RESULT total=958 passed=958 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 580d5bd7e7b23617fd0733d57accc4c19aec74e6 63fb479ebcc23f012bfc1a9502e4c1173b3b8a5dc197c234d90744ae24d521a5
    Package PASS product=b27dde01500bb39ea0bddee6780bfac3dd020245462130757bc7c77bb6474223 harness=649d588814cc08afd0bd56528a25ed4df1466d5bd006c2c7bda3e0ac87f4eddb manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T210020Z-s28-pilot-open unchanged saves since run 20261230T210020Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 580d5bd7e7b23617fd0733d57accc4c19aec74e6 63fb479ebcc23f012bfc1a9502e4c1173b3b8a5dc197c234d90744ae24d521a5
    Package PASS product=b27dde01500bb39ea0bddee6780bfac3dd020245462130757bc7c77bb6474223 harness=649d588814cc08afd0bd56528a25ed4df1466d5bd006c2c7bda3e0ac87f4eddb manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T210020Z-s28-pilot-open unchanged saves since run 20261230T210020Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T210954Z-s28-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s28-11

Gate (`d236886`): RESULT total=958 passed=958 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS d2368866981d51eb5964a8b95300abdd02c831ec c41f68a77b3169e1f70ce24064cea4bd5a503bcc0096dc55420c2053ea76632a
    Package PASS product=b27dde01500bb39ea0bddee6780bfac3dd020245462130757bc7c77bb6474223 harness=8c31daf1b01a0b663a4026c2dd3d237a6c8341392e2145a1da19edf63cf22ab4 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T210954Z-s28-pilot-open unchanged saves since run 20261230T210954Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS d2368866981d51eb5964a8b95300abdd02c831ec c41f68a77b3169e1f70ce24064cea4bd5a503bcc0096dc55420c2053ea76632a
    Package PASS product=b27dde01500bb39ea0bddee6780bfac3dd020245462130757bc7c77bb6474223 harness=8c31daf1b01a0b663a4026c2dd3d237a6c8341392e2145a1da19edf63cf22ab4 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T210954Z-s28-pilot-open unchanged saves since run 20261230T210954Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T212028Z-s28-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s28-12

Gate (`fdb98d4`): RESULT total=959 passed=959 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS fdb98d4fc2c2b7587b3d7fdc6e87276604640f51 0f488ac5812cdf128922674fb5d1e8de1ff0d3238e8c0461c124efbb143c5f23
    Package PASS product=85e27e43bd909231a2618f9261d5b2a3b86689e9ad5a5e67de7ae3a164b93836 harness=c6b93f3e8c649d7a061788540cf8b766beabce34ca9540e347084429037b9371 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T213420Z-s22-formation-open unchanged saves since run 20261230T213420Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS fdb98d4fc2c2b7587b3d7fdc6e87276604640f51 0f488ac5812cdf128922674fb5d1e8de1ff0d3238e8c0461c124efbb143c5f23
    Package PASS product=85e27e43bd909231a2618f9261d5b2a3b86689e9ad5a5e67de7ae3a164b93836 harness=c6b93f3e8c649d7a061788540cf8b766beabce34ca9540e347084429037b9371 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T213420Z-s22-formation-open unchanged saves since run 20261230T213420Z-s22-formation-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T215521Z-s28-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s28-13

Gate (`157a2b8`): RESULT total=959 passed=959 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=122 passed=122 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 157a2b87f6eb3a5af23f2a041508e9bd5c8a62c8 a5cd1e8c988ca423f3038c3bc3c3504a0ba0380199950ec0845bd8f84bb9181c
    Package PASS product=85e27e43bd909231a2618f9261d5b2a3b86689e9ad5a5e67de7ae3a164b93836 harness=d21a3da656eb8701938d443ef4ab21bb82fa2cb5ad8e69cac65ce792866fa5fa manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T215521Z-s28-pilot-open unchanged saves since run 20261230T215521Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 157a2b87f6eb3a5af23f2a041508e9bd5c8a62c8 a5cd1e8c988ca423f3038c3bc3c3504a0ba0380199950ec0845bd8f84bb9181c
    Package PASS product=85e27e43bd909231a2618f9261d5b2a3b86689e9ad5a5e67de7ae3a164b93836 harness=d21a3da656eb8701938d443ef4ab21bb82fa2cb5ad8e69cac65ce792866fa5fa manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T215521Z-s28-pilot-open unchanged saves since run 20261230T215521Z-s28-pilot-open=True
    Protected continuity PASS. WhatIf s28-pilot-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T221943Z-s28-pilot-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s28-8 · the no-result launch `20261230T204706Z-s28-pilot-open` (Flight alone)

From its own guarded run summary (private paths and the process ID removed). It was the block's first launch on Flight alone; the batch
relaunched once under the existing no-result launch rule, as `20261230T204729Z`, whose result is in `records/`. The original failure is kept.

    commit c4b758b7358f2564a5fba9fd599cccc67ffb0d4a (clean), build commit the same
    dll sha256 fe31d7f1c51c73a52d0b68d79f7884887ac30ef716ed64c3bc38a4e19c9cd68e, harness sha256 69e46bb12bb5c2ed55f443b2db0b73899fc3bf7c4178791a1ce56d3bc3577904
    fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks sha256 4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7 (staged copy identical), third-party mods none
    exit: launched True, terminated False, exit code 0, no contention (started 20:47:06Z, finished 20:47:22Z)
    verdict: failed, outcome fail, problem "no runtime result", window input missing
    restoration: owner digest before = after (868cac4d6bbd860fe937cf116255315182c65ba478b9ddf3b273776e437ae566), leak False, no remaining differences, owner files written False, no owner snapshot, copy mods empty, copy parameters restored, clean, owner matches baseline
    release: Flight lock released, reservation released
