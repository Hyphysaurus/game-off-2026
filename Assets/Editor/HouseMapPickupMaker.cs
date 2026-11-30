using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>Lands the scene-authored paper map without opening or saving Greybox.</summary>
    public static class HouseMapPickupMaker
    {
        private const string MenuPath = "Shift Jam/House/Land Paper House Map";
        private const string UndoLabel = "Land Paper House Map";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string FloorPath = "Bedroom/Floor_32.5_-32.5";
        private const string PickupName = "HouseMapPickup";
        private const string ModelName = "PrintedPaper";
        // The legacy asset path preserves the HUD and paper's existing asset references.
        private const string MapAssetPath = AutoMapSetup.MapAssetPath;
        private const string StockPath = "Assets/_Game/Data/SignCard.mat";
        private const string FontPath = "Assets/_Tools/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string PrintMaterialPath = "Assets/_Game/Art/Bedroom/HouseMapPrint.mat";
        private const string PrintShaderName = "Universal Render Pipeline/Unlit";
        private const string BaseMap = "_BaseMap";
        private const string HeadingText = "HOUSE MAP";
        private const float GroundProbeHeight = 20f;
        private const float GroundGap = 0.03f;
        private const float PaperYaw = 131f;
        private const float PaperWidth = 5.8f;
        private const float PaperDepth = 5.65f;
        private const float PaperThickness = 0.09f;
        private const float InkGap = 0.012f;
        private const float PrintWidth = 5.25f;
        private const float PrintDepth = 4.64f;
        private const float PrintCenter = -0.30f;
        private const float HeadingCenter = 2.34f;
        private const float HeadingSize = 5.5f;
        private const float TriggerHeight = 0.42f;
        private const float TriggerPadding = 0.20f;
        private static readonly Vector3 CarpetSpot = new Vector3(21f, 0f, -38f);
        private static readonly Quaternion FaceUp = Quaternion.Euler(90f, 0f, 0f);
        private static readonly Color32 HeadingInk = new Color32(38, 42, 50, 255);

        [MenuItem(MenuPath, true)]
        private static bool CanLand()
        {
            Scene scene = SceneManager.GetActiveScene();
            return !EditorApplication.isPlayingOrWillChangePlaymode && PrefabStageUtility.GetCurrentPrefabStage() == null
                && scene.IsValid() && scene.isLoaded && scene.path == ScenePath;
        }

        /// <summary>Places or refreshes the pickup in the active Greybox. Save the scene to keep it.</summary>
        [MenuItem(MenuPath)]
        public static void Land()
        {
            if (!CanLand()) return;

            Scene scene = SceneManager.GetActiveScene();
            Transform room = Array.Find(scene.GetRootGameObjects(), root => root.name == "Room")?.transform;
            Transform bedroom = room != null ? room.Find("Bedroom") : null;
            Transform floor = room != null ? room.Find(FloorPath) : null;
            if (bedroom == null || floor == null || !floor.TryGetComponent(out MeshCollider carpet))
            {
                Debug.LogWarning($"[{UndoLabel}] Expected Room/{FloorPath} with its floor MeshCollider. Nothing changed.");
                return;
            }

            // The south-east gap outside the two falling box panels, approached immediately after the first shift.
            Vector3 probe = bedroom.TransformPoint(CarpetSpot) + Vector3.up * GroundProbeHeight;
            Physics.SyncTransforms();
            if (!carpet.Raycast(new Ray(probe, Vector3.down), out RaycastHit ground, GroundProbeHeight * 2f))
            {
                Debug.LogWarning($"[{UndoLabel}] The placement probe did not hit the Bedroom carpet. Nothing changed.");
                return;
            }

            Transform[] matchingRoots = bedroom.Cast<Transform>().Where(child => child.name == PickupName).ToArray();
            if (matchingRoots.Length > 1 || (matchingRoots.Length == 1 && !matchingRoots[0].TryGetComponent<HouseMapPickup>(out _)))
            {
                Debug.LogWarning($"[{UndoLabel}] Conflicting Bedroom/{PickupName} object(s). Nothing changed.");
                return;
            }

            var stock = AssetDatabase.LoadAssetAtPath<Material>(StockPath);
            var artwork = AssetDatabase.LoadAssetAtPath<Texture2D>(MapAssetPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var print = AssetDatabase.LoadAssetAtPath<Material>(PrintMaterialPath);
            var shader = Shader.Find(PrintShaderName);
            if (stock == null || artwork == null || font == null || (print == null && shader == null)
                || (print != null && !print.HasProperty(BaseMap)))
            {
                Debug.LogWarning($"[{UndoLabel}] Needs the authored map texture, SignCard stock, LiberationSans SDF, and a URP Unlit print material. Nothing changed.");
                return;
            }

            if (print == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(PrintMaterialPath) != null || !AssetDatabase.IsValidFolder("Assets/_Game/Art/Bedroom"))
                {
                    Debug.LogWarning($"[{UndoLabel}] Cannot create the print material at {PrintMaterialPath}. Nothing changed.");
                    return;
                }
                print = new Material(shader) { name = "HouseMapPrint" };
                ApplyArtwork(print, artwork);
                AssetDatabase.CreateAsset(print, PrintMaterialPath);
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoLabel);

            if (print.GetTexture(BaseMap) != artwork || print.GetTextureOffset(BaseMap) != Vector2.zero
                || print.GetTextureScale(BaseMap) != Vector2.one)
            {
                Undo.RecordObject(print, UndoLabel);
                ApplyArtwork(print, artwork);
                AssetDatabase.SaveAssetIfDirty(print);
            }

            GameObject root;
            if (matchingRoots.Length == 0)
            {
                root = new GameObject(PickupName);
                Undo.RegisterCreatedObjectUndo(root, UndoLabel);
                Undo.SetTransformParent(root.transform, bedroom, UndoLabel);
                Undo.AddComponent<BoxCollider>(root);
                Undo.AddComponent<HouseMapPickup>(root);
            }
            else root = matchingRoots[0].gameObject;

            Transform priorModel = root.transform.Find(ModelName);
            if (priorModel != null) Undo.DestroyObjectImmediate(priorModel.gameObject);
            GameObject model = BuildModel(root.transform, stock, print, font);
            Undo.RegisterCreatedObjectUndo(model, UndoLabel);

            Undo.RecordObject(root.transform, UndoLabel);
            root.transform.SetPositionAndRotation(ground.point + Vector3.up * GroundGap, bedroom.rotation * Quaternion.Euler(0f, PaperYaw, 0f));
            root.transform.localScale = Vector3.one;

            var trigger = root.GetComponent<BoxCollider>();
            Undo.RecordObject(trigger, UndoLabel);
            trigger.isTrigger = true;
            trigger.enabled = true;
            trigger.center = Vector3.up * (TriggerHeight * 0.5f);
            trigger.size = new Vector3(PaperWidth + TriggerPadding, TriggerHeight, PaperDepth + TriggerPadding);

            var pickup = new SerializedObject(root.GetComponent<HouseMapPickup>());
            pickup.FindProperty("display").objectReferenceValue = model;
            pickup.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
            Debug.Log($"[{UndoLabel}] Room/Bedroom/{PickupName} at {root.transform.position:F2} on the Bedroom carpet. Save Greybox to keep it.", root);
        }

        private static void ApplyArtwork(Material print, Texture2D artwork)
        {
            print.SetTexture(BaseMap, artwork);
            print.SetTextureOffset(BaseMap, Vector2.zero);
            print.SetTextureScale(BaseMap, Vector2.one);
        }

        private static GameObject BuildModel(Transform parent, Material stock, Material print, TMP_FontAsset font)
        {
            var model = new GameObject(ModelName);
            model.transform.SetParent(parent, false);
            AddSurface(model.transform, "Paper Stock", PrimitiveType.Cube, Vector3.up * (PaperThickness * 0.5f),
                Quaternion.identity, new Vector3(PaperWidth, PaperThickness, PaperDepth), stock);
            AddSurface(model.transform, "Printed House Plan", PrimitiveType.Quad, new Vector3(0f, PaperThickness + InkGap, PrintCenter),
                FaceUp, new Vector3(PrintWidth, PrintDepth, 1f), print);

            var heading = new GameObject("Title", typeof(RectTransform), typeof(TextMeshPro));
            heading.transform.SetParent(model.transform, false);
            heading.transform.SetLocalPositionAndRotation(new Vector3(0f, PaperThickness + InkGap, HeadingCenter), FaceUp);
            var label = heading.GetComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = new Vector2(PrintWidth, PaperDepth * 0.15f);
            label.font = font;
            label.text = HeadingText;
            label.fontSize = HeadingSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = HeadingInk;
            label.renderer.shadowCastingMode = ShadowCastingMode.Off;
            label.renderer.receiveShadows = false;
            return model;
        }

        private static void AddSurface(Transform parent, string name, PrimitiveType shape, Vector3 position,
            Quaternion rotation, Vector3 scale, Material material)
        {
            GameObject surface = GameObject.CreatePrimitive(shape);
            surface.name = name;
            surface.transform.SetParent(parent, false);
            surface.transform.SetLocalPositionAndRotation(position, rotation);
            surface.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(surface.GetComponent<Collider>());
            var renderer = surface.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
