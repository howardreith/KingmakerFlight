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
    /// Sprint 16 A2 (owner item 8), `s16-winghit-open`: hits to a flyer held up by physical wings, the pilot on, damage dealt by
    /// the game's own damage rule (test-issued, from the ally, outside any turn). A failed DC 10 check at 5 m drops it to
    /// 1.952 m; at 0.5 m it touches down safely; a success, a zero-damage rule, one rule with two damage components and two
    /// separate rules each roll as they should; with the pilot off nothing is rolled.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PlaytestWingHits(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's RuleDealDamage from the ally, out of combat" };
            stages.Add(new JObject { ["label"] = "winghit", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("winghit", () =>
            {
                LandIfHeld(a, b);
                product.SetPilot(false);
                a.Descriptor.Damage = 0;
            }));
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            Unarmour(a, record);
            RaiseHitPoints(a);
            record["diceInstalled"] = ForcedDice.Install(harmony);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
            record["pilotSwitch"] = product.SetPilot(true);
            Select(a);
            Focus(a);
            yield return Seconds(.5f);
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);

            var high = new JObject { ["case"] = "high, failed" };
            record["high"] = high;
            yield return PlaytestHit(a, b, 5f, 1, 1, high);
            Check("winghit high: a failed DC 10 check at 5 m drops the flyer 10 ft to 1.952 m, one roll, no movement spent",
                (int)high["checks"] == 1 && (int)high["drops"] == 1 && Math.Abs(((float?)high["after"] ?? -1f) - 1.952f) < .02f
                && ((string)high["log"] ?? "").Contains("Drops 10 ft"), high);

            var success = new JObject { ["case"] = "success" };
            record["success"] = success;
            yield return PlaytestHit(a, b, 3f, 20, 1, success);
            Check("winghit success: a successful check keeps the height", (int)success["checks"] == 1 && (int)success["drops"] == 0
                && Math.Abs(((float?)success["after"] ?? -1f) - 3f) < .02f, success);

            var zero = new JObject { ["case"] = "zero damage" };
            record["zero"] = zero;
            yield return PlaytestHit(a, b, 3f, 1, 0, zero);
            Check("winghit zero: a rule that deals no damage rolls nothing", (int)zero["checks"] == 0 && Math.Abs(((float?)zero["after"] ?? -1f) - 3f) < .02f, zero);

            var two = new JObject { ["case"] = "two components" };
            record["two"] = two;
            yield return PlaytestHit(a, b, 6f, 20, 2, two);
            var twice = new JObject { ["case"] = "two hits" };
            record["twice"] = twice;
            yield return PlaytestHit(a, b, 6f, 20, -2, twice);
            Check("winghit dedupe: one rule with two damage components rolls once; two separate rules roll twice",
                (int)two["checks"] == 1 && (int)twice["checks"] == 2, new JArray(two, twice));

            var low = new JObject { ["case"] = "low, failed" };
            record["low"] = low;
            yield return PlaytestHit(a, b, .5f, 1, 1, low);
            Check("winghit low: a failed check at 0.5 m touches down safely", (int)low["checks"] == 1 && (int)low["touchdowns"] == 1 && LandedState(a), low);

            // R41 (6c9fa6d: no wing-hit roll while paused): a hit dealt on the frame the game pauses rolls nothing and drops
            // nothing while paused, then exactly once after the game resumes.
            var pause = new JObject { ["case"] = "hit, then paused the same frame" };
            record["pause"] = pause;
            if (!product.OwnedAltitude(a).HasValue)
            {
                Outcome(a, "ascend");
                yield return Seconds(1.5f);
            }
            // At 5 m a failed roll drops 10 ft (from 3 m it reaches the ground: a touchdown, not a drop; s17-k 20261224T172332Z).
            if (product.OwnedAltitude(a).HasValue && Math.Abs((product.OwnedAltitude(a) ?? 0f) - 5f) > .01f)
            {
                product.TrySetAltitude(a, 5f);
                yield return Seconds(5f);
            }
            ForcedDice.Always = 1;
            int[] pauseBefore = (int[])product.Optional("WingHitCounts") ?? new int[4];
            pause["before"] = product.OwnedAltitude(a);
            Rulebook.Trigger(new RuleDealDamage(b, a, new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D4), PhysicalDamageForm.Bludgeoning))));
            Game.Instance.IsPaused = true;
            yield return SecondsRealtime(3f);
            int[] whilePaused = (int[])product.Optional("WingHitCounts") ?? new int[4];
            pause["checksWhilePaused"] = whilePaused[0] - pauseBefore[0];
            pause["dropsWhilePaused"] = whilePaused[2] - pauseBefore[2];
            pause["heightWhilePaused"] = product.OwnedAltitude(a);
            Game.Instance.IsPaused = false;
            yield return Seconds(2f);
            int[] resumed = (int[])product.Optional("WingHitCounts") ?? new int[4];
            pause["checksAfter"] = resumed[0] - pauseBefore[0];
            pause["dropsAfter"] = resumed[2] - pauseBefore[2];
            pause["after"] = product.OwnedAltitude(a);
            bool pausedAloft = Math.Abs(((float?)pause["before"] ?? -1f) - 5f) < .02f;
            CheckWhen(pausedAloft, "the flyer hovering at 5 m with the pilot on", "winghit pause: a hit dealt as the game pauses rolls and drops nothing while paused, then exactly once after it resumes",
                () => (int)pause["checksWhilePaused"] == 0 && (int)pause["dropsWhilePaused"] == 0 && Math.Abs(((float?)pause["heightWhilePaused"] ?? -1f) - 5f) < .02f
                    && (int)pause["checksAfter"] == 1 && (int)pause["dropsAfter"] == 1, pause);

            var off = new JObject { ["case"] = "pilot off" };
            record["off"] = off;
            // The pilot changes only with everyone on the ground (its own rule).
            LandIfHeld(a, b);
            yield return Seconds(2f);
            off["pilotOff"] = product.SetPilot(false);
            off["pilotNow"] = product.PilotEnabled;
            yield return PlaytestHit(a, b, 2f, 1, 1, off);
            Check("winghit off: with the pilot off a hit rolls nothing", (int)off["checks"] == 0 && Math.Abs(((float?)off["after"] ?? -1f) - 2f) < .02f, off);
            evidence.WriteJson("winghit", record);
        }

        // Brings the flyer to `height`, fixes the die, deals `components` damage components in one rule (0: a zero-damage
        // rule; a negative count: that many separate one-component rules), then reads the counters.
        private IEnumerator PlaytestHit(UnitEntityData a, UnitEntityData b, float height, int die, int components, JObject row)
        {
            if (!product.OwnedAltitude(a).HasValue)
            {
                Outcome(a, "ascend");
                yield return Seconds(1.5f);
            }
            if (product.OwnedAltitude(a).HasValue && Math.Abs((product.OwnedAltitude(a) ?? 0f) - height) > .01f)
            {
                row["setup"] = product.TrySetAltitude(a, height);
                yield return Seconds(Math.Abs((product.OwnedAltitude(a) ?? height) - height) + 2f);
            }
            ForcedDice.Always = die;
            int[] before = (int[])product.Optional("WingHitCounts") ?? new int[4];
            int logged = (int?)product.Optional("CombatLogWritten") ?? 0;
            row["before"] = product.OwnedAltitude(a);
            int rules = components < 0 ? -components : 1;
            for (int r = 0; r < rules; r++)
            {
                // A rule with no damage at all for the zero case (the game deals at least 1 for any physical die).
                var damages = new List<BaseDamage>();
                int count = components < 0 ? 1 : components;
                for (int c = 0; c < count; c++)
                    damages.Add(new PhysicalDamage(new DiceFormula(1, DiceType.D4), PhysicalDamageForm.Bludgeoning));
                Rulebook.Trigger(new RuleDealDamage(b, a, new DamageBundle(damages.ToArray())));
                yield return Frames(2);
            }
            yield return Seconds(1.5f);
            int[] after = (int[])product.Optional("WingHitCounts") ?? new int[4];
            row["checks"] = after[0] - before[0];
            row["failures"] = after[1] - before[1];
            row["drops"] = after[2] - before[2];
            row["touchdowns"] = after[3] - before[3];
            row["after"] = product.OwnedAltitude(a);
            string[] recent = (string[])product.Optional("CombatLogRecent") ?? new string[0];
            int written = ((int?)product.Optional("CombatLogWritten") ?? 0) - logged;
            row["log"] = written > 0 && recent.Length > 0 ? recent[recent.Length - 1] : null;
            row["logged"] = written;
        }
    }
}
