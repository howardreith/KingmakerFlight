using System;
using System.Collections;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // One recorder from the first moving frame through landing. No repositioning or
        // height setup inside the take. Only the box uses injected native mouse readings.
        private IEnumerator FormationTake(UnitEntityData[] party, DestinationSample input, JObject record)
        {
            var scene = new JObject { ["input"] = "injected native drag, resolved ground clicks and command API Land" };
            record["take"] = scene;
            var wings = party[0];
            var spell = party[1];
            var walker = party[2];
            var selection = Game.Instance.UI.SelectionManager;
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            ListenForPointerTicks();
            Select(wings);
            Focus(wings);
            scene["setWings"] = product.TrySetAltitude(wings, 1.37f);
            scene["setSpell"] = product.TrySetAltitude(spell, 3.50f);
            var home = GroundOf(wings);
            var direction = AwayFromCamera(wings);
            var far = Node(home + direction * 8f);
            var back = Node(home - direction * 3f);
            var side = Node(home + Vector3.Cross(Vector3.up, direction) * 5f);
            var clip = new ClipRecorder(800, 1f);
            var trail = new JArray();
            scene["trail"] = trail;
            Vector3[] starts = party.Select(u => u.Position).ToArray();

            void Mark(string stage)
            {
                var at = new JObject
                {
                    ["stage"] = stage, ["game"] = Game.Instance.TimeController.GameTime.TotalSeconds,
                    ["frame"] = Time.frameCount, ["clip"] = clip.FrameCount, ["legs"] = product.AimLegCount,
                    ["orders"] = product.AimOrdersCommitted,
                    ["selected"] = new JArray(selection.SelectedUnits.Select(u => u.UniqueId)),
                    ["positions"] = new JArray(party.Select((u, i) => new JObject {
                        ["id"] = u.UniqueId, ["x"] = u.Position.x, ["z"] = u.Position.z,
                        ["height"] = u.FlyHeight, ["owner"] = product.OwnedAltitude(u),
                        ["distance"] = (u.Position - starts[i]).To2D().magnitude
                    }))
                };
                trail.Add(at);
            }

            void AimAt(Vector3 ground)
            {
                input.X += 65f;
                input.Y = Screen.height * .3f;
                input.Ground = ground;
            }
            void Go(Vector3 ground) => handler.OnClick(null, ground, 0, false, false);
            IEnumerator Change(Vector3 ground, float height)
            {
                AimAt(ground);
                input.Ctrl = true;
                yield return clip.Record(.15f, 1);
                float rise = height - product.AimTarget.GetValueOrDefault();
                input.Y += (60f * rise + Math.Sign(rise) * 5f) * Screen.height / 1080f;
                yield return clip.Record(.17f, 1);
                Go(ground);
                input.Ctrl = false;
            }

            AimAt(far);
            yield return Seconds(.4f);
            Go(far);
            yield return Seconds(.3f);
            Mark("moving");
            yield return clip.Capture();
            int before = product.AimOrdersCommitted;
            var camera = Game.GetCamera();
            Vector2[] screen = party.Select(u => (Vector2)camera.WorldToScreenPoint(u.Position)).ToArray();
            Vector2 low = screen.Aggregate(Vector2.Min) - Vector2.one * (Screen.height * .055f);
            Vector2 high = screen.Aggregate(Vector2.Max) + Vector2.one * (Screen.height * .115f);
            var corners = new[] { low, high, new Vector2(low.x, high.y), new Vector2(high.x, low.y) };
            int start = Array.FindIndex(corners, GroundPixel);
            scene["corner"] = start;
            if (start < 0 || !camera.pixelRect.Contains(corners[start ^ 1]))
            {
                Check("formation take: room to draw the selection box", false, scene);
                yield break;
            }

            bool visible = false;
            ScriptPoint(input, corners[start], true);
            yield return clip.Record(.1f, 1);
            scene["pressOrders"] = product.AimOrdersCommitted - before;
            scene["movingAtPress"] = product.AimLegCount == 1 && wings.Commands.Move != null && !wings.Commands.Move.IsFinished;
            for (int i = 1; i <= 8; i++)
            {
                ScriptPoint(input, Vector2.Lerp(corners[start], corners[start ^ 1], i / 8f), true);
                yield return clip.Capture();
                visible |= Game.Instance.UI.MultiSelection.HasActiveBox;
            }
            yield return clip.Record(.12f, 1);
            scene["box"] = visible && Game.Instance.UI.MultiSelection.HasActiveBox;
            scene["heldOrders"] = product.AimOrdersCommitted - before;
            ScriptPoint(input, corners[start ^ 1], false);
            yield return clip.Record(.16f, 1);
            EndScript(input);
            Mark("selected");
            scene["dragOrders"] = product.AimOrdersCommitted - before;
            scene["pendingAfterDrag"] = product.AimCommitPending;
            bool selected = party.All(u => selection.SelectedUnits.Contains(u));
            if (!selected)
            {
                scene["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "selection-miss.gif"));
                Check("formation take: native box includes both flyers and the walker", false, scene);
                yield break;
            }

            starts = party.Select(u => u.Position).ToArray();
            AimAt(far);
            yield return clip.Record(.12f);
            Go(far);
            yield return clip.Record(.82f, 2);
            Mark("level");
            AimAt(back);
            Go(back);
            yield return clip.Record(.45f, 2);
            Mark("reverse");
            yield return Change(far, 2.65f);
            yield return clip.Record(.16f, 1);
            yield return clip.Record(1.4f, 1, () => wings.FlyHeight > 1.5f && spell.FlyHeight < 3.45f);
            Mark("diagonal");
            float handoff = wings.FlyHeight;
            AimAt(side);
            Go(side);
            yield return clip.Record(.55f, 2);
            Mark("redirect");
            Select(wings);
            yield return clip.Record(.15f);
            selection.Stop();
            yield return clip.Record(.24f, 1);
            Mark("single");
            float from = wings.FlyHeight;
            yield return Change(GroundOf(wings), 5.65f);
            yield return clip.Record(4f, 1, () => wings.FlyHeight >= (5.65f + from) * .5f);
            // Pro review R22 probe: what the vertical edit at the flyer's own point gave.
            scene["afterChange"] = new JObject { ["message"] = product.PlayerMessage, ["lastOrder"] = product.AimLastOrder, ["from"] = from, ["height"] = wings.FlyHeight,
                ["trace"] = new JArray((product.AimTrace ?? new string[0]).Reverse().Take(10).Reverse().Cast<object>().ToArray()) };
            Mark("stop");
            selection.Stop();
            float stopped = wings.FlyHeight;
            yield return clip.Record(.46f, 1);
            Mark("hover");
            var result = Outcome(wings, "land");
            yield return clip.Record(20f, 1, () => wings.FlyHeight < .01f && !product.OwnedAltitude(wings).HasValue);
            yield return clip.Record(.6f, 2);
            Mark("land");
            scene["frames"] = clip.FrameCount;
            scene["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "party-take.gif"));
            scene["trace"] = new JArray(product.AimTrace);
            bool ok = (bool)scene["box"] && (int)scene["dragOrders"] == 0 && handoff > 1.37f && handoff < 2.65f
                // The Wings flyer landed (Pro review R22: LandedState asks that nothing at all is owned, never true while the
                // spell flyer is still airborne).
                && stopped > from && stopped < 5.65f && result?.Accepted == true && !product.OwnedAltitude(wings).HasValue && wings.FlyHeight < .01f
                && product.OwnedAltitude(spell).HasValue && !product.OwnedAltitude(walker).HasValue
                && walker.FlyHeight == 0 && clip.Failure == null && (long)scene["bytes"] > 0;
            Check("formation take: moving selection through individual Stop and landing", ok, scene);
            evidence.WriteJson("party-take", scene);
        }
    }
}
