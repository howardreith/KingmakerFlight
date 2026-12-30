using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 23 (E1), `s23-observe-open`: the damage-free fall observer on real lift changes of a Wings flyer in the open area,
    /// before any injury exists: the Wings switched off at 3 m; a failed DC 10 wing check at 5 m (the game's own RuleDealDamage
    /// from the ally, forced dice) dropping 10 ft; a failed check at 0.5 m touching down; Flight disabled at 2 m; an ordinary
    /// landing. For each, the product's own observation row (FlightApi.FallObservations) must name the event with its category,
    /// the hit points must change only by the hit itself, and no row may be a fall.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator FallObserve(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the Wings toggle, the game's RuleDealDamage with forced dice, Flight's enable switch and the land command" };
            stages.Add(new JObject { ["label"] = "observe23", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fall observe", () =>
            {
                ForcedDice.Uninstall(harmony);
                // Activation is restored by the teardown only where the harness changed it (activationChange).
                LandIfHeld(a, b);
                product.SetPilot(false);
                a.Descriptor.Damage = 0;
            }));
            if (!openSpot.HasValue) { Check("observe setup: an open spot", false, record); yield break; }
            yield return WorldStart(a, openSpot.Value, "s23-observe");
            var wings = a.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(x => x.Blueprint.AssetGuid == DiagnoseWings[0][2]);
            Unarmour(a, record);
            RaiseHitPoints(a);
            record["diceInstalled"] = ForcedDice.Install(harmony);
            record["observerPresent"] = product.Optional("FallObservations") is string[];
            Check("observe setup: a Wings flyer in the open area, the product's fall observer present", wings != null && (bool)record["observerPresent"], record);
            if (wings == null || !(bool)record["observerPresent"]) yield break;

            // 1 · Wings off at 3 m.
            var off = new JObject();
            record["wingsOff"] = off;
            yield return ObserveTakeoff(a, 3f, off);
            int before = Rows().Length;
            int hp = a.Descriptor.HPLeft;
            wings.IsOn = false;
            yield return Seconds(2.5f);
            ObservedRow(a, before, off, hp);
            CheckWhen((bool)off["airborneBefore"], "the flyer at 3 m on its Wings",
                "observe wings off: switching the Wings off at 3 m is observed as a source loss with a safe restore, no damage, no fall",
                () => Row(off, "SourceLost", "source lost, safe restore; no fall") && (int)off["hpChange"] == 0, off);
            wings.IsOn = true;
            yield return Seconds(1f);

            // 2 · A failed wing check at 5 m drops 10 ft; 3 · a failed check at 0.5 m touches down.
            LandIfHeld(a, b);
            yield return Seconds(1.5f);
            record["pilotSwitch"] = product.SetPilot(true);
            foreach (var hit in new[] { new { Name = "wingDrop", Height = 5f, Expect = "wing drop of 10 ft; no fall", Reason = (string)null },
                new { Name = "touchdown", Height = .5f, Expect = "failed check, safe landing; no fall", Reason = "FlyCheckFailed" } })
            {
                var row = new JObject();
                record[hit.Name] = row;
                yield return ObserveTakeoff(a, hit.Height, row);
                int rowsBefore = Rows().Length;
                int hpBefore = a.Descriptor.HPLeft;
                // Codex R1-F5: the hit's own damage, read from its rule, must equal the hit points lost (no other injury).
                yield return ObservedHit(a, b, hit.Height, row);
                yield return Seconds(1.5f);
                ObservedRow(a, rowsBefore, row, hpBefore);
                // Codex R2 (R1-F5): the current hit in the row (its most recent entry), the measured movement.
                CurrentEntry(row, b);
                row["heightAfter"] = product.OwnedAltitude(a);
                row["elevationAfter"] = Elevation(a);
                row["carrierAfter"] = a.FlyHeight;
                row["grounded"] = OnFloor(a);
                bool expectDrop = hit.Name == "wingDrop";
                CheckWhen((bool)row["airborneBefore"], "the flyer at " + hit.Height + " m, the pilot on",
                    hit.Name == "wingDrop" ? "observe wing drop: a failed wing check at 5 m is observed as a 10 ft drop with the hit's own damage listed, no other damage, no fall"
                        : "observe touchdown: a failed wing check at 0.5 m is observed as a safe landing with the hit's own damage listed, no other damage, no fall",
                    () => FallEvidenceRules.ObservedHit(Row(row, hit.Reason, hit.Expect), (double?)row["currentAgo"] ?? double.NaN, (int?)row["currentDamage"] ?? -1,
                        (bool?)row["currentFromAlly"] ?? false, (int?)row["incomingRules"] ?? -1, (int?)row["rulesToFlyer"] ?? -1, (int?)row["ruleDamage"] ?? -1,
                        -((int?)row["hpChange"] ?? 1), (int?)row["checks"] ?? -1, (int?)row["failures"] ?? -1, (int?)row["drops"] ?? -1, (int?)row["touchdowns"] ?? -1,
                        expectDrop, (float?)row["heightBefore"] ?? float.NaN, (float?)row["rowAfter"] ?? float.NaN, (float?)row["elevationAfter"] ?? float.NaN,
                        (float?)row["heightAfter"] ?? float.NaN, (bool)row["grounded"], (float?)row["rowBefore"] ?? float.NaN,
                        (float?)row["elevationBefore"] ?? float.NaN, (float?)row["carrierAfter"] ?? float.NaN), row);
            }
            LandIfHeld(a, b);
            yield return Seconds(1.5f);
            product.SetPilot(false);

            // 4 · Flight disabled at 2 m; 5 · an ordinary landing.
            var disable = new JObject();
            record["disable"] = disable;
            yield return ObserveTakeoff(a, 2f, disable);
            int disableRows = Rows().Length;
            int hpDisable = a.Descriptor.HPLeft;
            bool activeBefore = product.Active;
            activationChange.Record(activeBefore, false);
            product.SetEnabled(false);
            yield return Seconds(2f);
            ObservedRow(a, disableRows, disable, hpDisable);
            // Codex R4 (R3-F1): the owned change restored to its captured value, read back.
            bool undone = HarnessUndo.Begin(activationChange, () => product.Active, product.SetEnabled);
            disable["restored"] = undone && HarnessUndo.Verify(activationChange, true, () => product.Active, "product activation") == null;
            yield return Seconds(1f);
            CheckWhen((bool)disable["airborneBefore"], "the flyer at 2 m",
                "observe disable: disabling Flight at 2 m is observed as a harmless recovery, no damage, no fall",
                () => Row(disable, "Disabled", "harmless recovery (Disabled); no fall") && (int)disable["hpChange"] == 0, disable);

            var land = new JObject();
            record["land"] = land;
            yield return ObserveTakeoff(a, 1.5f, land);
            int landRows = Rows().Length;
            int hpLand = a.Descriptor.HPLeft;
            Outcome(a, "land", land, "landCommand");
            yield return WaitFor("landed", 15, () => !product.OwnedAltitude(a).HasValue && !a.View.MovementAgent.IsReallyMoving);
            yield return Seconds(.5f);
            ObservedRow(a, landRows, land, hpLand);
            CheckWhen((bool)land["airborneBefore"], "the flyer at 1.5 m",
                "observe land: an ordinary landing is observed as such, no damage, no fall",
                () => Row(land, "Landed", "ordinary landing; no fall") && (int)land["hpChange"] == 0, land);

            record["rows"] = new JArray(Rows().Cast<object>().ToArray());
            record["falls"] = (int?)product.Optional("FallsObserved");
            record["damageToFlyers"] = (int?)product.Optional("FallDamageToFlyers");
            Check("observe falls: no observed lift change is a fall (positive evidence is required, none exists yet)", (int?)record["falls"] == 0, record);
            evidence.WriteJson("observe23", record);
        }

        private string[] Rows() => product.Optional("FallObservations") as string[] ?? new string[0];

        private int lastHitDamage;

        // One hit at `height`: the game's RuleDealDamage from the ally with the Fly check's d20 forced to 1; its dealt damage kept.
        private IEnumerator ObservedHit(UnitEntityData a, UnitEntityData b, float height, JObject row)
        {
            ForcedDice.Always = 1;
            ForcedDice.Only = ForcedDice.FlightChecksOnly;
            int[] before = (int[])product.Optional("WingHitCounts") ?? new int[4];
            var watch = new DamageWatch { Target = a.UniqueId };
            Kingmaker.PubSubSystem.EventBus.Subscribe(watch);
            // Codex R3-F1: the listener leaves on every exit, an interrupted iterator's disposal included.
            try
            {
                var rule = Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage(b, a,
                    new Kingmaker.RuleSystem.Rules.Damage.DamageBundle(new Kingmaker.RuleSystem.Rules.Damage.PhysicalDamage(new Kingmaker.RuleSystem.DiceFormula(1, Kingmaker.RuleSystem.DiceType.D4), Kingmaker.Enums.Damage.PhysicalDamageForm.Bludgeoning))));
                lastHitDamage = rule.Damage;
                row["ruleDamage"] = rule.Damage;
                yield return Seconds(2f);
                int[] after = (int[])product.Optional("WingHitCounts") ?? new int[4];
                row["checks"] = after[0] - before[0];
                row["failures"] = after[1] - before[1];
                row["drops"] = after[2] - before[2];
                row["touchdowns"] = after[3] - before[3];
                row["incomingRules"] = watch.Seen.Count(e => (string)e["from"] == b.UniqueId);
                row["rulesToFlyer"] = watch.Seen.Count;
            }
            finally
            {
                Kingmaker.PubSubSystem.EventBus.Unsubscribe(watch);
                ForcedDice.Only = null;
            }
        }

        private IEnumerator ObserveTakeoff(UnitEntityData a, float height, JObject row)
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
            row["heightBefore"] = product.OwnedAltitude(a);
            row["elevationBefore"] = Elevation(a);
            row["carrierBefore"] = a.FlyHeight;
        }

        // The first new observation row for this unit since `before`, split into fields; the hit points' change.
        private void ObservedRow(UnitEntityData a, int before, JObject row, int hpBefore)
        {
            var rows = Rows();
            string mine = rows.Skip(Math.Min(before, rows.Length)).FirstOrDefault(r => r.Split('|').Length > 2 && r.Split('|')[1] == a.UniqueId);
            row["observed"] = mine;
            row["hpChange"] = a.Descriptor.HPLeft - hpBefore;
            if (mine == null) return;
            string[] f = mine.Split('|');
            row["kind"] = f[3];
            row["detail"] = f[4];
            string rowAfter = f.FirstOrDefault(x => x.StartsWith("after=", StringComparison.Ordinal));
            string rowBefore = f.FirstOrDefault(x => x.StartsWith("before=", StringComparison.Ordinal));
            if (rowBefore != null && float.TryParse(rowBefore.Substring(7), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float rb)) row["rowBefore"] = rb;
            if (rowAfter != null && float.TryParse(rowAfter.Substring(6), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ra)) row["rowAfter"] = ra;
            row["category"] = f[f.Length - 1];
            string dmg = f.FirstOrDefault(x => x.StartsWith("damage=", StringComparison.Ordinal)) ?? "damage=";
            var events = dmg.Substring(7).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            row["damageEvents"] = events.Length;
            row["hitDamage"] = events.Select(e => int.TryParse(e.Split(' ').SkipWhile(w => !w.EndsWith("ago", StringComparison.Ordinal)).Skip(1).FirstOrDefault(), out int d) ? d : 0).Sum();
        }

        // The row's most recent damage entry ("X.Ys ago D from Name"): its age, damage and whether it is from the ally.
        private static void CurrentEntry(JObject row, UnitEntityData ally)
        {
            string mine = (string)row["observed"];
            string dmg = mine?.Split('|').FirstOrDefault(x => x.StartsWith("damage=", StringComparison.Ordinal));
            var entries = (dmg ?? "damage=").Substring(7).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Split(' ')).Where(w => w.Length >= 4 && w[0].EndsWith("s", StringComparison.Ordinal) && w[1] == "ago")
                .Select(w => new { Ago = double.TryParse(w[0].TrimEnd('s'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double t) ? t : double.NaN,
                    Damage = int.TryParse(w[2], out int d) ? d : -1, From = string.Join(" ", w.Skip(4).ToArray()) })
                .Where(e => !double.IsNaN(e.Ago)).OrderBy(e => e.Ago).ToList();
            row["damageEntries"] = entries.Count;
            if (entries.Count == 0) return;
            row["currentAgo"] = entries[0].Ago;
            row["currentDamage"] = entries[0].Damage;
            row["currentFromAlly"] = entries[0].From == ally.CharacterName;
        }

        private static bool Row(JObject row, string reason, string category) =>
            row["observed"]?.Type == JTokenType.String && (string)row["category"] == category && (reason == null || ((string)row["detail"] ?? "").StartsWith(reason, StringComparison.Ordinal));
    }
}
