#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0594: what stood round the old stairs upstairs, put where the new ones leave room: the veranda's two posts under the stairs' bay end
    /// under it, the porch lamp there hangs further east; the table with the trays stands under the painting beside the playroom's door, the marbles between
    /// their cushions under the first window, the discs and their rug with the windows' wall; the hall is as deep on the map. In the scene and in GameHomes alike.
    /// Re-run safe, after Land Upstairs.</summary>
    public static class StairHallLander
    {
        [MenuItem("Shift Jam/House/What Stood Round The Old Stairs (D-0594)")]
        public static void Land()
        {
            var l = new MiniGameLanding("StairHall"); if (!l.Open("Stair Hall (made and gone)")) return;
            var u = AssetDatabase.LoadAssetAtPath<UpstairsLayout>(UpstairsLayout.Path); GameHomes homes = GameHomes.Load(); if (!l.Check(u != null && homes != null, "the layout and the homes")) { l.Finish(); return; }

            // ---- the veranda under the stairs' bay
            Transform porch = Objectives.Resolve(l.Scene, "Environment/Zones/R0_Outside/Grounds (D-0280)/Porch 2 (Veranda)"); const float Foot = -51.6f; int posts = 0;
            if (l.Check(porch != null, "the veranda")) foreach (Transform t in porch.GetComponentsInChildren<Transform>().Where(t => t.name == "TSP_House_Pole_01A"))
            {
                Bounds b = Of(t); if (b.center.x < 319f || b.center.x > 463f || Mathf.Abs(b.max.y - Foot) < 0.2f) continue; float floor = b.min.y; Vector3 s = t.localScale; s.y *= (Foot - floor) / b.size.y; t.localScale = s; t.position += Vector3.up * (floor - Of(t).min.y); posts++; EditorUtility.SetDirty(t);
            }
            l.Say($"{posts} posts end under the stairs' bay");
            Piece(l, homes, "Garden", "Porch lamp", p => Mathf.Abs(p.x - 440f) < 12f && p.z < 124f, new Vector3(60f, 0f, 0f), 0f);

            // ---- the hall's games and what they stand on
            Vector3 to = new Vector3(332f, 0f, 45f);
            Piece(l, homes, "Games Room", "Hall table", p => p.z > 90f && p.z < 124f, to - new Vector3(303f, 0f, 106.8f), 0f); Game(l, homes, "Spot The Difference", "two trays of toys on the table under the painting, beside the playroom's door", p => p.z > 90f, new Vector3(332f, float.NaN, 45.8f), 174f);
            Piece(l, homes, "Games Room", "Pillow", p => Mathf.Abs(p.x - 384f) < 3f && p.z < 124f, new Vector3(154f - 384f, 0f, 145f - 112f), 0f); Piece(l, homes, "Games Room", "Pillow", p => Mathf.Abs(p.x - 428f) < 3f && p.z < 124f, new Vector3(190f - 428f, 0f, 132f - 102f), 24f);
            Game(l, homes, "Mancala", "between two cushions under the hall's first window", p => p.x > 380f, new Vector3(171f, float.NaN, 139f), 344f);
            foreach (float x in new[] { 218f, 262f }) Piece(l, homes, "Games Room", "Pillow", p => Mathf.Abs(p.x - x) < 3f && p.z > 90f && p.z < 124f, new Vector3(x < 240f ? 1f : 0f, 0f, 38f), 0f); Game(l, homes, "Reversi", null, p => p.z < 124f, new Vector3(240f, float.NaN, 145f), float.NaN);
            EditorUtility.SetDirty(homes); Physics.SyncTransforms();
            foreach (string line in GameHomesLander.Misfits(homes, "Games Room")) l.Say("LOOK: " + line);

            // ---- the map
            MapRoom hall = Object.FindObjectsByType<MapRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(m => m.name == "MapRoom Upstairs Hall"); if (l.Check(hall != null, "the hall on the map")) { hall.transform.position = new Vector3((u.hall.xMin + u.landing.xMax) * 0.5f, 0f, (u.hall.yMin + u.hall.yMax) * 0.5f); var so = new SerializedObject(hall); so.FindProperty("size").vector3Value = new Vector3(u.landing.xMax - u.hall.xMin, u.tall, u.hall.height); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(hall); }
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }

        private static Bounds Of(Transform t) { Bounds b = default; bool any = false; foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } return b; }

        /// <summary>One of the homes' pieces moved and turned, where it stood before; the one in the scene and the one written down.</summary>
        private static void Piece(MiniGameLanding l, GameHomes homes, string room, string name, System.Func<Vector3, bool> where, Vector3 by, float turn)
        {
            int n = 0; GameObject root = l.Scene.GetRootGameObjects().FirstOrDefault(g => g.name == GameHomesLander.RootName); Transform on = root != null ? root.transform.Find(room) : null;
            if (on != null) foreach (Transform t in on.Cast<Transform>().Where(t => t.name == name && where(t.position)).ToList()) { t.SetPositionAndRotation(t.position + by, Quaternion.Euler(0f, turn, 0f) * t.rotation); EditorUtility.SetDirty(t); n++; }
            int w = 0; for (int i = 0; i < homes.pieces.Length; i++) { GameHomes.Piece p = homes.pieces[i]; if (p.room != room || p.name != name || !where(p.position)) continue; p.position += by; p.turn = (Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(p.turn)).eulerAngles; homes.pieces[i] = p; w++; }
            l.Say($"{name}: {n} moved, {w} written down"); if (n != w) l.Say("LOOK: " + name + " is not in both");
        }

        private static void Game(MiniGameLanding l, GameHomes homes, string game, string what, System.Func<Vector3, bool> where, Vector3 to, float yaw)
        {
            int i = System.Array.FindIndex(homes.homes, h => h.game == game); if (!l.Check(i >= 0, game + " has a home")) return; GameHomes.Home h = homes.homes[i]; if (!where(h.position)) { l.Say(game + " is there already"); return; }
            if (float.IsNaN(to.y)) to.y = h.position.y; h.position = to; if (!float.IsNaN(yaw)) h.turn = new Vector3(0f, yaw, 0f); if (what != null) h.what = what; homes.homes[i] = h;
            if (l.Check(GameHomesLander.Find(game, out Transform root, out Component spot), game + " in the scene")) GameHomesLander.Pose(root, spot, h.position, h.turn);
        }
    }
}
#endif
