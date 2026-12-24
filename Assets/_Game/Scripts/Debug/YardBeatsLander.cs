#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Three beats with ithappy pieces (D-0551): bouncing mushrooms up to a star, a gem hunt that opens a chest, a lost
    /// kitten to lead to its basket. Also dresses the quest's stepping stones with rocks and its hollow box with logs.
    /// Re-run safe. After Land Backyard Quest.</summary>
    public static class YardBeatsLander
    {
        private const string RootName = "Yard Beats (D-0551)", QuestRoot = "Yard Quest (D-0550)";
        private const string Fantasy = "Assets/ithappy/Fantasy_FREE/Prefabs/", Inferno = "Assets/ithappy/Inferno_World_Free/Prefabs/", Animals = "Assets/ithappy/Animals_FREE/Prefabs/";
        private const float Lawn = -160.3f;

        [MenuItem("Shift Jam/Grounds/Land Backyard Beats (D-0551)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Beats");
            if (!l.Open(RootName)) return;
            Physics.SyncTransforms();
            Mesh star = YardQuestLander.StarMesh();
            var gold = YardQuestLander.Lit("Yard_Gold", new Color(1f, 0.8f, 0.2f), new Color(0.9f, 0.65f, 0.1f));
            foreach (var (id, title) in new[] { ("yard-mushrooms", "Mushroom bounce"), ("yard-chest", "Five gems"), ("yard-kitten", "Kitten home") })
                l.Star(id, title, "Garden");

            // ---- mushrooms: each bounce reaches the next cap, the last one the star
            Vector3 from = YardQuestLander.Free(new Vector3(-60f, Lawn, -1050f), new Vector3(16f, 12f, 8f));
            if (l.Check(from != Vector3.zero, $"room for the mushrooms at {from:F0}"))
            {
                Transform grove = l.Child("Mushroom grove", l.Root, from, Quaternion.identity);
                float[] tops = { 1.6f, 6.5f, 11.5f };
                float x = -8f;
                var caps = new List<Vector3>();
                for (int i = 0; i < 3; i++)
                {
                    Vector3 size = new Vector3(5.5f, tops[i], 5.5f), at = from + new Vector3(x, 0f, 0f);
                    Fit(Fantasy + $"fabulous_mushroom_00{i + 1}.prefab", grove, at + Vector3.up * tops[i] * 0.5f, size);
                    Invisible(grove, "Cap " + i, at + Vector3.up * (tops[i] - 0.15f), new Vector3(5f, 0.3f, 5f));
                    var pad = l.Child("Bounce " + i, grove, at + Vector3.up * (tops[i] + 0.6f), Quaternion.identity);
                    var box = pad.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(4.2f, 1.2f, 4.2f);
                    pad.gameObject.layer = 2;
                    l.Set(pad.gameObject.AddComponent<LaunchPad>(), ("height", i < 2 ? tops[i + 1] - tops[i] + 2.5f : 7f), ("visual", grove.GetChild(grove.childCount - 3)));
                    caps.Add(at + Vector3.up * tops[i]);
                    x += 7f;
                }
                YardQuestLander.Star(grove, "yard-mushrooms", caps[2] + Vector3.up * 6.5f, star, gold);
                l.Picture("beats-mushrooms", from + new Vector3(4f, 14f, -34f), from + Vector3.up * 7f, 50f);
            }

            // ---- five gems about the yard and the chest that wants them
            Vector3 chestAt = YardQuestLander.Free(new Vector3(120f, Lawn, -950f), new Vector3(7f, 6f, 7f));
            if (l.Check(chestAt != Vector3.zero, $"room for the chest at {chestAt:F0}"))
            {
                Transform hunt = l.Child("Gem hunt", l.Root, Vector3.zero, Quaternion.identity);
                Fit(Inferno + "Decorations/ChestBig_001.prefab", hunt, chestAt + Vector3.up * 3f, new Vector3(9f, 6f, 6f));
                Invisible(hunt, "Chest body", chestAt + Vector3.up * 3f, new Vector3(8f, 6f, 5.5f));
                var prize = l.Child("Prize", hunt, chestAt, Quaternion.identity);
                YardQuestLander.Star(prize, "yard-chest", chestAt + new Vector3(0f, 1.8f, -6f), star, gold);
                var light = l.Child("Glow", hunt, chestAt + Vector3.up * 8f, Quaternion.identity).gameObject.AddComponent<Light>();
                light.type = LightType.Point; light.range = 24f; light.color = new Color(1f, 0.8f, 0.3f); light.intensity = 0f; light.shadows = LightShadows.None;
                var gems = new List<Object>();
                Vector2[] wish = { new Vector2(-300f, 440f), new Vector2(560f, 660f), new Vector2(-390f, -1160f), new Vector2(-170f, -560f), new Vector2(340f, -1200f) };
                for (int i = 0; i < wish.Length; i++)
                {
                    Vector3 at = YardQuestLander.Free(new Vector3(wish[i].x, Lawn, wish[i].y), new Vector3(2f, 2f, 2f));
                    if (!l.Check(at != Vector3.zero, $"gem {i + 1} at {at:F0}")) continue;
                    Transform gem = l.Child("Gem " + (i + 1), hunt, at + Vector3.up * 1.4f, Quaternion.identity);
                    gem.gameObject.layer = 2;
                    var touch = gem.gameObject.AddComponent<SphereCollider>(); touch.isTrigger = true; touch.radius = 1.6f;
                    Fit(Inferno + $"Props/Gem_00{i + 1}.prefab", gem, gem.position, new Vector3(1.6f, 2f, 1.6f));
                    gems.Add(gem);
                }
                l.Set(hunt.gameObject.AddComponent<YardHunt>(), ("gems", gems.ToArray()), ("prize", prize.gameObject), ("glow", light));
                l.Picture("beats-chest", chestAt + new Vector3(12f, 14f, -28f), chestAt + Vector3.up * 3f, 45f);
            }

            // ---- the kitten and its basket
            Vector3 lostAt = YardQuestLander.Free(new Vector3(-430f, Lawn, -1060f), new Vector3(2f, 2f, 2f));
            Vector3 homeAt = YardQuestLander.Free(new Vector3(-60f, Lawn, -620f), new Vector3(5f, 3f, 5f));
            if (l.Check(lostAt != Vector3.zero && homeAt != Vector3.zero, $"the kitten at {lostAt:F0}, its basket at {homeAt:F0}"))
            {
                Transform basket = l.Child("Kitten basket", l.Root, homeAt, Quaternion.identity);
                var cushion = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(cushion.GetComponent<Collider>());
                cushion.name = "Cushion"; cushion.transform.SetParent(basket, false);
                cushion.transform.localScale = new Vector3(6f, 0.3f, 6f); cushion.transform.localPosition = Vector3.up * 0.3f;
                cushion.GetComponent<Renderer>().sharedMaterial = YardQuestLander.Lit("Yard_Cushion", new Color(0.8f, 0.25f, 0.3f), Color.black);
                Transform kitten = l.Child("Lost kitten", l.Root, lostAt, Quaternion.identity);
                Fit(Animals + "Kitty_001.prefab", kitten, lostAt + Vector3.up * 1.1f, new Vector3(1.6f, 2.2f, 2.6f), true);
                l.Set(kitten.gameObject.AddComponent<YardKitten>(), ("basket", basket));
                l.Picture("beats-kitten", lostAt + new Vector3(6f, 5f, 9f), lostAt + Vector3.up, 45f);
            }

            // ---- the quest's grey posts become rocks, its boxes logs
            var quest = l.Scene.GetRootGameObjects().FirstOrDefault(g => g.name == QuestRoot);
            if (l.Check(quest != null, "the backyard quest is there"))
            {
                Transform art = l.Child("Dressing", l.Root, Vector3.zero, Quaternion.identity);
                int n = 0;
                foreach (var r in quest.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Stone"))
                {
                    Bounds b = r.bounds;
                    Fit(Inferno + $"Rocks/Stone_00{1 + n++ % 6}.prefab", art, new Vector3(b.center.x, b.max.y - 1.4f, b.center.z), new Vector3(b.size.x * 1.15f, 3f, b.size.z * 1.15f));
                    r.enabled = false;
                }
                int k = 0;
                foreach (var r in quest.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.transform.parent.name == "Hollow log" && (r.name == "Left" || r.name == "Right" || r.name == "Top")))
                {
                    Bounds b = r.bounds;
                    Fit(Fantasy + $"log_00{1 + k++ % 3}.prefab", art, b.center, b.size * 1.1f, false, true);
                    r.enabled = true;   // the box stays behind the logs: no gaps to see out of
                }
                l.Say($"dressed {n} stones and {k} log sides");
            }

            if (l.Ok)
            {
                EditorSceneManager.MarkSceneDirty(l.Scene);
                l.Check(EditorSceneManager.SaveScene(l.Scene), "the scene saved");
                AssetDatabase.SaveAssets();
            }
            Debug.Log(l.Log.ToString() + (l.Ok ? "[Beats] LANDED and saved." : "[Beats] NOT landed: nothing in the scene was saved."));
        }

        /// <summary>The prefab's looks (no colliders, no scripts) filling a box of this size at this middle, its longest side
        /// along the box's longest side. Even: scaled evenly to the height. Turn: laid along the box's longest side.</summary>
        private static Transform Fit(string path, Transform parent, Vector3 middle, Vector3 size, bool even = false, bool turn = false)
        {
            var wrap = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path)).transform;
            wrap.SetParent(parent, false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("[Beats] no prefab " + path); return wrap; }
            var body = Object.Instantiate(prefab, wrap);
            foreach (var c in body.GetComponentsInChildren<Component>().Where(c => c is Collider || c is MonoBehaviour || c is Rigidbody)) Object.DestroyImmediate(c);
            Bounds B() { var rs = body.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
            if (turn)
            {
                Vector3 s = B().size;
                int have = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2, want = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
                Vector3[] axis = { Vector3.right, Vector3.up, Vector3.forward };
                if (have != want && Mathf.Max(s.x, s.y, s.z) > 1.4f * (s.x + s.y + s.z - Mathf.Max(s.x, s.y, s.z)) * 0.5f) body.transform.rotation = Quaternion.FromToRotation(axis[have], axis[want]) * body.transform.rotation;
            }
            Bounds now = B();
            body.transform.position -= now.center - wrap.position;
            wrap.localScale = even ? Vector3.one * (size.y / now.size.y) : new Vector3(size.x / now.size.x, size.y / now.size.y, size.z / now.size.z);
            wrap.position = middle;
            return wrap;
        }

        private static void Invisible(Transform parent, string name, Vector3 at, Vector3 size)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = at;
            go.AddComponent<BoxCollider>().size = size;
        }
    }
}
#endif
