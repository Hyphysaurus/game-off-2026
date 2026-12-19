#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the hunt inside the claw machine (D-0432). Needs the claw star's case (D-0421). Re-run safe.</summary>
    public static class ClawHuntLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/UI/";
        private static readonly Vector4 Case = new Vector4(-0.49f, 0.485f, -0.42f, 0.385f);
        private const float Floor = 1.161f;

        [MenuItem("Shift Jam/Mini Games/Land Claw Hunt (D-0432)")]
        public static void Land()
        {
            var l = new MiniGameLanding("ClawHunt");
            if (!l.Open("Claw Hunt (D-0432)")) return;
            var game = l.FindPart<ClawGame>(); var door = l.FindPart<ClawCaseDoor>(); Transform m = l.Find("Toy_Claw_01");
            if (!l.Check(game != null && door != null && m != null, "the machine and the toy's way into it are there")) { l.Finish(); return; }
            var s = l.Settings<ClawHuntSettings>(ClawHuntSettings.ResourceName);
            l.Cue(s, "start", Sfx + "UI_Confirm_v1.wav");
            l.Cue(s, "coin", Sfx + "UI_Confirm_v2.wav");
            l.Cue(s, "warning", Sfx + "UI_Notification_v1.wav");
            l.Cue(s, "caught", Sfx + "Defeat.wav");
            l.Star(s.star, "Claw hunt", "Bedroom");

            Vector4 area = new SerializedObject(game).FindProperty("steerArea").vector4Value;
            var spots = new List<Vector2>();
            for (float x = Case.x + 0.06f; x <= Case.y - 0.06f; x += 0.045f)
                for (float z = Case.z + 0.06f; z <= Case.w - 0.06f; z += 0.045f)
                {
                    // under the claw's reach, and open floor with room for the toy all round
                    if (x < area.x - 0.04f || x > area.y + 0.04f || z < area.z - 0.04f || z > area.w + 0.04f) continue;
                    Vector3 p = m.TransformPoint(new Vector3(x, Floor, z));
                    if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - p.y) > 0.3f) continue;
                    if (Physics.CheckCapsule(p + Vector3.up * 0.75f, p + Vector3.up * 1.8f, 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    spots.Add(new Vector2(x, z));
                }
            if (!l.Check(spots.Count >= 8, $"{spots.Count} open places for coins under the claw")) { l.Finish(); return; }

            // the ring stands on the open place furthest from every monster's model, so nothing hides it
            var models = new List<Bounds>();
            foreach (Renderer r in l.Find("ClawPrizes").GetComponentsInChildren<Renderer>()) models.Add(r.bounds);
            foreach (Renderer r in l.FindPart<ClawStar>().GetComponentsInChildren<MeshRenderer>()) models.Add(r.bounds);
            Vector2 at = spots[0]; float room = -1f;
            foreach (Vector2 p in spots)
            {
                Vector3 w = m.TransformPoint(new Vector3(p.x, Floor, p.y)); float near = float.MaxValue;
                foreach (Bounds b in models) { Vector3 c = b.ClosestPoint(new Vector3(w.x, b.center.y, w.z)); near = Mathf.Min(near, new Vector2(c.x - w.x, c.z - w.z).magnitude); }
                near = Mathf.Min(near, 6f);
                if (near > room) { room = near; at = p; }
            }
            l.Check(room > 1.8f, $"the start ring stands {room:F1} from the nearest monster or star, at {at}");
            l.Root.position = m.TransformPoint(new Vector3(at.x, Floor, at.y));
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Start here"; Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(l.Root, false); ring.transform.localScale = new Vector3(2f, 0.02f, 2f); ring.transform.localPosition = Vector3.up * 0.05f;
            var paint = ring.GetComponent<MeshRenderer>(); paint.sharedMaterial = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); paint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.Root.gameObject.layer = 2;
            var box = l.Root.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up; box.size = new Vector3(2.4f, 2f, 2.4f);
            var hunt = l.Root.gameObject.AddComponent<ClawHunt>();
            l.Set(hunt, ("game", game), ("door", door), ("floor", Case));
            var so = new SerializedObject(hunt); var list = so.FindProperty("spots"); list.arraySize = spots.Count;
            for (int i = 0; i < spots.Count; i++) list.GetArrayElementAtIndex(i).vector2Value = spots[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // robots at the toy's walking speed: one sees the claw stop and runs after so many seconds, one never looks up
            float walk = 7.75f / m.lossyScale.y;
            foreach (float react in new[] { 0.15f, 0.3f, 0.45f, 9f })
            {
                int all = 0, most = 0, star = 0; float longest = 0f;
                for (int seed = 1; seed <= 60; seed++)
                {
                    Vector2 toy = at; var run = new ClawHuntRun(s, area, spots.ToArray(), new Vector2(-0.3f, 0.2f), toy, seed); float t = 0f, seen = 0f;
                    for (; t < 300f && !run.Caught; t += 1f / 60f)
                    {
                        bool danger = (run.Now == ClawHuntRun.Phase.Warn || run.Now == ClawHuntRun.Phase.Drop) && Vector2.Distance(toy, run.Claw) < s.catchReach + 0.04f;
                        seen = run.Now == ClawHuntRun.Phase.Warn || run.Now == ClawHuntRun.Phase.Drop ? seen + 1f / 60f : 0f;
                        Vector2 way = run.Coin - toy;
                        if (danger && seen > react)
                        {
                            // out from under it, the way that leads most toward the coin and not into a wall
                            float best = float.MinValue;
                            for (int a = 0; a < 16; a++)
                            {
                                Vector2 d = new Vector2(Mathf.Cos(a * Mathf.PI / 8f), Mathf.Sin(a * Mathf.PI / 8f)), to = Keep(toy + d * 0.12f);
                                float worth = Vector2.Distance(to, run.Claw) - 0.15f * Vector2.Distance(to, run.Coin);
                                if (worth > best) { best = worth; way = to - toy; }
                            }
                        }
                        toy = Keep(toy + Vector2.ClampMagnitude(way, walk / 60f));
                        run.Tick(1f / 60f, toy, 0.6f, true);
                    }
                    all += run.Coins; most = Mathf.Max(most, run.Coins); longest = Mathf.Max(longest, t); if (run.Coins >= s.starCoins) star++;
                }
                l.Say($"a toy that {(react > 5f ? "never looks up" : $"runs {react:F2} s after the claw stops")}: {all / 60f:F1} coins on average, most {most}, the star in {star} of 60 games, longest {longest:F0} s");
                if (react < 0.2f) l.Check(star >= 40, "a quick player can get the star");
                if (react > 5f) l.Check(star <= 6, "not looking up does not win");
            }
            l.Picture("hunt_case", m.TransformPoint(new Vector3(0f, 1.9f, 1.5f)), m.TransformPoint(new Vector3(0.1f, 1.25f, 0f)), 50f);
            l.Picture("hunt_toy", l.Root.position + m.TransformDirection(new Vector3(-3.5f, 3f, -3.5f)), l.Root.position + Vector3.up, 70f);
            l.Finish();
        }

        private static Vector2 Keep(Vector2 p) => new Vector2(Mathf.Clamp(p.x, Case.x + 0.012f, Case.y - 0.012f), Mathf.Clamp(p.y, Case.z + 0.012f, Case.w - 0.012f));
    }
}
#endif
