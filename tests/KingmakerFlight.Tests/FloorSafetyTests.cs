using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class FloorSafetyTests
    {
        private sealed class Body : IFlightBody, IFloorClearance
        {
            public string Id => "flyer";
            public bool Exists => true;
            public bool InScene = true, Unreadable, DetachOnRestore;
            public bool CanPlace => Exists && InScene && View != null &&
                (!anchor.Bound || anchor.At(View, Area).HasValue || NativeHeight == 0f);
            public object View = new object(), Area = new object();
            public float Feet, Floor;
            public int Places;
            public bool HasFloor = true;
            private readonly FloorReference anchor = new FloorReference();
            public bool NativeWriterActive { get; set; }
            private float height;
            public float NativeHeight => Unreadable ? throw new System.InvalidOperationException() : height;
            public int Writes { get; private set; }
            public string LandingRisk;
            public string CheckLanding() => LandingRisk;
            public string Risk { get; set; }
            public string CheckHeight(float target) => Risk;
            public void WriteCarrier(float metres)
            {
                height = metres;
                Writes++;
                if (metres == 0f && DetachOnRestore) InScene = false;
            }
            public void Place()
            {
                float? prior = anchor.At(View, Area);
                if (!HasFloor || (prior.HasValue && System.Math.Abs(prior.Value - Floor) > FloorSafety.Rise)
                    || (!prior.HasValue && anchor.Bound && !FloorReference.Grounded(Feet, Floor, 1f, 0f)))
                    throw new System.InvalidOperationException();
                anchor.Bind(View, Area, Floor);
                Feet = Floor + NativeHeight;
                Places++;
            }
        }

        private static FlightSnapshot State() => new FlightSnapshot
        {
            Unit = "flyer", Area = "test", Part = "west", Scene = "hall", Surface = "first", Radius = .5f,
            Source = "red", Reference = "12", EndTicks = 128, Height = 2.5f
        };

        public static void ABlockedFlareKeepsSaveCustodyUntilSafeTouchdown()
        {
            foreach (string eventName in new[] { "clear", "turn", "source", "writer", "stop" })
            {
                var c = new FlightController(FlightDefaults.Limits);
                var b = new Body();
                var budget = new FakeBudget { ActingId = b.Id };
                Assert.Null(c.TryTakeOff(b, .5f, "source"), "low hover");
                var controls = new FlightControls(c, .5f, 1f);
                var context = new ControlContext { TurnBased = true, InCombat = true, Budget = budget, PartyControllable = true };
                var motion = new VerticalMotion(c, b, controls.Quote(b, null, context), "source", budget, budget.Speed);
                motion.Tick(.5f * motion.Duration);
                Assert.Near(.25f, b.NativeHeight, "flare");
                b.LandingRisk = FloorSafety.Missing;
                int writes = b.Writes;
                if (eventName == "turn") budget.NextTurn(b.Id);
                if (eventName == "stop") motion.Stop();
                motion.Tick(2f);
                Assert.True(!motion.Finished && !motion.CanRedirect, "keep transient height under guard " + eventName);
                Assert.Equal(writes, b.Writes, "no blind write " + eventName);
                Assert.Equal(1, budget.Spent.Count, "no price while blocked");
                if (eventName == "source") c.OnSourceLost(b.Id);
                if (eventName == "writer") b.WriteCarrier(1.25f);
                b.LandingRisk = null;
                for (int i = 0; i < 3; i++) { c.Tick(); motion.Tick(1f); }
                Assert.True(motion.Finished && c.OwnedCount == 0, "released " + eventName);
                Assert.Near(eventName == "writer" ? 1.25f : 0f, b.NativeHeight, eventName);
                Assert.Near(eventName == "clear" || eventName == "stop" ? .5f : .25f,
                    motion.SpentSeconds * budget.Speed, "no late fee " + eventName);
            }
        }

        public static void OnlyTheFloorsOwnClearanceNearTheSupportIsADescentsContact()
        {
            // Pro's reproduction (Sprint 13 stage C, Codex R1-F6): from 0.5 m to 0.22 m, then a missing, different or unverified
            // floor stays a refusal at every height, and only the floor's own clearance within 0.15 m is contact.
            foreach (string risk in new[] { FloorSafety.Missing, FloorSafety.Rebase, FloorSafety.Unknown, FloorSafety.Blocked })
            foreach (float target in new[] { 0.151f, 0.15f, 0.10f, 0.01f })
            foreach (bool landingBlocked in new[] { false, true })
            {
                var c = new FlightController(new AltitudeLimits(.5f, 9));
                var b = new Body();
                Assert.Null(c.TryTakeOff(b, .5f), "takeoff at 0.5 m");
                Assert.Null(c.TryDescendTo(b, .22f), "the descent's write to 0.22 m");
                b.Risk = risk;
                // Codex R1-F6 round 4: a general obstruction (the height and the landing clearance both blocked) is no contact.
                b.LandingRisk = landingBlocked ? FloorSafety.Blocked : null;
                string result = c.TryDescendTo(b, target);
                bool contact = risk == FloorSafety.Blocked && target <= FlightController.DescentContactMetres && !landingBlocked;
                Assert.Equal(contact ? FlightController.DescentContact : risk, result, risk + " at " + target);
                Assert.Near(.22f, b.NativeHeight, "nothing written by the refused step (" + risk + " at " + target + ")");
                Assert.True(c.IsAirborne("flyer"), "still owned until the release decides (" + risk + " at " + target + ")");
            }
        }

        public static void ColdLoadDoesNotReviveARejectedOrReplacedUnit()
        {
            foreach (string fault in new[] { "missing", "recast", "renewed", "higher", "roof", "secondZero", "writer", "gone", "moved", "clear" })
            {
                var c = new FlightController(new AltitudeLimits(.5f, 9));
                var b = new Body();
                var state = State();
                var current = State();
                if (fault == "recast") current.Reference = "15";
                if (fault == "renewed") current.EndTicks++;
                if (fault == "higher") current.Y = 2;
                if (fault == "moved") current.X = .06f;
                if (fault == "roof") b.Risk = "new roof";
                if (fault == "writer") b.WriteCarrier(1.75f);
                if (fault == "gone") b.View = null;
                int before = b.Writes;
                float native = b.NativeHeight;
                bool accepted = state.Resume(c, b, "loaded Red", current, fault == "secondZero" ? 2 : 1, fault != "missing") == null;
                Assert.True(accepted == (fault == "clear"), fault);
                if (accepted)
                {
                    Assert.True(c.OwnedCount == 1 && b.Writes == 1 && b.Places == 1 && c.Find("flyer").Source == "loaded Red", "one owner");
                    Assert.True(c.Land(b), "ordinary landing");
                }
                else Assert.True(c.OwnedCount == 0 && b.Writes == before && b.NativeHeight == native && b.Places == 0, fault);
                b.View = new object();
                b.Risk = null;
                Assert.True(state.Resume(c, b, "later", State(), 1, true) != null && c.OwnedCount == 0, "no late retry");
            }
        }

        public static void ReplacementPlacementDoesNotCarryAContactAcrossViewsOrScenes()
        {
            foreach (string mode in new[] { "same", "higher", "stacked", "scene", "foreign" })
            {
                var flight = new FlightController(new AltitudeLimits(0.5f, 9f));
                var body = new Body();
                int released = 0;
                flight.Changed += e => { if (e.Kind == "released") released++; };
                Assert.True(flight.TryTakeOff(body, 0.5f) == null, "takeoff");
                body.InScene = false;
                Assert.True(flight.ReleaseAll(ReleaseReason.Disabled) == 1 && body.NativeHeight == 0f, "await view");
                for (int i = 0; i < 120; i++) flight.Tick();
                Assert.True(flight.OwnedCount == 1 && released == 0, "never time out");
                if (mode == "scene") body.Area = new object();
                else body.View = new object();
                body.InScene = true;
                body.Feet = mode == "same" ? 0f : 2f;
                body.Floor = mode == "higher" || mode == "scene" ? 2f : 0f;
                if (mode == "foreign") body.WriteCarrier(1.75f);
                if (mode == "stacked")
                {
                    flight.Tick();
                    Assert.True(flight.OwnedCount == 1 && body.Feet == 2f, "lower floor alone cannot win");
                    body.Floor = 2f;
                }
                flight.Tick();
                flight.Tick();
                Assert.True(released == 1 && flight.OwnedCount == 0 && flight.ReleaseAll(ReleaseReason.Disabled) == 0, mode);
                Assert.True(mode == "foreign" ? body.NativeHeight == 1.75f && body.Places == 1
                    : body.Feet == body.Floor && body.NativeHeight == 0f && body.Places == 2, mode);
            }
        }

        private static void Takeover(string mode, bool paid = false)
        {
            var flight = new FlightController(new AltitudeLimits(0.5f, 9f));
            var body = new Body();
            var budget = new FakeBudget { ActingId = body.Id, Speed = 2f, Remaining = 6f };
            int released = 0;
            flight.Changed += e => { if (e.Kind == "released") released++; };
            Assert.Null(flight.TryTakeOff(body, 0.5f), mode);
            if (paid)
            {
                var turn = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget };
                body.DetachOnRestore = true;
                new FlightControls(flight, 0.5f, 1f).Execute(body, FlightCommand.Land, turn);
            }
            else
            {
                body.InScene = false;
                flight.ReleaseAll(ReleaseReason.Disabled);
            }
            Assert.True(body.NativeHeight == 0f && body.Writes == 2 && body.Places == 1 &&
                released == 0 && flight.PendingReleaseCount == 1, "restored, waiting for placement");

            if (mode != "absent") body.InScene = true;
            if (mode != "same") body.View = new object();
            body.Feet = body.Floor = 2f;
            float external = mode == "zero" ? 0f : 1.75f;
            if (mode != "value") flight.ObserveCarrierWrite(body.Id, external);
            body.WriteCarrier(external);
            if (external != 0 && mode != "same") Assert.True(!body.CanPlace, "replacement is ineligible");
            flight.Tick();
            int pendingAfterOne = flight.PendingReleaseCount;
            for (int i = 0; i < 120; i++) flight.Tick();
            int outstanding = flight.ReleaseAll(ReleaseReason.Unloaded);
            Assert.True(pendingAfterOne == 0 && outstanding == 0 && flight.OwnedCount == 0 && released == 1,
                mode + " first pending=" + pendingAfterOne + " unload=" + outstanding + " released=" + released);
            Assert.True(body.NativeHeight == external && body.Writes == 3 && body.Places == 1 && body.Feet == 2f,
                "foreign placement and carrier must be untouched");
            Assert.True(budget.Spent.Count == (paid ? 1 : 0) && budget.Remaining == (paid ? 5.75f : 6f),
                "only a completed voluntary descent can cost movement, once");
        }

        public static void ObservedTakeoverReleasesAnIneligibleReplacement() => Takeover("observed");
        public static void ChangedCarrierAloneReleasesAnIneligibleReplacement() => Takeover("value");
        public static void ASettledLandingCannotChargeAgainOnTakeover() => Takeover("paid", true);
        public static void ForeignOwnershipSurvivesViewAndValueChanges()
        {
            Takeover("absent");
            Takeover("same");
            Takeover("zero");
        }

        public static void AnUnknownRestorationNeverTimesOut()
        {
            var body = new Body();
            var flight = new FlightController(new AltitudeLimits(0.5f, 9f));
            Assert.Null(flight.TryTakeOff(body, 0.5f), "takeoff");
            body.InScene = false;
            flight.ReleaseAll(ReleaseReason.Disabled);
            body.Unreadable = true;
            for (int i = 0; i < 121; i++) flight.Tick();
            Assert.True(flight.ReleaseAll(ReleaseReason.Unloaded) == 1 && body.Writes == 2 && body.Places == 1,
                "unknown in absent scene");
            body.View = new object();
            body.InScene = true;
            body.Feet = body.Floor = 2f;
            flight.Tick();
            Assert.True(flight.OwnedCount == 1 && body.Writes == 2 && body.Places == 1, "still unreadable");
            body.Unreadable = false;
            flight.Tick();
            Assert.True(flight.OwnedCount == 0 && body.Writes == 2 && body.Places == 2 && body.Feet == 2f, "safe retry");
        }
        public static void ForecastUsesTheApprovedPieceEvenOnShortNativeLegs()
        {
            var points = new[] { new RoutePoint(0, 0, 0), new RoutePoint(2, 0, 0), new RoutePoint(2, 0, 6) };
            foreach (bool climbing in new[] { true, false })
            {
                float from = climbing ? 0.5f : 2.5f;
                var path = new Trajectory(points, from, 3f - from);
                path.Observe(1, 0, 0, false);
                float corner = path.Forecast(1, 2f, 0f, from, false);
                Assert.True(corner == (climbing ? 1f : 2f) && path.ProgressMetres == 0f, "no travel from a forecast");
                if (climbing) Assert.True(corner + 1.8f < 3.6f && corner + 1.8f > 2.7f, "lintel");
                path.Observe(1, 1, 0, true);
                Assert.True(path.Forecast(1, 1.5f, 0, path.Altitude, false) == path.AltitudeAt(1.5f), "early stop");
                float held = path.Altitude;
                path.Observe(1, 2, 0, true);
                Assert.True(path.Forecast(2, 2, 4, held, true) == held, "press");
                path.Rebase(held);
                Assert.True(path.Forecast(2, 2, 3, held, false) == path.AltitudeAt(5), "resume");
                path.EndHeightControl();
                Assert.True(path.Forecast(2, 2, 5, 1.75f, false) == 1.75f, "superseded");
            }
        }

        public static void AChangedFloorOrSlabRefusesOnlyTheVoluntaryDescent()
        {
            foreach (string hazard in new[] { FloorSafety.Missing, FloorSafety.Blocked })
            {
                var flight = new FlightController(new AltitudeLimits(0.5f, 9f));
                var controls = new FlightControls(flight, 0.5f, 1f);
                var body = new Body();
                var budget = new FakeBudget { ActingId = body.Id, Speed = 2f, Remaining = 6f };
                var turn = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget };
                Assert.True(flight.TryTakeOff(body, 4.5f) == null && controls.Quote(body, null, turn).Allowed, "clear preview");
                body.LandingRisk = hazard;
                var quote = controls.Quote(body, null, turn);
                var result = controls.Execute(body, FlightCommand.Land, turn);
                Assert.True(!quote.Allowed, "allowed");
                Assert.True(quote.Refusal == hazard, "quoted reason");
                Assert.True(result.Refusal == hazard, "refused reason");
                Assert.True(body.NativeHeight == FlightController.CarrierValue(4.5f), "held altitude");
                Assert.True(body.Writes == 1 && budget.Remaining == 6f && budget.Spent.Count == 0,
                    "unsafe descent must retain the flyer and all six seconds");
                body.LandingRisk = null;
                Assert.True(controls.Quote(body, null, turn).Allowed && controls.Execute(body, FlightCommand.Land, turn).Accepted
                    && System.Math.Abs(budget.Remaining - 3.75f) < 0.00001f && budget.Spent.Count == 1 && body.NativeHeight == 0f && flight.OwnedCount == 0,
                    "safe retry charges 4.5 m once");
                Assert.True(flight.TryTakeOff(body, 4.5f) == null, "next flight");
                body.LandingRisk = hazard;
                Assert.True(flight.ReleaseAll(ReleaseReason.SourceLost) == 0 && body.NativeHeight == 0f
                    && budget.Spent.Count == 1, "free cleanup never waits for an optional order to be safe");
            }
        }

        public static void ClearanceIsFreshAtBothWritesAndDoesNotHoldLandingHostage()
        {
            var flight = new FlightController(new AltitudeLimits(0.5f, 10f));
            var body = new Body();
            Assert.True(flight.TakeOffPrecheck(body, 5f) == null, "an earlier quote was clear");
            body.Risk = FloorSafety.Rebase;
            Assert.True(flight.TakeOffPrecheck(body, 5f) == body.Risk && flight.TryTakeOff(body, 5f) == body.Risk
                && body.Writes == 0 && flight.OwnedCount == 0, "unsafe takeoff");
            body.Risk = null;
            Assert.True(flight.TryTakeOff(body, 0.5f) == null && flight.AltitudePrecheck(body, 5f) == null, "low flight");
            body.Risk = FloorSafety.Blocked;
            Assert.True(flight.AltitudePrecheck(body, 5f) == body.Risk && flight.TrySetAltitude(body, 5f) == body.Risk
                && flight.OwnedAltitude(body.Id) == 0.5f && body.Writes == 1, "refuse the change without a write");
            Assert.True(flight.Land(body) && body.NativeHeight == 0f && body.Writes == 2, "landing remains available");
        }

        public static void APlaneInReachOfAMovementOrStandingRayDoesNotBecomeSupport()
        {
            Assert.True(FloorSafety.Support(-1.9792f, -1.9792f, 4.0662f, 0f) == FloorSafety.Rebase, "Tomb");
            Assert.True(FloorSafety.Support(1.3827f, 1.3827f, 9.0348f, 0f) == FloorSafety.Rebase, "chandelier");
            Assert.True(FloorSafety.Support(4f, 4f, 0f, 0f) == FloorSafety.Rebase, "lower story");
            Assert.True(FloorSafety.Support(4f, 0f, 0f, 0f) == FloorSafety.Missing, "lost support");
        }

        public static void EachStairUsesThePreviousContactInsteadOfAFlatTakeoffPlane()
        {
            float y = -1.2f;
            foreach (float rise in new[] { 0.11f, 0.16f, 0.3f, 0.31f, -0.24f, -0.28f })
            {
                float next = y + rise;
                Assert.True(FloorSafety.Support(y, next, next, 0.06f) == null, "ordinary step");
                y = next;
            }
        }

        public static void MissingContactsAndUnknownHeadroomAreNotClearance()
        {
            Assert.True(FloorSafety.Support(1f, null, 1f, 0f) != null, "low contact");
            Assert.True(FloorSafety.Support(1f, 1f, null, 0f) != null, "native fallback");
            Assert.True(FloorSafety.Support(1f, 1f, 1f, null) != null, "sphere");
            Assert.True(FloorSafety.Support(1f, float.NaN, 1f, 0f) != null, "invalid measurement");
            Assert.True(FloorSafety.Body(false, 2.3f, false) == null, "low flight");
            Assert.True(FloorSafety.Body(false, 3.1f, false) == FloorSafety.Unknown, "unknown");
            Assert.True(FloorSafety.Body(true, 10.8f, false) == null, "open sky");
            Assert.True(FloorSafety.Body(true, 2.3f, true) == FloorSafety.Blocked, "obstacle along a route");
        }
    }
}
