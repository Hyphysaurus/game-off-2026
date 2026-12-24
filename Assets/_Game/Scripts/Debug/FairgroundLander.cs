#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The garden's fair (D-0543, a ring since D-0568). It lay along the stone path in rows, every stall alone on the grass with its booth in the player's back.
    /// Now a round cobbled square opens off the path and the games marked Fair in the places' list stand round it, their fronts to the middle: behind each a striped booth
    /// with its name over the roof, pennants from booth to booth, two flags where one comes in, and a balloon high over it all that shows from far off. Where a game
    /// stands is its home's business (<see cref="GameHomes"/>): move one by hand, keep it, land this again, and its booth, its name and the pennants follow.</summary>
    public static class FairgroundLander
    {
        private const string Booth = "Assets/ithappy/Fantasy_FREE/Prefabs/stall_001.prefab", Flag = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Inflatable/flag_00", Balloon = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Other/air_balloon_00", Cloths = "Assets/_Game/Art/MiniGames/FairPennants.asset";
        private const float PathZ = 153f, BoothHigh = 9f, SignHigh = 5f, Rope = BoothHigh - 1.7f;
        /// <summary>The square's middle (x, z), and how far from it the stalls begin.</summary>
        public static readonly Vector2 Middle = new Vector2(762f, 84f);
        public const float Round = 28f;

        [MenuItem("Shift Jam/Mini Games/Land Fairground (D-0543)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Fairground"); if (!l.Open("Fairground")) return; MiniGamePlaces places = MiniGamePlaces.Load(); if (places == null) { l.Fail("no places: run the spacing check first"); l.Finish(); return; }
            Square(l); float lawn = l.TopOf(new Vector3(Middle.x, -100f, Middle.y), 120f); if (!l.Ok) { l.Finish(); return; }
            var middle = new Vector3(Middle.x, lawn, Middle.y); l.Root.position = middle; var ring = new List<(float way, Vector3 before, Vector3 after)>();
            foreach (MiniGamePlaces.Place p in places.places.Where(p => p.fair))
            {
                GameObject game = l.Scene.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith(p.game + " (D-")); if (!l.Check(game != null, p.game + " stands in the fairground")) continue;
                Transform t = game.transform; Bounds own = GameHomesLander.Body(t, out Vector3 at); at.y = lawn; Vector3 to = at - middle; if (!l.Check(to.magnitude > 12f && to.magnitude < Round + 40f, $"{p.game} stands round the square, {to.magnitude:F0} from its middle")) continue;
                // its back: the side that is turned away from the square
                Vector3 back = new[] { t.forward, -t.forward, t.right, -t.right }.OrderByDescending(d => Vector3.Dot(d, to)).First(); float deep = Mathf.Abs(Vector3.Dot(back, t.forward)) > 0.5f ? own.extents.z : own.extents.x; Quaternion face = Quaternion.LookRotation(-back);
                Transform on = l.Child(p.game, l.Root, at, face); GameObject booth = l.Place(Booth, on, "Booth"); if (booth == null) break; foreach (Collider c in booth.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                booth.transform.rotation = Quaternion.identity; booth.transform.localScale *= BoothHigh / MiniGameLanding.Box(booth.transform).size.y; Bounds k = MiniGameLanding.Box(booth.transform); Vector3 pivot = booth.transform.position - new Vector3(k.center.x, k.min.y, k.center.z), foot = at + back * (deep + 1f + k.extents.z);
                Transform counter = t.Find("Waiting"); if (counter != null) foot += Vector3.Project(MiniGameLanding.Box(counter).center - foot, face * Vector3.right);   // the waiter fetches his cups at the booth
                booth.transform.SetPositionAndRotation(foot + face * pivot, face); Solid(booth); Name(l, on, p.game, foot + face * new Vector3(0f, BoothHigh, k.extents.z - 1f), face);
                Vector3 front = foot + face * new Vector3(0f, Rope, k.extents.z - 0.7f), side = face * Vector3.right * (k.extents.x - 0.6f); ring.Add((Mathf.Repeat(Mathf.Atan2(foot.x - middle.x, foot.z - middle.z) * Mathf.Rad2Deg, 360f), front + side, front - side));
            }
            if (ring.Count == 0) { l.Finish(); return; }
            // two flags where the path comes in (north), and pennants round the ring from one to the other
            ring = ring.OrderBy(s => s.way).ToList(); var lines = new List<(Vector3, Vector3)>(); Vector3 Gate(float x) => middle + new Vector3(x, 0f, Round + 14f);
            foreach (float x in new[] { -17f, 17f }) Alive(l, Stand(l, Flag + "1.prefab", Gate(x), 14f), 0f, new Vector3(1.5f, 4f, 1.5f), 3.2f);
            lines.Add((Gate(17f) + Vector3.up * Rope, ring[0].before)); for (int i = 0; i + 1 < ring.Count; i++) lines.Add((ring[i].after, ring[i + 1].before)); lines.Add((ring[ring.Count - 1].after, Gate(-17f) + Vector3.up * Rope)); Pennants(l, lines);
            Sign(l, l.Root, "Fairground", Gate(-27f) + Vector3.forward * 2f, Vector3.forward);
            GameObject up = Stand(l, Balloon + "1.prefab", middle + Vector3.up * 96f, 42f); Alive(l, up, 2.2f, new Vector3(1.5f, 14f, 1.5f), 9f);   // over the head of a child on the square
            l.Picture("fair-in", middle + new Vector3(0f, 16f, 80f), middle, 60f); l.Picture("fair-above", middle + new Vector3(-40f, 95f, 70f), middle, 60f); l.Picture("fair-far", new Vector3(500f, lawn + 10f, 140f), middle + Vector3.up * 25f, 60f);
            l.Finish();
        }

        /// <summary>The stone path opens into a round square: written into the garden's layout, so that making the garden again keeps it, and painted into the ground as it stands.</summary>
        private static void Square(MiniGameLanding l)
        {
            var layout = AssetDatabase.LoadAssetAtPath<GroundsLayout>(GroundsLayout.AssetPath); Terrain ground = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(t => { Vector3 o = t.transform.position, s = t.terrainData.size; return s.x < 4000f && Middle.x > o.x && Middle.x < o.x + s.x && Middle.y > o.z && Middle.y < o.z + s.z; });
            if (!l.Check(layout != null && ground != null, "the garden's layout and its ground")) return; bool Here(GroundsLayout.Path p) => p.points.Length > 0 && (p.points[p.points.Length - 1] - Middle).magnitude < 1f;
            if (!layout.paths.Any(Here))
            {
                ArrayUtility.Add(ref layout.paths, new GroundsLayout.Path { points = new[] { new Vector2(Middle.x, PathZ), Middle }, width = 24f, stones = false }); ArrayUtility.Add(ref layout.paths, new GroundsLayout.Path { points = new[] { Middle + Vector2.left, Middle }, width = (Round + 13f) * 2f, stones = false });
                ArrayUtility.Add(ref layout.bare, new Vector3(Middle.x, Middle.y, Round + 26f)); EditorUtility.SetDirty(layout); l.Say("the garden's layout has the fair's square now");
            }
            GroundsTerrain.Touch(ground, ground.SampleHeight(new Vector3(Middle.x, 0f, PathZ)) + ground.transform.position.y, layout.paths.Where(Here).ToArray(), new GroundsLayout.Field[0]); Physics.SyncTransforms();
        }

        private static void Solid(GameObject booth) { foreach (MeshFilter f in booth.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null && !f.TryGetComponent(out Collider _)) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; }

        /// <summary>Strings of small cloths, hanging a little: one mesh.</summary>
        private static void Pennants(MiniGameLanding l, List<(Vector3 a, Vector3 b)> lines)
        {
            var at = new List<Vector3>(); var parts = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() }; int colour = 0; Vector3 o = l.Root.position;
            void Face(int part, params Vector3[] p) { int n = at.Count, m = p.Length; at.AddRange(p.Select(q => q - o)); at.AddRange(p.Select(q => q - o)); for (int i = 2; i < m; i++) { parts[part].AddRange(new[] { n, n + i - 1, n + i }); parts[part].AddRange(new[] { n + m, n + m + i, n + m + i - 1 }); } }   // seen from both sides
            foreach (var (a, b) in lines)
            {
                float far = (b - a).magnitude, sag = far * 0.08f; int n = Mathf.Max(3, Mathf.RoundToInt(far / 1.9f)); Vector3 On(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t));
                for (int i = 0; i < n; i++) { Vector3 p = On(i / (float)n), q = On((i + 1f) / n), along = (q - p).normalized, m = (p + q) * 0.5f; Face(0, p + Vector3.up * 0.12f, q + Vector3.up * 0.12f, q, p); Face(1 + colour++ % 3, m - along * 0.7f, m + along * 0.7f, m + Vector3.down * 1.5f); }
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Cloths); bool made = mesh == null; if (made) mesh = new Mesh { name = "FairPennants" }; mesh.Clear(); mesh.SetVertices(at); mesh.subMeshCount = parts.Length; for (int i = 0; i < parts.Length; i++) mesh.SetTriangles(parts[i], i); mesh.RecalculateNormals(); mesh.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(mesh, Cloths); else EditorUtility.SetDirty(mesh);
            Transform on = l.Child("Pennants", l.Root, o, Quaternion.identity); on.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; on.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { l.Paint("FairWood", new Color(0.72f, 0.5f, 0.32f), 0.2f), l.Paint("PennantRed", new Color(0.86f, 0.25f, 0.22f), 0.1f), l.Paint("PennantYellow", new Color(0.96f, 0.76f, 0.24f), 0.1f), l.Paint("PennantBlue", new Color(0.25f, 0.5f, 0.82f), 0.1f) };
            l.Say($"{colour} cloths on {lines.Count} strings");
        }

        /// <summary>It moves a little in the wind (D-0547).</summary>
        private static void Alive(MiniGameLanding l, GameObject g, float bob, Vector3 lean, float seconds)
        {
            if (g == null) return; foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            l.Set(g.AddComponent<GentleMotion>(), ("bob", bob), ("lean", lean), ("seconds", seconds));
        }

        private static GameObject Stand(MiniGameLanding l, string prefab, Vector3 foot, float tall)
        {
            GameObject g = l.Place(prefab, l.Root); if (g == null) return null; foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            g.transform.localScale *= tall / MiniGameLanding.Box(g.transform).size.y; Bounds b = MiniGameLanding.Box(g.transform); g.transform.position += foot - new Vector3(b.center.x, b.min.y, b.center.z); return g;
        }

        /// <summary>A stall's name on a board over its booth's roof.</summary>
        private static void Name(MiniGameLanding l, Transform parent, string words, Vector3 roof, Quaternion face)
        {
            Transform on = l.Child("Name " + words, parent, roof, face); float wide = words.Length * 0.68f + 1.4f; foreach (float x in new[] { -1f, 1f }) Part(l, on, "Post", new Vector3(x * wide * 0.3f, 0f, 0f), new Vector3(0.3f, 2.4f, 0.3f), Wood(l)); Board(l, on, words, new Vector3(0f, 1.3f, 0.2f), wide, 1.9f);
        }

        private static void Sign(MiniGameLanding l, Transform parent, string words, Vector3 foot, Vector3 toward)
        {
            Transform on = l.Child("Sign " + words, parent, foot, Quaternion.LookRotation(toward)); Part(l, on, "Post", new Vector3(0f, SignHigh * 0.5f, -0.2f), new Vector3(0.35f, SignHigh, 0.35f), Wood(l)); Board(l, on, words, new Vector3(0f, SignHigh - 0.8f, 0.1f), Mathf.Max(4.2f, words.Length * 0.52f + 1f), 1.5f);
            var post = on.gameObject.AddComponent<BoxCollider>(); post.center = new Vector3(0f, SignHigh * 0.5f, -0.2f); post.size = new Vector3(0.4f, SignHigh, 0.4f);
        }

        private static Material Wood(MiniGameLanding l) => l.Paint("FairWood", new Color(0.72f, 0.5f, 0.32f), 0.2f);
        private static void Part(MiniGameLanding l, Transform on, string name, Vector3 at, Vector3 size, Material m) { Transform t = l.Block(name, on); if (t == null) return; t.localPosition = at; t.localScale = size; foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; }

        private static void Board(MiniGameLanding l, Transform on, string words, Vector3 at, float wide, float high)
        {
            Part(l, on, "Board", at, new Vector3(wide, high, 0.2f), l.Paint("FairNavy", new Color(0.13f, 0.2f, 0.36f), 0.2f));
            var text = new GameObject("Words").AddComponent<TextMeshPro>(); text.transform.SetParent(on, false); text.transform.localPosition = at + Vector3.forward * 0.12f; text.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Resources/HUD/Fredoka SDF.asset"); text.text = words; text.color = new Color(1f, 0.96f, 0.86f); text.alignment = TextAlignmentOptions.Center; text.rectTransform.sizeDelta = new Vector2(wide - 0.4f, high - 0.2f); text.enableAutoSizing = true; text.fontSizeMin = 2f; text.fontSizeMax = 14f;
        }
    }
}
#endif
