#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the treasure detector in the garden (D-0463) and finds the places the toy can walk to. Re-run safe.</summary>
    public static class DetectLander
    {
        private const string Props = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Props/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 2f, Wide = 48f;

        [MenuItem("Shift Jam/Mini Games/Land Treasure Detector (D-0463)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Detect");
            if (!l.Open("Treasure Detector (D-0463)")) return;
            var s = l.Settings<DetectSettings>(DetectSettings.ResourceName);
            l.Cue(s, "beep", Sfx + "UI/UI_Hover_v1.wav"); l.Cue(s, "dig", Sfx + "Toys/SoftToy_Rustle_v1.wav"); l.Cue(s, "found", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Treasure detector", "Garden");
            var wish = new Vector3(560f, 0f, 105f); wish.y = l.TopOf(new Vector3(wish.x, -100f, wish.z), 120f);
            l.Root.position = l.Free(wish, new Vector2(3.5f, 3.5f), 14f, 200f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            // walk out from the post, step by step, over ground a toy can stand on
            var games = l.Scene.GetRootGameObjects().Where(g => g.name.Contains("(D-04") && g.transform != l.Root).SelectMany(g => g.GetComponentsInChildren<Collider>()).Where(c => c.isTrigger).Select(c => c.bounds).ToArray();
            var seen = new Dictionary<(int, int), Vector3> { [(0, 0)] = o }; var open = new Queue<(int, int)>(); open.Enqueue((0, 0)); var places = new List<Vector3>(); int far = Mathf.RoundToInt(Wide / Step);
            while (open.Count > 0)
            {
                var at = open.Dequeue(); Vector3 from = seen[at];
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var to = (at.Item1 + dx, at.Item2 + dz); if (seen.ContainsKey(to) || to.Item1 * to.Item1 + to.Item2 * to.Item2 > far * far) continue;
                    var top = new Vector3(o.x + to.Item1 * Step, from.y + 1.6f, o.z + to.Item2 * Step); if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit, 3.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.85f) continue;
                    if (Mathf.Abs(hit.point.y - from.y) > 0.9f || Mathf.Abs(hit.point.y - o.y) > 1.6f || Physics.CheckCapsule(hit.point + Vector3.up * 0.5f, hit.point + Vector3.up * 1.5f, 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    seen[to] = hit.point; open.Enqueue(to); var box = new Bounds(hit.point + Vector3.up, Vector3.one * 3f); if (MiniGameLanding.RoomAt(hit.point + Vector3.up * 0.9f) == "Garden" && !games.Any(g => g.Intersects(box))) places.Add(hit.point);
                }
            }
            l.Say($"{places.Count} places the toy can walk to within {Wide} of the post"); l.Check(places.Count >= 120, "room enough for a hunt"); if (!l.Ok) { l.Finish(); return; }

            // the post: a detector's dish on a stick, gold so that it is seen from afar
            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Transform pole = l.Child("Post", l.Root, o + Vector3.up * 2f, Quaternion.identity); l.Fit("Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/Wooden_Cylinder_01.prefab", pole, new Vector3(0.6f, 4f, 0.6f)); pole.gameObject.AddComponent<CapsuleCollider>().radius = 0.35f; pole.GetComponent<CapsuleCollider>().height = 4f;
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pad.name = "Pad"; Object.DestroyImmediate(pad.GetComponent<Collider>()); pad.transform.SetParent(l.Root, false); pad.transform.localPosition = Vector3.up * 0.06f; pad.transform.localScale = new Vector3(5f, 0.04f, 5f); pad.GetComponent<MeshRenderer>().sharedMaterial = gold;
            Transform Thing(string prefab, Vector3 at, float size, string name) { Transform t = l.Child(name, l.Root, at, Quaternion.identity); GameObject g = l.Place(Props + prefab + ".prefab", t); if (g == null) return t; foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c); Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= size / Mathf.Max(b.size.x, b.size.y, b.size.z); g.transform.position += at - MiniGameLanding.Box(g.transform).center; return t; }
            Thing("key_001", o + Vector3.up * 5.2f, 2.2f, "Sign"); string[] props = { "crown_001", "diamond_001", "ring_001", "key_002", "coin_001" }; l.Check(s.treasures <= props.Length, "a thing for every treasure");
            var things = new Object[Mathf.Min(s.treasures, props.Length)]; for (int i = 0; i < things.Length; i++) things[i] = Thing(props[i], o + new Vector3(i * 2.4f - 3.6f, 2.4f, -5f), 1.8f, "Treasure " + (i + 1));
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere); lamp.name = "Beep"; Object.DestroyImmediate(lamp.GetComponent<Collider>()); lamp.transform.SetParent(l.Root, false); lamp.transform.localScale = Vector3.one * 0.4f; lamp.transform.position = o + Vector3.up * 7f; lamp.GetComponent<MeshRenderer>().sharedMaterial = gold;
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(7f, 6f, 7f);
            l.Set(play.gameObject.AddComponent<DetectGame>(), ("treasures", things), ("lamp", lamp)); var so = new SerializedObject(play.GetComponent<DetectGame>()); SerializedProperty list = so.FindProperty("places"); list.arraySize = places.Count; for (int i = 0; i < places.Count; i++) list.GetArrayElementAtIndex(i).vector3Value = places[i]; so.ApplyModifiedPropertiesWithoutUndo();

            Vector2[] flat = places.Select(p => new Vector2(p.x, p.z)).ToArray(); string[] names = { "listens to the beeps", "listens badly", "walks about and digs" }; var won = new int[3];
            for (int kind = 0; kind < 3; kind++) { float sum = 0f, time = 0f; for (int seed = 0; seed < 200; seed++) { DetectRun r = Play(s, flat, new Vector2(o.x, o.z), seed, kind); sum += r.Found.Count / 200f; if (r.All) { won[kind]++; time += r.Time; } } l.Say($"{names[kind]}: all found {won[kind]} of 200" + (won[kind] > 0 ? $" after {time / won[kind]:F0} s" : "") + $", {sum:F1} on average"); }
            l.Check(won[0] >= 140, "listening wins the star"); l.Check(won[1] < won[0] && won[2] <= 5, "walking about does not");
            l.Picture("detect_toy", o + new Vector3(4f, 6f, -17f), o + Vector3.up * 2.5f, 55f); l.Picture("detect_garden", o + new Vector3(-30f, 34f, -40f), o, 65f);
            foreach (Object t in things) ((Transform)t).gameObject.SetActive(false); lamp.SetActive(false);
            l.Finish();
        }

        /// <summary>Walks 7.75 a second over open ground; knows only whether the beeps got faster since a moment ago, and how fast they are.</summary>
        private static DetectRun Play(DetectSettings s, Vector2[] spots, Vector2 from, int seed, int kind)
        {
            var run = new DetectRun(s, spots, from, seed); var dice = new System.Random(seed + 1); const float Dt = 1f / 60f; Vector2 at = from; float way = (float)dice.NextDouble() * 360f, ask = 0f, before = float.MaxValue, stand = 0f; Vector2 middle = from;
            while (!run.All && run.Left > 0f)
            {
                float near = run.Near(at, out _); if (stand > 0f) { stand -= Dt; run.Tick(Dt, at); continue; }
                if ((ask -= Dt) <= 0f)
                {
                    ask = kind == 1 ? 0.9f : 0.45f; bool colder = near > before - 0.2f; before = near;
                    if (kind == 2) { way += ((float)dice.NextDouble() - 0.5f) * 160f; if (dice.NextDouble() < 0.12) stand = 0.8f; }
                    else { if (colder) way += 95f + (float)dice.NextDouble() * 50f; if (near < s.reach * (kind == 0 ? 0.85f : 1.3f)) { stand = 0.8f; before = float.MaxValue; } }
                }
                if ((at - middle).magnitude > Wide) way = Mathf.Atan2(middle.x - at.x, middle.y - at.y) * Mathf.Rad2Deg;
                at += new Vector2(Mathf.Sin(way * Mathf.Deg2Rad), Mathf.Cos(way * Mathf.Deg2Rad)) * (7.75f * Dt); run.Tick(Dt, at);
            }
            return run;
        }
    }
}
#endif
