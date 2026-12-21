using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.View;
using Kingmaker.PubSubSystem;
using Kingmaker.UI;
using Kingmaker.Visual.LocalMap;
using KingmakerFlight.Core;
using Newtonsoft.Json;
using UnityEngine;

namespace KingmakerFlight.Native
{
    internal static class FlightPersistence
    {
        private static readonly Type Zip = typeof(SaveInfo).Assembly.GetType("Kingmaker.EntitySystem.Persistence.ZipSaver");
        private static readonly WriteOperations<ISaver, ArchiveSnapshot> jobs = new WriteOperations<ISaver, ArchiveSnapshot>();
        private static readonly List<MethodInfo> hooks = new List<MethodInfo>();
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

        // A headed save, even a grounded one, still needs its copy and seal.
        internal static bool Writing => !jobs.MayRemoveHooks(0);

        internal static bool Remove()
        {
            Cancel();
            if (!jobs.MayRemoveHooks(FlightApi.OwnedCount)) return false;
            Ready = false;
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
        private static bool notify;
        internal static void Cancel()
        {
            notify = false;
            loading = null;
        }

        private static readonly PendingNotice rejected = new PendingNotice();

        // Main thread only: each host tick, and unload before its teardown.
        internal static void ReportRejection()
        {
            string refusal = rejected.Take();
            if (refusal == null) return;
            Main.Log(refusal);
            FlightInput.ShowMessage("Flight couldn't complete this save. Stop, land on clear ground and save again.");
        }

        internal static void CheckTimeout()
        {
            ReportRejection();
            if (notify && FlightApi.Active && LoadingProcess.Instance != null &&
                !LoadingProcess.Instance.IsLoadingInProcess && !LoadingProcess.Instance.IsLoadingScreenActive)
            {
                notify = false;
                FlightInput.ShowMessage("Flight could not verify a saved flight. The game's position was kept.");
            }
            var pending = loading;
            if (pending == null || Time.realtimeSinceStartup - pending.Started < 180f) return;
            Cancel();
            Decline("Timed out waiting for the area.");
        }
        internal static void Observe(UnitEntityData unit, float value) => loading?.Observe(unit, value);

        // The game queues a before-exit save synchronously, then queues the
        // area unload separately. Reject an unsafe write while the original
        // slot is intact. Keep the transition and native prohibitions intact.
        private static bool Preflight(SaveManager __instance, SaveInfo saveInfo, ref IEnumerator<object> __result)
        {
            if (!Ready || saveInfo == null ||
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
                __result = Enumerable.Empty<object>().GetEnumerator();
                Main.Log("Flight save declined. " + e.Message);
                try
                {
                    EventBus.RaiseEvent<IWarningNotificationUIHandler>(h => h.HandleWarning(WarningNotificationType.SavingError));
                    FlightInput.ShowMessage(saveInfo.Type == SaveInfo.SaveType.Auto
                        ? "Flight could not autosave. Stop and land before saving."
                        : "Flight could not save here. Stop on clear ground and land before saving.");
                }
                catch (Exception notice) { Main.Log("Could not display save refusal. " + notice.Message); }
                return false;
            }
        }

        private static void Prepared(SaveInfo save)
        {
            if (!Ready || save?.Saver == null || save.Type == SaveInfo.SaveType.ForImport) return;
            jobs.Prepare(save.Saver, new ArchiveSnapshot());
        }

        // After any screenshot delay and immediately before PreSave/TurnOff.
        // PreSave callbacks and the frames during serialization can still
        // take off, so even a grounded save keeps custody until the seal.
        private static void Header(ISaver __instance, string name, string json)
        {
            if (name != "header" || !jobs.Header(__instance, out var job)) return;
            try
            {
                job.Custody = new SaveCustody();
                if (FlightApi.OwnedCount == 0) return;
                job.Header = FlightSnapshot.HeaderDigest(json);
                Capture(job);
            }
            catch (Exception error)
            {
                job.Error = "Unsafe flight snapshot. " + error.Message;
                Main.Log(job.Error);
            }
        }

        private static void Capture(ArchiveSnapshot job)
        {
            if (!FlightCapture.MaySave(FlightApi.Controller, FlightApi.Active))
                throw new InvalidOperationException("Wait for landing to finish.");
            if (Game.Instance.Player.IsInCombat || FlightAim.LegCount != 0 || FlightAim.UnfinishedMoves != 0)
                throw new InvalidOperationException("Stop travelling before saving.");
            job.Party = Game.Instance.Player.CrossSceneState;
            job.Limits = FlightApi.Controller.Limits;
            foreach (FlightRecord f in FlightApi.Controller.Owned)
            {
                var body = (UnitFlightBody)f.Body;
                var unit = body.Unit;
                Buff buff = FlightSourceRegistry.BuffFor(f.Source);
                if (!FlightInput.PartyControllable(unit) || unit.View == null || unit.View.MovementAgent.IsReallyMoving
                    || !body.Support.HasValue || body.NativeWriterActive
                    || buff == null || !FlightSourceRegistry.IsActive(unit, f.Source) || body.CheckLanding() != null)
                    throw new InvalidOperationException("Flight ownership or landing uncertain.");
                if (buff.TimeLeft <= TimeSpan.Zero) throw new InvalidOperationException("The flight's source has run out.");
                var position = unit.Position;
                var capture = new FlightCapture(f, position.x, position.y, position.z, body.NativeHeight);
                var row = Support(unit, body.Support.Value, f.Requested, position);
                capture.RequireCurrent();
                row.Source = buff.Blueprint.AssetGuid;
                row.EndTicks = buff.EndTime.Ticks;
                // A flight on a spell is saved with its cast (Stage D round 4, Codex R1-F1), compared on resume with the loaded
                // effect's own context. A spell effect whose cast cannot be read is not saved aloft.
                if (FlySpell.SourceOf(buff) != null)
                {
                    FlyCastFacts cast = FlySpell.CastFacts(buff);
                    if (string.IsNullOrEmpty(cast.Ability) || string.IsNullOrEmpty(cast.Caster) || cast.Recipient != unit.UniqueId || cast.CasterLevel <= 0)
                        throw new InvalidOperationException("The spell's cast is unreadable.");
                    row.SpellAbility = cast.Ability;
                    row.SpellCaster = cast.Caster;
                    row.SpellRecipient = cast.Recipient;
                    row.SpellCasterLevel = cast.CasterLevel;
                }
                job.Units.Add(new SavedFlyer { Row = row, Buff = buff, Capture = capture });
                job.Custody.Add(capture);
            }
        }

        internal static FlightSnapshot Support(UnitEntityData unit, float y, float height, Vector3? captured = null)
        {
            Vector3 p = captured ?? unit.Position;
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
            if (!jobs.Find(__instance, out var job)) return true;
            if (job.Error != null) return false;
            try { return job.Copy(__instance, fileName); }
            catch (Exception error)
            {
                // Do not leave the game with serializer tasks still running.
                // Skip remaining copies and reject at the pre-commit hook
                // inside the game's own failed-save rollback.
                job.Error = "Flight snapshot rejected. " + error.Message;
                return false;
            }
        }

        private static void Seal(ISaver __instance)
        {
            // Posted inside the write, before it stops holding off unload.
            jobs.Consume(__instance, job =>
            {
                try { job.Seal(__instance); }
                catch (Exception error)
                {
                    rejected.Post("Flight save rejected before commit. " + error.Message);
                    throw;
                }
            });
        }

        // Success normally detached this job at Seal. If a worker failed
        // before Copy or Seal, drop only its resolver observation.
        private static void Finished(SaveInfo saveInfo)
        {
            if (saveInfo?.Saver != null) jobs.Cancel(saveInfo.Saver);
        }

        private static void Serializer(JsonSerializer __result)
        {
            var w = jobs.Serializing;
            if (w?.Party == null) w = null; // a grounded save keeps the native resolver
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
            notify = true;
        }

        internal static void AreaReady()
        {
            ResumeLoad r = loading;
            if (r == null) return;
            try { r.Apply(); }
            catch (Exception ex) { Decline(ex.Message); }
            finally { if (r == loading) loading = null; }
        }
    }
}
