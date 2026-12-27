using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.UI;
using Kingmaker.Visual.Decals;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 16 (owner item 1): Kingmaker's own four-part green destination indicator for an accepted aerial order. The game's
    /// indicator is a screen-space decal that can only project onto the floor, so each order gets its own copy of the game's
    /// runtime pointer prefab (its pieces, layout, scale and animation) placed at the aerial endpoint, with every decal's
    /// projection switched off and its own texture drawn flat on a quad in the decal's place. Nothing is distributed: the
    /// texture and layout are read from the running game. It fades in over 0.1 s like the game's pointer, at full strength
    /// while the flyer is selected and half otherwise, and is removed with its order. The shared native marker is never moved.
    /// </summary>
    internal sealed class OrderClover
    {
        private static Mesh quad;
        private readonly GameObject root;
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Color> tints = new List<Color>();
        private readonly List<string> sources = new List<string>();
        private readonly List<Transform> faces = new List<Transform>();
        private float alpha;

        private OrderClover(GameObject root)
        {
            this.root = root;
        }

        /// <summary>The pieces drawn, or 0 when the game's pointer prefab could not be read.</summary>
        public int Pieces => materials.Count;

        public bool Shown => root != null && root.activeSelf;

        public Vector3 Position => root == null ? Vector3.zero : root.transform.position;

        public float Alpha => alpha;

        /// <summary>Each piece as drawn: the game decal it copies (shader, tint, textures, local box) and the face's world box (diagnostics).</summary>
        public string[] Describe()
        {
            var lines = new List<string>();
            for (int i = 0; i < faces.Count; i++)
            {
                Transform face = faces[i];
                lines.Add(sources[i] + " | face at " + (face == null ? "-" : face.position + " scale " + face.lossyScale + " up " + face.forward
                    + " active " + face.gameObject.activeInHierarchy + " alpha " + (materials[i] == null ? -1f : materials[i].color.a)));
            }
            return lines.ToArray();
        }

        /// <summary>A copy of the game's click pointer under <paramref name="parent"/>, hidden; null when the game has none.</summary>
        internal static OrderClover Build(Transform parent)
        {
            ClickPointerPrefab prefab = ClickPointerManager.Instance?.PointerPrefab;
            Shader shader = Shader.Find("Sprites/Default");
            if (prefab == null || prefab.Decals == null || prefab.Decals.Length == 0 || shader == null) return null;
            // Instantiated under an inactive holder: no decal is enabled (and drawn on the floor) even for a frame.
            var holder = new GameObject("KingmakerFlight.OrderClover");
            holder.SetActive(false);
            holder.transform.SetParent(parent, false);
            GameObject copy = UnityEngine.Object.Instantiate(prefab.gameObject, holder.transform, false);
            // The game places its pointer by setting the root's local position to the click (ClickPointerManager.AddPointer),
            // replacing whatever the prefab root carried: the copy sits exactly on its holder.
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            copy.SetActive(true);
            var pointer = copy.GetComponent<ClickPointerPrefab>();
            var clover = new OrderClover(holder);
            foreach (GUIDecal decal in pointer.Decals)
            {
                if (decal == null) continue;
                Material source = decal.SharedMaterial;
                decal.enabled = false;
                Texture texture = source != null && source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
                if (texture == null) continue;
                var face = new GameObject("Face");
                face.transform.SetParent(decal.transform, false);
                // The decal projects along its own up axis: the face lies in its horizontal plane, spanning its box.
                face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                face.AddComponent<MeshFilter>().sharedMesh = Quad();
                var renderer = face.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var material = new Material(shader) { mainTexture = texture };
                Color tint = source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                material.color = new Color(tint.r, tint.g, tint.b, 0f);
                renderer.sharedMaterial = material;
                clover.materials.Add(material);
                clover.tints.Add(tint);
                clover.faces.Add(face.transform);
                var names = new List<string>();
                foreach (string property in new[] { "_MainTex", "_BaseMap", "_MaskTex", "_Mask", "_Texture", "_AlphaTex", "_Decal" })
                    if (source.HasProperty(property) && source.GetTexture(property) != null)
                        names.Add(property + "=" + source.GetTexture(property).name + " " + source.GetTexture(property).width + "x" + source.GetTexture(property).height);
                clover.sources.Add(source.shader?.name + " tint " + tint + " [" + string.Join(", ", names.ToArray()) + "] local scale " + decal.transform.localScale
                    + " rotation " + decal.transform.localEulerAngles);
            }
            // The game's own pointer behaviour would drive the disabled decals; this copy is driven here.
            UnityEngine.Object.Destroy(pointer);
            if (clover.materials.Count == 0)
            {
                clover.Destroy();
                return null;
            }
            return clover;
        }

        private static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh
            {
                name = "KingmakerFlight.CloverFace",
                vertices = new[] { new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f), new Vector3(-.5f, .5f, 0f), new Vector3(.5f, .5f, 0f) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) },
                triangles = new[] { 0, 2, 1, 2, 3, 1 },
            };
            quad.RecalculateNormals();
            quad.RecalculateBounds();
            return quad;
        }

        /// <summary>Shows the indicator at the aerial endpoint, starting the game's 0.1 s fade.</summary>
        public void Show(Vector3 endpoint)
        {
            if (root == null) return;
            root.transform.position = endpoint;
            root.transform.rotation = Quaternion.identity;
            Level();
            if (!root.activeSelf)
            {
                alpha = 0f;
                Paint();
                root.SetActive(true);
            }
        }

        /// <summary>Per frame: towards full strength while the flyer is selected, half otherwise (the game's pointer rule).</summary>
        public void Tick(bool selected)
        {
            if (!Shown) return;
            Level();
            float goal = selected ? 1f : .5f;
            float step = Time.unscaledDeltaTime / .1f;
            alpha = alpha < goal ? Mathf.Min(goal, alpha + step) : Mathf.Max(goal, alpha - step);
            Paint();
        }

        // The game's decals sit below the pointer's root, inside the box they project down from; each face is drawn at the
        // decal's own horizontal place and rotation, at the endpoint's height, and follows the decal's animation there.
        private void Level()
        {
            float y = root.transform.position.y + 0.02f;
            foreach (Transform face in faces)
            {
                if (face == null || face.parent == null) continue;
                Vector3 at = face.parent.position;
                face.position = new Vector3(at.x, y, at.z);
            }
        }

        public void Hide()
        {
            if (root != null && root.activeSelf) root.SetActive(false);
            alpha = 0f;
        }

        private void Paint()
        {
            for (int i = 0; i < materials.Count; i++)
            {
                if (materials[i] == null) continue;
                Color tint = tints[i];
                materials[i].color = new Color(tint.r, tint.g, tint.b, tint.a * alpha);
            }
        }

        public void Destroy()
        {
            foreach (Material material in materials) if (material != null) UnityEngine.Object.Destroy(material);
            materials.Clear();
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }
}
