#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0560, his picture from v32 ("some of the outdoor stuff cutting into the main room"): the upstairs' south brick and its big roof ran on
    /// to the playroom's door piece, 65 into the room. Puts the two meshes right as they stand (a new Land Upstairs lays them right by
    /// itself), then looks through every room for any piece of the house's outside. Re-run safe.</summary>
    public static class UpstairsSkinLander
    {
        private const string Folder = "Assets/_Game/Data/House/";
        // the inside of each room: west, east, floor, top, south, north
        private static readonly (string name, float x0, float x1, float y0, float y1, float z0, float z1)[] Rooms =
        {
            ("bedroom", -130f, 130f, 0f, 130f, -130f, 130f), ("playroom", 285f, 675f, 0f, 130f, -302f, 22f), ("games room", 135f, 281f, 0f, 96f, -119f, 60f), ("upstairs hall", 135f, 340f, 0f, 96f, 62f, 124f),
            ("hallway", -60f, 232f, 0f, 27f, -160f, -140f), ("downstairs", 30f, 680f, -160f, -30f, -330f, 60f), ("garage", -128f, 24f, -160f, -31f, -128f, 128f),
        };

        [MenuItem("Shift Jam/House/Upstairs Brick Out Of The Playroom (D-0560)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Skin"); if (!l.Open("Skin (made and gone)")) return;
            var u = AssetDatabase.LoadAssetAtPath<UpstairsLayout>(UpstairsLayout.Path); var shell = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath); if (!l.Check(u != null && shell != null, "the upstairs' layout and the shell's settings")) { l.Finish(); return; }
            float side = CourseBuilder.PlayroomSide(u), inside = Rooms[1].z1;
            foreach (string part in new[] { "Upstairs_Brick", "Upstairs_Slate" })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + part + ".asset"); if (!l.Check(mesh != null, part)) continue;
                Vector3[] v = mesh.vertices; Vector2[] uv = mesh.uv; float door = float.NaN;
                // a piece that starts west of the wall and ends in the room ends at the wall
                for (int i = 0; i + 3 < v.Length; i += 4) { float x0 = Enumerable.Range(i, 4).Min(k => v[k].x), x1 = Enumerable.Range(i, 4).Max(k => v[k].x), z0 = Enumerable.Range(i, 4).Min(k => v[k].z); if (x0 < side - 1f && x1 > side + 5f && z0 < inside) { door = x1; Move(i, x1); l.Say($"{part}: a piece from x {x0:F0} to {x1:F0} ends at {side:F1} now"); } }
                // and the roof north of the room, which began where that one ended, begins at the wall
                if (!float.IsNaN(door)) for (int i = 0; i + 3 < v.Length; i += 4) { float x0 = Enumerable.Range(i, 4).Min(k => v[k].x), z0 = Enumerable.Range(i, 4).Min(k => v[k].z); if (Mathf.Abs(x0 - door) < 0.5f && z0 > inside && part == "Upstairs_Slate") { Move(i, x0); l.Say($"{part}: the roof over the bridge begins at {side:F1} now"); } }
                void Move(int quad, float from) { for (int k = quad; k < quad + 4; k++) if (Mathf.Abs(v[k].x - from) < 0.01f) { v[k].x = side; uv[k].x = side / shell.textureTile; } }
                if (float.IsNaN(door)) { l.Say(part + ": right already"); continue; }
                mesh.vertices = v; mesh.uv = uv; mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            }
            AssetDatabase.SaveAssets();

            // no piece of any outside may stand in a room
            var bad = new List<string>(); int looked = 0;
            foreach (MeshFilter mf in l.All.Where(t => t != null && t.parent != null && (t.parent.name == "Outside" && t.root.name == CourseBuilder.UpstairsRoot || t.parent.name.StartsWith("House Shell"))).Select(t => t.GetComponent<MeshFilter>()).Where(m => m != null && m.sharedMesh != null))
            {
                Vector3[] v = mf.sharedMesh.vertices.Select(mf.transform.TransformPoint).ToArray();
                for (int i = 0; i + 3 < v.Length; i += 4)
                {
                    looked++; var q = new Bounds(v[i], Vector3.zero); for (int k = 1; k < 4; k++) q.Encapsulate(v[i + k]);
                    foreach (var r in Rooms)
                    {
                        const float In = 3f; Vector3 lo = Vector3.Max(q.min, new Vector3(r.x0 + In, r.y0 + In, r.z0 + In)), hi = Vector3.Min(q.max, new Vector3(r.x1 - In, r.y1 - In, r.z1 - In)), size = hi - lo;
                        if (size.x < -0.001f || size.y < -0.001f || size.z < -0.001f) continue; if (new[] { size.x, size.y, size.z }.OrderBy(n => n).ElementAt(1) > 2f) bad.Add($"{mf.name} {q.min:F0} to {q.max:F0} in the {r.name}");
                    }
                }
            }
            l.Check(looked > 100 && bad.Count == 0, $"{looked} pieces of the house's outside, none in a room" + (bad.Count > 0 ? ": " + string.Join("; ", bad.Take(6)) : ""));
            l.Picture("skin-playroom", new Vector3(520f, 118f, -235f), new Vector3(300f, 45f, -50f), 62f); l.Picture("skin-corner", new Vector3(420f, 70f, -120f), new Vector3(292f, 50f, 10f), 70f); l.Picture("skin-outside", new Vector3(200f, 190f, -330f), new Vector3(240f, 60f, -60f), 55f); l.Picture("skin-roof", new Vector3(60f, 330f, 260f), new Vector3(290f, 90f, 20f), 45f);
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }
    }
}
#endif
