#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the toy helicopter and its rings in the living room (D-0437). Re-run safe: replaces its own root.</summary>
    public static class FlightLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/";
        private const int Rings = 12;
        private static readonly Vector3 Room = new Vector3(350f, -100f, -180f);

        [MenuItem("Shift Jam/Mini Games/Land Flight (D-0437)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Flight");
            if (!l.Open("Helicopter (D-0437)")) return;
            var s = l.Settings<FlightSettings>(FlightSettings.ResourceName);
            l.Cue(s, "ring", Sfx + "UI/UI_Confirm_v2.wav"); l.Cue(s, "bump", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Cue(s, "engine", Sfx + "Toys/Toy_Helicopter_Loop.wav");
            l.Star(s.star, "Helicopter rings", "Living Room");
            l.Root.position = l.Free(new Vector3(330f, -160f, -200f), new Vector2(9f, 9f), 30f, 200f);

            // the helicopter on a round pad
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pad.name = "Pad"; Object.DestroyImmediate(pad.GetComponent<Collider>());
            pad.transform.SetParent(l.Root, false); pad.transform.localScale = new Vector3(14f, 0.05f, 14f); pad.transform.localPosition = Vector3.up * 0.06f;
            pad.GetComponent<MeshRenderer>().sharedMaterial = l.Glow(Art + "AimLight.mat"); pad.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Vector3 middle = Room; middle.y = l.Root.position.y;
            Transform body = l.Child("Helicopter", l.Root, l.Root.position + Vector3.up * (s.size + 0.1f), Quaternion.LookRotation(Vector3.ProjectOnPlane(middle - l.Root.position, Vector3.up).sqrMagnitude > 1f ? Vector3.ProjectOnPlane(middle - l.Root.position, Vector3.up) : Vector3.forward));
            Transform look = l.Child("Look", body, body.position, Quaternion.identity);
            GameObject heli = l.Place(Pack + "Prefabs/Army/Army_Helicopter_01.prefab", look);
            if (heli == null) { l.Finish(); return; }
            foreach (Component c in heli.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
            Bounds b = MiniGameLanding.Box(heli.transform); l.Say($"the helicopter is {b.size} in the pack; parts: {string.Join(", ", heli.GetComponentsInChildren<Transform>().Select(t => t.name))}");
            heli.transform.localScale *= 10f / Mathf.Max(b.size.x, b.size.z);
            b = MiniGameLanding.Box(heli.transform); heli.transform.position += body.position - Vector3.up * (s.size - b.extents.y) - b.center;
            look.localRotation = Quaternion.identity;   // the pack's nose is at its z, the way it flies
            var blades = heli.GetComponentsInChildren<Transform>().Where(t => t.name.Contains("Airscrew") || t.name.Contains("Propeller")).Cast<Object>().ToArray();
            l.Say($"{blades.Length} parts turn");

            // rings round the room, each in clear air and in sight of the one before
            Mesh torus = Torus();
            Material bright = l.Glow(Art + "RingNext.mat"), faint = l.Glow(Art + "RingLater.mat");
            bright.SetColor("_BaseColor", new Color(1f, 0.82f, 0.2f, 0.95f)); faint.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.3f)); EditorUtility.SetDirty(bright); EditorUtility.SetDirty(faint);
            var at = new List<Vector3>(); Vector3 last = body.position + Vector3.up * 14f;
            var dice = new System.Random(4); float a0 = Mathf.Atan2(body.position.z - Room.z, body.position.x - Room.x);
            for (int i = 0; i < Rings; i++)
            {
                float a = a0 + (i + 1) * 2f * Mathf.PI * 1.5f / Rings;   // one and a half times round
                var wish = Room + new Vector3(Mathf.Cos(a) * 75f, (i % 3 - 1) * 22f - 5f, Mathf.Sin(a) * 85f); bool found = false;
                for (int t = 0; t < 600 && !found; t++)
                {
                    Vector3 p = wish + new Vector3((float)dice.NextDouble() - 0.5f, ((float)dice.NextDouble() - 0.5f) * 0.6f, (float)dice.NextDouble() - 0.5f) * (t * 0.14f);
                    Vector3 off = p - last;
                    if (off.magnitude < 28f || Physics.CheckSphere(p, 11f, ~0, QueryTriggerInteraction.Ignore) || at.Any(q => (q - p).magnitude < 26f)) continue;
                    if (Physics.SphereCast(last, 5f, off.normalized, out _, off.magnitude, ~0, QueryTriggerInteraction.Ignore)) continue;
                    at.Add(p); last = p; found = true;
                }
                if (!found) l.Say("no clear air for ring " + (i + 1) + " near " + wish);
            }
            if (!l.Check(at.Count >= 9, $"{at.Count} rings in clear air, each in sight of the one before")) { l.Finish(); return; }
            var rings = new Object[at.Count];
            for (int i = 0; i < at.Count; i++)
            {
                Vector3 from = i == 0 ? body.position + Vector3.up * 14f : at[i - 1], way = (at[i] - from).normalized; if (i + 1 < at.Count) way += (at[i + 1] - at[i]).normalized;
                way.y = 0f; if (way.sqrMagnitude < 0.05f) way = Vector3.ProjectOnPlane(at[i] - from, Vector3.up);
                Transform r = l.Child("Ring " + (i + 1), l.Root, at[i], Quaternion.LookRotation(way.normalized));
                r.gameObject.AddComponent<MeshFilter>().sharedMesh = torus; var mr = r.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = bright; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rings[i] = r;
            }
            Transform view = l.Child("View", l.Root, body.position, Quaternion.identity);
            Transform spot = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); spot.gameObject.layer = 2;
            var box = spot.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 4f; box.size = new Vector3(18f, 8f, 18f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<FlightGame>(), ("session", session), ("view", view), ("body", body), ("blades", blades), ("rings", rings), ("nextRing", bright), ("laterRing", faint));

            Physics.SyncTransforms();
            Vector3[] ways = rings.Select(r => ((Transform)r).forward).ToArray();
            foreach (float skill in new[] { 1f, 0.7f, 0.45f })
            {
                var run = new FlightRun(s, body.position, body.eulerAngles.y, at.ToArray(), ways, FlightGame.Room(s.size, null));
                for (int i = 0; i < 60 * 300 && !run.Done; i++) { (Vector2 stick, bool up) = run.Robot(skill); run.Tick(1f / 60f, stick, up); }
                l.Say($"a pilot at {skill:P0} speed: {run.Next} of {at.Count} rings in {run.Seconds:F1} s, {run.Bumps} bumps, ends at {run.At}");
                if (skill == 1f) l.Check(run.Done && run.Seconds < s.starSeconds, "a good pilot gets the star");
                if (skill == 0.45f) l.Check(run.Done, "a slow one gets round too");
            }
            l.Picture("heli_start", body.position + body.rotation * new Vector3(0f, s.above, -s.behind), body.position + body.forward * 12f + Vector3.up * 2f, s.fieldOfView);
            l.Picture("heli_side", body.position + body.rotation * new Vector3(14f, 5f, 8f), body.position, 50f);
            l.Picture("heli_room", Room + new Vector3(-95f, 45f, -110f), Room, 80f);
            l.Picture("heli_ring", at[3] - ways[3] * 45f + Vector3.up * 6f, at[3], 62f);
            foreach (Object r in rings) ((Transform)r).gameObject.SetActive(false);
            l.Finish();
        }

        private static Mesh Torus()
        {
            const string path = Art + "Ring.asset"; const int Round = 32, Side = 8; const float Big = 9f, Small = 0.55f;
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m != null) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < Round; i++) for (int j = 0; j < Side; j++)
            {
                float a = i * 2f * Mathf.PI / Round, c = j * 2f * Mathf.PI / Side; Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), d = o * Mathf.Cos(c) + Vector3.forward * Mathf.Sin(c);
                v.Add(o * Big + d * Small); n.Add(d);
                int p = i * Side + j, q = i * Side + (j + 1) % Side, r = (i + 1) % Round * Side + j, w = (i + 1) % Round * Side + (j + 1) % Side;
                t.AddRange(new[] { p, r, q, q, r, w });
            }
            m = new Mesh { name = "Ring" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
