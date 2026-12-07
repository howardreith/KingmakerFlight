using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S03-3 native scenario "s03-hover-unload" (Pro rereview of ba35ea8): a posed flyer unloads with no animation tick in
    /// between, and the product's own unload restores the stance's still-owned leg rotations synchronously. The flyer's
    /// animators are disabled, and a controlled animator (a probe just before the stance) sets each leg bone to a known
    /// rotation every frame, so the stance's base is known exactly. At the end of a frame all six bones (thighs, lower legs, feet) must differ from
    /// those rotations and be owned by the stance; one lower leg is then changed by "another writer", and the registered
    /// unload callback runs in that same frame. Afterwards the other five are back at the known rotations exactly, the
    /// changed one keeps its value, and no rig is tracked.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private static readonly string[] UnloadLegBones = { "L_Up_leg", "L_leg", "R_Up_leg", "R_leg", "L_foot", "R_foot" }; // all six the stance writes

        private IEnumerator HoverUnload(UnitEntityData flyer)
        {
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            var json = new JObject();
            stages.Add(new JObject { ["label"] = "hover-unload", ["unload"] = json });

            // The vanilla Wings, granted inside the isolated copy (teardown removes this exact fact), toggled on.
            BlueprintFeature feature = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>().FirstOrDefault(b => b.name == PlayFeature);
            bool hadAbility = flyer.Descriptor.ActivatableAbilities.Enumerable.Any(a => a.Blueprint.name == PlayAbility);
            Feature granted = feature == null || hadAbility ? null : flyer.Descriptor.Progression.Features.AddFeature(feature, null);
            ActivatableAbility wings = granted == null ? null : flyer.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.name == PlayAbility);
            if (granted != null)
            {
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeGrantedWingsFeature", () =>
                {
                    if (wings != null && flyer.Descriptor.ActivatableAbilities.Enumerable.Contains(wings)) wings.IsOn = false;
                    flyer.Descriptor.Progression.Features.RemoveFact(granted);
                }));
            }

            if (wings != null) wings.IsOn = true;
            yield return Seconds(1f);
            CommandOutcome takeoff = Outcome(flyer, "ascend", json, "takeoff");
            yield return Seconds(1.5f);
            string posedStatus = product.HoverPoseStatus(flyer);
            json["statusAirborne"] = posedStatus;
            // Bound to the granted Wings (Codex round 14): the developer override off, and the flight's source token that
            // exact blueprint's instance.
            string sourced = product.SourcedFlightOf(flyer);
            json["allowUnsourcedFlight"] = product.AllowUnsourcedFlight;
            json["sourcedFlight"] = sourced;
            json["activeSource"] = product.ActiveFlightSource(flyer);
            Check("hover unload setup: the flyer took off on its Wings (override off, flight bound to the Red Wings instance) and the stance is posed",
                wings != null && takeoff != null && takeoff.Accepted && !product.AllowUnsourcedFlight && sourced != null && sourced.StartsWith(PlayBuff + "#", StringComparison.Ordinal)
                && product.ActiveFlightSource(flyer) == PlayBuff && posedStatus.StartsWith("posed", StringComparison.Ordinal) && product.HoverPoseRigs == 1, json);
            if (!posedStatus.StartsWith("posed", StringComparison.Ordinal)) yield break;

            // No animation tick from here on: the flyer's animators are disabled (re-enabled in cleanup).
            // Matched by type name (the harness has no animation-module reference).
            List<Behaviour> animators = flyer.View.GetComponentsInChildren<Behaviour>(true).Where(a => a != null && a.GetType().Name == "Animator" && a.enabled).ToList();
            foreach (Behaviour animator in animators) animator.enabled = false;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("reenableFlyerAnimators", () =>
            {
                foreach (Behaviour animator in animators) if (animator != null) animator.enabled = true;
            }));
            json["animatorsDisabled"] = animators.Count;
            Transform avatar = flyer.View.CharacterAvatar != null ? flyer.View.CharacterAvatar.transform : null;
            Transform[] bones = UnloadLegBones.Select(n => Bone(avatar, n)).ToArray();
            if (bones.Any(b => b == null))
            {
                Check("hover unload: the four leg bones were found", false, json);
                yield break;
            }

            // A controlled animator: just before the stance (execution order 31999) the probe sets each leg bone to a fixed,
            // known rotation every frame, so the stance's base is known exactly (runs 20261206T215738Z-222839Z: with the
            // animators disabled some bones were still rewritten each frame by another writer and one was not, so no
            // recorded value was every bone's base).
            var probe = flyer.View.gameObject.AddComponent<PreStanceProbe>();
            probe.Known = bones.Select(b => b.localRotation * Quaternion.Euler(0f, 0f, 3f)).ToArray(); // distinct from any posed value
            probe.Bones = bones;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removePreStanceProbe", () => { if (probe != null) UnityEngine.Object.Destroy(probe); }));

            // A controlled landing first (Codex round 23: after an ordinary landing the animator rewrites the legs, which would
            // hide a rotation the release left behind). With the probe's known rotations as the stance's base, the probe then
            // stands in for an animator that does not key the legs: each frame, just before the stance, it puts back what each
            // bone held at the end of the previous frame (the game rewrites all six even with the animators disabled: run
            // 20261207T065633Z). On the frame the landing releases the rig, every bone still holding the stance's last write
            // must be back at its known base exactly, and any other must keep its value; at least one must be the former.
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            var controlled = new JObject();
            json["controlledLanding"] = controlled;
            bool posedBeforeLanding = probe.Frame == Time.frameCount && Enumerable.Range(0, bones.Length).All(i => !Same(bones[i].localRotation, probe.Known[i]));
            controlled["posedBeforeLanding"] = posedBeforeLanding;
            probe.Write = false;
            Quaternion[] lastEnd = bones.Select(b => b.localRotation).ToArray();
            string lastOwnership = product.HoverPoseBoneOwnership(flyer); // the stance's own record, at the same end of frame
            probe.Hold = (Quaternion[])lastEnd.Clone();
            yield return null;
            CommandOutcome controlledLand = Outcome(flyer, "land", controlled, "land");
            int releaseFrame = -1;
            Quaternion[] atRelease = null, seenAtRelease = null;
            for (float end = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < end;)
            {
                yield return new WaitForEndOfFrame();
                Quaternion[] current = bones.Select(b => b.localRotation).ToArray();
                if (product.HoverPoseStatus(flyer) == "not posed")
                {
                    releaseFrame = Time.frameCount;
                    atRelease = current;
                    seenAtRelease = probe.Frame == releaseFrame && probe.Seen != null ? (Quaternion[])probe.Seen.Clone() : null;
                    break;
                }

                lastEnd = current;
                lastOwnership = product.HoverPoseBoneOwnership(flyer);
                probe.Hold = (Quaternion[])current.Clone();
                yield return null;
            }

            probe.Hold = null;

            // A bone counts as the stance's when the stance itself recorded it owned at the end of the frame before the release
            // and nothing rewrote it since (Codex round 24); it must then go from a value distinct from its base back to that
            // exact base. Any other bone must keep what it held when the release ran.
            var releaseDetail = new JArray();
            int staleRestored = 0;
            bool releaseCorrect = atRelease != null && seenAtRelease != null;
            for (int i = 0; releaseCorrect && i < bones.Length; i++)
            {
                bool untouched = Same(seenAtRelease[i], lastEnd[i]); // still the stance's last write when the release ran
                bool owned = untouched && Owned(lastOwnership, UnloadLegBones[i]);
                bool ok = owned ? !Same(lastEnd[i], probe.Known[i]) && Same(atRelease[i], probe.Known[i]) : Same(atRelease[i], seenAtRelease[i]);
                if (owned && ok) staleRestored++;
                releaseCorrect &= ok;
                releaseDetail.Add(new JObject { ["bone"] = UnloadLegBones[i], ["untouchedSinceStance"] = untouched, ["ownedBeforeRelease"] = Owned(lastOwnership, UnloadLegBones[i]), ["correct"] = ok });
            }

            controlled["ownershipBeforeRelease"] = lastOwnership;

            controlled["releaseFrame"] = releaseFrame;
            controlled["bones"] = releaseDetail;
            controlled["restoredOwned"] = staleRestored;
            controlled["rigsAfter"] = product.HoverPoseRigs;
            Check("hover unload: a controlled landing (the probe's known rotations as the stance's base, no animator rewriting the legs) released the stance with every rotation it still held back at the base exactly on the release frame, and every rewritten one kept",
                animators.Count > 0 && posedBeforeLanding && controlledLand != null && controlledLand.Accepted && releaseFrame > 0 && releaseCorrect && staleRestored >= 1
                && product.HoverPoseRigs == 0, controlled);

            // Airborne again for the unload, set up as the first flight was: the animators back on and the probe idle, so the
            // new rig is built from the game's animated legs; then the animators off again and the known rotations taken from
            // the posed legs, turned 3 degrees (in both runs 20261207T065633Z and 070051Z a rig built from the probe's
            // stance-shaped rotations was refused by the product's own half-turn check).
            foreach (Behaviour animator in animators) if (animator != null) animator.enabled = true;
            CommandOutcome takeoffAgain = Outcome(flyer, "ascend", json, "takeoffAgain");
            yield return Seconds(1.5f);
            json["statusAirborneAgain"] = product.HoverPoseStatus(flyer);
            foreach (Behaviour animator in animators) if (animator != null) animator.enabled = false;
            probe.Known = bones.Select(b => b.localRotation * Quaternion.Euler(0f, 0f, 3f)).ToArray();
            probe.Write = true;
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame(); // the probe set the known rotations, then the stance ran, this frame
            bool probedThisFrame = probe.Frame == Time.frameCount;
            Quaternion[] baseRotations = probe.Known;
            Quaternion[] posed = bones.Select(b => b.localRotation).ToArray();
            // Independently of the product's bookkeeping: the stance changed every one of the four this frame.
            bool posedDiffers = probedThisFrame && Enumerable.Range(0, bones.Length).All(i => !Same(posed[i], baseRotations[i]));
            json["probedThisFrame"] = probedThisFrame;
            json["ownershipAtEndOfFrame"] = product.HoverPoseBoneOwnership(flyer);
            bool allOwned = UnloadLegBones.All(n => Owned((string)json["ownershipAtEndOfFrame"], n));

            // Another writer changes the left lower leg; then the unload, in this same frame (no update in between).
            bones[1].localRotation = posed[1] * Quaternion.Euler(0f, 0f, 7f);
            Quaternion foreign = bones[1].localRotation; // as stored (run 20261206T231420Z: the assigned value reads back normalised)
            string ownership = product.HoverPoseBoneOwnership(flyer);
            json["ownershipBeforeUnload"] = ownership;
            // The injected value is distinct from both the base and the posed rotation, and the product sees it as changed.
            bool foreignDistinct = !Same(foreign, baseRotations[1]) && !Same(foreign, posed[1]) && (ownership ?? "").Split(',').Contains(UnloadLegBones[1] + ":changed");
            json["foreignDistinct"] = foreignDistinct;
            Quaternion[] beforeUnload = bones.Select(b => b.localRotation).ToArray();
            var unload = new JObject { ["callback"] = product.UnloadCallbackName, ["rigsBefore"] = product.HoverPoseRigs, ["frameBefore"] = Time.frameCount };
            json["unloadCall"] = unload;
            unloadAttempted = true;
            result["unloadAttempted"] = true;
            try
            {
                unloadFirstReturned = product.InvokeRegisteredUnload();
                if (unloadFirstReturned == true) ConfirmUnloaded();
            }
            catch (Exception exception)
            {
                unload["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            Quaternion[] after = bones.Select(b => b.localRotation).ToArray();
            unload["returned"] = unloadFirstReturned;
            unload["frameAfter"] = Time.frameCount;
            unload["rigsAfter"] = product.HoverPoseRigs;
            var detail = new JArray();
            for (int i = 0; i < bones.Length; i++)
            {
                detail.Add(new JObject
                {
                    ["bone"] = UnloadLegBones[i], ["posedDiffered"] = !Same(posed[i], baseRotations[i]), ["ownedBeforeUnload"] = Owned(ownership, UnloadLegBones[i]),
                    ["restoredToBase"] = Same(after[i], baseRotations[i]), ["unchangedByUnload"] = Same(after[i], beforeUnload[i]), ["keptForeign"] = i == 1 && Same(after[i], foreign),
                });
            }

            json["bones"] = detail;
            // Every rotation the stance still owned goes back to the base exactly; every other one (the deliberately changed
            // lower leg, and any bone another writer rewrote after the stance this frame) is left exactly as it was.
            // All four were the stance's at the end of the frame; after the injected change the other three must return to this
            // frame's pre-stance rotations exactly, and the changed lower leg must keep its value.
            bool ownedRestored = Enumerable.Range(0, bones.Length).Where(i => i != 1).All(i => Same(after[i], baseRotations[i]));
            bool foreignKept = !Owned(ownership, UnloadLegBones[1]) && Same(after[1], foreign);
            Check("hover unload: the product's unload, with no animation tick after the stance was applied, restored the five still-owned leg and foot rotations to the controlled animator's rotations exactly, kept the separately changed one, and tracks no rig",
                animators.Count > 0 && posedDiffers && allOwned && unloadFirstReturned == true && (int)unload["frameAfter"] == (int)unload["frameBefore"]
                && foreignDistinct && ownedRestored && foreignKept && product.HoverPoseRigs == 0, json);
        }

        /// <summary>
        /// A controlled animator for the legs: each frame, just before the hover stance runs (execution order 32000), it
        /// sets every bone to its known rotation.
        /// </summary>
        [DefaultExecutionOrder(31999)]
        private sealed class PreStanceProbe : MonoBehaviour
        {
            public Transform[] Bones;
            public Quaternion[] Known;
            public int Frame = -1;

            /// <summary>Off: the probe only records (<see cref="Seen"/>) what each bone holds just before the stance.</summary>
            public bool Write = true;
            public Quaternion[] Seen;

            /// <summary>With writing off: rotations put back each frame (an animator that does not key the legs).</summary>
            public Quaternion[] Hold;

            private void LateUpdate()
            {
                if (Bones == null || Known == null) return;
                if (Write)
                {
                    for (int i = 0; i < Bones.Length; i++) if (Bones[i] != null) Bones[i].localRotation = Known[i];
                    // Read back, so the comparison uses the stored value exactly.
                    for (int i = 0; i < Bones.Length; i++) if (Bones[i] != null) Known[i] = Bones[i].localRotation;
                }
                else if (Hold != null)
                {
                    for (int i = 0; i < Bones.Length; i++) if (Bones[i] != null) Bones[i].localRotation = Hold[i];
                }

                Seen = Bones.Select(b => b != null ? b.localRotation : Quaternion.identity).ToArray();
                Frame = Time.frameCount;
            }
        }

        private static bool Owned(string ownership, string bone) => (ownership ?? "").Split(',').Contains(bone + ":owned");

        private static bool Same(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;
    }
}
