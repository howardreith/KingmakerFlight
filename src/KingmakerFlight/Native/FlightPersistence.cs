using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.View;
using Kingmaker.Visual.LocalMap;
using KingmakerFlight.Core;
using Newtonsoft.Json;
using UnityEngine;

namespace KingmakerFlight.Native
{
    internal static class FlightPersistence
    {
        private static readonly Type Zip = typeof(SaveInfo).Assembly.GetType("Kingmaker.EntitySystem.Persistence.ZipSaver");
        private static readonly ConditionalWeakTable<ISaver, ArchiveSnapshot> jobs = new ConditionalWeakTable<ISaver, ArchiveSnapshot>();
        private static readonly List<MethodInfo> hooks = new List<MethodInfo>();
        private static volatile ArchiveSnapshot writing;
        private static volatile ResumeLoad loading;
        private static HarmonyInstance patches;
        internal static bool Ready { get; private set; }

        internal static void Install(string id)
        {
            try
            {
                patches = HarmonyInstance.Create(id + ".persistence");
                Patch(typeof(SaveManager).GetMethod("SerializeAndSaveThread", BindingFlags.Instance | BindingFlags.NonPublic), nameof(Finished), true);
                Patch(typeof(SaveManager).GetMethod("SaveRoutine"), nameof(Preflight));
                Patch(typeof(SaveManager).GetMethod("PrepareSave"), nameof(Prepared), true);
                Patch(Zip.GetMethod("SaveJson"), nameof(Header));
                Patch(Zip.GetMethod("CopyFromStash"), nameof(Copy));
                Patch(Zip.GetMethod("Save"), nameof(Seal));
                Patch(typeof(ThreadedGameLoader).GetMethod("Start"), nameof(Loading));
                Patch(typeof(JsonSerializer).GetMethod("Create", new[] { typeof(JsonSerializerSettings) }), nameof(Serializer), true);
                Ready = true;
                Main.Log("Flight snapshot hooks ready.");
            }
            catch (Exception ex)
            {
                Main.Log("Land before saving. Flight snapshot hooks unavailable. " + ex);
                Remove();
            }
        }

        private static void Patch(MethodInfo method, string name, bool after = false)
        {
            var patch = new HarmonyMethod(typeof(FlightPersistence).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
            hooks.Add(method);
            patches.Patch(method, after ? null : patch, after ? patch : null, null);
            var info = patches.GetPatchInfo(method);
            if (!(after ? info.Postfixes : info.Prefixes).Any(p => p.owner == patches.Id)) throw new MissingMethodException(name);
        }

        internal static bool Remove()
        {
            Cancel();
            Ready = false;
            if (writing != null) return false;
            try
            {
                foreach (var method in hooks.Where(m => m != null))
                {
                    patches.Unpatch(method, HarmonyPatchType.All, patches.Id);
                    var info = patches.GetPatchInfo(method);
                    if (info != null && info.Prefixes.Concat(info.Postfixes).Any(p => p.owner == patches.Id)) return false;
                }
                hooks.Clear();
                return true;
            }
            catch (Exception) { return false; }
        }

        internal static bool IsCurrent(ResumeLoad candidate) => loading == candidate && FlightApi.Active;
        internal static void Cancel() => loading = null;
        internal static void CheckTimeout()
        {
            var pending = loading;
            if (pending == null || Time.realtimeSinceStartup - pending.Started < 180f) return;
            Cancel();
            Decline("Timed out waiting for the area.");
        }
        internal static void Observe(UnitEntityData unit, float value) => loading?.Observe(unit, value);

        // For manual requests, refuse before PrepareSave can replace an existing
        // slot. Never turn a native save prohibition into an allowed request.
        private static bool Preflight(SaveManager __instance, SaveInfo saveInfo, ref IEnumerator<object> __result)
        {
            if (!Ready || !FlightApi.Active || saveInfo == null || saveInfo.Type == SaveInfo.SaveType.Auto ||
                saveInfo.Type == SaveInfo.SaveType.ForImport || !__instance.IsSaveAllowed()) return true;
            try
            {
                if (loading != null) throw new InvalidOperationException("Wait for loading to finish.");
                if (FlightApi.OwnedCount == 0) return true;
                Capture(new ArchiveSnapshot());
                return true;
            }
            catch (Exception e)
            {
                FlightInput.ShowMessage("Flight could not save here. Stop on clear ground and land before saving.");
                Main.Log("Flight save declined. " + e.Message);
                __result = Enumerable.Empty<object>().GetEnumerator();
                return false;
            }
        }

        private static void Prepared(SaveInfo save)
        {
            if (!Ready || !FlightApi.Active || save?.Saver == null || save.Type == SaveInfo.SaveType.ForImport) return;
            jobs.Add(save.Saver, new ArchiveSnapshot());
        }

        // After any screenshot delay and immediately before PreSave/TurnOff.
        private static void Header(ISaver __instance, string name, string json)
        {
            if (name != "header" || !jobs.TryGetValue(__instance, out var job)) return;
            if (FlightApi.OwnedCount == 0) { jobs.Remove(__instance); return; }
            try
            {
                job.Header = FlightSnapshot.HeaderDigest(json);
                Capture(job);
                writing = job;
            }
            catch (Exception error)
            {
                job.Error = "Unsafe flight snapshot. " + error.Message;
                Main.Log(job.Error);
            }
        }

        private static void Capture(ArchiveSnapshot job)
        {
            if (Game.Instance.Player.IsInCombat || FlightAim.LegCount != 0 || FlightAim.UnfinishedMoves != 0)
                throw new InvalidOperationException("Stop travelling before saving.");
            job.Party = Game.Instance.Player.CrossSceneState;
            foreach (FlightRecord f in FlightApi.Controller.Owned)
            {
                var body = (UnitFlightBody)f.Body;
                var unit = body.Unit;
                Buff buff = FlightSourceRegistry.BuffFor(f.Source);
                if (!FlightInput.PartyControllable(unit) || unit.View == null || unit.View.MovementAgent.IsReallyMoving
                    || !body.Support.HasValue || f.Baseline != 0 || f.PlacementPending || f.UnknownWrite.HasValue
                    || f.ForeignWriteSeen.HasValue || f.Releasing.HasValue || f.SourceLossLatched || f.Faulted
                    || !f.HoldsOurValue(body.NativeHeight) || body.NativeWriterActive || f.Charge != null
                    || buff == null || !FlightSourceRegistry.IsActive(unit, f.Source) || body.CheckLanding() != null)
                    throw new InvalidOperationException("Flight ownership or landing uncertain.");
                var row = Support(unit, body.Support.Value, f.Requested);
                row.Source = buff.Blueprint.AssetGuid;
                row.EndTicks = buff.EndTime.Ticks;
                job.Units.Add(new SavedFlyer { Row = row, Buff = buff, Carrier = body.NativeHeight });
            }
        }

        internal static FlightSnapshot Support(UnitEntityData unit, float y, float height)
        {
            Vector3 p = unit.Position;
            if (!FloorProbe.Low(p, y, out var hit) || hit.normal.y < .6f || Mathf.Abs(hit.point.y - y) > .05f)
                throw new InvalidDataException("Unverified supporting surface.");
            if (unit.View.CharacterAvatar == null || unit.Descriptor.State.IsDead || !unit.IsInGame)
                throw new InvalidDataException("Unsupported body.");
            foreach (var effect in Game.Instance.State.AreaEffects)
            {
                if (!GroundHazards.IsGroundHazard(effect.Blueprint?.AssetGuid)) continue;
                if (effect.Blueprint.Shape == Kingmaker.UnitLogic.Abilities.Blueprints.AreaEffectShape.AllArea ||
                    effect.View == null || effect.View.Shape == null || effect.View.Shape.Contains(hit.point, unit.View.Corpulence))
                    throw new InvalidDataException("Unsafe ground effect.");
            }

            var map = LocalMapArea.GetClosest(hit.point);
            var nav = ObstacleAnalyzer.GetNearestNode(hit.point);
            if (map?.AreaPart == null || nav.node == null || !nav.node.Walkable || (nav.clampedPosition - hit.point).magnitude > .05f
                || (unit.View.transform.position - p).magnitude > .05f || Mathf.Abs(p.y - hit.point.y - height) > .05f)
                throw new InvalidDataException("Ground position differs from the flight column.");
            return new FlightSnapshot
            {
                Unit = unit.UniqueId, Area = Game.Instance.CurrentlyLoadedArea.AssetGuid, Part = map.AreaPart.AssetGuid,
                Scene = map.gameObject.scene.name + "/" + hit.collider.gameObject.scene.name,
                Surface = hit.collider.gameObject.name, Radius = unit.Corpulence, X = p.x, Y = hit.point.y, Z = p.z, Height = height
            };
        }

        private static bool Copy(ISaver __instance, string fileName)
        {
            if (!jobs.TryGetValue(__instance, out var job)) return true;
            try { return job.Copy(__instance, fileName); }
            catch { End(__instance, job); throw; }
        }

        private static void Seal(ISaver __instance)
        {
            if (!jobs.TryGetValue(__instance, out var job)) return;
            try { job.Seal(__instance); }
            finally { End(__instance, job); }
        }

        // Success normally detached this job at Seal. If a worker failed
        // before Copy or Seal, drop only its resolver observation.
        private static void Finished(SaveInfo saveInfo)
        {
            if (saveInfo?.Saver != null && jobs.TryGetValue(saveInfo.Saver, out var job)) End(saveInfo.Saver, job);
        }

        private static void End(ISaver saver, ArchiveSnapshot job)
        {
            if (writing == job) writing = null;
            jobs.Remove(saver);
        }

        private static void Serializer(JsonSerializer __result)
        {
            var w = writing;
            var r = loading;
            if (w == null && r == null) return;
#pragma warning disable CS0618
            __result.ReferenceResolver = new PartyReferences(__result.ReferenceResolver, w, r);
#pragma warning restore CS0618
        }

        private static void Loading(ThreadedGameLoader __instance)
        {
            Cancel();
            if (!Ready || !FlightApi.Active) return;
            FlightInput.ClearFeedback();
            try
            {
                var save = (SaveInfo)typeof(ThreadedGameLoader).GetField("m_SaveInfo", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(__instance);
                using (ISaver source = save.Saver.Clone())
                {
                    if (!source.GetAllFiles().Contains(FlightSnapshot.Member)) return;
                    var rows = FlightSnapshot.Decode(source.ReadBytes(FlightSnapshot.Member),
                        FlightSnapshot.HeaderDigest(source.ReadJson("header")), FlightSnapshot.Digest(source.ReadJson("player")),
                        FlightSnapshot.Digest(source.ReadJson("party")), FlightApi.Controller.Limits);
                    loading = new ResumeLoad(rows);
                }
            }
            catch (Exception ex) { Decline("unreadable flight record. " + ex.Message); }
        }

        internal static void Decline(string reason)
        {
            Main.Log("Flight resume declined. " + reason);
            FlightInput.ShowMessage("Flight could not verify this saved flight. The game's position was kept.");
        }

        internal static void AreaReady()
        {
            ResumeLoad r = loading;
            if (r == null) return;
            try { r.Apply(); }
            catch (Exception ex) { Decline(ex.Message); }
            finally { if (r == loading) Cancel(); }
        }
    }
}
