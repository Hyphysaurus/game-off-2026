#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The garage climb (D-0558), toy size: bounce pads and planks up the south wall, a beam under the ceiling, and a star on top of the
    /// rolled-up garage door. Every jump is flown here with the toy's own numbers first. After Land Garage. Re-run safe.</summary>
    public static class GarageClimbLander
    {
        private const float Floor = CourseBuilder.GarageY, Gravity = 25f, Jump = 2f, Pace = 7f, Beam = 99.2f, Door = 100f;

        [MenuItem("Shift Jam/House/Land Garage Climb (D-0558)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Climb"); if (!l.Open("Garage Climb")) return;
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/Downstairs/Down_Stair.mat"); Material pad = l.Paint("ClimbPad", new Color(0.96f, 0.36f, 0.22f), 0.4f), rim = l.Paint("ClimbRim", new Color(0.98f, 0.8f, 0.2f), 0.3f), iron = l.Paint("ClimbIron", new Color(0.25f, 0.28f, 0.32f), 0.45f);
            if (!l.Check(wood != null, "the planks' wood")) { l.Finish(); return; }
            float bench = 0f; foreach (RaycastHit h in Physics.RaycastAll(new Vector3(10f, Floor + 60f, -112f), Vector3.down, 62f, ~0, QueryTriggerInteraction.Ignore)) bench = Mathf.Max(bench, h.point.y - Floor);
            if (!l.Check(bench > 8f && bench < 34f, $"the workbench is {bench:F1} high")) { l.Finish(); return; }

            float edge = 20f; for (float x = 20f; x > -12f; x -= 0.25f) if (Physics.RaycastAll(new Vector3(x, Floor + 60f, -84f), Vector3.down, 62f, ~0, QueryTriggerInteraction.Ignore).Any(h => Mathf.Abs(h.point.y - Floor - bench) < 0.4f)) edge = x; l.Say($"its near edge at x {edge:F1}");
            const float Spare = 6f;   // how far over its goal a pad throws: the time to steer in
            Vector3 P(float x, float high, float z) => new Vector3(x, Floor + high, z);
            GameObject Box(string name, Vector3 top, Vector3 size, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(l.Root, false); g.transform.position = top - Vector3.up * (size.y * 0.5f); g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; return g; }
            Vector3 Plank(float x, float wide, float high) { Vector3 top = P(x, high, -124.5f); Box("Plank", top, new Vector3(wide, 0.8f, 7f), wood); foreach (float s in new[] { -1f, 1f }) Box("Bracket", P(x + s * (wide * 0.5f - 1.2f), high - 0.8f, -126.2f), new Vector3(0.5f, 2.4f, 3.4f), iron); return top; }
            void Pad(Vector3 at, float high, bool soft = false)
            {
                Transform on = l.Child("Bounce pad", l.Root, at, Quaternion.identity); Transform look = l.Child("Look", on, at, Quaternion.identity);
                void Disc(string n, float wide, float tall, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = n; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(look, false); g.transform.localScale = new Vector3(wide, tall * 0.5f, wide); g.transform.localPosition = Vector3.up * (tall * 0.5f); g.GetComponent<Renderer>().sharedMaterial = m; }
                Disc("Rim", 4.2f, 0.3f, rim); Disc("Top", 3.4f, 0.45f, pad); on.gameObject.layer = 2;
                var box = on.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 0.5f; box.size = new Vector3(3.2f, 1f, 3.2f);
                l.Set(on.gameObject.AddComponent<LaunchPad>(), ("height", high), ("visual", look), ("softLanding", soft), ("anySize", false), ("requiredSize", ShiftSize.Toy));
            }
            void Back(string name, Vector3 at, Vector3 size, float yaw)
            {
                Transform t = l.Child("Checkpoint " + name, l.Root, at, Quaternion.Euler(0f, yaw, 0f)); t.gameObject.layer = 2; var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 1.5f; box.size = size;
                l.Set(t.gameObject.AddComponent<Checkpoint>(), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("repeat", true));
            }

            // up to the workbench, up to the first planks, up to the second, up to the beam
            float a = bench + 20f, b = Mathf.Max(a + 1.3f * 3f + 19f, CourseBuilder.ToolWayHigh + 4.5f), c = b + 1.3f * 2f;   // D-0567: the second row hangs over the way into the Tool Room, clear of a life-size head
            Vector3 p0 = P(edge - 3.2f, 0f, -84f), p1 = P(9f, bench, -119f);
            Vector3 a1 = Plank(-2f, 14f, a), a2 = Plank(-17f, 11f, a + 1.3f), a3 = Plank(-30f, 11f, a + 2.6f), a4 = Plank(-43f, 11f, a + 3.9f), b1 = Plank(-57f, 11f, b), b2 = Plank(-70f, 11f, b + 1.3f), b3 = Plank(-83f, 11f, c), top = Plank(-97f, 10f, Beam);
            Vector3 p2 = a4 + Vector3.left * 3.4f, p3 = b3 + Vector3.left * 3.4f;
            Pad(p0, bench + Spare); Pad(p1, a - bench + Spare); Pad(p2, b - a - 3.9f + Spare); Pad(p3, Beam - c + Spare);
            var walk = new List<(float z0, float z1)> { (-121f, -101f), (-98f, -79f), (-76f, -52.4f) }; foreach (var (z0, z1) in walk) Box("Beam", P(-97f, Beam, (z0 + z1) * 0.5f), new Vector3(3f, 0.8f, z1 - z0), wood);
            foreach (float z in new[] { -103f, -96f, -81f, -74f }) Box("Hanger", P(-97f, 129f, z), new Vector3(0.35f, 0.35f, 0.35f), iron);
            foreach (float z in new[] { -103f, -96f, -81f, -74f }) foreach (float s in new[] { -1.3f, 1.3f }) { GameObject rod = Box("Rod", P(-97f + s, 129f, z), new Vector3(0.2f, 129f - Beam + 0.4f, 0.2f), iron); Object.DestroyImmediate(rod.GetComponent<Collider>()); }
            Back("bench", P(8f, bench, -100f), new Vector3(18f, 3f, 34f), 180f); Back("first planks", a4 + Vector3.right * 2f, new Vector3(4f, 3f, 6f), -90f); Back("second planks", b3 + Vector3.right * 2f, new Vector3(4f, 3f, 6f), -90f); Back("beam", top + Vector3.right * 1f, new Vector3(7f, 3f, 6f), 0f); Back("door", P(-97f, Door, -48f), new Vector3(12f, 3f, 6f), 0f);
            Vector3 prize = P(-76f, Door + 1.8f, 38f), off = P(-46f, Door, 26f);
            l.Star("garage-door", "Top of the garage door", "Garage"); YardQuestLander.Star(l.Root, "garage-door", prize, YardQuestLander.StarMesh(), YardQuestLander.Lit("Yard_Gold", new Color(1f, 0.8f, 0.2f), new Color(0.9f, 0.65f, 0.1f)));
            Transform big = l.Root.Find("Star garage-door"); if (l.Check(big != null, "the star")) { big.Find("Look").localScale = Vector3.one * 2.2f; big.position += Vector3.up * 1.2f; big.GetComponent<SphereCollider>().radius = 3f; }
            Pad(off, 2.5f, true);   // the way down: whoever hops off from here lands softly

            // ---- flown first
            Physics.SyncTransforms();
            l.Check(Solid(p0, "the floor pad"), "floor under the first pad"); 
            bool Solid(Vector3 at, string _) => Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, 0.7f, ~0, QueryTriggerInteraction.Ignore);
            Fly(l, "floor to the bench", p0, P(edge + 1.2f, bench, -84f), bench + Spare); Fly(l, "bench to the first plank", p1, new Vector3(3.8f, a1.y, -122.5f), a - bench + Spare);
            Fly(l, "plank 1 to 2", a1 + Vector3.left * 6.5f, a2 + Vector3.right * 4.6f, Jump); Fly(l, "plank 2 to 3", a2 + Vector3.left * 5.1f, a3 + Vector3.right * 4.6f, Jump); Fly(l, "plank 3 to 4", a3 + Vector3.left * 5.1f, a4 + Vector3.right * 4.6f, Jump);
            Fly(l, "up to the second row", p2, b1 + Vector3.right * 4.4f, b - a - 3.9f + Spare); Fly(l, "plank 5 to 6", b1 + Vector3.left * 5.1f, b2 + Vector3.right * 4.6f, Jump); Fly(l, "plank 6 to 7", b2 + Vector3.left * 5.1f, b3 + Vector3.right * 4.6f, Jump);
            Fly(l, "up to the beam", p3, top + Vector3.right * 4f, Beam - c + Spare); Fly(l, "beam gap 1", P(-97f, Beam, -101.4f), P(-97f, Beam, -97f), Jump); Fly(l, "beam gap 2", P(-97f, Beam, -79.4f), P(-97f, Beam, -75f), Jump); Fly(l, "beam to the door", P(-97f, Beam, -54f), P(-97f, Door, -50.5f), Jump);
            bool path = true; for (float t = 0f; t <= 1f; t += 0.02f) { Vector3 at = Vector3.Lerp(P(-97f, Door, -49f), new Vector3(prize.x, Floor + Door, prize.z), t); path &= Physics.Raycast(at + Vector3.up, Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore) || Physics.CheckSphere(at, 0.9f); path &= !Physics.CheckCapsule(at + Vector3.up * 0.7f, at + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore); }
            l.Check(path, "the door's top can be walked to the star"); l.Check(MiniGameLanding.RoomAt(prize) == "Garage", "the star counts as the garage's");
            Component box2 = GameStops.All().FirstOrDefault(g => g.transform.root.name.StartsWith("Box Pushing (D-")); l.Check(box2 != null && GameStops.Stand(box2, ShiftSize.Toy, 1f, box2.transform.root, out _, out _), "Box Pushing still has its room");

            l.Picture("climb-all", new Vector3(-60f, -95f, 20f), new Vector3(-45f, -100f, -128f), 85f); l.Picture("climb-start", new Vector3(-14f, -150f, -66f), new Vector3(4f, -120f, -122f), 75f); l.Picture("climb-beam", new Vector3(-92f, Floor + Beam + 5f, -126f), new Vector3(-97f, Floor + Beam, -60f), 70f); l.Picture("climb-star", new Vector3(-92f, Floor + Door + 5f, 4f), prize, 60f);
            l.Finish();
        }

        /// <summary>From one place to another in one leap of so many units: high enough, no faster than the toy runs, and nothing in the way.</summary>
        private static void Fly(MiniGameLanding l, string name, Vector3 from, Vector3 to, float leap)
        {
            float up = Mathf.Sqrt(2f * Gravity * leap), rise = to.y - from.y; if (rise > leap - 0.25f) { l.Fail($"{name}: rises {rise:F1}, the leap is {leap:F1}"); return; }
            float time = (up + Mathf.Sqrt(up * up - 2f * Gravity * rise)) / Gravity; Vector3 flat = to - from; flat.y = 0f; float over = rise > 0.5f ? (up - Mathf.Sqrt(up * up - 2f * Gravity * (rise + 0.1f))) / Gravity : 0f;   // steering in only once it is above the edge
            float pace = flat.magnitude / Mathf.Max(0.05f, leap > Jump ? time - over : time); string hit = "";
            for (float t = 0.04f; t < time - 0.03f; t += 0.02f)
            {
                float go = leap > Jump ? Mathf.Clamp01((t - over) / (time - over)) : t / time; Vector3 at = from + flat * go + Vector3.up * (up * t - 0.5f * Gravity * t * t);
                foreach (Collider c in Physics.OverlapCapsule(at + Vector3.up * 0.42f, at + Vector3.up * 1.4f, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!hit.Contains(c.name)) hit += $" {c.name} at {at:F1}";
            }
            l.Check(pace <= Pace && hit.Length == 0, $"{name}: {flat.magnitude:F1} across, {rise:F1} up, needs a pace of {pace:F1} of {Pace}" + (hit.Length > 0 ? "; hits" + hit : ""));
        }
    }
}
#endif
