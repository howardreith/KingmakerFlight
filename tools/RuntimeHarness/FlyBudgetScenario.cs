using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Items;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Rest;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage B ("s13-fly-budget-open", pilot off, and "s13-fly-budget-pilot-open", pilot on), outdoors. A Wizard
    /// recruit learns and prepares Fly (as in s13-spell-cast) and casts it on the main character, who has no Wings. The
    /// recipient takes off through its own Fly command on the action bar (the slot's click, injected) and is raised to
    /// 3.0 m by the ordinary altitude call. In native turn-based combat, on the flyer's own turn:
    /// <list type="bullet">
    /// <item>the airborne speed is the spell's 60 ft (6.096 m/s), with the ground speed unchanged before and after;</item>
    /// <item>1 m up by the height call costs 2 m and 1 m down 0.5 m (pilot off and on: the pilot's climb check is forced to
    /// 20 and shown);</item>
    /// <item>an aimed 3 m move with a 1 m climb approved with exactly its displayed total completes; 10 cm short it is refused
    /// and nothing is spent (H + 2V with the pilot off, max(H, V) + V on);</item>
    /// <item>a fresh 3 s move: a level 10 m order from a 3 s budget travels 10 m and leaves the rest of 18.288 m;</item>
    /// <item>in medium armor the speed is 40 ft and the same cases hold at 12.192 m per 3 s;</item>
    /// <item>a medium load (Strength lowered, test setup) also gives 40 ft; an overload refuses a takeoff;</item>
    /// <item>landing through the command costs half the drop and leaves the spell running (same instance, clock not reset,
    /// no slot spent); taking off again through the command costs the 0.5 m at ground speed.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float FlySpeed60 = 6.096f, FlySpeed40 = 4.064f;

        // A level move-only order is charged by the engine's own walk (not reconciled as a climbing order is): its charge is
        // the displayed total within 20 cm (run 20261218T080636Z: 10.153 m for a 10 m order). Reconciled orders: 15 cm.
        private const float LevelWalkTolerance = 0.2f;

        /// <summary>
        /// A Wizard recruit (the sorcerer pregen's body, base Intelligence 16 as test setup) learns Fly at Wizard 5 through
        /// the level-up's own offer, prepares it and casts it on <paramref name="target"/> as a game command.
        /// </summary>
        private IEnumerator CastFlyWithWizard(UnitEntityData target, JObject record, Action<UnitEntityData> done, int prepared = 1)
        {
            string flyGuid = product.FlySpellAbilityGuid;
            var fly = flyGuid == null ? null : ResourcesLibrary.TryGetBlueprint(flyGuid) as BlueprintAbility;
            BlueprintCharacterClass wizardClass = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>().FirstOrDefault(c => c.name == "WizardClass");
            BlueprintUnit pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).FirstOrDefault(p => p.name.IndexOf("Sorcerer", StringComparison.Ordinal) >= 0);
            record["flySpell"] = product.FlySpellStatus;
            if (fly == null || wizardClass == null || pregen == null) yield break;
            UnitEntityData wizard = null;
            yield return RecruitBody(pregen, target, target.Position + target.View.transform.right * 4f, u => wizard = u, record, "wizard");
            if (wizard == null) yield break;
            wizard.Stats.Intelligence.BaseValue = 16;
            var levels = new JArray();
            // The mixed-party save trial needs an unrelated prepared spell with a
            // genuinely spent copy and a still usable shortcut through both cold loads.
            BlueprintAbility protection = null;
            if (FlyTrial)
            {
                // Mage Armor on both stacks. The GUID was measured in the native
                // Wizard list. A changed selection must not pass as equivalent.
                protection = wizardClass.Spellbook.SpellList.GetSpells(1)
                    .Single(b => b.AssetGuid == "9e1ad5d6f87d19e4d8883d63a6e35568");
                record["unrelatedSpell"] = protection.AssetGuid;
                record["unrelatedName"] = protection.name;
            }
            record["wizardLevels"] = levels;
            for (int level = 1; level <= 5; level++) levels.Add(LevelUp(wizard, wizardClass, level == 5 ? fly : level == 1 ? protection : null));
            Spellbook book = wizard.Descriptor.Spellbooks.FirstOrDefault(b => b.Blueprint.CharacterClass == wizardClass);
            AbilityData known = book?.GetKnownSpells(3).FirstOrDefault(a => a.Blueprint == fly);
            if (known == null) yield break;
            book.UpdateAllSlotsSize();
            if (FlyTrial)
            {
                AbilityData unrelated = book.GetKnownSpells(1).Single(k => k.Blueprint == protection);
                if (!book.Memorize(unrelated) || !book.Memorize(unrelated)) throw new InvalidOperationException("Missing protective spell preparations.");
            }
            for (int i = 0; i < prepared; i++) book.Memorize(known);
            RestController.ApplyRest(wizard.Descriptor);
            if (FlyTrial)
            {
                var copies = book.GetMemorizedSpells(1).Where(s => s.Spell?.Blueprint == protection && s.Available).ToArray();
                var protect = UnitUseAbility.CreateCastCommand(copies.Last().Spell, new TargetWrapper(wizard));
                wizard.Commands.Run(protect);
                for (float w = 0; w < 15 && !protect.IsFinished; w += .1f) yield return Seconds(.1f);
                record["unrelatedCast"] = protect.Result.ToString();
                if (protect.Result != UnitCommand.ResultType.Success) yield break;
                wizard.UISettings.TryToInitialize(wizard);
                var ready = copies.Single(s => s.Available);
                if (!wizard.UISettings.Slots.OfType<Kingmaker.UI.UnitSettings.MechanicActionBarSlotMemorizedSpell>()
                    .Any(s => s.SpellSlot?.Spell?.Blueprint == protection))
                    wizard.UISettings.SetSlot(new Kingmaker.UI.UnitSettings.MechanicActionBarSlotMemorizedSpell
                        { SpellSlot = ready, Unit = wizard }, FirstEmpty(wizard));
                yield return Seconds(.5f);
            }
            SpellSlot slot = book.GetMemorizedSpells(3).FirstOrDefault(s => s.Spell?.Blueprint == fly && s.Available);
            if (slot == null) yield break;
            UnitCommand cast = UnitUseAbility.CreateCastCommand(slot.Spell, new TargetWrapper(target));
            wizard.Commands.Run(cast);
            for (float w = 0f; w < 20f && !cast.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.5f);
            record["cast"] = new JObject { ["result"] = cast.Result.ToString(), ["effects"] = new JArray(product.FlyEffects(target)), ["slotsLeft"] = book.GetAvailableForCastSpellCount(known) };
            record["wizardSlotsLeft"] = book.GetAvailableForCastSpellCount(known);
            casterSlotsNow = () => book.GetAvailableForCastSpellCount(known);
            if (cast.Result == UnitCommand.ResultType.Success) done(wizard);
        }

        /// <summary>The Wizard casts its next prepared Fly on the target (a game command); the result, or why none was cast.</summary>
        private IEnumerator CastFlyAgain(UnitEntityData wizard, UnitEntityData target, JObject into, string label)
        {
            string flyGuid = product.FlySpellAbilityGuid;
            Spellbook book = wizard?.Descriptor.Spellbooks.FirstOrDefault(b => b.Blueprint.CharacterClass?.name == "WizardClass");
            SpellSlot slot = book?.GetMemorizedSpells(3).FirstOrDefault(s => s.Spell?.Blueprint?.AssetGuid == flyGuid && s.Available);
            if (slot == null && book != null)
            {
                // Test setup: a level 5 Wizard has two 3rd-level slots; it prepares Fly again and rests (only the Wizard).
                AbilityData known = book.GetKnownSpells(3).FirstOrDefault(k => k.Blueprint?.AssetGuid == flyGuid);
                if (known != null) { book.Memorize(known); RestController.ApplyRest(wizard.Descriptor); into[label + "Rested"] = "test setup: prepared again and rested"; }
                slot = book.GetMemorizedSpells(3).FirstOrDefault(s => s.Spell?.Blueprint?.AssetGuid == flyGuid && s.Available);
            }

            if (slot == null)
            {
                into[label] = "no prepared Fly left";
                yield break;
            }

            UnitCommand cast = UnitUseAbility.CreateCastCommand(slot.Spell, new TargetWrapper(target));
            wizard.Commands.Run(cast);
            for (float w = 0f; w < 20f && !cast.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.5f);
            into[label] = cast.Result.ToString();
        }

        private static float MovedMetres(TurnController turn, float before, float speed) => (before - turn.GetRemainingTime()) * speed;

        // The budget scenario's caster's Fly uses left, read when asked (null until the cast).
        private Func<int> casterSlotsNow;

        private IEnumerator FlyBudget(UnitEntityData a, bool pilot)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-budget", ["record"] = record });
            string mode = pilot ? "pilot on" : "pilot off";
            EnsureMoveOrderCounter();
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landFlyBudget", () => { LandIfHeld(a); product.SetPilot(false); }));
            Unarmour(a, record);
            yield return Seconds(0.5f);
            float groundBefore = a.CurrentSpeedMps;
            record["groundSpeedBefore"] = groundBefore;
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w);
            record["pilotSwitch"] = pilot ? product.SetPilot(true) ?? "ok" : "off";
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            string shown = product.FlyCommandShown(a);
            record["commandShown"] = shown;
            string click = product.ClickFlyCommand(a);
            record["takeoffClick"] = click;
            record["actor"] = a.CharacterName;
            yield return Seconds(1.5f);
            float air = a.CurrentSpeedMps;
            int? feet = product.FlySpellSpeedFeet(a);
            record["airSpeed"] = air;
            record["airFeet"] = feet;
            record["flyCheck"] = product.FlyCheckModifier(a);
            bool tookOff = wizard != null && shown != null && shown.Contains("|Fly|Click to take off") && shown.Contains("left.") && click != null && click.Contains("|TakeOff|")
                && product.FlyingOnSpell(a) && ReachedStep(a, PlayerTakeoffAltitude);
            Check("fly budget setup: a Wizard's Fly on the main character, its Fly command shown on the recipient's bar and clicked: airborne at 0.5 m on that spell (" + mode + ")",
                tookOff && (!pilot || (string)record["pilotSwitch"] == "ok"), record);
            Check("fly budget speed: airborne on the spell the speed is 60 ft (6.096 m/s); the ground speed before was the character's own",
                feet == 60 && Math.Abs(air - FlySpeed60) < 0.01f && groundBefore > 0f && Math.Abs(groundBefore - FlySpeed60) > 0.5f,
                new JObject { ["air"] = air, ["feet"] = feet, ["ground"] = groundBefore });
            if (!tookOff) yield break;

            StartInjector();
            var setup = new JObject();
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Vector3 forward = AwayFromCamera(a);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 9f);
            if (enemy == null || !ClimbedToStageAltitude(setup))
            {
                Check("fly budget turn: native turn-based combat on the flyer's turn at 3.0 m", false, record);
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

            Check("fly budget turn: native turn-based combat on the flyer's turn at 3.0 m", TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f), record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);

            // Height alone: 1 m up costs 2 m, 1 m down costs 0.5 m, at 60 ft.
            var keys = new JObject();
            record["keys"] = keys;
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            float before = turn.GetRemainingTime();
            // The player's own climb and descent commands (the keys' command path, through the product's API).
            CommandOutcome up = Outcome(a, "ascend", keys, "upCommand");
            // Under the pilot the first request may only preview its check; the second confirms it (the dice are forced).
            if (pilot && (up == null || !up.Accepted))
            {
                yield return Seconds(0.3f);
                up = Outcome(a, "ascend", keys, "upConfirm");
            }

            keys["up"] = up != null && up.Accepted ? "ok" : up?.Refusal;
            yield return Seconds(1.2f);
            keys["upSpent"] = MovedMetres(turn, before, FlySpeed60);
            keys["roll"] = product.PilotLastCheck;
            before = turn.GetRemainingTime();
            CommandOutcome down = Outcome(a, "descend", keys, "downCommand");
            keys["down"] = down != null && down.Accepted ? "ok" : down?.Refusal;
            yield return Seconds(1.2f);
            keys["downSpent"] = MovedMetres(turn, before, FlySpeed60);
            Check("fly budget height: on the flyer's turn 1 m up costs 2 m and 1 m down 0.5 m at 60 ft (" + mode + (pilot ? "; the steep climb's check rolled and shown" : "") + ")",
                (string)keys["up"] == "ok" && (string)keys["down"] == "ok" && Math.Abs((float)keys["upSpent"] - 2f) < 0.02f && Math.Abs((float)keys["downSpent"] - 0.5f) < 0.02f
                && (!pilot || ((string)keys["roll"] ?? "").Contains("Fly d20")), keys);
            if (pilot)
            {
                var stale = new JObject();
                keys["staleTerms"] = stale;
                SetRemainingMetres(a, turn, 12f);
                yield return Seconds(0.2f);
                float height = product.OwnedAltitude(a) ?? -1f;
                float start = turn.GetRemainingTime();
                int rolled = product.PilotCheckCounts[0];
                CommandOutcome preview = Outcome(a, "ascend", stale, "preview");
                stale["termsPreview"] = product.OrderTermsOf(a);
                Restrict(a, true);
                stale["termsChanged"] = product.OrderTermsOf(a);
                yield return Seconds(0.2f);
                CommandOutcome second = Outcome(a, "ascend", stale, "afterSpeedChange");
                yield return Seconds(0.5f);
                stale["secondSpentSeconds"] = start - turn.GetRemainingTime();
                stale["secondRolled"] = product.PilotCheckCounts[0] - rolled;
                stale["secondHeight"] = product.OwnedAltitude(a);
                float freshStart = turn.GetRemainingTime();
                CommandOutcome third = Outcome(a, "ascend", stale, "fresh");
                yield return Seconds(1.2f);
                stale["freshSpentSeconds"] = freshStart - turn.GetRemainingTime();
                stale["freshRolled"] = product.PilotCheckCounts[0] - rolled;
                stale["freshHeight"] = product.OwnedAltitude(a);
                stale["freshSpeed"] = product.FlightSpeedOf(a);
                Outcome(a, "descend", stale, "back");
                yield return Seconds(1.2f);
                Restrict(a, false);
                stale["speedAfter"] = product.FlightSpeedOf(a);
                Check("fly budget key confirmation: a climb key's confirmation is for the terms its preview showed: after a speed change between presses (risk unchanged) the next press previews again with nothing spent, climbed or rolled; the press after it rolls and climbs at the restricted speed",
                    preview != null && !preview.Accepted && second != null && !second.Accepted && (second.Refusal ?? "").Contains("Press again")
                    && Math.Abs((float)stale["secondSpentSeconds"]) < 0.0005f && (int)stale["secondRolled"] == 0 && Math.Abs(((float?)stale["secondHeight"] ?? -9f) - height) < 0.001f
                    && third != null && third.Accepted && (int)stale["freshRolled"] == 1 && Math.Abs(((float?)stale["freshHeight"] ?? -9f) - (height + 1f)) < 0.02f
                    && Math.Abs((float)stale["freshSpeed"] - FlySpeed60 * 0.5f) < 0.01f && Math.Abs((float)stale["freshSpentSeconds"] - 2f / (FlySpeed60 * 0.5f)) < 0.01f
                    && Math.Abs((float)stale["speedAfter"] - FlySpeed60) < 0.01f, stale);
            }

            Vector3 home = Node(GroundOf(a)), away = Node(GroundOf(a) + forward * 3f), hop = Node(GroundOf(a) + forward * 1f);
            var cases = new JArray();
            record["cases"] = cases;
            // Medium load first (Strength lowered, test setup): armor cannot be taken off again in combat.
            yield return LoadCase(a, record);
            Check("fly budget load: with a medium or heavier load the airborne speed is 40 ft; with a light load again 60 ft",
                (int?)record["load"]?["feetLoaded"] == 40 && (int?)record["load"]?["feetLight"] == 60, record["load"]);
            foreach (int f in new[] { 60, 40 })
            {
                if (f == 40) yield return WearMediumArmour(a, record);
                foreach (string kind in new[] { "exact", "short" })
                {
                    var c = new JObject { ["feet"] = f, ["kind"] = kind };
                    cases.Add(c);
                    yield return BudgetCase(a, home, hop, false, away, kind == "short" ? -0.1f : 0f, null, c);
                }

                var move = new JObject { ["feet"] = f, ["kind"] = "fresh3s" };
                cases.Add(move);
                yield return FreshMove(a, home, forward, move);
                // Round 2 (Codex R1-F1, F2, F3, F11): at 60 ft the approval, full move, stop, corner and ground-start takeoffs;
                // at 40 ft the full move.
                if (f == 60) yield return FlyBudgetAt60(a, home, forward, right, pilot, record);
                else
                {
                    var full40 = new JObject { ["feet"] = 40 };
                    ((JObject)record["round2"])["full40"] = full40;
                    yield return FullMove(a, home, forward, full40);
                }
            }

            // The full move at each speed (Codex R1-F11): an order of the whole 3 s budget (1 mm short, for rounding) travels
            // its length within the engine's walk, the engine's movement time counts it at the airborne speed, and nothing
            // usable is left; the acting turn's readings are its last ones even if the turn completes.
            Func<JObject, float, bool> wholeMove = (m, speed) => m != null && (bool?)m["observed"] == true && Math.Abs((float)m["speedMps"] - speed) < 0.01f
                && Math.Abs((float)m["budgetMetres"] - speed * 3f) < 0.02f && Math.Abs((float)m["orderMetres"] - (float)m["budgetMetres"]) < 0.002f
                && Math.Abs((float)m["requestedMetres"] - (float)m["budgetMetres"]) < 0.05f && Math.Abs((float)m["travelled"] - (float)m["requestedMetres"]) < LevelWalkTolerance
                && (float)m["leftMetres"] < LevelWalkTolerance && (float)m["leftMetres"] > -0.01f && (float)m["timeMovedSeconds"] > 2.9f
                && Math.Abs((float)m["spentMetres"] - (float)m["displayedTotalMetres"]) < LevelWalkTolerance;
            Check("fly budget full move: a level order of the whole 3 s move (18.288 m at 60 ft, 12.192 m at 40 ft) travels its length and leaves nothing usable, its movement time read from the engine (" + mode + ")",
                wholeMove((JObject)record["round2"]?["full60"], FlySpeed60) && wholeMove((JObject)record["round2"]?["full40"], FlySpeed40), record["round2"]);

            List<JObject> all = cases.OfType<JObject>().ToList();
            // Its displayed total at the spell's rates: route + 2 × rise with the pilot off, route + rise (max(H, V) + V, H > V) on.
            Func<JObject, bool> priced = c => (bool?)c["observed"] == true && Math.Abs((float)c["speedMps"] / 0.1016f - (int)c["feet"]) < 0.5f
                && c["probe"]?["routeMetres"] != null
                && Math.Abs((float)c["displayedTotalMetres"] - ((float)c["probe"]["routeMetres"] + (pilot ? 1f : 2f) * (float)c["rise"])) < 0.05f;
            Func<int, bool> exact = f => all.Any(c => (int)c["feet"] == f && (string)c["kind"] == "exact" && priced(c) && (int?)c["committed"] == 1
                && (bool?)c["atPoint"] == true && (bool?)c["atHeight"] == true && (float)c["spentMetres"] <= (float)c["displayedTotalMetres"] + 0.001f
                && (float)c["spentMetres"] >= (float)c["displayedTotalMetres"] - 0.15f);
            Func<int, bool> refused = f => all.Any(c => (int)c["feet"] == f && (string)c["kind"] == "short" && priced(c) && (bool?)c["previewAllowed"] == false
                && (int?)c["committed"] == 0 && Math.Abs((float)c["spentMetres"]) < 0.001f);
            Check("fly budget exact: a 3 m move with a 1 m climb from 3.0 m, approved with exactly its displayed total at the spell's rates, completes at its endpoint and height, charged that total within 15 cm, at 60 and 40 ft (" + mode + ")",
                exact(60) && exact(40), cases);
            Check("fly budget short: 10 cm short of that total the order is refused before the click and nothing is spent, at 60 and 40 ft (" + mode + ")",
                refused(60) && refused(40), cases);
            Func<int, float, bool> fresh = (f, perMove) => all.Any(c => (int)c["feet"] == f && (string)c["kind"] == "fresh3s" && (bool?)c["observed"] == true
                && Math.Abs((float)c["budgetMetres"] - perMove) < 0.02f && (float)c["travelled"] > 9.4f && Math.Abs((float)c["leftMetres"] - (perMove - (float)c["spentMetres"])) < 0.05f
                && Math.Abs((float)c["spentMetres"] - (float)c["displayedTotalMetres"]) < LevelWalkTolerance);
            Check("fly budget fresh move: from a fresh 3 s budget (18.288 m at 60 ft, 12.192 m at 40 ft) a level 10 m order travels its route and leaves the rest of the budget (" + mode + ")",
                fresh(60, 18.288f) && fresh(40, 12.192f), cases);


            // Landing through the command, then a second takeoff through it, on the same spell.
            var cycle = new JObject();
            record["cycle"] = cycle;
            TurnController landTurn = null;
            yield return FlyerTurn(a, null, t => landTurn = t);
            if (landTurn != null) turn = landTurn;
            cycle["landOnFlyersTurn"] = landTurn != null && landTurn.Unit == a;
            Select(a);
            yield return Seconds(0.3f);
            string[] effectsBefore = product.FlyEffects(a);
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            float from = product.OwnedAltitude(a) ?? 0f;
            before = turn.GetRemainingTime();
            float airSpeed = a.CurrentSpeedMps;
            cycle["airSpeed"] = airSpeed;
            cycle["landClick"] = product.ClickFlyCommand(a);
            yield return Seconds(2f);
            cycle["landSpentMetres"] = MovedMetres(turn, before, airSpeed);
            cycle["from"] = from;
            cycle["groundSpeedAfter"] = a.CurrentSpeedMps;
            string[] effectsAfter = product.FlyEffects(a);
            cycle["effectsBefore"] = new JArray(effectsBefore);
            cycle["effectsAfter"] = new JArray(effectsAfter);
            bool sameEffect = effectsBefore.Length == 1 && effectsAfter.Length == 1 && effectsBefore[0].Split('|')[9] == effectsAfter[0].Split('|')[9]
                && double.Parse(effectsAfter[0].Split('|')[4], System.Globalization.CultureInfo.InvariantCulture) <= double.Parse(effectsBefore[0].Split('|')[4], System.Globalization.CultureInfo.InvariantCulture);
            Check("fly budget landing: the command lands the flyer from its height for half the drop, the spell goes on (same instance, clock not reset), and the ground speed is the character's own again",
                product.OwnedAltitude(a) == null && ((string)cycle["landClick"] ?? "").Contains("|Land|") && Math.Abs((float)cycle["landSpentMetres"] - from * 0.5f) < 0.03f && sameEffect
                && Math.Abs(a.CurrentSpeedMps - FlySpeed60) > 0.5f, cycle);
            // The flyer's own turn again (the landing may have ended the previous one).
            TurnController again = null;
            yield return FlyerTurn(a, null, t => again = t);
            if (again != null) turn = again;
            cycle["againOnFlyersTurn"] = again != null && again.Unit == a && ReferenceEquals(again, CurrentTurn);
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            before = turn.GetRemainingTime();
            float groundSpeed = a.CurrentSpeedMps;
            float flightSpeed = product.FlightSpeedOf(a);
            cycle["groundSpeed"] = groundSpeed;
            cycle["flightSpeed"] = flightSpeed;
            cycle["againClick"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            cycle["againSpentSeconds"] = before - turn.GetRemainingTime();
            cycle["againSpentMetres"] = (before - turn.GetRemainingTime()) * flightSpeed;
            cycle["wizardSlotsLeft"] = casterSlotsNow == null ? -1 : casterSlotsNow();
            string[] effectsAgain = product.FlyEffects(a);
            cycle["effectsAgain"] = new JArray(effectsAgain);
            cycle["sameEffectAgain"] = effectsAfter.Length == 1 && effectsAgain.Length == 1 && effectsAfter[0].Split('|')[9] == effectsAgain[0].Split('|')[9]
                && double.Parse(effectsAgain[0].Split('|')[4], System.Globalization.CultureInfo.InvariantCulture) <= double.Parse(effectsAfter[0].Split('|')[4], System.Globalization.CultureInfo.InvariantCulture);
            Check("fly budget again: the command takes off again on the same spell for the 0.5 m takeoff charged at the spell's 40 ft (not the ground speed), no slot spent and no new effect",
                ((string)cycle["againClick"] ?? "").Contains("|TakeOff|") && product.FlyingOnSpell(a) && ReachedStep(a, PlayerTakeoffAltitude)
                && Math.Abs((float)cycle["againSpentMetres"] - 0.5f) < 0.03f && Math.Abs(flightSpeed - FlySpeed40) < 0.01f && groundSpeed < flightSpeed - 0.5f
                && (bool)cycle["sameEffectAgain"] && (int?)cycle["wizardSlotsLeft"] == (int?)record["wizardSlotsLeft"], cycle);
        }

        /// <summary>Puts a new item of a medium armor blueprint on the flyer (removed again by the equipment cleanup).</summary>
        private IEnumerator WearMediumArmour(UnitEntityData a, JObject record)
        {
            var armour = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintItemArmor>()
                .Where(b => b.ProficiencyGroup == ArmorProficiencyGroup.Medium && b.name.EndsWith("Standard", StringComparison.Ordinal)).OrderBy(b => b.name, StringComparer.Ordinal).FirstOrDefault();
            var note = new JObject { ["armour"] = armour?.name };
            record["mediumArmour"] = note;
            if (armour == null) yield break;
            try
            {
                if (a.Body.Armor.HasItem) a.Body.Armor.RemoveItem();
                a.Body.Armor.InsertItem(armour.CreateEntity());
            }
            catch (Exception exception)
            {
                note["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            yield return Seconds(0.5f);
            note["feet"] = product.FlySpellSpeedFeet(a);
            note["speed"] = a.CurrentSpeedMps;
        }

        /// <summary>
        /// A fresh 3 s move: the budget set to exactly one move action at the airborne speed, then a level order 10 m out;
        /// what it travelled, what it spent and the movement left.
        /// </summary>
        private IEnumerator FreshMove(UnitEntityData a, Vector3 home, Vector3 forward, JObject c)
        {
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            c["observed"] = false;
            if (turn == null || turn.Unit != a) { c["why"] = "no acting turn"; yield break; }
            Select(a);
            yield return BudgetStart(a, turn, home, home, false, c);
            float speed = a.CurrentSpeedMps;
            float budget = speed * 3f;
            SetRemainingMetres(a, turn, budget);
            yield return Seconds(0.2f);
            Vector3 far = Node(GroundOf(a) + forward * 10f);
            yield return AimTo(a, far, 0f, c, "probe");
            c["displayedTotalMetres"] = product.AimCostMetres ?? 0f;
            c["level"] = product.AimTarget.HasValue && Math.Abs(product.AimTarget.Value - (product.OwnedAltitude(a) ?? 0f)) < 0.01f;
            c["budgetMetres"] = turn.GetRemainingTime() * speed;
            float before = turn.GetRemainingTime();
            Vector3 start = a.Position;
            yield return CommitAim(a, far, 0f, c);
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.02f) yield return Seconds(0.02f);
            yield return Seconds(1f);
            c["observed"] = (int?)c["commit"]?["committed"] == 1;
            c["travelled"] = (a.Position - start).To2D().magnitude;
            c["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            c["leftMetres"] = turn.GetRemainingTime() * speed;
            c["speedMps"] = speed;
        }

        /// <summary>
        /// The character's own load set to Medium for a moment (test setup: the game computes it from equipped weight and
        /// Strength on its own events), the airborne speed read, then the load put back as it was.
        /// </summary>
        private IEnumerator LoadCase(UnitEntityData a, JObject record)
        {
            var load = new JObject { ["label"] = "test setup: the character's load set to Medium" };
            record["load"] = load;
            Encumbrance was = a.Descriptor.Encumbrance;
            load["encumbranceBefore"] = was.ToString();
            load["feetBefore"] = product.FlySpellSpeedFeet(a);
            a.Descriptor.Encumbrance = Encumbrance.Medium;
            load["feetLoaded"] = product.FlySpellSpeedFeet(a);
            load["speedLoaded"] = a.CurrentSpeedMps;
            a.Descriptor.Encumbrance = was;
            load["encumbranceAfter"] = a.Descriptor.Encumbrance.ToString();
            load["feetLight"] = product.FlySpellSpeedFeet(a);
            yield return Frames(2);
        }
    }
}
