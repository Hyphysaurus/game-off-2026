#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0258, his "proceed with the combat polish". Menu: Shift Jam / Combat / Land Melee Polish (D-0258). Run with Greybox
    /// open (it never opens or saves a scene: Ctrl+S keeps what it placed). Every run replaces what the last one made;
    /// nothing is added twice. A report line starting "[Melee D-0258] NOT " changed nothing.
    /// 1. The bursts: our own copies of his pack effects under Prefabs/FX/Melee (re-made each run): Magic Pig's Archanor
    ///    Polygon Arsenal stars and leaves (their missing Infinity PBR scripts and their own sound taken off) and Polygon
    ///    Arsenal's sword sparks, confetti, wood chips, holy pop, sparkle and charge-up; every system set to simulate in the
    ///    world, scale with its parent, and not play on its own (MeleeJuice plays them from Feel's pools).
    /// 2. Resources/MeleeFeel (MeleeFeelSettings): made with these bursts, the trail look and the sounds when missing; when
    ///    it is there only its EMPTY slots are filled (his numbers are never overwritten).
    /// 3. The weapons: the Pillow and the Baseball Bat held prefabs (Prefabs/Weapons) and their stands (Prefabs/Pieces/
    ///    Weapons/...Pickup), built by Shift Jam's own Workshop maker from its weapon list (WorkshopPieces.BuildMissingWeapons:
    ///    only those not there yet), then the melee feel written onto all four melee weapons in place (FitMeleeFeel: weight,
    ///    stuff, launch, charge, whoosh; the knife's and the finger's tuned swing left alone).
    /// 4. Greybox's bedroom: the pillow's stand on the mattress beside the paper plane (D-0251), the bat's stand on the floor
    ///    at the monsters' way in under the bed (beside BedHint, D-0251), under Room/Bedroom.
    /// </summary>
    public static class MeleePolishBuilder
    {
        const string Tag = "[Melee D-0258]";
        const string FxFolder = "Assets/_Game/Prefabs/FX/Melee";
        const string SettingsPath = "Assets/_Game/Resources/" + MeleeFeelSettings.ResourceName + ".asset";
        const string PieceWeapons = "Assets/_Game/Prefabs/Pieces/Weapons";
        const string HeldWeapons = "Assets/_Game/Prefabs/Weapons";
        const string PA = "Assets/Polygon Arsenal/Prefabs/";
        const string MP = "Assets/Magic Pig Games (Infinity PBR)/Archanor Polygon Arsenal/Particles/Impacts & Explosions/Polygon Arsenal - ";
        const string GB = "Assets/_Imports/GameBurp/";
        const string Toys = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Toys/";
        const string CP = "Assets/_Imports/CasePortman/Weapons/";
        const string TrailPath = "Assets/Polygon Arsenal/Materials/Gradients/PolyGradientMirror_ADD.mat";
        const string PillowName = "PillowPickup (D-0258)", BatName = "BaseballBatPickup (D-0258)";

        // Our copy's name, then the pack effect it is made from.
        static readonly (string copy, string source)[] Effects =
        {
            ("MeleeStarsSilver", MP + "Star Explosion Silver Impact.prefab"),             // a fist or a foot
            ("MeleeSparksGold", PA + "Combat/Melee & Sword/Sword Impact/SwordImpactGold.prefab"),   // the toy knife
            ("MeleeConfetti", PA + "Environment/Confetti/ConfettiExplosion.prefab"),      // the foam finger, and a knockout
            ("MeleeFeathers", MP + "Leaf Explosion Silver Impact.prefab"),               // the pillow: no feather or fluff effect in his packs; silver leaves read as feathers
            ("MeleeWoodChips", PA + "Combat/Surface Impact/SurfaceImpactWood.prefab"),    // the bat
            ("MeleeStarsGold", MP + "Star Explosion Gold Impact.prefab"),                 // a heavy hit, a finisher, a home run
            ("MeleeHolyPop", PA + "Combat/Explosions/Mini/MiniExploHoly.prefab"),         // a monster dizzy in a light (the light's own pop, D-0254)
            ("MeleeChargeSparkle", PA + "Interactive/Sparkle/SparkleYellow.prefab"),      // the bat charging (loops)
            ("MeleeChargeReady", PA + "Combat/Melee & Sword/Sword Impact/SwordChargeUp.prefab"),   // the bat fully charged
        };

        static readonly StringBuilder Log = new StringBuilder();

        [MenuItem("Shift Jam/Combat/Land Melee Polish (D-0258)")]
        public static void Land()
        {
            Log.Clear();
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning($"{Tag} NOT run: stop Play first."); return; }
            Log.AppendLine($"{Tag} Land Melee Polish:");
            EnsureFolder(FxFolder);
            EnsureFolder("Assets/_Game/Resources");

            var fx = new Dictionary<string, ParticleSystem>();
            foreach ((string copy, string source) in Effects)
            {
                ParticleSystem made = CopyEffect(copy, source);
                if (made != null) fx[copy] = made;
            }
            AssetDatabase.SaveAssets();
            Settings(fx);
            Weapons();
            Place();
            Debug.Log(Log.ToString());
        }

        // ------------------------------------------------------------------------------------------------ 1. the bursts

        /// <summary>Our copy of a pack effect at FxFolder/<paramref name="copy"/>.prefab (made again each run, same file), or
        /// null when the pack effect is not there.</summary>
        static ParticleSystem CopyEffect(string copy, string source)
        {
            var pack = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            if (pack == null) { Log.AppendLine($"BURST {copy}: NOT made: no {source}."); return null; }
            string path = FxFolder + "/" + copy + ".prefab";
            // A plain copy (no link to the pack's prefab), worked on in a preview scene so the open scene is never touched.
            UnityEngine.SceneManagement.Scene work = EditorSceneManager.NewPreviewScene();
            GameObject root = Object.Instantiate(pack);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, work);
            try
            {
                int scripts = 0, sounds = 0;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    scripts += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                    foreach (AudioSource a in t.GetComponents<AudioSource>()) { Object.DestroyImmediate(a); sounds++; }
                }
                if (!root.TryGetComponent(out ParticleSystem _)) { Log.AppendLine($"BURST {copy}: NOT made: {source} has no particle system on its root."); return null; }
                foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;   // a burst never slides along after the player
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;       // sized by its parent (the player's size)
                    main.playOnAwake = false;                                     // Feel plays it
                    main.stopAction = ParticleSystemStopAction.None;              // Feel's pool sets its own
                }
                root.name = copy;
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                Log.AppendLine($"BURST {copy}: made from {source}{(scripts > 0 ? $" ({scripts} missing script(s) taken off)" : "")}{(sounds > 0 ? $" ({sounds} sound(s) taken off)" : "")}.");
                return saved != null ? saved.GetComponent<ParticleSystem>() : null;
            }
            finally
            {
                if (root != null) Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(work);
            }
        }

        // ------------------------------------------------------------------------------------------------ 2. the settings

        static void Settings(Dictionary<string, ParticleSystem> fx)
        {
            var s = AssetDatabase.LoadAssetAtPath<MeleeFeelSettings>(SettingsPath);
            bool fresh = s == null;
            if (fresh)
            {
                s = ScriptableObject.CreateInstance<MeleeFeelSettings>();
                AssetDatabase.CreateAsset(s, SettingsPath);
            }
            var filled = new List<string>();
            Fill(ref s.trailMaterial, AssetDatabase.LoadAssetAtPath<Material>(TrailPath), "trail look", filled);
            FillBurst(s.fist, fx, "MeleeStarsSilver", "fist", filled);
            FillBurst(s.plastic, fx, "MeleeSparksGold", "plastic", filled);
            FillBurst(s.foam, fx, "MeleeConfetti", "foam", filled);
            FillBurst(s.feather, fx, "MeleeFeathers", "feather", filled);
            FillBurst(s.wood, fx, "MeleeWoodChips", "wood", filled);
            FillBurst(s.heavy, fx, "MeleeStarsGold", "heavy", filled);
            FillBurst(s.dazed, fx, "MeleeHolyPop", "dazed", filled);
            FillBurst(s.knockout, fx, "MeleeConfetti", "knockout", filled);
            FillBurst(s.chargeSparkle, fx, "MeleeChargeSparkle", "charge sparkle", filled);
            FillBurst(s.chargeReady, fx, "MeleeChargeReady", "charge ready", filled);
            FillClips(ref s.whooshLight, "whoosh light", filled, GB + "SWIPE Whoosh 01.wav");
            FillClips(ref s.whooshHeavy, "whoosh heavy", filled, GB + "SWIPE Whoosh Double 02.wav");
            FillClips(ref s.hitFist, "hit fist", filled, GB + "IMPACT Thump Thud 04.wav");
            FillClips(ref s.hitPlastic, "hit plastic", filled, CP + "hit_dart_1.ogg", CP + "hit_dart_2.ogg", CP + "hit_dart_3.ogg");
            FillClips(ref s.hitFoam, "hit foam", filled, Toys + "Toy_Squeak_Single_v1.wav", Toys + "Toy_Squeak_Single_v2.wav");
            FillClips(ref s.hitFeather, "hit feather", filled, Toys + "SoftToy_Rustle_v1.wav", Toys + "SoftToy_Rustle_v2.wav");
            FillClips(ref s.hitWood, "hit wood", filled, Toys + "Wooden_Toy_Drop_v1.wav", Toys + "Wooden_Toy_Drop_v2.wav");
            FillClips(ref s.heavyLayer, "heavy layer", filled, GB + "IMPACT Thump Thud 04.wav");
            FillClips(ref s.homeRun, "home run", filled, "Assets/_Imports/ShiftJamMix/launch_twang (GameBurp Twang Spring 16).wav");
            FillClips(ref s.dazedChime, "dazed chime", filled, Toys + "Star_Light_Activate.wav");
            Fill(ref s.chargeRise, AssetDatabase.LoadAssetAtPath<AudioClip>(GB + "TECH CHARGER Power Up 01.wav"), "charge rise", filled);
            Fill(ref s.chargeFull, AssetDatabase.LoadAssetAtPath<AudioClip>(Toys + "Star_Light_On.wav"), "charge full", filled);
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
            Log.AppendLine(fresh
                ? $"SETTINGS: {SettingsPath} MADE (Feel On; {filled.Count} slots filled: {string.Join(", ", filled)})."
                : $"SETTINGS: {SettingsPath} KEPT as it is; {(filled.Count > 0 ? "empty slots filled: " + string.Join(", ", filled) : "no empty slot to fill")}.");
        }

        static void Fill<T>(ref T slot, T value, string label, List<string> filled) where T : Object
        {
            if (slot != null || value == null) { if (slot == null) Log.AppendLine($"  {label}: none found, left empty."); return; }
            slot = value; filled.Add(label);
        }

        static void FillBurst(MeleeFeelSettings.Burst b, Dictionary<string, ParticleSystem> fx, string copy, string label, List<string> filled)
        {
            if (b == null || b.prefab != null) return;
            if (!fx.TryGetValue(copy, out ParticleSystem ps)) { Log.AppendLine($"  {label} burst: no {copy}, left empty."); return; }
            b.prefab = ps; filled.Add(label);
        }

        static void FillClips(ref AudioClip[] slot, string label, List<string> filled, params string[] paths)
        {
            if (slot != null && slot.Length > 0) return;
            var clips = new List<AudioClip>();
            foreach (string p in paths) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p); if (c != null) clips.Add(c); }
            if (clips.Count == 0) { Log.AppendLine($"  {label}: none of its sounds found ({paths[0]}...), left empty."); return; }
            slot = clips.ToArray(); filled.Add(label);
        }

        // ------------------------------------------------------------------------------------------------ 3. the weapons

        static void Weapons()
        {
            bool hadPillow = AssetDatabase.LoadAssetAtPath<GameObject>(HeldWeapons + "/Pillow.prefab") != null;
            bool hadBat = AssetDatabase.LoadAssetAtPath<GameObject>(HeldWeapons + "/BaseballBat.prefab") != null;
            if (!hadPillow || !hadBat) WorkshopPieces.BuildMissingWeapons();   // logs its own [Workshop] line
            foreach (string name in new[] { "Pillow", "BaseballBat" })
            {
                bool there = AssetDatabase.LoadAssetAtPath<GameObject>(HeldWeapons + "/" + name + ".prefab") != null;
                bool stand = AssetDatabase.LoadAssetAtPath<GameObject>(PieceWeapons + "/" + name + "Pickup.prefab") != null;
                bool had = name == "Pillow" ? hadPillow : hadBat;
                Log.AppendLine($"WEAPON {name}: {(there ? had ? "KEPT (already built; delete it to build again)" : "BUILT" : "NOT built (see the [Workshop] error)")}; stand {(stand ? "there" : "MISSING")}.");
                if (there) Icon(name);
            }
            List<string> fitted = WorkshopPieces.FitMeleeFeel();
            AssetDatabase.SaveAssets();
            Log.AppendLine($"FEEL written onto {fitted.Count} melee weapon(s): {string.Join(", ", fitted)} (weight, stuff, launch, charge, whoosh).");
        }

        /// <summary>The inventory picture: the stand's thumbnail, once Shift Jam > Workshop > Build Catalog has drawn it.</summary>
        static void Icon(string name)
        {
            string path = HeldWeapons + "/" + name + ".prefab";
            string png = "Assets/_Game/Art/Thumbs/Pieces_Weapons_" + name + "Pickup.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!root.TryGetComponent(out Weapon w)) return;
                var so = new SerializedObject(w);
                SerializedProperty icon = so.FindProperty("icon");
                if (icon == null || icon.objectReferenceValue != null) return;
                if (tex == null) { Log.AppendLine($"  {name}: no inventory picture yet: run Shift Jam > Workshop > Build Catalog (draws {png}), then this again."); return; }
                icon.objectReferenceValue = tex;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Log.AppendLine($"  {name}: inventory picture set ({png}).");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ------------------------------------------------------------------------------------------------ 4. the bedroom

        static void Place()
        {
            GameObject bedroomGo = GameObject.Find("Room/Bedroom");
            Transform bedroom = bedroomGo != null ? bedroomGo.transform : null;
            Transform bed = bedroom != null ? bedroom.Find("Bed") : null;
            if (bedroom == null || bed == null) { Log.AppendLine("BEDROOM: NOT placed: no Room/Bedroom/Bed in the open scene (open Greybox)."); return; }
            Remove(bedroom, PillowName);
            Remove(bedroom, BatName);
            Bounds bb = BoundsOf(bed.gameObject);
            Physics.SyncTransforms();

            // The pillow: on the mattress beside the paper plane (the toy's way onto the bed), toward the bed's middle.
            Transform plane = bedroom.Find("Glider_Bed (D-0251)");
            var pillow = AssetDatabase.LoadAssetAtPath<GameObject>(PieceWeapons + "/PillowPickup.prefab");
            if (plane == null) Log.AppendLine("PILLOW: NOT placed: no Glider_Bed (D-0251) on the bed (run Land Under Bed Dark first).");
            else if (pillow == null) Log.AppendLine("PILLOW: NOT placed: no PillowPickup stand.");
            else
            {
                Vector3 from = plane.position;
                Vector3 inward = new Vector3(bb.center.x - from.x, 0f, bb.center.z - from.z);
                Vector3 want = from + (inward.sqrMagnitude > 1e-4f ? inward.normalized * 4f : Vector3.zero);
                if (Down(want + Vector3.up * 10f, 30f, bed, out Vector3 top)) Put(bedroom, pillow, PillowName, top, inward);
                else Log.AppendLine("PILLOW: NOT placed: no mattress found under the spot beside the plane.");
            }

            // The bat: on the floor at the monsters' way in under the bed, a step out from it.
            Transform hint = bedroom.Find("BedHint (D-0251)");
            var bat = AssetDatabase.LoadAssetAtPath<GameObject>(PieceWeapons + "/BaseballBatPickup.prefab");
            if (hint == null) Log.AppendLine("BAT: NOT placed: no BedHint (D-0251) at the way in (run Land Under Bed Dark first).");
            else if (bat == null) Log.AppendLine("BAT: NOT placed: no BaseballBatPickup stand.");
            else
            {
                Vector3 at = hint.position;
                Vector3 outward = new Vector3(at.x - bb.center.x, 0f, at.z - bb.center.z);
                outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : Vector3.forward;
                // Out of the bed's footprint, then 3 more: on the bedroom floor, in front of the way in.
                Vector3 edge = bb.ClosestPoint(new Vector3(at.x, bb.center.y, at.z) + outward * 1000f);
                Vector3 want = new Vector3(edge.x, at.y, edge.z) + outward * 3f;
                if (Down(want + Vector3.up * 5f, 40f, null, out Vector3 floor)) Put(bedroom, bat, BatName, floor, -outward);
                else Log.AppendLine("BAT: NOT placed: no floor found in front of the way in.");
            }
            EditorSceneManager.MarkSceneDirty(bedroom.gameObject.scene);
        }

        static void Put(Transform bedroom, GameObject prefab, string name, Vector3 at, Vector3 face)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, bedroom);
            go.name = name;
            go.transform.position = at;
            Vector3 flat = new Vector3(face.x, 0f, face.z);
            if (flat.sqrMagnitude > 1e-4f) go.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            Undo.RegisterCreatedObjectUndo(go, name);
            Log.AppendLine($"PLACED {name} at ({at.x:F1}, {at.y:F1}, {at.z:F1}) under Room/Bedroom. Save the scene (Ctrl+S).");
        }

        /// <summary>The first solid surface straight down from <paramref name="from"/> (a part of <paramref name="under"/>
        /// when given), facing up.</summary>
        static bool Down(Vector3 from, float reach, Transform under, out Vector3 point)
        {
            point = Vector3.zero;
            RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, reach, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            foreach (RaycastHit h in hits)
            {
                if (h.normal.y < 0.7f || h.distance >= best) continue;
                if (under != null && !h.transform.IsChildOf(under)) continue;
                best = h.distance; point = h.point;
            }
            return best < float.MaxValue;
        }

        // ------------------------------------------------------------------------------------------------ helpers

        static void Remove(Transform parent, string name)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                if (parent.GetChild(i).name == name) Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }

        static Bounds BoundsOf(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
#endif
