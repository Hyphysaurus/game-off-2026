#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The Stairway Run's downstairs helpers (D-0265), his 26 Nov play: he came down as the kid with no charge and no core
    /// downstairs, and the car and the track are toy-sized. Each is a small step the maker calls, under Room/StairwayRun:
    /// a Toggle shift core by the landing cushion (awake, never spent), an ammo box beside it, glide boost rings on the
    /// way down from the sprint gap, and the Tan Splinter switched off for now ("we dont need that just yet"). Every
    /// spot and switch is on StairwaySettings; each is checked for what stands there and written in the report.
    /// </summary>
    public static partial class CourseBuilder
    {
        const string StairAmmoPiece = "Assets/_Game/Prefabs/Pieces/Weapons/AmmoBox.prefab";

        /// <summary>The top of the solid thing under (x, z) downstairs (not the run's own pieces), or the floor.</summary>
        static float DownFloorUnder(Vector3 spot, Transform root)
        {
            float best = DownFloor;
            foreach (var h in Physics.RaycastAll(new Vector3(spot.x, DownCeiling - 1f, spot.z), Vector3.down, DownCeiling - DownFloor + 1f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(root) && h.point.y > best) best = h.point.y;
            return best;
        }

        /// <summary>Reports anything solid (not the run's own) within <paramref name="clear"/> of <paramref name="at"/>.</summary>
        static void HelperClearReport(string label, Vector3 at, float clear, Transform root, Transform self)
        {
            Physics.SyncTransforms();
            foreach (var c in Physics.OverlapSphere(at, clear, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(root) && (self == null || !c.transform.IsChildOf(self)) && c.gameObject.activeInHierarchy)
                { SRep.Add($"NOT clear: {label} at {at} meets {PathOf(c.transform)}"); return; }
        }

        /// <summary>A Toggle core by the cushion, made as CoreD_Window is (Core: Toggle, awake, uses 0 = never spent).</summary>
        static void StairLandingCore(Transform root, StairwaySettings s)
        {
            var coreMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/ShiftCore.mat");
            float floor = DownFloorUnder(s.coreSpot, root);
            var at = new Vector3(s.coreSpot.x, floor + s.coreHeight, s.coreSpot.z);
            var core = Core("Core_Landing", Child(root, "Helpers"), at, ShiftSource.Mode.Toggle, coreMat, false);
            HelperClearReport("the landing core", at, s.helperClear, root, core.transform);
            Log.AppendLine($"6. shift core: Core_Landing (Toggle, awake, never spent) at {at}, {s.coreHeight} over the floor under it ({floor:F1})");
        }

        /// <summary>The AmmoBox piece (MazeAmmo's) by the cushion, on whatever is under its spot.</summary>
        static void StairLandingAmmo(Transform root, StairwaySettings s)
        {
            var pre = AssetDatabase.LoadAssetAtPath<GameObject>(StairAmmoPiece);
            if (pre == null) { SRep.Add($"NOT placed: the ammo box (no {StairAmmoPiece}: run Shift Jam > Workshop > Build Ammo Pieces)"); return; }
            var box = (GameObject)PrefabUtility.InstantiatePrefab(pre, Child(root, "Helpers")); box.name = "LandingAmmo";
            float floor = DownFloorUnder(s.ammoSpot, root);
            box.transform.SetPositionAndRotation(new Vector3(s.ammoSpot.x, floor, s.ammoSpot.z), Quaternion.identity);
            box.transform.position += Vector3.up * (floor + 0.005f - B(box).min.y);
            if (box.TryGetComponent(out AmmoBox ab))
            {
                var so = new SerializedObject(ab);
                so.FindProperty("magazines").intValue = s.ammoMagazines;
                so.FindProperty("respawnSeconds").floatValue = s.ammoRespawnSeconds;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(ab);
            }
            else SRep.Add("NOT set: the ammo box's magazines (no AmmoBox on the piece)");
            HelperClearReport("the landing ammo box", B(box).center, B(box).extents.magnitude + s.helperClear, root, box.transform);
            Log.AppendLine($"6. ammo box: LandingAmmo at {box.transform.position}, {s.ammoMagazines} magazines, back after {s.ammoRespawnSeconds} s");
        }

        /// <summary>Glide boost rings (the Glide Boosters' piece) on the way down, each facing the next.</summary>
        static void StairGlideRings(Transform root, StairwaySettings s)
        {
            var ring = AssetDatabase.LoadAssetAtPath<GameObject>(RingPiece);
            if (ring == null) { SRep.Add($"NOT placed: glide rings (no {RingPiece}: run Shift Jam > Workshop > Build Racing Pieces)"); return; }
            var spots = s.glideRingSpots;
            if (spots == null || spots.Length == 0) { SRep.Add("NOT placed: glide rings (Glide Ring Spots is empty)"); return; }
            var parent = Child(root, "GlideRings");
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 next = i + 1 < spots.Length ? spots[i + 1] : spots.Length > 1 ? spots[i] + (spots[i] - spots[i - 1]) : spots[i] + Vector3.down;
                Ring(ring, parent, "GlideRing_" + (i + 1), spots[i], Quaternion.LookRotation(next - spots[i]));
                var r = parent.Find("GlideRing_" + (i + 1)); r.localScale = Vector3.one * s.glideRingScale;
                HelperClearReport("glide ring " + (i + 1), spots[i], s.glideRingScale * 1.5f, root, r);
            }
            Log.AppendLine($"6. glide rings: {spots.Length} on the way down from the sprint gap to the cushion, size {s.glideRingScale}");
        }

        /// <summary>Toy pieces on a straight run (from <paramref name="a"/> to <paramref name="b"/>) to steer round, each on the
        /// road under its spot, off the middle; anything else solid it meets is reported.</summary>
        static void StairObstacles(Transform root, Vector3 a, Vector3 b, XwKit kit, Transform trackRoot, StairwaySettings s)
        {
            var spots = s.obstacleSpots; var pieces = s.obstaclePieces;
            if (spots == null || spots.Length == 0 || pieces == null || pieces.Length == 0) { SRep.Add("NOT placed: obstacles (Obstacle Spots or Obstacle Pieces is empty)"); return; }
            var parent = Child(root, "Obstacles");
            Vector3 along = (b - a).normalized, right = Vector3.Cross(Vector3.up, along);
            float roadHalf = kit.Shape.RoadHalf * XwScale;
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 want = Vector3.Lerp(a, b, Mathf.Clamp01(spots[i].x)) + right * (spots[i].y * roadHalf);
                Vector3 on = RoadUnder(want, trackRoot);
                var go = Spawn(pieces[i % pieces.Length], "Obstacle_" + (i + 1), parent, on, new Vector3(0f, 30f * i, 0f), s.obstacleScale);
                go.transform.position += Vector3.up * (on.y + 0.01f - B(go).min.y);
                if (!go.GetComponentsInChildren<Collider>().Any()) { var bb = B(go); var bc = go.AddComponent<BoxCollider>(); bc.center = go.transform.InverseTransformPoint(bb.center); bc.size = bb.size; }
                Physics.SyncTransforms();
                var gb = B(go);
                foreach (var c in Physics.OverlapBox(gb.center, gb.extents * 0.95f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if (!c.transform.IsChildOf(root) && c.gameObject.activeInHierarchy) { SRep.Add($"NOT clear: {go.name} at {go.transform.position} meets {PathOf(c.transform)}"); break; }
                Log.AppendLine($"2. obstacle {go.name} ({pieces[i % pieces.Length]}) at {go.transform.position}, {spots[i].y:+0.0;-0.0} of the road's half width off its middle");
            }
        }

        /// <summary>The Tan Splinter switched off (its squad, its gate and its prompts with it), put back by the next run.</summary>
        static void StairTanSplinterOff(Transform down, System.Action<GameObject, string> hide)
        {
            var squad = down.Find("TanSplinter");
            if (squad == null) { Log.AppendLine("6. Tan Splinter: none under Downstairs (nothing to switch off)"); return; }
            hide(squad.gameObject, "the Tan Splinter is not wanted yet (StairwayRun > Tan Splinter Off)");
        }
    }
}
#endif
