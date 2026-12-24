#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0373 (see MonsterNest): in Greybox, under the bed (UnderBedDark's box): the nest (a pool of dark goo with a low
    /// purple light) at the far end from the bed's mouth, three night-lights (the cores' own orb, small, a warm light, a
    /// LightTarget the flashlight fills, wired to NestLight.Fill) spread through the cave clear of the lost toys, the brood
    /// (BedMonsters' four) and the bedroom gate joined to it. The star lamp moves out from under the bed onto the bed's top
    /// (his "we might need the space lamp in the main room so it can light up the whole room"). The knock-out step's words
    /// become the night-lights' (placeholder). Re-run safe. Shift Jam > House > Land Monster Nest (D-0373).
    /// </summary>
    public static class MonsterNestLander
    {
        private const string Tag = "[Nest]";
        private const string RootName = "Monster Nest (D-0373)";

        [MenuItem("Shift Jam/House/Land Monster Nest (D-0373)")]
        public static void Land()
        {
            var log = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Game/Scenes/Greybox.unity") scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) { Debug.LogWarning($"{Tag} Greybox has unsaved changes: nothing done."); return; }

            DarkZone cave = Object.FindObjectsByType<DarkZone>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(z => z.name == "UnderBedDark");
            Transform broodRoot = Objectives.Resolve(scene, "Environment/Zones/R1_Bedroom/Furniture/BedMonsters");
            BedroomGate gate = Object.FindFirstObjectByType<BedroomGate>(FindObjectsInactive.Include);
            GunSnatch snatch = Object.FindFirstObjectByType<GunSnatch>(FindObjectsInactive.Include);
            var orbPrefab = Resources.Load<GameObject>("FX/ShiftOrbVisual");
            var chickPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChickLamp);
            if (chickPrefab == null) log.AppendLine($"{Tag} no {ChickLamp}: the night-lights wear the orb");
            if (cave == null || broodRoot == null || orbPrefab == null) { Debug.LogWarning($"{Tag} NOT: cave {cave != null}, brood {broodRoot != null}, orb {orbPrefab != null}"); return; }

            var so = new SerializedObject(cave);
            Vector3 c = cave.transform.TransformPoint(so.FindProperty("centre").vector3Value);
            Vector3 size = so.FindProperty("size").vector3Value;
            float floor = c.y - size.y * 0.5f;
            SerializedProperty mouthProp = snatch != null ? new SerializedObject(snatch).FindProperty("mouth") : null;
            Vector3 mouth = mouthProp != null ? mouthProp.vector3Value : c + Vector3.left * size.x * 0.5f;
            // the far end from the mouth, along the cave's long side
            Vector3 away = new Vector3(c.x - mouth.x, 0f, c.z - mouth.z);
            if (away.sqrMagnitude < 1f) away = Vector3.forward;
            away.Normalize();
            float half = Mathf.Abs(Vector3.Dot(away, new Vector3(size.x * 0.5f, 0f, size.z * 0.5f))) * 0.8f;
            Vector3 nestAt = new Vector3(c.x, floor, c.z) + away * Mathf.Min(half, 40f);
            // kept inside the cave, 8 in from its sides (under the bed, never out past the sheet)
            nestAt.x = Mathf.Clamp(nestAt.x, c.x - size.x * 0.5f + 8f, c.x + size.x * 0.5f - 8f);
            nestAt.z = Mathf.Clamp(nestAt.z, c.z - size.z * 0.5f + 8f, c.z + size.z * 0.5f - 8f);

            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;

            // the nest: a pool of goo
            var nestGo = new GameObject("Nest");
            nestGo.transform.SetParent(root, false);
            nestGo.transform.position = nestAt;
            var goo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(goo.GetComponent<Collider>());
            goo.name = "Goo";
            goo.transform.SetParent(nestGo.transform, false);
            goo.transform.localScale = new Vector3(11f, 0.9f, 11f);
            goo.GetComponent<Renderer>().sharedMaterial = GooMaterial();
            var gooLight = new GameObject("Goo glow").AddComponent<Light>();
            gooLight.transform.SetParent(goo.transform, false);
            gooLight.transform.localPosition = Vector3.up * 2f;
            gooLight.type = LightType.Point; gooLight.range = 16f; gooLight.intensity = 1.6f; gooLight.color = new Color(0.55f, 0.25f, 0.95f); gooLight.shadows = LightShadows.None;
            var nest = nestGo.AddComponent<MonsterNest>();

            // three night-lights through the cave, clear of the lost toys
            Vector3 side = Vector3.Cross(Vector3.up, away);
            Vector3[] spots =
            {
                new Vector3(c.x, floor, c.z) + side * size.z * 0.28f - away * 6f,
                new Vector3(c.x, floor, c.z) - side * size.z * 0.28f - away * 6f,
                new Vector3(c.x, floor, c.z) - away * Mathf.Min(half, 30f) + side * 4f,
            };
            var lights = new NestLight[3];
            var lit = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Imports/GameBurp/TECH CHARGER Power Up 01.wav");
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("Night-light " + (i + 1));
                go.transform.SetParent(root, false);
                // D-0379, his "its not clear what the night lights are.. we need something different than the cores": a real
                // night lamp (ithappy's chick in its egg, Chess pack), standing on the floor, dark until the flashlight wakes it
                go.transform.position = Clear(spots[i]);
                var orb = Lamp(chickPrefab, go.transform, LampTall) ?? Orb(orbPrefab, go.transform, 2.6f);
                var l = new GameObject("Glow").AddComponent<Light>();
                l.transform.SetParent(go.transform, false);
                l.transform.localPosition = Vector3.up * LampTall * 0.55f;
                l.type = LightType.Point; l.range = 60f; l.intensity = 30f;   // D-0552: "should glow a lot brighter"
                l.color = new Color(1f, 0.82f, 0.5f); l.shadows = LightShadows.None;
                var col = go.AddComponent<SphereCollider>(); col.radius = LampTall * 0.5f; col.center = Vector3.up * LampTall * 0.5f;
                var target = go.AddComponent<LightTarget>();
                var tso = new SerializedObject(target);
                tso.FindProperty("fillSeconds").floatValue = 1.2f;
                tso.FindProperty("drainSeconds").floatValue = 0f;
                tso.FindProperty("repeatable").boolValue = false;
                // D-0381: the beam is looked for at the lamp's middle, not its foot (a point on the floor was always behind the floor)
                var aim = new GameObject("Light point").transform;
                aim.SetParent(go.transform, false);
                aim.localPosition = Vector3.up * LampTall * 0.55f;
                tso.FindProperty("point").objectReferenceValue = aim;
                tso.ApplyModifiedPropertiesWithoutUndo();
                var nl = go.AddComponent<NestLight>();
                nl.Setup(nest, l, orb, lit, chickPrefab == null);
                UnityEventTools.AddVoidPersistentListener(target.OnFilled, nl.Fill);
                lights[i] = nl;
                log.AppendLine($"{Tag} night-light {i + 1} at {go.transform.position}");
            }

            DarkMonster[] brood = broodRoot.GetComponentsInChildren<DarkMonster>(true);
            nest.Setup(brood, lights, goo.transform, gate, AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Imports/MonsterSfx/GetsUp/POP Brust 08.wav"));
            EditorUtility.SetDirty(nest);
            log.AppendLine($"{Tag} the nest at {nestAt}, its brood {brood.Length} ({string.Join(", ", brood.Select(b => b.name))}), the gate {(gate != null ? gate.name : "NONE")}");

            // the star lamp: out from under the bed, onto its top
            StarLamp lamp = Object.FindFirstObjectByType<StarLamp>(FindObjectsInactive.Include);
            // the bed's top under the cave's middle, never the lamp itself (a re-run finds it already standing there)
            RaycastHit top = default; bool found = false;
            if (lamp != null)
                foreach (RaycastHit h in Physics.RaycastAll(new Vector3(c.x, c.y + 300f, c.z), Vector3.down, 400f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                    if (!h.collider.transform.IsChildOf(lamp.transform)) { top = h; found = true; break; }
            if (lamp != null && lamp.transform.position.y > c.y + 35f) log.AppendLine($"{Tag} the star lamp stays on the shelf (D-0552)");
            else if (lamp != null && found && top.point.y > c.y + size.y * 0.5f)
            {
                Undo.RecordObject(lamp.transform, "lamp");
                lamp.transform.position = top.point;
                EditorUtility.SetDirty(lamp.transform);
                log.AppendLine($"{Tag} the star lamp onto the bed's top at {top.point} (on '{top.collider.name}')");
                // D-0377: under the bed its star spots reached 30 (the cave's low roof); out in the room they must reach the
                // walls and ceiling. Each spot's reach becomes the distance to what it looks at (plus a margin), and its
                // brightness grows with the square of that, so the stars land on the walls as bright as they did under the bed.
                // Re-run safe: brightness over reach squared stays what it was.
                // D-0382: on the bed top the toy box's turntable light swept past it every turn, waking a star sweep (and its
                // stun and sound) every few seconds: only a light in a player's hands wakes it now
                var lso = new SerializedObject(lamp);
                if (lso.FindProperty("target").objectReferenceValue is LightTarget lampTarget)
                {
                    var lto = new SerializedObject(lampTarget);
                    lto.FindProperty("inHandOnly").boolValue = true;
                    lto.ApplyModifiedPropertiesWithoutUndo();
                    log.AppendLine($"{Tag} the star lamp wakes only to a light in a player's hands");
                }
                var sl = new SerializedObject(lamp).FindProperty("stars");
                for (int i = 0; i < sl.arraySize; i++)
                {
                    if (!(sl.GetArrayElementAtIndex(i).objectReferenceValue is Light spot)) continue;
                    float reach = 160f;
                    foreach (RaycastHit h in Physics.RaycastAll(spot.transform.position, spot.transform.forward, 400f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                        if (!h.collider.transform.IsChildOf(lamp.transform)) { reach = h.distance; break; }
                    float range = Mathf.Clamp(reach * 1.25f, 30f, 400f);
                    float before = spot.range, bright = spot.intensity;
                    Undo.RecordObject(spot, "star reach");
                    spot.intensity = bright * (range * range) / Mathf.Max(1f, before * before);
                    spot.range = range;
                    EditorUtility.SetDirty(spot);
                    log.AppendLine($"{Tag}   star spot {spot.name}: meets the room at {reach:F0}, reach {before:F0} -> {range:F0}, brightness {bright:F1} -> {spot.intensity:F1}");
                }
            }
            else log.AppendLine($"{Tag} NOT: the star lamp {(lamp != null)} / the bed's top not found");

            // the step's words
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset");
            if (set != null)
            {
                var sset = new SerializedObject(set);
                SerializedProperty steps = sset.FindProperty("steps");
                for (int i = 0; i < steps.arraySize; i++)
                {
                    SerializedProperty e = steps.GetArrayElementAtIndex(i);
                    if (e.FindPropertyRelative("id").stringValue != "knock-out") continue;
                    e.FindPropertyRelative("text").stringValue = "Light the three night-lights under the bed";
                    sset.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(set);
                    log.AppendLine($"{Tag} the knock-out step now reads: Light the three night-lights under the bed");
                }
            }

            // D-0379, his "that ball should be fully inflated and not clipping in the floor under the bed": the lost toys
            // under the bed (D-0326) sat with their middles on the floor; each now rests its bottom on the floor
            GameObject lost = GameObject.Find("Under the bed (D-0326)");
            // D-0381, his "just remove it from under there": the basketball is too big for under the bed
            Transform ball = lost != null ? lost.transform.Find("Basketball_Ball_01") : null;
            if (ball != null) { Undo.DestroyObjectImmediate(ball.gameObject); log.AppendLine($"{Tag} the basketball taken out from under the bed"); }
            if (lost != null)
                foreach (Transform toy in lost.transform)
                {
                    Renderer[] rs = toy.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    Bounds tb = rs[0].bounds; foreach (Renderer r in rs) tb.Encapsulate(r.bounds);
                    // the cave's floor (the night-lights stand on it too); a ray found other toys' parts and lifted one onto them
                    float under = floor;
                    if (Mathf.Abs(tb.min.y - under) < 0.05f) continue;
                    Undo.RecordObject(toy, "rest on the floor");
                    toy.position += Vector3.up * (under - tb.min.y);
                    EditorUtility.SetDirty(toy);
                    log.AppendLine($"{Tag} '{toy.name}' moved {under - tb.min.y:F1} to rest on the floor (y {under:F1})");
                }

            // D-0383: the nest's sleep line says what it opened
            var nso = new SerializedObject(nest);
            nso.FindProperty("sleepLine").stringValue = "The light got them all!";   // D-0389: the book run no longer waits for the nest
            nso.ApplyModifiedPropertiesWithoutUndo();

            // D-0376: a coin trail from the cave's mouth past each night-light in turn (the way through the challenge)
            var trailsAsset = AssetDatabase.LoadAssetAtPath<CollectibleTrails>(CollectibleTrails.AssetPath);
            if (trailsAsset != null)
            {
                Vector3 mouthIn = new Vector3(c.x, floor, c.z) - away * Mathf.Min(half, 40f);
                var order = lights.Select(l => l.transform.position).OrderBy(p => (p - mouthIn).sqrMagnitude).ToList();
                var pts = new System.Collections.Generic.List<string> { $"{mouthIn.x:F1},{floor:F1},{mouthIn.z:F1}" };
                foreach (Vector3 p in order) pts.Add($"{p.x:F1},{floor:F1},{p.z:F1}");
                var list = (trailsAsset.trails ?? new CollectibleTrails.Trail[0]).Where(t => t == null || t.name != "nest_lights").ToList();
                list.Add(new CollectibleTrails.Trail { name = "nest_lights", zone = "R1_Bedroom", waypoints = pts.ToArray(), perSegment = 3, lift = 1.2f, size = 1.2f });
                // D-0383 (his "do all three" of the QoL list): (A) coins from the cave's mouth across the room to the
                // bedside book run's rift, the next thing the sleeping nest opens; (C) coins along the lamp ride book's path,
                // so the floating book reads as a ride. Their names are kept, so a re-run makes them again in place.
                list = list.Where(t => t == null || (t.name != "nest_to_bookrun" && t.name != "lamp_ride")).ToList();
                GameObject runGate = GameObject.Find("FlatZone_BedsideBooks/Entrance");
                if (runGate != null)
                {
                    Vector3 g0 = runGate.transform.position, m0 = new Vector3(mouth.x, floor, mouth.z) - away * 6f;
                    Vector3 mid = Vector3.Lerp(m0, g0, 0.5f);
                    list.Add(new CollectibleTrails.Trail { name = "nest_to_bookrun", zone = "R1_Bedroom",
                        waypoints = new[] { $"{m0.x:F1},{floor:F1},{m0.z:F1}", $"{mid.x:F1},{floor:F1},{mid.z:F1}", $"{g0.x + 6f:F1},{floor:F1},{g0.z - 6f:F1}" },
                        perSegment = 6, lift = 1.2f, size = 1.2f });
                    log.AppendLine($"{Tag} coin trail nest_to_bookrun: {m0} > {mid} > the book run's rift at {g0}");
                }
                else log.AppendLine($"{Tag} NOT: no FlatZone_BedsideBooks/Entrance for the trail to the book run");
                Transform rideBook = GameObject.Find("Bedroom Plus (D-0326)/Lamp ride (D-0328)/Lamp ride book")?.transform;
                Bounds rideBox = default;
                if (rideBook != null)
                {
                    // three coins on the ride book's top (made where it rests now, then given to the book below so they ride)
                    Renderer[] rr = rideBook.GetComponentsInChildren<Renderer>();
                    rideBox = rr[0].bounds; foreach (Renderer r in rr) rideBox.Encapsulate(r.bounds);
                    float topY = rideBox.max.y - 0.5f;
                    list.Add(new CollectibleTrails.Trail { name = "lamp_ride", zone = "R1_Bedroom",
                        waypoints = new[] { $"{rideBox.min.x + 1.2f:F2},{topY:F2},{rideBox.center.z:F2}", $"{rideBox.max.x - 1.2f:F2},{topY:F2},{rideBox.center.z:F2}" },
                        perSegment = 2, lift = 1.2f, size = 1.2f });
                }
                trailsAsset.trails = list.ToArray();
                EditorUtility.SetDirty(trailsAsset);
                AssetDatabase.SaveAssets();
                string report = CollectibleBuilder.Land(scene);
                foreach (string l in (report ?? "").Split('\n')) if (l.Contains("nest_lights") || l.Contains("nest_to_bookrun") || l.Contains("lamp_ride")) log.AppendLine($"{Tag}   {l.Trim()}");
                if (rideBook != null)
                {
                    int rode = 0;
                    foreach (Transform coin in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (coin.name.StartsWith("Coin lamp_ride")) { coin.SetParent(rideBook, true); rode++; }
                    log.AppendLine($"{Tag} {rode} coins ride on the lamp ride book (Land Coins alone leaves them where it rests)");
                }
                log.AppendLine($"{Tag} coin trail nest_lights: {string.Join(" > ", pts)}");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} LANDED and saved.");
            Debug.Log(log.ToString());
        }

        /// <summary>A floor spot clear of things (a lost toy): moved a little round until nothing solid is within 3.</summary>
        private static Vector3 Clear(Vector3 at)
        {
            for (int k = 0; k < 12; k++)
            {
                Vector3 p = at + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * (k == 0 ? 0f : 5f);
                if (!Physics.CheckSphere(p + Vector3.up * 2.6f, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return p;
            }
            return at;
        }

        private const string ChickLamp = "Assets/ithappy/Chess_Pack_Free/Prefabs/Props/Night_Lamp_01.prefab";
        private const float LampTall = 5f;

        /// <summary>D-0379: a prop lamp this tall, its bottom on the parent's spot, colliders off (the night-light's own sphere
        /// is what the flashlight fills). Null with no prefab.</summary>
        private static Transform Lamp(GameObject prefab, Transform parent, float tall)
        {
            if (prefab == null) return null;
            var lamp = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            foreach (Collider col in lamp.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            foreach (Light l in lamp.GetComponentsInChildren<Light>(true)) l.enabled = false;
            lamp.transform.localPosition = Vector3.zero;
            lamp.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Bounds b = default; bool any = false;
            foreach (Renderer r in lamp.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any || b.size.y < 1e-3f) return lamp.transform;
            lamp.transform.localScale *= tall / b.size.y;
            b = default; any = false;
            foreach (Renderer r in lamp.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            lamp.transform.position += Vector3.up * (parent.position.y - b.min.y);
            lamp.name = "Lamp";
            return lamp.transform;
        }

        /// <summary>The cores' orb, asleep and stripped to its looks (no hum, no bolts, no billboard), this tall.</summary>
        private static Transform Orb(GameObject prefab, Transform parent, float tall)
        {
            GameObject orb = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrefabUtility.UnpackPrefabInstance(orb, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (MonoBehaviour b in orb.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(b);
            foreach (AudioSource a in orb.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
            foreach (Collider col in orb.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            foreach (Light l in orb.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
            foreach (Transform t in orb.GetComponentsInChildren<Transform>(true)) if (t.name == "Bolts" || t.name == "Halo") t.gameObject.SetActive(false);
            orb.transform.localPosition = Vector3.zero;
            Bounds b2 = default; bool any = false;
            foreach (Renderer r in orb.GetComponentsInChildren<Renderer>()) { if (!any) { b2 = r.bounds; any = true; } else b2.Encapsulate(r.bounds); }
            if (any && b2.size.y > 1e-3f) orb.transform.localScale *= tall / b2.size.y;
            orb.name = "Orb";
            return orb.transform;
        }

        private static Material GooMaterial()
        {
            const string path = "Assets/_Game/Art/WorldPass/NestGoo.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "NestGoo" };
            m.SetColor("_BaseColor", new Color(0.12f, 0.04f, 0.2f));
            m.SetFloat("_Smoothness", 0.85f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.25f, 0.08f, 0.45f));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
#endif
