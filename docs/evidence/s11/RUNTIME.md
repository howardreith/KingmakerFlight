# Sprint 11B · Room checks in gameplay

[Inventory, validator and earlier failures](AIRSPACE.md) · [Per-check readings and receipt digests](RUNTIME.json) · [Live probe](../../../src/KingmakerFlight/Native/FloorProbe.cs)

## Result

With both switches off, Flight now permits a 2.5 m hover on the central palace carpet where Sprint 10 refused it. The body measured 1.8 m high and 0.5 m in radius. Both stacks flew across the 8 m strip on a native route, intentionally landed, released the carrier and walked back. **The return walk failed its endpoint check**. The atrium was a separate location set up independently of the closed door.

| Build | Stack | Observation | Altitude | Travel | Miss | Peak height error | Passed |
|---|---|---|---:|---:|---:|---:|---|
| 10 | Flight | access: hall travel | 0.5 | 8.0130 | 0.013035 | 0.0000001 | True |
| 10 | Flight | access: landing | 0.0 | 7.9948 | 0.058153 | 0.0000000 | False |
| 10 | CotW | access: hall travel | 0.5 | 8.0281 | 0.028061 | 0.0000001 | True |
| 10 | CotW | access: landing | 0.0 | 7.9813 | 0.072261 | 0.0000000 | False |
| 11B | Flight | access: hall travel | 2.5 | 8.0170 | 0.016960 | 0.0000005 | True |
| 11B | Flight | access: landing | 0.0 | 7.9713 | 0.071606 | 0.0000000 | False |
| 11B | Flight | room: atrium flight | 2.5 | 1.4627 | 0.050894 | 0.0000006 | False |
| 11B | CotW | access: hall travel | 2.5 | 8.0344 | 0.034389 | 0.0000005 | True |
| 11B | CotW | access: landing | 0.0 | 8.0178 | 0.057680 | 0.0000000 | False |
| 11B | CotW | room: atrium flight | 2.5 | 1.4723 | 0.044421 | 0.0000006 | True |

All distances in metres. The still-failing return aims at (−36, −2.85). The clamped target retained those coordinates but both new game routes ended at (−36, −2.9053), already 5.53 cm off. The actor stopped at (−36.0459, −2.9050) and (−36.0168, −2.9052) respectively. This does not qualify the original return. The 1.5 m outer ring trial on Flight also exceeded the 0.05 m criterion by about 0.9 mm. The game selected (−60, −6.7851) for (−60, −6.75). No changes to ground movement or tolerances. The earlier baseline `612902062f2c5a5b7547fc0c288b17a65f343795` used the same carpet, body, feet, timed movement and bearing. A refused climb there retained 0.5 m. Only the later harness recorded the native path vector endpoint and independent lift during motion.

The closed west door stayed closed. The game could not take the low flyer to the gallery from the entry side. No claim of moving through a locked door. The Capital tavern common room, Old Sycamore level one and Stag Lord **indoor** control all refused 2.5 m and accepted hover, landing and release. The harness uses the SL1 area loader but the last trial actually uses the interior SI048 position. The outdoor seam remains unqualified. At the tavern stair the decision on the live contacts changed with height up the steps. The stair check used injected observations of actual surfaces. The upper floor has its own part and remained provisional.

## Runtime path

Each measurement includes the current supported floor, placement lift, scaled body and radius. A bounded clearance decision can further restrict the swept path. It cannot confer a new movement route, pay for an order or override unsafe contact. The existing preview, fresh confirmation, pre-tick and actual shift paths share the rule. Only scene names are reused during a synchronous check. The dedicated descent-to-floor check and emergency releases remain independent. The caller can descend to a verified lower height or land when a grant disappears.

## Performance sample

Same desktop, exploration, 0.5 m for the hover and moving rows. Unity unscaled frame times include game and harness work. Counts are calls to the low ray, placement contact and swept-body routine. These are short samples, sensitive to frame count and garbage collection. The candidate rechecks support at the beginning of actual shifts as well as at their ends. Moving low-probe counts rose about 3–5%. The measured frame medians and tail times show no consistent slowdown on these two trials.

| Build | Stack | State | Frames | Median ms | p95 ms | Low | Placement | Body | Heap delta bytes |
|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| 10 | Flight | grounded | 94 | 28.45 | 38.04 | 0 | 0 | 0 | 1019904 |
| 10 | Flight | hover | 40 | 29.62 | 39.38 | 0 | 0 | 0 | 2760704 |
| 10 | Flight | moving | 90 | 28.60 | 40.61 | 2110 | 2021 | 2021 | -40124416 |
| 10 | CotW | grounded | 91 | 30.55 | 38.81 | 0 | 0 | 0 | 933888 |
| 10 | CotW | hover | 31 | 33.94 | 90.30 | 0 | 0 | 0 | -34873344 |
| 10 | CotW | moving | 84 | 33.85 | 39.25 | 1960 | 1877 | 1877 | 1396736 |
| 11B | Flight | grounded | 94 | 28.55 | 38.48 | 0 | 0 | 0 | 835584 |
| 11B | Flight | hover | 40 | 28.91 | 36.12 | 0 | 0 | 0 | 2646016 |
| 11B | Flight | moving | 89 | 28.90 | 36.99 | 2179 | 2003 | 2003 | -24690688 |
| 11B | CotW | grounded | 90 | 31.28 | 37.53 | 0 | 0 | 0 | 708608 |
| 11B | CotW | hover | 39 | 29.22 | 39.40 | 0 | 0 | 0 | 1159168 |
| 11B | CotW | moving | 84 | 32.91 | 39.42 | 2060 | 1894 | 1894 | 5484544 |

Unity did not expose a per-thread allocation counter here. Heap delta includes collections and cannot measure total allocation. In a separate optimized .NET 10.0.16 process the warmed pure decision loops measured zero allocated bytes for both versions at 0, 10,000 and 400,000 checks. This excludes native adapters and Unity. Reproduce by compiling these lines alongside `Airspace.cs`, `RoomBook.cs` and `FloorSafety.cs`.

```csharp
using System;
using KingmakerFlight.Core;
class Measure
{
    static void Main()
    {
        const string p = "bf9dbc2998849ee40bbdba9cb40a7d4c";
        var key = new AirspaceKey(p, p, "IrovettiPalace_Mechanics", "IrovettiPalace_Static");
        AirColumn At(float x) => new AirColumn(key, false, x, -2.85f, 1.44f, 3.74f);
        for (int pass = 0; pass < 2; pass++)
        foreach (string mode in new[] { "ground", "hover", "move" })
        foreach (bool current in new[] { false, true })
        {
            int accepted = 0;
            var map = RoomBook.Reviewed;
            int count = mode == "move" ? 40 : mode == "hover" ? 1 : 0;
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int route = 0; route < 10000; route++)
            for (int step = 0; step < count; step++)
            {
                float x = -36f - 0.2f * step;
                var next = At(x - 0.2f);
                if (current ? FloorSafety.Explain(map.Check(At(x), next, 0.5f)) == null
                    : FloorSafety.Body(false, next.Top - next.Floor, false) == null) accepted++;
            }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            if (accepted != count * 10000) throw new Exception("unexpected refusal");
            if (pass > 0) Console.WriteLine($"{mode} {(current ? "room" : "provisional")} {accepted} checks, {bytes} bytes");
        }
    }
}
```

## Identity and attempts

Windows gate on `b8a552af1b57b6612a1663dd33fb3cf67c931df6` passed 595 / 7 / 85 (behavior, build inputs, transaction). Gate log SHA-256 c22c878030ee97aa82a361ca72bf5f210df7ed76b1e26551398516bd0bccb21f. DLL `d08fb8306a0e2408e1999b24a2a6c7a33bebd649764b8b2de647138df7b97652`, harness `88eb2bfc44e97377ddf1da3860492ed6f9d817f61bcd50766f35053a786647ff`, manifest `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7`. The isolated scenarios used the same fast-start fixture as the parent, alone and with Call of the Wild 1.14.4c-2.1. All attempts restored and released. No physical or cold-load acceptance. Pro review pending.

| Run | Stack | Source | Checks | Verdict |
|---|---|---|---:|---|
| 20261217T013746Z-r01-galleries | Flight | b8a552a | 0/0 | incomplete  |
| 20261217T013819Z-r01-galleries | Flight | b8a552a | 13/15 | failed access: landing, room: atrium flight |
| 20261217T013947Z-r01-other-rooms | Flight | b8a552a | 11/11 | passed  |
| 20261217T014115Z-r01-galleries | CotW | b8a552a | 14/15 | failed access: landing |
| 20261217T014306Z-r01-other-rooms | CotW | b8a552a | 11/11 | passed  |
