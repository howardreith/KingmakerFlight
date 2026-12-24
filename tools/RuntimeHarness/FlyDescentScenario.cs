using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.Controllers.Rest;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json.Linq;
using Kingmaker.Utility;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage C, the Fly spell's end in flight, outdoors.
    /// "s13-fly-descent-open", out of combat:
    /// <list type="number">
    /// <item>Natural expiry from the highest legal height: the effect's remaining time is shortened to a second (test setup;
    /// the game's own expiry then ends it). Sampled every frame from before the removal through the release: frame, the
    /// game's delta time and clock, horizontal position, carrier height, height above the support, ownership and the descent
    /// state. Duration, rate and drift are derived from those samples and compared with height / 3.048 and the product's own
    /// report. Mid-descent the game is paused for a second (test setup): nothing moves while paused. The player's orders
    /// are refused meanwhile.</item>
    /// <item>The same from 0.5 m (the effect's end at the lowest flight height).</item>
    /// <item>Dispel Magic (the Wizard's own cast, with the game's rule observed before it is dispatched and after it resolves;
    /// test setup: forced dice, 1 then 20): the failed rule on the bound effect leaves the flight as it was; the successful
    /// one is classified Dispelled for that exact effect and descends.</item>
    /// <item>A recast while airborne, and a second caster's Fly, replace the effect (the game's own stacking): the flight on
    /// the old effect takes the existing free release at once, with no descent and no transfer; the new effect takes off
    /// again by its own command, bound to its caster.</item>
    /// <item>With Red Wings on as well, the Fly flight's expiry still descends on the spell and is never moved onto the Wings;
    /// the Wings stay on and take off afterwards.</item>
    /// </list>
    /// "s13-fly-descent-turn-open", native turn-based combat: a dispel ends a paid aimed order on the flyer's turn (its one
    /// settlement, the turn's movement and actions read before, at the settlement and after the landing), then the effect's
    /// expiry between turns; both descents sampled every frame as above.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private static Buff FlyBuffOn(UnitEntityData unit) => unit.Descriptor.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint.AssetGuid == FlightFlyBuffGuid || b.Blueprint.AssetGuid == CotwFlyBuffGuid || b.Blueprint.AssetGuid == OwnMassBuff);

        /// <summary>
        /// An effect instance's identity: blueprint name and instance hash, the form of the product's effect lines (their
        /// last field) and of its order terms. (The product's flight tokens are its own counters: recorded beside it.)
        /// </summary>
        private static string TokenOf(Buff buff)
        {
            if (buff == null) return null;
            string token = buff.Blueprint.name + "#" + RuntimeHelpers.GetHashCode(buff);
            NoteEffect(buff, token);
            return token;
        }

        // Effect serials (Codex review, stage C round 10): an instance hash can be reused by a later buff object once an earlier
        // one is gone, so each distinct buff object observed in the run gets a serial (1, 2, ...) the first time any cell sees
        // it, from a registry keyed by object identity (never reused). Each cell's record maps the tokens it observed to their
        // serials ('effectSerials'), beside the unchanged hash fields.
        private static readonly ConditionalWeakTable<Buff, object> effectSerialOf = new ConditionalWeakTable<Buff, object>();
        private static long lastEffectSerial;
        private static JObject effectCell;

        /// <summary>The record that the effects observed from now on belong to (a descent cell, or the scenario's own record).</summary>
        private static void EffectCell(JObject cell) => effectCell = cell;

        private static void NoteEffect(Buff buff, string token)
        {
            if (buff == null || token == null) return;
            long serial = (long)effectSerialOf.GetValue(buff, _ => (object)(++lastEffectSerial));
            if (effectCell == null) return;
            if (!(effectCell["effectSerials"] is JObject map)) effectCell["effectSerials"] = map = new JObject();
            map[token] = serial;
        }

        /// <summary>The product's effect lines for the unit, each one's buff object noted in the current cell (by its instance).</summary>
        private string[] ObservedFlyEffects(UnitEntityData unit)
        {
            string[] lines = product.FlyEffects(unit) ?? new string[0];
            foreach (string line in lines)
            {
                string[] f = (line ?? "").Split('|');
                if (f.Length < 10) continue;
                Buff match = unit?.Descriptor?.Buffs?.Enumerable?.FirstOrDefault(x => x.Blueprint.name == f[1] && RuntimeHelpers.GetHashCode(x).ToString(System.Globalization.CultureInfo.InvariantCulture) == f[9]);
                if (match != null) NoteEffect(match, f[1] + "#" + f[9]);
            }

            return lines;
        }

        /// <summary>Test setup: the effect's remaining time set to <paramref name="seconds"/> of game time; the game's own tick ends it.</summary>
        private static bool ShortenEffect(Buff buff, float seconds)
        {
            FieldInfo end = typeof(Buff).GetField("m_EndTime", BindingFlags.Instance | BindingFlags.NonPublic);
            if (buff == null || end == null) return false;
            TimeSpan now = CombatController.IsInTurnBasedCombat() ? Game.Instance.TurnBasedCombatController.TurnStartTime : Game.Instance.TimeController.GameTime;
            end.SetValue(buff, (TimeSpan?)(now + TimeSpan.FromSeconds(seconds)));
            return true;
        }

        /// <summary>
        /// Samples one character every frame (LateUpdate) while running: [frame, game delta time, game clock, x, z, carrier
        /// height, owned altitude (-1: none), height above the support below (-9: none found), flight serial, descending,
        /// paused]. Started before the spell's end, stopped after the release.
        /// </summary>
        private sealed class DescentSampler : MonoBehaviour
        {
            public UnitEntityData Unit;
            public Func<UnitEntityData, float?> Owned;
            public Func<UnitEntityData, long> Serial;
            public Func<UnitEntityData, bool> Descending;
            public bool Running;
            public readonly List<JArray> Rows = new List<JArray>();

            private void LateUpdate()
            {
                if (!Running || Unit == null || Rows.Count >= 1500) return;
                try
                {
                    Vector3 p = Unit.Position;
                    float? floor = NativeProbe.GroundBelow(p);
                    float? owned = Owned(Unit);
                    Rows.Add(new JArray(Time.frameCount, Math.Round(Game.Instance.TimeController.GameDeltaTime, 5), Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 4),
                        Math.Round(p.x, 4), Math.Round(p.z, 4), Math.Round(Unit.FlyHeight, 4), owned.HasValue ? Math.Round(owned.Value, 4) : -1.0,
                        floor.HasValue ? Math.Round(p.y - floor.Value, 4) : -9.0, Serial(Unit), Descending(Unit), Game.Instance.IsPaused));
                }
                catch (Exception)
                {
                }
            }
        }

        private DescentSampler StartTrace(UnitEntityData a)
        {
            var host = UnityEngine.Object.FindObjectOfType<HarnessHost>();
            if (host == null) return null;
            DescentSampler sampler = host.gameObject.AddComponent<DescentSampler>();
            sampler.Unit = a;
            sampler.Owned = u => product.OwnedAltitude(u);
            sampler.Serial = u => product.FlightSerialOf(u);
            sampler.Descending = u => product.FlyDescending(u);
            sampler.Running = true;
            return sampler;
        }

        /// <summary>
        /// Stops the sampler and derives from its rows: the removal frame (the first descending sample), the release frame
        /// (the first later sample with no owned altitude), the game time the frames between them applied (their delta
        /// times), the rate, the largest horizontal distance from the removal position, the descending heights' order, the
        /// last owned height before the release (a continuous descent ends close to the support), the paused frames' change,
        /// and the frame quantum. The product's own report is kept beside them.
        /// </summary>
        private void StopTrace(DescentSampler sampler, JObject into)
        {
            var rows = sampler?.Rows ?? new List<JArray>();
            if (sampler != null)
            {
                sampler.Running = false;
                UnityEngine.Object.Destroy(sampler);
            }

            into["samples"] = new JArray(rows);
            var derived = new JObject { ["samples"] = rows.Count };
            into["derived"] = derived;
            int removal = rows.FindIndex(r => (bool)r[9]);
            derived["samplesBeforeRemoval"] = removal < 0 ? 0 : removal;
            if (removal < 0) return;
            int release = -1;
            for (int i = removal + 1; i < rows.Count; i++)
                if ((double)rows[i][6] < 0) { release = i; break; }
            derived["removalFrame"] = (int)rows[removal][0];
            derived["releaseFrame"] = release < 0 ? JValue.CreateNull() : new JValue((int)rows[release][0]);
            if (release < 0) return;
            // The product writes the descent's height in its frame tick, which runs after the sampler's LateUpdate of the
            // frame before: sample i's game delta and pause state are the ones that drove the drop from sample i to sample
            // i + 1 (a paused frame applies none). This is the rule the samples themselves show (Codex R1-F9 of stage C: each
            // successive drop is 3.048 m/s times the preceding sample's delta). The removal observation (the first sample with
            // the descending flag) is the start; the last owned sample is the last height written; its own delta drove the
            // final, partial step to contact (at most one frame's drop); the release sample's delta is not the descent's.
            double applied = 0, toContact = 0, quantum = 0, maxDrift = 0, maxStep = 0, pausedMove = 0, maxStepError = 0;
            int pausedFrames = 0, gaps = 0;
            bool monotonic = true;
            double x0 = (double)rows[removal][3], z0 = (double)rows[removal][4];
            double removalHeight = (double)rows[removal][6];
            int lastOwned = release - 1;
            for (int i = removal; i < release; i++)
            {
                double dt = (double)rows[i][1];
                bool paused = (bool)rows[i][10];
                if (!paused)
                {
                    toContact += dt;
                    if (i < lastOwned) applied += dt;
                    quantum = Math.Max(quantum, dt);
                }

                if (i < lastOwned)
                {
                    double before = (double)rows[i][6], now = (double)rows[i + 1][6];
                    if (now > before + 0.001) monotonic = false;
                    maxStep = Math.Max(maxStep, before - now);
                    maxStepError = Math.Max(maxStepError, Math.Abs((before - now) - (paused ? 0 : 3.048 * dt)));
                }
            }

            for (int i = removal + 1; i <= release; i++)
            {
                if ((int)rows[i][0] != (int)rows[i - 1][0] + 1) gaps++;
                double dx = (double)rows[i][3] - x0, dz = (double)rows[i][4] - z0;
                maxDrift = Math.Max(maxDrift, Math.Sqrt(dx * dx + dz * dz));
                if ((bool)rows[i][10] && (bool)rows[i - 1][10])
                {
                    pausedFrames++;
                    double mx = (double)rows[i][3] - (double)rows[i - 1][3], mz = (double)rows[i][4] - (double)rows[i - 1][4];
                    pausedMove = Math.Max(pausedMove, Math.Max(Math.Sqrt(mx * mx + mz * mz), Math.Abs((double)rows[i][6] - (double)rows[i - 1][6])));
                }
            }

            double lastOwnedHeight = (double)rows[lastOwned][6];
            double drop = removalHeight - lastOwnedHeight;
            derived["intervalRule"] = "preceding";
            derived["maxStepError"] = Math.Round(maxStepError, 5);
            derived["finalStepDelta"] = (bool)rows[lastOwned][10] ? 0.0 : (double)rows[lastOwned][1];
            derived["from"] = removalHeight;
            derived["removalHeight"] = removalHeight;
            derived["lastOwnedHeight"] = lastOwnedHeight;
            derived["lastHeightBeforeRelease"] = lastOwnedHeight;
            derived["dropMetres"] = Math.Round(drop, 4);
            derived["appliedSeconds"] = Math.Round(applied, 4);
            derived["rate"] = applied > 0 ? Math.Round(drop / applied, 4) : -1;
            derived["supportAtRelease"] = (double)rows[release][7];
            derived["carrierAtRelease"] = (double)rows[release][5];
            derived["durationGameSeconds"] = Math.Round(toContact, 4);
            derived["expectedGameSeconds"] = Math.Round(removalHeight / 3.048, 4);
            derived["metresPerSecond"] = toContact > 0 ? Math.Round(removalHeight / toContact, 4) : -1;
            derived["frameQuantum"] = Math.Round(quantum, 4);
            derived["frames"] = release - removal;
            derived["frameGaps"] = gaps;
            derived["maxStep"] = Math.Round(maxStep, 4);
            derived["maxDrift"] = Math.Round(maxDrift, 4);
            derived["monotonic"] = monotonic;
            derived["pausedFrames"] = pausedFrames;
            derived["pausedChange"] = Math.Round(pausedMove, 5);
            derived["serialKept"] = rows.Skip(removal).Take(release - removal).All(r => (long)r[8] == (long)rows[removal][8]);
        }

        /// <summary>The product's own descent report's game seconds ("game seconds N"), or -1.</summary>
        private double ReportedSeconds()
        {
            string report = product.FlyDescentLast ?? "";
            int at = report.IndexOf("|game seconds ", StringComparison.Ordinal);
            return at < 0 ? -1 : double.Parse(report.Substring(at + 14).Split('|')[0], System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Watches a descent out of combat: the sampler starts, a few frames pass (samples before the removal), the
        /// <paramref name="trigger"/> ends the spell, then every frame until the release (or 20 s of real time); optionally the
        /// player's order is probed once below the top and the game paused for a second further down.
        /// </summary>
        private IEnumerator WatchDescent(UnitEntityData a, JObject into, bool probeOrder, IEnumerator trigger, bool pauseMidway = false)
        {
            into["bound"] = product.SourcedFlightOf(a);
            into["boundEffect"] = TokenOf(FlyBuffOn(a));
            // The traced flight's own serial (Codex R1-F11 of stage C, round 5): every owned sample must carry it.
            into["serialAtStart"] = product.FlightSerialOf(a);
            int eventsBefore = product.RecentEvents().Length;
            DescentSampler sampler = StartTrace(a);
            yield return Frames(5);
            float top = product.OwnedAltitude(a) ?? 0f;
            into["heightBefore"] = top;
            if (trigger != null) yield return trigger;
            bool probed = false, paused = false;
            float? lossHeight = null;
            for (float w = 0f; w < 20f; w += Time.unscaledDeltaTime)
            {
                yield return null;
                float? h = product.OwnedAltitude(a);
                bool descending = product.FlyDescending(a);
                if (descending && !lossHeight.HasValue) lossHeight = h;
                if (descending && probeOrder && !probed && h.HasValue && h.Value < top - 1f)
                {
                    probed = true;
                    CommandOutcome refused = Outcome(a, "ascend", into, "orderDuringDescent");
                    into["commandDuringDescent"] = product.FlyCommandShown(a);
                    into["renderedCommand"] = FlyUiState(FlyUiSlot(a));
                    string click = product.ClickFlyCommand(a);
                    into["descentClick"] = click;
                    into["orderRefused"] = refused != null && !refused.Accepted && (refused.Refusal ?? "").Contains("drifting down")
                        && (click ?? "").Contains("|Busy|") && click.Contains("drifting down") && product.FlyDescending(a);
                }

                if (descending && pauseMidway && !paused && h.HasValue && h.Value < top - 2.5f)
                {
                    paused = true;
                    if (ClaimPause("descentPause", into))
                    {
                        into["pause"] = "test setup: the game paused for 1 s of real time mid-descent";
                        yield return Seconds(1f);
                        yield return ReleasePause("descentPause", into);
                    }
                }

                if (lossHeight.HasValue && !h.HasValue) break;
            }

            yield return Frames(5);
            StopTrace(sampler, into);
            into["polledLossHeight"] = lossHeight;
            into["from"] = into["derived"]?["removalHeight"];
            into["reportedGameSeconds"] = ReportedSeconds();
            into["measuredGameSeconds"] = into["derived"]?["durationGameSeconds"];
            into["expectedGameSeconds"] = into["derived"]?["expectedGameSeconds"];
            into["monotonic"] = into["derived"]?["monotonic"];
            into["drift"] = into["derived"]?["maxDrift"];
            into["grounded"] = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            into["last"] = product.FlyDescentLast;
            RecordRelease(a, into, eventsBefore);
        }

        /// <summary>
        /// The controller's own outcome of the descent's end: its events since the watch began (the release and its reason),
        /// the releases still pending, the carrier and ownership; a landing is confirmed only with none pending, carrier 0
        /// and the character unowned.
        /// </summary>
        private void RecordRelease(UnitEntityData a, JObject into, int eventsBefore)
        {
            string[] events = product.RecentEvents();
            into["releaseEvents"] = new JArray(events.Skip(Math.Min(eventsBefore, events.Length)).Where(e => e.Contains(a.UniqueId) || e.Contains(a.CharacterName)).Take(12));
            into["pendingReleases"] = product.PendingReleaseCount;
            into["carrierAtEnd"] = a.FlyHeight;
            into["ownedAtEnd"] = product.OwnedAltitude(a);
            into["landingConfirmed"] = product.PendingReleaseCount == 0 && a.FlyHeight == 0f && product.OwnedAltitude(a) == null;
        }

        /// <summary>
        /// Turn-based combat: watches a descent as turns pass (ending every turn but the flyer's own descending one), with
        /// the sampler already running (started before the spell's end), until it lands or 90 s pass.
        /// </summary>
        private IEnumerator DescentAcrossTurns(UnitEntityData a, JObject into, float from, DescentSampler sampler)
        {
            int eventsBefore = Math.Max(0, product.RecentEvents().Length - 4);
            int ended = 0;
            bool started = false;
            for (float w = 0f; w < 90f; w += Time.unscaledDeltaTime)
            {
                yield return null;
                float? h = product.OwnedAltitude(a);
                bool descending = product.FlyDescending(a);
                started |= descending;
                if (started && !h.HasValue) break;
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                TurnController live = CurrentTurn;
                if (live != null && TurnBasedReady() && (live.Status == TurnController.TurnStatus.Preparing || live.Status == TurnController.TurnStatus.Acting)
                    && !(live.Unit == a && descending))
                {
                    ended++;
                    yield return EndTurn(live);
                }
            }

            into["turnsEnded"] = ended;
            yield return Frames(5);
            StopTrace(sampler, into);
            into["lossHeightAtRemoval"] = from;
            into["from"] = into["derived"]?["removalHeight"];
            into["reportedGameSeconds"] = ReportedSeconds();
            into["measuredGameSeconds"] = into["derived"]?["durationGameSeconds"];
            into["expectedGameSeconds"] = into["derived"]?["expectedGameSeconds"];
            into["monotonic"] = into["derived"]?["monotonic"];
            into["drift"] = into["derived"]?["maxDrift"];
            into["grounded"] = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            into["last"] = product.FlyDescentLast;
            RecordRelease(a, into, eventsBefore);
        }

        /// <summary>
        /// The ground-contact tolerance at the release: the release places the character on the support the sampler's probe
        /// finds (0.0 m in every observed release), so the height above it is within 5 cm (and not below it by more than 1 cm).
        /// </summary>
        private const double ReleaseSupportTolerance = 0.05;

        /// <summary>
        /// The tolerance for one sample-to-sample drop against 3.048 m/s times the preceding sample's delta: heights are
        /// recorded to 0.1 mm and deltas to 10 µs, and a frame's drop is a few centimetres.
        /// </summary>
        private const double StepTolerance = 0.002;

        /// <summary>
        /// A descent as the samples show it: observed before the removal, released, every drop from the removal observation
        /// to the last owned height 3.048 m/s times the preceding sample's delta (none while paused), the final partial step
        /// within that sample's own drop, the game time to contact within two frames (and 20 ms) of height / 3.048, matching
        /// the product's own report within the same, heights never rising, continuous to the support (the last owned height
        /// within one frame's step and 5 cm of it), straight down (5 cm), one flight throughout, the carrier 0 and the support
        /// within the ground-contact tolerance at the release, and the report naming the cause and the landing.
        /// </summary>
        private static bool TraceHeld(JObject d, string cause)
        {
            JObject t = d["derived"] as JObject;
            if (t == null || (int?)t["samplesBeforeRemoval"] < 1 || t["releaseFrame"] == null || t["releaseFrame"].Type == JTokenType.Null || t["appliedSeconds"] == null) return false;
            double duration = (double)t["durationGameSeconds"], expected = (double)t["expectedGameSeconds"], quantum = (double)t["frameQuantum"];
            double applied = (double)t["appliedSeconds"], drop = (double)t["dropMetres"];
            double tolerance = 2 * quantum + 0.02;
            double reported = (double?)d["reportedGameSeconds"] ?? -1;
            double support = (double)t["supportAtRelease"];
            return (bool?)d["grounded"] == true && (bool)t["monotonic"] && (double)t["maxDrift"] <= 0.05 && (bool)t["serialKept"] && (int)t["frameGaps"] == 0
                && applied > 0 && Math.Abs(drop - 3.048 * applied) <= 3.048 * quantum + 0.001 && (double)t["maxStepError"] <= StepTolerance
                && (double)t["lastOwnedHeight"] <= 3.048 * (double)t["finalStepDelta"] + StepTolerance
                && Math.Abs(duration - expected) <= tolerance && reported >= 0 && Math.Abs(reported - duration) <= tolerance
                && (double)t["lastOwnedHeight"] <= Math.Max(0.05, (double)t["maxStep"] + 0.01) && (int)t["frames"] >= 2
                && Math.Abs((double)t["carrierAtRelease"]) < 0.001 && support >= -0.01 && support <= ReleaseSupportTolerance
                && ((string)d["last"] ?? "").Contains("|" + cause + "|") && ((string)d["last"] ?? "").Contains("|landed|") && (bool?)d["landingConfirmed"] == true;
        }

        private static JObject CombatState(UnitEntityData a, UnitEntityData wizard) => new JObject
        {
            ["turnBased"] = TurnBasedReady(), ["inCombat"] = Game.Instance.Player.IsInCombat, ["turn"] = CurrentTurn?.Unit?.CharacterName,
            ["flyerInCombat"] = a.CombatState.IsInCombat, ["wizardInCombat"] = wizard?.CombatState.IsInCombat, ["clock"] = Game.Instance.TimeController.GameTime.TotalSeconds,
        };

        /// <summary>The Wizard's prepared Fly cast on the target through the game's cast rule (no command); the rule's result.</summary>
        private string RecastByRule(UnitEntityData wizard, UnitEntityData target, JObject into)
        {
            string flyGuid = product.FlySpellAbilityGuid;
            Spellbook book = wizard?.Descriptor.Spellbooks.FirstOrDefault(b => b.Blueprint.CharacterClass?.name == "WizardClass");
            SpellSlot slot = book?.GetMemorizedSpells(3).FirstOrDefault(x => x.Spell?.Blueprint?.AssetGuid == flyGuid && x.Available);
            if (slot == null && book != null)
            {
                AbilityData known = book.GetKnownSpells(3).FirstOrDefault(k => k.Blueprint?.AssetGuid == flyGuid);
                if (known != null) { book.Memorize(known); RestController.ApplyRest(wizard.Descriptor); into["rested"] = "test setup: prepared again and rested"; }
                slot = book.GetMemorizedSpells(3).FirstOrDefault(x => x.Spell?.Blueprint?.AssetGuid == flyGuid && x.Available);
            }

            if (slot == null) return "no prepared Fly";
            var rule = Rulebook.Trigger(new RuleCastSpell(slot.Spell, new TargetWrapper(target)));
            slot.Spell.Spend();
            return rule.Success ? "cast by rule" : "the rule failed";
        }

        /// <summary>
        /// Every Dispel Magic rule, recorded when it is about to be dispatched (initiator, target, the targeted effect's
        /// token) and when it has resolved (its roll, DC, caster level and result). A rule that never resolves stays
        /// unresolved.
        /// </summary>
        private sealed class DescentDispelLog : IGlobalRulebookHandler<RuleDispelMagic>
        {
            public readonly List<KeyValuePair<RuleDispelMagic, JObject>> Rules = new List<KeyValuePair<RuleDispelMagic, JObject>>();

            public void OnEventAboutToTrigger(RuleDispelMagic evt)
            {
                try
                {
                    Rules.Add(new KeyValuePair<RuleDispelMagic, JObject>(evt, new JObject
                    {
                        ["frame"] = Time.frameCount, ["initiator"] = evt.Initiator?.UniqueId, ["target"] = evt.Target?.UniqueId,
                        ["instance"] = InstanceOfEffect(evt.Buff),
                        ["buff"] = TokenOf(evt.Buff), ["check"] = evt.Check.ToString(), ["resolved"] = false,
                    }));
                }
                catch (Exception)
                {
                }
            }

            public void OnEventDidTrigger(RuleDispelMagic evt)
            {
                try
                {
                    JObject row = Rules.LastOrDefault(r => ReferenceEquals(r.Key, evt)).Value;
                    if (row == null) return;
                    row["resolved"] = true;
                    row["resolvedFrame"] = Time.frameCount;
                    row["success"] = evt.Success;
                    row["roll"] = evt.CheckRoll;
                    row["dc"] = evt.DC;
                    row["casterLevel"] = evt.CasterLevel;
                }
                catch (Exception)
                {
                }
            }
        }

        /// <summary>
        /// A second Wizard recruit (another body of the sorcerer pregen, base Intelligence 16 as test setup) that learns
        /// Fly at Wizard 5 through the level-up's own offer and prepares it: <paramref name="done"/> receives it.
        /// </summary>
        private IEnumerator RecruitSecondWizard(UnitEntityData target, JObject record, Action<UnitEntityData> done)
        {
            string flyGuid = product.FlySpellAbilityGuid;
            var fly = flyGuid == null ? null : ResourcesLibrary.TryGetBlueprint(flyGuid) as BlueprintAbility;
            BlueprintCharacterClass wizardClass = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>().FirstOrDefault(c => c.name == "WizardClass");
            BlueprintUnit pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).FirstOrDefault(p => p.name.IndexOf("Sorcerer", StringComparison.Ordinal) >= 0);
            if (fly == null || wizardClass == null || pregen == null) yield break;
            UnitEntityData wizard = null;
            yield return RecruitBody(pregen, target, target.Position - target.View.transform.right * 4f, u => wizard = u, record, "wizard2");
            if (wizard == null) yield break;
            wizard.Stats.Intelligence.BaseValue = 16;
            for (int level = 1; level <= 5; level++) LevelUp(wizard, wizardClass, level == 5 ? fly : null);
            Spellbook book = wizard.Descriptor.Spellbooks.FirstOrDefault(b => b.Blueprint.CharacterClass == wizardClass);
            AbilityData known = book?.GetKnownSpells(3).FirstOrDefault(k => k.Blueprint == fly);
            if (known == null) yield break;
            book.UpdateAllSlotsSize();
            book.Memorize(known);
            RestController.ApplyRest(wizard.Descriptor);
            done(wizard);
        }

        private static string CasterOfEffect(string effect) => effect == null ? null : effect.Split('|').Length > 2 ? effect.Split('|')[2] : null;

        private IEnumerator FlyDescentPlay(UnitEntityData a)
        {
            var record = new JObject { ["descentRound"] = 10 };
            EffectCell(record);
            stages.Add(new JObject { ["label"] = "fly-descent", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landFlyDescent", () => LandIfHeld(a)));
            record["diceInstalled"] = ForcedDice.Install(harmony);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            Unarmour(a, record);
            record["flyerId"] = a.UniqueId;
            record["flyerName"] = a.CharacterName;
            // The record's round (stage C round 6): the traces carry their flight's serial, the Wings-on aim cell its Wings
            // action and the toolbar press cell its unpaused presses; the verdict requires them unconditionally.
            record["descentRound"] = 10;
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w, 4);
            record["wizardId"] = wizard?.UniqueId;
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            record["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            string top = product.TrySetAltitude(a, 9f);
            float height = 9f;
            if (top != null) { height = 6f; record["nineRefused"] = top; product.TrySetAltitude(a, height); }
            yield return Seconds(4f);
            record["topHeight"] = product.OwnedAltitude(a);
            Check("fly descent setup: the Wizard's Fly on the main character, airborne on it at the highest legal height (9 m, else 6 m)",
                wizard != null && product.FlyingOnSpell(a) && ReachedStep(a, height), record);
            if (!product.FlyingOnSpell(a)) yield break;

            // 1. Natural expiry from the top, sampled every frame from before the removal; paused for a second midway.
            var expiry = new JObject();
            record["expiry"] = expiry;
            EffectCell(expiry);
            int[] endsBefore = product.FlyEndsSeen;
            expiry["effectBefore"] = ObservedFlyEffects(a).FirstOrDefault();
            expiry["shortened"] = false;
            yield return WatchDescent(a, expiry, true, Shorten(a, expiry, 1f), true);
            expiry["endsSeen"] = new JArray(product.FlyEndsSeen.Zip(endsBefore, (x, y) => x - y));
            Check("fly descent expiry: when the spell expires the flyer keeps its owner and drifts down at 60 ft per round of game time to the ground (the samples' game time within two frames of height / 3.048, continuous through the last half metre), straight down, refusing orders meanwhile, and still while the game is paused",
                (bool)expiry["shortened"] && TraceHeld(expiry, "Expired") && (bool?)expiry["orderRefused"] == true && (int)expiry["endsSeen"][0] == 1
                && (int?)expiry["derived"]?["pausedFrames"] > 5 && (double?)expiry["derived"]?["pausedChange"] <= 0.0005, expiry);
            yield return WalkAway(expiry);
            Check("fly descent walk: after the descent the character walks away on the ground", (bool?)expiry["walk"]?["ok"] == true, expiry["walk"]);

            // 2. The same from 0.5 m, the lowest flight height.
            var low = new JObject();
            record["low"] = low;
            EffectCell(low);
            yield return CastFlyAgain(wizard, a, low, "cast");
            low["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            low["effect"] = ObservedFlyEffects(a).FirstOrDefault();
            low["shortened"] = false;
            yield return WatchDescent(a, low, false, Shorten(a, low, 1f));
            Check("fly descent low: from 0.5 m the spell's expiry drifts the flyer down the same way, continuously to the ground (no stop at 0.5 m, no drop)",
                (bool)low["shortened"] && Math.Abs(((float?)low["heightBefore"] ?? 0f) - 0.5f) < 0.01f && TraceHeld(low, "Expired"), low);

            // 3. Dispel: the rule observed from before its dispatch; forced dice (test setup): the first fails, the second succeeds.
            var dispel = new JObject();
            record["dispel"] = dispel;
            EffectCell(dispel);
            yield return CastFlyAgain(wizard, a, dispel, "recast");
            dispel["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 6f);
            yield return Seconds(2.5f);
            dispel["dice"] = "test setup: forced dice, 1 for the first Dispel Magic, 20 for the second";
            var attempts = new JArray();
            dispel["attempts"] = attempts;
            Focus(a);
            StartDemoClip("Fly at 6 m | Dispel Magic | forced rolls 1 and 20");
            try
            {
                yield return WatchDescent(a, dispel, true, DispelAttempts(a, wizard, attempts));
                DemoCaption.Text = "After dispel | check the landing and the Fly icon";
                yield return Seconds(0.6f);
            }
            finally { StopDemoClip("s13-demo-dispel", dispel); }
            Check("fly descent dispel: a failed Dispel Magic rule on the bound effect leaves the flight as it was (its token and height); the successful one, classified Dispelled for that exact effect, starts the same descent to the ground",
                DispelHeld(dispel, a, wizard) && TraceHeld(dispel, "Dispelled") && (bool?)dispel["orderRefused"] == true, dispel);

            // 4. A recast while airborne.
            var recast = new JObject();
            record["recast"] = recast;
            EffectCell(recast);
            yield return CastFlyAgain(wizard, a, recast, "first");
            recast["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 3f);
            yield return Seconds(1.5f);
            string tokenBefore = product.SourcedFlightOf(a);
            recast["tokenBefore"] = tokenBefore;
            recast["effectBefore"] = ObservedFlyEffects(a).FirstOrDefault();
            yield return CastFlyAgain(wizard, a, recast, "recastAirborne");
            yield return Seconds(1.5f);
            recast["last"] = product.FlyDescentLast;
            recast["groundedAfterRecast"] = product.OwnedAltitude(a) == null;
            recast["effects"] = new JArray(ObservedFlyEffects(a));
            recast["takeoffAgain"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            recast["tokenAgain"] = product.SourcedFlightOf(a);
            Check("fly descent recast: a recast while airborne replaces the effect; the flight on the old one takes the existing free release (no descent), and the new effect takes off again",
                (string)recast["recastAirborne"] == "Success" && ((string)recast["last"] ?? "").Contains("|Other|") && ((string)recast["last"] ?? "").Contains("released (no descent)")
                && (bool)recast["groundedAfterRecast"] && ObservedFlyEffects(a).Length == 1 && ((string)recast["takeoffAgain"] ?? "").Contains("|TakeOff|")
                && (string)recast["tokenAgain"] != tokenBefore && product.FlyingOnSpell(a), recast);

            // 5. A second caster's Fly on the flyer airborne on the first caster's effect.
            var second = new JObject();
            record["secondCaster"] = second;
            EffectCell(second);
            product.TrySetAltitude(a, 3f);
            yield return Seconds(1.5f);
            UnitEntityData wizard2 = null;
            yield return RecruitSecondWizard(a, second, w => wizard2 = w);
            second["firstCaster"] = wizard?.UniqueId;
            second["secondCaster"] = wizard2?.UniqueId;
            second["tokenBefore"] = product.SourcedFlightOf(a);
            second["effectBefore"] = ObservedFlyEffects(a).FirstOrDefault();
            second["heightBefore"] = product.OwnedAltitude(a);
            if (wizard2 != null) yield return CastFlyAgain(wizard2, a, second, "cast");
            yield return Seconds(1.5f);
            second["last"] = product.FlyDescentLast;
            second["descendedAfter"] = product.FlyDescending(a);
            second["groundedAfter"] = product.OwnedAltitude(a) == null;
            second["sourceAfter"] = product.SourcedFlightOf(a);
            second["effectsAfter"] = new JArray(ObservedFlyEffects(a));
            second["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            second["tokenAfterTakeoff"] = product.SourcedFlightOf(a);
            second["effectAfterTakeoff"] = ObservedFlyEffects(a).FirstOrDefault();
            Check("fly descent second caster: another caster's Fly on the flyer replaces its effect; the flight on the old one takes the free release (no descent, no transfer), and the Fly command takes off again on the second caster's effect",
                wizard2 != null && wizard != null && wizard2.UniqueId != wizard.UniqueId && (string)second["cast"] == "Success"
                && CasterOfEffect((string)second["effectBefore"]) == wizard.UniqueId && ((string)second["last"] ?? "").Contains("|Other|") && ((string)second["last"] ?? "").Contains("released (no descent)")
                && (bool)second["groundedAfter"] && (string)second["sourceAfter"] == null && ((JArray)second["effectsAfter"]).Count == 1
                && ((string)second["takeoff"] ?? "").Contains("|TakeOff|") && (string)second["tokenAfterTakeoff"] != (string)second["tokenBefore"]
                && CasterOfEffect((string)second["effectAfterTakeoff"]) == wizard2.UniqueId, second);

            // 6. Wings on as well: the Fly flight's end descends on the spell and never moves onto the Wings.
            var wingsCase = new JObject();
            record["wings"] = wingsCase;
            EffectCell(wingsCase);
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "fly-descent");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1.5f);
            product.TrySetAltitude(a, 3f);
            yield return Seconds(1.2f);
            wingsCase["tokenBefore"] = product.SourcedFlightOf(a);
            wingsCase["effect"] = ObservedFlyEffects(a).FirstOrDefault();
            wingsCase["shortened"] = false;
            yield return WatchDescent(a, wingsCase, true, Shorten(a, wingsCase, 1f));
            wingsCase["wingsStillOn"] = wings != null && wings.IsOn;
            CommandOutcome onWings = Outcome(a, "ascend", wingsCase, "wingsTakeoff");
            yield return Seconds(1.2f);
            wingsCase["wingsSource"] = product.SourcedFlightOf(a);
            Check("fly descent wings: with Wings on as well, the Fly flight's expiry descends on the spell (never moved onto the Wings); the Wings stay on and take off afterwards",
                (bool)wingsCase["shortened"] && TraceHeld(wingsCase, "Expired") && (bool?)wingsCase["orderRefused"] == true && (bool)wingsCase["wingsStillOn"] && onWings != null && onWings.Accepted
                && ((string)wingsCase["wingsSource"] ?? "").StartsWith("BuffWings", StringComparison.Ordinal), wingsCase);
            Outcome(a, "land", wingsCase, "wingsLand");
            yield return Seconds(1.5f);
            if (wings != null) wings.IsOn = false;
            yield return Seconds(1f);

            yield return DescentControls(a, wizard, record);
            yield return HelplessRelease(a, wizard, record);
            yield return InterruptedDescent(a, wizard, record);
            yield return DescentAim(a, wizard, record, true);
            yield return DescentAim(a, wizard, record, false);
            yield return DescentToolbarPress(a, wizard, record);
            yield return DescentCompulsoryMove(a, wizard, record);
        }

        /// <summary>
        /// Codex R9-F1 of stage C: a compulsory move already underway when the bound effect ends is neither interrupted nor
        /// stopped by the descent; the descent still lowers it to the ground. Only Flight's own orders and the player's own
        /// moves stop at the removal (the controls cell). The move is the game's own: a frightened flyer out of direct control
        /// (the panic state set as the fear controller sets it, held until the removal: test setup) whose flee move is issued
        /// by the game's fear controller logic (UnitFearController.TickOnUnit, on a controller instance the harness creates);
        /// the harness issues no move itself. When the game starts no move, the cell says so and fails.
        /// </summary>
        private IEnumerator DescentCompulsoryMove(UnitEntityData a, UnitEntityData wizard, JObject record)
        {
            var c = new JObject();
            record["compulsoryOutOfCombat"] = c;
            EffectCell(c);
            c["diagnostic"] = "out of combat (not required; run 20261219T091819Z: the game's fear controller issued no move); the required cell is in s13-fly-descent-turn-open";
            yield return CastFlyAgain(wizard, a, c, "cast");
            c["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 4f);
            yield return Seconds(1.5f);
            c["onSpell"] = product.FlyingOnSpell(a);
            c["effect"] = ObservedFlyEffects(a).FirstOrDefault();
            ClaimCondition(a, UnitCondition.Frightened, "fearOutOfCombat", c);
            for (float w = 0f; w < 1f && a.IsDirectlyControllable && !a.Descriptor.State.IsPanicked; w += 0.1f) yield return Seconds(0.1f);
            c["panicSetByHarness"] = false;

            c["panicked"] = a.Descriptor.State.IsPanicked;
            c["directlyControllable"] = a.IsDirectlyControllable;
            int kept = product.FlyDescentCompulsoryMovesKept, refused = product.FlyDescentMovesRefused;
            Vector3 from = a.Position;
            // The game's fear controller decides and issues the flee move (its own command); the harness only calls its tick.
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type fearType = typeof(Kingmaker.Controllers.Units.UnitFearController);
            object fear = null;
            MethodInfo shouldTick = fearType.GetMethod("ShouldTickOnUnit", any), tick = fearType.GetMethod("TickOnUnit", any);
            try { fear = Activator.CreateInstance(fearType, true); }
            catch (Exception e) { c["fearControllerError"] = e.GetType().Name + ": " + e.Message; }
            c["origin"] = "UnitFearController.TickOnUnit (the game's flee move; the controller instance created by the harness, no harness move)";
            c["commandsEmptyBefore"] = a.Commands.Empty;
            int ticks = 0;
            for (float w = 0f; w < 2f && fear != null && shouldTick != null && tick != null && !(a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving); w += 0.05f)
            {
                try
                {
                    if (ticks == 0) c["shouldTick"] = (bool)shouldTick.Invoke(fear, new object[] { a });
                    tick.Invoke(fear, new object[] { a });
                    ticks++;
                }
                catch (Exception e)
                {
                    c["fearTickError"] = (e.InnerException ?? e).GetType().Name + ": " + (e.InnerException ?? e).Message;
                    break;
                }

                yield return Seconds(0.05f);
            }

            c["fearTicks"] = ticks;
            c["commandsEmptyAfterTick"] = a.Commands.Empty;
            yield return Seconds(0.3f);
            c["movingBeforeRemoval"] = a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving;
            c["movedBeforeRemoval"] = (a.Position - from).To2D().magnitude;
            if (!(bool)c["movingBeforeRemoval"]) c["noCompulsoryMove"] = "no compulsory move could be started: the game's fear controller issued no move out of combat";
            c["panickedAtRemoval"] = a.Descriptor.State.IsPanicked;
            c["directlyControllableAtRemoval"] = a.IsDirectlyControllable;
            c["shortened"] = ShortenEffect(FlyBuffOn(a), 0.05f);
            for (float w = 0f; w < 3f && !product.FlyDescending(a); w += 0.02f)
            {
                yield return null;
            }
            c["descending"] = product.FlyDescending(a);
            Vector3 atRemoval = a.Position;
            yield return Seconds(0.6f);
            c["movedAfterRemoval"] = (a.Position - atRemoval).To2D().magnitude;
            c["movingAfterRemoval"] = a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving;
            c["compulsoryKept"] = product.FlyDescentCompulsoryMovesKept - kept;
            c["movesRefused"] = product.FlyDescentMovesRefused - refused;
            for (float w = 0f; w < 4f && (product.FlyDescending(a) || product.OwnedAltitude(a) != null); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.3f);
            c["landed"] = product.OwnedAltitude(a) == null;
            c["last"] = product.FlyDescentLast;
            // The diagnostic's own changes undone through their claims (a failed undo stays for teardown); the game's own
            // commands are left alone (the harness issued none).
            Retire("fearOutOfCombat", c);
            yield return Seconds(0.5f);
            c["directlyControllableAfter"] = a.IsDirectlyControllable;
        }

        /// <summary>
        /// Codex R1-F2 of stage C, round 5: during an unpaused descent (the Wings available), a pointer press on the Wings slot
        /// and its release separated by at least one measured descent step, then the same on the Fly command's slot (the
        /// slots' real pointer handlers, injected UI events): each gives the descent's reason, the toggle is unchanged, nothing
        /// is dispatched or spent. A press held across the descent's end keeps the ordinary protection (refused as changed,
        /// no takeoff).
        /// </summary>
        private IEnumerator DescentToolbarPress(UnitEntityData a, UnitEntityData wizard, JObject record)
        {
            var c = new JObject();
            record["toolbarPress"] = c;
            EffectCell(c);
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "fly-descent-press");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            c["wingsSlot"] = wings != null ? EnsureWingsSlot(a, wings) : null;
            yield return Seconds(1.5f);
            yield return CastFlyAgain(wizard, a, c, "cast");
            c["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 7f);
            yield return Seconds(3f);
            c["onSpell"] = product.FlyingOnSpell(a);
            c["effect"] = ObservedFlyEffects(a).FirstOrDefault();
            Select(a);
            yield return Seconds(0.5f);
            c["shortened"] = ShortenEffect(FlyBuffOn(a), 0.05f);
            for (float w = 0f; w < 3f && !product.FlyDescending(a); w += 0.02f) yield return null;
            c["descending"] = product.FlyDescending(a);
            c["paused"] = Game.Instance.IsPaused;
            Vector3 start = a.Position;
            int committed = product.AimOrdersCommitted, settlements = product.Settlements;
            ActionBarSlot wingsSlot = WingsSlot(a, wings);
            if (wingsSlot == null && wings != null)
            {
                EnsureWingsSlot(a, wings);
                Select(a);
                for (int f = 0; f < 30 && wingsSlot == null; f++) { yield return null; wingsSlot = WingsSlot(a, wings); }
            }

            ActionBarSlot flySlot = FlyUiSlot(a);
            JObject wingsPress = null, flyPress = null;
            yield return DescentPress(a, wingsSlot, wings, c, "wings", r => wingsPress = r);
            yield return DescentPress(a, flySlot, wings, c, "fly", r => flyPress = r);
            // Held across the descent's end: pressed while descending, released after landing.
            var across = new JObject();
            c["acrossEnd"] = across;
            ActionBarSlot slot = WingsSlot(a, wings) ?? wingsSlot;
            across["slot"] = slot != null;
            across["descendingAtPress"] = product.FlyDescending(a);
            across["heightAtPress"] = product.OwnedAltitude(a);
            int refusalsBefore = product.WingsHeldChangeRefusals;
            int clicksBefore = product.WingsClicksHandled;
            PointerEventData press = SlotDown(slot);
            across["pressHandled"] = press != null;
            for (float w = 0f; w < 6f && (product.FlyDescending(a) || product.OwnedAltitude(a) != null); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.3f);
            across["descendingAtRelease"] = product.FlyDescending(a);
            across["heightAtRelease"] = product.OwnedAltitude(a);
            across["released"] = press != null && SlotRelease(slot, press);
            yield return Frames(5);
            across["click"] = product.WingsLastClick;
            across["clicksAdded"] = product.WingsClicksHandled - clicksBefore;
            across["heldRefusals"] = product.WingsHeldChangeRefusals - refusalsBefore;
            yield return Seconds(1f);
            across["groundedAfter"] = product.OwnedAltitude(a) == null;
            c["committed"] = product.AimOrdersCommitted - committed;
            c["settlementsAdded"] = product.Settlements - settlements;
            c["moved"] = (a.Position - start).To2D().magnitude;
            c["toggleAfter"] = wings != null && wings.IsOn;
            c["last"] = product.FlyDescentLast;
            if (wings != null) wings.IsOn = false;
            yield return Seconds(1f);
            Func<JObject, string, bool> refusedOnDescent = (r, key) => r != null && (bool?)r["slot"] == true && (bool?)r["pressHandled"] == true && (bool?)r["released"] == true
                && (bool?)r["descendingAtPress"] == true && (bool?)r["descendingAtRelease"] == true && (float?)r["step"] >= 0.05f && (int?)r["heldRefusals"] == 0
                && ((string)r[key] ?? "").Contains("drifting down") && (int?)r["clicksAdded"] == 1 && (bool?)r["toggleBefore"] == true && (bool?)r["toggleAfter"] == true;
            bool acrossHeld = (bool?)across["slot"] == true && (bool?)across["pressHandled"] == true && (bool?)across["descendingAtPress"] == true && (bool?)across["descendingAtRelease"] == false
                && across["heightAtRelease"].Type == JTokenType.Null && (int?)across["heldRefusals"] == 1 && (int?)across["clicksAdded"] == 1 && ((string)across["click"] ?? "").Contains("|HeldActionChanged|") && (bool?)across["groundedAfter"] == true;
            Check("fly descent unpaused press: during an unpaused descent a press and release on the Wings slot and on the Fly command's slot, a measured descent step apart, give the descent's reason (the toggle unchanged, nothing dispatched or spent); a press held across the descent's end is refused as changed",
                (bool)c["onSpell"] && (bool)c["shortened"] && (bool)c["descending"] && !(bool)c["paused"] && refusedOnDescent(wingsPress, "click") && refusedOnDescent(flyPress, "click")
                && acrossHeld && (int)c["committed"] == 0 && (int)c["settlementsAdded"] == 0 && (float)c["moved"] < 0.05f && ((string)c["last"] ?? "").Contains("|landed|"), c);
        }

        /// <summary>One press and release on a slot during an unpaused descent, at least one measured descent step apart.</summary>
        private IEnumerator DescentPress(UnitEntityData a, ActionBarSlot slot, ActivatableAbility wings, JObject c, string key, Action<JObject> done)
        {
            var r = new JObject();
            c[key] = r;
            r["slot"] = slot != null;
            r["toggleBefore"] = wings != null && wings.IsOn;
            r["descendingAtPress"] = product.FlyDescending(a);
            float? h0 = product.OwnedAltitude(a);
            r["heightAtPress"] = h0;
            int refusalsBefore = product.WingsHeldChangeRefusals;
            int clicksBefore = key == "wings" ? product.WingsClicksHandled : product.FlyCommandClicksHandled;
            PointerEventData press = SlotDown(slot);
            r["pressHandled"] = press != null;
            float? h1 = h0;
            for (int f = 0; f < 60 && h0.HasValue && h1.HasValue && h0.Value - h1.Value < 0.05f; f++)
            {
                yield return null;
                h1 = product.OwnedAltitude(a);
            }

            r["heightAtRelease"] = h1;
            r["step"] = h0.HasValue && h1.HasValue ? h0.Value - h1.Value : (float?)null;
            r["descendingAtRelease"] = product.FlyDescending(a);
            r["released"] = press != null && SlotRelease(slot, press);
            yield return Frames(3);
            string click = key == "wings" ? product.WingsLastClick : product.FlyCommandLastClick;
            r["click"] = click;
            r["clicksAdded"] = (key == "wings" ? product.WingsClicksHandled : product.FlyCommandClicksHandled) - clicksBefore;
            r["heldRefusals"] = product.WingsHeldChangeRefusals - refusalsBefore;
            r["toggleAfter"] = wings != null && wings.IsOn;
            done(r);
        }

        /// <summary>What the game draws for the unit's activatable abilities now (a diagnostic when its Wings slot is not found).</summary>
        private static JArray WingsSlotsSeen(UnitEntityData unit)
        {
            var seen = new JArray();
            foreach (ActionBarSlot s in UnityEngine.Object.FindObjectsOfType<ActionBarSlot>())
            {
                if (!(s.MechanicSlot is MechanicActionBarSlotActivableAbility m)) continue;
                seen.Add(new JObject { ["unit"] = m.Unit?.CharacterName, ["sameUnit"] = ReferenceEquals(m.Unit, unit), ["ability"] = m.ActivatableAbility?.Blueprint?.name,
                    ["active"] = s.gameObject.activeInHierarchy });
            }

            return seen;
        }

        /// <summary>
        /// Codex R1-F2 of stage C: the spell's expiry starts a descent (with the Wings still on, or on the spell alone); the
        /// game paused (test setup) above the minimum height, a fresh level Ctrl aim (the injected aiming input) is started
        /// and confirmed; it is refused with the descent's reason: no order dispatched, no leg, no move, no roll, nothing
        /// spent; after landing the Wings take off normally, or (spell only) the character walks.
        /// </summary>
        private IEnumerator DescentAim(UnitEntityData a, UnitEntityData wizard, JObject record, bool withWings)
        {
            var c = new JObject();
            record[withWings ? "aim" : "aimSpellOnly"] = c;
            EffectCell(c);
            StartInjector();
            ActivatableAbility wings = withWings ? GrantWingsAbility(a, DiagnoseWings[0][2], "fly-descent-aim") : null;
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            if (wings != null) c["wingsSlot"] = EnsureWingsSlot(a, wings);
            yield return Seconds(1.5f);
            yield return CastFlyAgain(wizard, a, c, "cast");
            c["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 4f);
            yield return Seconds(1.5f);
            c["onSpell"] = product.FlyingOnSpell(a);
            c["effect"] = ObservedFlyEffects(a).FirstOrDefault();
            c["wingsOn"] = wings != null && wings.IsOn;
            c["shortened"] = ShortenEffect(FlyBuffOn(a), 0.05f);
            for (float w = 0f; w < 3f && !product.FlyDescending(a); w += 0.02f) yield return null;
            c["descending"] = product.FlyDescending(a);
            // The source still active once the spell has ended: the Wings, or none (the spell-only case's missing source).
            c["activeSourceDuring"] = product.ActiveFlightSource(a);
            c["paused"] = ClaimPause("aimPause", c);
            c["heightAtPause"] = product.OwnedAltitude(a);
            Vector3 start = a.Position;
            int committed = product.AimOrdersCommitted, refused = product.AimOrdersRefused, rolled = product.PilotCheckCounts[0], settlements = product.Settlements;
            Vector3 far = Node(GroundOf(a) + a.View.transform.forward * 3f);
            // Since 0.1.5 (ab15b7a) a descending flyer starts no Flight aim: a Ctrl click on the ground reaches the game's own
            // move, which the descent refuses with its reason (FlyDescent.RefuseNativeMove). Injected as Flight reads input now
            // (focused, Ctrl held over the floor point) and clicked through the game's ground click handler (Pro review R22).
            int movesRefused = product.FlyDescentMovesRefused;
            yield return DescentClick(a, far, c);
            c["movesRefused"] = product.FlyDescentMovesRefused - movesRefused;
            if (withWings)
            {
                // Codex R1-F2 of stage C, round 4: the Wings action during the spell's descent (the Wings available): its
                // decision hint, its drawn hover and a click through the bar slot's real handler all give the descent's
                // reason first; the toggle is unchanged and nothing is ordered, moved or charged (counted below with the aim).
                var wa = new JObject();
                c["wingsAction"] = wa;
                // The drawn Wings slot at this moment (the bar may have been rebuilt since the grant: the cast, the Fly
                // command's slot): found as drawn, else placed again in the stored bar and the flyer reselected so the game
                // redraws it (UI frames run while paused), as B's toolbar cells do; where it was found is recorded.
                ActionBarSlot slot = WingsSlot(a, wings);
                wa["slotFound"] = slot != null ? "drawn" : null;
                if (slot == null)
                {
                    wa["slotsBefore"] = WingsSlotsSeen(a);
                    wa["replaced"] = EnsureWingsSlot(a, wings);
                    Select(a);
                    for (int f = 0; f < 60 && slot == null; f++)
                    {
                        yield return null;
                        slot = WingsSlot(a, wings);
                    }

                    wa["slotFound"] = slot != null ? "after placing again and reselecting" : null;
                    if (slot == null) wa["slotsAfter"] = WingsSlotsSeen(a);
                }

                wa["slot"] = slot != null;
                wa["toggleBefore"] = wings != null && wings.IsOn;
                wa["hint"] = product.WingsHint(a);
                JObject hover = Hover(slot);
                yield return Frames(3);
                hover["drawn"] = product.WingsLastDrawnHint;
                Unhover(slot);
                wa["hover"] = hover;
                wa["clickBefore"] = product.WingsLastClick;
                int wingsClicksBefore = product.WingsClicksHandled;
                wa["click"] = slot != null ? UiClick(slot) : null;
                wa["clicksAdded"] = product.WingsClicksHandled - wingsClicksBefore;
                yield return Frames(5);
                wa["toggleAfter"] = wings != null && wings.IsOn;
                wa["height"] = product.OwnedAltitude(a);
                wa["descending"] = product.FlyDescending(a);
                wa["onSpell"] = product.FlyingOnSpell(a);
            }
            c["heightWhilePaused"] = product.OwnedAltitude(a);
            yield return ReleasePause("aimPause", c);
            for (float w = 0f; w < 4f && product.FlyDescending(a); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.5f);
            c["committed"] = product.AimOrdersCommitted - committed;
            c["ordersRefused"] = product.AimOrdersRefused - refused;
            c["lastOrder"] = product.AimLastOrder;
            c["legsAfter"] = product.AimLegCount;
            c["moved"] = (a.Position - start).To2D().magnitude;
            c["rolled"] = product.PilotCheckCounts[0] - rolled;
            c["settlementsAdded"] = product.Settlements - settlements;
            c["landed"] = product.OwnedAltitude(a) == null;
            c["last"] = product.FlyDescentLast;
            bool reasoned = ((string)c["commit"]?["message"] ?? "").Contains("drifting down");
            bool refusedClick = (bool?)c["commit"]?["aimActive"] == false && (int?)c["commit"]?["committed"] == 0 && (int)c["movesRefused"] >= 1;
            bool held = (bool)c["onSpell"] && (bool)c["shortened"] && (bool)c["descending"] && (bool)c["paused"]
                && c["heightWhilePaused"] != null && c["heightAtPause"] != null && Math.Abs((float)c["heightWhilePaused"] - (float)c["heightAtPause"]) < 0.001f
                && (int)c["committed"] == 0 && refusedClick && reasoned && (int)c["legsAfter"] == 0 && (float)c["moved"] < 0.05f && (int)c["rolled"] == 0
                && (int)c["settlementsAdded"] == 0 && (bool)c["landed"] && ((string)c["last"] ?? "").Contains("|landed|");
            if (withWings)
            {
                CommandOutcome wingsTakeoff = Outcome(a, "ascend", c, "wingsTakeoff");
                yield return Seconds(1.2f);
                c["wingsSource"] = product.SourcedFlightOf(a);
                Outcome(a, "land", c, "wingsLand");
                yield return Seconds(1.5f);
                if (wings != null) wings.IsOn = false;
                Check("fly descent aim: with the Wings still on, a fresh level Ctrl aim started and confirmed during the descent (the game paused) is refused with the descent's reason: no order, no leg, no move, no roll; after landing the Wings take off normally",
                    held && (bool)c["wingsOn"] && wingsTakeoff != null && wingsTakeoff.Accepted && ((string)c["wingsSource"] ?? "").StartsWith("BuffWings", StringComparison.Ordinal), c);
                JObject wa = (JObject)c["wingsAction"];
                Check("fly descent wings action: during the spell's descent with the Wings available, the Wings action's hint and its click through the bar slot give the descent's reason first: no toggle, order, move or charge",
                    wa != null && (bool)wa["slot"] && (string)wa["hint"] == "Wings: refused: the Fly spell has ended: the character is drifting down to the ground."
                    && ((string)wa["click"]?["wingsClick"] ?? "").Contains("drifting down") && (int?)wa["clicksAdded"] == 1
                    && (bool)wa["toggleBefore"] && (bool)wa["toggleAfter"] && (bool)wa["descending"] && wa["height"] != null && c["heightAtPause"] != null
                    && Math.Abs((float)wa["height"] - (float)c["heightAtPause"]) < 0.001f && held, c);
                yield break;
            }

            Vector3 before = a.Position;
            a.Commands.Run(new UnitMoveTo(a.Position + a.View.transform.right * 2f, 0.3f));
            yield return Seconds(1.5f);
            c["walkAfter"] = (a.Position - before).To2D().magnitude;
            Check("fly descent spell-only aim: with no Wings, a fresh level Ctrl aim started and confirmed during the descent (the game paused) is refused with the descent's reason, not a missing source: no order dispatched, no leg, no move, no roll, nothing spent; after landing the character walks",
                held && !(bool)c["wingsOn"] && (float)c["walkAfter"] > 1f, c);
        }

        // A Ctrl click on the floor point during the spell's descent, as Flight reads input since 0.1.5: the destination input
        // focused, Ctrl held over the point, the click through the game's ground click handler. Records whether a Flight aim
        // started, what was committed and the message the player sees.
        private IEnumerator DescentClick(UnitEntityData a, Vector3 far, JObject c)
        {
            StartInjector();
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(far);
            var sample = new DestinationSample { Ground = far, X = screen.x, Y = screen.y, Focused = true };
            AimInjector.Destination = sample;
            yield return Frames(3);
            sample.Ctrl = true;
            yield return Frames(4);
            int committed = product.AimOrdersCommitted;
            bool active = product.AimActive;
            Game.Instance.ClickEventsController.GetHandler<Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler>().OnClick(null, far, 0, false, false);
            yield return Frames(3);
            sample.Ctrl = false;
            yield return Frames(3);
            c["commit"] = new JObject { ["aimActive"] = active || product.AimActive, ["committed"] = product.AimOrdersCommitted - committed, ["message"] = product.PlayerMessage };
            AimInjector.Destination = null;
        }

        /// <summary>
        /// Codex R1-F2 of stage C: a move underway at the expiry stops at the removal; during the descent a new move (the
        /// game's move order, as a ground click gives it), a direct height change and the ascend command are refused with
        /// the descent's reason and move nothing; after landing the character walks again.
        /// </summary>
        private IEnumerator DescentControls(UnitEntityData a, UnitEntityData wizard, JObject record)
        {
            var c = new JObject();
            record["controls"] = c;
            EffectCell(c);
            yield return CastFlyAgain(wizard, a, c, "cast");
            c["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 4f);
            yield return Seconds(1.5f);
            c["effect"] = ObservedFlyEffects(a).FirstOrDefault();
            Vector3 forward = a.View.transform.forward, right = a.View.transform.right;
            a.Commands.Run(new UnitMoveTo(a.Position + forward * 6f, 0.3f));
            yield return Seconds(0.4f);
            c["moveUnderway"] = a.View.MovementAgent.IsReallyMoving;
            int refusedBefore = product.FlyDescentMovesRefused;
            c["shortened"] = ShortenEffect(FlyBuffOn(a), 0.05f);
            for (float w = 0f; w < 3f && !product.FlyDescending(a); w += 0.02f) yield return null;
            c["descending"] = product.FlyDescending(a);
            Vector3 atRemoval = a.Position;
            yield return Seconds(0.3f);
            c["movedAfterRemoval"] = (a.Position - atRemoval).To2D().magnitude;
            a.Commands.Run(new UnitMoveTo(a.Position + right * 4f, 0.3f));
            yield return Seconds(0.3f);
            c["clickRefused"] = product.FlyDescentMovesRefused - refusedBefore;
            c["movedAfterClick"] = (a.Position - atRemoval).To2D().magnitude;
            c["heightChange"] = product.TrySetAltitude(a, 5f);
            CommandOutcome ascend = Outcome(a, "ascend", c, "ascendDuring");
            for (float w = 0f; w < 4f && product.FlyDescending(a); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.5f);
            c["landed"] = product.OwnedAltitude(a) == null;
            c["last"] = product.FlyDescentLast;
            Vector3 before = a.Position;
            a.Commands.Run(new UnitMoveTo(a.Position + right * 2f, 0.3f));
            yield return Seconds(1.5f);
            c["walkAfter"] = (a.Position - before).To2D().magnitude;
            Check("fly descent controls: a move underway at the expiry stops at the removal; during the descent a new move, a direct height change and the ascend command are refused with its reason and move nothing; after landing the character walks",
                (bool)c["moveUnderway"] && (bool)c["shortened"] && (bool)c["descending"] && (float)c["movedAfterRemoval"] < 0.05f && (int)c["clickRefused"] >= 1 && (float)c["movedAfterClick"] < 0.05f
                && ((string)c["heightChange"] ?? "").Contains("drifting down") && ascend != null && !ascend.Accepted && (ascend.Refusal ?? "").Contains("drifting down")
                && (bool)c["landed"] && ((string)c["last"] ?? "").Contains("|landed|") && (float)c["walkAfter"] > 1f, c);
        }

        /// <summary>
        /// Codex R1-F5 of stage C: a movement-only restriction (the game's CantMove condition) leaves the spell flight up; a
        /// loss of all actions (the game's Paralyzed condition, test setup) on a live effect is released free to the ground,
        /// with no descent, the effect unchanged (no new spell) and no order; once it is removed the command takes off again.
        /// </summary>
        private IEnumerator HelplessRelease(UnitEntityData a, UnitEntityData wizard, JObject record)
        {
            var c = new JObject();
            record["helpless"] = c;
            EffectCell(c);
            yield return CastFlyAgain(wizard, a, c, "cast");
            c["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 3f);
            yield return Seconds(1.5f);
            c["effectBefore"] = TokenOf(FlyBuffOn(a));
            bool cantMoveOwned = ClaimCondition(a, UnitCondition.CantMove, "cantMove", c);
            yield return Seconds(0.8f);
            c["cantMoveStillFlying"] = cantMoveOwned && product.FlyingOnSpell(a) && Math.Abs((product.OwnedAltitude(a) ?? -1f) - 3f) < 0.01f;
            Retire("cantMove", c);
            yield return Seconds(0.3f);
            int released = product.FlyDescentReleasedHelpless;
            c["paralysisOwned"] = ClaimCondition(a, UnitCondition.Paralyzed, "paralyzed", c);
            bool sawDescent = false;
            for (float w = 0f; w < 1.5f; w += 0.02f)
            {
                yield return null;
                sawDescent |= product.FlyDescending(a);
            }

            c["helpless"] = a.Descriptor.State.IsHelpless;
            c["grounded"] = product.OwnedAltitude(a) == null;
            c["carrier"] = a.FlyHeight;
            c["sawDescent"] = sawDescent;
            c["last"] = product.FlyDescentLast;
            c["released"] = product.FlyDescentReleasedHelpless - released;
            c["effectAfter"] = TokenOf(FlyBuffOn(a));
            Retire("paralyzed", c);
            c["paralyzedAfterRetire"] = a.Descriptor.State.HasCondition(UnitCondition.Paralyzed);
            yield return Seconds(1f);
            c["takeoffAgain"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            c["onSpellAgain"] = product.FlyingOnSpell(a);
            c["effectAgain"] = TokenOf(FlyBuffOn(a));
            c["land"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            Check("fly descent helpless: a movement-only restriction leaves the spell flight up; a loss of all actions on a live effect releases it free to the ground (no descent, the same effect, no new spell); afterwards the command takes off again on it",
                (bool)c["cantMoveStillFlying"] && (bool)c["paralysisOwned"] && !(bool)c["paralyzedAfterRetire"] && (bool)c["helpless"] && (bool)c["grounded"] && Math.Abs((float)c["carrier"]) < 0.01f && !(bool)c["sawDescent"]
                && ((string)c["last"] ?? "").Contains("|LostAllActions|") && (int)c["released"] >= 1 && (string)c["effectAfter"] == (string)c["effectBefore"]
                && ((string)c["takeoffAgain"] ?? "").Contains("|TakeOff|") && (bool)c["onSpellAgain"] && (string)c["effectAgain"] == (string)c["effectBefore"], c);
        }

        /// <summary>
        /// Codex R1-F6 of stage C: a descent interrupted by another writer of the carrier (the harness, as a jump or a pit
        /// would): Flight never overwrites it, lets the flight go, and reports the descent as released by another cause,
        /// never as a landing; the harness then undoes its own write and the character walks.
        /// </summary>
        private IEnumerator InterruptedDescent(UnitEntityData a, UnitEntityData wizard, JObject record)
        {
            var c = new JObject();
            record["interrupted"] = c;
            EffectCell(c);
            yield return CastFlyAgain(wizard, a, c, "cast");
            c["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 4f);
            yield return Seconds(1.5f);
            c["effect"] = ObservedFlyEffects(a).FirstOrDefault();
            c["shortened"] = ShortenEffect(FlyBuffOn(a), 0.05f);
            for (float w = 0f; w < 3f && !product.FlyDescending(a); w += 0.02f) yield return null;
            yield return Seconds(0.3f);
            c["descendingBefore"] = product.FlyDescending(a);
            // Codex R2-F1 of stage C: admitted in the same frame as the write (no yield between them), only on a live, running
            // descent the product owns with exactly its marked carrier for the descent's current altitude, no native writer,
            // no pit part and no harness write already held; a plain or nearby carrier is another writer's.
            bool descending = product.FlyDescending(a), paused = Game.Instance.IsPaused, held = harnessCarrierWrite.HasValue;
            float? ownedBefore = product.OwnedAltitude(a);
            float carrier = a.FlyHeight;
            bool nativeWriter = NativeProbe.NativeWriterActive(a), pitPart = a.Get<UnitPartInPit>() != null;
            string refusal = ScenarioChecks.DescentInterruptionRefusal(descending, ownedBefore, carrier, nativeWriter, pitPart, paused, held);
            c["admission"] = new JObject
            {
                ["descending"] = descending, ["owned"] = ownedBefore, ["carrier"] = carrier, ["carrierBits"] = Bits(carrier),
                ["expectedMarkedBits"] = ownedBefore.HasValue ? Bits(ScenarioChecks.ProductMarkedCarrier(ownedBefore.Value)) : null,
                ["harnessWriteHeld"] = held, ["nativeWriter"] = nativeWriter, ["pitPart"] = pitPart, ["paused"] = paused, ["refusal"] = refusal,
            };
            bool admitted = refusal == null;
            c["admitted"] = admitted;
            if (!admitted)
            {
                // Nothing is written over state the harness does not own: the case fails as observed.
                Check("fly descent interrupted: another writer of the carrier during the descent is never overwritten; the flight is let go and the descent reported as released by another cause, not landed; afterwards the character walks", false, c);
                yield break;
            }

            harnessCarrierWrite = 1.25f;
            a.FlyHeight = 1.25f;
            yield return Seconds(0.5f);
            c["owned"] = product.OwnedAltitude(a);
            c["descendingAfter"] = product.FlyDescending(a);
            c["carrier"] = a.FlyHeight;
            c["last"] = product.FlyDescentLast;
            c["restored"] = RestoreHarnessCarrier();
            yield return Seconds(0.5f);
            c["carrierAfterRestore"] = a.FlyHeight;
            Vector3 before = a.Position;
            a.Commands.Run(new UnitMoveTo(a.Position + a.View.transform.right * 2f, 0.3f));
            yield return Seconds(1.5f);
            c["walkAfter"] = (a.Position - before).To2D().magnitude;
            Check("fly descent interrupted: another writer of the carrier during the descent is never overwritten; the flight is let go and the descent reported as released by another cause, not landed; afterwards the character walks",
                (bool)c["shortened"] && (bool)c["admitted"] && (bool)c["descendingBefore"] && c["owned"].Type == JTokenType.Null && !(bool)c["descendingAfter"] && Math.Abs((float)c["carrier"] - 1.25f) < 0.001f
                && ((string)c["last"] ?? "").Contains("released by another cause") && ((string)c["last"] ?? "").Contains("ForeignWriter") && !((string)c["last"] ?? "").Contains("|landed|") && (bool)c["restored"]
                && Math.Abs((float)c["carrierAfterRestore"]) < 0.001f && (float)c["walkAfter"] > 1f, c);
        }

        private readonly Dictionary<string, KeyValuePair<string, Action>> claims = new Dictionary<string, KeyValuePair<string, Action>>();

        /// <summary>
        /// Test setup: adds <paramref name="condition"/> to the unit only if it does not already have it (whatever it had
        /// is never touched), with a cleanup claim that removes exactly the one the harness added. False: not claimed.
        /// </summary>
        private bool ClaimCondition(UnitEntityData unit, UnitCondition condition, string key, JObject into)
        {
            bool had = unit.Descriptor.State.HasCondition(condition);
            into[key + "PresentBefore"] = had;
            var state = unit.Descriptor.State;
            return ScenarioChecks.AcquireCondition(had, state.HasConditionImmunity(condition),
                () => ReferenceEquals(unit.Descriptor.State, state), () => state.HasCondition(condition),
                () => state.AddCondition(condition), () => state.RemoveCondition(condition), undo =>
                {
                    var claim = new KeyValuePair<string, Action>(key, undo);
                    scenarioCleanups.Add(claim);
                    claims[key] = claim;
                });
        }

        /// <summary>
        /// Undoes a condition claim the harness holds (exactly the one it added is removed) and retires its cleanup only once
        /// the removal ran: a removal that failed keeps the claim for teardown (Codex R2-F1 of stage C).
        /// </summary>
        private void Retire(string key, JObject into)
        {
            if (!claims.TryGetValue(key, out KeyValuePair<string, Action> claim)) return;
            try
            {
                claim.Value();
            }
            catch (Exception exception)
            {
                into[key + "Retire"] = "kept for teardown: " + exception.Message;
                return;
            }

            claims.Remove(key);
            scenarioCleanups.Remove(claim);
            into[key + "Retire"] = "removed";
        }

        /// <summary>
        /// Test setup: pauses the game only if it is running (a pause the harness did not make is never claimed), through the
        /// harness's one pause change, which teardown undoes and reads back if it still stands (Codex R2-F1 of stage C).
        /// </summary>
        private bool ClaimPause(string key, JObject into)
        {
            into[key + "PausedBefore"] = Game.Instance.IsPaused;
            bool claimed = OwnedUndo.Claim(pauseChange, () => Game.Instance.IsPaused, SetPaused, true);
            into[key + "Claimed"] = claimed;
            return claimed && Game.Instance.IsPaused;
        }

        /// <summary>
        /// Undoes the harness's own pause only while it still stands, then reads the game back for up to 2 s of real time;
        /// an unpause that did not read back keeps the change for teardown's undo (Codex R2-F1 of stage C).
        /// </summary>
        private IEnumerator ReleasePause(string key, JObject into)
        {
            var result = new UndoReadback();
            foreach (float wait in OwnedUndo.Release(pauseChange, () => Game.Instance.IsPaused, SetPaused, 2f, 0.1f, "pause", result)) yield return new WaitForSecondsRealtime(wait);
            into[key + "Undo"] = result.Describe();
        }

        /// <summary>The effect's end time shortened (test setup) as a descent's trigger, recorded in <paramref name="into"/>.</summary>
        private IEnumerator Shorten(UnitEntityData a, JObject into, float seconds)
        {
            into["shortened"] = ShortenEffect(FlyBuffOn(a), seconds);
            yield break;
        }

        /// <summary>
        /// The Wizard's own Dispel Magic, cast on the flyer up to twice with forced dice (test setup: 1, then 20). For each
        /// attempt: the bound token and height before it, every rule it dispatched (observed before and after), the rule
        /// on the bound effect and its result; after a failure, whether the flight held (same token and height, not
        /// descending); after the success, the product's descent report at once.
        /// </summary>
        private IEnumerator DispelAttempts(UnitEntityData a, UnitEntityData wizard, JArray attempts)
        {
            var log = new DescentDispelLog();
            EventBus.Subscribe(log);
            try
            {
                int[] dice = { 1, 20 };
                for (int i = 0; i < dice.Length && product.FlyingOnSpell(a) && !product.FlyDescending(a); i++)
                {
                    Buff boundEffect = product.BoundSourceBuff(a) as Buff;
                    var attempt = new JObject
                    {
                        ["forcedDie"] = dice[i], ["boundBefore"] = product.SourcedFlightOf(a), ["effectBefore"] = TokenOf(FlyBuffOn(a)), ["heightBefore"] = product.OwnedAltitude(a),
                    };
                    int before = log.Rules.Count;
                    // The die stays forced until the cast's rule has resolved (the cast command resolves frames later).
                    DemoCaption.Text = i == 0 ? "First cast | forced roll 1" : "Second cast | forced roll 20";
                    ForcedDice.Always = dice[i];
                    JObject cast = Cast(wizard, a, "DispelMagicTarget");
                    attempt["cast"] = cast;
                    for (float w = 0f; w < 6f && !(log.Rules.Count > before && log.Rules.Skip(before).All(r => (bool)r.Value["resolved"])); w += 0.1f) yield return Seconds(0.1f);
                    ForcedDice.Always = null;
                    var rules = new JArray(log.Rules.Skip(before).Select(r => r.Value));
                    attempt["rules"] = rules;
                    JObject bound = boundEffect == null ? null : log.Rules.Skip(before)
                        .Where(r => ReferenceEquals(r.Key.Buff, boundEffect)).Select(r => r.Value).FirstOrDefault();
                    attempt["boundRule"] = bound;
                    attempt["success"] = bound != null && (bool?)bound["success"] == true;
                    attempt["descendingAfter"] = product.FlyDescending(a);
                    DemoCaption.Text = (bool)attempt["descendingAfter"] ? "Dispelled | descending at 3.048 m/s" : "Check the height after the first cast";
                    attempt["reportAfter"] = product.FlyDescentLast;
                    if (!(bool)attempt["success"])
                    {
                        yield return Seconds(0.3f);
                        attempt["boundAfter"] = product.SourcedFlightOf(a);
                        attempt["heightAfter"] = product.OwnedAltitude(a);
                        attempt["heldAfterFailure"] = product.FlyingOnSpell(a) && !product.FlyDescending(a) && (string)attempt["boundAfter"] == (string)attempt["boundBefore"]
                            && Math.Abs(((float?)attempt["heightAfter"] ?? -1f) - ((float?)attempt["heightBefore"] ?? -2f)) < 0.01f;
                    }

                    attempts.Add(attempt);
                    if ((bool)attempt["success"]) break;
                }
            }
            finally
            {
                ForcedDice.Always = null;
                EventBus.Unsubscribe(log);
            }
        }

        /// <summary>
        /// The dispel as observed: exactly two attempts; the first's rule on the bound effect (initiated by the Wizard, on the
        /// flyer) resolved as a failure and the flight held; the second's resolved as a success on the same effect, and the
        /// product's descent report for it is Dispelled.
        /// </summary>
        private static bool DispelHeld(JObject dispel, UnitEntityData a, UnitEntityData wizard)
        {
            var attempts = ((JArray)dispel["attempts"]).OfType<JObject>().ToList();
            if (attempts.Count != 2 || wizard == null) return false;
            Func<JObject, bool, bool> ruleOk = (t, success) => t["boundRule"] is JObject r && (bool?)r["resolved"] == true && (bool?)r["success"] == success
                && (string)r["initiator"] == wizard.UniqueId && (string)r["target"] == a.UniqueId && (string)r["buff"] == (string)t["effectBefore"];
            return ruleOk(attempts[0], false) && (bool?)attempts[0]["heldAfterFailure"] == true
                && ruleOk(attempts[1], true) && (string)attempts[1]["effectBefore"] == (string)attempts[0]["effectBefore"]
                && ((string)attempts[1]["reportAfter"] ?? "").Contains("|Dispelled|");
        }

        /// <summary>The turn's movement and actions as the game holds them, with the product's settlement count and last receipt.</summary>
        private JObject TurnReading(UnitEntityData a, TurnController turn)
        {
            TurnController live = CurrentTurn;
            bool own = live != null && live.Unit == a;
            // CombatAction.CanUse includes hover predictions. Read both the
            // unit's action economy and the non-predicted ability state.
            string prediction = live?.ActionsStates.Standard.PredictionState.ToString();
            bool usable = own && live.ActionsStates.Standard.CanUseAbility;
            float cooldown = a.CombatState.Cooldown.StandardAction;
            bool hasStandard = own && a.HasStandardAction();
            return new JObject
            {
                ["turn"] = live == null ? -1 : product.TurnSerialOf(live), ["sameTurn"] = ReferenceEquals(live, turn), ["ownTurn"] = own,
                ["remainingSeconds"] = own ? live.GetRemainingTime() : -1f, ["moveCooldown"] = a.CombatState.Cooldown.MoveAction,
                ["standard"] = ScenarioChecks.StandardRetained(hasStandard, usable, cooldown, prediction),
                ["hasStandard"] = hasStandard, ["canUseAbility"] = usable, ["standardCooldown"] = cooldown,
                ["standardPrediction"] = prediction, ["previewAvailable"] = own && live.ActionsStates.Standard.CanUse,
                ["move"] = own && live.ActionsStates.Move.CanUse,
                ["settlements"] = product.Settlements, ["lastSettlement"] = product.LastSettlement,
                ["position"] = new JArray(Math.Round(a.Position.x, 4), Math.Round(a.Position.z, 4)),
            };
        }

        /// <summary>The effect expires while a paid aimed order flies, in native turn-based combat on the flyer's own turn.</summary>
        private IEnumerator FlyDescentTurn(UnitEntityData a)
        {
            var record = new JObject { ["descentRound"] = 10 };
            EffectCell(record);
            stages.Add(new JObject { ["label"] = "fly-descent-turn", ["record"] = record });
            EnsureMoveOrderCounter();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landFlyDescentTurn", () => LandIfHeld(a)));
            Unarmour(a, record);
            record["flyerId"] = a.UniqueId;
            record["flyerName"] = a.CharacterName;
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w);
            record["wizardId"] = wizard?.UniqueId;
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            record["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            StartInjector();
            var setup = new JObject();
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Vector3 forward = AwayFromCamera(a);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 9f);
            if (enemy == null || !ClimbedToStageAltitude(setup) || !product.FlyingOnSpell(a))
            {
                Check("fly descent turn setup: on the spell at 3.0 m in native turn-based combat on the flyer's turn", false, record);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            Check("fly descent turn setup: on the spell at 3.0 m in native turn-based combat on the flyer's turn", TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f), record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);

            // In native turn-based combat the game's clock stands still during a turn (CombatController.TickTime), while each
            // frame still passes game delta time, as a move does; an effect's time therefore runs out only between turns. The
            // descent is driven by that delta time: 60 ft per 6 s of it, during the turn as a move would be.
            //
            // 1. A Dispel Magic mid-order on the flyer's own turn: a long aimed order (8 m out, climbing 1 m), paid; once it has
            // moved 2 m the game's dispel rule removes the effect (its check skipped: test setup, the open scenario rolls). The
            // order ends at once and is settled once; the turn's movement and actions are read before, at the settlement and
            // after the landing; the flyer's orders are refused, and it drifts straight down on that turn.
            var order = new JObject();
            record["order"] = order;
            EffectCell(order);
            SetRemainingMetres(a, turn, 30f);
            yield return Seconds(0.2f);
            Vector3 far = Node(GroundOf(a) + forward * 8f);
            yield return DestinationAim(a, far, 1f, order, "probe");
            float quoted = product.AimCostMetres ?? 0f;
            order["quoted"] = quoted;
            float speed = a.CurrentSpeedMps;
            order["speedMps"] = speed;
            order["heightBeforeOrder"] = product.OwnedAltitude(a);
            int ended = product.AimOrdersEndedByRelease;
            Vector3 from = GroundOf(a);
            order["beforeOrder"] = TurnReading(a, turn);
            float before = turn.GetRemainingTime();
            yield return DestinationCommit(far, order);
            for (float w = 0f; w < 3f && (GroundOf(a) - from).To2D().magnitude < 2f; w += 0.02f) yield return null;
            Buff effect = FlyBuffOn(a);
            order["dispelled"] = effect != null;
            order["bound"] = product.SourcedFlightOf(a);
            order["effectToken"] = TokenOf(effect);
            order["beforeRemoval"] = TurnReading(a, turn);
            var dispelDescent = new JObject();
            record["dispelDescent"] = dispelDescent;
            // The descent's own record names the flight and the effect it was bound to (as the real-time descents do).
            dispelDescent["bound"] = order["bound"];
            dispelDescent["boundEffect"] = order["effectToken"];
            DescentSampler sampler = StartTrace(a);
            yield return Frames(3);
            double frozenAt = Game.Instance.TimeController.GameTime.TotalSeconds;
            var log = new DescentDispelLog();
            EventBus.Subscribe(log);
            try
            {
                if (effect != null) Rulebook.Trigger(new RuleDispelMagic(wizard ?? a, a, effect, RuleDispelMagic.CheckType.None, StatType.Unknown));
            }
            finally
            {
                EventBus.Unsubscribe(log);
            }

            order["rules"] = new JArray(log.Rules.Select(r => r.Value));
            order["reportAtRemoval"] = product.FlyDescentLast;
            Vector3 atLoss = a.Position;
            float? lossHeight = product.OwnedAltitude(a);
            yield return Frames(3);
            order["atSettlement"] = TurnReading(a, turn);
            order["descending"] = product.FlyDescending(a);
            CommandOutcome refused = Outcome(a, "ascend", order, "orderDuringDescent");
            order["orderRefused"] = refused != null && !refused.Accepted && (refused.Refusal ?? "").Contains("drifting down");
            order["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            order["orderEnded"] = product.AimOrdersEndedByRelease - ended;
            yield return DescentAcrossTurns(a, dispelDescent, lossHeight ?? 0f, sampler);
            order["afterLanding"] = TurnReading(a, turn);
            order["legsAfter"] = product.AimLegCount;
            order["movedAfterLoss"] = (a.Position - atLoss).To2D().magnitude;
            order["clockStill"] = Math.Abs(Game.Instance.TimeController.GameTime.TotalSeconds - frozenAt) < 0.001;
            order["turnStillFlyers"] = CurrentTurn?.Unit == a;
            JObject b0 = (JObject)order["beforeOrder"], b1 = (JObject)order["beforeRemoval"], s = (JObject)order["atSettlement"], l = (JObject)order["afterLanding"];
            Check("fly descent turn dispel: a dispel mid-order on the flyer's turn ends the order at once (no further leg, no sideways move after the removal), and refuses the flyer's orders while it drifts down",
                (int?)order["commit"]?["committed"] == 1 && (bool)order["dispelled"] && (int)order["orderEnded"] == 1 && (int)order["legsAfter"] == 0
                && (float)order["movedAfterLoss"] <= 0.05f && (bool)order["descending"] && (bool)order["orderRefused"]
                && ((JArray)order["rules"]).OfType<JObject>().Count(r => (string)r["buff"] == (string)order["effectToken"] && (bool?)r["success"] == true && (string)r["target"] == a.UniqueId) == 1
                && ((string)order["reportAtRemoval"] ?? "").Contains("|Dispelled|"), record);
            Check("fly descent turn settlement: the ended order is settled once at its removal (one receipt, charged within its quote), nothing is debited after it, and the turn, its standard action and its identity are unchanged through the descent",
                (int)s["settlements"] - (int)b1["settlements"] == 1 && (int)l["settlements"] == (int)s["settlements"] && (string)l["lastSettlement"] == (string)s["lastSettlement"]
                && (float)order["spentMetres"] > 0f && (float)order["spentMetres"] <= quoted + 0.01f
                && Math.Abs((float)l["remainingSeconds"] - (float)s["remainingSeconds"]) < 0.0005f && Math.Abs((float)l["moveCooldown"] - (float)s["moveCooldown"]) < 0.0005f
                && (bool)b0["standard"] && (bool)b1["standard"] && (bool)s["standard"] && (bool)l["standard"] && (long)b0["turn"] == (long)l["turn"] && (bool)l["sameTurn"], order);
            Check("fly descent turn dispel descent: on the flyer's own turn (the game's clock still) it drifts straight down at 60 ft per 6 s of the turn's game time to the ground",
                TraceHeld(dispelDescent, "Dispelled") && (bool)order["clockStill"] && (bool)order["turnStillFlyers"], dispelDescent);

            // 2. The spell's own expiry between turns. Still on the flyer's turn, on the ground: the Wizard's prepared Fly
            // (prepared again and rested if spent: test setup) is cast on it through the game's cast rule (RuleCastSpell,
            // injected: it is not the Wizard's turn). The flyer takes off by its command and climbs to 3 m; its time is
            // shortened to end half a second of game time later (test setup) and the turn is ended: the effect runs out when
            // the game's clock moves between turns, and the flyer drifts down.
            var expiry = new JObject();
            record["expiry"] = expiry;
            EffectCell(expiry);
            expiry["before"] = CombatState(a, wizard);
            expiry["recast"] = RecastByRule(wizard, a, expiry);
            for (float w = 0f; w < 5f && ObservedFlyEffects(a).Length == 0; w += 0.1f) yield return Seconds(0.1f);
            TurnController again = CurrentTurn;
            expiry["flyerTurn"] = again?.Unit == a;
            expiry["effects"] = new JArray(ObservedFlyEffects(a));
            DescentSampler expirySampler = null;
            if (again?.Unit == a && ObservedFlyEffects(a).Length == 1)
            {
                Select(a);
                SetRemainingMetres(a, again, 30f);
                yield return Seconds(0.3f);
                expiry["takeoff"] = product.ClickFlyCommand(a);
                yield return Seconds(1.2f);
                expiry["climb"] = product.TrySetAltitude(a, 3f);
                yield return Seconds(1.5f);
                expiry["height"] = product.OwnedAltitude(a);
                expiry["bound"] = product.SourcedFlightOf(a);
                expiry["boundEffect"] = TokenOf(FlyBuffOn(a));
                expirySampler = StartTrace(a);
                yield return Frames(3);
                expiry["shortened"] = ShortenEffect(FlyBuffOn(a), 0.5f);
                expiry["clockAtEnd"] = Game.Instance.TimeController.GameTime.TotalSeconds;
                yield return EndTurn(again);
            }

            expiry["afterEnd"] = CombatState(a, wizard);
            float expiryFrom = (float?)expiry["height"] ?? 0f;
            yield return DescentAcrossTurns(a, expiry, expiryFrom, expirySampler ?? StartTrace(a));
            Check("fly descent turn expiry: the spell running out between turns drifts the flyer down at 60 ft per round of game time, straight down, to the ground",
                (bool?)expiry["shortened"] == true && expiryFrom > 2.5f && TraceHeld(expiry, "Expired"), expiry);

            // The turns go on: the flyer's turn (already current, or the next to come) acts on the ground and ends normally;
            // every other turn is ended as it comes (the turn-based tick runs only unpaused). Up to 60 s.
            var after = new JObject { ["before"] = CombatState(a, wizard) };
            var turnsSeen = new JArray();
            after["turnsSeen"] = turnsSeen;
            TurnController flyerTurn = null, previousSeen = null;
            for (float w = 0f; w < 60f && flyerTurn == null; w += Time.unscaledDeltaTime)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                TurnController live = CurrentTurn;
                if (live != null && TurnBasedReady() && (live.Status == TurnController.TurnStatus.Preparing || live.Status == TurnController.TurnStatus.Acting))
                {
                    if (!ReferenceEquals(live, previousSeen) && turnsSeen.Count < 20) turnsSeen.Add(live.Unit?.CharacterName);
                    previousSeen = live;
                    if (live.Unit == a) { flyerTurn = live; break; }
                    yield return EndTurn(live);
                    continue;
                }

                yield return null;
            }

            bool grounded = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            after["grounded"] = grounded;
            after["flyerTurn"] = flyerTurn != null;
            if (flyerTurn != null)
            {
                Select(a);
                yield return Seconds(0.5f);
                // On the ground, with the spell gone, the command is gone and a takeoff is refused.
                after["command"] = product.FlyCommandShown(a);
                after["takeoffRefused"] = product.TryTakeOff(a, .5f) != null;
                yield return EndTurn(flyerTurn);
                yield return Seconds(1f);
                after["ended"] = !ReferenceEquals(CurrentTurn, flyerTurn) || flyerTurn.Status == TurnController.TurnStatus.Ended;
            }

            after["end"] = CombatState(a, wizard);
            Check("fly descent turn after: the flyer's next turn comes and completes normally after the descents (no frozen turn), on the ground with no Fly command",
                flyerTurn != null && grounded && (bool?)after["ended"] == true && (string)after["command"] == null && (bool?)after["takeoffRefused"] == true, after);

            yield return TurnCompulsoryMove(a, wizard, record);
        }

        /// <summary>The flyer's next turn: every other turn is ended as it comes (unpaused), up to the given time.</summary>
        private IEnumerator NextFlyerTurn(UnitEntityData a, float seconds, Action<TurnController> found, Action perFrame = null)
        {
            TurnController previous = null;
            for (float w = 0f; w < seconds; w += Time.unscaledDeltaTime)
            {
                perFrame?.Invoke();
                if (Game.Instance.IsPaused) break;
                TurnController live = CurrentTurn;
                if (live != null && TurnBasedReady() && (live.Status == TurnController.TurnStatus.Preparing || live.Status == TurnController.TurnStatus.Acting))
                {
                    if (live.Unit == a && !ReferenceEquals(live, previous)) { found(live); yield break; }
                    previous = live;
                    if (live.Unit != a) { yield return EndTurn(live); continue; }
                }

                yield return null;
            }

            found(null);
        }

        /// <summary>
        /// Codex R9-F1 of stage C: a compulsory move already underway when the bound effect ends is neither interrupted nor
        /// stopped by the descent, which still lowers the flyer to the ground. In native turn-based combat: on the flyer's turn
        /// the Wizard's Fly is cast again by the game's cast rule, the flyer takes off by its command and climbs to 3 m, and is
        /// made frightened (the game owns panic throughout, only the Frightened condition is added as
        /// test setup); its turn is ended. On its next turn the game's own AI acts for the frightened flyer (the harness
        /// issues no move); once it is moving the game's dispel rule removes the effect (its check skipped: test setup) and
        /// the move goes on. A diagnostic record (no check): when the game makes no move, the record says so.
        /// </summary>
        private IEnumerator TurnCompulsoryMove(UnitEntityData a, UnitEntityData wizard, JObject record)
        {
            var c = new JObject();
            record["compulsoryInTurn"] = c;
            EffectCell(c);
            c["diagnostic"] = "not required: no native compulsory move of an airborne flyer could be produced (run 20261219T093505Z: the game's AI made no move for the frightened flyer on its turn); the rule is covered by its behavior test";
            c["origin"] = "the game's turn-based AI acting for the frightened flyer on its own turn (no harness move)";
            TurnController turn = null;
            yield return NextFlyerTurn(a, 60f, t => turn = t);
            c["setupTurn"] = turn != null;
            if (turn == null) { c["noCompulsoryMove"] = "no compulsory move could be started: the flyer's turn did not come"; }
            c["panicSetByHarness"] = false;
            if (turn != null)
            {
                Select(a);
                yield return Seconds(0.5f);
                c["recast"] = RecastByRule(wizard, a, c);
                for (float w = 0f; w < 5f && ObservedFlyEffects(a).Length == 0; w += 0.1f) yield return Seconds(0.1f);
                c["effect"] = ObservedFlyEffects(a).FirstOrDefault();
                SetRemainingMetres(a, turn, 30f);
                yield return Seconds(0.3f);
                c["takeoff"] = product.ClickFlyCommand(a);
                yield return Seconds(1.2f);
                c["climb"] = product.TrySetAltitude(a, 3f);
                yield return Seconds(1.5f);
                c["onSpell"] = product.FlyingOnSpell(a);
                c["height"] = product.OwnedAltitude(a);
                ClaimCondition(a, UnitCondition.Frightened, "fearInTurn", c);
                yield return Seconds(0.3f);

                c["panicked"] = a.Descriptor.State.IsPanicked;
                c["directlyControllable"] = a.IsDirectlyControllable;
                yield return EndTurn(turn);
                TurnController fleeTurn = null;
                yield return NextFlyerTurn(a, 60f, t => fleeTurn = t);
                c["fleeTurn"] = fleeTurn != null;
                Vector3 from = a.Position;
                int kept = product.FlyDescentCompulsoryMovesKept, refused = product.FlyDescentMovesRefused;
                bool moving = false;
                for (float w = 0f; w < 8f && fleeTurn != null && !moving; w += 0.05f)
                {
                    if (Game.Instance.IsPaused) break;
                    moving = a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving && (a.Position - from).To2D().magnitude > 0.3f;
                    if (!moving) yield return Seconds(0.05f);
                }

                c["movingBeforeRemoval"] = moving;
                c["movedBeforeRemoval"] = (a.Position - from).To2D().magnitude;
                c["commandsEmptyAtRemoval"] = a.Commands.Empty;
                if (!moving) c["noCompulsoryMove"] = "no compulsory move could be started: the game's AI made no move for the frightened flyer on its turn";
                c["panickedAtRemoval"] = a.Descriptor.State.IsPanicked;
                c["directlyControllableAtRemoval"] = a.IsDirectlyControllable;
                Buff effect = FlyBuffOn(a);
                c["dispelled"] = effect != null && moving;
                if (effect != null && moving) Rulebook.Trigger(new RuleDispelMagic(wizard ?? a, a, effect, RuleDispelMagic.CheckType.None, StatType.Unknown));
                yield return Frames(2);
                c["descending"] = product.FlyDescending(a);
                Vector3 atRemoval = a.Position;
                yield return Seconds(0.6f);
                c["movedAfterRemoval"] = (a.Position - atRemoval).To2D().magnitude;
                c["movingAfterRemoval"] = a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving;
                c["compulsoryKept"] = product.FlyDescentCompulsoryMovesKept - kept;
                c["movesRefused"] = product.FlyDescentMovesRefused - refused;
                for (float w = 0f; w < 5f && (product.FlyDescending(a) || product.OwnedAltitude(a) != null); w += 0.05f) yield return Seconds(0.05f);
                yield return Seconds(0.3f);
                c["landed"] = product.OwnedAltitude(a) == null;
                c["last"] = product.FlyDescentLast;
                // The diagnostic's own changes undone through their claims (a failed undo stays for teardown); the game's own
                // commands are left alone (the harness issued none).
                Retire("fearInTurn", c);
                LandIfHeld(a);
                if (fleeTurn != null && ReferenceEquals(CurrentTurn, fleeTurn)) yield return EndTurn(fleeTurn);
                yield return Seconds(0.5f);
                c["directlyControllableAfter"] = a.IsDirectlyControllable;
            }

        }
    }
}
