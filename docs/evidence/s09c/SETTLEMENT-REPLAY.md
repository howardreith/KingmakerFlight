# Offline interruption replay

This comparison uses the reviewed and corrected game-facing settlement functions with simulated turn state. It does not run Kingmaker. The standard regression tests call the same production `ProgressCharge.DueOnInterruption` decision. This extra replay also changes the real `GlideHeld` branch input to the older implementation.

For each [before](https://github.com/howardreith/KingmakerFlight/blob/d014665d136ad0b999a878e880e94155470640cf/src/KingmakerFlight/Native/FlightAim.cs) and [after](https://github.com/howardreith/KingmakerFlight/blob/26647c1f9060a451cbe7b136ca03970b72c49ca6/src/KingmakerFlight/Native/FlightAim.cs) source, insert its complete `private static void SettleGlide(PendingLeg pending)` method verbatim at the comment below. Compile separately with the matching Release DLL, using `csc /langversion:7.3 /r:KingmakerFlight.dll Replay.cs`. Run with that DLL alongside the executable. The only dependencies supplied by the replay are the native boundaries and the order record. The product supplies Trajectory and ProgressCharge. `WalkClosedAtInterrupt` is true, so the replay starts after sampling the last native walk.

The shallow pilot descent uses the horizontal numbers from the **ascent** in 042049, changing the price and requested height for this experiment. The late climb is synthetic. Both have a second leg and a simulated verified step supplied to the trajectory. The prior tick wrote the last delivered altitude. The test supplies no bend fee, other order or later engine debit. Every row calls the native settlement twice. The limited balance is 0.02 m. A speed change preserves the rule that only the earned share of the extra is due. Other actor and other turn cases cannot spend.

| Revision | Order | State | Total paid m | Final debit m | Spends | Settlements |
|---|---|---|---|---|---|---|
| d014665 | descent | ordinary | 2.56930 | 0.00000 | 0 | 1 |
| d014665 | descent | held | 2.65380 | 0.08450 | 1 | 1 |
| d014665 | descent | superseded | 2.65380 | 0.08450 | 1 | 1 |
| d014665 | descent | limited | 2.56930 | 0.00000 | 0 | 1 |
| d014665 | descent | speed | 2.56930 | 0.00000 | 0 | 1 |
| d014665 | descent | otherTurn | 2.56930 | 0.00000 | 0 | 1 |
| d014665 | descent | otherActor | 2.56930 | 0.00000 | 0 | 1 |
| d014665 | climb | ordinary | 10.61550 | 0.10000 | 1 | 1 |
| d014665 | climb | held | 10.65362 | 0.13812 | 1 | 1 |
| d014665 | climb | superseded | 10.65362 | 0.13812 | 1 | 1 |
| d014665 | climb | limited | 10.53550 | 0.02000 | 1 | 1 |
| d014665 | climb | speed | 10.56912 | 0.05362 | 1 | 1 |
| d014665 | climb | otherTurn | 10.51550 | 0.00000 | 0 | 1 |
| d014665 | climb | otherActor | 10.51550 | 0.00000 | 0 | 1 |
| 26647c1 | descent | ordinary | 2.65380 | 0.08450 | 1 | 1 |
| 26647c1 | descent | held | 2.65380 | 0.08450 | 1 | 1 |
| 26647c1 | descent | superseded | 2.65380 | 0.08450 | 1 | 1 |
| 26647c1 | descent | limited | 2.58930 | 0.02000 | 1 | 1 |
| 26647c1 | descent | speed | 2.56930 | 0.00000 | 0 | 1 |
| 26647c1 | descent | otherTurn | 2.56930 | 0.00000 | 0 | 1 |
| 26647c1 | descent | otherActor | 2.56930 | 0.00000 | 0 | 1 |
| 26647c1 | climb | ordinary | 10.65362 | 0.13812 | 1 | 1 |
| 26647c1 | climb | held | 10.65362 | 0.13812 | 1 | 1 |
| 26647c1 | climb | superseded | 10.65362 | 0.13812 | 1 | 1 |
| 26647c1 | climb | limited | 10.53550 | 0.02000 | 1 | 1 |
| 26647c1 | climb | speed | 10.56912 | 0.05362 | 1 | 1 |
| 26647c1 | climb | otherTurn | 10.51550 | 0.00000 | 0 | 1 |
| 26647c1 | climb | otherActor | 10.51550 | 0.00000 | 0 | 1 |

```csharp
using System;
using KingmakerFlight.Core;

static class InterruptedOrder
{
    sealed class Flyer { public string UniqueId = "A"; }
    sealed class PendingLeg
    {
        public ProgressCharge Charge;
        public Trajectory Travel;
        public object Turn;
        public Flyer Unit = new Flyer();
        public bool GlideHeld, GlideSettled, GlideArrived = false, WalkClosedAtInterrupt = true;
        public float GlideOwnSpentSince;
    }

    static object turn = new object();
    static object CurrentTurn() => turn;
    static int receipts, spends;
    static float debit, GlideChargedMetres, room, speed;
    static bool acting;

    sealed class TurnBudget
    {
        public float RemainingSeconds(string id) => room / speed;
        public float SpeedMetresPerSecond(string id) => speed;
        public bool IsActing(string id) => acting && id == "A";
        public void Spend(string id, float seconds)
        {
            if (!IsActing(id) || seconds * speed > room + 0.00001f) throw new Exception("wrong debit");
            debit += seconds * speed;
            spends++;
        }
    }

    static class FlightApi { public static void RecordContinuousSettlement(string text) { receipts++; } }
    static void ObserveGlideWalk(PendingLeg p, bool credit) => throw new Exception("closed walk");
    static float? SpentWalkMetres(PendingLeg p, ProgressCharge charge) => null;
    static float BendFeesCharged(PendingLeg p) => 0;

    // Insert FlightAim.SettleGlide here, unchanged.

    static void Run(bool climb, string state)
    {
        float length = climb ? 10 : 5.0044f, corner = climb ? 9.7f : 2.6538f;
        float prior = climb ? 9.5362f : 2.49f;
        var path = new[] { new RoutePoint(0,0,0), new RoutePoint(corner,0,0), new RoutePoint(corner,0,length-corner) };
        var flight = new Trajectory(path, climb ? 0.5f : 2.5f, climb ? 1.5f : 0.5f);
        flight.Observe(1, 0, 0, true);
        flight.Observe(1, prior, 0, true);
        flight.RecordWrittenAltitude(climb ? 1.45362f : 1.5049f);
        if (state == "superseded") flight.EndHeightControl();
        if (!flight.ObserveInterruptedStep(1, prior, 0, corner, 0, true, 0.1319f, 0.25f)) throw new Exception("step");
        var charge = new ProgressCharge(climb ? 11 : length, length, 1);
        charge.ObserveWalk(climb ? 9.6155f : 2.5693f, 1);
        if (climb) charge.Charged(0.9f);
        var leg = new PendingLeg { Charge = charge, Travel = flight, Turn = state == "otherTurn" ? new object() : turn, GlideHeld = state == "held" };
        acting = state != "otherActor";
        room = state == "limited" ? 0.02f : 12;
        speed = state == "speed" ? 2 : 1;
        receipts = spends = 0;
        debit = GlideChargedMetres = 0;
        SettleGlide(leg);
        SettleGlide(leg);
        if (receipts != 1 || spends > 1 || Math.Abs(debit - GlideChargedMetres) > 0.00001f) throw new Exception("repeat");
        Console.WriteLine("{0} {1} {2:F5} {3:F5} {4} {5}", climb ? "climb" : "descent", state,
            charge.WalkedMetres + charge.ChargedMetres + charge.ArrivalWalkMetres, debit, spends, receipts);
    }

    static void Main()
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        foreach (bool climb in new[] { false, true })
            foreach (string state in new[] { "ordinary", "held", "superseded", "limited", "speed", "otherTurn", "otherActor" })
                Run(climb, state);
    }
}
```
