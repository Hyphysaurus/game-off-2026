// Place in Assets/Editor/ShiftSpriteSheetSlicer.cs.
// Requires Unity's 2D Sprite package (com.unity.2d.sprite).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public sealed class ShiftSpriteSheetSlicer : EditorWindow
{
    [SerializeField] private Texture2D sprite_sheet;
    [SerializeField] private TextAsset aseprite_json;
    [SerializeField] private int frame_count = 64;
    [SerializeField] private int columns = 8;
    private Vector2 scroll;

    [Serializable] private class FrameRect { public int x, y, w, h; }

    [MenuItem("Tools/SHIFT/Slice Title Sheet")]
    private static void Open()
    {
        var window = GetWindow<ShiftSpriteSheetSlicer>("SHIFT Sheet Slicer");
        window.minSize = new Vector2(390, 350);
        if (Selection.activeObject is Texture2D texture) window.SetSheet(texture);
        else if (Selection.activeObject is Sprite sprite)
            window.SetSheet(AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(sprite)));
        window.Show();
    }

    private void SetSheet(Texture2D texture)
    {
        sprite_sheet = texture;
        aseprite_json = null;
        if (!texture) return;
        string path = Path.ChangeExtension(AssetDatabase.GetAssetPath(texture), ".json");
        aseprite_json = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
    }

    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("Slice your title without entering pixel dimensions", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        var next = (Texture2D)EditorGUILayout.ObjectField("PNG sprite sheet", sprite_sheet, typeof(Texture2D), false);
        if (next != sprite_sheet) SetSheet(next);
        aseprite_json = (TextAsset)EditorGUILayout.ObjectField("Aseprite JSON (optional)", aseprite_json, typeof(TextAsset), false);
        EditorGUILayout.HelpBox("JSON gives exact frame rectangles automatically. A matching .json beside the PNG is detected automatically. Supports Aseprite JSON Array and Hash exports without rotated or trimmed frames.", MessageType.Info);
        if (!aseprite_json)
        {
            frame_count = EditorGUILayout.IntField("Total animation frames", frame_count);
            columns = EditorGUILayout.IntField("Columns in exported sheet", columns);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("48 frames / 8 columns")) { frame_count = 48; columns = 8; }
            if (GUILayout.Button("64 frames / 8 columns")) { frame_count = 64; columns = 8; }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("Grid mode expects equal-size cells, rows running left to right from the TOP, no padding, and no per-frame trimming. Enter the layout you exported; PNG pixels alone do not reliably reveal the frame count.", MessageType.None);
        }
        EditorGUILayout.Space();
        bool valid = false;
        string path = sprite_sheet ? AssetDatabase.GetAssetPath(sprite_sheet) : "";
        try
        {
            var rectangles = Calculate(path, out int width, out int height);
            var first = rectangles[0];
            EditorGUILayout.HelpBox($"Sheet: {width} × {height} px\nFrames: {rectangles.Count}\nFirst frame: {first.w} × {first.h} px", MessageType.Info);
            valid = true;
        }
        catch (Exception error)
        {
            EditorGUILayout.HelpBox(error.Message, MessageType.Warning);
        }
        using (new EditorGUI.DisabledScope(!valid))
        {
            if (GUILayout.Button("Configure import + slice automatically", GUILayout.Height(36)))
            {
                try { Slice(path); }
                catch (Exception error) { Debug.LogException(error); EditorUtility.DisplayDialog("SHIFT Sheet Slicer", error.Message, "OK"); }
            }
        }
        EditorGUILayout.HelpBox("Sets Sprite / Multiple, Point filtering, no mipmaps, no compression and centered pivots. Replaces this texture's slice rectangles. Existing generated sprite IDs are reused by name.", MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    private List<FrameRect> Calculate(string path, out int width, out int height)
    {
        width = height = 0;
        if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal) ||
            !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choose a PNG sprite sheet inside this project's Assets folder.");
        // Read PNG IHDR dimensions, independent of Unity texture downscaling.
        byte[] bytes = File.ReadAllBytes(path);
        byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        if (bytes.Length < 24 || !bytes.Take(8).SequenceEqual(signature) ||
            bytes[12] != 'I' || bytes[13] != 'H' || bytes[14] != 'D' || bytes[15] != 'R')
            throw new InvalidOperationException("The chosen file is not a valid PNG with an IHDR header.");
        width = ReadBigEndian(bytes, 16); height = ReadBigEndian(bytes, 20);
        if (width < 1 || height < 1 || width > 16384 || height > 16384)
            throw new InvalidOperationException("Use a PNG between 1 and 16384 pixels per side.");
        var frames = new List<FrameRect>();
        if (aseprite_json)
        {
            string json = aseprite_json.text;
            if (Regex.IsMatch(json, "\"(?:trimmed|rotated)\"\\s*:\\s*true"))
                throw new InvalidOperationException("Export with Trim and Rotate disabled so every frame keeps its original canvas alignment.");
            // Aseprite's frame rectangle objects have no nested fields. Reading them
            // in file order accepts both Array and Hash exports without an extra JSON package.
            foreach (Match match in Regex.Matches(json, "\"frame\"\\s*:\\s*(\\{[^{}]*\\})"))
            {
                var rectangle = JsonUtility.FromJson<FrameRect>(match.Groups[1].Value);
                if (rectangle == null || rectangle.x < 0 || rectangle.y < 0 || rectangle.w <= 0 || rectangle.h <= 0 ||
                    (long)rectangle.x + rectangle.w > width || (long)rectangle.y + rectangle.h > height)
                    throw new InvalidOperationException("The JSON frame coordinates do not fit this PNG. Choose the matching export files.");
                frames.Add(rectangle);
            }
            if (frames.Count == 0) throw new InvalidOperationException("No Aseprite frame rectangles found in that JSON file.");
        }
        else
        {
            if (frame_count < 1 || frame_count > 4096 || columns < 1 || columns > frame_count)
                throw new InvalidOperationException("Use 1–4096 frames and a column count between 1 and the frame count.");
            int rows = (frame_count + columns - 1) / columns;
            if (width % columns != 0 || height % rows != 0)
                throw new InvalidOperationException($"The PNG is {width} × {height}, which cannot divide into {columns} columns and {rows} rows. Correct the frame/layout counts, or use the matching Aseprite JSON.");
            int frame_width = width / columns, frame_height = height / rows;
            for (int i = 0; i < frame_count; i++)
                frames.Add(new FrameRect { x = i % columns * frame_width, y = i / columns * frame_height, w = frame_width, h = frame_height });
        }
        return frames;
    }

    private static int ReadBigEndian(byte[] bytes, int offset)
    {
        return checked((int)(((uint)bytes[offset] << 24) | ((uint)bytes[offset + 1] << 16) |
                             ((uint)bytes[offset + 2] << 8) | bytes[offset + 3]));
    }

    private void Slice(string path)
    {
        var frames = Calculate(path, out int width, out int height);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new InvalidOperationException("This PNG does not use Unity's TextureImporter.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.Max(width, height)), 32, 16384);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!imported || imported.width != width || imported.height != height)
            throw new InvalidOperationException("A platform import override or texture-size limit is resizing the PNG. Disable that override or increase its Max Size, then run this tool again.");
        importer = AssetImporter.GetAtPath(path) as TextureImporter;
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        if (provider == null) throw new InvalidOperationException("No sprite data provider found. Install the 2D Sprite package in Package Manager.");
        provider.InitSpriteEditorDataProvider();
        var existing = provider.GetSpriteRects();
        string prefix = Path.GetFileNameWithoutExtension(path);
        var rectangles = new List<SpriteRect>();
        for (int i = 0; i < frames.Count; i++)
        {
            var frame = frames[i];
            string name = $"{prefix}_{i:D4}";
            var previous = existing.FirstOrDefault(rectangle => rectangle.name == name);
            rectangles.Add(new SpriteRect
            {
                name = name,
                rect = new Rect(frame.x, height - frame.y - frame.h, frame.w, frame.h),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                spriteID = previous != null ? previous.spriteID : GUID.Generate()
            });
        }
        provider.SetSpriteRects(rectangles.ToArray());
        var ids = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (ids != null) ids.SetNameFileIdPairs(rectangles.Select(rectangle => new SpriteNameFileIdPair(rectangle.name, rectangle.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        sprite_sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        Selection.activeObject = sprite_sheet;
        EditorGUIUtility.PingObject(sprite_sheet);
        EditorUtility.DisplayDialog("SHIFT Sheet Slicer", $"Created {rectangles.Count} sprites.\nFirst frame: {frames[0].w} × {frames[0].h} pixels.\n\nExpand the PNG in the Project window to see the individual frames.", "Done");
    }
}
