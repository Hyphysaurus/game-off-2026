#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0344..D-0345, his "the grenade launcher can be introduced during the color corner, which should have a small
    /// cinematic when in its immediate proximity" + "next to the grenade launcher should be the machine gun, both can be
    /// options for the paint corner". Makes, from the dart guns (so hand, aim and fire work as theirs do):
    /// - Prefabs/Combat/LauncherShell: a copy of the foam dart with the LauncherShell script (its grenade bursts where it
    ///   lands), a slow speed and a heavy drop (the lob), the pack's launcher shell for its look.
    /// - Prefabs/Weapons/GrenadeLauncher: a copy of the Dart Shotgun wearing the pack's GL2 (the drum), firing the shell,
    ///   6 in the drum, a slow pull.
    /// - Prefabs/Weapons/MachineGun: a copy of the Dart SMG wearing the pack's MG2, automatic, a 60-round belt.
    /// - Their stands (Prefabs/Pieces/Weapons/*Pickup copies wearing the same models).
    /// In Greybox: both stands on glowing pedestals just inside the blanket fort's mouth (the Colour Corner), and a camera
    /// move (RoomReveal, three keys) that plays once per save slot the first time the player steps near (RevealTrigger).
    /// In the Colour Corner every blaster fires paint (the ammo belt), so both guns paint there and fight anywhere else.
    /// Re-run safe. Shift Jam > Arsenal > Land Grenade Launcher and Machine Gun (D-0344).
    /// </summary>
    public static class ArsenalLander
    {
        private const string Tag = "[Arsenal]";
        private const string Presets = "Assets/_Imports/ithappy/Cartoon_Weapons/Prefabs/Weapon_Presets/";
        private const string RootName = "Arsenal (D-0344)";

        [MenuItem("Shift Jam/Arsenal/Land Grenade Launcher and Machine Gun (D-0344)")]
        public static void Land()
        {
            var log = new StringBuilder();
            bool ok = true;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Game/Scenes/Greybox.unity") scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) { Debug.LogWarning($"{Tag} Greybox has unsaved changes: nothing done."); return; }

            GameObject shell = MakeShell(log);
            GameObject gl = MakeGun("Assets/_Game/Prefabs/Weapons/DartShotgun.prefab", "Assets/_Game/Prefabs/Weapons/GrenadeLauncher.prefab", Presets + "GL/GL2.prefab", log, so =>
            {
                so.FindProperty("displayName").stringValue = "Grenade Launcher";
                if (shell != null) so.FindProperty("projectile").objectReferenceValue = shell.GetComponent<Projectile>();
                so.FindProperty("interval").floatValue = 0.85f;
                so.FindProperty("automatic").boolValue = false;
                so.FindProperty("pellets").intValue = 1;
                so.FindProperty("spread").floatValue = 0.6f;
                so.FindProperty("damage").floatValue = 0f;          // the blast does the harm
                so.FindProperty("knockback").floatValue = 1f;
                so.FindProperty("shotSpeed").floatValue = 1f;
                so.FindProperty("recoil").floatValue = 3.2f;
                so.FindProperty("viewPunch").vector2Value = new Vector2(2.4f, 0.6f);
                so.FindProperty("magazine.size").intValue = 6;
                so.FindProperty("magazine.reserveStart").intValue = 12;
                so.FindProperty("magazine.reserveMax").intValue = 24;
                so.FindProperty("magazine.reloadSeconds").floatValue = 2.6f;
            });
            GameObject mg = MakeGun("Assets/_Game/Prefabs/Weapons/DartSMG.prefab", "Assets/_Game/Prefabs/Weapons/MachineGun.prefab", Presets + "MG/MG2.prefab", log, so =>
            {
                so.FindProperty("displayName").stringValue = "Machine Gun";
                so.FindProperty("interval").floatValue = 0.085f;
                so.FindProperty("automatic").boolValue = true;
                so.FindProperty("spread").floatValue = 2.2f;
                so.FindProperty("recoil").floatValue = 1.3f;
                so.FindProperty("magazine.size").intValue = 60;
                so.FindProperty("magazine.reserveStart").intValue = 120;
                so.FindProperty("magazine.reserveMax").intValue = 240;
                so.FindProperty("magazine.reloadSeconds").floatValue = 3f;
            });
            GameObject glPickup = gl != null ? MakePickup("Assets/_Game/Prefabs/Pieces/Weapons/DartShotgunPickup.prefab", "Assets/_Game/Prefabs/Pieces/Weapons/GrenadeLauncherPickup.prefab", gl, Presets + "GL/GL2.prefab", log) : null;
            GameObject mgPickup = mg != null ? MakePickup("Assets/_Game/Prefabs/Pieces/Weapons/DartSMGPickup.prefab", "Assets/_Game/Prefabs/Pieces/Weapons/MachineGunPickup.prefab", mg, Presets + "MG/MG2.prefab", log) : null;
            if (glPickup == null || mgPickup == null) ok = false;

            // the stands and the camera move at the fort's mouth
            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;
            Transform fort = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "BlanketFort");
            if (fort != null && glPickup != null && mgPickup != null)
            {
                Bounds fb = Box(fort);
                Vector3 mouth = new Vector3(fb.center.x, fb.min.y, fb.min.z);
                Vector3 a = Floor(mouth + new Vector3(-7f, 0f, 9f)), b = Floor(mouth + new Vector3(7f, 0f, 9f));
                Stand(glPickup, root, "Grenade Launcher stand", a, 1.4f, 180f);
                Stand(mgPickup, root, "Machine Gun stand", b, 1.4f, 180f);
                Vector3 mid = (a + b) * 0.5f;
                log.AppendLine($"{Tag} stands at {a} and {b} (inside the fort's mouth, fort {fb.min}..{fb.max})");

                var revealGo = new GameObject("Reveal_Arsenal (D-0344)");
                revealGo.transform.SetParent(root, false);
                Key(revealGo.transform, "Key 1", mid + new Vector3(0f, 9f, -34f), mid + Vector3.up * 2f);
                Key(revealGo.transform, "Key 2", mid + new Vector3(-14f, 5f, -16f), mid + Vector3.up * 1.5f);
                Key(revealGo.transform, "Key 3", mid + new Vector3(4f, 3f, -7f), mid + Vector3.up * 1.4f);
                var reveal = revealGo.AddComponent<RoomReveal>();
                var rso = new SerializedObject(reveal);
                rso.FindProperty("id").stringValue = "reveal:arsenal";
                rso.FindProperty("duration").floatValue = 3f;
                rso.FindProperty("handBack").floatValue = 0.9f;
                rso.FindProperty("letterbox").floatValue = 0.08f;
                rso.ApplyModifiedPropertiesWithoutUndo();
                var trig = new GameObject("Arsenal trigger") { layer = LayerMask.NameToLayer("Ignore Raycast") };
                trig.transform.SetParent(root, false);
                trig.transform.position = mid + Vector3.up * 2f;
                var sc = trig.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 20f;
                trig.AddComponent<RevealTrigger>().Setup(reveal);
                log.AppendLine($"{Tag} camera move: 3 keys, 3 s, once per slot ('reveal:arsenal'), when the player steps within 20 of {mid}");
            }
            else { log.AppendLine($"{Tag} NOT: no BlanketFort or no stands"); ok = false; }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} {(ok ? "LANDED" : "LANDED WITH GAPS")} and saved.");
            Debug.Log(log.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        private static GameObject MakeShell(StringBuilder log)
        {
            const string src = "Assets/_Game/Prefabs/Combat/FoamDart.prefab", dst = "Assets/_Game/Prefabs/Combat/LauncherShell.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(dst) == null && !AssetDatabase.CopyAsset(src, dst)) { log.AppendLine($"{Tag} NOT: copy {src}"); return null; }
            GameObject root = PrefabUtility.LoadPrefabContents(dst);
            root.name = "LauncherShell";
            Projectile p = root.GetComponent<Projectile>();
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/_Game/Scripts/Combat/LauncherShell.cs");
            if (p != null && !(p is LauncherShell) && script != null)
            {
                var so = new SerializedObject(p);
                so.FindProperty("m_Script").objectReferenceValue = script;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, dst);
            PrefabUtility.UnloadPrefabContents(root);
            root = PrefabUtility.LoadPrefabContents(dst);
            var shell = root.GetComponent<LauncherShell>();
            if (shell == null) { log.AppendLine($"{Tag} NOT: the shell's script did not take"); PrefabUtility.UnloadPrefabContents(root); return null; }
            var s2 = new SerializedObject(shell);
            s2.FindProperty("grenade").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Combat/Grenade.prefab")?.GetComponent<Grenade>();
            s2.FindProperty("speed").floatValue = 26f;
            s2.FindProperty("drop").floatValue = 14f;
            s2.FindProperty("lifetime").floatValue = 4f;
            s2.FindProperty("radius").floatValue = 0.14f;
            s2.ApplyModifiedPropertiesWithoutUndo();
            // its look: the pack's launcher shell, as long as the dart was, and the dart's own look hidden
            Bounds old = Box(root.transform);
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) if (!(r is TrailRenderer)) r.enabled = false;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Imports/ithappy/Cartoon_Weapons/Prefabs/Bullets/Launchershell_GL1.prefab");
            Transform existing = root.transform.Find("Shell look");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            if (model != null)
            {
                var look = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                look.name = "Shell look";
                foreach (Collider c in look.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                Bounds nb = Box(look.transform);
                float big = Mathf.Max(nb.size.x, Mathf.Max(nb.size.y, nb.size.z));
                float want = Mathf.Max(0.25f, Mathf.Max(old.size.x, Mathf.Max(old.size.y, old.size.z)) * 1.3f);
                if (big > 1e-4f) look.transform.localScale *= want / big;
                look.transform.localPosition = Vector3.zero;
            }
            PrefabUtility.SaveAsPrefabAsset(root, dst);
            PrefabUtility.UnloadPrefabContents(root);
            log.AppendLine($"{Tag} shell: {dst} (LauncherShell, speed 26, drop 14, the grenade bursts where it lands)");
            return AssetDatabase.LoadAssetAtPath<GameObject>(dst);
        }

        private static GameObject MakeGun(string src, string dst, string preset, StringBuilder log, System.Action<SerializedObject> set)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(dst) == null && !AssetDatabase.CopyAsset(src, dst)) { log.AppendLine($"{Tag} NOT: copy {src}"); return null; }
            GameObject root = PrefabUtility.LoadPrefabContents(dst);
            root.name = System.IO.Path.GetFileNameWithoutExtension(dst);
            bool swapped = Swap(root.transform, preset, root.transform.Find("Muzzle"), log);
            var gun = root.GetComponent<BlasterWeapon>();
            if (gun != null) { var so = new SerializedObject(gun); set(so); so.ApplyModifiedPropertiesWithoutUndo(); }
            PrefabUtility.SaveAsPrefabAsset(root, dst);
            PrefabUtility.UnloadPrefabContents(root);
            log.AppendLine($"{Tag} gun: {dst} ({(swapped ? "model swapped" : "MODEL NOT SWAPPED")})");
            return AssetDatabase.LoadAssetAtPath<GameObject>(dst);
        }

        private static GameObject MakePickup(string src, string dst, GameObject weapon, string preset, StringBuilder log)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(dst) == null && !AssetDatabase.CopyAsset(src, dst)) { log.AppendLine($"{Tag} NOT: copy {src}"); return null; }
            GameObject root = PrefabUtility.LoadPrefabContents(dst);
            root.name = System.IO.Path.GetFileNameWithoutExtension(dst);
            Swap(root.transform, preset, null, log);
            var pickup = root.GetComponent<WeaponPickup>();
            if (pickup != null)
            {
                var so = new SerializedObject(pickup);
                so.FindProperty("weapon").objectReferenceValue = weapon.GetComponent<Weapon>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, dst);
            PrefabUtility.UnloadPrefabContents(root);
            log.AppendLine($"{Tag} stand: {dst}");
            return AssetDatabase.LoadAssetAtPath<GameObject>(dst);
        }

        /// <summary>The pack model under the root's "Model" node swapped for <paramref name="preset"/>: same pose, scaled to
        /// the old one's length; the muzzle (when given) moved to the new barrel's end along the old barrel's way.</summary>
        private static bool Swap(Transform root, string preset, Transform muzzle, StringBuilder log)
        {
            Transform model = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Model");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(preset);
            if (model == null || prefab == null || model.childCount == 0) { log.AppendLine($"{Tag} NOT: no Model node or no {preset}"); return false; }
            Transform oldPart = model.GetChild(0);
            if (oldPart.name == prefab.name) return true;   // already this model: a re-run changes nothing
            Bounds ob = Box(oldPart);
            Vector3 barrel = Vector3.forward;
            if (muzzle != null)
            {
                Vector3 d = model.InverseTransformDirection(muzzle.position - ob.center);
                Vector3 a = new Vector3(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z));
                barrel = a.x >= a.y && a.x >= a.z ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : a.y >= a.z ? new Vector3(0f, Mathf.Sign(d.y), 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z));
            }
            var part = (GameObject)PrefabUtility.InstantiatePrefab(prefab, model);
            part.transform.localPosition = oldPart.localPosition;
            part.transform.localRotation = oldPart.localRotation;
            part.transform.localScale = oldPart.localScale;
            Bounds nb = Box(part.transform);
            float oldLen = Mathf.Max(ob.size.x, Mathf.Max(ob.size.y, ob.size.z)), newLen = Mathf.Max(nb.size.x, Mathf.Max(nb.size.y, nb.size.z));
            if (newLen > 1e-4f) part.transform.localScale *= oldLen * 1.1f / newLen;
            nb = Box(part.transform);
            part.transform.position += ob.center - nb.center;
            Object.DestroyImmediate(oldPart.gameObject);
            if (muzzle != null)
            {
                nb = Box(part.transform);
                Vector3 way = model.TransformDirection(barrel).normalized;
                float reach = Mathf.Abs(Vector3.Dot(nb.extents, new Vector3(Mathf.Abs(way.x), Mathf.Abs(way.y), Mathf.Abs(way.z))));
                muzzle.position = nb.center + way * reach;
            }
            return true;
        }

        private static void Stand(GameObject pickup, Transform parent, string name, Vector3 at, float scale, float facing)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.SetPositionAndRotation(at, Quaternion.Euler(0f, facing, 0f));
            var stand = (GameObject)PrefabUtility.InstantiatePrefab(pickup, holder);
            stand.transform.localScale = Vector3.one * scale;
            var pedestal = new GameObject("Pedestal");
            pedestal.transform.SetParent(holder, false);
            pedestal.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            var pr = pedestal.AddComponent<MeshRenderer>();
            pr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/WorldPass/Pedestal.mat");
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float h = 0.12f * scale, r = 0.42f * scale;   // toy proportions (the World Pass stands')
            pedestal.transform.localScale = new Vector3(r * 2f, h * 0.5f, r * 2f);
            pedestal.transform.localPosition = Vector3.up * (h * 0.5f);
            var glint = new GameObject("Glint").AddComponent<Light>();
            glint.transform.SetParent(holder, false);
            glint.transform.localPosition = Vector3.up * (1.7f * scale);
            glint.type = LightType.Point; glint.range = 6f * scale; glint.intensity = 1.6f; glint.color = new Color(1f, 0.86f, 0.45f); glint.shadows = LightShadows.None;
            var breath = holder.gameObject.AddComponent<PickupGlint>();
            var so = new SerializedObject(breath);
            so.FindProperty("pickup").objectReferenceValue = stand.GetComponent<WeaponPickup>();
            so.FindProperty("glint").objectReferenceValue = glint;
            so.FindProperty("pedestal").objectReferenceValue = pr;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Key(Transform parent, string name, Vector3 at, Vector3 look)
        {
            var k = new GameObject(name).transform;
            k.SetParent(parent, false);
            k.position = at;
            k.rotation = Quaternion.LookRotation(look - at, Vector3.up);
        }

        private static Vector3 Floor(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out RaycastHit h, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.point : p;

        private static Bounds Box(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is TrailRenderer) && !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
#endif
