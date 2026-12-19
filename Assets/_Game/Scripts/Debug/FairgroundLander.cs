#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The garden's fairground (D-0543): the games marked Fair in the places' list stand along the stone path east of the
    /// glide's landing; this gives each a booth behind it and a sign at the path, and the whole a gate of flags and a balloon over it
    /// that shows from far off. Looks only, except the sign posts. Land the games first.</summary>
    public static class FairgroundLander
    {
        private const string Booth = "Assets/ithappy/Fantasy_FREE/Prefabs/stall_001.prefab", Flag = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Inflatable/flag_00", Balloon = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Other/air_balloon_00";
        private const float PathZ = 151f, BoothHigh = 9f, SignHigh = 5f;

        [MenuItem("Shift Jam/Mini Games/Land Fairground (D-0543)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Fairground"); if (!l.Open("Fairground")) return; MiniGamePlaces places = MiniGamePlaces.Load(); if (places == null) { l.Fail("no places: run the spacing check first"); l.Finish(); return; }
            float lawn = l.TopOf(new Vector3(700f, -100f, 180f), 120f); l.Root.position = new Vector3(760f, lawn, PathZ); var all = new Bounds(); int made = 0;
            foreach (MiniGamePlaces.Place p in places.places.Where(p => p.fair))
            {
                GameObject game = l.Scene.GetRootGameObjects().FirstOrDefault(g => g.name.StartsWith(p.game + " (D-")); if (!l.Check(game != null, p.game + " stands in the fairground")) continue;
                Bounds b = MiniGameLanding.Box(game.transform); foreach (Collider c in game.GetComponentsInChildren<Collider>()) b.Encapsulate(c.bounds); if (made++ == 0) all = b; else all.Encapsulate(b);
                bool south = b.center.z < PathZ; Vector3 toPath = south ? Vector3.forward : Vector3.back; float back = south ? b.min.z : b.max.z, front = south ? b.max.z : b.min.z;
                Transform on = l.Child(p.game, l.Root, new Vector3(b.center.x, lawn, b.center.z), Quaternion.LookRotation(toPath));
                GameObject booth = l.Place(Booth, on, "Booth"); if (booth == null) break; foreach (Collider c in booth.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                booth.transform.rotation = on.rotation; booth.transform.localScale *= BoothHigh / MiniGameLanding.Box(booth.transform).size.y; Bounds k = MiniGameLanding.Box(booth.transform); booth.transform.position += new Vector3(b.center.x - k.center.x, lawn - k.min.y, back - toPath.z * (k.extents.z + 1.5f) - k.center.z);
                Sign(l, on, p.game, new Vector3(b.min.x - 2.5f, lawn, front + toPath.z * 2f), toPath);
            }
            if (made == 0) { l.Finish(); return; }
            foreach (float x in new[] { all.min.x - 14f, all.max.x + 14f }) foreach (float z in new[] { PathZ - 15f, PathZ + 15f }) Alive(l, Stand(l, Flag + (z < PathZ ? "1" : "2") + ".prefab", new Vector3(x, lawn, z), 14f), 0f, new Vector3(1.5f, 4f, 1.5f), 3.2f);
            Sign(l, l.Root, "Fairground", new Vector3(all.min.x - 14f, lawn, PathZ - 11f), Vector3.left);
            GameObject up = Stand(l, Balloon + "1.prefab", new Vector3(all.center.x, lawn + 70f, PathZ), 42f); Alive(l, up, 2.2f, new Vector3(1.5f, 14f, 1.5f), 9f); if (up != null) l.Say($"the balloon over it: {MiniGameLanding.Box(up.transform)}");
            l.Picture("fair-in", new Vector3(all.min.x - 45f, lawn + 12f, PathZ - 4f), new Vector3(all.center.x, lawn + 2f, PathZ), 60f); l.Picture("fair-above", new Vector3(all.center.x - 60f, lawn + 95f, all.max.z + 60f), new Vector3(all.center.x, lawn, PathZ), 60f); l.Picture("fair-far", new Vector3(500f, lawn + 10f, 140f), new Vector3(720f, lawn + 25f, 150f), 60f);
            l.Finish();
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

        private static void Sign(MiniGameLanding l, Transform parent, string words, Vector3 foot, Vector3 toward)
        {
            Transform on = l.Child("Sign " + words, parent, foot, Quaternion.LookRotation(toward)); Material wood = l.Paint("FairWood", new Color(0.72f, 0.5f, 0.32f), 0.2f), board = l.Paint("FairNavy", new Color(0.13f, 0.2f, 0.36f), 0.2f);
            void Part(string name, Vector3 at, Vector3 size, Material m) { Transform t = l.Block(name, on); if (t == null) return; t.localPosition = at; t.localScale = size; foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; }
            float wide = Mathf.Max(4.2f, words.Length * 0.52f + 1f); Part("Post", new Vector3(0f, SignHigh * 0.5f, -0.2f), new Vector3(0.35f, SignHigh, 0.35f), wood); Part("Board", new Vector3(0f, SignHigh - 0.8f, 0.1f), new Vector3(wide, 1.5f, 0.2f), board);
            var post = on.gameObject.AddComponent<BoxCollider>(); post.center = new Vector3(0f, SignHigh * 0.5f, -0.2f); post.size = new Vector3(0.4f, SignHigh, 0.4f);
            var text = new GameObject("Words").AddComponent<TextMeshPro>(); text.transform.SetParent(on, false); text.transform.localPosition = new Vector3(0f, SignHigh - 0.8f, 0.22f); text.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Resources/HUD/Fredoka SDF.asset"); text.text = words; text.color = new Color(1f, 0.96f, 0.86f); text.alignment = TextAlignmentOptions.Center; text.rectTransform.sizeDelta = new Vector2(wide - 0.4f, 1.3f); text.enableAutoSizing = true; text.fontSizeMin = 2f; text.fontSizeMax = 9f;
        }
    }
}
#endif
