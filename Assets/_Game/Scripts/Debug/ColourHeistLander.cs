#if UNITY_EDITOR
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
    /// D-0347 (see ColourHeist): in Greybox, under the blanket fort, the colour core (the Battle Stadium's diamond, big, a
    /// glowing light in it) over the reading rug, three slime thieves (looks only: copies of a scene slime with every
    /// script and collider taken off, its animator kept), the mouth and near points, the camera move (5 keys, 7.5 s,
    /// id heist:colourcorner, the last key framing the gun stands), and the card "PAINT IT BACK" on ObjectiveSet >
    /// Arrivals (colour-heist). Re-run safe (its own root; the card replaced by id).
    /// Shift Jam > Arsenal > Land Colour Heist (D-0347).
    /// </summary>
    public static class ColourHeistLander
    {
        private const string Tag = "[Heist]";
        private const string RootName = "Colour Heist (D-0347)";
        private const string FortPath = "Environment/Zones/Downstairs/BlanketFort";
        private const string Diamond = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Props/diamond_001.prefab";

        [MenuItem("Shift Jam/Arsenal/Land Colour Heist (D-0347)")]
        public static void Land()
        {
            var log = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Game/Scenes/Greybox.unity") scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) { Debug.LogWarning($"{Tag} Greybox has unsaved changes: nothing done."); return; }

            Transform fort = Objectives.Resolve(scene, FortPath);
            ColourCorner corner = fort != null ? fort.GetComponentInChildren<ColourCorner>(true) : null;
            ColourCornerZone zone = fort != null ? fort.GetComponentInChildren<ColourCornerZone>(true) : null;
            Volume grade = zone != null ? zone.GetComponent<Volume>() : null;
            DarkMonster slime = Object.FindObjectsByType<DarkMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(m => m.name.StartsWith("Slime"));
            var diamond = AssetDatabase.LoadAssetAtPath<GameObject>(Diamond);
            if (fort == null || corner == null || grade == null || slime == null || diamond == null)
            {
                Debug.LogWarning($"{Tag} NOT: fort {fort != null}, corner {corner != null}, grade {grade != null}, slime {slime != null}, diamond {diamond != null}");
                return;
            }

            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;

            Transform rug = fort.Find("Oval reading rug");
            Bounds fb = Box(fort);
            Vector3 centre = rug != null ? Box(rug).center : fb.center;
            float floor = rug != null ? Box(rug).max.y : fb.min.y;
            Vector3 home = new Vector3(centre.x, floor + 15f, centre.z);   // over the toys round the rug's middle

            // the core
            var coreGo = (GameObject)PrefabUtility.InstantiatePrefab(diamond, root);
            coreGo.name = "Colour core";
            foreach (Collider c in coreGo.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Bounds db = Box(coreGo.transform);
            float tall = Mathf.Max(1e-3f, db.size.y);
            coreGo.transform.localScale *= 7f / tall;
            db = Box(coreGo.transform);
            coreGo.transform.position += home - db.center;
            var lightGo = new GameObject("Core glow");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.position = home;
            var glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point; glow.range = 38f; glow.intensity = 3f; glow.color = new Color(1f, 0.85f, 0.95f); glow.shadows = LightShadows.None;
            // the light rides with the core: parent it under the core, its scale undone
            lightGo.transform.SetParent(coreGo.transform, true);

            // the mouth (just outside it, facing out) and the point the player must come near
            var mouth = new GameObject("Mouth").transform;
            mouth.SetParent(root, false);
            mouth.SetPositionAndRotation(new Vector3(centre.x, floor, fb.min.z - 5f), Quaternion.LookRotation(Vector3.back));
            var near = new GameObject("Near").transform;
            near.SetParent(root, false);
            near.position = mouth.position + Vector3.back * 12f;

            // the thieves: looks only
            var thieves = new Transform[3];
            for (int i = 0; i < thieves.Length; i++)
            {
                GameObject t = Object.Instantiate(slime.gameObject, root);
                t.name = "Thief " + (i + 1);
                Strip(t);
                t.transform.position = mouth.position;
                t.transform.localScale = slime.transform.lossyScale * (i == 0 ? 3.2f : 2.6f);   // as tall as the toys round them, read from across the fort
                thieves[i] = t.transform;
                t.SetActive(false);   // shown only during the heist
            }

            // the camera move
            var shotGo = new GameObject("Reveal_Heist (D-0347)");
            shotGo.transform.SetParent(root, false);
            Vector3 guns = new Vector3(365f, floor, -222.9f);
            // the thieves gather on the open floor on the mouth side (Ring Radius 16): every key looks from that side
            Vector3 gather = new Vector3(home.x, floor, home.z - 16f);
            Key(shotGo.transform, "Key 1 outside", mouth.position + new Vector3(0f, 14f, -40f), home);
            Key(shotGo.transform, "Key 2 the mouth", mouth.position + new Vector3(-6f, 12f, 6f), Vector3.Lerp(gather, home, 0.5f));
            Key(shotGo.transform, "Key 3 the pull", gather + new Vector3(12f, 9f, -12f), Vector3.Lerp(gather, home, 0.6f));
            Key(shotGo.transform, "Key 4 the drain", home + new Vector3(0f, 26f, -44f), home - Vector3.up * 12f);
            Key(shotGo.transform, "Key 5 the guns", guns + new Vector3(4f, 3f, -7f), guns + Vector3.up * 1.4f);
            var shot = shotGo.AddComponent<RoomReveal>();
            var so = new SerializedObject(shot);
            so.FindProperty("id").stringValue = ColourHeist.SeenId;
            so.FindProperty("duration").floatValue = 7.5f;
            so.FindProperty("handBack").floatValue = 1.2f;
            so.FindProperty("skipAfter").floatValue = 1f;
            so.FindProperty("letterbox").floatValue = 0.1f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var heist = root.gameObject.AddComponent<ColourHeist>();
            heist.Setup(corner, grade, shot, coreGo.transform, glow, thieves, mouth, near,
                Clip("Assets/_Imports/MonsterSfx/Windup/VOCAL CUTE Call Angry 01.wav"),
                Clip("Assets/_Imports/GameBurp/TECH CHARGER Power Up 01.wav"),
                Clip("Assets/_Imports/MonsterSfx/GetsUp/POP Brust 01.wav"),
                Clip("Assets/_Imports/GameBurp/SWIPE Whoosh Double 02.wav"));
            var hso = new SerializedObject(heist);
            hso.FindProperty("ringRadius").floatValue = 16f;
            hso.FindProperty("hopHeight").floatValue = 0.9f;
            hso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(heist);
            log.AppendLine($"{Tag} core at {home} (5 tall), 3 thieves from '{slime.name}', mouth {mouth.position}, near {near.position}, camera move 5 keys 7.5 s");

            // the card
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset");
            if (set != null)
            {
                var sset = new SerializedObject(set);
                SerializedProperty arr = sset.FindProperty("arrivals");
                int at = -1;
                for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "colour-heist") at = i;
                if (at < 0) { at = arr.arraySize; arr.InsertArrayElementAtIndex(at); }
                SerializedProperty e = arr.GetArrayElementAtIndex(at);
                e.FindPropertyRelative("id").stringValue = "colour-heist";
                e.FindPropertyRelative("title").stringValue = "PAINT IT BACK";
                e.FindPropertyRelative("line").stringValue = "The monsters stole the colour. Grab a gun and paint the fort back";
                e.FindPropertyRelative("colour").colorValue = new Color(1f, 0.55f, 0.75f);
                e.FindPropertyRelative("onGround").boolValue = false;
                e.FindPropertyRelative("centre").vector3Value = new Vector3(fb.center.x, fb.center.y, fb.center.z - 30f);
                e.FindPropertyRelative("size").vector3Value = fb.size + new Vector3(30f, 40f, 90f);
                sset.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(set);
                log.AppendLine($"{Tag} card 'PAINT IT BACK' (colour-heist) on ObjectiveSet > Arrivals");
            }
            else log.AppendLine($"{Tag} NOT: no ObjectiveSet for the card");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} LANDED and saved.");
            Debug.Log(log.ToString());
        }

        /// <summary>Everything that acts taken off (scripts first, as they may require the rest), colliders too; the
        /// animator and the renderers stay.</summary>
        private static void Strip(GameObject t)
        {
            for (int pass = 0; pass < 4; pass++)
                foreach (MonoBehaviour b in t.GetComponentsInChildren<MonoBehaviour>(true)) if (b != null) Object.DestroyImmediate(b);
            foreach (UnityEngine.AI.NavMeshAgent a in t.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) Object.DestroyImmediate(a);
            foreach (Collider c in t.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);   // the CharacterController too
            foreach (Rigidbody r in t.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(r);
            foreach (AudioSource s in t.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(s);
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = 2;
        }

        private static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        private static void Key(Transform parent, string name, Vector3 at, Vector3 look)
        {
            var k = new GameObject(name).transform;
            k.SetParent(parent, false);
            k.position = at;
            k.rotation = Quaternion.LookRotation(look - at, Vector3.up);
        }

        private static Bounds Box(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer) && !(r is TrailRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
#endif
