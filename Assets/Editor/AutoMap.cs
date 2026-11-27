using System;
using System.IO;
using ShiftJam;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class AutoMapSetup
{
    private const string MenuPath = "Tools/Auto-Setup World Map";
    private const string UndoLabel = "Auto-Setup World Map";
    private const string MapAssetPath = "Assets/ScannedWorldMap.png";
    private const string HudName = "HUD";
    private const string MapName = "MinimapImage";
    private const string PinName = "PlayerPin";
    private const string PlayerTag = "Player";
    private const int ScanResolution = 2048;
    private const int DepthBufferBits = 24;
    private const float ScanPadding = 1.05f;
    private const float CameraClearance = 50f;
    private const float MapSize = 250f;
    private const float MapInset = 20f;
    private const float PinSize = 12f;

    [MenuItem(MenuPath, true)]
    private static bool CanSetupMap() => !EditorApplication.isPlayingOrWillChangePlaymode
        && PrefabStageUtility.GetCurrentPrefabStage() == null;

    [MenuItem(MenuPath)]
    private static void SetupMap()
    {
        if (!CanSetupMap()) return;

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded) return;

        GameObject[] hudRoots = Array.FindAll(scene.GetRootGameObjects(), root => root.name == HudName);
        if (hudRoots.Length != 1 || !hudRoots[0].TryGetComponent<Canvas>(out _))
        {
            Debug.LogError("Auto-Setup World Map requires exactly one root named HUD with a Canvas in the active scene.");
            return;
        }

        GameObject[] players = Array.FindAll(GameObject.FindGameObjectsWithTag(PlayerTag),
            player => player.scene == scene);
        if (players.Length != 1)
        {
            Debug.LogError("Auto-Setup World Map requires exactly one active object tagged Player in the active scene.");
            return;
        }

        Transform hud = hudRoots[0].transform;
        if (!TryFindUiChild(hud, MapName, out RectTransform mapRect)
            || !TryFindUiChild(mapRect, PinName, out RectTransform pinRect)) return;

        MinimapTracker tracker = mapRect != null ? mapRect.GetComponent<MinimapTracker>() : null;
        Vector2 minBounds = tracker != null ? tracker.minBounds : Vector2.zero;
        Vector2 maxBounds = tracker != null ? tracker.maxBounds : Vector2.zero;
        string pngPath = Path.Combine(Application.dataPath, Path.GetFileName(MapAssetPath));
        bool reuseScan = File.Exists(pngPath);
        if (reuseScan && !HasValidBounds(minBounds, maxBounds))
        {
            Debug.LogError($"{MapAssetPath} already exists, but HUD/MinimapImage has no valid MinimapTracker bounds. "
                + "The PNG was not changed. Restore or enter the original X/Z scan bounds on the tracker and rerun, "
                + "or move the PNG to a different asset path in Unity before requesting a fresh scan.");
            return;
        }

        Sprite sprite;
        try
        {
            if (!reuseScan)
            {
                if (!TryScan(scene, out byte[] png, out minBounds, out maxBounds)) return;
                using (var file = new FileStream(pngPath, FileMode.CreateNew, FileAccess.Write))
                    file.Write(png, 0, png.Length);
            }

            sprite = ImportMapSprite();
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not prepare {MapAssetPath}: {exception.Message}");
            return;
        }

        if (sprite == null)
        {
            Debug.LogError($"Could not load {MapAssetPath} as a single Sprite. Check the texture import settings and rerun.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(UndoLabel);

        bool createMap = mapRect == null;
        bool createPin = pinRect == null;
        if (createMap) mapRect = CreateUiChild(hud, MapName);
        if (createPin) pinRect = CreateUiChild(mapRect, PinName);

        Image mapImage = GetOrAddImage(mapRect);
        Image pinImage = GetOrAddImage(pinRect);
        if (tracker == null) tracker = Undo.AddComponent<MinimapTracker>(mapRect.gameObject);
        Object[] editedObjects = { mapRect, pinRect, mapImage, pinImage, tracker };
        Undo.RecordObjects(editedObjects, UndoLabel);

        if (createMap)
        {
            mapRect.anchorMin = mapRect.anchorMax = mapRect.pivot = Vector2.one;
            mapRect.anchoredPosition = new Vector2(-MapInset, -MapInset);
            mapRect.sizeDelta = new Vector2(MapSize, MapSize);
        }

        mapImage.sprite = sprite;
        mapImage.raycastTarget = false;
        if (createPin)
        {
            pinImage.color = Color.red;
            pinRect.sizeDelta = new Vector2(PinSize, PinSize);
        }
        pinImage.raycastTarget = false;

        Transform playerTransform = players[0].transform;
        Vector3 playerPosition = playerTransform.position;
        pinRect.anchorMin = pinRect.anchorMax = new Vector2(
            Mathf.InverseLerp(minBounds.x, maxBounds.x, playerPosition.x),
            Mathf.InverseLerp(minBounds.y, maxBounds.y, playerPosition.z));
        pinRect.anchoredPosition = Vector2.zero;
        tracker.player = playerTransform;
        tracker.playerPin = pinRect;
        if (!reuseScan)
        {
            tracker.minBounds = minBounds;
            tracker.maxBounds = maxBounds;
        }

        ApplyHudSkin(mapRect, pinImage);
        // Replace only the visual pin, not the tracked anchor or its calibration.
        var headings = GetSkinChild(pinRect, "MinimapHeadings");
        Vector2 centerAnchor = Vector2.one * 0.5f;
        const float headingDiameter = 38f;
        LayoutSkinRect(headings, centerAnchor, centerAnchor, centerAnchor, Vector2.zero, Vector2.one * headingDiameter);
        if (!headings.TryGetComponent<MinimapHeadings>(out _)) Undo.AddComponent<MinimapHeadings>(headings.gameObject);
        pinImage.enabled = false;
        var previousPip = pinRect.Find(PipName);
        if (previousPip != null) Undo.DestroyObjectImmediate(previousPip.gameObject);

        var visibility = hud.TryGetComponent<HouseMapHud>(out var boundHud) ? boundHud : Undo.AddComponent<HouseMapHud>(hud.gameObject);
        var frameRoot = hud.Find(FrameName)?.gameObject;
        Undo.RecordObject(visibility, UndoLabel);
        visibility.Bind(mapRect.gameObject, frameRoot, playerTransform.GetComponent<ShiftJam.PlayerInput>());
        PrefabUtility.RecordPrefabInstancePropertyModifications(visibility);
        // Save hidden: neither the editor's title preview nor the first frame of a loaded save flashes the map.
        Undo.RecordObject(mapRect.gameObject, UndoLabel);
        mapRect.gameObject.SetActive(false);
        if (frameRoot != null) { Undo.RecordObject(frameRoot, UndoLabel); frameRoot.SetActive(false); }

        foreach (Object editedObject in editedObjects)
            PrefabUtility.RecordPrefabInstancePropertyModifications(editedObject);
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log(reuseScan ? "Minimap rebound using the existing PNG and calibration." : "World map scanned and minimap set up.");
    }

    private const string FrameName = "MinimapFrame";
    private const string PipName = "MinimapPip";
    private const float FrameOutset = 6f;
    private const float FrameStep = 3f;
    private const float InnerOutset = 4f;
    private const float InnerStep = 2f;
    private const float WellOutset = 1f;
    private const float TabLeft = 10f;
    private const float TabBottom = 4f;
    private const float TabWidth = 60f;
    private const float TabHeight = 20f;
    private const float TabStep = 2f;
    private const float TabOutset = TabBottom + TabHeight + TabStep;
    private const float PipFaceSize = 10f;
    private const float PipStroke = 2f;

    private static void ApplyHudSkin(RectTransform map, Image legacyPin)
    {
        var pin = legacyPin.rectTransform;
        var frame = map.parent.Find(FrameName) as RectTransform;
        var pip = pin.Find(PipName) as RectTransform;
        var mapInset = new Vector2(PixelKit.Edge + FrameOutset - MapInset, PixelKit.Edge + TabOutset - MapInset);

        if (!PixelKit.On)
        {
            if (frame != null)
            {
                map.anchoredPosition += mapInset;
                Undo.DestroyObjectImmediate(frame.gameObject);
            }
            if (pip != null)
            {
                Undo.RecordObject(legacyPin, UndoLabel);
                legacyPin.enabled = true;
                Undo.DestroyObjectImmediate(pip.gameObject);
            }
            return;
        }

        if (frame == null)
        {
            // Leave the calibrated image square; move it inward to fit the frame and tab.
            map.anchoredPosition -= mapInset;
            frame = CreateUiChild(map.parent, FrameName);
        }
        Undo.RecordObject(legacyPin, UndoLabel);
        legacyPin.enabled = false;

        // The backdrop must be a sibling behind the scan, not a child rendered over it.
        Undo.RecordObject(frame, UndoLabel);
        frame.anchorMin = map.anchorMin;
        frame.anchorMax = map.anchorMax;
        frame.pivot = map.pivot;
        frame.sizeDelta = map.sizeDelta;
        frame.anchoredPosition3D = map.anchoredPosition3D;
        frame.localRotation = map.localRotation;
        frame.localScale = map.localScale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(frame);
        int mapIndex = map.GetSiblingIndex();
        int frameIndex = frame.GetSiblingIndex();
        int frameTargetIndex = frameIndex < mapIndex ? mapIndex - 1 : mapIndex;
        SetSkinSiblingIndex(frame, frameTargetIndex);

        // Two flat rectangles with crossed proportions make each stepped silhouette.
        int drawOrder = 0;
        AddSkinFill(frame, "FramePinkHorizontal", PixelKit.Pink, FrameOutset, FrameStep, drawOrder++);
        AddSkinFill(frame, "FramePinkVertical", PixelKit.Pink, FrameStep, FrameOutset, drawOrder++);
        AddSkinFill(frame, "FramePurpleHorizontal", PixelKit.Deep, InnerOutset, InnerStep, drawOrder++);
        AddSkinFill(frame, "FramePurpleVertical", PixelKit.Deep, InnerStep, InnerOutset, drawOrder++);
        AddSkinFill(frame, "MapWell", PixelKit.SlotFill, WellOutset, WellOutset, drawOrder++);

        var topLeft = Vector2.up;
        var tab = GetSkinChild(frame, "MapTab");
        SetSkinSiblingIndex(tab, drawOrder);
        LayoutSkinRect(tab, topLeft, topLeft, Vector2.zero, new Vector2(TabLeft, TabBottom), new Vector2(TabWidth, TabHeight));
        ColorSkinImage(tab, PixelKit.Pink);
        var step = GetSkinChild(tab, "TabStep");
        LayoutSkinRect(step, topLeft, Vector2.one, Vector2.zero, new Vector2(TabStep, 0f), new Vector2(-2f * TabStep, TabStep));
        ColorSkinImage(step, PixelKit.Pink);
        var tabFill = GetSkinChild(tab, "TabFill");
        LayoutSkinRect(tabFill, Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.one * (-2f * TabStep));
        ColorSkinImage(tabFill, PixelKit.Fill);
        var label = GetSkinChild(tabFill, "TabLabel");
        LayoutSkinRect(label, Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        var text = label.TryGetComponent(out TextMeshProUGUI existingText) ? existingText : Undo.AddComponent<TextMeshProUGUI>(label.gameObject);
        Undo.RecordObject(text, UndoLabel);
        text.font = PixelKit.Bold;
        text.fontSharedMaterial = text.font.material;
        text.fontSize = PixelKit.Body;
        text.fontStyle = FontStyles.Normal;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.color = PixelKit.Cream;
        text.raycastTarget = false;
        text.text = "MAP";
        PrefabUtility.RecordPrefabInstancePropertyModifications(text);

        // Direction glyphs are installed by SetupMap in both HUD styles.
    }

    private static RectTransform GetSkinChild(RectTransform parent, string name) =>
        parent.Find(name) as RectTransform ?? CreateUiChild(parent, name);

    private static void SetSkinSiblingIndex(RectTransform rect, int index)
    {
        if (rect.GetSiblingIndex() != index) Undo.SetSiblingIndex(rect, index, UndoLabel);
    }

    private static void AddSkinFill(RectTransform parent, string name, Color color, float horizontalOutset, float verticalOutset, int drawOrder)
    {
        var rect = GetSkinChild(parent, name);
        SetSkinSiblingIndex(rect, drawOrder);
        LayoutSkinRect(rect, Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero,
            new Vector2(2f * horizontalOutset, 2f * verticalOutset));
        ColorSkinImage(rect, color);
    }

    private static void LayoutSkinRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 sizeDelta)
    {
        Undo.RecordObject(rect, UndoLabel);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = sizeDelta;
        PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
    }

    private static void ColorSkinImage(RectTransform rect, Color color)
    {
        Image image = GetOrAddImage(rect);
        Undo.RecordObject(image, UndoLabel);
        // A sprite-free Image renders a solid quad and has no transient asset reference.
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(image);
    }

    private static bool HasValidBounds(Vector2 min, Vector2 max) => float.IsFinite(min.x) && float.IsFinite(min.y)
        && float.IsFinite(max.x) && float.IsFinite(max.y) && max.x > min.x && max.y > min.y;

    private static bool TryFindUiChild(Transform parent, string childName, out RectTransform childRect)
    {
        childRect = null;
        if (parent == null) return true;
        foreach (Transform child in parent)
        {
            if (child.name != childName) continue;
            if (childRect != null || !(child is RectTransform rect))
            {
                Debug.LogError($"{parent.name}/{childName} must be a single direct UI child with a RectTransform.");
                return false;
            }
            childRect = rect;
        }
        return true;
    }

    private static RectTransform CreateUiChild(Transform parent, string childName)
    {
        var child = new GameObject(childName, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        var rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(child, UndoLabel);
        return rect;
    }

    private static Image GetOrAddImage(RectTransform rect) => rect.TryGetComponent(out Image image)
        ? image : Undo.AddComponent<Image>(rect.gameObject);

    private static Sprite ImportMapSprite()
    {
        if (AssetImporter.GetAtPath(MapAssetPath) == null)
            AssetDatabase.ImportAsset(MapAssetPath, ImportAssetOptions.ForceSynchronousImport);
        if (!(AssetImporter.GetAtPath(MapAssetPath) is TextureImporter importer)) return null;
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(MapAssetPath);
    }

    private static bool TryScan(Scene scene, out byte[] png, out Vector2 min, out Vector2 max)
    {
        png = null;
        min = max = Vector2.zero;
        Bounds worldBounds = default;
        bool foundRenderer = false;
        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!renderer.enabled || renderer.gameObject.scene != scene) continue;
            if (foundRenderer) worldBounds.Encapsulate(renderer.bounds);
            else worldBounds = renderer.bounds;
            foundRenderer = true;
        }

        Vector3 center = worldBounds.center;
        float extent = Mathf.Max(worldBounds.extents.x, worldBounds.extents.z) * ScanPadding;
        min = new Vector2(center.x - extent, center.z - extent);
        max = new Vector2(center.x + extent, center.z + extent);
        if (!foundRenderer || !HasValidBounds(min, max))
        {
            Debug.LogError("No active renderers with usable world bounds were found in the active scene.");
            return false;
        }

        var cameraObject = new GameObject("TempMapScannerCam") { hideFlags = HideFlags.HideAndDontSave };
        RenderTexture previousTarget = RenderTexture.active;
        RenderTexture target = null;
        Texture2D texture = null;
        Camera camera = null;
        try
        {
            camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = extent;
            camera.transform.SetPositionAndRotation(new Vector3(center.x, worldBounds.max.y + CameraClearance, center.z),
                Quaternion.Euler(90f, 0f, 0f));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.farClipPlane = worldBounds.size.y + CameraClearance * 2f;

            target = new RenderTexture(ScanResolution, ScanResolution, DepthBufferBits);
            texture = new Texture2D(ScanResolution, ScanResolution, TextureFormat.RGBA32, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, ScanResolution, ScanResolution), 0, 0);
            png = texture.EncodeToPNG();
            return png != null && png.Length > 0;
        }
        finally
        {
            RenderTexture.active = previousTarget;
            if (camera != null) camera.targetTexture = null;
            if (texture != null) Object.DestroyImmediate(texture);
            if (target != null) Object.DestroyImmediate(target);
            Object.DestroyImmediate(cameraObject);
        }
    }
}
