using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private IEnumerator SharedFormation(UnitEntityData a, UnitEntityData b, UnitEntityData caster, JObject record)
        {
            var group = new[] { a, b, caster };
            var selection = Game.Instance.UI.SelectionManager;
            void Group()
            {
                Select(a);
                selection.SelectUnit(b.View, false, true, false);
                selection.SelectUnit(caster.View, false, true, false);
            }
            var input = new DestinationSample { Y = Screen.height * .45f };
            StartInjector();
            AimInjector.Destination = input;
            bool original = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("shared formation", () =>
            {
                AimInjector.Destination = null;
                Group();
                selection.Stop();
                product.SetDestinationControls(original);
            }));
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            var home = GroundOf(a);
            var direction = AwayFromCamera(a);
            foreach (bool enabled in new[] { false, true })
            {
                Focus(a);
                string mode = enabled ? "on" : "off";
                product.SetDestinationControls(enabled);
                var clip = new ClipRecorder(720, .9f);
                var stagesTaken = new JArray();
                var cell = new JObject { ["destination"] = product.DestinationControls, ["stages"] = stagesTaken };
                record[mode] = cell;
                int start = product.AimOrdersCommitted;
                void Snap(string stage)
                {
                    stagesTaken.Add(new JObject
                    {
                        ["stage"] = stage, ["frame"] = Time.frameCount, ["orders"] = product.AimOrdersCommitted - start,
                        ["legs"] = product.AimLegCount, ["waiting"] = product.AimCommitPending,
                        ["selected"] = new JArray(selection.SelectedUnits.Select(u => u.UniqueId)),
                        ["members"] = new JArray(group.Select(unit => new JObject
                        {
                            ["id"] = unit.UniqueId, ["x"] = unit.Position.x, ["z"] = unit.Position.z,
                            ["height"] = unit.FlyHeight, ["owner"] = product.OwnedAltitude(unit),
                            ["binding"] = InstanceOfEffect(product.BoundSourceBuff(unit) as Buff),
                            ["bar"] = product.FlyCommandShown(unit), ["walking"] = unit.Commands.Move?.IsFinished == false,
                        }))
                    });
                }

                Group();
                input.X += 60;
                input.Ground = Node(home + direction * (enabled ? -9f : 9f));
                yield return Seconds(.35f);
                Snap("ready");
                handler.OnClick(null, input.Ground.Value, 0, false, false);
                yield return clip.Record(1f);
                Snap("outbound");
                input.X += 70;
                input.Ground = Node(home - direction * (enabled ? -8f : 4f));
                yield return Frames(3);
                handler.OnClick(null, input.Ground.Value, 0, false, false);
                yield return clip.Record(.3f);
                Select(caster);
                yield return clip.Record(.55f);
                Snap("redirect");
                Group();
                selection.Stop();
                yield return Frames(6);
                Snap("stop");
                yield return clip.Record(.6f);
                Snap("still");
                input.X += 80;
                input.Ground = Node(home + direction * (enabled ? -3f : 4f));
                yield return Frames(3);
                var slots = ExpectedFormation(group, input.Ground.Value);
                handler.OnClick(null, input.Ground.Value, 0, false, false);
                yield return clip.Record(4.5f);
                Snap("recovered");
                cell["slots"] = new JArray(slots.Select(p => new JObject { ["x"] = p.x, ["z"] = p.z }));
                cell["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "shared-group-" + mode + ".gif"));
                bool ok = product.DestinationControls == enabled && product.AimOrdersCommitted == start + 6
                    && ReachedStep(a, 1.5f) && ReachedStep(b, 3.5f) && !product.OwnedAltitude(caster).HasValue
                    && group.Select((unit, i) => (unit.Position - slots[i]).To2D().magnitude).All(d => d < .5f)
                    && (long)cell["bytes"] > 0 && clip.Failure == null;
                Check("shared formation: two heights survived group reversal, Stop and a fresh order with destinations " + mode, ok, cell);
                if (!ok) yield break;
            }
            evidence.WriteJson("shared-group", record);
        }
    }
}
