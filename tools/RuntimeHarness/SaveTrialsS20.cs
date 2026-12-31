using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 20 (B4), `s20-save-walk-write` / `s20-save-walk-read`: a save on the grounded part of a passage walk. The writer flies
    /// one Wings flyer at the tavern's indoor limit (1.1 m) toward the back room along the doorway's jamb (s20-1 20261229T161412Z:
    /// no hover fits that path, so Flight lands it and the game's same walk goes on), and once it walks on the ground with nobody
    /// airborne while Flight still holds the walk for the passage, asks one manual save (Flight leaves a save with nobody airborne
    /// to the game; the archive must hold no Flight record). The reader is a fresh process that loads that save and must find the
    /// flyer grounded on the saved walk, with no command, cost, hold or tracked walk resuming, still for two seconds; then a new
    /// move and a takeoff are taken. The save boundary, slot and archive rules are SaveBoundary's and FlightSaveTrials.ps1's.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator S20WalkWriter()
        {
            var site = new JObject();
            trial["site"] = site;
            yield return VisitPoint(CeilingPoints.All.Single(p => p.Id == "TV5"), site);
            if (!(bool)site["loaded"]) throw new InvalidOperationException("Missing tavern.");
            // FINAL r2b (20261231T094224Z, 094330Z): after the tavern visit the party held the flyer alone, so the companion read at
            // load is no actor of this one-character trial; it is kept as read, with the party as it is now.
            var party = Game.Instance.Player.Party.Where(u => u != null).Select(u => u.UniqueId).ToArray();
            trial["partyAtWalk"] = new JArray(party.Cast<object>().ToArray());
            trial["companionInParty"] = party.Contains(second.UniqueId);
            if (!party.Contains(second.UniqueId) && trial["companion"] != null)
            {
                trial["companionAtLoad"] = trial["companion"];
                trial.Remove("companion");
            }
            ClearBystanders();
            Vector3 Floor(string id)
            {
                var point = CeilingPoints.All.Single(p => p.Id == id);
                var at = new Vector3(point.X, point.Y, point.Z);
                return Beneath(at, point.Y, out RaycastHit hit) ? hit.point : at;
            }
            Vector3 doorSide = Floor("TV5"), doorway = Floor("TV3"), backSide = Floor("TV6");
            Vector3 normal = backSide - doorSide;
            normal.y = 0f;
            normal.Normalize();
            // The s20-1 start: 2.2 m before the estimated doorway point, whose path runs along the jamb.
            Vector3 start = Node(doorway - normal * 2.2f), target = Node(backSide);
            product.SetPilot(false);
            bool destinations = product.DestinationControls;
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("restoreDestinations", () => product.SetDestinationControls(destinations)));
            product.SetDestinationControls(false);
            yield return S17Takeoff(start);
            yield return S17Climb(1.1f, "indoor");
            Focus(flyer);
            yield return Frames(6);
            var walk = new JObject { ["start"] = NativeProbe.V(start), ["target"] = NativeProbe.V(target), ["height"] = product.OwnedAltitude(flyer) };
            trial["walk"] = walk;
            int landings = (int?)product.Optional("NativePassageLandings") ?? 0, descents = (int?)product.Optional("NativePassageDescents") ?? 0;
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(target);
            var click = new JObject();
            walk["click"] = click;
            if (screen.z > 0f && Game.GetCamera().pixelRect.Contains(screen)) yield return PlayerClickAt(screen, .15f, click);
            else
            {
                click["offScreen"] = true;
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, target, 0, false, false);
            }
            yield return null;
            var move = flyer.Commands.Move;
            walk["move"] = CommandId(move);
            walk["player"] = move != null && move.CreatedByPlayer;
            // Grounded and walking on, still the same move, nobody airborne, Flight's hold for the passage present.
            float limit = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < limit && !(product.OwnedCount == 0 && flyer.View.MovementAgent.IsReallyMoving
                && ((int?)product.Optional("NativePassageLandings") ?? 0) > landings))
                yield return null;
            walk["landings"] = ((int?)product.Optional("NativePassageLandings") ?? 0) - landings;
            walk["descents"] = ((int?)product.Optional("NativePassageDescents") ?? 0) - descents;
            walk["decision"] = (string)product.Optional("LastNativePassage");
            walk["heldNow"] = (string)product.Optional("HeldPassagesNow");
            walk["sameMove"] = move != null && ReferenceEquals(move, flyer.Commands.Move) && !move.IsFinished;
            walk["moving"] = flyer.View.MovementAgent.IsReallyMoving;
            walk["owned"] = product.OwnedCount;
            walk["toTarget"] = (flyer.Position - target).To2D().magnitude;
            RequireSave("landed for the passage, walking on", (bool)walk["player"] && (int)walk["landings"] == 1 && (bool)walk["sameMove"] && (bool)walk["moving"]
                && product.OwnedCount == 0 && ((string)walk["heldNow"] ?? "").Contains((string)walk["move"]), walk);
            s17Height = 0f;
            trial["savedHeight"] = 0f;
        }

        private IEnumerator S20WalkAfterLoad()
        {
            // As in the writer: a companion outside the loaded party is no actor of this trial; it is kept as read.
            var party = Game.Instance.Player.Party.Where(u => u != null).Select(u => u.UniqueId).ToArray();
            trial["partyAtLoad"] = new JArray(party.Cast<object>().ToArray());
            trial["companionInParty"] = second != null && party.Contains(second.UniqueId);
            if (second != null && !party.Contains(second.UniqueId) && trial["companion"] != null)
            {
                trial["companionAtLoad"] = trial["companion"];
                trial.Remove("companion");
            }
            TrialUnpause();
            Select(flyer);
            Focus(flyer);
            yield return Frames(10);
            evidence.Shot("cold-before");
            var restored = new JObject
            {
                ["owned"] = product.OwnedAltitude(flyer), ["ownedCount"] = product.OwnedCount, ["inCombat"] = Game.Instance.Player.IsInCombat,
                ["legs"] = product.AimLegCount, ["moving"] = flyer.View.MovementAgent.IsReallyMoving,
                ["commands"] = new JArray(flyer.Commands.Raw.Where(c => c != null && !c.IsFinished).Select(c => c.GetType().Name).Cast<object>().ToArray()),
                ["heldNow"] = (string)product.Optional("HeldPassagesNow"), ["tracked"] = TrackedWalk(), ["orders"] = product.AimOrdersCommitted,
            };
            trial["restored"] = restored;
            RequireSave("restored grounded with nothing resuming", restored["owned"].Type == JTokenType.Null && product.OwnedCount == 0 && product.AimLegCount == 0
                && !(bool)restored["moving"] && ((JArray)restored["commands"]).Count == 0 && string.IsNullOrEmpty((string)restored["heldNow"])
                && (string)restored["tracked"] == "none" && !Game.Instance.Player.IsInCombat, restored);
            yield return Seconds(2f);
            var still = Snapshot(flyer, 0);
            trial["still"] = still;
            RequireSave("still after two seconds", (bool)still["ok"] && Unchanged((JObject)trial["first"], still), still);
            // A new move on the ground, away from the doorway, through the game's ground handler.
            Vector3 from = GroundOf(flyer);
            Vector3 to = Node(from + (from - Node(new Vector3(-19.5f, from.y, -5.5f))).normalized * 2f);
            var moved = new JObject { ["from"] = NativeProbe.V(from), ["to"] = NativeProbe.V(to) };
            trial["newMove"] = moved;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, to, 0, false, false);
            yield return WaitFor("the new move", 8, () => (GroundOf(flyer) - to).To2D().magnitude < .6f && !flyer.View.MovementAgent.IsReallyMoving);
            moved["moved"] = (GroundOf(flyer) - from).To2D().magnitude;
            moved["toTarget"] = (GroundOf(flyer) - to).To2D().magnitude;
            RequireSave("a new move after the load", (float)moved["moved"] >= 1.2f && (float)moved["toTarget"] < .6f && product.OwnedCount == 0, moved);
            var up = Outcome(flyer, "ascend", trial, "takeoff");
            yield return WaitFor("a takeoff after the load", 12, () => ReachedStep(flyer, .5f) && product.AimLegCount == 0);
            RequireSave("a takeoff after the load", up != null && up.Accepted && ReachedStep(flyer, .5f), trial["takeoff"]);
            var down = Outcome(flyer, "land", trial, "land");
            yield return WaitFor("landed again", 15, () => !product.OwnedAltitude(flyer).HasValue && !flyer.View.MovementAgent.IsReallyMoving);
        }
    }
}
