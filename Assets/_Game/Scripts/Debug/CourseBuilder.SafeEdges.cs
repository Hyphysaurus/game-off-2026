#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0639, his "no landings like this that might have a mistep and drop off": the playroom's old side door opened on to a doorstep 6.5
    /// deep, right over the stairwell, with a board 3 high round it. The stairs' own headroom needs the well as wide as it is and the playroom's desk
    /// stands against the wall beside the door, so neither could move. The playroom has the wide arch from the gallery since D-0567: this door is
    /// walled up, its doorstep is gone, and the well's railing runs on to the wall. Numbers: UpstairsLayout. New parts are under the scene's root
    /// "House Safe Edges"; what they replace is switched off, not deleted. Run it again after the upstairs was landed again.</summary>
    public static partial class CourseBuilder
    {
        internal const string SafeEdgesRoot = "House Safe Edges";

        [MenuItem("Shift Jam/House/Safe Edges: Close the Stairwell (D-0639)")] public static void SafeEdgesMenu() => Debug.Log(SafeEdges());

        public static string SafeEdges()
        {
            var l = new MiniGameLanding("SafeEdges"); if (!l.Open(SafeEdgesRoot)) return l.Log.ToString();
            var u = AssetDatabase.LoadAssetAtPath<UpstairsLayout>(UpstairsLayout.Path); if (u == null) { l.Fail("no " + UpstairsLayout.Path); return l.Log.ToString(); }
            DownMats.Load(); CloseStairwell(l, u); if (l.Ok) l.Say(HouseShellBuilder.Land(l.Scene)); if (l.Ok) DropCheck.Report(l);
            if (l.Ok) { EditorSceneManager.MarkSceneDirty(l.Scene); EditorSceneManager.SaveScene(l.Scene); AssetDatabase.SaveAssets(); }
            return l.Log + (l.Ok ? "[SafeEdges] LANDED and saved." : "[SafeEdges] FAILED, the scene was not saved.");
        }

        private static void CloseStairwell(MiniGameLanding l, UpstairsLayout u)
        {
            Transform up = Objectives.Resolve(l.Scene, UpstairsRoot), playroom = Objectives.Resolve(l.Scene, u.playroomWalls); if (up == null || playroom == null) { l.Fail("the upstairs or the playroom is missing"); return; }
            Transform floors = up.Find("Floors"), shell = up.Find("Shell"); float south = u.bridge.yMin, east = u.bridge.xMax, west = u.bridgeEnd;
            void Off(Transform t, string what) { if (l.Check(t != null, "out of the way: " + what)) t.gameObject.SetActive(false); }
            Off(up.Find("Playroom Door"), "the side door"); foreach (string part in new[] { "Playroom sill", "Under the doorstep", "Doorstep edge" }) Off(floors.Find(part), part);
            foreach (string board in new[] { "west", "south", "east" }) Off(shell.Find("Well edge board " + board), "the board, " + board);
            Off(floors.Cast<Transform>().FirstOrDefault(t => t.name == "Floor_01" && Standing(t, b => b.min.x > west - 0.5f && b.max.x < east + 0.5f && b.max.z < south + u.doorstep + 0.5f)), "the doorstep");

            // the playroom's own wall again, as it was before the door was cut
            Transform cut = up.Find("Cut " + u.playroomWall); Off(cut, "the wall with the door in it"); Vector2 door = u.playroomDoor;
            Transform whole = playroom.Cast<Transform>().FirstOrDefault(t => t.name == u.playroomWall && Standing(t, b => b.min.x <= door.x && b.max.x >= door.y - 1f)); if (!l.Check(whole != null, "the playroom's whole wall")) return; whole.gameObject.SetActive(true);

            // the hall's side of it, down past the floor's edge where the well is
            Transform on = Child(l.Root, "Stairwell"); void Slab(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => Carpentry.Slab(on, name, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), m);
            Slab("Wall", door.x, door.y, 0f, u.playroomHigh, south - WallThick, south, DownMats.Paint); Slab("Wall under the floor", west, east, -8f, 0f, south - WallThick, south, DownMats.Paint);
            Slab("Boards over the beam", u.bridge.xMin, west, -0.2f, 0.05f, u.stairsNorth - 0.1f, u.hall.yMin + 0.1f, DownMats.Planks);   // the beam between the flights ends level with the boards: a pale strip flickered through them
            float half = u.stairsNorth - u.wellWall, line = u.landing.xMin - 1f; Slab("Foot of the railing", west, west + 1f, -2.4f, 0.1f, south, half, DownMats.Trim);
            var rails = new Carpentry(Child(l.Root, "Railings"), "SafeEdges"); rails.Rail(new Vector3(line, 0f, half), new Vector3(line, 0f, south + 1.4f), false, true); rails.Lay(); Physics.SyncTransforms();
        }

        /// <summary>Measured switched on, left as it was.</summary>
        private static bool Standing(Transform t, System.Func<Bounds, bool> here) { bool was = t.gameObject.activeSelf; t.gameObject.SetActive(true); Physics.SyncTransforms(); bool yes = here(B(t.gameObject)); t.gameObject.SetActive(was); return yes; }
    }
}
#endif
