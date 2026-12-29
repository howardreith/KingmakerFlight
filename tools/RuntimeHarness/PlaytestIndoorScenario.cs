using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.View;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 B1/B2 (owner items 10 and 9), `s16-indoor`, exploration with destination controls on:
    /// <list type="bullet">
    /// <item>Capital tavern, an unverified interior: a Ctrl drag far above the indoor band stops at the flyer's headroom with
    /// a quiet label and reverses at once; the capped level order flies with no clearance refusal on the way; a climb key at
    /// the cap stops there instead of being refused; a level order through the doorway between the two rooms arrives.</item>
    /// <item>Vordakai's Tomb level one: from 2.5 m on the granted south approach, a level click on the north approach (the
    /// order Sprint 11 refused "too high for the archway") descends before the arch, passes low and arrives, with one notice.</item>
    /// </list>
    /// Clicks are the game's resolved ground handler with an injected pointer and floor point (no physical mouse).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PlaytestIndoor(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "injected pointer and floor point, resolved game ground click, API keys" };
            stages.Add(new JObject { ["label"] = "indoor", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("land after indoor", () => LandIfHeld(a, b)));
            yield return PlaytestTavern(a, b, record);
            LandIfHeld(a, b);
            yield return Seconds(1f);
            yield return PlaytestArch(a, b, record);
            evidence.WriteJson("indoor", record);
        }

        private IEnumerator PlaytestTavern(UnitEntityData a, UnitEntityData b, JObject record)
        {
            var tavern = new JObject();
            record["tavern"] = tavern;
            var site = CeilingPoints.All.Single(p => p.Id == "TV5");
            yield return VisitPoint(site, tavern);
            if (!(bool)tavern["loaded"]) { Check("indoor cap: tavern loaded with a hovering flyer", false, tavern); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            StartDestinationInput();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            if (!Beneath(new Vector3(site.X, site.Y, site.Z), site.Y, out RaycastHit start)) { Check("indoor cap: tavern loaded with a hovering flyer", false, tavern); yield break; }
            yield return WorldStart(a, start.point, "tavern", !playtestSpell);
            if (playtestSpell)
            {
                bool sourced = false;
                yield return PlaytestSource(a, tavern, r => sourced = r);
                if (!sourced) { Check("indoor cap: the flight source", false, tavern); yield break; }
            }
            var launch = Outcome(a, "ascend");
            // The takeoff takes about 0.45 game-s: waited for, not a fixed count of frames.
            for (float w = 0f; w < 4f && launch.Accepted && !ReachedStep(a, .5f); w += .1f) yield return Seconds(.1f);
            bool hovering = launch.Accepted && ReachedStep(a, .5f);
            tavern["hover"] = hovering;
            if (!hovering) { Check("indoor cap: tavern loaded with a hovering flyer", false, tavern); yield break; }

            // The common room, 2.5 m ahead of the doorway side: a Ctrl drag of 10 m worth of pointer travel.
            var room = CeilingPoints.All.Single(p => p.Id == "TV1");
            Vector3 goal = start.point + (new Vector3(room.X, start.point.y, room.Z) - start.point).normalized * 2.5f;
            if (Beneath(goal, start.point.y, out RaycastHit goalHit)) goal = goalHit.point;
            Camera camera = Game.GetCamera();
            Vector3 screen = camera.WorldToScreenPoint(goal);
            input.Ui = false;
            input.Ground = goal;
            input.X = screen.x;
            input.Y = screen.y;
            yield return Frames(4);
            input.Ctrl = true;
            yield return Frames(3);
            var heights = new JArray();
            for (int i = 0; i < 20; i++)
            {
                input.Y += 30f * Screen.height / 1080f;
                yield return Frames(2);
                heights.Add(product.AimTarget);
            }
            yield return Frames(6);
            float capped = product.AimTarget ?? -1f;
            string label = product.AimLabel ?? "";
            tavern["dragHeights"] = heights;
            tavern["capped"] = capped;
            tavern["label"] = label;
            tavern["redAtCap"] = product.AimDrawnRefused;
            input.Y -= 18f * Screen.height / 1080f; // about 0.3 m back down
            yield return Frames(4);
            float reversed = product.AimTarget ?? -1f;
            tavern["reversed"] = reversed;
            input.Y += 18f * Screen.height / 1080f;
            yield return Frames(4);
            evidence.Shot("indoor-cap");
            bool cap = capped > .5f && capped < 3f - 1.5f && label.Contains("indoor limit") && reversed < capped - .1f && !product.AimDrawnRefused
                && Math.Abs((product.AimTarget ?? -1f) - capped) < .02f;
            Check("indoor cap: a drag far above the indoor band stops at the headroom with a quiet label and reverses at once", cap, tavern);

            // The capped order: released Ctrl, one click, flown with no clearance refusal on the way.
            input.Ctrl = false;
            yield return Frames(3);
            int orders = product.AimOrdersCommitted;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, goal, 0, false, false);
            var orderSeen = new JArray();
            tavern["orderMessages"] = orderSeen;
            yield return PlaytestSettle(a, 8f, orderSeen);
            tavern["orderMessage"] = product.PlayerMessage;
            tavern["orderHeight"] = product.OwnedAltitude(a);
            tavern["orderTravel"] = (a.Position - start.point).To2D().magnitude;
            bool flew = product.AimOrdersCommitted == orders + 1 && Math.Abs((product.OwnedAltitude(a) ?? -1f) - capped) < .02f
                && (float)tavern["orderTravel"] > 2f && !orderSeen.Any(m => ((string)m).Contains("clearance") || ((string)m).Contains("unverified"));
            Check("indoor order: the capped level order flies to its point with no clearance refusal", flew, tavern);

            // A climb key at the cap stops there.
            var climb = Outcome(a, "ascend");
            yield return Frames(6);
            tavern["climbKey"] = climb?.Refusal ?? climb?.Text;
            Check("indoor key: a climb key at the cap stops there and says so", climb != null && !climb.Accepted
                && (climb.Refusal ?? "").Contains("indoor limit") && Math.Abs((product.OwnedAltitude(a) ?? -1f) - capped) < .02f, tavern);

            // Through the doorway between the rooms, level at the cap.
            var back = CeilingPoints.All.Single(p => p.Id == "TV6");
            Vector3 beyond = new Vector3(back.X, back.Y, back.Z);
            if (Beneath(beyond, back.Y, out RaycastHit beyondHit)) beyond = beyondHit.point;
            screen = camera.WorldToScreenPoint(beyond);
            input.Ground = beyond;
            input.X = screen.x;
            input.Y = screen.y;
            yield return Seconds(.6f);
            tavern["doorLabel"] = product.AimLabel;
            orders = product.AimOrdersCommitted;
            Vector3 before = a.Position;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, beyond, 0, false, false);
            // Pro review R21: where the course lands for the doorway, a 10 s pause during the landing (its deadline runs on game
            // time, so the course goes on after the pause).
            for (float w = 0f; w < 10f && (string)product.Optional("CourseStepNow") != "landing" && product.AimOrdersCommitted == orders; w += Time.unscaledDeltaTime) yield return null;
            for (float w = 0f; w < 10f && (string)product.Optional("CourseStepNow") != "landing" && (string)product.Optional("CourseStepNow") != null; w += Time.unscaledDeltaTime) yield return null;
            tavern["stepAtPause"] = (string)product.Optional("CourseStepNow");
            if ((string)tavern["stepAtPause"] == "landing")
            {
                Game.Instance.IsPaused = true;
                yield return SecondsRealtime(10f);
                Game.Instance.IsPaused = false;
                tavern["landingPaused"] = true;
            }
            // The door's clip (the finish line's matched clips): the course through the doorway as it is carried out.
            var doorClip = new ClipRecorder(720, .8f);
            ClipRecorder.CloseHoverTooltips();
            float clipStart = Time.realtimeSinceStartup;
            yield return doorClip.Record(14f, 3, () => Time.realtimeSinceStartup - clipStart > 3f && product.AimLegCount == 0
                && a.View?.AgentASP?.IsReallyMoving != true && !PlaytestStaged());
            yield return PlaytestSettle(a, 6f);
            tavern["doorClipBytes"] = doorClip.Save(System.IO.Path.Combine(evidence.Directory, "clips", "door.gif"));
            tavern["doorMessage"] = product.PlayerMessage;
            tavern["doorTravel"] = (a.Position - before).To2D().magnitude;
            tavern["doorRest"] = (a.Position - beyond).To2D().magnitude;
            tavern["doorHeight"] = product.OwnedAltitude(a);
            PlaytestPassageDiagnostics(tavern);
            tavern["landWalk"] = (string)product.Optional("LandWalkStage");
            tavern["landWalks"] = (int?)product.Optional("LandWalksCompleted");
            // Flown through, or (where even the lowest hover does not fit) flown to the near side, landed and walked through.
            // Where the course lands, the 10 s pause during its landing must not end it (R21).
            Check("indoor doorway: a level order through the tavern doorway arrives without height keys, landing to walk through when it must (a 10 s pause during the landing)",
                product.AimOrdersCommitted == orders + 1 && (float)tavern["doorRest"] < .6f && ((string)tavern["landWalk"] != "done" || (bool?)tavern["landingPaused"] == true)
                && (product.OwnedAltitude(a).HasValue || ((string)tavern["landWalk"] == "done" && LandedState(a))), tavern);
            // Pro review R20 · at the indoor limit across a sill, exploration.
            var sill = new JObject();
            tavern["sill"] = sill;
            yield return PlaytestSill(a, input, null, sill);
            CheckWhen((bool?)sill["found"] == true && ((float?)sill["cap"] ?? 0f) > 1f, "the flyer at the indoor limit (the climb keys reached it) and a level line across a sill or ramp 2-10 cm high in the room",
                "indoor sill: a level order at the indoor limit across a sill or ramp arrives in one order without landing, as high as the passage allows, and one climb-key press reaches the limit again",
                () => SillCrossed(sill), sill);
            AimInjector.Destination = null;
            yield return PlaytestCeilingTeleport(a, beyond, capped, tavern);
        }

        // Pro review R20: a level order at the indoor limit across a sill or ramp (the floor rising 2 to 10 cm on the way) reaches
        // its destination; it may finish a few centimetres lower (the climb back stays 5 cm under the caps). The flyer is
        // raised to the limit with the climb key; the floor is searched within 6 m for such a rise along a clear line.
        // The climb key pressed until it is refused (at the indoor limit, or by a check), from a takeoff if grounded.
        private IEnumerator ClimbToLimit(UnitEntityData a, JArray climbs)
        {
            if (!product.OwnedAltitude(a).HasValue)
            {
                var up = Outcome(a, "ascend");
                for (float w = 0f; w < 4f && up.Accepted && !ReachedStep(a, .5f); w += .1f) yield return Seconds(.1f);
            }
            for (int press = 0, early = 0; press < 8; press++)
            {
                var step = Outcome(a, "ascend");
                climbs.Add(step?.Refusal ?? step?.Text);
                yield return Seconds(1.2f);
                // A press while the takeoff still settles is refused by the product's rule ("wait for a safe height"; s17-h6
                // 20261225T090238Z): pressed again, up to three times.
                if (step != null && !step.Accepted && (step.Refusal ?? "").Contains("safe height") && early++ < 3) continue;
                if (step == null || !step.Accepted) break;
            }
        }

        // The level order across a sill from where the flyer hovers. With climb false the flyer is already at the limit (the
        // pilot-on cell reaches it out of combat: the second freeze's review, finding 3), and only the height is read.
        // Codex round 4 (R3-F5): the current flight's binding as the product's registry resolves it: its token, the buff it is
        // bound to, that buff's owner, and whether it is among the flyer's active sources (as SourceWatch reads it).
        private JObject FlightBinding(UnitEntityData a)
        {
            string token = product.SourcedFlightOf(a);
            var bound = product.BoundSourceBuff(a) as Kingmaker.UnitLogic.Buffs.Buff;
            bool active = bound != null && product.ActiveSourceBuffs(a).Any(x => ReferenceEquals(x, bound));
            return new JObject
            {
                ["token"] = token != null,
                ["bound"] = bound?.Blueprint?.name,
                ["ownerIsFlyer"] = bound != null && bound.Owner?.Unit == a,
                ["active"] = active,
                ["available"] = product.ActiveFlightSource(a),
            };
        }

        private static bool BoundWings(JObject binding) => binding != null && QualifyRules.BoundToIntendedSource((bool?)binding["token"] == true,
            (string)binding["bound"], (bool?)binding["ownerIsFlyer"] == true, (bool?)binding["active"] == true, "BuffWings");

        private IEnumerator PlaytestSill(UnitEntityData a, DestinationSample input, TurnController turn, JObject row, bool climb = true)
        {
            var climbs = new JArray();
            row["climb"] = climbs;
            if (climb) yield return ClimbToLimit(a, climbs);
            float cap = product.OwnedAltitude(a) ?? -1f;
            row["cap"] = cap;
            row["pilot"] = product.PilotEnabled;
            Vector3 from = GroundOf(a);
            Vector3? end = null;
            float bestRise = 0f;
            for (int k = 0; k < 24; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward;
                float rise = 0f;
                bool clear = true;
                Vector3 last = from;
                for (float d = .2f; d <= 6f && clear; d += .2f)
                {
                    Vector3 probe = from + dir * d;
                    if (!Beneath(probe + Vector3.up * .5f, from.y, out RaycastHit hit)) { clear = false; break; }
                    var node = ObstacleAnalyzer.GetNearestNode(hit.point);
                    if (node.node == null || !node.node.Walkable || (node.clampedPosition - hit.point).To2D().magnitude > .2f) { clear = false; break; }
                    if (Physics.Linecast(from + Vector3.up * 1f, hit.point + Vector3.up * 1f, NativeProbe.GroundMask)) { clear = false; break; }
                    // R32: the body itself, flown at the limit, must fit along the line (a jamb beside it is seen by the route
                    // check's capsule and by no lower height): a capsule of the flyer's radius and height cast from the last
                    // probe to this one.
                    float radius = a.Corpulence, tall = Math.Max(2f * radius, 1.8f * (a.View?.GetSizeScale() ?? 1f));
                    Vector3 lo = Vector3.up * (cap + radius + .03f), hi = Vector3.up * (cap + tall - radius);
                    Vector3 shift = hit.point - last;
                    if (shift.sqrMagnitude > .0001f && Physics.CapsuleCast(last + lo, last + hi, radius, shift.normalized, shift.magnitude, NativeProbe.GroundMask))
                    { clear = false; break; }
                    rise = Math.Max(rise, hit.point.y - from.y);
                    last = hit.point;
                    // An end clear of walls and furniture (0.7 m around at chest height), on the start's level.
                    if (d >= 3f && rise >= .02f && rise <= .10f && Mathf.Abs(hit.point.y - from.y) < .05f && rise > bestRise
                        && !Physics.CheckSphere(hit.point + Vector3.up * 1f, .7f, NativeProbe.GroundMask)) { bestRise = rise; end = hit.point; }
                }
            }
            row["rise"] = bestRise;
            row["found"] = end.HasValue;
            if (!end.HasValue || cap < 0f) yield break;
            row["end"] = end.Value.ToString("F2");
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(end.Value);
            input.Ui = false;
            input.Ctrl = false;
            input.Ground = end.Value;
            input.X = screen.x;
            input.Y = screen.y;
            int quotesBefore = (int?)product.Optional("QuoteCount") ?? -1;
            double quoteMsBefore = (double?)product.Optional("QuoteMilliseconds") ?? -1.0;
            yield return Seconds(.8f);
            row["drawnLabel"] = product.AimLabel;
            // R44: the quote's cost on this route (quotes worked out while the preview rested, and their time).
            if (quotesBefore >= 0)
            {
                int quoted = ((int?)product.Optional("QuoteCount") ?? 0) - quotesBefore;
                double spent = ((double?)product.Optional("QuoteMilliseconds") ?? 0.0) - quoteMsBefore;
                row["quoteCost"] = new JObject { ["quotes"] = quoted, ["ms"] = spent, ["msPerQuote"] = quoted > 0 ? spent / quoted : (double?)null };
            }
            // R44: the preview's last sweep (its stations and the extra ones beside a step), and the counters that say whether a
            // recheck of the running order refused and whether the hold for the game's own moves absorbed it.
            row["previewSweep"] = new JObject { ["stations"] = (int?)product.Optional("LastSweepStations"), ["besideStep"] = (int?)product.Optional("LastSweepFine") };
            int rechecks = (int?)product.Optional("RecheckRefusals") ?? -1;
            int nativeDescents = (int?)product.Optional("NativePassageDescents") ?? -1, nativeLandings = (int?)product.Optional("NativePassageLandings") ?? -1;
            int committed = product.AimOrdersCommitted;
            // Codex round 6 (R2-F3): the routed sweep's cost on this route, side by side with and without R44's fine stations, in
            // this build (after the preview's own readings above, before the click).
            row["routeCost"] = product.LabRouteCost(a);
            // Codex round 3 (R3-F5): the order's prerequisites read again after the preview's wait, as the click is made: the
            // flight source Flight holds, the pilot, the height against the limit, and the acting turn with its movement.
            row["atOrder"] = new JObject
            {
                ["source"] = product.ActiveFlightSource(a),
                ["sources"] = new JArray(product.ActiveSourceNames(a) ?? new string[0]),
                ["pilot"] = product.PilotEnabled,
                ["height"] = product.OwnedAltitude(a),
                ["ownTurn"] = turn == null || (turn.Unit == a && ReferenceEquals(CurrentTurn, turn)),
                ["movement"] = turn == null ? -1f : turn.GetRemainingTime() * a.CurrentSpeedMps,
                ["binding"] = FlightBinding(a),
            };
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, end.Value, 0, false, false);
            yield return Seconds(.5f);
            // The order as committed (a straight order says "climbing/descending to ... on the way"; a course "following the
            // planned course").
            row["clickMessage"] = product.PlayerMessage;
            if (product.AimOrdersCommitted == committed && (product.PlayerMessage ?? "").Contains("click again"))
            {
                // Round 4 (R3-F5): the confirmation's prerequisites read as it is made, like the order's.
                row["atConfirm"] = new JObject
                {
                    ["binding"] = FlightBinding(a),
                    ["pilot"] = product.PilotEnabled,
                    ["height"] = product.OwnedAltitude(a),
                    ["ownTurn"] = turn == null || (turn.Unit == a && ReferenceEquals(CurrentTurn, turn)),
                };
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, end.Value, 0, false, false);
                row["confirmedAgain"] = true;
            }
            // R32 (Q2 as answered): one order, no landing on the way.
            bool landed = false;
            for (float w = 0f; w < 20f && (product.AimLegCount > 0 || product.AimCommitPending || product.Optional("CourseStepNow") != null); w += .1f)
            {
                if (product.AimOrdersCommitted > committed && !product.OwnedAltitude(a).HasValue) landed = true;
                yield return Seconds(.1f);
            }
            yield return Seconds(.5f);
            row["committed"] = product.AimOrdersCommitted - committed;
            row["message"] = product.PlayerMessage;
            row["recheck"] = new JObject
            {
                ["refusals"] = rechecks < 0 ? (int?)null : ((int?)product.Optional("RecheckRefusals") ?? 0) - rechecks,
                ["last"] = (string)product.Optional("LastRecheckRefusal"),
                ["nativeDescents"] = nativeDescents < 0 ? (int?)null : ((int?)product.Optional("NativePassageDescents") ?? 0) - nativeDescents,
                ["nativeLandings"] = nativeLandings < 0 ? (int?)null : ((int?)product.Optional("NativePassageLandings") ?? 0) - nativeLandings,
            };
            // S17: where the sweep refused and the caps it planned from (the planner/sweep disagreement at the sill).
            PlaytestPassageDiagnostics(row);
            row["rest"] = (GroundOf(a) - end.Value).To2D().magnitude;
            row["height"] = product.OwnedAltitude(a);
            row["landed"] = landed || !product.OwnedAltitude(a).HasValue;
            row["underLimit"] = product.OwnedAltitude(a).HasValue ? (JToken)(cap - product.OwnedAltitude(a).Value) : null;
            // One press of the climb key afterwards reaches the limit again (the player's rule).
            if (product.OwnedAltitude(a).HasValue && turn == null)
            {
                var press = Outcome(a, "ascend");
                row["climbKey"] = press?.Refusal ?? press?.Text;
                for (float w = 0f; w < 4f && !ReachedStep(a, cap); w += .1f) yield return Seconds(.1f);
                yield return Seconds(.3f);
                row["afterClimbKey"] = product.OwnedAltitude(a);
            }
            input.Ui = true;
        }

        // R32 (Q2 as answered): one order, no landing, arrival, an end height between the minimum hover and the limit, and (out
        // of combat, where the cell presses it) one climb-key press back to the limit. How far under the limit it ended is
        // recorded ("underLimit"), not bounded.
        private static bool SillCrossed(JObject row) =>
            (bool?)row["found"] == true && (int?)row["committed"] == 1 && ((float?)row["rest"] ?? 9f) < .6f && (bool?)row["landed"] != true
            && ((float?)row["height"] ?? -1f) >= .5f - .001f && ((float?)row["height"] ?? 9f) <= ((float?)row["cap"] ?? -1f) + .01f
            && (row["climbKey"] == null || ((float?)row["afterClimbKey"] ?? -1f) >= ((float?)row["cap"] ?? 9f) - .01f);

        // Pro review R14/R23 · Dimension Door pinned well above the tavern's ceiling, by a raw Ctrl press and upward mouse
        // motion in the game's point targeting: the arrival is lowered to the indoor limit there (the headroom settlement).
        private IEnumerator PlaytestCeilingTeleport(UnitEntityData a, Vector3 here, float capped, JObject tavern)
        {
            var ceiling = new JObject();
            tavern["ceilingTeleport"] = ceiling;
            if (!product.OwnedAltitude(a).HasValue)
            {
                var up = Outcome(a, "ascend");
                ceiling["takeoff"] = up?.Refusal ?? up?.Text;
                for (float w = 0f; w < 4f && up.Accepted && !ReachedStep(a, .5f); w += .1f) yield return Seconds(.1f);
            }
            ceiling["airborne"] = product.OwnedAltitude(a).HasValue;
            var door = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintAbility>()
                .Where(x => x.GetComponent<AbilityCustomDimensionDoor>() != null)
                .OrderBy(x => x.name == "DimensionDoorCasterOnly" ? 0 : x.name == "DimensionDoor" ? 1 : 2).FirstOrDefault();
            var doorFact = door == null ? null : a.Descriptor.AddFact(door) as Ability;
            var counter = new CastCounter { Caster = a };
            EventBus.Subscribe(counter);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("ceiling teleport", () =>
            {
                EventBus.Unsubscribe(counter);
                product.ClearRawInput();
                try { Game.Instance.SelectedAbilityHandler.DropAbility(); } catch (Exception) { }
            }));
            // A floor point 2 m from the flyer in the same room (walkable, nothing between at chest height).
            Vector3 from = GroundOf(a);
            Vector3? target = null;
            for (int k = 0; k < 16 && !target.HasValue; k++)
            {
                Vector3 probe = from + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * 2f;
                if (!Beneath(probe + Vector3.up * .5f, from.y, out RaycastHit hit)) continue;
                var node = ObstacleAnalyzer.GetNearestNode(hit.point);
                if (node.node == null || !node.node.Walkable || (node.clampedPosition - hit.point).magnitude > .2f || Mathf.Abs(hit.point.y - from.y) > .3f) continue;
                if (Physics.Linecast(from + Vector3.up * 1f, hit.point + Vector3.up * 1f, NativeProbe.GroundMask)) continue;
                target = hit.point;
            }
            ceiling["found"] = target.HasValue && doorFact != null;
            if (!target.HasValue || doorFact == null || !product.OwnedAltitude(a).HasValue)
            {
                Check("indoor teleport: Dimension Door pinned above the tavern's ceiling arrives lowered to the indoor limit there", false, ceiling);
                yield break;
            }
            Focus(a);
            yield return Frames(4);
            var handler = Game.Instance.SelectedAbilityHandler;
            int lowered = (int?)product.Optional("RelocationsLowered") ?? 0, casts = counter.Casts;
            // s17-h8 (20261225T122949Z): the scenario's aim injector was still running with no destination, so it gave Flight
            // a floor point of (0, 0, 0) every frame and the teleport aim named the origin. Paused for the cell: the pointer is
            // the game's (raw input) and the floor point is the game's reading under it.
            bool injecting = AimInjector.Running;
            AimInjector.Running = false;
            yield return Frames(2);
            handler.SetAbility(doorFact.Data);
            yield return RawTeleportPin(target.Value, 240f, ceiling);
            float pin = PinHeight((string)ceiling["pinnedState"]) ?? -1f;
            ceiling["clicked"] = RawTeleportClick(handler, ceiling);
            yield return Frames(2);
            product.ClearRawInput();
            AimInjector.Running = injecting;
            for (float w = 0f; w < 6f && counter.Casts == casts; w += .1f) yield return Seconds(.1f);
            yield return Seconds(2f);
            ceiling["pin"] = pin;
            ceiling["capped"] = capped;
            ceiling["casts"] = counter.Casts - casts;
            ceiling["offset"] = (a.Position - target.Value).To2D().magnitude;
            ceiling["owned"] = product.OwnedAltitude(a);
            ceiling["lowered"] = ((int?)product.Optional("RelocationsLowered") ?? 0) - lowered;
            ceiling["lastTeleport"] = (string)product.Optional("LastTeleport");
            ceiling["message"] = product.PlayerMessage;
            try { handler.DropAbility(); Game.Instance.ClickEventsController.ClearPointerMode(); } catch (Exception) { }
            float owned = product.OwnedAltitude(a) ?? -1f;
            Check("indoor teleport: Dimension Door pinned above the tavern's ceiling arrives lowered to the indoor limit there",
                (int)ceiling["casts"] == 1 && (float)ceiling["offset"] < 1.5f && pin > capped + .5f && (int)ceiling["lowered"] == 1
                && owned >= .5f - .01f && owned <= capped + .05f, ceiling);
        }

        private IEnumerator PlaytestArch(UnitEntityData a, UnitEntityData b, JObject record)
        {
            var arch = new JObject();
            record["arch"] = arch;
            var site = CeilingPoints.All.Single(p => p.Id == "VT2");
            yield return VisitPoint(site, arch);
            if (!(bool)arch["loaded"]) { Check("indoor arch: a high level order descends before the arch and arrives", false, arch); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            // The input injector again: loading the arch's area destroyed the tavern's (an area change destroys scene objects).
            StartInjector();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            yield return WorldStart(a, South, "arch", !playtestSpell);
            var launch = Outcome(a, "ascend");
            yield return Frames(12);
            // 2.5 m on the granted approach, as Sprint 11's crossing does (an API altitude: free out of combat).
            arch["setup"] = product.TrySetAltitude(a, 2.5f);
            yield return Seconds(2.5f);
            bool high = launch.Accepted && ReachedStep(a, 2.5f);
            arch["high"] = high;
            if (!high) { Check("indoor arch: a high level order descends before the arch and arrives", false, arch); yield break; }
            Camera camera = Game.GetCamera();
            Focus(a);
            yield return Frames(6);
            Vector3 screen = camera.WorldToScreenPoint(North);
            input.Ui = false;
            input.Ground = North;
            input.X = screen.x;
            input.Y = screen.y;
            yield return Seconds(.6f);
            arch["label"] = product.AimLabel;
            arch["previewTarget"] = product.AimTarget;
            // Why no preview, where none is drawn (the destination controls, the pointer mode, Flight's last word).
            arch["destinations"] = product.DestinationControls;
            arch["pointerMode"] = Game.Instance.ClickEventsController?.Mode.ToString();
            arch["selected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count;
            arch["source"] = product.ActiveFlightSource(a);
            arch["traceBefore"] = new JArray((product.AimTrace ?? new string[0]).Reverse().Take(8).Reverse().Cast<object>().ToArray());
            int orders = product.AimOrdersCommitted;
            int archLogBefore = ((string[])product.Optional("CombatLogRecent") ?? new string[0]).Length;
            Vector3 before = a.Position;
            var heights = new JArray();
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, North, 0, false, false);
            arch["groundClick"] = (string)product.Optional("LastGroundClick");
            float end = Time.realtimeSinceStartup + 14f;
            yield return Frames(2);
            while (Time.realtimeSinceStartup < end && (product.AimLegCount > 0 || a.View?.AgentASP?.IsReallyMoving == true || PlaytestStaged()))
            {
                yield return new WaitForEndOfFrame();
                heights.Add(new JArray(Math.Round((a.Position - before).To2D().magnitude, 3), Math.Round(product.OwnedAltitude(a) ?? -1f, 3), Math.Round(a.Position.z, 3)));
            }
            yield return Frames(6);
            arch["samples"] = heights;
            arch["message"] = product.PlayerMessage;
            arch["rest"] = (a.Position - North).To2D().magnitude;
            arch["final"] = product.OwnedAltitude(a);
            PlaytestPassageDiagnostics(arch);
            arch["combatLog"] = new JArray(((string[])product.Optional("CombatLogRecent") ?? new string[0]).Cast<object>().ToArray());
            // Under the arch (z between -52 and -50) the flyer must already be low; past it, the order climbs back toward its
            // 2.5 m where the corridor allows (Pro review R4), to the height its one notice names.
            var underArch = heights.Where(h => (float)h[2] > -52f && (float)h[2] < -50f).Select(h => (float)h[1]).ToList();
            arch["underArchMax"] = underArch.Count == 0 ? (JToken)null : underArch.Max();
            // S2-1: the arch's own notice, written after its click (an earlier course's notice must not stand for it).
            var archNotices = ((JArray)arch["combatLog"]).Select(l => (string)l).Skip(Math.Min(archLogBefore, ((JArray)arch["combatLog"]).Count)).Where(l => l.Contains("to pass the")).ToList();
            arch["notices"] = archNotices.Count;
            string notice = archNotices.Count == 1 ? archNotices[0] : null;
            arch["notice"] = notice;
            float climbed = -1f;
            int back = notice?.IndexOf("climbs back to ", StringComparison.Ordinal) ?? -1;
            if (back >= 0) float.TryParse(notice.Substring(back + 15).Split(' ')[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out climbed);
            arch["climbBack"] = climbed;
            float final = product.OwnedAltitude(a) ?? -1f;
            bool crossed = product.AimOrdersCommitted == orders + 1 && (float)arch["rest"] < .6f && final > 0f
                && underArch.Count > 0 && underArch.Max() < 2.4f && notice != null
                && (back >= 0 ? Math.Abs(final - climbed) < .05f && climbed > underArch.Max() + .1f : final <= underArch.Max() + .02f);
            Check("indoor arch: a high level order descends before the arch, passes low, climbs back where it can and arrives", crossed, arch);

            // Pro review R26 · the arch in turn-based combat: back across it from the north side at 2.5 m on the flyer's turn,
            // charged what it was quoted.
            var turnRow = new JObject();
            record["archTurn"] = turnRow;
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, North + (North - South).normalized * 7f);
            TurnController turn = null;
            if (enemy != null)
            {
                enemy.IsBrainActive = false;
                RaiseHitPoints(enemy);
                RaiseHitPoints(a);
                EnableTurnBased();
                StartCombat(enemy, a);
                var wait = new JArray();
                turnRow["combat"] = wait;
                yield return WaitForTurnBased(45f, wait);
                for (int round = 0; round < 4 && turn?.Unit != a; round++)
                    yield return FlyerTurn(a, turn, found => turn = found);
                // Codex round 4 (R2-F8): no selection call of the lab's on this path; the game selects the acting unit.
                yield return Seconds(.5f);
            }
            bool ownTurn = turn?.Unit == a && ReferenceEquals(CurrentTurn, turn) && product.OwnedAltitude(a).HasValue;
            turnRow["ownTurn"] = ownTurn;
            if (ownTurn) turnRow["leftAtTurn"] = turn.GetRemainingTime() * a.CurrentSpeedMps;
            if (ownTurn && !ReachedStep(a, 2.5f))
            {
                turnRow["climb"] = product.TrySetAltitude(a, 2.5f);
                yield return Seconds(3f);
            }
            // R2a (20261226T045622Z, 055446Z): the turn had passed to Baron by the click. Whose turn it is after the climb, and
            // once the flyer's next turn if it had passed (the order is then given on that turn).
            if (ownTurn)
            {
                turnRow["turnAfterClimb"] = CurrentTurn?.Unit?.CharacterName;
                turnRow["leftAfterClimb"] = ReferenceEquals(CurrentTurn, turn) ? turn.GetRemainingTime() * a.CurrentSpeedMps : -1f;
                if (!ReferenceEquals(CurrentTurn, turn))
                {
                    TurnController lost = turn;
                    turn = null;
                    for (int round = 0; round < 2 && turn?.Unit != a; round++)
                        yield return FlyerTurn(a, lost, found => turn = found);
                    yield return Seconds(.5f);
                    ownTurn = turn?.Unit == a && ReferenceEquals(CurrentTurn, turn) && product.OwnedAltitude(a).HasValue;
                    turnRow["ownTurnAgain"] = ownTurn;
                    if (ownTurn) turnRow["leftAtTurnAgain"] = turn.GetRemainingTime() * a.CurrentSpeedMps;
                }
            }
            turnRow["heightBefore"] = product.OwnedAltitude(a);
            var turnHeights = new JArray();
            if (ownTurn)
            {
                // S17: the passage note before this order (a note left from the exploration cell is not this order's).
                turnRow["passageBefore"] = (string)product.Optional("PassageDecision");
                turnRow["fiveFootStep"] = turn?.EnabledFiveFootStep;
                screen = camera.WorldToScreenPoint(South);
                input.Ui = false;
                input.Ground = South;
                input.X = screen.x;
                input.Y = screen.y;
                yield return Seconds(.8f);
                turnRow["label"] = product.AimLabel;
                turnRow["quoted"] = product.AimCostMetres;
                float speed = a.CurrentSpeedMps, left = turn.GetRemainingTime();
                int turnOrders = product.AimOrdersCommitted;
                Vector3 from = a.Position;
                // R39 (s17-g 20261224T143304Z): at the click Flight no longer held the flyer airborne ("no flyer to aim for (not
                // held airborne)") although it read 2.5 m 1.3 s before. What Flight holds at the click, and its latest events.
                // R39/R40 (s17-j 20261224T170217Z): the click ran with nothing selected ("0 selected") and threw inside the game's
                // own handler (Flight's guarded patches counted no error). The flyer is selected before the click; a selection
                // other than the flyer alone is this cell's missing precondition.
                // Codex round 3 (R2-F8): no selection call of the lab's. On the flyer's own turn the game selects the acting unit
                // itself; that is waited for up to 3 s ("game"), then the flyer is clicked through the game's pointer ("pointer").
                // Which one selected her is recorded; a selection made any other way is not a player's.
                turnRow["selectBranch"] = "none";
                // Round 4: a selection left from before (the lab selected her out of combat) is cleared first, so a selection
                // that follows is the game's own (or the pointer's below), never one the lab made earlier.
                foreach (var selected in Game.Instance.UI.SelectionManager.SelectedUnits.ToList()) Game.Instance.UI.SelectionManager.UnselectUnit(selected);
                turnRow["selectedAfterClear"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count;
                yield return null;
                for (float w = 0f; w < 3f && !(Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == a); w += .25f)
                    yield return Seconds(.25f);
                if (Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == a)
                    turnRow["selectBranch"] = "game";
                // R47: still not the flyer alone, it is selected as a player selects it: the game's own pointer clicks it.
                if (!(Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == a))
                {
                    var selectClick = new JObject();
                    turnRow["playerSelect"] = selectClick;
                    // s17-h7 (20261225T105930Z): the flyer was off screen; the camera is brought to it first, as a player does.
                    if (!UnitOnScreen(a, out Vector2 flyerAt))
                    {
                        Focus(a);
                        yield return Seconds(.4f);
                    }
                    var tries = new JArray();
                    selectClick["tries"] = tries;
                    if (UnitUnderPointer(a, out flyerAt, tries)) yield return PlayerClickAt(flyerAt, .3f, selectClick);
                    else selectClick["notShown"] = "the flyer itself under the game's pointer";
                    yield return Seconds(.3f);
                    if (Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == a)
                        turnRow["selectBranch"] = "pointer";
                }
                // s17-h9 (20261225T140658Z, 140917Z): the select click found the flyer under the game's pointer, yet Baron stayed
                // selected; in turn-based combat the game's own unit click leaves selection alone and the acting turn's tick
                // selects its unit. Whose turn it is at the click, and whether the game lets the flyer be controlled, recorded.
                turnRow["turnUnitAtSelect"] = CurrentTurn?.Unit?.CharacterName;
                turnRow["leftAtSelect"] = ReferenceEquals(CurrentTurn, turn) ? turn.GetRemainingTime() * a.CurrentSpeedMps : -1f;
                turnRow["sameTurnAtSelect"] = ReferenceEquals(turn, CurrentTurn);
                turnRow["directlyControllable"] = a.IsDirectlyControllable;
                turnRow["pausedAtSelect"] = Game.Instance.IsPaused;
                turnRow["selectedAtClick"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count;
            // R2-F8: who is selected and whose turn it is at the click (any one selected unit, Baron included, was accepted).
            turnRow["flyerAloneSelected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == a;
            turnRow["flyerTurnAtClick"] = turn?.Unit == a && ReferenceEquals(CurrentTurn, turn);
                turnRow["selectedName"] = string.Join(",", Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u.CharacterName + (u == a ? " (the flyer)" : "")).ToArray());
                turnRow["heldAtClick"] = product.OwnedAltitude(a);
                turnRow["eventsBeforeClick"] = new JArray(((string[])product.RecentEvents() ?? new string[0]).Reverse().Take(10).Reverse().Cast<object>().ToArray());
                // S17 (s17-e 20261224T134156Z, 135326Z): this click threw a NullReferenceException inside the patched
                // handler. The exception and the last gate Flight's prefix reached are recorded and the cell goes on.
                // R47: the order is clicked as a player clicks it, through the game's own pointer (hovered, pressed, released).
                // Codex R2 (R2-F1): whether a Flight height change that adapts this order's own native walk for the passage
                // stopped that walk (the handoff counter across the row) and the order's retire and commit events, in order.
                int stoppedBefore = (int?)product.Optional("NativeWalksStoppedAtHandoff") ?? -1;
                var handoffTrace = product.Assembly.GetType("KingmakerFlight.Native.FlightApi").GetProperty("HandoffTrace");
                handoffTrace?.SetValue(null, true, null);
                var orderClick = new JObject();
                turnRow["playerClick"] = orderClick;
                Vector3 southScreen = camera.WorldToScreenPoint(South);
                if (!(southScreen.z > 0f && camera.pixelRect.Contains(southScreen)))
                {
                    // The camera between the flyer and the order's point, as a player scrolls to click it.
                    Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(Vector3.Lerp(GroundOf(a), South, .5f));
                    yield return Seconds(.4f);
                    southScreen = camera.WorldToScreenPoint(South);
                    orderClick["scrolled"] = true;
                }
                // The selection and the turn as the button goes down (R2-F8: read before the camera and hover waits, they could
                // differ at the press).
                Action<string> atPress = phase =>
                {
                    if (phase != "press") return;
                    orderClick["pressSelected"] = string.Join(",", Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u == a ? "the flyer" : u.CharacterName).ToArray());
                    orderClick["pressFlyerAlone"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == a;
                    orderClick["pressFlyerTurn"] = turn?.Unit == a && ReferenceEquals(CurrentTurn, turn);
                    orderClick["pressFrame"] = Time.frameCount;
                };
                if (southScreen.z > 0f && camera.pixelRect.Contains(southScreen)) yield return PlayerClickAt(southScreen, .3f, orderClick, atPress);
                else
                {
                    orderClick["offScreen"] = true;
                    try { Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, South, 0, false, false); }
                    catch (Exception exception) { turnRow["clickThrew"] = exception.GetType().Name + ": " + exception.Message; }
                }
                // S17 (s17-b 20261224T094238Z): who took the click (Flight's order or the game's own move) and why.
                turnRow["groundClick"] = (string)product.Optional("LastGroundClick");
                turnRow["groundClickErrors"] = (int?)product.Optional("GroundClickErrors");
                turnRow["groundClickError"] = (string)product.Optional("LastGroundClickError");
                turnRow["commandsAfterClick"] = a.Commands.Empty ? "empty" : string.Join(",", new[] { a.Commands.Standard, a.Commands.Move }.Where(c => c != null).Select(c => c.GetType().Name).ToArray());
                turnRow["moveAfterClick"] = a.Commands.Move == null ? null : a.Commands.Move.GetType().Name + (a.Commands.Move.CreatedByPlayer ? " player" : "");
                // R2a (20261226T055713Z): the course was dropped within this half second and no height was sampled; every frame
                // is sampled from the click, and the en-route recheck's own refusal read before a later preview can replace the
                // route reading.
                float shortly = Time.realtimeSinceStartup + .5f;
                while (Time.realtimeSinceStartup < shortly)
                {
                    yield return new WaitForEndOfFrame();
                    turnHeights.Add(new JArray(Math.Round((a.Position - from).To2D().magnitude, 3), Math.Round(product.OwnedAltitude(a) ?? -1f, 3), Math.Round(a.Position.z, 3)));
                }
                turnRow["recheckRefusal"] = (string)product.Optional("LastRecheckRefusal");
                turnRow["routeRefusalAfterClick"] = (string)product.Optional("RouteRefusalAt");
                turnRow["nativePassage"] = (string)product.Optional("LastNativePassage");
                turnRow["stageAfterClick"] = product.Optional("LandWalkStage") as string;
                if (product.AimOrdersCommitted == turnOrders && (product.PlayerMessage ?? "").Contains("click again"))
                {
                    // The player's second click, through the pointer as the first (R2-F8: a direct handler call before).
                    var again = new JObject();
                    turnRow["confirmedAgain"] = again;
                    southScreen = camera.WorldToScreenPoint(South);
                    // The confirmation's press witnessed as the first's (round 4): the actor and the turn as its button goes down.
                    Action<string> againAtPress = phase =>
                    {
                        if (phase != "press") return;
                        again["pressFlyerAlone"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == a;
                        again["pressFlyerTurn"] = turn?.Unit == a && ReferenceEquals(CurrentTurn, turn);
                    };
                    if (southScreen.z > 0f && camera.pixelRect.Contains(southScreen)) yield return PlayerClickAt(southScreen, .3f, again, againAtPress);
                    else again["offScreen"] = true;
                }
                float until = Time.realtimeSinceStartup + 16f;
                while (Time.realtimeSinceStartup < until && (product.AimLegCount > 0 || a.View?.AgentASP?.IsReallyMoving == true || PlaytestStaged()))
                {
                    yield return new WaitForEndOfFrame();
                    turnHeights.Add(new JArray(Math.Round((a.Position - from).To2D().magnitude, 3), Math.Round(product.OwnedAltitude(a) ?? -1f, 3), Math.Round(a.Position.z, 3)));
                }
                yield return Frames(6);
                turnRow["committed"] = product.AimOrdersCommitted - turnOrders;
                turnRow["spent"] = (left - turn.GetRemainingTime()) * speed;
                turnRow["message"] = product.PlayerMessage;
                // S17: why the course was not planned (s17-a 20261224T092139Z: no preview, then "too high for the archway").
                PlaytestPassageDiagnostics(turnRow);
                turnRow["rest"] = (a.Position - South).To2D().magnitude;
                turnRow["final"] = product.OwnedAltitude(a);
                turnRow["nativeWalksStoppedDuring"] = stoppedBefore < 0 ? (int?)null : ((int?)product.Optional("NativeWalksStoppedAtHandoff") ?? 0) - stoppedBefore;
                turnRow["handoffEvents"] = new JArray(((string[])product.Optional("HandoffEventLog") ?? new string[0])
                    .Where(e => e.Contains("|retire ") || e.Contains("|commit ") || e.Contains("|cancelled")).Cast<object>().ToArray());
                handoffTrace?.SetValue(null, false, null);
            }
            turnRow["samples"] = turnHeights;
            var underTurn = turnHeights.Where(h => (float)h[2] > -52f && (float)h[2] < -50f).Select(h => (float)h[1]).ToList();
            turnRow["underArchMax"] = underTurn.Count == 0 ? (JToken)null : underTurn.Max();
            float quotedTurn = (float?)turnRow["quoted"] ?? -1f, spentTurn = (float?)turnRow["spent"] ?? -1f;
            // R2-F8 (round 3): a player's reading only: selected by the game's own turn or the pointer, the order a pointer press
            // and release on the ground with the flyer alone selected on her own turn at the press, any second click the
            // pointer's as well.
            var pressed = turnRow["playerClick"] as JObject;
            var againClick = turnRow["confirmedAgain"] as JObject;
            bool playerInput = pressed != null && (int?)turnRow["selectedAfterClear"] == 0
                && QualifyRules.ArchPlayerInput((string)turnRow["selectBranch"], pressed["offScreen"] != null,
                (string)pressed["hovered"]?["handler"], (bool?)pressed["pressFlyerAlone"], (bool?)pressed["pressFlyerTurn"],
                againClick != null, (string)againClick?["hovered"]?["handler"], (bool?)againClick?["pressFlyerAlone"], (bool?)againClick?["pressFlyerTurn"]);
            CheckWhen(ownTurn && playerInput, "the flyer's own turn, selected by the game or the pointer, and the order a pointer click on the ground with the flyer alone selected at the press",
                "indoor arch turn: on the flyer's turn a high level order back across the arch descends before it, passes low, arrives and is charged what it was quoted", () =>
                ownTurn && (int?)turnRow["committed"] == 1 && ((float?)turnRow["rest"] ?? 9f) < .6f && underTurn.Count > 0 && underTurn.Max() < 2.4f
                && quotedTurn > 0f && Math.Abs(spentTurn - quotedTurn) <= .35f, turnRow);
            if (enemy != null)
            {
                enemy.Descriptor.Damage = enemy.Descriptor.Stats.HitPoints.ModifiedValue + 100;
                for (float w = 0f; w < 15f && Game.Instance.Player.IsInCombat; w += .25f) yield return SecondsRealtime(.25f);
            }
            AimInjector.Destination = null;
        }

        private void PlaytestPassageDiagnostics(JObject row)
        {
            row["passage"] = (string)product.Optional("PassageDecision");
            row["refusalAt"] = (string)product.Optional("RouteRefusalAt");
            string[] caps = (string[])product.Optional("PassageCaps") ?? new string[0];
            row["caps"] = new JArray(caps.Cast<object>().ToArray());
            // R44: the cap samples of the last route, and how many were the extra ones beside a step.
            row["capSamples"] = caps.Length;
            row["capSamplesBesideStep"] = caps.Count(c => c.Contains(" fine "));
        }

        // A planned course of the product's still under way (between its stages no leg may be running for a frame).
        private bool PlaytestStaged()
        {
            string stage = product.Optional("LandWalkStage") as string;
            return stage == "descending" || stage == "flying" || stage == "landing" || stage == "walking";
        }

        // Waits for the order to finish moving.
        private IEnumerator PlaytestSettle(UnitEntityData a, float seconds, JArray seen = null, Action perFrame = null)
        {
            float end = Time.realtimeSinceStartup + seconds;
            void Sample()
            {
                perFrame?.Invoke();
                string m = product.PlayerMessage;
                if (seen != null && m != null && !seen.Any(x => (string)x == m)) seen.Add(m);
            }
            for (int f = 0; f < 3; f++) { Sample(); yield return null; }
            while (Time.realtimeSinceStartup < end && (product.AimLegCount > 0 || a.View?.AgentASP?.IsReallyMoving == true
                || PlaytestStaged())) { Sample(); yield return null; }
            for (int f = 0; f < 8; f++) { Sample(); yield return null; }
        }
    }
}
