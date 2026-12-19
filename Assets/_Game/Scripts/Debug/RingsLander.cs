#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the ring toss (D-0535). Re-run safe: replaces its own root.</summary>
    public static class RingsLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Wide = 8.4f, Deep = 16f, BarLong = 6f;

        [MenuItem("Shift Jam/Mini Games/Land Ring Toss (D-0535)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Rings");
            if (!l.Open("Ring Toss (D-0535)")) return;
            var s = l.Settings<RingsSettings>(RingsSettings.ResourceName); l.Cue(s, "toss", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "ringed", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "miss", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav"); var ring = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Game/Art/MiniGames/PourRing.asset"); if (!l.Check(ring != null, "the ring's mesh is there (Land Ring Sorting makes it)")) { l.Finish(); return; }
            float lawn = l.TopOf(new Vector3(560f, -100f, 250f), 120f); (string room, Vector3 wish)[] rooms = { ("Garden", new Vector3(530f, lawn, 205f)), ("Bedroom", new Vector3(-20f, 0f, 60f)) }; string room = null; foreach (var r in rooms) { Vector3 at = l.Free(r.wish, new Vector2(Wide * 0.5f + 1.5f, Deep * 0.5f + 1.8f), 14f, 200f, false); l.Say($"{r.room}: {(float.IsNaN(at.x) ? "nothing free" : at.ToString("F0"))}"); if (float.IsNaN(at.x)) continue; l.Root.position = at; room = r.room; break; } if (room == null) { l.Fail("no place for it"); l.Finish(); return; } l.Star(s.star, "Ring toss", room); Vector3 o = l.Root.position;

            const float High = 0.4f; Material felt = l.Paint("RingsFelt", new Color(0.16f, 0.3f, 0.44f), 0.05f), stripe = l.Paint("RingsStripe", new Color(0.22f, 0.4f, 0.56f), 0.05f), dark = l.Paint("WallRail", new Color(0.2f, 0.22f, 0.3f), 0.4f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Material[] rows = { l.Paint("GearGreen", new Color(0.36f, 0.75f, 0.38f), 0.4f), l.Paint("GearYellow", new Color(0.98f, 0.76f, 0.2f), 0.4f), l.Paint("FourRed", new Color(0.9f, 0.2f, 0.2f), 0.4f) }, hoops = { l.Paint("GearOrange", new Color(0.96f, 0.5f, 0.2f), 0.4f), l.Paint("LeapBlue", new Color(0.27f, 0.56f, 0.95f), 0.6f), l.Paint("FlipWhite", new Color(0.96f, 0.95f, 0.91f), 0.5f) };
            GameObject Part(PrimitiveType kind, string name, Transform on, Vector3 at, Vector3 size, Material m) { GameObject g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            Transform table = l.Child("Lane", l.Root, o, Quaternion.identity), wood = l.Block("Wood", table); wood.localPosition = Vector3.up * (High * 0.5f - 0.1f); wood.localScale = new Vector3(Wide, High, Deep); var solid = table.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(Wide, High, Deep);
            Transform spot = l.Child("Spot", l.Root, o + new Vector3(0f, High, -Deep * 0.5f + 1.3f), Quaternion.identity); float mid = Deep * 0.5f - 1.3f; Part(PrimitiveType.Cube, "Felt", spot, new Vector3(0f, -0.055f, mid), new Vector3(Wide - 0.8f, 0.1f, Deep - 0.8f), felt); for (int i = 0; i < 3; i++) Part(PrimitiveType.Cube, "Row " + (i + 1), spot, new Vector3(0f, -0.045f, RingsRun.Pegs[i * 3].y), new Vector3(Wide - 0.8f, 0.1f, 1.7f), stripe); Part(PrimitiveType.Cube, "Line", spot, new Vector3(0f, -0.04f, 0.9f), new Vector3(Wide - 0.8f, 0.1f, 0.14f), hoops[2]);
            for (int i = 0; i < RingsRun.Pegs.Length; i++) { Vector2 p = RingsRun.Pegs[i]; Transform t = l.Child("Peg " + (i + 1), spot, spot.TransformPoint(new Vector3(p.x, 0f, p.y)), Quaternion.identity); Part(PrimitiveType.Cylinder, "Foot", t, Vector3.up * 0.03f, new Vector3(0.9f, 0.03f, 0.9f), rows[i / 3]); Part(PrimitiveType.Cylinder, "Stick", t, Vector3.up * RingsRun.PegHigh * 0.5f, new Vector3(0.26f, RingsRun.PegHigh * 0.5f, 0.26f), rows[i / 3]); Part(PrimitiveType.Sphere, "Top", t, Vector3.up * RingsRun.PegHigh, Vector3.one * 0.3f, rows[i / 3]); }
            // from the mesh's 0.85 to a ring whose hole goes over a peg with room
            Transform[] rings = Enumerable.Range(0, s.rings).Select(i => { Transform t = l.Child("Ring " + (i + 1), spot, spot.position, Quaternion.identity); var g = new GameObject("Hoop", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(t, false); g.transform.localScale = new Vector3(0.78f, RingsRun.Thick / 0.5f, 0.78f); g.GetComponent<MeshFilter>().sharedMesh = ring; g.GetComponent<MeshRenderer>().sharedMaterial = hoops[i % hoops.Length]; return t; }).ToArray();
            Transform aim = l.Child("Aim", spot, spot.position, Quaternion.identity); for (int i = 0; i < 5; i++) Part(PrimitiveType.Cube, "Dash", aim, new Vector3(0f, 0.02f, 1.6f + i * 0.9f), new Vector3(0.14f, 0.02f, 0.5f), gold); Transform gauge = l.Child("Gauge", spot, spot.TransformPoint(new Vector3(0f, 3.6f, RingsRun.Pegs[8].y + 1.1f)), Quaternion.identity); Part(PrimitiveType.Cube, "Back", gauge, Vector3.zero, new Vector3(BarLong + 0.4f, 0.8f, 0.14f), dark); foreach (int side in new[] { -1, 1 }) Part(PrimitiveType.Cube, "Post", gauge, new Vector3(side * (BarLong * 0.5f + 0.1f), -1.8f, 0.05f), new Vector3(0.18f, 3.6f, 0.18f), dark); Transform bar = l.Child("Bar", gauge, gauge.TransformPoint(new Vector3(-BarLong * 0.5f, 0f, -0.08f)), Quaternion.identity); Part(PrimitiveType.Cube, "Fill", bar, Vector3.right * 0.5f, new Vector3(1f, 0.5f, 0.06f), gold);
            // a tick on the bar for each row, as far as it throws
            for (int i = 0; i < 3; i++) { float at = Mathf.InverseLerp(s.far.x, s.far.y, RingsRun.Pegs[i * 3 + 1].y); Part(PrimitiveType.Cube, "Tick " + (i + 1), gauge, new Vector3((at - 0.5f) * BarLong, 0f, -0.13f), new Vector3(0.1f, 0.8f, 0.05f), rows[i]); }

            Vector3 look = spot.TransformPoint(new Vector3(0f, 0.7f, 7.4f)), eye = spot.TransformPoint(new Vector3(0f, 6f, -7.5f)); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 2f; area.size = new Vector3(Wide + 3f, 4f, Deep + 3.4f); play.gameObject.AddComponent<ClawGameView>(); var session = play.gameObject.AddComponent<MiniGameSession>();
            l.Set(play.gameObject.AddComponent<RingsGame>(), ("session", session), ("view", view), ("spot", spot), ("rings", rings.Cast<Object>().ToArray()), ("aim", aim), ("bar", bar), ("barLong", BarLong));

            (string name, float off, int row)[] hands = { ("0.03 s off, the far row", 0.03f, 2), ("0.06 s off, the far row", 0.06f, 2), ("0.06 s off, the middle row", 0.06f, 1), ("0.06 s off, the near row", 0.06f, 0), ("0.1 s off, the middle row", 0.1f, 1), ("throws anywhere", 9f, 0) }; foreach (var h in hands) { int star = 0; float n = 0f; for (int seed = 0; seed < 300; seed++) { RingsRun r = Play(s, seed, h.off, h.row); n += r.Points / 300f; if (r.Won) star++; } l.Say($"{h.name}: the star {star} of 300, {n:F1} points"); if (h.off == 0.03f) l.Check(star >= 240, "a good hand wins the star"); if (h.off > 1f || h.row == 0) l.Check(star <= 6, "that does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look, ~0, QueryTriggerInteraction.Ignore), "the view is clear"); void Home() { for (int i = 0; i < rings.Length; i++) { rings[i].localPosition = new Vector3(-2.4f, RingsRun.Thick * (0.5f + i), 0.4f); } } Home(); rings[9].localPosition = new Vector3(0.8f, 3.9f, 6f); rings[8].localPosition = new Vector3(0f, RingsRun.Thick * 0.5f, 9.6f); rings[7].localPosition = new Vector3(2.7f, RingsRun.Thick * 0.5f, 12.2f); rings[6].localPosition = new Vector3(0f, RingsRun.Thick * 1.5f, 9.6f); bar.localScale = new Vector3(4f, 1f, 1f); aim.localRotation = Quaternion.Euler(0f, 7f, 0f); l.Picture("rings_view", eye, look, s.fieldOfView); Home(); bar.localScale = new Vector3(0.001f, 1f, 1f); aim.gameObject.SetActive(false); l.Picture("rings_room", o + new Vector3(-15f, 11f, -18f), o + Vector3.up, 60f); l.Finish();
        }

        private static RingsRun Play(RingsSettings s, int seed, float off, int row)
        {
            var r = new RingsRun(s); var dice = new System.Random(seed); const float Dt = 1f / 60f; float until = -1f, yaw = 0f; float N() => (float)(dice.NextDouble() + dice.NextDouble() + dice.NextDouble() - 1.5) * 2f;
            for (float t = 0f; t < 300f && r.Now != RingsRun.State.Over; t += Dt) { if (r.Now == RingsRun.State.Aiming) { Vector2 p = RingsRun.Pegs[row * 3 + 1]; float at = Mathf.InverseLerp(s.far.x, s.far.y, p.magnitude); yaw = off > 1f ? N() * s.side : N() * 0.8f; until = t + (off > 1f ? (float)dice.NextDouble() * s.fill * 2f : Mathf.Max(0.05f, at * s.fill + N() * off)); } r.Aim(yaw); r.Tick(Dt, t < until, 0f); }
            return r;
        }
    }
}
#endif
