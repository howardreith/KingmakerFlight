# Sprint 23 · block receipts

Sanitized from each block's private outputs: the exact-commit `scripts/Test.ps1` gate result lines, the protected no-launch preflight (`Test-NativePreflight.ps1 -WhatIf`) on Flight alone and with Call of the Wild, and the provider identity each guarded Call of the Wild run recorded. Private paths are removed.

## s23-1

Gate (`f4a9b38`): RESULT total=925 passed=925 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS f4a9b380439d40b316ae09779eac39eca3c73e30 616d25aac465c6fe9c8c3532253c6dba85ae54f431e31743fbbacf046b2b7349
    Package PASS product=e9d10dcaec3541901f5f7d8a6990cfbaac7a87c84e3804c54c13b073241f7e6e harness=4c086be35624b4772ca3a17598243f52b039719802da8f4e54759eeec1b53f1f manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T004531Z-s16-passage-turn-off unchanged saves since run 20261230T004531Z-s16-passage-turn-off=True
    Protected continuity PASS. WhatIf s23-observe-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS f4a9b380439d40b316ae09779eac39eca3c73e30 616d25aac465c6fe9c8c3532253c6dba85ae54f431e31743fbbacf046b2b7349
    Package PASS product=e9d10dcaec3541901f5f7d8a6990cfbaac7a87c84e3804c54c13b073241f7e6e harness=4c086be35624b4772ca3a17598243f52b039719802da8f4e54759eeec1b53f1f manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T004531Z-s16-passage-turn-off unchanged saves since run 20261230T004531Z-s16-passage-turn-off=True
    Protected continuity PASS. WhatIf s23-observe-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T010707Z-s23-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s23-2

Gate (`7732ea3`): RESULT total=928 passed=928 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 7732ea3855c2a29cbaa697481b06003bd84c817b 807a9fa1d41f2f33cb1b18e879bf4600f7f2a3990dd78070814f58656fa66c62
    Package PASS product=5ba648d77b1b8541c1ba6daf3dbd9c2daec910c9121c46601c7500892f74b76b harness=3951b9c5d85c6d9b4eef8ef61c938267e51f84607e702c3f6b38105633086545 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T010707Z-s23-observe-open unchanged saves since run 20261230T010707Z-s23-observe-open=True
    Protected continuity PASS. WhatIf s23-fall-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 7732ea3855c2a29cbaa697481b06003bd84c817b 807a9fa1d41f2f33cb1b18e879bf4600f7f2a3990dd78070814f58656fa66c62
    Package PASS product=5ba648d77b1b8541c1ba6daf3dbd9c2daec910c9121c46601c7500892f74b76b harness=3951b9c5d85c6d9b4eef8ef61c938267e51f84607e702c3f6b38105633086545 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T010707Z-s23-observe-open unchanged saves since run 20261230T010707Z-s23-observe-open=True
    Protected continuity PASS. WhatIf s23-fall-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T013518Z-s23-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T013721Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s23-3

Gate (`2747b54`): RESULT total=928 passed=928 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 2747b543c02c7119693894a239170b566a5f26fe 2263970a763cf7e7d89472a2a83d7c3642403c330966b7a480b854598d5a02df
    Package PASS product=5ba648d77b1b8541c1ba6daf3dbd9c2daec910c9121c46601c7500892f74b76b harness=45edd3e406bb3aa56ca4cfd87ca85ef40159eaace3214212df3c3abe8e46baf7 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T013721Z-s23-fall-open unchanged saves since run 20261230T013721Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 2747b543c02c7119693894a239170b566a5f26fe 2263970a763cf7e7d89472a2a83d7c3642403c330966b7a480b854598d5a02df
    Package PASS product=5ba648d77b1b8541c1ba6daf3dbd9c2daec910c9121c46601c7500892f74b76b harness=45edd3e406bb3aa56ca4cfd87ca85ef40159eaace3214212df3c3abe8e46baf7 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T013721Z-s23-fall-open unchanged saves since run 20261230T013721Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T014656Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s23-4

Gate (`a098733`): RESULT total=940 passed=940 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS a0987335cad56d906b34b3df556326e1b365f146 c1a3098c9bf642e1cca94b5ad94eff8181e2ec6ae705185728d00174a8d2e4b4
    Package PASS product=f5dcee49e70f65c5492e3d1ed0aa91dbd53d1e2871780bffec545bbff87cf008 harness=8262614e4f15b01ddac5b3e0d1aebaaac586c9a7075eb8c175bd5cefdcc648b2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T014656Z-s23-fall-open unchanged saves since run 20261230T014656Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS a0987335cad56d906b34b3df556326e1b365f146 c1a3098c9bf642e1cca94b5ad94eff8181e2ec6ae705185728d00174a8d2e4b4
    Package PASS product=f5dcee49e70f65c5492e3d1ed0aa91dbd53d1e2871780bffec545bbff87cf008 harness=8262614e4f15b01ddac5b3e0d1aebaaac586c9a7075eb8c175bd5cefdcc648b2 manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T014656Z-s23-fall-open unchanged saves since run 20261230T014656Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T023706Z-s23-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T023858Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s23-5

Gate (`896a9ac`): RESULT total=940 passed=940 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 896a9acfe141c00798c0a49ed0a6f07c72152912 62ee12cc3e262f12bb11be21490e5b635187aac587f16243ef0eee969680ac3f
    Package PASS product=f5dcee49e70f65c5492e3d1ed0aa91dbd53d1e2871780bffec545bbff87cf008 harness=0e56432c2e736870144562947fcfa18831721fc47e1b9220c7fc6812f301ff7e manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T023858Z-s23-fall-open unchanged saves since run 20261230T023858Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 896a9acfe141c00798c0a49ed0a6f07c72152912 62ee12cc3e262f12bb11be21490e5b635187aac587f16243ef0eee969680ac3f
    Package PASS product=f5dcee49e70f65c5492e3d1ed0aa91dbd53d1e2871780bffec545bbff87cf008 harness=0e56432c2e736870144562947fcfa18831721fc47e1b9220c7fc6812f301ff7e manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T023858Z-s23-fall-open unchanged saves since run 20261230T023858Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T024931Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s23-6

Gate (`78cde4d`): RESULT total=940 passed=940 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 78cde4d3bd056c2d4b36f06e7cecd794bf901cfe 9741372fab2c0d4fb9700a0026e387cbc579bea37b40d4db55ce48836a04c7f3
    Package PASS product=2f67f234e5e42c355416c668763897a5e904cf5b7d94a74de6fa7f1ffb7b2dac harness=9f61fe89b2b54dbd453a3e2ea02ba8875e8ddf41d152606c6d47960bd15a37af manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T024931Z-s23-fall-open unchanged saves since run 20261230T024931Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 78cde4d3bd056c2d4b36f06e7cecd794bf901cfe 9741372fab2c0d4fb9700a0026e387cbc579bea37b40d4db55ce48836a04c7f3
    Package PASS product=2f67f234e5e42c355416c668763897a5e904cf5b7d94a74de6fa7f1ffb7b2dac harness=9f61fe89b2b54dbd453a3e2ea02ba8875e8ddf41d152606c6d47960bd15a37af manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T024931Z-s23-fall-open unchanged saves since run 20261230T024931Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T032645Z-s23-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T032836Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

## s23-7

Gate (`01b0397`): RESULT total=940 passed=940 failed=0; RESULT total=7 passed=7 failed=0; RESULT total=116 passed=116 failed=0; Gate passed.

Preflight, Flight alone:

    Source PASS 01b0397d893537ccf715c4deac059f261e167ce7 fd7a8d734a4107d3e52973a4619fc488adcbf32165bb07465cf3e3a49c5bb9f3
    Package PASS product=2f67f234e5e42c355416c668763897a5e904cf5b7d94a74de6fa7f1ffb7b2dac harness=c1b74e33b0a18abcc77e49e6698779c85812d69c72939169a27029d387b8576d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T032836Z-s23-fall-open unchanged saves since run 20261230T032836Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Preflight, Call of the Wild:

    Source PASS 01b0397d893537ccf715c4deac059f261e167ce7 fd7a8d734a4107d3e52973a4619fc488adcbf32165bb07465cf3e3a49c5bb9f3
    Package PASS product=2f67f234e5e42c355416c668763897a5e904cf5b7d94a74de6fa7f1ffb7b2dac harness=c1b74e33b0a18abcc77e49e6698779c85812d69c72939169a27029d387b8576d manifest=bf75931bb322ed9ae416f02b2213cb59cc35f40d1dbd68c5dcf424c012f56741
    Protected inventory stable across both transaction checks. Prior run=20261230T032836Z-s23-fall-open unchanged saves since run 20261230T032836Z-s23-fall-open=True
    Protected continuity PASS. WhatIf s23-fall-open [CallOfTheWild] copy identity, loader baseline and immutable fixture verified. No game started.
    Preflight lock and reservation released.
    WhatIf PASS

Provider in `20261230T040535Z-s23-observe-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`

Provider in `20261230T040726Z-s23-fall-open`: CallOfTheWild, 1.14.4c-2.1; assembly sha256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`; settings sha256 `24cc3f80269992a53ebbfd1f5986e5aab056841d6b2f43d8e22e764cdb73f6e8`
