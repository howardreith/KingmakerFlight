using System;
using System.Collections;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage B, round 2 (Codex R1-F6), "s13-fly-unrequested-open": the negative control of the exposure boundary.
    /// The harness makes no lab request in this run. With Call of the Wild its own Fly is verified and stays an ordinary
    /// spell (learned, prepared and cast as in any game, its effect recognized), but Flight does not fly on it: no command
    /// is drawn, the player's ascend and the direct takeoff are refused, while the Wings still take off as before.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator FlyUnrequested(UnitEntityData a)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-unrequested", ["record"] = record });
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("landFlyUnrequested", () => LandIfHeld(a)));
            record["request"] = result["flySpellRequest"];
            record["admitted"] = product.FlySpellFlightAdmitted;
            record["existing"] = product.ExistingFly;
            record["registration"] = product.FlySpellRegistration;
            record["spellFlightOption"] = product.SpellFlightOption;
            record["offered"] = product.FlySpellOffered;
            // Sprint 14: with the defaults Flight's own Fly is registered for saves but never listed beside the verified Fly,
            // the spell-flight option is off and spell flight is not admitted.
            Check("fly unrequested: no lab request; with Call of the Wild its Fly verified and Flight's own off, and spell flight not admitted",
                result["flySpellRequest"] == null && WithCallOfTheWild && product.ExistingFly == "Verified" && product.FlySpellRegistration == "RegisteredUnlisted"
                && !product.FlySpellOffered && !product.SpellFlightOption && !product.FlySpellFlightAdmitted, record);
            Unarmour(a, record);
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            record["effects"] = new JArray(product.FlyEffects(a));
            record["command"] = product.FlyCommandShown(a);
            record["activeSource"] = product.ActiveFlightSource(a);
            CommandOutcome ascend = Outcome(a, "ascend", record, "ascend");
            yield return Seconds(1f);
            record["direct"] = product.TryTakeOff(a, 0.5f);
            yield return Seconds(0.5f);
            record["grounded"] = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            Check("fly unrequested: the ordinary spell is cast and its effect recognized, but no Fly command is drawn and neither the player's ascend nor the direct takeoff flies on it",
                wizard != null && product.FlyEffects(a).Length == 1 && (string)record["command"] == null && (string)record["activeSource"] == null
                && ascend != null && !ascend.Accepted && (string)record["direct"] != null && (bool)record["grounded"], record);

            // The Wings still work as before.
            var wingsRecord = new JObject();
            record["wings"] = wingsRecord;
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "fly-unrequested");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1.5f);
            CommandOutcome onWings = Outcome(a, "ascend", wingsRecord, "takeoff");
            yield return Seconds(1.2f);
            wingsRecord["source"] = product.SourcedFlightOf(a);
            Outcome(a, "land", wingsRecord, "land");
            yield return Seconds(1.5f);
            if (wings != null) wings.IsOn = false;
            Check("fly unrequested: the Wings still take off and land as before",
                wings != null && onWings != null && onWings.Accepted && ((string)wingsRecord["source"] ?? "").StartsWith("BuffWings", StringComparison.Ordinal) && product.OwnedAltitude(a) == null, wingsRecord);
        }
    }
}
