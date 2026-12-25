#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0582: what the spring shoes are made of. Their coil (a mesh of our own), Resources/SpringShoes with it and its sound, the pair as it looks, the
    /// pair as it lies about (SpringPickup.prefab: StreetLander puts it on the yard sale's table), and their hollow in the toy box: the one that said
    /// "???". Made again as written here; words already changed in the settings stay.
    /// </summary>
    public static class SpringShoesLander
    {
        internal const string Pickup = "Assets/_Game/Prefabs/SpringPickup.prefab";
        private const string Art = "Assets/_Game/Art/Springs/", Settings = "Assets/_Game/Resources/SpringShoes.asset", Boing = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Toys/Spring_Boing.wav";

        [MenuItem("Shift Jam/House/Spring Shoes: Make Again (D-0582)")] public static void MakeMenu() => Debug.Log(Make());

        public static string Make()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "[Springs] not while playing."; Directory.CreateDirectory(Art); AssetDatabase.Refresh();
            Mesh coil = Coil(); Material steel = Mat("SpringCoil", new Color(0.78f, 0.82f, 0.9f), 0.75f, 0.72f), red = Mat("SpringSole", new Color(0.9f, 0.2f, 0.16f), 0f, 0.35f);

            var s = AssetDatabase.LoadAssetAtPath<SpringShoesSettings>(Settings); if (s == null) { s = ScriptableObject.CreateInstance<SpringShoesSettings>(); AssetDatabase.CreateAsset(s, Settings); }
            s.coil = coil; s.coilMaterial = steel; s.soleMaterial = red; var boing = AssetDatabase.LoadAssetAtPath<AudioClip>(Boing); if (boing != null) s.boings = new[] { boing }; EditorUtility.SetDirty(s);

            // the pair: the pack's sneakers, each on its spring
            var pair = new GameObject("SpringShoes"); GameObject pf = MeshPile.Prefab("Shoe_Sneakers_009"); var shoes = (GameObject)PrefabUtility.InstantiatePrefab(pf, pair.transform); foreach (Collider c in shoes.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Bounds b = HookPlacesLander.Seen(shoes); float k = 2.3f / b.size.z; shoes.transform.localScale *= k; b = HookPlacesLander.Seen(shoes); shoes.transform.position += new Vector3(0f, 1.06f, 0f) - new Vector3(b.center.x, b.min.y, b.center.z);
            foreach (int side in new[] { -1, 1 })
            {
                Part(pair.transform, "Coil", coil, steel, new Vector3(side * b.size.x * 0.26f, 0f, 0f), new Vector3(0.95f, 1f, 0.95f)); GameObject sole = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(sole.GetComponent<Collider>()); sole.name = "Sole"; sole.transform.SetParent(pair.transform, false); sole.transform.localPosition = new Vector3(side * b.size.x * 0.26f, 1.03f, 0f); sole.transform.localScale = new Vector3(0.86f, 0.05f, 0.86f); sole.GetComponent<MeshRenderer>().sharedMaterial = red;
            }
            GameObject look = PrefabUtility.SaveAsPrefabAsset(pair, Art + "SpringShoes.prefab"); Object.DestroyImmediate(pair);

            var pick = new GameObject("SpringPickup"); var box = pick.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(3.8f, 3f, 3.8f); box.center = new Vector3(0f, 1.3f, 0f); var shown = (GameObject)PrefabUtility.InstantiatePrefab(look, pick.transform); shown.name = "Display";
            var p = pick.AddComponent<SpringPickup>(); var so = new SerializedObject(p); so.FindProperty("display").objectReferenceValue = shown; so.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SaveAsPrefabAsset(pick, Pickup); Object.DestroyImmediate(pick);

            // their hollow in the toy box
            var toyBox = Resources.Load<ToyBoxSettings>(ToyBoxSettings.ResourcePath); string hollow = "no toy box"; if (toyBox != null)
            {
                ToyBoxSettings.Gear g = toyBox.gear.FirstOrDefault(q => q.kind == ToyBoxSettings.GearKind.Springs) ?? toyBox.gear.FirstOrDefault(q => q.kind == ToyBoxSettings.GearKind.Later); hollow = "no hollow left";
                if (g != null)
                {
                    if (g.kind == ToyBoxSettings.GearKind.Later) { g.kind = ToyBoxSettings.GearKind.Springs; g.title = "SPRING SHOES"; g.key = "JUMP"; g.padKey = "A"; g.words = "Jump, and jump once more in the air. The next press opens the plane."; g.missing = "Somebody in the street behind the garden gate sells a pair. Cheap."; g.clue = "Written under the left one: \"Too bouncy for school.\""; g.bright = 1.3f; }
                    g.model = look; EditorUtility.SetDirty(toyBox); hollow = "in the toy box: " + g.title;
                }
            }
            AssetDatabase.SaveAssets(); return $"[Springs] made: coil {coil.vertexCount} corners, sound {(boing != null ? boing.name : "MISSING")}, {hollow}";
        }

        private static void Part(Transform on, string name, Mesh mesh, Material m, Vector3 at, Vector3 size) { var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<MeshRenderer>().sharedMaterial = m; }

        private static Material Mat(string name, Color c, float metal, float smooth)
        {
            string path = Art + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>A spring one high and one wide, its ends closed rings: stretched and squeezed by its scale.</summary>
        private static Mesh Coil()
        {
            const int turns = 4, round = 14, sides = 6; const float radius = 0.43f, thick = 0.07f; int steps = turns * round; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float a = i / (float)round * Mathf.PI * 2f, k = i / (float)steps, y = Mathf.Lerp(thick, 1f - thick, Mathf.InverseLerp(1f / turns * 0.8f, 1f - 1f / turns * 0.8f, k)); Vector3 out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), mid = out_ * radius + Vector3.up * y;
                for (int s = 0; s < sides; s++) { float q = s / (float)sides * Mathf.PI * 2f; Vector3 d = out_ * Mathf.Cos(q) + Vector3.up * Mathf.Sin(q); v.Add(mid + d * thick); n.Add(d); }
                if (i == steps) break; for (int s = 0; s < sides; s++) { int c = i * sides + s, e = i * sides + (s + 1) % sides; t.AddRange(new[] { c, e, c + sides, e, e + sides, c + sides }); }
            }
            // which way round the faces are: outward
            Vector3 face = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]); if (Vector3.Dot(face, n[t[0]]) < 0f) for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            string path = Art + "SpringCoil.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool made = m == null; if (made) m = new Mesh(); m.Clear(); m.name = "SpringCoil"; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(m, path); else { m.UploadMeshData(false); EditorUtility.SetDirty(m); } return m;
        }
    }
}
#endif
