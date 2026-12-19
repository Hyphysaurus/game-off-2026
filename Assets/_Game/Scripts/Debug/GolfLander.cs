#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands floor golf in the playroom (D-0444): looks for open places on the real floor and keeps the holes a robot
    /// can finish. Re-run safe: replaces its own root; after furniture has moved, run it again and the course is checked anew.</summary>
    public static class GolfLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const int Holes = 5;
        private static readonly Color[] Flags = { new Color(0.9f, 0.2f, 0.2f), new Color(1f, 0.78f, 0.15f), new Color(0.2f, 0.65f, 0.3f), new Color(0.2f, 0.45f, 0.9f), new Color(0.6f, 0.35f, 0.85f) };

        [MenuItem("Shift Jam/Mini Games/Land Golf (D-0444)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Golf");
            if (!l.Open("Floor Golf (D-0444)")) return;
            var s = l.Settings<GolfSettings>(GolfSettings.ResourceName);
            l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "wall", Sfx + "Toys/Ball_Bounce_v2.wav"); l.Cue(s, "hole", Sfx + "UI/UI_Confirm_v2.wav");
            l.Cue(s, "lost", Sfx + "UI/Error_v2.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Star(s.star, "Floor golf", "Playroom");
            l.Root.position = l.Free(new Vector3(440f, 0f, -190f), new Vector2(7f, 7f), 25f, 200f);
            float up = s.size + 0.35f;   // clear of seams and mats
            FlightRun.Look look = FlightGame.Room(s.size, null);
            Physics.SyncTransforms();
            Bounds[] others = l.All.Where(t => t != null && t.parent == null && MiniGameLanding.IsGame(t.name) && t != l.Root).SelectMany(t => t.GetComponentsInChildren<Collider>()).Select(c => c.bounds).ToArray();

            bool Open(Vector3 p) => GolfGame.Floor(p) && !Physics.CheckSphere(p + Vector3.up * 3.5f, 4.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !others.Any(b => b.SqrDistance(p) < 16f)
                && Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit h, 6f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y - l.Root.position.y) < 0.4f;
            var at = new List<Vector3> { l.Root.position + Vector3.up * up }; var pars = new List<int>(); var dice = new System.Random(7); int tried = 0;
            while (at.Count <= Holes && tried < 4000)
            {
                tried++; float a = (float)dice.NextDouble() * Mathf.PI * 2f, far = 45f + at.Count * 8f + (float)dice.NextDouble() * 35f;
                Vector3 from = at[at.Count - 1], p = from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * far;
                if (!Open(p) || at.Any(q => (q - p).magnitude < 30f)) continue;
                bool blocked = look(from, p - from, out _, out _); if (blocked != (at.Count % 2 == 0)) continue;   // every second hole is round something
                int strokes = Play(s, new[] { from, p }, new[] { 9 }, look, 48, 7, 0f, 1, out int lost);
                if (strokes > (blocked ? 4 : 2) || (blocked && strokes < 2) || lost > 0) continue;
                at.Add(p); pars.Add(strokes + 1); l.Say($"hole {pars.Count} at {p}, {far:F0} away, {(blocked ? "round something" : "straight")}: the robot needs {strokes}, par {strokes + 1}");
            }
            if (!l.Check(pars.Count == Holes, $"{pars.Count} holes found on the real floor in {tried} tries")) { l.Finish(); return; }

            // the ball, the holes, the flags
            Transform ball = l.Child("Ball", l.Root, at[0], Quaternion.identity);
            GameObject round = l.Place(Pack + "Prefabs/Toys/Ball_01.prefab", ball); if (round == null) { l.Finish(); return; }
            foreach (Component x in round.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(x);
            foreach (Component x in round.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(x);
            Bounds b0 = MiniGameLanding.Box(round.transform); round.transform.localScale *= s.size * 2f / b0.size.y; b0 = MiniGameLanding.Box(round.transform); round.transform.position += ball.position - b0.center;
            foreach (MeshRenderer r in round.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = l.Paint("GolfBall", new Color(0.97f, 0.97f, 0.95f), 0.5f);
            var places = new List<Object>();
            for (int i = 0; i < at.Count; i++)
            {
                Transform p = l.Child(i == 0 ? "Tee" : "Hole " + i, l.Root, at[i], Quaternion.identity); places.Add(p);
                Flat(l, p, i == 0 ? 5f : 3.6f, up - 0.06f, i == 0 ? l.Glow(Art + "AimLight.mat") : l.Paint("GolfHole", new Color(0.05f, 0.05f, 0.06f), 0.1f));
                if (i == 0) continue;
                Transform pole = l.Block("Pole", p); pole.localPosition = Vector3.up * (5.5f - up); pole.localScale = new Vector3(0.3f, 11f, 0.3f);
                Transform flag = l.Block("Flag", p); flag.localPosition = new Vector3(2.1f, 9.6f - up, 0f); flag.localScale = new Vector3(4f, 2.6f, 0.15f); flag.GetComponentInChildren<Renderer>().sharedMaterial = l.Paint("GolfFlag" + i, Flags[i - 1], 0.2f);
            }
            Transform arrow = l.Child("Arrow", l.Root, at[0], Quaternion.identity);
            Transform shaft = l.Block("Shaft", arrow); shaft.localPosition = Vector3.forward * 6.5f; shaft.localScale = new Vector3(0.7f, 0.12f, 10f); shaft.GetComponentInChildren<Renderer>().sharedMaterial = l.Glow(Art + "AimLight.mat");
            Transform mark = l.Child("Mark", l.Root, at[1] + Vector3.down * (s.size + 0.1f), Quaternion.Euler(90f, 0f, 0f)); mark.localScale = Vector3.one * 0.36f;
            mark.gameObject.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Ring.asset"); mark.gameObject.AddComponent<MeshRenderer>().sharedMaterial = l.Glow(Art + "AimLight.mat");

            Transform view = l.Child("View", l.Root, at[0], Quaternion.identity);
            Transform spot = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 4f; area.size = new Vector3(14f, 8f, 14f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<GolfGame>(), ("session", session), ("view", view), ("ball", ball), ("places", places.ToArray()), ("arrow", arrow), ("mark", mark));
            var so = new SerializedObject(spot.GetComponent<GolfGame>()); SerializedProperty list = so.FindProperty("pars"); list.arraySize = pars.Count; for (int i = 0; i < pars.Count; i++) list.GetArrayElementAtIndex(i).intValue = pars[i]; so.ApplyModifiedPropertiesWithoutUndo();

            // whole courses by players whose hands shake
            int par = pars.Sum(); Physics.SyncTransforms();
            foreach ((float shake, string who) in new[] { (0.02f, "a steady hand"), (0.06f, "an unsteady one"), (0.16f, "a wild one") })
            {
                int under = 0, sum = 0; string all = "";
                for (int seed = 1; seed <= 4; seed++) { int n = Play(s, at.ToArray(), pars.ToArray(), look, 32, 6, shake, seed, out _); sum += n; all += " " + n; if (n <= par) under++; }
                l.Say($"{who}: strokes{all}, par {par}, the star {under} of 4");
                if (shake < 0.03f) l.Check(under >= 2, "par can be played"); if (shake > 0.1f) l.Check(under <= 2, "but not by any hand");
            }
            for (int i = 0; i < 2; i++)
            {
                Vector3 f = (at[i + 1] - at[i]).normalized; ball.position = at[i]; arrow.SetPositionAndRotation(at[i] + Vector3.down * (s.size * 0.7f), Quaternion.LookRotation(f)); mark.position = at[i + 1] + Vector3.down * (s.size + 0.1f);
                l.Picture("golf_" + i, at[i] - f * s.behind + Vector3.up * (s.above + 2f), at[i] + f * 8f, s.fieldOfView);
            }
            ball.position = at[0]; l.Picture("golf_room", at[0] + new Vector3(-60f, 70f, -60f), at[0] + new Vector3(0f, 0f, 10f), 75f);
            arrow.gameObject.SetActive(false); mark.gameObject.SetActive(false);
            l.Finish();
        }

        private static void Flat(MiniGameLanding l, Transform parent, float wide, float down, Material look)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = "Spot"; Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.SetParent(parent, false);
            d.transform.localPosition = Vector3.down * down; d.transform.localScale = new Vector3(wide, 0.03f, wide); var r = d.GetComponent<MeshRenderer>(); r.sharedMaterial = look; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static int Play(GolfSettings s, Vector3[] places, int[] pars, FlightRun.Look look, int ways, int strengths, float shake, int seed, out int lost)
        {
            var run = new GolfRun(s, places, pars, look, GolfGame.Floor); var dice = new System.Random(seed); lost = 0;
            while (!run.Done)
            {
                run.Robot(ways, strengths, out Vector3 way, out float strength);
                float Off() => ((float)dice.NextDouble() - 0.5f) * 2f * shake;
                run.Hit(Quaternion.Euler(0f, Off() * 57.3f, 0f) * way, Mathf.Clamp01(strength * (1f + Off())));
                for (int i = 0; i < 2000 && run.Moving; i++) if (run.Tick(1f / 60f) == GolfRun.Event.Lost) lost++;
            }
            return run.Total;
        }
    }
}
#endif
