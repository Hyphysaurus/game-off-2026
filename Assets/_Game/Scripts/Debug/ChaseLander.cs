#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands catch the rabbit in the bedroom (D-0471) and finds the floor it can run over. Re-run safe.</summary>
    public static class ChaseLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private const float Step = 2f, Wide = 46f;

        [MenuItem("Shift Jam/Mini Games/Land Catch the Rabbit (D-0471)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Chase");
            if (!l.Open("Catch the Rabbit (D-0471)")) return;
            var s = l.Settings<ChaseSettings>(ChaseSettings.ResourceName);
            l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "hop", Sfx + "Toys/SoftToy_Rustle_v1.wav"); l.Cue(s, "caught", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Catch the rabbit", "Bedroom");
            l.Root.position = l.Free(new Vector3(-50f, 0f, -20f), new Vector2(4f, 4f), 12f, 120f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;
            string here = MiniGameLanding.RoomAt(o + Vector3.up * 0.9f); List<Vector3> places = l.Walk(o, Step, Wide, 0.5f, 0.6f).Where(p => MiniGameLanding.RoomAt(p + Vector3.up * 0.9f) == here).ToList(); l.Say($"{places.Count} places it can run to within {Wide} of the start"); if (!l.Check(places.Count >= 250, "room enough for a chase")) { l.Finish(); return; }

            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pad.name = "Pad"; Object.DestroyImmediate(pad.GetComponent<Collider>()); pad.transform.SetParent(l.Root, false); pad.transform.localPosition = Vector3.up * 0.04f; pad.transform.localScale = new Vector3(5f, 0.04f, 5f); pad.GetComponent<MeshRenderer>().sharedMaterial = gold;
            Transform rabbit = l.Child("Rabbit", l.Root, o + Vector3.up * 0.08f, Quaternion.Euler(0f, 200f, 0f)); GameObject g = l.Place(Pack + "Prefabs/Toys/Toy_Rabbit_01.prefab", rabbit); if (g == null) { l.Finish(); return; }
            foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
            g.transform.localScale *= 2.6f / MiniGameLanding.Box(g.transform).size.y; Bounds b = MiniGameLanding.Box(g.transform); g.transform.position += rabbit.position - new Vector3(b.center.x, b.min.y, b.center.z);
            Transform pointer = l.Child("Pointer", l.Root, o + Vector3.up * 4.4f, Quaternion.identity); l.Fit(Pack + "Prefabs/Wooden_Toys/Wooden_Cone_01.prefab", pointer, new Vector3(0.8f, 1.1f, 0.8f)); foreach (Renderer r in pointer.GetComponentsInChildren<Renderer>()) r.sharedMaterial = gold; pointer.rotation = Quaternion.Euler(180f, 0f, 0f);
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(7f, 6f, 7f);
            var game = play.gameObject.AddComponent<ChaseGame>(); l.Set(game, ("step", Step), ("rabbit", rabbit), ("pointer", pointer)); var so = new SerializedObject(game); SerializedProperty list = so.FindProperty("places"); list.arraySize = places.Count; for (int i = 0; i < places.Count; i++) list.GetArrayElementAtIndex(i).vector3Value = places[i]; so.ApplyModifiedPropertiesWithoutUndo();

            var ground = new ChaseGround(places.ToArray(), Step); string[] names = { "sprints after it", "sprints, with pauses", "only walks", "stands" }; float[] speeds = { 12.2f, 12.2f, 7.75f, 0f }; var won = new int[4];
            for (int kind = 0; kind < 4; kind++) { float sum = 0f, time = 0f; for (int seed = 0; seed < 60; seed++) { ChaseRun r = Play(s, ground, o, seed, speeds[kind], kind == 1); sum += r.Caught / 60f; if (r.Won) { won[kind]++; time += r.Time; } } l.Say($"{names[kind]}: won {won[kind]} of 60" + (won[kind] > 0 ? $" after {time / won[kind]:F0} s" : "") + $", {sum:F1} catches on average"); }
            l.Check(won[0] >= 45, "a good chase wins the star"); l.Check(won[3] == 0 && won[2] <= 15, "ambling does not");
            l.Picture("chase_toy", o + new Vector3(7f, 5f, -11f), o + Vector3.up * 1.8f, 50f); l.Picture("chase_room", o + new Vector3(-26f, 22f, -34f), o, 60f); pointer.gameObject.SetActive(false);
            l.Finish();
        }

        /// <summary>Runs over the same floor, always the shortest way to where the rabbit is.</summary>
        private static ChaseRun Play(ChaseSettings s, ChaseGround g, Vector3 from, int seed, float speed, bool pauses)
        {
            var run = new ChaseRun(s, g, from, seed); const float Dt = 1f / 60f; int at = 0, to; float near = float.MaxValue; for (int i = 0; i < g.Places.Length; i++) { float d = (g.Places[i] - from).sqrMagnitude; if (d < near) { near = d; at = i; } } to = at; float way = 0f; var far = new int[g.Places.Length]; var open = new Queue<int>();
            for (int n = 0; !run.Over; n++)
            {
                Vector3 me = Vector3.Lerp(g.Places[at], g.Places[to], way); run.Tick(Dt, me); if (pauses && n % 240 < 60) continue; float go = speed * Dt, span = Mathf.Max(0.01f, (g.Places[to] - g.Places[at]).magnitude); if (at != to) { way += go / span; if (way < 1f) continue; at = to; way = 0f; }
                if (speed <= 0f) continue; for (int i = 0; i < far.Length; i++) far[i] = int.MaxValue; far[run.Place] = 0; open.Clear(); open.Enqueue(run.Place);
                while (open.Count > 0 && far[at] == int.MaxValue) { int p = open.Dequeue(); foreach (int q in g.Beside[p]) if (far[q] == int.MaxValue) { far[q] = far[p] + 1; open.Enqueue(q); } }
                int best = far[at]; foreach (int q in g.Beside[at]) if (far[q] < best) { best = far[q]; to = q; }
            }
            return run;
        }
    }
}
#endif
