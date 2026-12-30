# Sprint 25 · block receipts

Sanitized from each block's private outputs: the exact-commit `scripts/Test.ps1` gate result lines, the protected no-launch preflight (`Test-NativePreflight.ps1 -WhatIf`) on Flight alone and with Call of the Wild, and the provider identity each guarded Call of the Wild run recorded. Private paths are removed.

## s25-0

Gate (`2d337de`): RESULT total=940 passed=940 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=117 passed=117 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 2d337de3ab01aed8bfb58569ce4adb4661ea35ce 00479893362afad051151390ceb89850fa503b8f09ecefe5647fb582940ce9b3
    Package PASS product=b9413a51f5b7a42b62e8311eaf67c5d15ab48867c52389aa58eb9b70e7c90600 harness=2c2b50492567e4cc4298059d628543023e3f7bc469a17fb23b7547e51d14461b manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T081211Z-r01-floor-guard unchanged saves since run 20261230T081211Z-r01-floor-guard=True
    Protected continuity PASS. WhatIf s13-spell-inventory [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 2d337de3ab01aed8bfb58569ce4adb4661ea35ce 00479893362afad051151390ceb89850fa503b8f09ecefe5647fb582940ce9b3
    Package PASS product=b9413a51f5b7a42b62e8311eaf67c5d15ab48867c52389aa58eb9b70e7c90600 harness=2c2b50492567e4cc4298059d628543023e3f7bc469a17fb23b7547e51d14461b manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T081211Z-r01-floor-guard unchanged saves since run 20261230T081211Z-r01-floor-guard=True
    Protected continuity PASS. WhatIf s13-spell-inventory [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T084955Z-s13-spell-inventory`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s25-1

Gate (`363bfef`): RESULT total=944 passed=944 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=117 passed=117 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 363bfef2d2c0aa0ae47cd4546d18624f99d17d4f 64840667f1e39bfd6a7e7eb18fd13c75d41174f2cf7565b82eca81dac8b64a04
    Package PASS product=921a7ba10e1157e3dbcd7b50d9e6a1ea9d861dd53e76885346671f13d72304d2 harness=0b6e1e105a52b931e5dacab38710a3ed646a541deb87b6fc675b73575fd149e6 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T084955Z-s13-spell-inventory unchanged saves since run 20261230T084955Z-s13-spell-inventory=True
    Protected continuity PASS. WhatIf s25-overland-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 363bfef2d2c0aa0ae47cd4546d18624f99d17d4f 64840667f1e39bfd6a7e7eb18fd13c75d41174f2cf7565b82eca81dac8b64a04
    Package PASS product=921a7ba10e1157e3dbcd7b50d9e6a1ea9d861dd53e76885346671f13d72304d2 harness=0b6e1e105a52b931e5dacab38710a3ed646a541deb87b6fc675b73575fd149e6 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T084955Z-s13-spell-inventory unchanged saves since run 20261230T084955Z-s13-spell-inventory=True
    Protected continuity PASS. WhatIf s25-overland-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T091243Z-s25-overland-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T091418Z-s16-realtime-spell-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s25-2

Gate (`b1ec2d2`): RESULT total=944 passed=944 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=117 passed=117 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS b1ec2d20e533168fb8784439251f1bcfad81c2e5 b20514f77cb54efaae7a0670a9be4db3df51e8908f3d90f2db364f63fb0ea7d9
    Package PASS product=813cbb009ab9107be2cc593d8868cd97385061f163b241abb1b5f30ca4c2a67a harness=6b091e2007217cfa46b8f35763f7416bbff0b5e4ffdcdc77ecb85da5ecf69a49 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T091418Z-s16-realtime-spell-open unchanged saves since run 20261230T091418Z-s16-realtime-spell-open=True
    Protected continuity PASS. WhatIf s25-overland-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS b1ec2d20e533168fb8784439251f1bcfad81c2e5 b20514f77cb54efaae7a0670a9be4db3df51e8908f3d90f2db364f63fb0ea7d9
    Package PASS product=813cbb009ab9107be2cc593d8868cd97385061f163b241abb1b5f30ca4c2a67a harness=6b091e2007217cfa46b8f35763f7416bbff0b5e4ffdcdc77ecb85da5ecf69a49 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T091418Z-s16-realtime-spell-open unchanged saves since run 20261230T091418Z-s16-realtime-spell-open=True
    Protected continuity PASS. WhatIf s25-overland-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T093636Z-s25-overland-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s25-3

Gate (`cf94251`): RESULT total=947 passed=947 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=118 passed=118 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS cf94251add28ab94119b4604e66673281ec1ad90 931e066a9eb2799f6062ebcd52f8dc9b8965a10988b02febf34b775b401e16fa
    Package PASS product=379a99da5c0597254f74c2684701ca3135309badd3d0f54c3b9c999e4938e683 harness=7e81bef5b61e15dd3b0d328fc8cd104984e2deb9db72e354fcf0442e3a0662f5 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T093636Z-s25-overland-open unchanged saves since run 20261230T093636Z-s25-overland-open=True
    Protected continuity PASS. WhatIf s25-overland-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS cf94251add28ab94119b4604e66673281ec1ad90 931e066a9eb2799f6062ebcd52f8dc9b8965a10988b02febf34b775b401e16fa
    Package PASS product=379a99da5c0597254f74c2684701ca3135309badd3d0f54c3b9c999e4938e683 harness=7e81bef5b61e15dd3b0d328fc8cd104984e2deb9db72e354fcf0442e3a0662f5 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T093636Z-s25-overland-open unchanged saves since run 20261230T093636Z-s25-overland-open=True
    Protected continuity PASS. WhatIf s25-overland-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T101341Z-s25-overland-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T101520Z-s16-realtime-spell-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T101825Z-s24-mass-ordinary-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s25-4

Gate (`e94f027`): RESULT total=947 passed=947 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=118 passed=118 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS e94f027fec1c9302a554b55dc04cd5c547f50b3c d388c37f8066102162c82cec71d939426cb312583bc42666ff967845e4d59046
    Package PASS product=379a99da5c0597254f74c2684701ca3135309badd3d0f54c3b9c999e4938e683 harness=ecc85671bc8bcb6f883bbdb658d5d9e2fd3f8e17cf0d03d1d88c9ad1ec6b9e53 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T101825Z-s24-mass-ordinary-open unchanged saves since run 20261230T101825Z-s24-mass-ordinary-open=True
    Protected continuity PASS. WhatIf s25-overland-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS e94f027fec1c9302a554b55dc04cd5c547f50b3c d388c37f8066102162c82cec71d939426cb312583bc42666ff967845e4d59046
    Package PASS product=379a99da5c0597254f74c2684701ca3135309badd3d0f54c3b9c999e4938e683 harness=ecc85671bc8bcb6f883bbdb658d5d9e2fd3f8e17cf0d03d1d88c9ad1ec6b9e53 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T101825Z-s24-mass-ordinary-open unchanged saves since run 20261230T101825Z-s24-mass-ordinary-open=True
    Protected continuity PASS. WhatIf s25-overland-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T103445Z-s25-overland-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s25-5

Gate (`b075293`): RESULT total=947 passed=947 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=118 passed=118 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS b075293c133ab09d6fd7f39ea5806584dddefd3d f8d13ac11cb41b6c22645db876e6ed2adad341c4b617f034893b23de0d8cbed6
    Package PASS product=379a99da5c0597254f74c2684701ca3135309badd3d0f54c3b9c999e4938e683 harness=a939bdcd7965a449ea45cb7ac5b92deeeaa2db03863ae033a4575298080bca9a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T103445Z-s25-overland-open unchanged saves since run 20261230T103445Z-s25-overland-open=True
    Protected continuity PASS. WhatIf s25-overland-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS b075293c133ab09d6fd7f39ea5806584dddefd3d f8d13ac11cb41b6c22645db876e6ed2adad341c4b617f034893b23de0d8cbed6
    Package PASS product=379a99da5c0597254f74c2684701ca3135309badd3d0f54c3b9c999e4938e683 harness=a939bdcd7965a449ea45cb7ac5b92deeeaa2db03863ae033a4575298080bca9a manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T103445Z-s25-overland-open unchanged saves since run 20261230T103445Z-s25-overland-open=True
    Protected continuity PASS. WhatIf s25-overland-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T105001Z-s25-overland-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`
