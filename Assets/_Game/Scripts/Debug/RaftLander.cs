#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the raft race on the garden pond (D-0545). Re-run safe: replaces its own root.</summary>
    public static class RaftLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/", Water = "Assets/ARTnGAME/Toon Effects Maker/Sounds/water/", Toys = "Assets/_Imports/ithappy/Playroom/Prefabs/Toys/";
        private const float Next = 9.5f, First = 9f;
        private static readonly string[] Crew = { "Toy_Bear_02", "Toy_Rabbit_01", "Toy_Bear_01" };

        [MenuItem("Shift Jam/Mini Games/Land Raft Race (D-0545)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Raft");
            if (!l.Open("Raft Race (D-0545)")) return;
            var s = l.Settings<RaftSettings>(RaftSettings.ResourceName);
            l.Cue(s, "go", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "paddle", Water + "190085__tran5ient__splash3.wav"); l.Cue(s, "slap", Sfx + "UI/Error_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Raft race", "Garden"); var pond = new PondShore(l); if (!l.Ok) { l.Finish(); return; }
            // the longest lane the pond has room for, up to the settings' own
            Vector3 stand = Vector3.zero, into = Vector3.zero; bool found = false; for (float far = s.far; far >= 40f && !found; far -= 5f) { found = pond.Find(l, First - 2.5f, First + far + 5f, Next + 2f, 35f, new Vector3(400f, 0f, 190f), out stand, out into, (at, way) => { Vector3 from = new Vector3(at.x, Mathf.Max(pond.Level + 6f, at.y + 5f), at.z) + way * (First - 10f), side = Vector3.Cross(Vector3.up, way); foreach (float z in new[] { First, First + 12f, First + 30f }) foreach (float x in new[] { -4f, 0f, 4f }) if (!pond.Seen(from, new Vector3(at.x, pond.Level + 0.8f, at.z) + way * z + side * x)) return false; return true; }); if (found && far < s.far) { s.far = far; EditorUtility.SetDirty(s); } }
            if (!found) { l.Fail("no stretch of shore is open enough"); l.Finish(); return; }
            Quaternion facing = Quaternion.LookRotation(into); l.Root.position = stand; l.Say($"{s.far:F0} long from {stand:F0}, looking {facing.eulerAngles.y:F0}");
            Material log = l.Paint("RaftLog", new Color(0.62f, 0.42f, 0.24f), 0.15f), rope = l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f), red = l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Material[] flags = { red, l.Paint("LeapBlue", new Color(0.27f, 0.56f, 0.95f), 0.6f), l.Paint("GearGreen", new Color(0.36f, 0.75f, 0.38f), 0.4f) };
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }

            Transform lane = l.Child("Lane", l.Root, new Vector3(stand.x, pond.Level, stand.z) + into * First, facing);
            Transform Raft(int i, float x)
            {
                Transform t = l.Child("Raft " + (i + 1), lane, lane.TransformPoint(new Vector3(x, 0f, 0f)), facing);
                for (int k = -2; k <= 2; k++) Part(PrimitiveType.Cylinder, "Log", t, new Vector3(k * 0.62f, 0.12f, 0f), new Vector3(0.62f, 2.1f - Mathf.Abs(k) * 0.12f, 0.62f), log).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (int z in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Rope", t, new Vector3(0f, 0.42f, z * 1.3f), new Vector3(3.1f, 0.12f, 0.22f), rope);
                Part(PrimitiveType.Cylinder, "Mast", t, new Vector3(0f, 1.7f, -1.5f), new Vector3(0.14f, 1.4f, 0.14f), log); Part(PrimitiveType.Cube, "Flag", t, new Vector3(0.55f, 2.8f, -1.5f), new Vector3(1.1f, 0.6f, 0.06f), flags[i % flags.Length]);
                Transform seat = l.Child("Crew", t, t.TransformPoint(new Vector3(0f, 0.45f, 0.2f)), facing); GameObject toy = l.Place(Toys + Crew[i % Crew.Length] + ".prefab", seat); if (toy == null) return t;
                foreach (Component c in toy.GetComponentsInChildren<Component>(true).Where(c => c is Collider || c is Rigidbody || c is MonoBehaviour).OrderBy(c => c is Rigidbody ? 1 : 0).ToList()) if (c != null) Object.DestroyImmediate(c);
                toy.transform.localScale *= 1.7f / MiniGameLanding.Box(toy.transform).size.y; Bounds b = MiniGameLanding.Box(toy.transform); toy.transform.position += seat.position - new Vector3(b.center.x, b.min.y, b.center.z); return t;
            }
            Transform raft = Raft(0, 0f); Transform[] others = Enumerable.Range(0, s.others.Length).Select(i => Raft(i + 1, (i % 2 == 0 ? -1f : 1f) * Next * (1 + i / 2))).ToArray(); if (!l.Ok) { l.Finish(); return; }
            Transform[] paddles = new[] { -1, 1 }.Select(side => { Transform t = l.Child(side < 0 ? "Paddle left" : "Paddle right", raft, raft.TransformPoint(new Vector3(side * 1.55f, 1f, 0.3f)), facing); Part(PrimitiveType.Cylinder, "Shaft", t, new Vector3(side * 0.25f, -0.1f, 0f), new Vector3(0.12f, 0.95f, 0.12f), rope).transform.localRotation = Quaternion.Euler(0f, 0f, side * 18f); Part(PrimitiveType.Cube, "Blade", t, new Vector3(side * 0.55f, -1f, 0f), new Vector3(0.4f, 0.7f, 0.08f), red).transform.localRotation = Quaternion.Euler(0f, 0f, side * 18f); return t; }).ToArray();

            // buoys down the lanes and the line at the end
            Transform marks = l.Child("Buoys", lane, lane.position, facing); for (float z = 0f; z <= s.far + 0.1f; z += s.far / 6f) foreach (float x in new[] { -s.half - 1.2f, s.half + 1.2f }) Part(PrimitiveType.Sphere, "Buoy", marks, new Vector3(x, 0.1f, z), new Vector3(0.8f, 0.7f, 0.8f), z >= s.far - 0.1f ? gold : red);
            foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cylinder, "Post", marks, new Vector3(side * (s.half + 1.2f), 2.2f, s.far), new Vector3(0.25f, 2.2f, 0.25f), rope); Part(PrimitiveType.Cube, "Finish", marks, new Vector3(0f, 4.2f, s.far), new Vector3(s.half * 2f + 2.4f, 0.9f, 0.12f), gold);
            Transform sign = l.Child("Sign", l.Root, stand, facing); Vector3 foot = sign.TransformPoint(new Vector3(-3.4f, 0f, 1f)); if (Physics.Raycast(foot + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 25f, ~0, QueryTriggerInteraction.Ignore)) foot = hit.point; sign.position = foot; Part(PrimitiveType.Cylinder, "Pole", sign, Vector3.up * 1.7f, new Vector3(0.24f, 1.7f, 0.24f), log); Part(PrimitiveType.Cube, "Flag", sign, new Vector3(0.8f, 3f, 0f), new Vector3(1.6f, 0.85f, 0.08f), red); Part(PrimitiveType.Cube, "Stripe", sign, new Vector3(0.8f, 3f, 0f), new Vector3(1.62f, 0.25f, 0.1f), rope);

            var behind = new Vector3(0f, Mathf.Max(6f, stand.y - pond.Level + 5f), -10f); Vector3 eye = lane.TransformPoint(behind), look = lane.TransformPoint(new Vector3(0f, 0.5f, 9f)); Transform view = l.Child("View", lane, eye, Quaternion.LookRotation(look - eye));
            Transform play = l.Child("Play", l.Root, stand, facing); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(8f, 6f, 6f); play.gameObject.AddComponent<ClawGameView>(); var session = play.gameObject.AddComponent<MiniGameSession>();
            l.Set(play.gameObject.AddComponent<RaftGame>(), ("session", session), ("view", view), ("lane", lane), ("raft", raft), ("paddles", paddles.Cast<Object>().ToArray()), ("others", others.Cast<Object>().ToArray()), ("behind", behind));
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            (string name, float every, int kind)[] hands = { ("a stroke each 0.34 s", 0.34f, 0), ("each 0.42 s", 0.42f, 0), ("each 0.55 s", 0.55f, 0), ("each 0.75 s", 0.75f, 0), ("only left", 0.34f, 1), ("hammers both", 0.1f, 2), ("does nothing", 99f, 2) };
            foreach (var h in hands)
            {
                int star = 0; float secs = 0f, place = 0f; for (int seed = 0; seed < 200; seed++) { RaftRun r = Play(s, seed, h.every, h.kind); secs += r.Seconds / 200f; place += r.Place / 200f; if (r.Over && r.Place == 1 && r.At.y >= s.far) star++; }
                l.Say($"{h.name}: first {star} of 200, {secs:F1} s, place {place:F1}"); if (h.every < 0.4f && h.kind == 0) l.Check(star >= 180, "a steady hand wins"); if (h.kind > 0 || h.every > 0.7f) l.Check(star <= 4, "that does not");
            }
            raft.localPosition = new Vector3(0f, 0f, 6f); others[0].localPosition += Vector3.forward * 8f; view.position = lane.TransformPoint(new Vector3(0f, 0f, 6f) + behind); l.Picture("raft_view", view.position, lane.TransformPoint(new Vector3(0f, 0.5f, 15f)), s.fieldOfView); raft.localPosition = Vector3.zero; others[0].localPosition -= Vector3.forward * 8f; view.position = eye;
            l.Picture("raft_shore", lane.TransformPoint(new Vector3(-16f, 14f, -22f)), lane.TransformPoint(new Vector3(0f, 0f, 8f)), 60f); l.Finish();
        }

        private static RaftRun Play(RaftSettings s, int seed, float every, int kind)
        {
            var r = new RaftRun(s, seed); var dice = new System.Random(seed + 3); const float Dt = 1f / 60f; float wait = (float)dice.NextDouble() * 0.2f; int last = 1;
            for (float t = 0f; t < 120f && !r.Over; t += Dt)
            {
                int side = 0; if (r.Seconds > 0f && (wait -= Dt) <= 0f)
                {
                    wait = every * (0.92f + 0.16f * (float)dice.NextDouble()); side = -last;
                    // a stroke on the left turns right: twice on the side that brings it back to the middle
                    float lean = r.Heading + r.At.x * 5f; if (kind == 1) side = -1; else if (kind == 0 && Mathf.Abs(lean) > 12f) side = lean > 0f ? 1 : -1; last = side;
                }
                r.Tick(Dt, side);
            }
            return r;
        }
    }
}
#endif
