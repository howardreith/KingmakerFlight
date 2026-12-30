using System;
using System.Collections;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        internal static bool SharedSaveScenario(string name) => name == "s15-mass-pair-write" || name == "s15-mass-pair-read"
            || name == "s15-mass-one-write" || name == "s15-mass-one-read";
        private bool MassSave => SharedSaveScenario(request.Scenario);
        private bool SingleMassReader => request.Scenario == "s15-mass-one-read";
        private string SharedAbility => WithCallOfTheWild ? ProviderMass : OwnMass;
        private string SharedBuff => WithCallOfTheWild ? CotwFlyBuffGuid : OwnMassBuff;

        private JObject SharedBinding(UnitEntityData unit)
        {
            var effect = unit.Descriptor.Buffs.Enumerable.SingleOrDefault(b => b.Blueprint.AssetGuid == SharedBuff);
            var source = product.BoundSourceBuff(unit) as Buff;
            var caster = effect?.Context?.MaybeCaster;
            return new JObject
            {
                ["instance"] = InstanceOfEffect(effect), ["bound"] = InstanceOfEffect(source),
                ["owner"] = effect?.Owner?.Unit?.UniqueId, ["caster"] = caster?.UniqueId,
                ["ability"] = effect?.Context?.SourceAbility?.AssetGuid, ["buff"] = effect?.Blueprint.AssetGuid,
                ["level"] = effect?.Context?.Params?.CasterLevel, ["end"] = effect?.EndTime.Ticks,
                ["seconds"] = effect?.TimeLeft.TotalSeconds, ["clock"] = Game.Instance.TimeController.GameTime.Ticks,
                ["bar"] = product.FlyCommandShown(unit), ["admitted"] = product.FlyEffectIsFlightSource(unit),
                ["book"] = SavedFlightState.Spellbook(caster, SharedAbility, 7)
            };
        }

        private void RecordSharedReferences(byte[] zip, string first, string companion)
        {
            foreach (string name in new[] { first, companion })
            {
                var state = trial[name];
                string id = (string)state["unit"];
                var saved = SavedFlightState.ReadLevel(zip, id, SharedBuff, SharedAbility, 7, id);
                state["archive"] = saved;
                var effects = saved["effects"] as JArray;
                bool high = (float)state["carrier"] > 0;
                RequireSave("shared reference " + name, saved["error"] == null && effects?.Count == (high ? 1 : 0)
                    && (float?)saved["units"]?[0]?["flyHeight"] == 0
                    && (!high || (!string.IsNullOrEmpty((string)effects[0]["reference"])
                        && (string)effects[0]["ability"] == SharedAbility && (int?)effects[0]["casterLevel"] == 13
                        && (string)effects[0]["caster"] == (string)state["mass"]["caster"]
                        && JToken.DeepEquals(saved["spellbook"], state["mass"]["book"]))), state);
            }
        }

        private IEnumerator SharedSavePlay(string path)
        {
            TrialUnpause();
            RequireSave("shared stack", (string)result["massRequest"] == "requested" && product.MassFlyGuid == SharedAbility
                && product.SpellFlightOption && !product.AllowUnsourcedFlight && !product.DestinationControls && !product.PilotEnabled);
            if (!Cold)
            {
                yield return EnterOpenArea(flyer, second, false);
                RequireSave("shared site", openSpot.HasValue);
                yield return SharedCast(flyer, second, false, false);
                RequireSave("shared airborne pair", ReachedStep(flyer, 1.5f) && ReachedStep(second, 3.5f));
                yield return SaveOnce(1.5f);
                yield break;
            }

            RecordSharedReferences(File.ReadAllBytes(path), "first", "companion");
            var actor = product.BoundSourceBuff(second) as Buff;
            var caster = actor?.Context?.MaybeCaster;
            var peer = product.BoundSourceBuff(flyer) as Buff;
            RequireSave("shared bindings", actor != null && caster != null && ReachedStep(second, 3.5f)
                && (SingleMassReader ? peer == null && FlyBuffOn(flyer) == null && product.FlyCommandShown(flyer) == null
                    : peer != null && !ReferenceEquals(actor, peer) && peer.Context.MaybeCaster == caster && ReachedStep(flyer, 1.5f)));
            evidence.Shot("shared-cold");
            if (request.Scenario == "s15-mass-one-write")
            {
                var attempts = new JArray();
                trial["attempts"] = attempts;
                yield return SharedDispel(flyer, caster, attempts, trial);
                // Codex S24 R1-F1: the dispelled recipient lands while B stays at 3.5 m: the per-recipient landed state.
                yield return WaitFor("selective descent", 10, () => RecipientLanded(flyer) && !product.FlyDescending(flyer));
                RequireSave("removed just one", FlyBuffOn(flyer) == null && product.FlyCommandShown(flyer) == null
                    && ReferenceEquals(actor, product.BoundSourceBuff(second)) && ReachedStep(second, 3.5f)
                    && (bool?)attempts.Last?["success"] == true);
                yield return SaveOnce(0);
                yield break;
            }

            var actors = SingleMassReader ? new[] { second } : new[] { flyer, second };
            var moves = new JArray();
            trial["moves"] = moves;
            StartInjector();
            var input = new DestinationSample();
            AimInjector.Destination = input;
            product.SetDestinationControls(true);
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("restoreDestinations",
                () => product.SetDestinationControls(false)));
            foreach (var unit in actors)
            {
                Select(unit);
                Focus(unit);
                var from = unit.Position;
                var buff = product.BoundSourceBuff(unit);
                float height = unit.FlyHeight;
                int orders = product.AimOrdersCommitted;
                var goal = Node(GroundOf(unit) + AwayFromCamera(unit) * 2.5f);
                input.X += 60;
                input.Ground = goal;
                yield return Seconds(.4f);
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, goal, 0, false, false);
                yield return WaitFor("independent order", 15, () => product.AimOrdersCommitted == orders + 1
                    && product.AimLegCount == 0 && !product.AimCommitPending);
                var step = new JObject { ["id"] = unit.UniqueId, ["from"] = height, ["arrival"] = unit.FlyHeight,
                    ["metres"] = (unit.Position - from).To2D().magnitude, ["miss"] = (unit.Position - goal).To2D().magnitude,
                    ["bound"] = InstanceOfEffect(product.BoundSourceBuff(unit) as Buff),
                    ["other"] = (unit == flyer ? second : flyer).FlyHeight };
                moves.Add(step);
                RequireSave("shared move", ReachedStep(unit, height) && ReferenceEquals(buff, product.BoundSourceBuff(unit))
                    && (float)step["metres"] > 1 && (float)step["miss"] < .4f, step);
                step["land"] = product.ClickFlyCommand(unit);
                yield return WaitFor("shared landing", 10, () => RecipientLanded(unit));
                step["bar"] = product.FlyCommandShown(unit);
                Vector3 ground = unit.Position;
                var walk = new UnitMoveTo(Node(ground + AwayFromCamera(unit) * 1.8f), .3f);
                unit.Commands.Run(walk);
                yield return WaitFor("ground movement", 12, () => walk.IsFinished);
                step["walk"] = HorizontalDistance(ground, unit.Position);
                RequireSave("shared land and walk", step["land"] != null && (float)step["walk"] > 1f && RecipientLanded(unit)
                    && ReferenceEquals(buff, FlyBuffOn(unit)) && product.FlyCommandShown(unit) != null
                    && (unit != flyer || (ReachedStep(second, 3.5f) && ReferenceEquals(actor, product.BoundSourceBuff(second)))), step);
            }
            evidence.Shot("shared-ground");
        }
    }
}
