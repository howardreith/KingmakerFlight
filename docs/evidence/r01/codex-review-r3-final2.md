<!-- Codex re-confirmation of the final pass's fixes on 6b8756a (read-only), 2026-12-11. Kept verbatim except that local
file links were rewritten as repository-relative paths. Its findings were addressed in the next commit; see
docs/research/KF-RESEARCH-01.md §6. -->

Reviewed `6b8756a` read-only. **All 28 generated evidence files matched their committed versions byte for byte.** Both self-tests passed **68/68**. All six unmodified runs reproduced their expected outcomes, including P’s complete numerical evidence and expected stills rejection for 26/33 dark frames.

| Correction | Verdict | Retest |
|---|---|---|
| 2. Point and reload validation | **PARTIAL** | The validator rejected the TR3-reload height edit, a PA2 box moved with its height but without its signature, both PA1 booleans, and emptied synthetic quad render records. [Final self-test:69](final/analysis-selftest.txt:69) |
| 3. Denominators and classes | **PARTIAL** | Both table scripts rejected Oleg’s 38 relabelled cells and a bounds edit made in either the survey file or the runtime record alone. [r01common.py:148](../../../tools/research/r01/r01common.py:148) · [r01common.py:171](../../../tools/research/r01/r01common.py:171) |
| 5. Stills | **PARTIAL** | Losslessly re-encoded duplicates were rejected, including an RGBA copy. Deleting the visibility, still-written, or planned-route record also failed as intended. [validate_points.py:342](../../../tools/research/r01/validate_points.py:342) · [validate_points.py:444](../../../tools/research/r01/validate_points.py:444) |
| Low finding on intersection wording | **RESOLVED** | The raw totals were 35,631 and 35,639. I confirmed the four changed objects marked `unitAttached: false` were the crow renderer and three cloth colliders, as the revised report states. [Report:614](../../../docs/research/KF-RESEARCH-01.md:614) |

**New material findings**

- **Medium · 2.** Raising only the unit-attached `Attack` entry on TR1-reload by 1,000 m passed full validation and wrote `1000.408..1002.408` to `samples.csv`. Its own box still said `0.408..2.408`. A render miss also accepted a boolean height on PA1. On TV3, adding `y=3` while distance stayed null and coverage stayed zero changed the render score from `missed` to `correct 3.00`. The synthetic box likewise passed with a null render distance and a retained hit height. [validate_points.py:121](../../../tools/research/r01/validate_points.py:121) · [validate_points.py:164](../../../tools/research/r01/validate_points.py:164) · [validate_points.py:306](../../../tools/research/r01/validate_points.py:306) · [score.py:40](../../../tools/research/r01/score.py:40)
- **Medium · 3.** Removing Oleg’s runtime `localMapAreas` and flipping the survey upper-floor class to outdoor passed both scripts, yielding **4/14 and 6/14** despite the intact manifest. Independently, swapping `x` and `navY` in the survey header and relabelling both floors outdoor yielded **4/13 and 5/13**. The runtime header and actual coordinates remained intact. [r01common.py:88](../../../tools/research/r01/r01common.py:88) · [r01common.py:146](../../../tools/research/r01/r01common.py:146) · [r01common.py:162](../../../tools/research/r01/r01common.py:162)
- **Medium · 5.** Swapping all 33 up/level pairs returned `STILLS: USABLE` despite **66 filename-to-hash mismatches** against P″’s capture record. Keeping only the name of the required `every still written` record also passed. [Evidence.cs:64](../../../tools/RuntimeHarness/Evidence.cs:64) · [validate_points.py:444](../../../tools/research/r01/validate_points.py:444) · [validate_points.py:451](../../../tools/research/r01/validate_points.py:451)

Each material finding has a surviving contradiction or a missing required value. Fully self-consistent forgeries are outside this verdict.

**Hold owner approval. The seven corrections are incomplete. Corrections 2, 3, and 5 remain partial.**