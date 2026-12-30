using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 23 (E2), `s23-fall-open`: the first genuine fall, available only to the lab, with the maneuverability pilot on and
    /// a Wings flyer in the open area. Hits are the game's own RuleDealDamage from the ally with the Fly check's d20 forced (the
    /// fall's own d6 are the game's). Every verdict (FallEvidenceRules) reconciles what the harness measures itself (Codex
    /// R2-F3): every engine damage rule to the flyer through the harness's own rulebook listener, the hit points sampled before
    /// and after, the height before the hit, and each frame whether the unit is released and on the navigation floor, with the
    /// product's own report. Cells: no fall setting is saved and the switch starts off; the switch off keeps the 10 ft drop; on,
    /// a miss by two still drops; a miss by five or more at 5 m falls once for 1d6 at or after contact; at 2.5 m no impact;
    /// Flight disabled the frame the fall begins injures no further; a fall paused as it begins is held (the pause measured, the
    /// harness's pause restored on any exit) and settles once after; the switch is refused while anyone is airborne.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        /// <summary>The harness's own record of every engine damage rule dealt to one unit.</summary>
        private sealed class DamageWatch : IGlobalRulebookHandler<RuleDealDamage>
        {
            internal string Target;
            internal readonly List<JObject> Seen = new List<JObject>();

            public void OnEventAboutToTrigger(RuleDealDamage evt) { }

            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (evt?.Target == null || evt.Target.UniqueId != Target) return;
                List<BaseDamage> parts = evt.DamageBundle.ToList();
                List<DirectDamage> direct = parts.OfType<DirectDamage>().ToList();
                Seen.Add(new JObject
                {
                    ["frame"] = Time.frameCount,
                    ["from"] = evt.Initiator?.UniqueId,
                    ["self"] = evt.Initiator != null && evt.Initiator.UniqueId == Target,
                    ["damage"] = evt.Damage,
                    ["parts"] = parts.Count,
                    ["direct"] = direct.Count,
                    ["d6"] = direct.Count == 1 && parts.Count == 1 && direct[0].Dice.Dice == DiceType.D6 ? direct[0].Dice.Rolls : -1,
                });
            }
        }

        /// <summary>Codex R4 (R2-F3): the harness's own record of every d20 the unit rolls (the Fly check's resolved die).</summary>
        private sealed class D20Watch : IGlobalRulebookHandler<RuleRollD20>
        {
            internal string Target;
            internal readonly List<int> Results = new List<int>();

            public void OnEventAboutToTrigger(RuleRollD20 evt) { }

            public void OnEventDidTrigger(RuleRollD20 evt)
            {
                if (evt?.Initiator != null && evt.Initiator.UniqueId == Target) Results.Add(evt.Result);
            }
        }

        // Codex R3 (R2-F3): the entity's elevation above the engine's placement raycast surface (NativeProbe.GroundBelow; the
        // navigation anchor keeps the query's height on this planar navmesh, NATIVE-CONTRACT), NaN without a surface.
        private static float Elevation(UnitEntityData a)
        {
            float? ground = NativeProbe.GroundBelow(a.Position);
            return ground.HasValue ? a.Position.y - ground.Value : float.NaN;
        }

        // Released by Flight, the native carrier back at zero, and the entity on the measured surface.
        private bool OnFloor(UnitEntityData a)
        {
            float e = Elevation(a);
            return !product.OwnedAltitude(a).HasValue && Math.Abs(a.FlyHeight) < .001f && !float.IsNaN(e) && Math.Abs(e) < .05f;
        }

        private IEnumerator FallCells(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's RuleDealDamage with the Fly check's d20 forced; the lab's Falling switch" };
            stages.Add(new JObject { ["label"] = "fall23", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("falls", () =>
            {
                ForcedDice.Only = null;
                ForcedDice.Uninstall(harmony);
                // Activation and pause are restored by the teardown only where the harness changed them (activationChange, pauseChange).
                LandIfHeld(a, b);
                product.SetFallingOption(false);
                product.SetPilot(false);
                a.Descriptor.Damage = 0;
            }));
            if (!openSpot.HasValue) { Check("fall setup: an open spot", false, record); yield break; }
            yield return WorldStart(a, openSpot.Value, "s23-fall");
            Unarmour(a, record);
            RaiseHitPoints(a);
            record["diceInstalled"] = ForcedDice.Install(harmony);
            record["pilotSwitch"] = product.SetPilot(true);
            bool ready = product.FallCounts != null && product.PilotEnabled;
            Check("fall setup: a Wings flyer in the open area, the pilot on", ready, record);
            if (!ready) yield break;

            // Codex R2-F1: nothing saved or shown reaches the fall; the lab switch starts off.
            var exposure = new JObject();
            record["exposure"] = exposure;
            Type settings = product.ProductType("KingmakerFlight.Native.FlightSettings");
            exposure["settingsType"] = settings != null;
            exposure["savedFallingMember"] = settings == null ? null : (JToken)(settings.GetMember("Falling").Length > 0);
            exposure["switchAtStart"] = product.FallingOption;
            Check("fall exposure: no saved setting holds the fall and the lab switch starts off",
                settings != null && !(bool)exposure["savedFallingMember"] && !(bool)exposure["switchAtStart"], exposure);

            // A · the switch off: a miss by five or more drops 10 ft, as before.
            var off = new JObject();
            record["off"] = off;
            yield return FallHit(a, b, 5f, 1, off);
            Check("fall off: with the switch off a miss by five or more drops 10 ft, the hit's own injury only",
                FallEvidenceRules.NoFall(Facts(off)), off);
            LandIfHeld(a, b);
            yield return Seconds(1.5f);
            record["switchOn"] = product.SetFallingOption(true);
            record["switchNow"] = product.FallingOption;
            int modifier = (int?)record["flyModifierTotal"] ?? 0;

            // B · on: a miss by two drops 10 ft.
            var two = new JObject();
            record["missByTwo"] = two;
            yield return FallHit(a, b, 5f, Math.Max(1, 8 - modifier), two);
            CheckWhen(product.FallingOption, "the switch on", "fall miss by two: with the switch on a miss by one to four still drops 10 ft, the hit's own injury only",
                () => FallEvidenceRules.NoFall(Facts(two)) && FallEvidenceRules.MissedByOneToFour(Facts(two)), two);

            // C · on: a miss by five or more at 5 m falls once for 1d6.
            var five = new JObject();
            record["missByFive"] = five;
            yield return FallHit(a, b, 5f, 1, five);
            CheckWhen(product.FallingOption && (bool)five["airborneBefore"], "the switch on and the flyer at 5 m",
                "fall at 5 m: a miss by five or more falls once: grounded (measured), one engine impact of 1d6 at or after contact, hit points lost equal to the hit and the impact, one agreeing product row",
                () => FallEvidenceRules.OneFall(Facts(five)) && (int)five["checksLater"] == 0, five);

            // D · on: at 2.5 m less than 10 ft: no impact.
            var low = new JObject();
            record["lowFall"] = low;
            yield return FallHit(a, b, 2.5f, 1, low);
            CheckWhen(product.FallingOption && (bool)low["airborneBefore"], "the switch on and the flyer at 2.5 m",
                "fall below 10 ft: a miss by five or more at 2.5 m lands the flyer (measured) with no engine impact",
                () => FallEvidenceRules.OneFall(Facts(low)), low);

            // E · on: Flight disabled the frame the fall begins: no injury beyond the hit (Codex R2-F2's recovery).
            var disabled = new JObject();
            record["disabled"] = disabled;
            yield return FallHit(a, b, 5f, 1, disabled, interrupt: "disable");
            CheckWhen(product.FallingOption && (bool)disabled["airborneBefore"], "the switch on and the flyer at 5 m",
                "fall disabled: Flight disabled the frame a fall begins ends it with no engine impact and the hit's own injury only",
                () => FallEvidenceRules.DisabledRecovery((bool)disabled["pendingAtDisable"], (bool)disabled["disableTookEffect"], (bool)disabled["reenabled"], Facts(disabled)), disabled);

            // F · on: paused the frame the fall begins: held while paused (measured), once after.
            var pause = new JObject();
            record["pause"] = pause;
            yield return FallHit(a, b, 5f, 1, pause, interrupt: "pause");
            CheckWhen(product.FallingOption && (bool)pause["airborneBefore"], "the switch on and the flyer at 5 m",
                "fall pause: a fall paused as it begins deals nothing while the pause is in effect and settles once after the resume",
                () => FallEvidenceRules.HeldWhilePaused((bool)pause["pausedThroughout"], (bool)pause["pendingDuringPause"], (int)pause["impactsDuringPause"], (int)pause["hpChangeDuringPause"], (bool)pause["resumed"], Facts(pause)), pause);

            // G · the switch does not change while anyone is airborne.
            var change = new JObject();
            record["change"] = change;
            Outcome(a, "ascend", change, "takeoff");
            yield return WaitFor("takeoff", 8, () => ReachedStep(a, .5f));
            change["refusal"] = product.SetFallingOption(false);
            change["stillOn"] = product.FallingOption;
            LandIfHeld(a, b);
            yield return Seconds(1.5f);
            change["offOnGround"] = product.SetFallingOption(false);
            change["nowOff"] = !product.FallingOption;
            Check("fall option: the lab switch is refused while anyone is airborne and changes on the ground",
                change["refusal"]?.Type == JTokenType.String && (bool)change["stillOn"] && string.IsNullOrEmpty((string)change["offOnGround"]) && (bool)change["nowOff"], change);
            record["rows"] = new JArray((product.Optional("FallObservations") as string[] ?? new string[0]).Cast<object>().ToArray());
            evidence.WriteJson("fall23", record);
        }

        private static FallFacts Facts(JObject row) => new FallFacts
        {
            HeightBefore = (float?)row["elevationBefore"] ?? float.NaN,
            OwnedBefore = (float?)row["heightBefore"] ?? float.NaN,
            CarrierBefore = (float?)row["carrierBefore"] ?? float.NaN,
            HeightAfter = (float?)row["elevationAfter"] ?? float.NaN,
            IncomingRules = (int?)row["incomingRules"] ?? -1,
            IncomingDamage = (int?)row["incomingDamage"] ?? -1,
            ImpactRules = (int?)row["impactRules"] ?? -1,
            ImpactDice = (int?)row["impactDice"] ?? -1,
            ImpactDamage = (int?)row["impactDamage"] ?? -1,
            OtherRules = (int?)row["otherRules"] ?? -1,
            HpLost = (int?)row["hpLost"] ?? -1,
            Grounded = (bool?)row["grounded"] ?? false,
            GroundedFrame = (int?)row["groundedFrame"] ?? -1,
            ImpactFrame = (int?)row["impactFrame"] ?? -1,
            Checks = (int?)row["checks"] ?? -1,
            Failures = (int?)row["failures"] ?? -1,
            D20Rolls = (int?)row["d20Rolls"] ?? -1,
            Margin = (int?)row["margin"] ?? int.MinValue,
            Drops = (int?)row["drops"] ?? -1,
            Begun = (int?)row["begun"] ?? -1,
            Applied = (int?)row["applied"] ?? -1,
            FallRows = (int?)row["fallRows"] ?? -1,
            RowDice = (int?)row["rowDice"] ?? -1,
            RowHpLost = (int?)row["rowHpLost"] ?? -1,
        };

        private IEnumerator FallHit(UnitEntityData a, UnitEntityData b, float height, int die, JObject row, string interrupt = null)
        {
            bool activeBefore = false, harnessPaused = false;
            if (!product.OwnedAltitude(a).HasValue)
            {
                Outcome(a, "ascend", row, "takeoff");
                yield return WaitFor("takeoff", 8, () => ReachedStep(a, .5f));
            }
            if (Math.Abs((product.OwnedAltitude(a) ?? 0f) - height) > .01f)
            {
                row["climb"] = product.TrySetAltitude(a, height);
                yield return WaitFor("at " + height, 8, () => ReachedStep(a, height));
            }
            yield return Seconds(.5f);
            float before = product.OwnedAltitude(a) ?? -1f;
            row["airborneBefore"] = Math.Abs(before - height) < .02f;
            row["heightBefore"] = before;
            row["elevationBefore"] = Elevation(a);
            row["carrierBefore"] = a.FlyHeight;
            ForcedDice.Always = die;
            ForcedDice.Only = ForcedDice.FlightChecksOnly;
            var watch = new DamageWatch { Target = a.UniqueId };
            var d20 = new D20Watch { Target = a.UniqueId };
            row["flyModifier"] = product.FlyModifierTotal(a);
            EventBus.Subscribe(watch);
            EventBus.Subscribe(d20);
            try
            {
                int[] hits = (int[])product.Optional("WingHitCounts") ?? new int[4];
                int[] falls = product.FallCounts ?? new int[3];
                int rows = (product.Optional("FallObservations") as string[] ?? new string[0]).Length;
                int hpBefore = a.Descriptor.HPLeft;
                row["die"] = die;
                Rulebook.Trigger(new RuleDealDamage(b, a, new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D4), PhysicalDamageForm.Bludgeoning))));
                if (interrupt == "disable")
                {
                    // The wing check resolves on a later frame (s23-4: a disable in the hit's own frame came before any fall):
                    // Flight is disabled on the first frame a fall is pending.
                    int waited = 0;
                    while (waited < 180 && (product.FallCounts ?? new int[3])[0] == falls[0])
                    {
                        waited++;
                        yield return null;
                    }
                    row["framesToFall"] = waited;
                    row["pendingAtDisable"] = (product.FallCounts ?? new int[3])[0] - falls[0] == 1 && (product.FallCounts ?? new int[3])[1] == falls[1];
                    activeBefore = product.Active;
                    activationChange.Record(activeBefore, false);
                    product.SetEnabled(false);
                    row["disableTookEffect"] = activeBefore && !product.Active;
                }
                if (interrupt == "pause")
                {
                    yield return null;
                    harnessPaused = !Game.Instance.IsPaused;
                    if (harnessPaused)
                    {
                        pauseChange.Record(false, true);
                        SetPaused(true);
                    }
                    int hpPause = a.Descriptor.HPLeft;
                    int seenPause = watch.Seen.Count(e => (bool)e["self"]);
                    int[] fallsPause = product.FallCounts ?? new int[3];
                    bool throughout = Game.Instance.IsPaused;
                    for (float w = 0f; w < 3f; w += 0.1f)
                    {
                        yield return new WaitForSecondsRealtime(0.1f);
                        throughout &= Game.Instance.IsPaused;
                    }
                    int[] fallsEnd = product.FallCounts ?? new int[3];
                    row["pausedThroughout"] = throughout;
                    row["pendingDuringPause"] = fallsPause[0] - falls[0] == 1 && fallsEnd[1] - falls[1] == 0 && fallsEnd[2] - falls[2] == 0;
                    row["impactsDuringPause"] = watch.Seen.Count(e => (bool)e["self"]) - seenPause;
                    row["hpChangeDuringPause"] = a.Descriptor.HPLeft - hpPause;
                    // Codex R4 (R3-F1): only a pause the harness made is undone; an existing pause fails the cell instead.
                    row["harnessPaused"] = harnessPaused;
                    if (harnessPaused && HarnessUndo.Begin(pauseChange, () => Game.Instance.IsPaused, SetPaused))
                        for (float w = 0f; w < 2f && Game.Instance.IsPaused; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                    row["resumed"] = harnessPaused && !Game.Instance.IsPaused && HarnessUndo.Verify(pauseChange, true, () => Game.Instance.IsPaused, "pause") == null;
                }
                // Each frame for six game seconds: the first frame the unit is released and on the floor.
                int groundedFrame = -1;
                for (float start = Time.time; Time.time - start < 6f;)
                {
                    if (groundedFrame < 0 && OnFloor(a)) groundedFrame = Time.frameCount;
                    yield return null;
                }
                if (interrupt == "disable")
                {
                    // Codex R4 (R3-F1): the owned change restored to its captured value, read back.
                    bool undone = HarnessUndo.Begin(activationChange, () => product.Active, product.SetEnabled);
                    row["reenabled"] = undone && product.Active == activeBefore && HarnessUndo.Verify(activationChange, true, () => product.Active, "product activation") == null;
                }
                int[] hitsAfter = (int[])product.Optional("WingHitCounts") ?? new int[4];
                int[] fallsAfter = product.FallCounts ?? new int[3];
                row["checks"] = hitsAfter[0] - hits[0];
                row["failures"] = hitsAfter[1] - hits[1];
                row["d20Results"] = new JArray(d20.Results.Cast<object>().ToArray());
                row["d20Rolls"] = d20.Results.Count;
                if (d20.Results.Count == 1 && row["flyModifier"]?.Type == JTokenType.Integer) row["margin"] = 10 - (d20.Results[0] + (int)row["flyModifier"]);
                row["drops"] = hitsAfter[2] - hits[2];
                row["touchdowns"] = hitsAfter[3] - hits[3];
                row["begun"] = fallsAfter[0] - falls[0];
                row["applied"] = fallsAfter[1] - falls[1];
                row["cancelled"] = fallsAfter[2] - falls[2];
                row["lastFall"] = product.LastFall;
                row["hpLost"] = hpBefore - a.Descriptor.HPLeft;
                row["grounded"] = OnFloor(a);
                row["groundedFrame"] = groundedFrame;
                row["heightAfter"] = product.OwnedAltitude(a);
                row["elevationAfter"] = Elevation(a);
                row["carrierAfter"] = a.FlyHeight;
                var incoming = watch.Seen.Where(e => (string)e["from"] == b.UniqueId).ToList();
                var impact = watch.Seen.Where(e => (bool)e["self"] && (int)e["direct"] == 1 && (int)e["parts"] == 1).ToList();
                row["rules"] = new JArray(watch.Seen.Cast<object>().ToArray());
                row["incomingRules"] = incoming.Count;
                row["incomingDamage"] = incoming.Sum(e => (int)e["damage"]);
                row["impactRules"] = impact.Count;
                row["impactDice"] = impact.Count == 1 ? (int)impact[0]["d6"] : -1;
                row["impactDamage"] = impact.Sum(e => (int)e["damage"]);
                row["impactFrame"] = impact.Count > 0 ? (int)impact[0]["frame"] : -1;
                row["otherRules"] = watch.Seen.Count - incoming.Count - impact.Count;
                string[] newRows = (product.Optional("FallObservations") as string[] ?? new string[0]).Skip(rows).ToArray();
                row["observations"] = new JArray(newRows.Cast<object>().ToArray());
                string[] fallRows = newRows.Where(r => r.Split('|').Length > 3 && r.Split('|')[3] == "fall" && r.Split('|')[1] == a.UniqueId).ToArray();
                row["fallRows"] = fallRows.Length;
                if (fallRows.Length > 0)
                {
                    string[] f = fallRows[0].Split('|');
                    string dice = f.FirstOrDefault(x => x.StartsWith("dice=", StringComparison.Ordinal));
                    string hp = f.FirstOrDefault(x => x.StartsWith("hp=", StringComparison.Ordinal));
                    row["rowDice"] = dice != null && int.TryParse(dice.Substring(5), out int n) ? n : -1;
                    string[] hpParts = hp?.Substring(3).Split(new[] { "->" }, StringSplitOptions.None);
                    row["rowHpLost"] = hpParts != null && hpParts.Length == 2 && int.TryParse(hpParts[0], out int h0) && int.TryParse(hpParts[1], out int h1) ? h0 - h1 : -1;
                }
                // No second wing check after the impact (it is dealt on the ground).
                yield return Seconds(1f);
                row["checksLater"] = (((int[])product.Optional("WingHitCounts") ?? new int[4])[0]) - hitsAfter[0];
            }
            finally
            {
                EventBus.Unsubscribe(watch);
                EventBus.Unsubscribe(d20);
                ForcedDice.Only = null;
            }
        }
    }
}
