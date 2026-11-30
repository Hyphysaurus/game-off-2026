#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0292, his "for color corner, dont gate it behind a door, simply gate it behind a zone gate but it should feel
    /// like its a part of the living room": the Colour Corner under the blanket fort in Greybox's living room. The corner
    /// room's grey toys (its CcProps table, turned round so its near side is the fort's mouth, south) stand on the floor
    /// round the fort's reading rug, and the rug itself goes grey too; the corner's three mischief soldiers, its supply
    /// crate, a dart pistol stand at the mouth, two warm lamps under the blanket. A ColourCornerZone box over the fort's
    /// inside switches the corner on as the player walks in (its readout, paint loaded, Enter plays again) and carries
    /// a local Volume with the corner's grade, so only the fort goes grey. The corner's own mats are left out: the fort's
    /// chairs stand where they would lie. A toy that would stand in a chair or a cushion is moved toward the middle, or
    /// left out and reported. Remade on every run (its own parent only). The playroom's door to the Colour Corner scene
    /// is switched off; the scene itself stays (the title's Playground still opens it).
    /// </summary>
    public static partial class CourseBuilder
    {
        const string FortPath = "Environment/Zones/Downstairs/BlanketFort";
        const string FortCornerName = "Colour Corner (D-0292)";
        const string FortRug = "Oval reading rug";
        const string PlayroomColourDoor = "Environment/Zones/R3_Playroom/Hub_Doors/Hub_COLOURCORNER";
        static readonly Vector3 FortZoneSize = new Vector3(70f, 57f, 86f);   // the inside, between the blanket folds, floor to crown
        const float FortGap = 1.5f;                                          // room kept between a toy and a chair or cushion
        const float FortSpread = 1.4f;                                       // the corner's table (about 42 across) opened out to fill the fort (70 by 86)

        [MenuItem("Shift Jam/House/Land Fort Colour Corner (D-0292)")]
        static void LandFortColourCornerMenu() => Debug.Log(LandFortColourCorner(SceneManager.GetActiveScene()));

        /// <summary>For a batch landing script (Editor folder): the same as the menu, on an open scene.</summary>
        public static string LandFortColourCornerForBatch(Scene scene) => LandFortColourCorner(scene);

        /// <summary>Makes (or remakes) the corner under the fort in <paramref name="scene"/> (Greybox, open). Marks the scene
        /// changed; the caller saves. Returns the report.</summary>
        internal static string LandFortColourCorner(Scene scene)
        {
            var b = new StringBuilder("[FortColour] ");
            Transform fort = Objectives.Resolve(scene, FortPath);
            if (fort == null) return b.Append("NOT landed: no ").Append(FortPath).ToString();
            var settings = AssetDatabase.LoadAssetAtPath<PaintSettings>("Assets/_Game/Resources/" + PaintSettings.ResourceName + ".asset");
            var ball = AssetDatabase.LoadAssetAtPath<PaintBall>("Assets/_Game/Prefabs/Combat/PaintBall.prefab");
            var soldierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Combat/MischiefSoldier.prefab");
            if (settings == null || ball == null || soldierPrefab == null) return b.Append("NOT landed: the paint settings, the paint ball or the mischief soldier is missing").ToString();

            Transform old = fort.Find(FortCornerName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(FortCornerName).transform;
            root.SetParent(fort, false);
            Transform props = Child(root, "Props"), soldiers = Child(root, "Soldiers"), level = Child(root, "Level");

            Transform rug = fort.Find(FortRug);
            Bounds fortBox = B(fort.gameObject);
            Vector3 centre = rug != null ? B(rug.gameObject).center : fortBox.center;
            float floor = rug != null ? B(rug.gameObject).max.y : fortBox.min.y;
            // What a toy must keep clear of: the fort's own solid parts under the crown (chairs, cushions, pillows, folds).
            var solid = new HashSet<Collider>(fort.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger && c.transform != rug && !c.transform.IsChildOf(root)));
            Physics.SyncTransforms();

            // The corner's table turned round: its near side (+z in the corner room) becomes the fort's mouth (-z).
            Vector3 At(float x, float z) => centre + new Vector3(x * FortSpread, 0f, -z * FortSpread);
            var things = new List<Colourable>();
            var log = new StringBuilder();
            if (rug != null && rug.GetComponent<Colourable>() == null) things.Add(rug.gameObject.AddComponent<Colourable>());
            else if (rug != null) things.Add(rug.GetComponent<Colourable>());
            int moved = 0, left = 0;
            foreach (var p in CcProps)
            {
                var go = Spawn(p.prefab, p.name, props, At(p.x, p.z), CcTurn(p.turn) + new Vector3(0f, 180f, 0f), 1f);
                Rest(go, floor, null);
                foreach (var body in go.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(body);
                if (!Clear(go, centre, solid, ref moved)) { log.Append(p.name).Append(" left out (no room); "); Object.DestroyImmediate(go); left++; continue; }
                things.Add(go.AddComponent<Colourable>());
                if (p.name == CcSoftProp) go.AddComponent<PaintSoft>();
            }

            var minds = new List<MischiefSoldier>();
            for (int i = 0; i < CcSoldiers.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(soldierPrefab, soldiers);
                go.name = "Soldier" + (i + 1);
                go.transform.SetPositionAndRotation(At(CcSoldiers[i].x, CcSoldiers[i].y) + Vector3.up * (floor + CcSoldierLift - centre.y), Quaternion.Euler(CcTurn(CcSoldierTurn) + new Vector3(0f, 180f, 0f)));
                minds.Add(go.GetComponent<MischiefSoldier>());
            }

            // The supply crate (every reserve filled) and a dart pistol at the mouth, for a player who comes in unarmed.
            var crate = AssetDatabase.LoadAssetAtPath<GameObject>(AmmoPieces.CratePath);
            if (crate != null)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(crate, level);
                c.name = "SupplyCrate";
                c.transform.position = At(CcSupplyAt.x, CcSupplyAt.y) + Vector3.up * (floor - centre.y);
            }
            var standPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DartPistolStand);
            if (standPrefab != null)
            {
                var s = (GameObject)PrefabUtility.InstantiatePrefab(standPrefab, level);
                s.name = "PaintPistolStand";
                s.transform.SetPositionAndRotation(centre + new Vector3(-8f, floor - centre.y, -30f), Quaternion.Euler(0f, 180f, 0f));
            }

            // Two warm lamps under the blanket: the corner brightens them as the colour comes back.
            float lampY = floor + Mathf.Min(35f, (fortBox.max.y - floor) * 0.6f);
            var lights = new List<Light>
            {
                PointLight("CornerLamp", level, new Vector3(centre.x, lampY, centre.z), 80f, 2.2f, CcWarm),
                PointLight("CornerFill", level, new Vector3(centre.x - 15f, lampY - 8f, centre.z - 25f), 55f, 0.8f, CcFillWarm),
            };

            var paint = Child(level, "PaintSplats").gameObject.AddComponent<PaintSplats>();
            Set(paint, "skips", false);   // paint balls always break here: a skipped shot would colour nothing

            var corner = root.gameObject.AddComponent<ColourCorner>();
            SetArray(corner, "things", things.Cast<Object>().ToArray());
            SetArray(corner, "soldiers", minds.Cast<Object>().ToArray());
            SetArray(corner, "lights", lights.Cast<Object>().ToArray());
            Set(corner, "paint", paint);
            var hud = root.gameObject.AddComponent<ColourCornerHud>();
            Set(hud, "corner", corner);

            // The zone gate: the fort's inside, its grade local to it.
            var zoneGo = new GameObject("Zone");
            zoneGo.transform.SetParent(root, false);
            zoneGo.transform.position = new Vector3(centre.x, floor + FortZoneSize.y * 0.5f - 1f, centre.z);
            var box = zoneGo.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = FortZoneSize;
            zoneGo.layer = 2;
            var grade = zoneGo.AddComponent<Volume>();
            grade.isGlobal = false; grade.blendDistance = 6f; grade.priority = 10f; grade.sharedProfile = CcGradeProfile(settings);
            Set(corner, "grade", grade);
            var zone = zoneGo.AddComponent<ColourCornerZone>();
            Set(zone, "corner", corner); Set(zone, "hud", hud); Set(zone, "paintShot", ball);
            SetArray(zone, "paintClips", (settings.fireClips ?? new AudioClip[0]).Cast<Object>().ToArray());

            // The playroom's door to the corner's own scene goes: the corner is here now.
            Transform door = Objectives.Resolve(scene, PlayroomColourDoor);
            if (door != null) door.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            b.Append($"{things.Count} grey things ({(rug != null ? "the rug and " : "")}{things.Count - (rug != null ? 1 : 0)} toys; {moved} moved in off a chair or cushion, {left} left out), {minds.Count} soldiers, ")
             .Append(crate != null ? "the supply crate, " : "NO supply crate, ").Append(standPrefab != null ? "a pistol stand, " : "NO pistol stand, ")
             .Append($"2 lamps, the zone {FortZoneSize} at {zoneGo.transform.position}; the playroom's corner door {(door != null ? "switched off" : "not found")}.");
            if (log.Length > 0) b.Append(" ").Append(log);
            return b.ToString();
        }

        /// <summary>Moves <paramref name="go"/> toward <paramref name="centre"/> until its box touches none of the fort's
        /// own colliders in <paramref name="solid"/> (their real shapes: a toy may stand between a chair's legs, under its
        /// seat), FortGap apart. The toys' table already keeps them apart from each other. False when ten steps do not do it.</summary>
        static bool Clear(GameObject go, Vector3 centre, HashSet<Collider> solid, ref int moved)
        {
            var hits = new Collider[32];
            for (int step = 0; step <= 10; step++)
            {
                Physics.SyncTransforms();
                Bounds me = B(go);
                int n = Physics.OverlapBoxNonAlloc(me.center, me.extents + Vector3.one * FortGap, hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int i = 0; i < n && !blocked; i++) blocked = solid.Contains(hits[i]);
                if (!blocked) { if (step > 0) moved++; return true; }
                Vector3 toward = centre - me.center; toward.y = 0f;
                if (toward.magnitude < 1f) return false;
                go.transform.position += toward * 0.15f;
            }
            return false;
        }
    }
}
#endif
