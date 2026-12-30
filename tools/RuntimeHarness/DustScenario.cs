using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Controllers.Rest;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Observation only. The native ability chooses its own recipients, effects and saves.
        private sealed class DustEvents : IApplyAbilityEffectHandler, IGlobalRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleApplyBuff>
        {
            private readonly AbilityData spell;
            internal readonly JObject Receipt = new JObject();
            private readonly JArray attempted = new JArray(), applied = new JArray(), saves = new JArray(), buffs = new JArray();

            internal DustEvents(AbilityData ability)
            {
                spell = ability;
                Receipt["attempted"] = attempted;
                Receipt["applied"] = applied;
                Receipt["saves"] = saves;
                Receipt["buffs"] = buffs;
            }

            private bool Ours(AbilityExecutionContext context) => ReferenceEquals(context?.Ability, spell);

            internal static DustEvents Listening;

            // Passive prefix on the exact base-game selector for the duration of this
            // scenario. Do not substitute a requested point for the actual area origin.
            public static void ObserveAnchor(AbilityExecutionContext context, TargetWrapper anchor)
            {
                var observer = Listening;
                if (observer == null || !observer.Ours(context) || anchor == null) return;
                var data = observer.Receipt;
                data["selections"] = ((int?)data["selections"] ?? 0) + 1;
                data["anchorUnit"] = anchor.IsUnit;
                data["resolved"] = DustPoint(anchor.IsUnit ? anchor.Unit.EyePosition : anchor.Point);
                data["resolvedFrame"] = Time.frameCount;
            }

            public void OnAbilityEffectApplied(AbilityExecutionContext context)
            {
                if (!Ours(context)) return;
                Receipt["contextTarget"] = DustPoint(context.MainTarget.Point);
                Receipt["appliedFrame"] = Time.frameCount;
            }

            public void OnTryToApplyAbilityEffect(AbilityExecutionContext context, TargetWrapper target)
            {
                if (Ours(context)) attempted.Add(target.Unit?.UniqueId);
            }

            public void OnAbilityEffectAppliedToTarget(AbilityExecutionContext context, TargetWrapper target)
            {
                if (Ours(context)) applied.Add(target.Unit?.UniqueId);
            }

            public void OnEventAboutToTrigger(RuleSavingThrow evt) { }
            public void OnEventAboutToTrigger(RuleApplyBuff evt) { }
            public void OnEventDidTrigger(RuleSavingThrow evt)
            {
                if (evt.Reason?.Context?.SourceAbility != spell.Blueprint) return;
                saves.Add(new JObject { ["who"] = evt.Initiator.UniqueId, ["dc"] = evt.DifficultyClass,
                    ["roll"] = evt.RollResult, ["passed"] = evt.IsPassed, ["type"] = evt.Type.ToString() });
            }

            public void OnEventDidTrigger(RuleApplyBuff evt)
            {
                if (evt.Context?.SourceAbility != spell.Blueprint) return;
                buffs.Add(new JObject { ["who"] = evt.Initiator.UniqueId, ["name"] = evt.Blueprint.name,
                    ["guid"] = evt.Blueprint.AssetGuid, ["applied"] = evt.AppliedBuff != null });
            }
        }

        private static JArray DustPoint(Vector3 where) => new JArray(where.x, where.y, where.z);

        // Sprint 26: the harness's own computation of the spread (a sphere of the radius; a body from its feet to its eye with its
        // corpulence as radius), independent of the product's.
        private static bool DustShapeInside(float dx, float dz, float centreY, float feetY, float eyeY, float body, float radius)
        {
            double across = Math.Max(0.0, Math.Sqrt((double)dx * dx + (double)dz * dz) - Math.Max(0f, body));
            double nearest = Math.Min(Math.Max(centreY, Math.Min(feetY, eyeY)), Math.Max(feetY, eyeY));
            double up = nearest - centreY;
            return across * across + up * up <= (double)radius * radius + 1e-6;
        }

        private IEnumerator DustProbe(UnitEntityData a, UnitEntityData b)
        {
            var samples = new JArray();
            var data = new JObject { ["samples"] = samples, ["subject"] = a.UniqueId, ["control"] = b.UniqueId,
                ["input"] = "native cast commands, injected origins and height setup, native targeting query" };
            stages.Add(new JObject { ["label"] = "dust", ["record"] = data });
            var library = ResourcesLibrary.LibraryObject.GetAllBlueprints();
            var wizard = library.OfType<BlueprintCharacterClass>().Single(c => c.name == "WizardClass");
            var ability = wizard.Spellbook.SpellList.GetSpells(2).SingleOrDefault(s => s.name == "Glitterdust");
            if (ability == null) { Check("dust setup: no unique Wizard 2 Glitterdust", false, data); yield break; }
            data["guid"] = ability.AssetGuid;
            data["name"] = ability.name;
            data["components"] = new JArray(ability.ComponentsArray.Select(c => c.GetType().FullName));
            data["selectors"] = new JArray(ability.ComponentsArray.OfType<AbilitySelectTarget>().Select(s => s.GetType().Name));
            data["radius"] = ability.AoERadius.Meters;
            data["anchor"] = ability.CanTargetPoint;
            var pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).First(p => p.name.Contains("Sorcerer"));
            UnitEntityData caster = null;
            yield return RecruitBody(pregen, a, Node(a.Position + Vector3.right * 8f), u => caster = u, data, "caster");
            if (caster == null) { Check("dust setup: caster missing", false, data); yield break; }
            Unarmour(caster, data);
            caster.Stats.Intelligence.BaseValue = 18;
            for (int i = 1; i <= 3; i++) data["level" + i] = LevelUp(caster, wizard, i == 3 ? ability : null);
            var book = caster.Descriptor.GetSpellbook(wizard.Spellbook);
            book.UpdateAllSlotsSize();
            var known = book.GetKnownSpells(2).Single(s => s.Blueprint == ability);
            bool prepared = book.Memorize(known);
            Check("dust setup: native prepared Wizard spell and unmodified targeting", prepared && !product.PilotEnabled
                && !product.DestinationControls && !product.SpellFlightOption && book.CasterLevel == 3, data);
            var selector = typeof(AbilityTargetsAround).GetMethod(nameof(AbilityTargetsAround.Select));
            var hook = typeof(DustEvents).GetMethod(nameof(DustEvents.ObserveAnchor));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("dustObserver", () =>
            {
                DustEvents.Listening = null;
                harmony.Unpatch(selector, hook);
            }));
            harmony.Patch(selector, new HarmonyMethod(hook), null);
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickWithSelectedAbilityHandler>();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("dust", () => LandIfHeld(a, b)));
            foreach (string name in new[] { "floor", "low", "high", "overhead", "raised" })
            {
                if (name == "low")
                {
                    var wing = GrantWingsAbility(a, DiagnoseWings[0][2], "dust");
                    if (wing != null && !wing.IsOn) wing.IsOn = true;
                    Select(a);
                    yield return Seconds(.6f);
                    Outcome(a, "ascend");
                    yield return Seconds(1.2f);
                }
                float height = name == "floor" ? 0f : name == "low" ? 2f : name == "high" ? 2.5f : 3.5f;
                if (height > 0f) product.TrySetAltitude(a, height);
                yield return Seconds(.4f);
                RestController.ApplyRest(caster.Descriptor);
                var spell = book.GetMemorizedSpells(2).Single(s => s.Spell?.Blueprint == ability && s.Available).Spell;
                Vector3 floor = GroundOf(a);
                Vector3 point = name == "raised" || name == "overhead" ? floor : Node(floor - Vector3.right * 2f);
                var target = handler.GetTarget(name == "raised" ? a.View.gameObject : null, point, spell);
                if (target == null) { Check("dust cast: handler refused anchor", false, data); yield break; }
                var events = new DustEvents(spell);
                JObject cell = events.Receipt;
                samples.Add(cell);
                cell["case"] = name;
                cell["requested"] = DustPoint(point);
                cell["chosen"] = DustPoint(target.Point);
                cell["originUnit"] = target.IsUnit;
                cell["height"] = a.FlyHeight;
                var subjects = new JArray();
                cell["units"] = subjects;
                foreach (var u in new[] { a, b })
                {
                    subjects.Add(new JObject { ["id"] = u.UniqueId, ["feet"] = DustPoint(u.Position), ["eye"] = DustPoint(u.EyePosition),
                        ["corpulence"] = u.View.Corpulence, ["size"] = u.Descriptor.State.Size.ToString(),
                        ["preview"] = spell.WouldCurrentlyTarget(target.Point, u), ["los"] = GameHelper.CheckLOS(target.Point, u.Position),
                        ["mechanics"] = u.DistanceTo(target.Point), ["space"] = Vector3.Distance(u.Position, target.Point),
                        ["airborne"] = product.OwnedAltitude(u).HasValue,
                        ["beforeBlind"] = u.Descriptor.State.HasCondition(UnitCondition.Blindness) });
                }
                int[] spreadBefore = product.Optional("SpreadExclusions") as int[] ?? new int[2];
                var order = UnitUseAbility.CreateCastCommand(spell, target);
                EventBus.Subscribe(events);
                try
                {
                    DustEvents.Listening = events;
                    caster.Commands.Run(order);
                    for (float w = 0; w < 18f && !order.IsFinished; w += .1f) yield return Seconds(.1f);
                    yield return Seconds(.5f);
                }
                finally { DustEvents.Listening = null; EventBus.Unsubscribe(events); }
                cell["result"] = order.Result.ToString();
                foreach (JObject row in subjects)
                {
                    var u = (string)row["id"] == a.UniqueId ? a : b;
                    row["afterBlind"] = u.Descriptor.State.HasCondition(UnitCondition.Blindness);
                    row["afterFeet"] = DustPoint(u.Position);
                    row["effects"] = new JArray(u.Descriptor.Buffs.Enumerable.Where(x => x.Context?.SourceAbility == ability)
                        .Select(x => x.Blueprint.name));
                }
                Check("dust cast: native targeting observation " + name, order.Result == UnitCommand.ResultType.Success &&
                    cell["resolved"] != null && Math.Abs((float)cell["height"] - height) < .001f, cell);
                if (request.Scenario == "s26-dust-open")
                {
                    // Sprint 26 (H3): the shared decision. The preview equals the cast's selection for every body; an airborne body's
                    // membership is the spread's (the harness's own computation from the recorded body and centre); grounded bodies stay native.
                    int[] spreadAfter = product.Optional("SpreadExclusions") as int[] ?? new int[2];
                    cell["castExclusions"] = spreadAfter[0] - spreadBefore[0];
                    var attempted = new HashSet<string>((cell["attempted"] as JArray ?? new JArray()).Select(x => (string)x));
                    var centre = cell["resolved"] as JArray;
                    bool agree = centre != null;
                    foreach (JObject row in subjects)
                    {
                        bool inCast = attempted.Contains((string)row["id"]);
                        row["inCast"] = inCast;
                        if (centre == null) continue;
                        var feet = (JArray)row["feet"]; var eye = (JArray)row["eye"];
                        bool shape = DustShapeInside((float)feet[0] - (float)centre[0], (float)feet[2] - (float)centre[2], (float)centre[1],
                            (float)feet[1], (float)eye[1], (float)row["corpulence"], 3.048f);
                        row["shape"] = shape;
                        // Codex S26 R1-F2: under a centre in mid-air (more than 1.5 m above the body's feet on the floor) a grounded body
                        // is judged by its space as well.
                        bool judged = (bool)row["airborne"] || (float)centre[1] - (float)feet[1] > .25f;
                        row["judged"] = judged;
                        agree &= (bool)row["preview"] == inCast && (!judged || inCast == shape);
                    }
                    cell["shapeAgrees"] = agree;
                    // Codex S26 R1-F5: the cast's application is the selection, every recipient carries the dust, and blindness follows its own failed save.
                    var appliedSet = new HashSet<string>((cell["applied"] as JArray ?? new JArray()).Select(x => (string)x));
                    var saves = (cell["saves"] as JArray ?? new JArray()).OfType<JObject>().ToList();
                    foreach (JObject row in subjects)
                    {
                        string id = (string)row["id"];
                        bool inCast = (bool)row["inCast"];
                        bool dusted = (row["effects"] as JArray ?? new JArray()).Any(e => (string)e == "GlitterdustBuff");
                        bool blind = (row["effects"] as JArray ?? new JArray()).Any(e => (string)e == "GlitterdustBlindnessBuff");
                        var save = saves.FirstOrDefault(sv => (string)sv["who"] == id);
                        agree &= appliedSet.Contains(id) == inCast && dusted == inCast
                            && (!inCast || (save != null && blind == ((bool?)save["passed"] == false)));
                    }
                    cell["shapeAgrees"] = agree;
                    Check("dust shape: " + name + " - the preview equals the cast's selection, the dust and blindness follow it, and a judged body is inside exactly when its space meets the 10 ft spread",
                        agree, cell);
                }
                yield return Shot("s15-dust-" + name);
                // Let the spell end on its own clock. A prior effect must not masquerade as a new hit.
                for (float w = 0; w < 25f && new[] { a, b }.Any(u => u.Descriptor.Buffs.Enumerable.Any(x => x.Context?.SourceAbility == ability)); w += .25f)
                    yield return Seconds(.25f);
                Check("dust end: clean boundary " + name, !new[] { a, b }.Any(u =>
                    u.Descriptor.Buffs.Enumerable.Any(x => x.Context?.SourceAbility == ability)), cell);
            }
        }
    }
}
