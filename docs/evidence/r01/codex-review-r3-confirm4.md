<!-- Codex fourth confirmation pass on ae2299a (read-only), 2026-12-11. Kept verbatim except that local file links were
rewritten as repository-relative paths. Its findings were addressed in the next commit; see docs/research/KF-RESEARCH-01.md §6. -->

At `ae2299a`, the self-test passed **56/56**. It rejected 50 damaged runs and accepted six baselines. I repeated the damage checks in system temp. The worktree stayed clean.

### Material findings

- **Medium · 2. Point and reload validation — PARTIAL.** The skipped-control fix works. On both archived runs, the validator checked all 31 points, including `SL1`, all five routes and both reloads exactly once. An ID-only `SL1` and a missing `PA1.worldY` now fail. By inspection, the native repeat check also rejects an empty downward ray list. Two incomplete inputs still passed independently. Setting PA1’s lowest `worldY` to `[null, null]` produced `y None..None` in the sample CSV. Deleting the synthetic control’s `afterRemoval` record still produced `PASS instrument controls read as designed`. validate_points.py:185 (`tools/research/r01/validate_points.py:185`) · CeilingResearch.cs:387 (`tools/RuntimeHarness/CeilingResearch.cs:387`) · validate_points.py:121 (`tools/research/r01/validate_points.py:121`) · validate_points.py:220 (`tools/research/r01/validate_points.py:220`)
- **Medium · 3. Denominators and classes — PARTIAL.** Both table scripts now reject a missing palace `indoor` flag. Clearing only the part name on the 929 palace-main grid rows still made both exit 0. The indoor denominator fell from **15 parts and 9,804 cells** to **14 parts and 8,875 cells**, and flat coverage fell from **26.6% to 20.0%**. All palace map classes and bounds remained present. r01common.py:146 (`tools/research/r01/r01common.py:146`) · dormant_tables.py:231 (`tools/research/r01/dormant_tables.py:231`)
- **Medium · 5. Stills — PARTIAL.** One frame repeated across all 33 level views now fails. Replacing each level view with its own point’s preceding upward frame still returned `STILLS: USABLE`. All 33 level views were wrong. The duplicate check compares files only within each view type. validate_points.py:339 (`tools/research/r01/validate_points.py:339`) · CeilingResearch.cs:1383 (`tools/RuntimeHarness/CeilingResearch.cs:1383`)

### Resolved and non-material

- **1. Dormant reconciliation — RESOLVED.** The grid and object records agree on 35,631 intersections across 15,498 cells. Flattening only the throne-room cubes’ `worldY` was rejected. dormant_tables.py:116 (`tools/research/r01/dormant_tables.py:116`)
- **4. Floor provenance — RESOLVED.** Both scripts rejected zero Oleg fallbacks in the rows and survey file against 32 in the runtime record. r01common.py:158 (`tools/research/r01/r01common.py:158`)
- **Non-material.** An incomplete visibility record can still print “agrees with the pixels” alongside its coverage failure. The validator exits 1. validate_points.py:388 (`tools/research/r01/validate_points.py:388`)

**Two of the five corrections are complete. Corrections 2, 3 and 5 remain partial.**