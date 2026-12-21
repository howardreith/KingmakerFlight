using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Compare raw rows, filtered choices and compatibility definitions separately from registration diagnostics.
        private JObject OfferSnapshot()
        {
            var rows = new JArray();
            var own = ResourcesLibrary.TryGetBlueprint(FlightFlyAbilityGuid);
            foreach (BlueprintSpellList list in ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintSpellList>()
                .Where(l => l.AssetGuid == WizardListGuid || product.FlySpellOfferLists.Contains(l.name)))
            {
                var raw = list.SpellsByLevel[3].Spells;
                rows.Add(new JObject
                {
                    ["name"] = list.name,
                    ["raw"] = raw.Count(s => s == own),
                    ["filtered"] = list.GetSpells(3).Count(s => s == own),
                    ["others"] = string.Join(",", raw.Where(s => s != own).Select(s => s?.AssetGuid)),
                });
            }

            return new JObject
            {
                ["active"] = product.Active, ["setting"] = product.SpellFlightOption, ["saved"] = product.SpellOptionInFile,
                ["admitted"] = product.FlySpellFlightAdmitted, ["definitions"] = own != null && ResourcesLibrary.TryGetBlueprint(FlightFlyBuffGuid) != null,
                ["wizard3"] = new JArray(WizardLevel3Flies()), ["rows"] = rows,
            };
        }

        private bool OffersMatch(JToken state, bool active)
        {
            string[] expected = WithCallOfTheWild ? new[] { CotwFlyAbilityGuid } : active ? new[] { FlightFlyAbilityGuid } : new string[0];
            int copies = active && !WithCallOfTheWild ? 1 : 0;
            return state != null && (bool)state["active"] == active && (bool)state["admitted"] == active
                && (bool)state["saved"] && (bool)state["setting"] && (bool)state["definitions"]
                && state["wizard3"].Values<string>().SequenceEqual(expected) && state["rows"].Any()
                && state["rows"].All(r => (int)r["raw"] == copies && (int)r["filtered"] == copies);
        }

        private int SelectionHooks()
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var methods = new[]
            {
                typeof(Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectSpell).GetMethod("Check"),
                typeof(Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer).GetMethod("SetupSpellSelectorView", flags),
                typeof(Kingmaker.UI._ConsoleUI.CharGen.Phases.Spells.CharGenSpellsPhaseVM).GetMethod("GetSpellsCollection", flags)
            };
            return methods.Count(m =>
            {
                if (!harmony.GetPatchedMethods().Contains(m)) return false;
                var patches = harmony.GetPatchInfo(m);
                return patches.Prefixes.Concat(patches.Postfixes).Any(p => p.owner == "KingmakerFlight");
            });
        }

        private IEnumerator FlyLifecycle(UnitEntityData a)
        {
            var r = new JObject { ["start"] = OfferSnapshot() };
            r["selectionHooks"] = SelectionHooks();
            stages.Add(new JObject { ["label"] = "fly-lifecycle", ["record"] = r });
            bool delayed = request.Scenario == "s14-fly-delayed-open";
            Check("fly lifecycle start: saved option and library load", OffersMatch(r["start"], true)
                && (!delayed || ((bool?)result["earlyDisable"] == true && OffersMatch(result["inactiveAtMenu"], false))), r);
            activationChange.Record(product.Active, false);
            for (int i = 1; i <= 2; i++)
            {
                product.SetEnabled(false);
                yield return Seconds(.5f);
                r["off" + i] = OfferSnapshot();
                if (i == 1) yield return DisabledLearners(a, r);
                product.SetEnabled(true);
                yield return Seconds(.5f);
                r["on" + i] = OfferSnapshot();
                Check("fly lifecycle cycle: disabled and restored once " + i, OffersMatch(r["off" + i], false) && OffersMatch(r["on" + i], true), r);
            }

            if (product.Active == activationChange.Before) activationChange.Settled();
            unloadAttempted = true;
            result["unloadAttempted"] = true;
            unloadFirstReturned = product.InvokeRegisteredUnload();
            if (unloadFirstReturned == true) ConfirmUnloaded();
            yield return Seconds(.5f);
            r["unloaded"] = OfferSnapshot();
            r["returned"] = unloadFirstReturned;
            r["hooks"] = SpellHooks();
            r["selectionAfter"] = SelectionHooks();
            Check("fly lifecycle unload: definitions retained and offers withdrawn", unloadFirstReturned == true
                && (int)r["selectionHooks"] == (WithCallOfTheWild ? 3 : 0) && (int)r["selectionAfter"] == 0
                && SpellHooks() == "" && OffersMatch(r["unloaded"], false), r);
        }

        private IEnumerator DisabledLearners(UnitEntityData a, JObject record)
        {
            BlueprintUnit body = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).First(p => p.name.Contains("Sorcerer"));
            foreach (string name in new[] { "WizardClass", "SorcererClass" })
            {
                bool wizard = name == "WizardClass";
                var cls = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>().First(c => c.name == name);
                UnitEntityData learner = null;
                yield return RecruitBody(body, a, a.Position + a.View.transform.right * (wizard ? 3f : -3f), u => learner = u, record, name + "Body");
                if (wizard) learner.Stats.Intelligence.BaseValue = 16;
                for (int n = 1; n < (wizard ? 5 : 6); n++) LevelUp(learner, cls, null);
                var ability = (BlueprintAbility)ResourcesLibrary.TryGetBlueprint(WithCallOfTheWild ? CotwFlyAbilityGuid : FlightFlyAbilityGuid);
                var level = LevelUp(learner, cls, ability);
                record[name] = level;
                Check("fly lifecycle learner: " + name, (bool?)level["thirdLevelRow"] == true
                    && level["flyChoices"].Values<string>().SequenceEqual(WithCallOfTheWild ? new[] { CotwFlyAbilityGuid } : new string[0])
                    && (bool?)level["selected"] == WithCallOfTheWild, level);
            }
        }
    }
}
