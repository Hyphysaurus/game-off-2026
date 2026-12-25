#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace ShiftJam
{
    /// <summary>
    /// The grounds makers' shared hands (D-0280). What a piece is comes from the kit (GaiaYardSettings), where the ground is
    /// from the yard terrain; Put picks a piece (seeded), scales it to its height (or width), turns it, sits it on the
    /// ground and dresses it in URP Lit copies of the pack's materials (the packs' toon shaders draw some invisible in this
    /// renderer; copies live in Art/Garden/Materials, the packs' own assets untouched). It also keeps the places taken
    /// (features, the house, paths) so the scattered greenery stays out of them.
    /// </summary>
    public sealed class GroundsKit
    {
        public const string MaterialFolder = "Assets/_Game/Art/Garden/Materials";
        private const string Lit = "Universal Render Pipeline/Lit";
        private static readonly string[] Leafy = { "Vegetation", "Grass", "Flower", "Lilly", "Lily", "Leaf", "Reed", "Fern", "Plant", "Bush", "Nettle", "Vine", "Lotus" };

        public readonly GaiaYardSettings kit;
        public readonly GroundsLayout layout;
        public readonly Terrain ground;
        public readonly Transform root;
        public readonly Random rng;
        public readonly StringBuilder log = new StringBuilder();
        public float G => kit.groundY;

        private readonly Dictionary<Material, Material> _swaps = new Dictionary<Material, Material>();
        private readonly List<(Vector2 c, float r)> _circles = new List<(Vector2, float)>();
        private readonly List<Rect> _rects = new List<Rect>();
        private readonly List<(Vector2[] poly, float pad)> _shapes = new List<(Vector2[], float)>();

        public GroundsKit(GaiaYardSettings kit, GroundsLayout layout, Terrain ground, Transform root)
        {
            this.kit = kit; this.layout = layout; this.ground = ground; this.root = root;
            rng = new Random(layout.seed);
        }

        // ------------------------------------------------------------------ places taken

        public void KeepOut(Vector2 centre, float radius) => _circles.Add((centre, radius));
        public void KeepOut(Rect r, float pad) => _rects.Add(Rect.MinMaxRect(r.xMin - pad, r.yMin - pad, r.xMax + pad, r.yMax + pad));
        public void KeepOut(Vector2[] poly, float pad) => _shapes.Add((poly, pad));

        public bool Free(Vector2 p)
        {
            foreach (var c in _circles) if (Vector2.Distance(p, c.c) < c.r) return false;
            foreach (Rect r in _rects) if (r.Contains(p)) return false;
            foreach (var s in _shapes) if (GroundsShape.SignedDistance(s.poly, p) < s.pad) return false;
            return true;
        }

        // ------------------------------------------------------------------ placing

        public float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        public float GroundAt(float x, float z) => ground.SampleHeight(new Vector3(x, 0f, z)) + ground.transform.position.y;

        public Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent != null ? parent : root, false);
            return t;
        }

        public GameObject Pick(GaiaYardSettings.Piece p) => p.prefabs == null || p.prefabs.Length == 0 ? null : p.prefabs[rng.Next(p.prefabs.Length)];

        /// <summary>A piece of <paramref name="p"/> at (x, z), scaled to its height (or to <paramref name="width"/>), its
        /// bottom on the ground plus <paramref name="sink"/> (or at <paramref name="fixedY"/>). Null when the list is empty.</summary>
        public GameObject Put(GaiaYardSettings.Piece p, Transform parent, float x, float z, float sink = 0f, float yaw = 0f, float width = 0f, float? fixedY = null)
        {
            GameObject pf = Pick(p);
            if (pf == null) return null;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            g.transform.localScale = Vector3.one;
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Scale(g, p, width);
            Seat(g, x, z, sink, fixedY);
            return g;
        }

        public void Scale(GameObject g, GaiaYardSettings.Piece p, float width = 0f)
        {
            Bounds b = BoundsOf(g);
            float target = Range(p.height.x, p.height.y);
            float s = width > 0f ? width / Mathf.Max(0.001f, Mathf.Max(b.size.x, b.size.z)) : target / Mathf.Max(0.001f, b.size.y);
            g.transform.localScale = Vector3.one * s;
        }

        public void Seat(GameObject g, float x, float z, float sink, float? fixedY = null)
        {
            Swap(g);
            g.transform.position = new Vector3(x, 0f, z);
            Bounds b = BoundsOf(g);
            float floor = fixedY ?? GroundAt(x, z);
            g.transform.position += new Vector3(x - b.center.x, floor + sink - b.min.y, z - b.center.z);
        }

        public static Bounds BoundsOf(GameObject g)
        {
            Renderer[] rs = g.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>A flat-coloured URP Lit material of the game's own (made once in Art/Garden/Materials, its colour kept up to date).</summary>
        public Material Plain(string name, Color c)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { Directory.CreateDirectory(MaterialFolder); m = new Material(Shader.Find(Lit)) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A primitive with no collider (a cloth, a rope, a peg), coloured.</summary>
        public GameObject Shape(PrimitiveType type, string name, Transform parent, Material m)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        // ------------------------------------------------------------------ materials

        internal void Swap(GameObject g)
        {
            Shader lit = Shader.Find(Lit);
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || m.shader == lit || (m.shader != null && m.shader.name.StartsWith("Universal Render Pipeline"))) continue;
                    if (!_swaps.TryGetValue(m, out Material to)) { to = LitCopy(m, lit); _swaps[m] = to; }
                    mats[i] = to; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <summary>The copy of a pack's material that this renderer draws right (what is URP already stays what it is).</summary>
        internal Material Worn(Material m) => m == null || m.shader != null && m.shader.name.StartsWith("Universal Render Pipeline") ? m : _swaps.TryGetValue(m, out Material to) ? to : _swaps[m] = LitCopy(m, Shader.Find(Lit));

        private Material LitCopy(Material src, Shader lit)
        {
            Directory.CreateDirectory(MaterialFolder);
            string path = MaterialFolder + "/" + src.name + "_Lit.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool made = m == null;
            if (made) m = new Material(lit) { name = src.name + "_Lit" };
            else if (m.shader != lit) m.shader = lit;
            Texture tex = Saved(src, "_MainTex") ?? Saved(src, "_Texture") ?? Saved(src, "_BaseMap") ?? Saved(src, "_TextureSample");
            m.SetTexture("_BaseMap", tex);
            bool grassy = src.name.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0;
            Color tint = grassy ? kit.grassTint : SavedColor(src, "_Color", Color.white); tint.a = 1f;   // the toon shader's own alpha (0 to 0.2) is no opacity: the cut-out took every flower away with it (D-0563)
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", kit.swapSmoothness);
            m.SetFloat("_Metallic", 0f);
            if (Leafy.Any(w => src.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.5f);
                m.SetFloat("_Cull", 0f); m.renderQueue = 2450;
            }
            else { m.SetFloat("_AlphaClip", 0f); m.DisableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 2f); m.renderQueue = -1; }
            if (made) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            if (tex == null) log.AppendLine($"[Grounds] MATERIALS: {src.name} has no saved texture: its copy is plain.");
            return m;
        }

        private static Texture Saved(Material m, string name)
        {
            SerializedProperty list = new SerializedObject(m).FindProperty("m_SavedProperties.m_TexEnvs");
            for (int i = 0; list != null && i < list.arraySize; i++)
            {
                SerializedProperty pair = list.GetArrayElementAtIndex(i);
                if (pair.FindPropertyRelative("first").stringValue == name) return pair.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
            }
            return null;
        }

        private static Color SavedColor(Material m, string name, Color fallback)
        {
            SerializedProperty list = new SerializedObject(m).FindProperty("m_SavedProperties.m_Colors");
            for (int i = 0; list != null && i < list.arraySize; i++)
            {
                SerializedProperty pair = list.GetArrayElementAtIndex(i);
                if (pair.FindPropertyRelative("first").stringValue == name) return pair.FindPropertyRelative("second").colorValue;
            }
            return fallback;
        }
    }
}
#endif
