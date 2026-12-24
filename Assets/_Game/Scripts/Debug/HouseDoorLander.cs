#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0566, his "we had a glitch where opening a door didn't actually animate its opening" (22 Dec): the house's three doors
    /// hung again (CourseBuilder.Hang: why), then every door that swings, in the house and for the toys, is turned open and looked at:
    /// nothing drawn is left where it was shut, it strikes nothing on its way, and nothing of it is marked static (a build welds static
    /// things together and they stop moving). Re-run safe.</summary>
    public static class HouseDoorLander
    {
        [MenuItem("Shift Jam/House/Doors Swing Open (D-0566)")]
        public static void Land()
        {
            var l = new MiniGameLanding("HouseDoors"); if (!l.Open("House Doors (made and gone)")) return;
            HouseDoor[] doors = Object.FindObjectsByType<HouseDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(d => d.name).ToArray(); l.Check(doors.Length >= 3, $"the house's doors ({doors.Length})");
            foreach (HouseDoor d in doors)
            {
                var shut = Field(d, "shut") as BoxCollider; var reach = d.GetComponent<BoxCollider>(); if (!l.Check(shut != null, d.name + " can be shut")) continue;
                CourseBuilder.Hang(l, d, reach.size.x, shut.size.y, reach.size.z - CourseBuilder.DoorReach);
            }
            var u = AssetDatabase.LoadAssetAtPath<UpstairsLayout>(UpstairsLayout.Path); if (l.Check(u != null, "the upstairs' layout")) CourseBuilder.FanOffDoor(l, u);
            if (!l.Ok) { l.Finish(); return; }
            Physics.SyncTransforms(); var drawn = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null).ToArray();

            foreach (HouseDoor d in doors)
            {
                var so = new SerializedObject(d); var hinge = (Transform)Field(d, "leaf"); var board = (BoxCollider)Field(d, "board"); var shut = (BoxCollider)Field(d, "shut"); float angle = so.FindProperty("openAngle").floatValue, over = so.FindProperty("overswing").floatValue;
                l.Check(d.GetComponentsInChildren<MeshFilter>().Count(m => m.sharedMesh != null && m.sharedMesh.name == "Door_01") == 1, d.name + ": one door in the doorway");
                Swings(l, d.name, hinge, angle, drawn);
                // on its way, and as far past its place as it goes (a mat 0.7 high goes under it)
                Quaternion home = hinge.localRotation; var struck = new SortedSet<string>(); int way = (int)Mathf.Sign(angle);
                for (float a = 6f; a <= Mathf.Abs(angle) + over; a += 2f)
                {
                    hinge.localRotation = home * Quaternion.Euler(0f, a * way, 0f); Physics.SyncTransforms(); Vector3 half = Vector3.Scale(board.size, hinge.lossyScale) * 0.5f - new Vector3(0.05f, 0.7f, 0.05f), at = hinge.TransformPoint(board.center);
                    foreach (Collider c in Physics.OverlapBox(at, half, hinge.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(d.transform) && !(c is CharacterController)) struck.Add($"{c.name} at {a:F0}");
                    foreach (string s in Cut(drawn, d.transform, at, half, hinge.rotation)) struck.Add($"{s} at {a:F0}");
                }
                hinge.localRotation = home; Physics.SyncTransforms(); l.Check(struck.Count == 0, $"{d.name}: swings {angle:F0} (and {over:F1} past it) without striking anything{(struck.Count > 0 ? ": " + string.Join(", ", struck.Take(8)) : "")}");
                l.Check(Physics.Raycast(d.transform.TransformPoint(new Vector3(0f, 30f, 20f)), -d.transform.forward, out RaycastHit hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == shut, $"{d.name}: shut, it is solid");
            }

            // open, the leaf is a wall from the floor up, for a toy too
            CourseBuilder.HouseDoorsOpen(true);
            foreach (HouseDoor d in doors)
            {
                var board = (BoxCollider)Field(d, "board"); Transform t = board.transform; bool solid = true;
                foreach (float along in new[] { 0.1f, 0.5f, 0.9f }) foreach (float up in new[] { 0.4f, 1.5f, 30f, 70f }) foreach (int side in new[] { 1, -1 }) { Vector3 at = t.TransformPoint(new Vector3(board.center.x + board.size.x * (along - 0.5f), 0f, board.center.z + side * (board.size.z * 0.5f + 0.4f))) + Vector3.up * up; solid &= board.Raycast(new Ray(at, t.forward * -side), out RaycastHit _, 1f); }
                l.Check(solid, $"{d.name}: open, its leaf is solid from the floor up ({board.bounds.min.y - d.transform.position.y:F2} to {board.bounds.max.y - d.transform.position.y:F0}, {board.size.z:F1} thick)");
            }
            CourseBuilder.HouseDoorsOpen(false);

            // the toys' own doors: the leaf is the doorway's own, on its own hinge. (Not the one home from the downstairs: a wall is right
            // behind it, but what opened it, the Tan Splinter squad, is switched off.)
            foreach (Door d in Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(d => !d.GetComponentsInParent<Transform>().Any(t => t.name == "DoorHome"))) { var so = new SerializedObject(d); var hinge = so.FindProperty("hinge").objectReferenceValue as Transform; Swings(l, d.transform.parent.name + "/" + d.name, hinge != null ? hinge : d.transform, so.FindProperty("openAngle").floatValue, drawn); }

            // walked, the doors standing open
            var w = new HouseWalker(l); w.Doors(false);
            try
            {
                foreach (HouseDoor d in doors)
                {
                    Vector3 P(float x, float z) => d.transform.TransformPoint(new Vector3(x, 0f, z)); Vector2 F(float x, float z) { Vector3 p = P(x, z); return new Vector2(p.x, p.z); }
                    // (the stairs open before the playroom's door, and the fan stands behind it)
                    if (d.name.StartsWith("Playroom")) w.Life(d.name + ", from the bridge, round the fan and out again", P(-14f, 21f) + Vector3.up * 0.5f, F(0f, 0f), F(0f, -13f), F(31f, -26f), F(31f, -56f), F(31f, -26f), F(0f, -13f), F(0f, 0f), F(-14f, 21f));
                    else if (d.name.StartsWith("Study")) continue;   // stairs right behind it: WestWingLander walks them
                    else w.Life(d.name + ", from the hall's side, in and out again", P(0f, 26f) + Vector3.up * 0.5f, F(0f, -24f), F(0f, 24f));
                    l.Check(w.High < 4f, $"with its feet on the floor ({w.High:F1})");
                }
            }
            finally { w.Doors(true); }
            foreach (HouseDoor d in doors)
            {
                var hinge = (Transform)Field(d, "leaf"); float angle = new SerializedObject(d).FindProperty("openAngle").floatValue; Quaternion home = hinge.localRotation; string id = d.name.Split(' ')[0].ToLowerInvariant(); Vector3 foot = d.transform.position;
                for (int k = 0; k < 3; k++) { hinge.localRotation = home * Quaternion.Euler(0f, angle * k * 0.5f, 0f); foreach (int side in new[] { 1, -1 }) l.Picture($"door-{id}-{(side > 0 ? "hall" : "room")}-{k}", foot + d.transform.forward * (side * 62f) + d.transform.right * 12f + Vector3.up * 56f, foot + Vector3.up * 40f, 66f); }
                hinge.localRotation = home;
            }
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }

        private static Object Field(Object of, string name) => new SerializedObject(of).FindProperty(name)?.objectReferenceValue;

        /// <summary>A door turned open: is anything drawn left where it hung shut? And will a build let it move?</summary>
        private static void Swings(MiniGameLanding l, string name, Transform hinge, float angle, MeshRenderer[] drawn)
        {
            MeshFilter leaf = hinge.GetComponentsInChildren<MeshFilter>().OrderByDescending(m => m.sharedMesh != null ? m.sharedMesh.bounds.size.sqrMagnitude : 0f).FirstOrDefault(); if (!l.Check(leaf != null, name + ": a leaf on its hinge")) return;
            Bounds b = leaf.sharedMesh.bounds; Vector3 s = leaf.transform.lossyScale; s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)); Vector3 half = Vector3.Scale(b.extents, s) * 0.8f, at = leaf.transform.TransformPoint(b.center); Quaternion turn = leaf.transform.rotation, home = hinge.localRotation;
            hinge.localRotation = home * Quaternion.Euler(0f, angle, 0f); List<string> left = Cut(drawn, null, at, half, turn); hinge.localRotation = home;
            l.Check(left.Count == 0, $"{name}: open, nothing is left in its doorway{(left.Count > 0 ? ": " + string.Join(", ", left.Take(6)) : "")}");
            string[] still = hinge.GetComponentsInChildren<Renderer>(true).Where(r => (GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) != 0).Select(r => r.name).ToArray(); l.Check(still.Length == 0, $"{name}: free to move in a build{(still.Length > 0 ? ", but static: " + string.Join(", ", still) : "")}");
        }

        /// <summary>The drawn things whose triangles go through a box (none of <paramref name="but"/>'s own).</summary>
        private static List<string> Cut(MeshRenderer[] drawn, Transform but, Vector3 at, Vector3 half, Quaternion turn)
        {
            var found = new List<string>(); var round = new Bounds(at, Vector3.zero); Quaternion back = Quaternion.Inverse(turn);
            for (int i = 0; i < 8; i++) round.Encapsulate(at + turn * Vector3.Scale(half, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) * 0.5f - 1f)));
            foreach (MeshRenderer r in drawn)
            {
                if (r == null || !r.gameObject.activeInHierarchy || but != null && r.transform.IsChildOf(but) || !r.bounds.Intersects(round)) continue; UnityEngine.Mesh m = r.GetComponent<MeshFilter>().sharedMesh; Vector3[] v = m.vertices; int[] t = m.triangles; if (v.Length == 0) continue;
                for (int i = 0; i < v.Length; i++) v[i] = back * (r.transform.TransformPoint(v[i]) - at);
                for (int i = 0; i < t.Length; i += 3) if (Through(v[t[i]], v[t[i + 1]], v[t[i + 2]], half)) { found.Add(r.name); break; }
            }
            return found;
        }

        /// <summary>A triangle and a box round the origin: do they touch? (No line parts them.)</summary>
        private static bool Through(Vector3 a, Vector3 b, Vector3 c, Vector3 half)
        {
            bool Parted(Vector3 along) { if (along.sqrMagnitude < 1e-12f) return false; float x = Vector3.Dot(a, along), y = Vector3.Dot(b, along), z = Vector3.Dot(c, along), r = half.x * Mathf.Abs(along.x) + half.y * Mathf.Abs(along.y) + half.z * Mathf.Abs(along.z); return Mathf.Min(x, Mathf.Min(y, z)) > r || Mathf.Max(x, Mathf.Max(y, z)) < -r; }
            Vector3 ab = b - a, bc = c - b, ca = a - c; if (Parted(Vector3.right) || Parted(Vector3.up) || Parted(Vector3.forward) || Parted(Vector3.Cross(ab, bc))) return false;
            foreach (Vector3 e in new[] { ab, bc, ca }) if (Parted(Vector3.Cross(Vector3.right, e)) || Parted(Vector3.Cross(Vector3.up, e)) || Parted(Vector3.Cross(Vector3.forward, e))) return false;
            return true;
        }
    }
}
#endif
