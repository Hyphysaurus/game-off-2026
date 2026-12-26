#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0593: the Stairway Run's tunnel ran inside the veranda's roof, right behind the stairs upstairs: nothing there could be made wider ("some upper
    /// floor areas, especially around the doors and stairs, are very cramped"). It turns the other way behind its mouse hole now and runs under the playroom's,
    /// the games room's and the bedroom's floor, as long as before; only its leg south under the bedroom is 140 shorter. What was in it came along: lamps,
    /// strips, windows, arrows, a hop, the slime, the hearts, the fog, the rivals' road. A toy on the road sees no difference. Re-run safe.</summary>
    public static class StairwayTunnelLander
    {
        private const string Run = "Environment/Zones/Downstairs/StairwayRun (D-0265)", Features = "World Pass (D-0307)/Stairway (D-0311)/Tunnel features", Fogs = "World Pass (D-0307)/Ground Fog (D-0309)";
        private const float Middle = 30f, By = 140f, East = 489.6f, Joint = 65f - By;   // the road up the stairs runs at z 30; the run west lay at z 100 and lies at -40; the bend begins at x 489.5; its leg south was met at z 65, and is at -75

        [MenuItem("Shift Jam/House/Stairway Run's Tunnel Under The Playroom (D-0593)")]
        public static void LandMenu() => Land();

        public static void Land()
        {
            var l = new MiniGameLanding("Tunnel"); if (!l.Open("Tunnel (made and gone)")) return;
            Transform run = Objectives.Resolve(l.Scene, Run), track = run != null ? run.Find("Track") : null, shell = run != null ? run.Find("TunnelShell") : null, features = Objectives.Resolve(l.Scene, Features), fogs = Objectives.Resolve(l.Scene, Fogs);
            if (!l.Check(track != null && shell != null && features != null, "the Stairway Run stands")) { l.Finish(); return; }
            Transform Piece(int n) => track.Cast<Transform>().FirstOrDefault(t => t.name.EndsWith("_" + n)); if (Piece(28) == null || Piece(28).position.z < 0f) { l.Say("under the playroom already: nothing done"); Object.DestroyImmediate(l.Root.gameObject); l.Finish(); return; }
            Quaternion Turned(Quaternion q) => Quaternion.Euler(0f, 180f - q.eulerAngles.y, 0f); Vector3 Mirrored(Vector3 p) => new Vector3(p.x, p.y, Middle * 2f - p.z); Vector3 Along(Vector3 p) => p + Vector3.back * By;

            // ---- the road: four corners the other way, the run and its corner moved, four pieces of the leg gone and one shortened
            Transform like = Piece(6); if (!l.Check(like != null && like.GetComponent<MeshFilter>().sharedMesh.name == "Track_Curve45_Right", "a right-hand corner to make more like it")) { l.Finish(); return; }
            for (int n = 24; n <= 27; n++)
            {
                Transform was = Piece(n); var now = Object.Instantiate(like.gameObject, track); now.name = was.name; now.transform.SetSiblingIndex(was.GetSiblingIndex()); now.transform.SetPositionAndRotation(Mirrored(was.position), Turned(was.rotation)); now.transform.localScale = was.localScale;
                now.GetComponent<MeshRenderer>().sharedMaterials = was.GetComponent<MeshRenderer>().sharedMaterials; Object.DestroyImmediate(was.gameObject);
            }
            for (int n = 28; n <= 44; n++) Piece(n).position = Along(Piece(n).position);
            for (int n = 45; n <= 48; n++) Object.DestroyImmediate(Piece(n).gameObject);
            Transform last = Piece(49); Vector3 s = last.localScale; float whole = 30f, left = Joint - last.position.z; s.z *= left / whole; last.localScale = s;   // it reaches back from its far end
            l.Say($"the road: corners 24 to 27 to the right, 28 to 44 at z {Piece(28).position.z:F0}, the leg south from {Joint:F0}");

            // ---- its walls, its roof and its lamps
            int moved = 0, gone = 0; foreach (Transform t in shell.Cast<Transform>().ToList())
            {
                Vector3 p = t.position; if (p.x > East && p.z > 23f) { t.SetPositionAndRotation(Mirrored(p), t.GetComponent<Light>() != null ? t.rotation : Turned(t.rotation)); moved++; continue; }
                if (p.z > Joint + By + 1f) { t.position = Along(p); moved++; continue; }
                if (p.x > 32f || p.z > Joint + By || p.z < -84f) continue;   // the mouse hole's own piece, and what lies past the joint
                if (p.z > -56f) { Object.DestroyImmediate(t.gameObject); gone++; continue; }
                float to = -80f; t.position = new Vector3(p.x, p.y, to); if (t.GetComponent<Light>() == null) { Vector3 size = t.localScale; size.z *= (left + 1f) / (whole + 1f); t.localScale = size; } moved++;
            }
            l.Say($"its shell: {moved} pieces moved, {gone} gone with the leg");

            // ---- what makes it a ride
            int f = 0, less = 0; foreach (Transform t in features.Cast<Transform>().ToList()) { Vector3 p = t.position; if (p.z > 80f) { t.position = Along(p); f++; } else if (p.x < 32f && p.z > Joint - 1f) { Object.DestroyImmediate(t.gameObject); less++; } }
            l.Say($"lights, windows, arrows and hops: {f} moved, {less} gone with the leg");
            foreach (Transform hearts in run.Cast<Transform>().Where(t => t.name == "Repairs")) foreach (Transform heart in hearts) { Vector3 p = heart.position; if (p.y > -32f && p.y < -20f && p.z > 80f) heart.position = Along(p); else if (p.x < 32f && p.y > -32f && p.y < -20f && p.z > Joint && p.z < 66f) { heart.position = new Vector3(150f, p.y, Along(new Vector3(0f, 0f, 103f)).z); l.Say("the heart of the leg lies in the run now"); } }
            foreach (DarkMonster m in Object.FindObjectsByType<DarkMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.name.StartsWith("Tunnel_") && m.transform.IsChildOf(run)))
            {
                bool west = m.transform.position.z > 80f; float by = west ? -By : -50f; m.transform.position += Vector3.forward * by; var so = new SerializedObject(m); foreach (string at in new[] { "caveBack", "laneFrom", "laneTo" }) so.FindProperty(at).vector3Value += Vector3.forward * by;
                SerializedProperty cave = so.FindProperty("cave"); Bounds b = cave.boundsValue; if (west) b.center += Vector3.back * By; else b.SetMinMax(new Vector3(b.min.x, b.min.y, b.min.z), new Vector3(b.max.x, b.max.y, Joint - 4f)); cave.boundsValue = b; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(m); l.Say($"{m.name} at {m.transform.position:F0}, its place {b.min:F0} to {b.max:F0}");
            }
            var fog = AssetDatabase.LoadAssetAtPath<GroundFogSettings>("Assets/_Game/Resources/GroundFogSettings.asset"); if (fog != null) { for (int i = 0; i < fog.patches.Length; i++) { var p = fog.patches[i]; if (p.name == "Tunnel west leg") p.centre.z = Middle * 2f - 100f; else if (p.name == "Tunnel south leg") { p.centre.z = -107f; p.size.y = 66f; } fog.patches[i] = p; } EditorUtility.SetDirty(fog); }
            if (fogs != null) foreach (Transform t in fogs) { bool west = t.name.EndsWith("Tunnel west leg"), south = t.name.EndsWith("Tunnel south leg"); if (!west && !south) continue; Vector3 p = t.position; p.z = west ? Middle * 2f - 100f : -107f; t.position = p; if (!south || !t.TryGetComponent(out ParticleSystem ps)) continue; var shape = ps.shape; float was = shape.scale.z; shape.scale = new Vector3(shape.scale.x, shape.scale.y, 63f); var main = ps.main; main.maxParticles = Mathf.Max(3, Mathf.RoundToInt(main.maxParticles * 63f / was)); var rate = ps.emission; rate.rateOverTime = rate.rateOverTime.constant * 63f / was; }

            // ---- the rivals' road, point by point; the finish comes that much sooner
            RacePath path = run.GetComponentInChildren<RacePath>(true); StairwayRivals rivals = run.GetComponentInChildren<StairwayRivals>(true); if (l.Check(path != null && rivals != null, "the rivals' road"))
            {
                var so = new SerializedObject(path); SerializedProperty P(string n) => so.FindProperty(n); int count = P("points").arraySize; var keep = new List<(Vector3 at, Vector3 up, float half, float speed)>(); int cut = 0;
                for (int i = 0; i < count; i++)
                {
                    Vector3 at = P("points").GetArrayElementAtIndex(i).vector3Value, up = P("ups").GetArrayElementAtIndex(i).vector3Value; float half = P("halfWidths").GetArrayElementAtIndex(i).floatValue, speed = P("speeds").GetArrayElementAtIndex(i).floatValue;
                    if (at.y > -32f && at.y < -20f) { if (at.x > East && at.z > 29f) at = Mirrored(at); else if (at.z > 65f) at = Along(at); else if (Mathf.Abs(at.x - 20f) < 0.8f && at.z < 66f && at.z > Joint - 0.5f) { cut++; continue; } }
                    keep.Add((at, up, half, speed));
                }
                foreach (string n in new[] { "points", "ups", "halfWidths", "speeds" }) P(n).arraySize = keep.Count;
                for (int i = 0; i < keep.Count; i++) { P("points").GetArrayElementAtIndex(i).vector3Value = keep[i].at; P("ups").GetArrayElementAtIndex(i).vector3Value = keep[i].up; P("halfWidths").GetArrayElementAtIndex(i).floatValue = keep[i].half; P("speeds").GetArrayElementAtIndex(i).floatValue = keep[i].speed; }
                so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(path); float gap = 0f; for (int i = 1; i < keep.Count; i++) gap = Mathf.Max(gap, (keep[i].at - keep[i - 1].at).magnitude); l.Check(gap < path.Spacing * 1.35f, $"the rivals' road is whole: {keep.Count} points, {cut} gone, no two more than {gap:F1} apart");
                var ri = new SerializedObject(rivals); SerializedProperty finish = ri.FindProperty("finishAt"); finish.floatValue -= cut * path.Spacing; ri.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(rivals); path.Sample(finish.floatValue, out Vector3 end, out _, out _); Transform line = rivals.transform.Find("FinishLine"); if (line != null) l.Check((end - line.position).magnitude < 4f, $"the finish is where its line lies ({end:F0}, the line {line.position:F0})");
            }

            // ---- whole? a small ball along the road: the ground is there, and nothing stands on it that did not before
            Physics.SyncTransforms(); if (path != null)
            {
                var bare = new List<string>(); var hits = new HashSet<string>(); for (float d = 0f; d < path.Length - 24f; d += 2f) { path.Sample(d, out Vector3 at, out Vector3 up, out _); if (at.y > -20f && at.x < 400f || at.y < -32f) continue; if (!Physics.Raycast(at + up * 2f, -up, 4f, ~0, QueryTriggerInteraction.Ignore)) bare.Add(at.ToString("F0")); foreach (Collider c in Physics.OverlapSphere(at + up * 4.5f, 3f, ~0, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(run) && !c.transform.IsChildOf(features) && !c.name.StartsWith("Walls Solid")) hits.Add(c.transform.root.name + "/" + c.name); }
                l.Check(bare.Count == 0, "road under every step of the tunnel" + (bare.Count > 0 ? ": none at " + string.Join(", ", bare.Take(6)) : "")); l.Check(hits.Count == 0, "nothing stands in the tunnel" + (hits.Count > 0 ? ": " + string.Join(", ", hits.Take(6)) : ""));
            }
            string laid = HouseShellBuilder.Land(l.Scene); l.Check(!laid.Contains("NOT landed"), "the house shell laid round it"); Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }
    }
}
#endif
