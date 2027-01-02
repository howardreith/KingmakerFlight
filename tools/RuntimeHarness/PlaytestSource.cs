using System;
using System.Collections;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R1): the flight source a playtest flies on. A `-spell` scenario is the owner's
    /// configuration: spell flight on (chosen at the main menu) and a Wizard's Fly (Call of the Wild's on that stack,
    /// Flight's own alone) cast on the wingless flyer, which then takes off on the spell; no Wings are granted. Otherwise the
    /// flyer is granted Wings, switched on, as before.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        // Set from the scenario name: "s16-orders-spell-open" flies on the spell.
        private bool playtestSpell;

        // The scenarios that fly on the spell (chosen before the save loads).
        internal static bool PlaytestSpellScenario(string scenario) =>
            (scenario.StartsWith("s16-", StringComparison.Ordinal) || scenario.StartsWith("s19-", StringComparison.Ordinal)) && scenario.Contains("-spell");

        /// <summary>
        /// Gives the flyer its source and reports whether it is ready: the granted Wings (switched on), or exactly one Fly
        /// effect cast on it by the Wizard with no Wings granted. The Wizard is sent well behind the flyer so it never stands
        /// in a route, an approach or a fight.
        /// </summary>
        private IEnumerator PlaytestSource(UnitEntityData a, JObject record, Action<bool> ready, Action<ActivatableAbility> wings = null)
        {
            if (!playtestSpell)
            {
                var granted = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
                if (granted != null && !granted.IsOn) granted.IsOn = true;
                record["source"] = "wings";
                wings?.Invoke(granted);
                ready(granted != null);
                yield break;
            }
            var spell = new JObject { ["option"] = product.SpellFlightOption, ["stack"] = WithCallOfTheWild ? "Call of the Wild" : "Flight alone" };
            record["source"] = spell;
            UnitEntityData wizard = null;
            // Three copies prepared: the real-time cells recast after the spell's expiry and its dispel.
            yield return CastFlyWithWizard(a, spell, w => wizard = w, 3);
            string[] effects = product.FlyEffects(a);
            spell["effectsAfterCast"] = new JArray(effects);
            string[] effect = effects.Length == 1 ? effects[0].Split('|') : null;
            if (effect != null && effect.Length >= 2) flySpellBuff = effect[1];
            spell["grantedWings"] = wingsGrants.Count;
            if (wizard != null)
            {
                Vector3 back = a.Position - AwayFromCamera(a).normalized * 12f;
                wizard.Commands.InterruptAll();
                wizard.Position = ObstacleAnalyzer.GetNearestNode(back).clampedPosition;
                Game.Instance.UI.SelectionManager.UnselectUnit(wizard);
                spell["wizard"] = wizard.UniqueId;
                spell["wizardDistance"] = wizard.DistanceTo(a);
                playtestWizard = wizard;
            }
            yield return Seconds(.5f);
            bool ok = wizard != null && effects.Length == 1 && wingsGrants.Count == 0 && product.SpellFlightOption;
            spell["ready"] = ok;
            ready(ok);
        }

        // The Wizard who cast the playtest's Fly (null on Wings).
        private UnitEntityData playtestWizard;

        // The buff the source watch binds a spell flyer's takeoffs to (null on Wings, where the watch expects the Wings).
        private Func<string> PlaytestSpellBuff => playtestSpell ? () => flySpellBuff : (Func<string>)null;

        // The source a check's text names.
        private string PlaytestSourceName => playtestSpell ? "Fly-spell flyer" : "Wings flyer";
    }
}
