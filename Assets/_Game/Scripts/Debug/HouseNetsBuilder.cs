#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Hangs the nets under the overhangs (D-0282) into the open Greybox from Data/House/HouseShellSettings: for every
    /// upper room, where its floor stands over nothing (HouseTiles.Overhang: no ground floor room below), a trigger box
    /// from Net Gap under the floor's underside down Net Depth, stopping Net Clearance above anything built below it
    /// (the Stairway Run's tunnel), all on one object with a PitReset. Made again from nothing
    /// each run under the house root's "House Nets (D-0282)". On the Ignore Raycast layer, so the camera's, the
    /// interactor's and the ground checks' rays never meet it. Menu: Shift Jam > House > Land Under-Floor Nets (D-0282);
    /// the grounds maker runs it too. Marked changed, not saved.
    /// </summary>
    public static class HouseNetsBuilder
    {
        private const string Tag = "[Nets]";
        public const string RootName = "House Nets (D-0282)";
        private const int IgnoreRaycastLayer = 2;

        [MenuItem("Shift Jam/House/Land Under-Floor Nets (D-0282)")]
        public static void LandMenu() => Debug.Log(Land(SceneManager.GetActiveScene()));

        public static string Land(Scene scene)
        {
            var s = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath);
            if (s == null) return $"{Tag} NOT landed: no {HouseShellSettings.AssetPath} (land the house shell once first).\n";
            Transform house = Objectives.Resolve(scene, s.houseRoot);
            if (house == null) return $"{Tag} NOT landed: no {s.houseRoot}.\n";
            Transform old = house.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!s.nets) return $"{Tag} off (House Shell Settings > Nets): none hung.\n";

            HouseTiles tiles = HouseTiles.Read(house, s);
            Physics.SyncTransforms();   // the overlap checks below read the scene as it stands
            var root = new GameObject(RootName) { layer = IgnoreRaycastLayer };
            root.transform.SetParent(house, false);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.AddComponent<PitReset>();
            Vector3 scale = root.transform.lossyScale;
            var b = new StringBuilder();
            int count = 0;
            foreach (string room in tiles.UpperRooms())
            {
                if (System.Array.IndexOf(s.noNets, room) >= 0) { b.AppendLine($"{Tag} {room}: none, by House Shell Settings > No Nets."); continue; }
                List<Rect> parts = tiles.Overhang(room, out float bottom);
                if (parts.Count == 0) continue;
                float top = bottom - s.netGap;
                foreach (Rect p in parts)
                {
                    float low = Below(p, top, top - Mathf.Max(1f, s.netDepth), s.netClearance, out string under);
                    string where = $"x {p.xMin:F0}..{p.xMax:F0} z {p.yMin:F0}..{p.yMax:F0}";
                    if (top - low < s.netMinDepth) { b.AppendLine($"{Tag} {room}: NO net at {where}: only {top - low:F1} between the floor and {under}."); continue; }
                    var box = root.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.center = root.transform.InverseTransformPoint(new Vector3(p.center.x, (top + low) * 0.5f, p.center.y));
                    box.size = new Vector3(p.width / scale.x, (top - low) / scale.y, p.height / scale.z);
                    b.AppendLine($"{Tag} {room}: net at {where}, y {top:F0} down to {low:F0}{(under.Length > 0 ? $" (stops over {under})" : "")}.");
                    count++;
                }
            }
            b.AppendLine($"{Tag} {count} net box(es) under the overhangs: a player falling in goes back to its checkpoint (PitReset).");
            return b.ToString();
        }

        /// <summary>The net's bottom over <paramref name="piece"/>: <paramref name="low"/>, or Clearance over the highest
        /// solid thing that lies wholly under <paramref name="top"/> there (what spans past the top, a wall or the floor
        /// itself, does not count). <paramref name="under"/> names that thing, empty when nothing stopped it.</summary>
        private static float Below(Rect piece, float top, float low, float clearance, out string under)
        {
            under = "";
            var centre = new Vector3(piece.center.x, (top + low) * 0.5f, piece.center.y);
            var half = new Vector3(piece.width * 0.5f, (top - low) * 0.5f, piece.height * 0.5f);
            foreach (Collider c in Physics.OverlapBox(centre, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                float reach = c.bounds.max.y + clearance;
                if (c.bounds.max.y >= top || reach <= low) continue;
                low = reach;
                under = c.name;
            }
            return low;
        }
    }
}
#endif
