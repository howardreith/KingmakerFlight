using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 23 (E2), `s23-fall-open`: the first genuine fall behind the Falling option, with the maneuverability pilot on and a
    /// Wings flyer in the open area. Hits are the game's own RuleDealDamage from the ally with the Fly check's d20 forced (the
    /// fall's own d6 are the game's): the option off keeps the 10 ft drop for a miss by five or more; on, a miss by two still drops
    /// 10 ft; a miss by five or more at 5 m falls once for 1d6 with exactly one wing check (the damage, dealt on the ground, starts
    /// none); at 2.5 m it falls less than 10 ft for no damage; a fall paused the frame it begins applies nothing while paused and
    /// once after; the option cannot change while anyone is airborne.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator FallCells(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's RuleDealDamage with the Fly check's d20 forced; the Falling option through the product" };
            stages.Add(new JObject { ["label"] = "fall23", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("falls", () =>
            {
                ForcedDice.Uninstall(harmony);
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
            record["optionAtStart"] = product.FallingOption;
            record["pilotSwitch"] = product.SetPilot(true);
            int modifier = (int?)record["flyModifierTotal"] ?? 0;
            bool ready = product.FallCounts != null && product.FallingOption == false && product.PilotEnabled;
            Check("fall setup: a Wings flyer in the open area, the pilot on, the Falling option off by default", ready, record);
            if (!ready) yield break;

            // A · the option off: a miss by five or more drops 10 ft, as before.
            var off = new JObject();
            record["off"] = off;
            yield return FallHit(a, b, 5f, 1, off);
            Check("fall off: with the Falling option off a miss by five or more drops 10 ft and nothing falls",
                (int)off["checks"] == 1 && (int)off["drops"] == 1 && (int)off["begun"] == 0, off);
            LandIfHeld(a, b);
            yield return Seconds(1.5f);
            record["optionOn"] = product.SetFallingOption(true);
            record["optionNow"] = product.FallingOption;

            // B · on: a miss by two drops 10 ft.
            var two = new JObject();
            record["missByTwo"] = two;
            yield return FallHit(a, b, 5f, Math.Max(1, 8 - modifier), two);
            CheckWhen(product.FallingOption, "the Falling option on", "fall miss by two: with the option on a miss by one to four still drops 10 ft and nothing falls",
                () => (int)two["checks"] == 1 && (int)two["drops"] == 1 && (int)two["begun"] == 0, two);

            // C · on: a miss by five or more at 5 m falls once for 1d6.
            var five = new JObject();
            record["missByFive"] = five;
            yield return FallHit(a, b, 5f, 1, five);
            CheckWhen(product.FallingOption && (bool)five["airborneBefore"], "the Falling option on and the flyer at 5 m",
                "fall at 5 m: a miss by five or more falls once from 5 m for 1d6 through the game's damage, one wing check, grounded, the fall observed",
                () => (int)five["checks"] == 1 && (int)five["drops"] == 0 && (int)five["begun"] == 1 && (int)five["applied"] == 1 && (bool)five["grounded"]
                    && (int?)five["fallDice"] == 1 && (int)five["fallHp"] >= 1 && (int)five["fallHp"] <= 6 && (int)five["checksLater"] == 0, five);

            // D · on: at 2.5 m less than 10 ft: no damage.
            var low = new JObject();
            record["lowFall"] = low;
            yield return FallHit(a, b, 2.5f, 1, low);
            CheckWhen(product.FallingOption && (bool)low["airborneBefore"], "the Falling option on and the flyer at 2.5 m",
                "fall below 10 ft: a miss by five or more at 2.5 m lands the flyer with no falling damage",
                () => (int)low["begun"] == 1 && (int)low["applied"] == 1 && (bool)low["grounded"] && (int?)low["fallDice"] == 0 && (int)low["fallHp"] == 0, low);

            // E · on: paused the frame the fall begins: nothing while paused, once after.
            var pause = new JObject();
            record["pause"] = pause;
            yield return FallHit(a, b, 5f, 1, pause, pauseAfter: true);
            CheckWhen(product.FallingOption && (bool)pause["airborneBefore"], "the Falling option on and the flyer at 5 m",
                "fall pause: a fall paused as it begins applies nothing while paused and its damage once after the game resumes",
                () => (int)pause["appliedWhilePaused"] == 0 && (int)pause["applied"] == 1 && (int)pause["begun"] == 1, pause);

            // F · the option does not change while anyone is airborne.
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
            Check("fall option: the Falling option is refused while anyone is airborne and changes on the ground",
                change["refusal"]?.Type == JTokenType.String && (bool)change["stillOn"] && string.IsNullOrEmpty((string)change["offOnGround"]) && (bool)change["nowOff"], change);
            record["rows"] = new JArray((product.Optional("FallObservations") as string[] ?? new string[0]).Cast<object>().ToArray());
            evidence.WriteJson("fall23", record);
        }

        private IEnumerator FallHit(UnitEntityData a, UnitEntityData b, float height, int die, JObject row, bool pauseAfter = false)
        {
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
            row["airborneBefore"] = Math.Abs((product.OwnedAltitude(a) ?? -1f) - height) < .02f;
            ForcedDice.Always = die;
            ForcedDice.Only = ForcedDice.FlightChecksOnly;
            int[] hits = (int[])product.Optional("WingHitCounts") ?? new int[4];
            int[] falls = product.FallCounts ?? new int[3];
            int rows = (product.Optional("FallObservations") as string[] ?? new string[0]).Length;
            row["die"] = die;
            Rulebook.Trigger(new RuleDealDamage(b, a, new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D4), PhysicalDamageForm.Bludgeoning))));
            if (pauseAfter)
            {
                yield return null;
                Game.Instance.IsPaused = true;
                yield return SecondsRealtime(3f);
                row["appliedWhilePaused"] = (product.FallCounts ?? new int[3])[1] - falls[1];
                Game.Instance.IsPaused = false;
            }
            yield return WaitFor("the hit resolved", 8, () => !product.OwnedAltitude(a).HasValue || (((int[])product.Optional("WingHitCounts") ?? new int[4])[0] > hits[0] && !a.View.MovementAgent.IsReallyMoving));
            yield return Seconds(2f);
            int[] hitsAfter = (int[])product.Optional("WingHitCounts") ?? new int[4];
            int[] fallsAfter = product.FallCounts ?? new int[3];
            row["checks"] = hitsAfter[0] - hits[0];
            row["drops"] = hitsAfter[2] - hits[2];
            row["begun"] = fallsAfter[0] - falls[0];
            row["applied"] = fallsAfter[1] - falls[1];
            row["cancelled"] = fallsAfter[2] - falls[2];
            row["grounded"] = !product.OwnedAltitude(a).HasValue;
            row["lastFall"] = product.LastFall;
            var newRows = (product.Optional("FallObservations") as string[] ?? new string[0]).Skip(rows).ToArray();
            row["rows"] = new JArray(newRows.Cast<object>().ToArray());
            string fall = newRows.FirstOrDefault(r => r.Split('|').Length > 3 && r.Split('|')[3] == "fall" && r.Split('|')[1] == a.UniqueId);
            row["fallRow"] = fall;
            if (fall != null)
            {
                string[] f = fall.Split('|');
                string dice = f.FirstOrDefault(x => x.StartsWith("dice=", StringComparison.Ordinal));
                string hp = f.FirstOrDefault(x => x.StartsWith("hp=", StringComparison.Ordinal));
                row["fallDice"] = dice != null && int.TryParse(dice.Substring(5), out int n) ? n : -1;
                string[] hpParts = hp?.Substring(3).Split(new[] { "->" }, StringSplitOptions.None);
                row["fallHp"] = hpParts != null && hpParts.Length == 2 && int.TryParse(hpParts[0], out int h0) && int.TryParse(hpParts[1], out int h1) ? h0 - h1 : -1;
            }
            // No second wing check after the fall's damage (it is dealt on the ground).
            yield return Seconds(1f);
            row["checksLater"] = (((int[])product.Optional("WingHitCounts") ?? new int[4])[0]) - hitsAfter[0];
            ForcedDice.Only = null;
        }
    }
}
