using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// FINAL K3, `s19-practice-open`: the owner's guarded combat practice on the disposable fixture. The harness sets up Sprint 19's
    /// fight at its qualified site (the flyer's own first turn, Acid Splash as its auto-use ability, default controls, the pilot off,
    /// three opponents) and then only times the session: the owner plays with the game's own mouse, keys or controller for five
    /// minutes. The opponents fight on their own AI (their hit points raised, as the lab's fights do). A successful receipt certifies
    /// the setup, the timer and a calm end (nothing moving, no aim or gamepad mode open), never the owner's input or judgement.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float CombatPracticeSeconds = 300f;

        private IEnumerator CombatPractice(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject
            {
                ["input"] = "the owner's own mouse, keys or controller; the harness sets up the fight, times the session and cleans up",
                ["hardwareAssessed"] = false,
            };
            stages.Add(new JObject { ["label"] = "practice19", ["record"] = record });
            combatBearings.Clear();
            combatHome = null;
            CombatFight fight = null;
            yield return CombatOpening(a, b, record, "practice", true, f => fight = f);
            if (fight == null) yield break;
            var clock = UnityEngine.Object.FindObjectOfType<HarnessHost>().gameObject.AddComponent<PracticeClock>();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("end owner combat session", () => UnityEngine.Object.Destroy(clock)));
            // The opponents fight on their own AI for the session (the lab's cells hold the melee kobolds' AI off).
            foreach (var foe in new[] { fight.Enemy, fight.Second, fight.Third }.Where(u => u != null)) foe.IsBrainActive = true;
            // As the movement practice does, an actual source-bound launch and landing before control is offered (the source
            // watch requires a bound takeoff; k3 20261231T012119Z had none). On the flyer's own turn they cost about 1 m of its
            // movement, recorded before and after.
            float before = CurrentTurn == null ? 0f : CurrentTurn.GetRemainingTime() * a.CurrentSpeedMps;
            var up = Outcome(a, "ascend");
            yield return Frames(2);
            yield return Until(3f, () => ReachedStep(a, 0.5f));
            bool bound = up.Accepted && ReachedStep(a, 0.5f);
            var land = Outcome(a, "land");
            yield return Frames(2);
            yield return Until(3f, () => LandedState(a));
            float after = CurrentTurn == null ? 0f : CurrentTurn.GetRemainingTime() * a.CurrentSpeedMps;
            bool ready = bound && land.Accepted && LandedState(a) && CurrentTurn?.Unit == a && a.HasStandardAction() && after > 7f
                && product.Active && !product.PilotEnabled && !product.DestinationControls;
            Check("practice combat: ready", ready, new JObject
            {
                ["turnUnit"] = CurrentTurn?.Unit?.CharacterName, ["pilot"] = product.PilotEnabled, ["destinations"] = product.DestinationControls,
                ["boundLaunch"] = bound, ["landed"] = LandedState(a), ["movementBefore"] = Math.Round(before, 2), ["movementAfter"] = Math.Round(after, 2),
                ["standard"] = a.HasStandardAction(), ["hardwareAssessed"] = false,
            });
            if (!ready) { clock.Place = "Setup incomplete"; yield break; }
            var area = Game.Instance.CurrentlyLoadedArea;
            clock.Until = Time.realtimeSinceStartup + CombatPracticeSeconds;
            clock.Draws = 0;
            clock.Place = "Turn-based fight   /   Default controls";
            yield return Frames(5);
            evidence.Shot("practice-combat");
            while (Time.realtimeSinceStartup < clock.Until && Game.Instance.CurrentlyLoadedArea == area)
                yield return null;
            float grace = Time.realtimeSinceStartup + 45f;
            bool Calm() => Game.Instance.CurrentlyLoadedArea == area && a.View != null && !a.View.MovementAgent.IsReallyMoving
                && !product.AimCapturing && !product.GamepadModeOpen;
            while (Time.realtimeSinceStartup < grace && !Calm()) yield return null;
            record["end"] = new JObject
            {
                ["airborne"] = product.OwnedAltitude(a).HasValue, ["inCombat"] = Game.Instance.Player.IsInCombat, ["casts"] = fight.Counter?.Casts,
                ["draws"] = clock.Draws, ["sameArea"] = Game.Instance.CurrentlyLoadedArea == area,
            };
            bool calm = Calm() && clock.Draws > 0;
            Check("practice combat: clear", calm, record["end"]);
            if (calm) clock.Place = null;
            evidence.WriteJson("practice19", record);
        }
    }
}
