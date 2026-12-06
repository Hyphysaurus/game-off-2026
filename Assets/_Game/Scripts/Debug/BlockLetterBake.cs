#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace ShiftJam
{
    /// <summary>
    /// D-0406: Shift Jam > UI > Bake Block Letters. Draws printable ASCII of Bungee (Art/Fonts/Bungee-Regular.ttf, the font
    /// of the 3D stamp lettering, OFL) as pixel-art 3D blocks and saves them as a TextMesh Pro font, Resources/HUD/Bungee
    /// Blocks: each letter rasterised hard (hinted, no smoothing) at Resources/BlockLetters' Letter Pixels, then, per
    /// letter: the extrusion (Depth pixels down and to the right; the nearer half Side Near, the rest Side Far), the face
    /// on top (Top on its upper edge pixels, Face elsewhere), and a one-pixel Ink outline round the whole block. Each
    /// letter's box, bearings and advance grow by what was added, so letters keep their own room. One Point-sampled RGBA
    /// atlas, a material on Shaders/TMP_BlockLetters (it shows the atlas's colours). Static: the TTF is not needed at run
    /// time. Running it again rebuilds the font (new GUID); Resources/BlockLetters is pointed at it, its settings kept.
    /// </summary>
    public static class BlockLetterBake
    {
        private const string TtfPath = "Assets/_Game/Art/Fonts/Bungee-Regular.ttf";
        private const string OutFolder = "Assets/_Game/Resources/HUD";
        private const string FontPath = OutFolder + "/" + BlockLetters.FontName + ".asset";
        private const string SettingsPath = "Assets/_Game/Resources/" + BlockLetters.ResourcePath + ".asset";
        private const string ShaderName = "ShiftJam/TMP Block Letters";
        private const int CellGap = 3;   // clear pixels between letters in the atlas (TMP draws a bitmap glyph 1 pixel wider each side)

        [MenuItem("Shift Jam/UI/Bake Block Letters")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Blocks] Stop Play first: this writes a font asset to disk."); return; }
            if (TMP_Settings.instance == null) { Debug.LogError("[Blocks] TMP Settings not found."); return; }
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
            if (ttf == null) { Debug.LogError("[Blocks] Missing " + TtfPath + "."); return; }
            Shader shader = Shader.Find(ShaderName);
            if (shader == null) { Debug.LogError("[Blocks] Missing shader " + ShaderName + " (Shaders/TMP_BlockLetters.shader)."); return; }
            BlockLetters settings = LoadOrMakeSettings();

            int size = Mathf.Clamp(settings.letterPixels, 10, 48), depth = Mathf.Clamp(settings.depth, 0, 8), gap = Mathf.Max(0, settings.gap);
            var asset = TMP_FontAsset.CreateFontAsset(ttf, size, 2, GlyphRenderMode.RASTER_HINTED, 512, 512, AtlasPopulationMode.Dynamic, false);
            if (asset == null) { Debug.LogError("[Blocks] Could not read " + TtfPath + " (Include Font Data must be on)."); return; }
            asset.name = BlockLetters.FontName;
            if (!asset.TryAddCharacters(Printable(), out string missing, false) && !string.IsNullOrEmpty(missing))
                Debug.LogWarning("[Blocks] Bungee has no glyph for: " + missing);

            Texture2D source = asset.atlasTextures[0];
            Color32[] src = source.GetPixels32();
            int srcW = source.width;

            // Each glyph drawn into its own block picture, then shelf-packed.
            var blocks = new List<(Glyph glyph, int w, int h, Color32[] px)>();
            foreach (Glyph g in asset.glyphTable)
            {
                GlyphRect r = g.glyphRect;
                if (r.width <= 0 || r.height <= 0) { blocks.Add((g, 0, 0, null)); continue; }
                int w = r.width + depth + 2, h = r.height + depth + 2;
                blocks.Add((g, w, h, DrawBlock(src, srcW, r, w, h, depth, settings)));
            }

            int atlasW = 256, atlasH;
            while (true)
            {
                atlasH = Pack(blocks, atlasW, null);
                if (atlasH <= atlasW || atlasW >= 2048) break;
                atlasW *= 2;
            }
            atlasH = Mathf.NextPowerOfTwo(Mathf.Max(atlasH, 16));
            var atlas = new Texture2D(atlasW, atlasH, TextureFormat.RGBA32, false)
            {
                name = BlockLetters.FontName + " Atlas",
                filterMode = FilterMode.Point,   // hard pixels, as the pixel font
                wrapMode = TextureWrapMode.Clamp,
            };
            atlas.SetPixels32(new Color32[atlasW * atlasH]);
            var at = new Dictionary<Glyph, Vector2Int>();
            Pack(blocks, atlasW, at);
            foreach (var b in blocks)
            {
                GlyphMetrics m = b.glyph.metrics;
                if (b.px == null)
                {
                    b.glyph.metrics = new GlyphMetrics(m.width, m.height, m.horizontalBearingX, m.horizontalBearingY, m.horizontalAdvance + gap);
                    continue;
                }
                Vector2Int p = at[b.glyph];
                atlas.SetPixels32(p.x, p.y, b.w, b.h, b.px);
                b.glyph.glyphRect = new GlyphRect(p.x, p.y, b.w, b.h);
                b.glyph.metrics = new GlyphMetrics(b.w, b.h, m.horizontalBearingX - 1f, m.horizontalBearingY + 1f, m.horizontalAdvance + depth + gap);
            }
            atlas.Apply(false, false);

            var material = new Material(shader) { name = BlockLetters.FontName + " Material" };
            material.SetTexture(ShaderUtilities.ID_MainTex, atlas);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            asset.atlasTextures = new[] { atlas };
            asset.material = material;
            Object.DestroyImmediate(source);

            if (AssetDatabase.LoadAssetAtPath<Object>(FontPath) != null) AssetDatabase.DeleteAsset(FontPath);
            AssetDatabase.CreateAsset(asset, FontPath);
            AssetDatabase.AddObjectToAsset(atlas, asset);
            AssetDatabase.AddObjectToAsset(material, asset);
            var so = new SerializedObject(asset);
            so.FindProperty("m_AtlasWidth").intValue = atlasW;
            so.FindProperty("m_AtlasHeight").intValue = atlasH;
            so.FindProperty("m_AtlasPadding").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            asset.ReadFontAssetDefinition();
            EditorUtility.SetDirty(asset);

            settings.font = asset;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[Blocks] " + FontPath + ": " + asset.characterTable.Count + " letters at " + size + " px, depth " + depth
                      + ", atlas " + atlasW + "x" + atlasH + " (Point). Resources/BlockLetters points at it.");
        }

        /// <summary>One letter as a block: <paramref name="r"/> of the hard-pixel atlas, grown by the extrusion and outline.
        /// Rows run bottom to top (as textures do).</summary>
        private static Color32[] DrawBlock(Color32[] src, int srcW, GlyphRect r, int w, int h, int depth, BlockLetters s)
        {
            bool Ink(int x, int y) => x >= 0 && y >= 0 && x < r.width && y < r.height && src[(r.y + y) * srcW + r.x + x].a > 127;
            var px = new Color32[w * h];
            Color32 face = s.face, top = s.top, near = s.sideNear, far = s.sideFar, ink = s.ink;
            // The face sits at (1, 1 + depth): one pixel in for the outline, the extrusion below and to its right.
            for (int d = depth; d >= 1; d--)
            {
                Color32 c = d > depth / 2 ? far : near;
                for (int y = 0; y < r.height; y++)
                    for (int x = 0; x < r.width; x++)
                        if (Ink(x, y)) px[(1 + depth - d + y) * w + 1 + d + x] = c;
            }
            for (int y = 0; y < r.height; y++)
                for (int x = 0; x < r.width; x++)
                    if (Ink(x, y)) px[(1 + depth + y) * w + 1 + x] = Ink(x, y + 1) ? face : top;
            var filled = new bool[w * h];
            for (int i = 0; i < px.Length; i++) filled[i] = px[i].a > 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (filled[y * w + x]) continue;
                    bool edge = (x > 0 && filled[y * w + x - 1]) || (x < w - 1 && filled[y * w + x + 1])
                             || (y > 0 && filled[(y - 1) * w + x]) || (y < h - 1 && filled[(y + 1) * w + x]);
                    if (edge) px[y * w + x] = ink;
                }
            return px;
        }

        /// <summary>Shelf packing, tallest first, <see cref="CellGap"/> apart; returns the height used. With
        /// <paramref name="at"/>, writes each block's bottom-left corner.</summary>
        private static int Pack(List<(Glyph glyph, int w, int h, Color32[] px)> blocks, int width, Dictionary<Glyph, Vector2Int> at)
        {
            var order = new List<(Glyph glyph, int w, int h, Color32[] px)>(blocks);
            order.Sort((a, b) => b.h.CompareTo(a.h));
            int x = CellGap, y = CellGap, shelf = 0;
            foreach (var b in order)
            {
                if (b.px == null) continue;
                if (x + b.w + CellGap > width) { x = CellGap; y += shelf + CellGap; shelf = 0; }
                at?.Add(b.glyph, new Vector2Int(x, y));
                x += b.w + CellGap;
                shelf = Mathf.Max(shelf, b.h);
            }
            return y + shelf + CellGap;
        }

        private static BlockLetters LoadOrMakeSettings()
        {
            var s = AssetDatabase.LoadAssetAtPath<BlockLetters>(SettingsPath);
            if (s != null) return s;
            s = ScriptableObject.CreateInstance<BlockLetters>();
            AssetDatabase.CreateAsset(s, SettingsPath);
            return s;
        }

        private static string Printable()
        {
            var sb = new StringBuilder();
            for (char c = (char)32; c < 127; c++) sb.Append(c);
            return sb.ToString();
        }
    }
}
#endif
