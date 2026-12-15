using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Kingmaker;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // One frame at the product's input boundary. Ground is supplied only for an injected native movement hit.
        // The product still finds, approves and executes the route and charges the real game turn.
        private sealed class DestinationSample
        {
            public Vector3? Ground;
            public float X = 160f, Y = 150f;
            public bool Ctrl, Shift, Ui, Focused = true, Mouse, Enter, Escape, MouseHeld, EnterHeld, EscapeHeld;
            public int Wheel, Page;
            public bool MouseWasCaptured;
            public int ClicksSent;
            public void Send(ProductAccess product)
            {
                product.DestinationInject(X, Y, Ground.HasValue ? new[] { Ground.Value.x, Ground.Value.y, Ground.Value.z } : null,
                    Wheel, Page, Ctrl, Shift, Ui, Focused, Mouse, Mouse || MouseHeld, Enter, Enter || EnterHeld, Escape, Escape || EscapeHeld);
                if (Mouse) { ClicksSent++; MouseWasCaptured = product.AimCapturing; }
                Wheel = Page = 0;
                Mouse = Enter = Escape = false;
            }
        }

        private IEnumerator DestinationCases(UnitEntityData a, UnitEntityData b, TurnController turn, Vector3 home, Vector3 dir, bool pilot, JObject record)
        {
            var sample = new DestinationSample();
            AimInjector.Destination = sample;
            bool previouslyEnabled = product.DestinationControls;
            product.SetDestinationControls(true);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreDestinationInput", () =>
            {
                AimInjector.Destination = null;
                product.SetDestinationControls(previouslyEnabled);
            }));
            record["destinationControls"] = product.DestinationControls;
            record["inputTier"] = "product input injection; native movement and real turn debits; physical input unobserved";
            int injected = product.AimInjectedFrames, game = product.AimGameFrames;
            var film = new ClipRecorder(640, 0.9f);
            ClipRecorder.CloseHoverTooltips();
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            Vector3 floor = Node(home + dir * 4f);
            sample.Ground = floor;
            yield return Seconds(1f);
            float start = product.OwnedAltitude(a) ?? -1f;
            Func<float> available = () => turn.GetRemainingTime() * a.CurrentSpeedMps;
            float budget = available();
            int committed = product.AimOrdersCommitted, moves = MoveOrderCounter.Count, rolls = product.PilotCheckCounts[0];
            var level = new JObject { ["quote"] = product.AimCostMetres, ["shown"] = product.AimAllowed, ["sequence"] = product.AimSequenceName };
            sample.Enter = true; // automatic feedback must not take a keyboard confirm
            yield return Frames(4);
            bool hoverIgnoredEnter = product.AimOrdersCommitted == committed && !product.DestinationExplicit;
            yield return film.Record(0.45f);
            sample.Mouse = sample.MouseHeld = true;
            yield return Frames(6);
            sample.MouseHeld = false;
            yield return film.Record(2.4f);
            yield return Seconds(1f);
            level["spent"] = budget - available();
            level["travel"] = (GroundOf(a) - home).To2D().magnitude;
            level["remaining"] = available();
            level["committed"] = product.AimOrdersCommitted - committed;
            level["moves"] = MoveOrderCounter.Count - moves;
            Check("destination level: one displayed ground move at the current height, hover Enter ignored by Flight",
                product.DestinationControls && hoverIgnoredEnter && (bool)level["shown"] && (string)level["sequence"] == "MoveOnly"
                && Math.Abs(((float?)level["quote"] ?? -1f) - 4f) < 0.05f && Math.Abs((float)level["travel"] - 4f) < 0.15f
                && Math.Abs((float)level["spent"] - 4f) < 0.15f && Math.Abs((product.OwnedAltitude(a) ?? -1f) - start) < 0.001f
                && (int)level["moves"] == 1 && (int)level["committed"] == 1 && product.PilotCheckCounts[0] == rolls, level);

            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            start = product.OwnedAltitude(a) ?? -1f;
            budget = available();
            committed = product.AimOrdersCommitted; moves = MoveOrderCounter.Count; rolls = product.PilotCheckCounts[0];
            sample.Ui = true; sample.Ground = null; sample.Page = 1;
            yield return Frames(5);
            var vertical = new JObject { ["sequence"] = product.AimSequenceName, ["target"] = product.AimTarget, ["quote"] = product.AimCostMetres,
                ["available"] = budget, ["previewSpend"] = budget - available(), ["previewRolls"] = product.PilotCheckCounts[0] - rolls };
            bool shown = product.AimAllowed && product.DestinationExplicit && Math.Abs((product.OwnedAltitude(a) ?? -1f) - start) < 0.001f;
            yield return film.Record(0.5f);
            sample.Enter = sample.EnterHeld = true;
            yield return Frames(5);
            sample.EnterHeld = false;
            yield return film.Record(0.8f);
            vertical["spent"] = budget - available(); vertical["remaining"] = available();
            vertical["rolled"] = product.PilotCheckCounts[0] - rolls;
            vertical["moves"] = MoveOrderCounter.Count - moves; vertical["committed"] = product.AimOrdersCommitted - committed;
            float verticalPrice = pilot ? 2f : 1f;
            Check("destination vertical: PageUp over the toolbar, then Enter, used only the displayed vertical approval",
                shown && (string)vertical["sequence"] == "VerticalOnly" && Math.Abs(((float?)vertical["quote"] ?? -1f) - verticalPrice) < 0.01f
                && Math.Abs((float)vertical["previewSpend"]) < 0.001f && (int)vertical["previewRolls"] == 0
                && (int)vertical["committed"] == 1 && (int)vertical["moves"] == 0 && (int)vertical["rolled"] == (pilot ? 1 : 0)
                && Math.Abs((float)vertical["spent"] - verticalPrice) < 0.002f && Math.Abs((product.OwnedAltitude(a) ?? -1f) - start - 1f) < 0.001f, vertical);

            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            sample.Ui = false; sample.Ground = floor; sample.X += 20f;
            yield return Seconds(0.6f);
            budget = available(); rolls = product.PilotCheckCounts[0]; committed = product.AimOrdersCommitted;
            sample.Ctrl = true; sample.Wheel = 1;
            yield return Frames(4);
            float[] pinned = product.AimGround;
            sample.Ctrl = false; sample.X += 2f; sample.Ground = Node(home + dir * 6f);
            yield return Frames(5);
            bool stable = SameDestination(pinned, product.AimGround);
            yield return film.Record(0.45f);
            sample.Ui = true; sample.X += 100f; sample.Ground = null; yield return Frames(3);
            sample.Ui = false; sample.X += 40f; sample.Ground = Node(home + dir * 6f); yield return Frames(3);
            stable &= SameDestination(pinned, product.AimGround);
            sample.X += 12f; yield return Seconds(0.8f);
            var combined = new JObject { ["target"] = product.AimTarget, ["quote"] = product.AimCostMetres, ["sequence"] = product.AimSequenceName,
                ["latchedAcrossInjectedGroundChangeJitterAndUi"] = stable, ["available"] = budget, ["previewSpend"] = budget - available() };
            bool display = product.AimAllowed && product.DestinationExplicit && !SameDestination(pinned, product.AimGround);
            yield return film.Record(0.5f);
            int settlements = product.Settlements; moves = MoveOrderCounter.Count;
            sample.Mouse = sample.MouseHeld = true; yield return Frames(5); sample.MouseHeld = false;
            yield return film.Record(3.6f); yield return Seconds(0.8f);
            combined["spent"] = budget - available(); combined["remaining"] = available();
            combined["committed"] = product.AimOrdersCommitted - committed; combined["moves"] = MoveOrderCounter.Count - moves;
            combined["settled"] = product.Settlements - settlements; combined["receipt"] = product.LastSettlement;
            Check("destination combined: the latched column survived release, jitter and UI, retargeted at height and flew once",
                stable && display && (string)combined["sequence"] == "Diagonal" && Math.Abs(((float?)combined["quote"] ?? -1f) - 7f) < 0.06f
                && Math.Abs((float)combined["previewSpend"]) < 0.001f && Math.Abs((float)combined["spent"] - 7f) < 0.05f
                && (int)combined["committed"] == 1 && (int)combined["moves"] == 1 && (int)combined["settled"] == 1 && product.PilotCheckCounts[0] == rolls
                && Math.Abs((product.OwnedAltitude(a) ?? -1f) - 1.5f) < 0.01f && (GroundOf(a) - sample.Ground.Value).To2D().magnitude < 0.15f, combined);
            string file = Path.Combine(evidence.Directory, "clips", "s09-destination-controls.gif");
            var clip = new JObject { ["frames"] = film.FrameCount, ["bytes"] = film.Save(file), ["failure"] = film.Failure };
            Check("destination film: rendered level, toolbar vertical, retained height preview and combined flight", film.FrameCount >= 10 && (long)clip["bytes"] > 0 && film.Failure == null, clip);

            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            sample.Ground = null; sample.Ui = true;
            sample.Page = 1; yield return Frames(6);
            committed = product.AimOrdersCommitted; rolls = product.PilotCheckCounts[0]; moves = MoveOrderCounter.Count;
            bool before = product.DestinationExplicit && product.AimAllowed;
            SetRemainingMetres(a, turn, 0.1f); sample.Enter = true; yield return Frames(5);
            bool refused = !product.AimAllowed && product.AimOrdersCommitted == committed && Math.Abs(available() - 0.1f) < 0.002f;
            SetRemainingMetres(a, turn, 12f); yield return Frames(6);
            bool recovered = product.AimAllowed && product.DestinationExplicit;
            sample.Escape = sample.EscapeHeld = true; yield return Frames(4); sample.EscapeHeld = false; yield return Frames(3);
            bool canceled = !product.AimActive && product.AimOrdersCommitted == committed && Math.Abs(available() - 12f) < 0.002f;
            sample.Page = 1; yield return Frames(4);
            bool newPlan = product.DestinationExplicit;
            sample.Focused = false; sample.EnterHeld = true; yield return Frames(3);
            sample.Focused = true; yield return Frames(3); sample.EnterHeld = false; yield return Frames(3);
            var ownership = new JObject { ["allowedBeforeChange"] = before, ["refusedAtClick"] = refused, ["recovered"] = recovered, ["canceled"] = canceled,
                ["newPlan"] = newPlan, ["focusLossClearedPlan"] = !product.AimActive, ["commits"] = product.AimOrdersCommitted - committed,
                ["rolls"] = product.PilotCheckCounts[0] - rolls, ["moves"] = MoveOrderCounter.Count - moves, ["remaining"] = available() };
            Check("destination ownership: changed approval refused, recovered preview canceled, interrupted input never committed",
                before && refused && recovered && canceled && newPlan && !product.AimActive && (int)ownership["commits"] == 0 && (int)ownership["moves"] == 0
                && (int)ownership["rolls"] == 0 && Math.Abs(available() - 12f) < 0.002f, ownership);
            sample.Ui = false; sample.Ground = floor; sample.X += 20f;
            yield return Frames(4);
            int clicks = sample.ClicksSent;
            sample.Shift = true; sample.Mouse = true; yield return Frames(3);
            bool stepPassed = !sample.MouseWasCaptured;
            sample.Shift = false; sample.Ui = true; sample.Mouse = true; yield return Frames(3);
            bool uiPassed = !sample.MouseWasCaptured;
            sample.Ui = false; sample.Ground = null; sample.Mouse = true; yield return Frames(3);
            bool otherPassed = !sample.MouseWasCaptured;
            Check("destination other input: Flight left Shift, UI and non-movement hits unclaimed",
                stepPassed && uiPassed && otherPassed && sample.ClicksSent - clicks == 3 && product.AimOrdersCommitted == committed,
                new JObject { ["shiftPassed"] = stepPassed, ["uiPassed"] = uiPassed, ["otherHitPassed"] = otherPassed });
            bool delayInstalled = InstallRouteAnswerDelay();
            var cancellations = new JArray();
            foreach (string transition in new[] { "Escape", "selection", "inventory", "ability targeting" })
            {
                var receipt = new JObject { ["transition"] = transition };
                cancellations.Add(receipt);
                Select(a);
                sample.Ui = false; sample.Ground = floor; sample.X += 25f;
                yield return Seconds(0.8f);
                long generation = product.DestinationGeneration;
                bool allowed = product.AimAllowed;
                int ordersBefore = product.AimOrdersCommitted, movesBefore = MoveOrderCounter.Count;
                int answers = RouteAnswer.Calls;
                RouteAnswer.Withheld = true;
                sample.Mouse = true;
                for (int i = 0; i < 30 && !(product.AimCommitPending && RouteAnswer.Calls > answers); i++) yield return null;
                bool waiting = product.AimCommitPending && product.DestinationGeneration == generation && RouteAnswer.Calls > answers;
                if (transition == "Escape") sample.Escape = true;
                else if (transition == "selection") Select(b);
                else if (transition == "inventory") yield return OpenInventory(receipt, "opened");
                else Game.Instance.ClickEventsController.SetPointerMode(PointerMode.Ability);
                yield return Frames(5);
                receipt["cleared"] = !product.AimCommitPending && product.DestinationGeneration != generation;
                RouteAnswer.Withheld = false;
                if (transition == "selection") Select(a);
                if (transition == "inventory") yield return CloseInventory(receipt, "closed");
                if (transition == "ability targeting") Game.Instance.ClickEventsController.ClearPointerMode();
                yield return Frames(10);
                receipt["wasAllowed"] = allowed; receipt["observedDelayedRequest"] = waiting;
                receipt["generation"] = generation; receipt["afterGeneration"] = product.DestinationGeneration;
                receipt["commits"] = product.AimOrdersCommitted - ordersBefore; receipt["moves"] = MoveOrderCounter.Count - movesBefore;
                receipt["passed"] = delayInstalled && generation > 0 && waiting && allowed && (bool)receipt["cleared"]
                    && product.DestinationGeneration != generation && (int)receipt["commits"] == 0 && (int)receipt["moves"] == 0
                    && (transition != "inventory" || (string)receipt["openedMode"] == "FullScreenUi");
            }
            Check("destination delayed routes: Escape, selection, inventory and ability targeting retired each waiting generation",
                cancellations.Count == 4 && System.Linq.Enumerable.All(cancellations, row => (bool)row["passed"]), cancellations);
            record["injectedReads"] = product.AimInjectedFrames - injected; record["gameReads"] = product.AimGameFrames - game;
            Check("destination input tier: delivered at the product input boundary on each frame", (int)record["injectedReads"] > 50 && (int)record["gameReads"] == 0, record);
        }

        private static bool SameDestination(float[] first, float[] second) =>
            first != null && second != null && first.Length == 3 && second.Length == 3 &&
            Math.Abs(first[0] - second[0]) < 0.01f && Math.Abs(first[2] - second[2]) < 0.01f;
    }
}
