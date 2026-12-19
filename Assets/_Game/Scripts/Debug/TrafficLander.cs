#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands cross the road in the playroom (D-0500). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class TrafficLander
    {
        private const string Toys = "Assets/_Imports/ithappy/Playroom/Prefabs/Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Cross The Traffic (D-0500)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Traffic");
            if (!l.Open("Cross The Traffic (D-0500)")) return;
            var s = l.Settings<TrafficSettings>(TrafficSettings.ResourceName); l.Cue(s, "start", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "over", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "bump", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Cross the traffic", "Playroom"); const float Deep = TrafficRun.Deep, Wide = TrafficRun.Loop + 3.6f; Vector3 middle = l.Free(new Vector3(440f, 0f, -120f), new Vector2(Wide * 0.5f + 0.5f, Deep * 0.5f + 0.8f), 30f, 260f); if (!l.Ok) { l.Finish(); return; } l.Root.position = middle - Vector3.forward * (Deep * 0.5f); Vector3 o = l.Root.position;

            Material tar = l.Paint("JamGround", new Color(0.3f, 0.32f, 0.36f), 0.15f), grass = l.Paint("KeeperGrass", new Color(0.3f, 0.62f, 0.3f), 0.1f), white = l.Paint("FlipWhite", new Color(0.93f, 0.93f, 0.9f), 0.5f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f);
            GameObject Flat(string name, float z, float up, Vector2 size, Material m, float x = 0f) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(l.Root, false); g.transform.localPosition = new Vector3(x, up, z); g.transform.localScale = new Vector3(size.x, 0.04f, size.y); g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Flat("Road", Deep * 0.5f, 0.02f, new Vector2(TrafficRun.Loop, Deep), tar); for (int i = 0; i < 3; i++) Flat("Safe strip", TrafficRun.StripAt(i), 0.04f, new Vector2(TrafficRun.Half * 2f, TrafficRun.Kerb), grass);
            foreach (int lane in new[] { 1, 2, 4 }) for (int i = 0; i < 6; i++) Flat("Dash", TrafficRun.LaneAt(lane) - TrafficRun.Lane * 0.5f, 0.04f, new Vector2(1.3f, 0.14f), white, (i - 2.5f) * 2.7f);
            // the cars turn round unseen inside the garages at both ends
            for (int lane = 0; lane < TrafficRun.Lanes; lane++) foreach (float x in new[] { -TrafficRun.Loop * 0.5f, TrafficRun.Loop * 0.5f }) { Transform b = l.Block("Garage", l.Root); b.localPosition = new Vector3(x, 1.05f, TrafficRun.LaneAt(lane)); b.localScale = new Vector3(3.5f, 2.1f, TrafficRun.Lane - 0.1f); b.gameObject.AddComponent<BoxCollider>(); GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube); door.name = "Door"; Object.DestroyImmediate(door.GetComponent<Collider>()); door.transform.SetParent(l.Root, false); door.transform.localPosition = new Vector3(x - Mathf.Sign(x) * 1.76f, 0.75f, TrafficRun.LaneAt(lane)); door.transform.localScale = new Vector3(0.05f, 1.5f, 1.9f); door.GetComponent<MeshRenderer>().sharedMaterial = tar; }
            var cars = new Object[s.cars.Sum()]; string[] prefabs = { "Car_01", "Car_02", "Car_03", "Car_04", "Car_05", "Car_06" };
            for (int lane = 0, n = 0; lane < TrafficRun.Lanes; lane++) for (int c = 0; c < s.cars[lane]; c++, n++)
            {
                Transform t = l.Child("Car " + (n + 1), l.Root, o, Quaternion.identity); GameObject g = l.Place(Toys + prefabs[n % prefabs.Length] + ".prefab", t); if (g == null) { l.Finish(); return; }
                foreach (Component x in g.GetComponentsInChildren<Component>().Where(x => x is Collider || x is Rigidbody || x is MonoBehaviour).OrderBy(x => x is Rigidbody ? 1 : 0)) if (x != null && x.GetComponent<Light>() == null) Object.DestroyImmediate(x); foreach (Light lamp in g.GetComponentsInChildren<Light>()) lamp.gameObject.SetActive(false);
                Bounds b = MiniGameLanding.Box(g.transform); g.transform.localScale *= Mathf.Min(TrafficRun.CarLong / b.size.z, TrafficRun.CarWide / b.size.x); b = MiniGameLanding.Box(g.transform); g.transform.position += t.position - new Vector3(b.center.x, b.min.y, b.center.z); if (n < 6) l.Say($"{prefabs[n]} is {b.size:F1}"); cars[n] = t; TrafficGame.Pose(t, s, lane, TrafficRun.CarAt(s, lane, c, 0f));
            }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 2f, Deep * 0.5f); area.size = new Vector3(TrafficRun.Half * 2f, 4f, Deep + 1.4f); l.Set(play.gameObject.AddComponent<TrafficGame>(), ("near", l.Root), ("cars", cars));

            string[] names = { "looks at every lane, at a sprint", "looks at every lane, walking", "looks only before the first lane", "just runs" }; for (int k = 0; k < 4; k++) { int star = 0; float n = 0f, time = 0f; for (int seed = 0; seed < 200; seed++) { TrafficRun r = Play(s, seed, k, out float t); n += r.Crossed / 200f; time += t / 200f; if (r.Won) star++; } l.Say($"{names[k]}: the star {star} of 200, {n:F1} crossings, {time:F0} s"); if (k == 0) l.Check(star >= 150, "looking wins the star"); if (k == 3) l.Check(star <= 50, "running blindly seldom does"); }
            l.Picture("traffic_view", o + new Vector3(-8f, 11f, 32f), o + new Vector3(0f, 0.5f, 11f), 60f); l.Picture("traffic_toy", o + new Vector3(0f, 3.4f, -3.5f), o + new Vector3(0f, 0.8f, 7f), 60f); l.Picture("traffic_room", o + new Vector3(-22f, 18f, 42f), o + new Vector3(0f, 0f, 8f), 60f); l.Finish();
        }

        private static TrafficRun Play(TrafficSettings s, int seed, int kind, out float time)
        {
            var run = new TrafficRun(s); var dice = new System.Random(seed); const float Dt = 1f / 60f; float speed = kind == 1 ? 7.75f : 12.2f, wait = (float)dice.NextDouble() * 3f; Vector3 p = new Vector3(0f, 0f, TrafficRun.StripAt(0)); int at = 0;   // the place along the way it stands at
            var stops = new System.Collections.Generic.List<float> { TrafficRun.StripAt(0) }; for (int i = 0; i < TrafficRun.Lanes; i++) { if (i == TrafficRun.Before) stops.Add(TrafficRun.StripAt(1)); if (i > 0 && i != TrafficRun.Before) stops.Add(TrafficRun.LaneAt(i) - TrafficRun.Lane * 0.5f); } stops.Add(TrafficRun.StripAt(2)); stops.Sort(); bool back = false, goes = false;
            for (time = 0f; time < 240f && !run.Over; time += Dt)
            {
                wait -= Dt; int to = at + (back ? -1 : 1); if (to < 0 || to >= stops.Count) { back = !back; continue; }
                if (!goes && wait <= 0f) { bool strip = Mathf.Abs(stops[at] - TrafficRun.StripAt(0)) < 0.1f || Mathf.Abs(stops[at] - TrafficRun.StripAt(1)) < 0.1f || Mathf.Abs(stops[at] - TrafficRun.StripAt(2)) < 0.1f; goes = kind == 3 || (kind == 2 && !strip) || Clear(s, run, stops[at], stops[to], speed); }
                if (goes) { p.z = Mathf.MoveTowards(p.z, stops[to], speed * Dt); if (Mathf.Abs(p.z - stops[to]) < 0.01f) { at = to; goes = false; wait = 0.05f + (float)dice.NextDouble() * 0.15f; } }
                TrafficRun.Event e = run.Tick(Dt, p); if (e == TrafficRun.Event.Bump) { p.z = TrafficRun.StripAt(run.Strip); at = stops.FindIndex(z => Mathf.Abs(z - p.z) < 0.1f); goes = false; wait = 0.5f + (float)dice.NextDouble(); back = run.Crossed % 2 == 1; }
            }
            return run;
        }
        private static bool Clear(TrafficSettings s, TrafficRun run, float from, float to, float speed)
        {
            for (int lane = 0; lane < TrafficRun.Lanes; lane++)
            {
                float z = TrafficRun.LaneAt(lane), reach = TrafficRun.CarWide * 0.5f + TrafficRun.Body; if (z < Mathf.Min(from, to) || z > Mathf.Max(from, to)) continue;
                float first = Mathf.Max(0f, Mathf.Abs(z - from) - reach) / speed, last = (Mathf.Abs(z - from) + reach) / speed + 0.08f; for (int c = 0; c < s.cars[lane]; c++) for (float t = first; t <= last; t += 0.02f) { float x = Mathf.Repeat(run.Car(lane, c) + s.lanes[lane] * run.Pace * t + TrafficRun.Loop * 0.5f, TrafficRun.Loop) - TrafficRun.Loop * 0.5f; if (Mathf.Abs(x) < TrafficRun.CarLong * 0.5f + TrafficRun.Body + 0.2f) return false; }
            }
            return true;
        }
    }
}
#endif
