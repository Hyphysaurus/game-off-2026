#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the night watch in the bedroom (D-0481). Re-run safe: replaces its own root.</summary>
    public static class SneakLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private const float Half = 15f, Deep = 5.5f;

        [MenuItem("Shift Jam/Mini Games/Land Night Watch (D-0481)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Sneak");
            if (!l.Open("Night Watch (D-0481)")) return;
            var s = l.Settings<SneakSettings>(SneakSettings.ResourceName);
            l.Cue(s, "take", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "caught", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Night watch", "Bedroom");
            l.Root.position = l.Free(new Vector3(-33f, 0f, -114f), new Vector2(Half + 4f, Deep + 1.6f), 10f, 200f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            var f = new SneakField { pad = new Vector2(-Half - 1f, 0f), lamps = new[] { new Vector2(-5.5f, 6.3f), new Vector2(1.5f, 6.3f), new Vector2(8.5f, 6.3f) }, blocks = new[] { new Vector2(-9.5f, -1f), new Vector2(-3.5f, 1.6f), new Vector2(1.5f, -2.2f), new Vector2(6.5f, 1.2f), new Vector2(11.5f, -1.4f) }, marbles = new[] { new Vector2(-2.5f, -4.3f), new Vector2(4.8f, -4.4f), new Vector2(13.8f, -3.6f) } };
            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), light = l.Glow("Assets/_Game/Art/MiniGames/SneakBeam.mat"), sky = l.Paint("SneakMarble", new Color(0.25f, 0.8f, 1f), 0.8f); light.SetColor("_BaseColor", new Color(1f, 0.92f, 0.55f, 0.4f)); EditorUtility.SetDirty(light); sky.EnableKeyword("_EMISSION"); sky.SetColor("_EmissionColor", new Color(0.1f, 0.45f, 0.6f)); EditorUtility.SetDirty(sky);
            Vector3 At(Vector2 p, float up) => o + new Vector3(p.x, up, p.y);
            GameObject Simple(PrimitiveType kind, string name, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(l.Root, false); g.transform.position = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Simple(PrimitiveType.Cylinder, "Pad", At(f.pad, 0.04f), new Vector3(5f, 0.04f, 5f), gold);
            for (int i = 0; i < f.blocks.Length; i++) { Transform b = l.Child("Block " + (i + 1), l.Root, At(f.blocks[i], 1.25f), Quaternion.identity); l.Fit(Pack + "Prefabs/Toys/Cube_Alphabet_0" + (i % 4 + 1) + ".prefab", b, Vector3.one * 2.4f); b.gameObject.AddComponent<BoxCollider>().size = Vector3.one * 2.4f; b.rotation = Quaternion.Euler(0f, i * 31f % 40f - 20f, 0f); b.position = At(f.blocks[i], 1.2f); }
            var lamps = new Object[3]; var beams = new Object[3]; for (int i = 0; i < 3; i++)
            {
                Transform stand = l.Block("Stand", l.Root); stand.position = At(f.lamps[i], 1f); stand.localScale = new Vector3(1.3f, 2f, 1.3f); stand.gameObject.AddComponent<BoxCollider>();
                Transform lamp = l.Child("Lamp " + (i + 1), l.Root, At(f.lamps[i], 2.65f), Quaternion.identity); GameObject g = l.Place(Pack + "Prefabs/Other/Flashlight_01.prefab", lamp); if (g == null) { l.Finish(); return; } foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
                g.transform.localScale *= 3.2f / MiniGameLanding.Box(g.transform).size.z; g.transform.position += lamp.position - MiniGameLanding.Box(g.transform).center; lamps[i] = lamp;
                var beam = new GameObject("Beam " + (i + 1)); beam.transform.SetParent(l.Root, false); beam.transform.localPosition = Vector3.up * (0.09f + 0.02f * i); beams[i] = beam.AddComponent<MeshFilter>(); var look = beam.AddComponent<MeshRenderer>(); look.sharedMaterial = light; look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; look.receiveShadows = false;
            }
            var marbles = f.marbles.Select((m, i) => (Object)Simple(PrimitiveType.Sphere, "Marble " + (i + 1), At(m, 0.65f), Vector3.one * 1.1f, sky).transform).ToArray();
            Transform play = l.Child("Play", l.Root, At(f.pad, 0f), Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(5.5f, 6f, 5.5f);
            var game = play.gameObject.AddComponent<SneakGame>(); l.Set(game, ("middle", l.Root), ("lamps", lamps), ("beams", beams), ("marbles", marbles), ("far", Half + 14f));
            var so = new SerializedObject(game); SerializedProperty p = so.FindProperty("field"); p.FindPropertyRelative("pad").vector2Value = f.pad; p.FindPropertyRelative("block").floatValue = f.block; void List(string name, Vector2[] v) { SerializedProperty q = p.FindPropertyRelative(name); q.arraySize = v.Length; for (int i = 0; i < v.Length; i++) q.GetArrayElementAtIndex(i).vector2Value = v[i]; } List("lamps", f.lamps); List("blocks", f.blocks); List("marbles", f.marbles); so.ApplyModifiedPropertiesWithoutUndo();

            int careful = 0, straight = 0, hurry = 0; float time = 0f; for (int seed = 0; seed < 40; seed++) { float took = Careful(s, f, seed * 1.7f, 7.75f); if (took > 0f) { careful++; time += took; } } for (int seed = 0; seed < 200; seed++) { if (Straight(s, f, seed * 0.37f, 7.75f)) straight++; if (Straight(s, f, seed * 0.37f, 12.2f)) hurry++; }
            l.Say($"waits for its moment, only walking: unseen {careful} of 40" + (careful > 0 ? $", {time / careful:F0} s" : "") + $"; walks straight through: {straight} of 200; sprints straight through: {hurry} of 200"); l.Check(careful == 40, "there is always a way through unseen"); l.Check(straight <= 20 && hurry <= 60, "running straight through seldom works");
            Physics.SyncTransforms(); foreach (Vector2 m in f.marbles.Append(f.pad)) l.Check(!Physics.CheckCapsule(At(m, 0.8f), At(m, 1.5f), 0.55f, ~0, QueryTriggerInteraction.Ignore), $"room to stand at ({m.x}, {m.y})");
            var run = new float[3]; for (int i = 0; i < 3; i++) { float aim = SneakRun.Aim(s, i, 3f); Vector2 w = SneakRun.Way(aim); ((Transform)lamps[i]).rotation = Quaternion.LookRotation(new Vector3(w.x, -0.18f, w.y)); var mesh = new Mesh(); var v = new List<Vector3> { new Vector3(f.lamps[i].x, 0f, f.lamps[i].y) }; var t = new List<int>(); for (int r = 0; r <= 14; r++) { Vector2 q = SneakRun.Way(aim + Mathf.Lerp(s.narrow, -s.narrow, r / 14f)), to = f.lamps[i] + q * SneakRun.Reach(s, f, f.lamps[i], q); v.Add(new Vector3(to.x, 0f, to.y)); if (r > 0) t.AddRange(new[] { 0, r, r + 1 }); } mesh.SetVertices(v); mesh.SetTriangles(t, 0); ((MeshFilter)beams[i]).sharedMesh = mesh; }
            l.Picture("sneak_pad", o + new Vector3(-Half - 7f, 6f, -2f), o + new Vector3(0f, 0.5f, 0f), 60f); l.Picture("sneak_above", o + new Vector3(0f, 24f, -9f), o, 60f); foreach (Object b in beams) { ((MeshFilter)b).sharedMesh = null; ((MeshFilter)b).gameObject.SetActive(false); }
            l.Finish();
        }

        private static bool Free(SneakField f, Vector2 p) => Mathf.Abs(p.x) <= Half + 2f && p.y <= 4.6f && p.y >= -Deep && f.blocks.All(b => Mathf.Max(Mathf.Abs(b.x - p.x), Mathf.Abs(b.y - p.y)) > 1.9f);

        /// <summary>Looks ahead in time: where it can be, step by step, without standing in the light. The whole way's seconds, or 0.</summary>
        private static float Careful(SneakSettings s, SneakField f, float start, float speed)
        {
            const float Cell = 0.75f; float step = Cell * 1.0f / speed, time = start; Vector2Int at = In(f.pad); Vector2Int In(Vector2 p) => new Vector2Int(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.y / Cell)); Vector2 Out(Vector2Int c) => (Vector2)c * Cell;
            // every place it could be, together with how many marbles it has
            Vector2[] goals = f.marbles.Append(f.pad).ToArray(); var here = new HashSet<(Vector2Int c, int n)> { (at, 0) };
            while (time - start < 60f)
            {
                time += step; var next = new HashSet<(Vector2Int, int)>(); var dark = new Dictionary<Vector2Int, bool>();
                foreach (var (c, n) in here) foreach (Vector2Int w in new[] { Vector2Int.zero, Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    Vector2Int q = c + w; if (!dark.TryGetValue(q, out bool ok)) dark[q] = ok = Free(f, Out(q)) && !SneakRun.Lit(s, f, time, Out(q)); if (!ok) continue;
                    int m = (Out(q) - goals[n]).magnitude <= (n == goals.Length - 1 ? 2.2f : 1.3f) ? n + 1 : n; if (m == goals.Length) return time - start; next.Add((q, m));
                }
                if (next.Count == 0) return 0f; here = next;
            }
            return 0f;
        }
        private static bool Straight(SneakSettings s, SneakField f, float start, float speed)
        {
            var run = new SneakRun(s, f, start); Vector2 at = f.pad; int goal = 0; var way = f.marbles.Append(f.pad).ToArray(); const float Dt = 1f / 60f;
            for (float t = 0f; t < 30f; t += Dt) { at = Vector2.MoveTowards(at, way[goal], speed * Dt); if ((at - way[goal]).magnitude < 0.1f && goal < way.Length - 1) goal++; SneakRun.Event e = run.Tick(Dt, at); if (e == SneakRun.Event.Seen) return false; if (e == SneakRun.Event.Won) return true; } return false;
        }
    }
}
#endif
