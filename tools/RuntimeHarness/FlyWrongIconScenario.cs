using System;
using System.Collections;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Pro's W1 of Sprint 13 ("s13-fly-wrong-icon-open"), outdoors and out of combat: a companion with both Wings and the
    /// Fly spell; an aimed climb (the Diagonal scenario's climb, 8 m ahead), pressed halfway on the action of the source that
    /// does not hold the flight, through the bar slot's own pointer handlers (injected UGUI events, no physical input), held
    /// through the arrival, then released with a click. Compared with the same climb uninterrupted, and with a press on the
    /// right source's action, whose hold and landing click stand.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator FlyWrongIcon(UnitEntityData a)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-wrong-icon", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landFlyWrongIcon", () => LandIfHeld(a)));
            Unarmour(a, record);
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w);
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "fly-wrong-icon");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1.5f);
            record["slot"] = wings == null ? null : EnsureWingsSlot(a, wings);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            record["sources"] = new JArray(product.ActiveSourceNames(a));
            Vector3 forward = a.View.transform.forward;
            forward.y = 0f;
            forward.Normalize();

            var plain = new JObject();
            record["spellUninterrupted"] = plain;
            yield return WrongIconClimb(a, wings, forward, "spell", null, plain);
            var wingsOnSpell = new JObject();
            record["wingsPressedDuringSpellClimb"] = wingsOnSpell;
            yield return WrongIconClimb(a, wings, -forward, "spell", "wings", wingsOnSpell);
            var plainWings = new JObject();
            record["wingsUninterrupted"] = plainWings;
            yield return WrongIconClimb(a, wings, forward, "wings", null, plainWings);
            var flyOnWings = new JObject();
            record["flyPressedDuringWingsClimb"] = flyOnWings;
            yield return WrongIconClimb(a, wings, -forward, "wings", "fly", flyOnWings);
            var rightIcon = new JObject();
            record["flyPressedDuringSpellClimb"] = rightIcon;
            yield return WrongIconClimb(a, wings, forward, "spell", "fly", rightIcon);

            float spellEnd = Get(plain, "heightAtArrival"), wingsEnd = Get(plainWings, "heightAtArrival");
            Check("fly wrong icon: a press on the Wings action halfway through a climb on the Fly spell is refused and holds nothing: the climb arrives at the uninterrupted order's height with its own arrival message, and the click leaves the flight on the spell",
                Climbed(plain) && WrongPress(wingsOnSpell, spellEnd) && ((string)wingsOnSpell["wingsClick"] ?? "").Contains("Fly spell")
                && ((string)wingsOnSpell["sourceAfter"] ?? "").IndexOf("Fly", StringComparison.Ordinal) >= 0, record);
            Check("fly wrong icon: a press on the Fly command halfway through a Wings climb is refused and holds nothing: the climb arrives at the uninterrupted order's height with its own arrival message, and the click leaves the flight on the Wings",
                Climbed(plainWings) && WrongPress(flyOnWings, wingsEnd) && ((string)flyOnWings["flyClick"] ?? "").Contains("|Refuse|")
                && ((string)flyOnWings["sourceAfter"] ?? "").StartsWith("BuffWings", StringComparison.Ordinal), record);
            Check("fly wrong icon: a press on the Fly command during its own climb still holds the height through the arrival, and its click lands the flight",
                (bool)rightIcon["pressed"] && Math.Abs(Get(rightIcon, "heightAtArrival") - Get(rightIcon, "heightAtPress")) < 0.1f && spellEnd - Get(rightIcon, "heightAtPress") > 0.5f
                && ((string)rightIcon["lastOrder"] ?? "").Contains("held the height") && ((string)rightIcon["flyClick"] ?? "").Contains("|Land|")
                && rightIcon["heightAfter"].Type == JTokenType.Null, record);
            if (wings != null) wings.IsOn = false;
            yield return Seconds(1f);
        }

        private static float Get(JObject c, string key) => c[key] == null || c[key].Type == JTokenType.Null ? -1f : (float)c[key];

        // An uninterrupted climb: it took off on its source, climbed more than half a metre past its halfway height and
        // arrived with its own arrival (not a held one).
        private static bool Climbed(JObject c) =>
            Get(c, "heightAtArrival") - Get(c, "heightAtHalf") > 0.5f && !((string)c["lastOrder"] ?? "").Contains("held the height");

        // A wrong-icon press: pressed at halfway, the climb went on past it to the uninterrupted height (within 0.15 m), its
        // arrival is its own, the click was refused as that source's refusal (no held-change refusal) and left it airborne.
        private static bool WrongPress(JObject c, float uninterrupted) =>
            (bool)c["pressed"] && (bool)c["released"] && Get(c, "heightAtArrival") - Get(c, "heightAtPress") > 0.5f
            && Math.Abs(Get(c, "heightAtArrival") - uninterrupted) < 0.15f && !((string)c["lastOrder"] ?? "").Contains("held the height")
            && (int)c["heldChangeRefusals"] == 0 && Math.Abs(Get(c, "heightAfter") - Get(c, "heightAtArrival")) < 0.1f;

        /// <summary>
        /// One climb on <paramref name="source"/> ("spell" or "wings") along <paramref name="direction"/>: taken off, aimed
        /// 8 m ahead with the Diagonal scenario's climb, pressed halfway on <paramref name="pressOn"/> ("fly", "wings" or
        /// none) through the slot's pointer-down, held through the arrival, released with a click; then landed for the next.
        /// </summary>
        private IEnumerator WrongIconClimb(UnitEntityData a, ActivatableAbility wings, Vector3 direction, string source, string pressOn, JObject c)
        {
            c["source"] = source;
            c["pressOn"] = pressOn;
            Select(a);
            yield return Seconds(0.3f);
            c["takeoff"] = source == "spell" ? product.ClickFlyCommand(a) : (string)UiClick(WingsSlot(a, wings))["wingsClick"];
            yield return Seconds(1.5f);
            c["flightSource"] = product.SourcedFlightOf(a);
            c["heightStart"] = product.OwnedAltitude(a);
            Vector3 to = Node(GroundOf(a) + direction * 8f);
            yield return AimTo(a, to, GlideUpPixels, c, "preview");
            float[] route = product.AimPreviewRoute;
            float length = product.AimRouteMetres ?? 8f;
            c["routeMetres"] = length;
            c["forecast"] = product.AimTarget;
            yield return CommitAim(a, to, GlideUpPixels, c);
            for (float w = 0f; w < 15f && product.AimDescentPending && AlongRoute(route, a.Position) < length / 2f; w += Time.unscaledDeltaTime) yield return null;
            c["heightAtHalf"] = product.OwnedAltitude(a);
            c["alongAtHalf"] = AlongRoute(route, a.Position);
            ActionBarSlot slot = pressOn == null ? null : pressOn == "fly" ? FlyUiSlot(a) : WingsSlot(a, wings);
            int refusals = product.WingsHeldChangeRefusals;
            PointerEventData press = slot == null ? null : SlotDown(slot);
            c["pressed"] = press != null;
            c["heightAtPress"] = product.OwnedAltitude(a);
            for (float w = 0f; w < 15f && product.AimDescentPending; w += Time.unscaledDeltaTime) yield return null;
            yield return Seconds(0.3f);
            c["heightAtArrival"] = product.OwnedAltitude(a);
            c["alongAtArrival"] = AlongRoute(route, a.Position);
            c["lastOrder"] = product.AimLastOrder;
            c["released"] = press != null && SlotRelease(slot, press);
            yield return Seconds(1.5f);
            c["flyClick"] = product.FlyCommandLastClick;
            c["wingsClick"] = product.WingsLastClick;
            c["heldChangeRefusals"] = product.WingsHeldChangeRefusals - refusals;
            c["heightAfter"] = product.OwnedAltitude(a);
            c["sourceAfter"] = product.SourcedFlightOf(a);
            if (product.OwnedAltitude(a).HasValue)
            {
                if (product.FlyingOnSpell(a)) c["landed"] = product.ClickFlyCommand(a);
                else Outcome(a, "land", c, "land");
                yield return Seconds(1.5f);
            }

            c["groundedAfter"] = !product.OwnedAltitude(a).HasValue;
        }
    }
}
