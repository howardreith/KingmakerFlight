using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Formations;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // A real level-five cast, an activated Wings source, and the caster walking.
        // Selection and resolved clicks are injected. No claim about hardware arbitration.
        private IEnumerator DirectFormation(UnitEntityData spell, UnitEntityData wings, bool diagnose = false)
        {
            var record = new JObject { ["input"] = "selection manager, injected cursor, native ground handler" };
            stages.Add(new JObject { ["label"] = "formation", ["record"] = record });
            yield return FlySpellSetup(spell, record);
            if (flySpellBuff == null) yield break;
            var walker = Game.Instance.Player.Party.Single(u => u.UniqueId == (string)record["caster"]);
            bool initial = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("formation", () =>
            {
                AimInjector.Destination = null;
                Game.Instance.IsPaused = false;
                Game.Instance.UI.SelectionManager.Stop();
                LandIfHeld(spell, wings);
                product.SetDestinationControls(initial);
            }));
            Select(spell);
            yield return Seconds(.4f);
            record["flyClick"] = product.ClickFlyCommand(spell);
            yield return Seconds(1.4f);
            var ability = GrantWingsAbility(wings, DiagnoseWings[0][2], "wings");
            if (ability != null && !ability.IsOn) ability.IsOn = true;
            Select(wings);
            yield return Seconds(.8f);
            Outcome(wings, "ascend", record, "takeoff");
            yield return Seconds(1.4f);
            string wingSource = product.SourcedFlightOf(wings);
            string spellSource = product.SourcedFlightOf(spell);
            record["wings"] = wings.UniqueId;
            record["wingSource"] = wingSource;
            record["spellSource"] = spellSource;
            bool ready = !initial && !product.PilotEnabled && wingSource != null && spellSource != null && wingSource != spellSource
                && walker != wings && walker != spell && product.OwnedCount == 2 && !product.OwnedAltitude(walker).HasValue;
            Check("formation setup: two distinct active sources and one grounded caster", ready, record);
            if (!ready) yield break;

            var group = new[] { wings, spell, walker };
            var input = new DestinationSample { Y = Screen.height * .5f };
            StartInjector();
            AimInjector.Destination = input;
            Focus(wings);
            var dir = AwayFromCamera(wings);
            var home = GroundOf(wings);
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            var selection = Game.Instance.UI.SelectionManager;
            // Sprint 18 (C), `s18-formation-open`: the same redirect with the selection held as well as swapped to the walker,
            // each member's interruptions probed (walker included) with the cutscene lock and the cutscenes playing.
            if (diagnose)
            {
                record["probe"] = FormationProbe.Install(harmony);
                FormationProbe.Watched = group;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("formationProbe", () => FormationProbe.Uninstall(harmony)));
            }
            // s18-c3: in all four cells a game cutscene (its Lock controls) interrupted all three members at one point of the
            // travel back past the start. The "-side" cells redirect sideways instead, away from that point (selection swapped).
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            foreach (string name in diagnose ? new[] { "off", "off-held", "on", "on-held", "off-side", "on-side" } : new[] { "off", "on" })
            {
                bool enabled = name.StartsWith("on", StringComparison.Ordinal);
                bool swap = !name.EndsWith("-held", StringComparison.Ordinal);
                bool sideways = name.EndsWith("-side", StringComparison.Ordinal);
                FormationProbe.Events.Clear();
                FormationProbe.Runs.Clear();
                var cell = new JObject();
                record[name] = cell;
                product.SetDestinationControls(enabled);
                // Direct setup only. Both orders below take the game's actual ground-click path.
                cell["setWings"] = product.TrySetAltitude(wings, 1.37f);
                cell["setSpell"] = product.TrySetAltitude(spell, 3.50f);
                Select(wings);
                selection.SelectUnit(spell.View, false, true, false);
                selection.SelectUnit(walker.View, false, true, false);
                input.X += 50;
                input.Y = Screen.height * .5f;
                var outbound = Node(home + dir * 9f);
                input.Ground = outbound;
                yield return Seconds(.5f);
                var starts = group.Select(u => u.Position).ToArray();
                var outboundSlots = ExpectedFormation(group, outbound);
                int orders = product.AimOrdersCommitted;
                int selected = selection.SelectedUnits.Count;
                bool setup = ReachedStep(wings, 1.37f) && ReachedStep(spell, 3.50f);
                var clip = new ClipRecorder(720, .8f);
                ClipRecorder.CloseHoverTooltips();
                int outboundFrame = Time.frameCount;
                handler.OnClick(null, outbound, 0, false, false);
                // 1.05 s of game time (Pro review R22: the clip's capture slows each frame, so real seconds gave less).
                double outboundAt = Game.Instance.TimeController.GameTime.TotalSeconds;
                yield return clip.Record(10f, 1, () => Game.Instance.TimeController.GameTime.TotalSeconds - outboundAt >= 1.05);
                var travel = group.Select((u, i) => (starts[i] - u.Position).To2D().magnitude).ToArray();
                cell["travel"] = new JArray(travel);
                cell["outboundWings"] = wings.FlyHeight;
                cell["outboundSpell"] = spell.FlyHeight;
                cell["legs"] = product.AimLegCount;
                cell["selected"] = selected;
                // S22 (D3): the slot each flyer's order holds once the outbound is under way (FormationRules).
                var legSlots = group.Select(u => product.LegSlotOf(u)).ToArray();
                cell["legSlots"] = new JArray(legSlots.Select(v => v.HasValue ? (JToken)new JArray(Math.Round(v.Value.x, 3), Math.Round(v.Value.z, 3)) : null).ToArray());
                bool level = ReachedStep(wings, 1.37f) && ReachedStep(spell, 3.50f) && product.AimLegCount == 2;
                var target = sideways ? Node(home + dir * 4f + side * 3f) : Node(home - dir * 3f);
                input.X += 80;
                input.Ground = target;
                input.Ctrl = true;
                yield return clip.Record(.16f);
                float? initialHeight = product.AimTarget;
                float change = 2.65f - initialHeight.GetValueOrDefault();
                input.Y += (60f * change + Math.Sign(change) * 5f) * Screen.height / 1080f;
                yield return clip.Record(.16f);
                cell["edited"] = product.AimTarget;
                var expected = ExpectedFormation(group, target);
                Game.Instance.IsPaused = true;
                int runsAtPause = FormationProbe.Runs.Count;
                yield return null;
                var beforePause = group.Select(u => u.Position).ToArray();
                var moving = group.Select(u => u.Commands.Move).ToArray();
                int beforeOrders = product.AimOrdersCommitted, searches = product.AimRouteRequests;
                int submitted = product.FormationSubmissions;
                handler.OnClick(null, target, 0, false, false);
                yield return Frames(2);
                cell["queuedA"] = product.FormationSubmissions - submitted;
                handler.OnClick(null, outbound, 0, false, false);
                yield return Frames(2);
                cell["heldA"] = product.FormationSubmissions - submitted;
                input.Ctrl = false;
                yield return Frames(3);
                target = sideways ? Node(home + dir * 4f + side * 5f) : Node(home - dir * 5f);
                input.X += 60;
                input.Ground = target;
                input.Ctrl = true;
                yield return Frames(3);
                float again = 2.65f - product.AimTarget.GetValueOrDefault();
                input.Y += (60f * again + Math.Sign(again) * 5f) * Screen.height / 1080f;
                yield return Frames(3);
                expected = ExpectedFormation(group, target);
                cell["editedB"] = product.AimTarget;
                handler.OnClick(null, target, 0, false, false);
                yield return Frames(2);
                cell["queuedB"] = product.FormationSubmissions - submitted;
                float drift = 0f;
                int changed = 0;
                for (int frame = 0; frame < 8; frame++)
                {
                    yield return null;
                    for (int i = 0; i < group.Length; i++)
                    {
                        drift = Math.Max(drift, (beforePause[i] - group[i].Position).magnitude);
                        if (!ReferenceEquals(moving[i], group[i].Commands.Move)) changed++;
                    }
                }
                cell["pausedPending"] = Game.Instance.IsPaused && product.AimCommitPending;
                cell["pausedDrift"] = drift;
                cell["pausedReplacements"] = changed;
                cell["pausedOrders"] = product.AimOrdersCommitted - beforeOrders;
                cell["pausedSearches"] = product.AimRouteRequests - searches;
                bool frozen = (bool)cell["pausedPending"] && drift < .001f && changed == 0
                    && (int)cell["queuedA"] == 1 && (int)cell["heldA"] == 1 && (int)cell["queuedB"] == 2
                    && beforeOrders == product.AimOrdersCommitted && searches == product.AimRouteRequests;
                Game.Instance.IsPaused = false;
                int runsAtResume = FormationProbe.Runs.Count;
                yield return clip.Record(.22f);
                // Pro review R22 probe: where each member was actually sent (the walker's move, a flyer's move under its leg).
                cell["sentTo"] = new JArray(group.Select(u => u.Commands.Move == null ? null : new JArray(u.Commands.Move.Target.x, u.Commands.Move.Target.z)).Cast<object>().ToArray());
                cell["expected"] = new JArray(expected.Select(e => new JArray(e.x, e.z)).Cast<object>().ToArray());
                input.Ctrl = false;
                if (swap) Select(walker);
                cell["swapped"] = swap;
                cell["selectedAfterSwap"] = FormationProbe.Selected();
                cell["sceneAtSwap"] = FormationProbe.Scene();
                // Until the group has arrived (its legs over and nobody moving), at least 1 s of game time, at most 25 s.
                double redirectAt = Game.Instance.TimeController.GameTime.TotalSeconds;
                yield return clip.Record(25f, 1, () => Game.Instance.TimeController.GameTime.TotalSeconds - redirectAt >= 1.0 && product.AimLegCount == 0
                    && group.All(u => u.View?.AgentASP?.IsReallyMoving != true));
                yield return clip.Record(.3f);
                var misses = group.Select((u, i) => (expected[i] - u.Position).To2D().magnitude).ToArray();
                cell["misses"] = new JArray(misses);
                cell["orders"] = product.AimOrdersCommitted - orders;
                cell["wings"] = wings.FlyHeight;
                cell["spell"] = spell.FlyHeight;
                cell["walker"] = walker.FlyHeight;
                cell["frames"] = clip.FrameCount;
                cell["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "formation-" + name + ".gif"));
                cell["trace"] = new JArray(product.AimTrace);
                // R38: how each member's legs ended (the Wings member stopped 1.5-3.7 m short with no height change ending).
                cell["legEnds"] = new JArray(((string[])product.Optional("LegEnds") ?? new string[0]).Cast<object>().ToArray());
                // R38 (s17-m 20261224T180939Z): both legs were cancelled "stopped" at one frame after the selection swap; the
                // interrupt that cancelled them, with its caller, is in the command log.
                cell["commandEvents"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Cast<object>().ToArray());
                if (diagnose)
                {
                    cell["probe"] = new JArray(FormationProbe.Events.Cast<object>().ToArray());
                    cell["sceneAtEnd"] = FormationProbe.Scene();
                    cell["moves"] = new JArray(group.Select(u => u.Commands.Move == null ? "none" : u.Commands.Move.GetType().Name
                        + (u.Commands.Move.IsFinished ? "(done)" : "")).Cast<object>().ToArray());
                }
                // Codex R2 (R1-F8): the selection the cell made is the one in force while the group travels back.
                string selectedNow = (string)cell["selectedAfterSwap"] ?? "";
                bool selectionAsMade = swap ? selectedNow == walker.CharacterName : selectedNow.Split('+').Length == 3;
                cell["selectionAsMade"] = selectionAsMade;
                cell["formationMarkers"] = (int?)product.Optional("FormationMarkersShown");
                // Codex R5/R6 (R1-F8): each member's dispatched moves through the whole cell, where the probe runs (the diagnostic
                // scenario): exactly one before the pause, to its slot of the outbound order; none while paused (the queued orders
                // wait); exactly one from the resume on, to its slot of the order in force. The full rows (target, selection, caller)
                // are kept. The individual order clover gone.
                bool dispatchOk = true;
                var dispatches = new JObject();
                if (diagnose)
                {
                    var rows = FormationProbe.Runs.Select(r => r.Split('|')).ToList();
                    for (int i = 0; i < group.Length; i++)
                    {
                        string id = group[i].UniqueId;
                        bool Mine(string[] r) => r.Length >= 4 && r[1] == id && r[2].StartsWith("UnitMoveTo#", StringComparison.Ordinal);
                        float Miss(string[] r, Vector3 slot)
                        {
                            if (r[3] == "-") return -1f;
                            string[] xz = r[3].Split(',');
                            return new Vector2(float.Parse(xz[0], System.Globalization.CultureInfo.InvariantCulture) - slot.x, float.Parse(xz[1], System.Globalization.CultureInfo.InvariantCulture) - slot.z).magnitude;
                        }
                        var before = rows.Take(runsAtPause).Where(Mine).ToList();
                        var paused = rows.Skip(runsAtPause).Take(runsAtResume - runsAtPause).Where(Mine).ToList();
                        var after = rows.Skip(runsAtResume).Where(Mine).ToList();
                        float outboundMiss = before.Count == 1 ? Miss(before[0], outboundSlots[i]) : -1f, redirectMiss = after.Count == 1 ? Miss(after[0], expected[i]) : -1f;
                        // S22 (D3): the outbound by FormationRules: a flyer by the slot its order holds and its dispatches being
                        // Flight's own route (s22-1: a route's first segment 5.19 m from the slot), a walker by its one move.
                        bool isFlyer = group[i] != walker;
                        float orderSlotMiss = legSlots[i].HasValue ? (legSlots[i].Value - outboundSlots[i]).To2D().magnitude : float.NaN;
                        int stale = before.Count(r => int.TryParse(r[0], out int frame) && frame < outboundFrame);
                        bool flightRoute = before.All(r => r.Length >= 6 && r[5].Contains("FlightAim."));
                        Vector3 firstStep = beforePause[i] - starts[i];
                        Vector3 toSlot = outboundSlots[i] - starts[i];
                        firstStep.y = 0f;
                        toSlot.y = 0f;
                        float heading = firstStep.sqrMagnitude > 1e-4f && toSlot.sqrMagnitude > 1e-4f ? Vector3.Angle(firstStep, toSlot) : 0f;
                        string outboundWhy = FormationRules.OutboundMiss(isFlyer, before.Count, stale, flightRoute, orderSlotMiss, outboundMiss < 0f ? float.NaN : outboundMiss,
                            (beforePause[i] - starts[i]).To2D().magnitude, heading);
                        dispatches[id] = new JObject { ["outbound"] = before.Count, ["outboundSlotMiss"] = outboundMiss, ["orderSlotMiss"] = float.IsNaN(orderSlotMiss) ? null : (JToken)orderSlotMiss,
                            ["heading"] = heading, ["outboundWhy"] = outboundWhy, ["whilePaused"] = paused.Count, ["afterResume"] = after.Count, ["slotMiss"] = redirectMiss };
                        // Codex R1-F9 (S22): a flyer's resumed order is issued segment by segment too (s22-4: three segments for one
                        // flyer on a side redirect): every dispatch from Flight's own route and the last one at its slot; a walker by
                        // its one move.
                        bool afterRoute = after.All(r => r.Length >= 6 && r[5].Contains("FlightAim."));
                        float lastMiss = after.Count >= 1 ? Miss(after[after.Count - 1], expected[i]) : -1f;
                        bool resumedOk = isFlyer ? after.Count >= 1 && afterRoute && lastMiss >= 0f && lastMiss < .5f
                            : after.Count == 1 && redirectMiss >= 0f && redirectMiss < .5f;
                        ((JObject)dispatches[id])["lastSlotMiss"] = lastMiss;
                        dispatchOk &= outboundWhy == null && paused.Count == 0 && resumedOk;
                    }
                    cell["runs"] = new JArray(FormationProbe.Runs.Cast<object>().ToArray());
                }
                cell["dispatches"] = dispatches;
                // S22 (s22-1, s22-2): the Wings flyer sometimes ends a few centimetres short of 2.65 m (2.616 m FA, 2.537 m CotW):
                // why Flight's last height change ended, and its passage decision, for each cell.
                cell["verticalEnd"] = (string)product.Optional("LastVerticalEnd");
                cell["passageDecision"] = (string)product.Optional("PassageDecision");
                cell["heights"] = new JArray(product.OwnedAltitude(wings), product.OwnedAltitude(spell));
                cell["orderClover"] = (bool?)product.Optional("OrderCloverShown") ?? true;
                bool ok = setup && frozen && selectionAsMade && dispatchOk && !(bool)cell["orderClover"] && (int?)cell["formationMarkers"] == 0 && product.DestinationControls == enabled && selected == 3 && level && travel.All(d => d > .4f)
                    && initialHeight.HasValue && Math.Abs(((float?)cell["edited"] ?? 0f) - 2.65f) < .01f
                    && (int)cell["orders"] == 4 && product.AimLegCount == 0 && misses.All(m => m < .5f)
                    && ReachedStep(wings, 2.65f) && ReachedStep(spell, 2.65f) && walker.FlyHeight == 0f
                    && !product.OwnedAltitude(walker).HasValue && product.SourcedFlightOf(wings) == wingSource
                    && product.SourcedFlightOf(spell) == spellSource && (long)cell["bytes"] > 0 && clip.Failure == null;
                Check("formation " + name + ": level travel then airborne redirect and native ground slots " + (swap ? "after selection swap" : "with the selection held"), ok, cell);
                evidence.WriteJson("formation-" + name, cell);
                Select(wings);
                selection.SelectUnit(spell.View, false, true, false);
                selection.SelectUnit(walker.View, false, true, false);
                selection.Stop();
                yield return Seconds(.3f);
            }
            if (diagnose)
            {
                // Codex R2 (R1-F8): each one-member control with destination controls off and on.
                foreach (bool destinations in new[] { false, true })
                {
                    yield return FormationStopOne(group, wings, spell, walker, home, dir, record, destinations);
                    yield return FormationReplaceOne(group, wings, spell, walker, home, dir, record, destinations);
                }
            }
            yield return FormationTake(group, input, record);
        }

        // Sprint 18 (C): a level formation order, then the player's Stop on the Wings flyer alone while the group travels. The
        // stopped flyer stays where it stopped (no stale order of the group's returns to it, for 3 s after the others arrive),
        // and the others still reach their own slots. Sideways, away from the area cutscene's trigger.
        private IEnumerator FormationStopOne(UnitEntityData[] group, UnitEntityData wings, UnitEntityData spell, UnitEntityData walker, Vector3 home, Vector3 dir, JObject record, bool destinations)
        {
            var cell = new JObject { ["destinations"] = destinations };
            record["stop-one-" + (destinations ? "on" : "off")] = cell;
            var selection = Game.Instance.UI.SelectionManager;
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            product.SetDestinationControls(destinations);
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            Select(wings);
            selection.SelectUnit(spell.View, false, true, false);
            selection.SelectUnit(walker.View, false, true, false);
            yield return Seconds(.5f);
            // Codex R2: the side the side cells and replace one keep clear of the area's dialogue trigger (s18-r2a: from the
            // other side, with destination controls on, the group crossed it and the cutscene interrupted all three).
            var point = Node(home + side * 6f);
            var expected = ExpectedFormation(group, point);
            int orders = product.AimOrdersCommitted;
            FormationProbe.Events.Clear();
            Vector3 wingsFrom = wings.Position;
            cell["partyBefore"] = PartyState(wings, spell, walker);
            FormationProbe.Runs.Clear();
            handler.OnClick(null, point, 0, false, false);
            yield return UntilTravelling(wings, wingsFrom, cell, expected[0]);
            Select(wings);
            yield return null;
            cell["selectedForStop"] = FormationProbe.Selected();
            AtIntervention(wings, cell);
            selection.Stop();
            Vector3 stoppedAt = wings.Position;
            int ordersAtStop = product.AimOrdersCommitted;
            float h = wings.FlyHeight;
            yield return Frames(2);
            Select(walker);
            double stopAt = Game.Instance.TimeController.GameTime.TotalSeconds;
            float wingsMoved = 0f;
            for (float w = 0f; w < 25f; w += Time.unscaledDeltaTime)
            {
                yield return null;
                wingsMoved = Math.Max(wingsMoved, (wings.Position - stoppedAt).To2D().magnitude);
                bool others = new[] { spell, walker }.All(u => u.View?.AgentASP?.IsReallyMoving != true);
                if (Game.Instance.TimeController.GameTime.TotalSeconds - stopAt > 1.0 && others && product.AimLegCount == 0) break;
            }
            double settled = Game.Instance.TimeController.GameTime.TotalSeconds;
            while (Game.Instance.TimeController.GameTime.TotalSeconds - settled < 3.0) { yield return null; wingsMoved = Math.Max(wingsMoved, (wings.Position - stoppedAt).To2D().magnitude); }
            var misses = group.Select((u, i) => (expected[i] - u.Position).To2D().magnitude).ToArray();
            cell["misses"] = new JArray(misses);
            cell["wingsMovedAfterStop"] = wingsMoved;
            cell["wingsHeightAtStop"] = h;
            cell["wingsHeight"] = wings.FlyHeight;
            cell["ordersBeforeStop"] = ordersAtStop - orders;
            cell["ordersAfterStop"] = product.AimOrdersCommitted - ordersAtStop;
            cell["legs"] = product.AimLegCount;
            cell["probe"] = new JArray(FormationProbe.Events.Cast<object>().ToArray());
            cell["legEnds"] = new JArray(((string[])product.Optional("LegEnds") ?? new string[0]).Cast<object>().ToArray());
            // The stop step of the game's agent (one tick at its speed) is allowed; no return toward the group's slot.
            cell["formationMarkers"] = (int?)product.Optional("FormationMarkersShown");
            float[] stopLive = (float[])product.Optional("AimOrderMarkerLive");
            cell["markerShown"] = stopLive != null && stopLive.Length >= 3 && stopLive[0] + stopLive[1] + stopLive[2] > 0f;
            cell["selectedAfter"] = FormationProbe.Selected();
            cell["partyAfter"] = PartyState(wings, spell, walker);
            // Codex R6 (R1-F8): every dispatch of the trial in full (target, selection, caller), kept before any later trial clears them.
            cell["runs"] = new JArray(FormationProbe.Runs.Cast<object>().ToArray());
            cell["issuance"] = Issuance(group, expected, wings, cell);
            bool ok = (bool)cell["affectedMoving"] && (float)cell["affectedTravelled"] >= .5f && (string)cell["selectedForStop"] == wings.CharacterName
                && (bool)cell["issuance"]["ok"] && (int)cell["ordersBeforeStop"] == 2
                && (bool)cell["sameCommandAtIntervention"] && (int)cell["interruptsBeforeIntervention"] == 0 && (float)cell["affectedTargetMiss"] >= 0f && (float)cell["affectedTargetMiss"] < .5f
                && PartyKept((JObject)cell["partyBefore"], (JObject)cell["partyAfter"], true)
                && wingsMoved < .3f && misses[0] > 1f && misses[1] < .5f && misses[2] < .5f && (int)cell["ordersBeforeStop"] >= 1
                && product.AimOrdersCommitted - ordersAtStop == 0 && product.AimLegCount == 0 && Math.Abs(wings.FlyHeight - h) < .02f
                && (int?)cell["formationMarkers"] == 0 && !(bool)cell["markerShown"] && (string)cell["selectedAfter"] == walker.CharacterName;
            bool cutscene = FormationProbe.Events.Any(e => e.Contains("cutscene lock True"));
            cell["cutsceneDuring"] = cutscene;
            CheckWhen(!cutscene, "no cutscene lock of the area during the trial (the game's KressleDialogue interrupts every member)",
                "formation stop one: [destinations " + (destinations ? "on" : "off") + "] Stop on the Wings flyer alone, travelling on the group's order, leaves it where it stopped (no stale order returns for 3 s after the others arrive), the others reach their own slots, and no marker or clover is left", () => ok, cell);
        }

        // Sprint 18 (Codex R1-F8): a level formation order, then a genuine replacement for the Fly recipient alone while the
        // group travels: an ordinary click with it alone selected. It goes to its new point; the Wings flyer and the walker keep
        // their own slots; no order of the group's returns to it; no marker is left once all have arrived.
        private IEnumerator FormationReplaceOne(UnitEntityData[] group, UnitEntityData wings, UnitEntityData spell, UnitEntityData walker, Vector3 home, Vector3 dir, JObject record, bool destinations)
        {
            var cell = new JObject { ["destinations"] = destinations };
            record["replace-one-" + (destinations ? "on" : "off")] = cell;
            var selection = Game.Instance.UI.SelectionManager;
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            product.SetDestinationControls(destinations);
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            Select(wings);
            selection.SelectUnit(spell.View, false, true, false);
            selection.SelectUnit(walker.View, false, true, false);
            yield return Seconds(.5f);
            cell["selectedForGroup"] = FormationProbe.Selected();
            // From where stop one left the group (home + side x 6), back home: s18-r2b sent both trials to the same point, so
            // the Fly recipient had nowhere to travel. The replacement point is 4 m on and 2 m aside, clear of the trigger.
            var point = Node(home);
            var expected = ExpectedFormation(group, point);
            FormationProbe.Events.Clear();
            int orders = product.AimOrdersCommitted;
            Vector3 spellFrom = spell.Position;
            cell["partyBefore"] = PartyState(wings, spell, walker);
            FormationProbe.Runs.Clear();
            handler.OnClick(null, point, 0, false, false);
            yield return UntilTravelling(spell, spellFrom, cell, expected[1]);
            Select(spell);
            yield return Frames(2);
            cell["selectedForReplacement"] = FormationProbe.Selected();
            AtIntervention(spell, cell);
            var runsBeforeReplacement = FormationProbe.Runs.ToList();
            var other = Node(home + dir * 4f + side * 2f);
            int ordersAtReplace = product.AimOrdersCommitted;
            handler.OnClick(null, other, 0, false, false);
            yield return Frames(3);
            Select(walker);
            for (float w = 0f; w < 25f; w += Time.unscaledDeltaTime)
            {
                yield return null;
                if (group.All(u => u.View?.AgentASP?.IsReallyMoving != true) && product.AimLegCount == 0) break;
            }
            double settled = Game.Instance.TimeController.GameTime.TotalSeconds;
            while (Game.Instance.TimeController.GameTime.TotalSeconds - settled < 3.0) yield return null;
            float spellMiss = (spell.Position - other).To2D().magnitude;
            var misses = new[] { (expected[0] - wings.Position).To2D().magnitude, spellMiss, (expected[2] - walker.Position).To2D().magnitude };
            cell["misses"] = new JArray(misses);
            cell["ordersForGroup"] = ordersAtReplace - orders;
            cell["ordersForReplacement"] = product.AimOrdersCommitted - ordersAtReplace;
            cell["legs"] = product.AimLegCount;
            // A marker still shown once all have arrived (the live order marker; null when none).
            // The order marker's three lines' drawn point counts come first (FlightAim's Live): any above zero is a marker left shown.
            float[] live = (float[])product.Optional("AimOrderMarkerLive");
            cell["markerLive"] = live == null ? null : new JArray(live.Cast<object>().ToArray());
            cell["markerShown"] = live != null && live.Length >= 3 && live[0] + live[1] + live[2] > 0f;
            cell["formationMarkers"] = (int?)product.Optional("FormationMarkersShown");
            // The replacement is material: its point is at least 3 m from the slot the group's order gave the Fly recipient, which
            // it does not reach.
            cell["replacementFromSlot"] = (other - expected[1]).To2D().magnitude;
            cell["spellSlotMiss"] = (spell.Position - expected[1]).To2D().magnitude;
            cell["probe"] = new JArray(FormationProbe.Events.Cast<object>().ToArray());
            cell["commandEvents"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Cast<object>().ToArray());
            cell["legEnds"] = new JArray(((string[])product.Optional("LegEnds") ?? new string[0]).Cast<object>().ToArray());
            cell["partyAfter"] = PartyState(wings, spell, walker);
            // The replacement's own move for the Fly recipient is the one run after the intervention; the group's issuance is judged on
            // the runs up to it, the unaffected members' on all of them.
            var allRuns = FormationProbe.Runs.ToList();
            // Codex R6 (R1-F8): every dispatch of the trial in full, the group's and the replacement's.
            cell["runs"] = new JArray(allRuns.Cast<object>().ToArray());
            var replacementMoves = allRuns.Skip(runsBeforeReplacement.Count).Where(r => r.Split('|')[1] == spell.UniqueId && r.Split('|')[2].StartsWith("UnitMoveTo#", StringComparison.Ordinal)).ToList();
            cell["replacementMoves"] = new JArray(replacementMoves.Cast<object>().ToArray());
            FormationProbe.Runs.Clear();
            FormationProbe.Runs.AddRange(allRuns.Where(r => r.Split('|')[1] != spell.UniqueId || runsBeforeReplacement.Contains(r)));
            cell["issuance"] = Issuance(group, expected, spell, cell);
            bool ok = (bool)cell["affectedMoving"] && (float)cell["affectedTravelled"] >= .5f && (int)cell["ordersForGroup"] == 2
                && (bool)cell["issuance"]["ok"] && replacementMoves.Count == 1
                && (bool)cell["sameCommandAtIntervention"] && (int)cell["interruptsBeforeIntervention"] == 0 && (float)cell["affectedTargetMiss"] >= 0f && (float)cell["affectedTargetMiss"] < .5f
                && PartyKept((JObject)cell["partyBefore"], (JObject)cell["partyAfter"], false)
                && ((string)cell["selectedForReplacement"] ?? "") == spell.CharacterName && misses[0] < .5f && spellMiss < .5f && misses[2] < .5f
                && (float)cell["replacementFromSlot"] >= 3f && (float)cell["spellSlotMiss"] > 2f
                && product.AimLegCount == 0 && (int)cell["ordersForReplacement"] == 1 && !(bool)cell["markerShown"] && (int?)cell["formationMarkers"] == 0;
            bool cutscene = FormationProbe.Events.Any(e => e.Contains("cutscene lock True"));
            cell["cutsceneDuring"] = cutscene;
            CheckWhen(!cutscene, "no cutscene lock of the area during the trial (the game's KressleDialogue interrupts every member)",
                "formation replace one: [destinations " + (destinations ? "on" : "off") + "] a new destination for the Fly recipient alone, travelling on the group's order, takes it there by one order; the Wings flyer and the walker keep their own slots, nothing of the group's returns to it, and no marker or clover is left", () => ok, cell);
        }

        // Codex R2 (R1-F8): until the affected member travels on the group's order (moving, its move running, at least 0.5 m
        // from where it started) or 3 s of game time pass; what was seen is recorded.
        // Codex R3 (R1-F8): the party as a one-member trial begins (sources, heights, the walker grounded), read again at its end.
        private JObject PartyState(UnitEntityData wings, UnitEntityData spell, UnitEntityData walker) => new JObject
        {
            ["wingsSource"] = product.SourcedFlightOf(wings), ["spellSource"] = product.SourcedFlightOf(spell),
            ["wingsHeight"] = product.OwnedAltitude(wings), ["spellHeight"] = product.OwnedAltitude(spell),
            ["walkerHeight"] = walker.FlyHeight, ["walkerOwned"] = product.OwnedAltitude(walker).HasValue,
        };

        // Codex R4 (R1-F8): each member's moves run from the group's click to the end of the trial, from the probe: the first is
        // its issued order (its target the member's own slot); an unaffected member runs no other; the affected member's issued
        // order is the very command found travelling and at the intervention; the individual order clover is gone at the end.
        private JObject Issuance(UnitEntityData[] group, Vector3[] slots, UnitEntityData affected, JObject cell)
        {
            var record = new JObject();
            bool ok = true;
            for (int i = 0; i < group.Length; i++)
            {
                string id = group[i].UniqueId;
                var moves = FormationProbe.Runs.Select(r => r.Split('|')).Where(r => r.Length >= 4 && r[1] == id && r[2].StartsWith("UnitMoveTo#", StringComparison.Ordinal)).ToList();
                var first = moves.FirstOrDefault();
                float slotMiss = -1f;
                if (first != null && first[3] != "-")
                {
                    string[] xz = first[3].Split(',');
                    slotMiss = new Vector2(float.Parse(xz[0], System.Globalization.CultureInfo.InvariantCulture) - slots[i].x,
                        float.Parse(xz[1], System.Globalization.CultureInfo.InvariantCulture) - slots[i].z).magnitude;
                }
                bool isAffected = group[i] == affected;
                record[id] = new JObject { ["issued"] = first?[2], ["frame"] = first == null ? -1 : int.Parse(first[0]), ["slotMiss"] = slotMiss, ["moves"] = moves.Count,
                    ["row"] = first == null ? null : string.Join("|", first) };
                ok &= first != null && slotMiss >= 0f && slotMiss < .5f;
                if (isAffected) ok &= first != null && first[2] == (string)cell["affectedCommand"] && first[2] == (string)cell["commandAtIntervention"];
                // Codex R5: every member, the affected one included, runs exactly one move of the group's order.
                ok &= moves.Count == 1;
            }
            record["orderClover"] = (bool?)product.Optional("OrderCloverShown") ?? true;
            ok &= !(bool)record["orderClover"];
            record["ok"] = ok;
            return record;
        }

        private static bool PartyKept(JObject before, JObject after, bool wingsStopped) =>
            before != null && after != null && (string)before["wingsSource"] != null && (string)before["spellSource"] != null
            && (string)after["wingsSource"] == (string)before["wingsSource"] && (string)after["spellSource"] == (string)before["spellSource"]
            && before["wingsHeight"].Type != JTokenType.Null && after["wingsHeight"].Type != JTokenType.Null && before["spellHeight"].Type != JTokenType.Null && after["spellHeight"].Type != JTokenType.Null
            && Math.Abs((float)after["wingsHeight"] - (float)before["wingsHeight"]) < .02f && Math.Abs((float)after["spellHeight"] - (float)before["spellHeight"]) < .02f
            && (float)after["walkerHeight"] == 0f && !(bool)after["walkerOwned"];

        // Codex R3 (R1-F8): at the intervention, after the selection change: the same command the group's order issued still runs
        // unfinished, and no interruption touched the member since the order.
        private void AtIntervention(UnitEntityData member, JObject cell)
        {
            var move = member.Commands.Move;
            string id = move == null ? null : move.GetType().Name + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(move);
            cell["commandAtIntervention"] = id;
            cell["sameCommandAtIntervention"] = id != null && id == (string)cell["affectedCommand"] && !move.IsFinished;
            cell["interruptsBeforeIntervention"] = FormationProbe.Events.Count(e => e.Contains(member.CharacterName + " Interrupt"));
            cell["selectedAtIntervention"] = FormationProbe.Selected();
        }

        private IEnumerator UntilTravelling(UnitEntityData member, Vector3 from, JObject cell, Vector3 slot)
        {
            double at = Game.Instance.TimeController.GameTime.TotalSeconds;
            while (Game.Instance.TimeController.GameTime.TotalSeconds - at < 3.0)
            {
                var move = member.Commands.Move;
                if (member.View?.AgentASP?.IsReallyMoving == true && move != null && !move.IsFinished && (member.Position - from).To2D().magnitude >= .5f) break;
                yield return null;
            }
            var running = member.Commands.Move;
            cell["affectedMoving"] = member.View?.AgentASP?.IsReallyMoving == true && running != null && !running.IsFinished;
            cell["affectedTravelled"] = (member.Position - from).To2D().magnitude;
            cell["affectedCommand"] = running == null ? null : running.GetType().Name + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(running);
            // The command goes to the member's own slot of the group's order.
            cell["affectedTargetMiss"] = running == null ? -1f : (running.Target - slot).To2D().magnitude;
            cell["legsAtIntervention"] = product.AimLegCount;
        }

        private static Vector3[] ExpectedFormation(UnitEntityData[] group, Vector3 anchor)
        {
            var party = Game.Instance.Player.ControllableCharacters.Where(u => u.IsDirectlyControllable).ToList();
            PartyFormationHelper.FillFormationPositions(anchor, FormationAnchor.Front, ClickGroundHandler.GetDefaultDirection(anchor),
                party, Game.Instance.UI.SelectionManager.SelectedUnits);
            return group.Select(u => PartyFormationHelper.ResultPositions[party.IndexOf(u)]).ToArray();
        }
    }
}
