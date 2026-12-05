#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// Shift Jam / Build / Web (D-0395): a WebGL player of the scenes ticked in Build Settings, for the GamePix test
    /// (their Unity plugin makes the real upload, a .gpx, later). Written to Builds/WebGL/SHIFTBOX_web_vN (git-ignored);
    /// the version is not bumped, this is not a release. Brotli with the decompression fallback, so the folder runs from
    /// any local web server. The result, size and every file go to Builds/WebGL/logs/SHIFTBOX_web_vN-build-report.txt.
    /// Batch: -buildTarget WebGL -executeMethod ShiftJam.WebBuild.Batch (quits by itself, exit 1 on failure). The batch
    /// first sets the web import settings (D-0397, see ApplyWebImportSettings); it is run in the trimmed web copy, not in
    /// the project itself.
    /// </summary>
    public static class WebBuild
    {
        private const string Web = "WebGL";
        /// <summary>Largest texture side in the web build (the Windows build keeps its own).</summary>
        private const int MaxWebTexture = 1024;
        /// <summary>Crunch only pays on textures this big or bigger (as built for the web).</summary>
        private const int CrunchFrom = 512;

        [MenuItem("Shift Jam/Build/Web (test build, Builds/WebGL)")]
        public static void Menu() => Build();

        [MenuItem("Shift Jam/Build/Web Import Settings (WebGL overrides only)")]
        public static void ImportSettingsMenu() => Debug.Log("[WebBuild] " + ApplyWebImportSettings());

        /// <summary>The define a web TEST build gets (D-0398): DebugConsole then boots in it (F1 readout with the frame
        /// rate, the ` console), as it does in development builds, while the build stays a fast release build. Never in a
        /// build for players: only the batch's -webTest argument adds it.</summary>
        public const string TestDefine = "SHIFTJAM_WEB_TEST";

        public static void Batch()
        {
            string imports = ApplyWebImportSettings();
            Debug.Log("[WebBuild] " + imports);
            bool test = Array.IndexOf(Environment.GetCommandLineArgs(), "-webTest") >= 0;
            bool ok = Build(imports, test);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static string BuildsDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "WebGL"));

        public static bool Build() => Build(null, false);

        private static bool Build(string imports, bool test)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { Debug.LogError("[WebBuild] No scenes ticked in Build Settings."); return false; }
            string name = "SHIFTBOX_web_v" + PlayerSettings.bundleVersion + (test ? "_test" : "");   // a test build never takes a clean build's folder
            string dir = Path.Combine(BuildsDir, name);
            string logs = Path.Combine(BuildsDir, "logs");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(logs);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = dir,
                target = BuildTarget.WebGL,
                options = UnityEditor.BuildOptions.None,   // ShiftJam.BuildOptions is Build Mode's own
                extraScriptingDefines = test ? new[] { TestDefine } : null,
            };
            Debug.Log($"[WebBuild] {scenes.Length} scenes ({string.Join(", ", scenes.Select(Path.GetFileNameWithoutExtension))}) → {dir}{(test ? " (test build: " + TestDefine + ")" : "")}");
            BuildReport report;
            WebNoInstancing.Active = true; WebNoInstancing.Stripped = WebNoInstancing.Kept = 0;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally { WebNoInstancing.Active = false; }
            BuildSummary sum = report.summary;
            bool ok = sum.result == BuildResult.Succeeded;

            var text = new StringBuilder();
            text.AppendLine($"SHIFTBOX web build ({name}): {sum.result}");
            text.AppendLine($"Time {sum.totalTime.TotalMinutes:0.0} min, errors {sum.totalErrors}, warnings {sum.totalWarnings}");
            text.AppendLine($"Scenes: {string.Join(", ", scenes)}");
            if (test) text.AppendLine($"Test build: {TestDefine} on (F1 readout with the frame rate, ` console). Not for players.");
            if (imports != null) text.AppendLine(imports);
            text.AppendLine($"GPU instancing variants left out (D-0398): {WebNoInstancing.Stripped} of {WebNoInstancing.Stripped + WebNoInstancing.Kept} shader variants");
            if (ok && Directory.Exists(dir))
            {
                var files = new DirectoryInfo(dir).EnumerateFiles("*", SearchOption.AllDirectories).OrderByDescending(f => f.Length).ToList();
                text.AppendLine($"Download (all files, compressed as shipped): {files.Sum(f => f.Length) / (1024f * 1024f):0.0} MB");
                foreach (var f in files)
                    text.AppendLine($"  {f.FullName.Substring(dir.Length + 1)}: {f.Length / (1024f * 1024f):0.00} MB");
            }
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception)
                        text.AppendLine($"ERROR ({step.name}): {m.content.Split('\n')[0]}");
            File.WriteAllText(Path.Combine(logs, name + "-build-report.txt"), text.ToString());
            Debug.Log("[WebBuild] " + text.ToString().Replace("\n", " | "));
            return ok;
        }

        /// <summary>
        /// D-0397: WebGL overrides on the textures the build uses (the ticked scenes and every Resources folder, with all
        /// they reference), so the web download shrinks while every other platform keeps its settings. Textures of the
        /// Default, Normal map and Single Channel kinds (sprites, cursors, cookies, lightmaps and point-filtered ones,
        /// which are read texel by texel, are left alone; D-0398): at most
        /// MaxWebTexture on a side; compressed ones become Automatic, and crunched from CrunchFrom up (quality 50, normal
        /// maps 75); uncompressed ones keep their format and only get the size limit. Every setting is read back after it
        /// is written; one Unity refuses is counted as refused, not as set. Re-run safe: an importer already set this way
        /// is not written again, so nothing reimports twice. Returns the build report's line.
        /// Sounds are not touched: Unity 6000.3 refuses every WebGL audio override, whatever its format, load type or
        /// quality (probe, 4 Dec), so a web-only sound setting can only be a default setting in the web copy itself.
        /// </summary>
        public static string ApplyWebImportSettings()
        {
            var roots = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            roots.AddRange(AssetDatabase.GetAllAssetPaths().Where(p =>
                p.Contains("/Resources/") && !p.Contains("/Editor/") && !AssetDatabase.IsValidFolder(p)));
            string[] used = AssetDatabase.GetDependencies(roots.ToArray(), true);
            var changed = new List<string>();
            var refused = new List<string>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in used)
                {
                    if (!(AssetImporter.GetAtPath(path) is TextureImporter t)) continue;
                    Change change = SetWebTexture(t);
                    if (change == Change.Refused) refused.Add(path);
                    if (change != Change.Set) continue;
                    t.SaveAndReimport();   // queued until StopAssetEditing, then imported together
                    changed.Add(path);
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            foreach (string path in changed) Debug.Log("[WebBuild] web import settings set: " + path);
            foreach (string path in refused) Debug.LogWarning("[WebBuild] web import settings REFUSED by Unity: " + path);
            return $"Web import settings (D-0397): {changed.Count} textures set this run, {refused.Count} refused, of {used.Length} assets the build uses";
        }

        private enum Change { None, Set, Refused }

        private static Change SetWebTexture(TextureImporter t)
        {
            bool normal = t.textureType == TextureImporterType.NormalMap;
            if (t.textureType != TextureImporterType.Default && !normal && t.textureType != TextureImporterType.SingleChannel)
                return Change.None;
            // Pixel-exact textures (point filter: the title's colour-set sheets, palettes) are read texel by texel, so
            // resampling or crunching them changes what they say. None had a WebGL override before D-0397, so one found
            // here is an earlier run's, and it comes off (D-0398).
            if (t.filterMode == FilterMode.Point)
            {
                if (!t.GetPlatformTextureSettings(Web).overridden) return Change.None;
                t.ClearPlatformTextureSettings(Web);
                return t.GetPlatformTextureSettings(Web).overridden ? Change.Refused : Change.Set;
            }
            t.GetSourceTextureWidthAndHeight(out int width, out int height);
            TextureImporterPlatformSettings own = t.GetDefaultPlatformTextureSettings();
            int built = Mathf.Min(Mathf.Max(width, height), own.maxTextureSize);   // the side the default build makes

            var want = new TextureImporterPlatformSettings();
            own.CopyTo(want);
            want.name = Web;
            want.overridden = true;
            want.maxTextureSize = Mathf.Min(own.maxTextureSize, MaxWebTexture);
            bool compressed = own.textureCompression != TextureImporterCompression.Uncompressed
                              && own.format == TextureImporterFormat.Automatic;
            bool crunch = compressed && t.textureType != TextureImporterType.SingleChannel
                          && Mathf.Min(built, want.maxTextureSize) >= CrunchFrom;
            if (compressed) want.format = TextureImporterFormat.Automatic;
            if (crunch)
            {
                want.crunchedCompression = true;
                want.compressionQuality = normal ? 75 : 50;
            }
            if (built <= want.maxTextureSize && !crunch) return Change.None;   // nothing to gain: no override written

            if (Matches(t.GetPlatformTextureSettings(Web), want, crunch)) return Change.None;   // already set by an earlier run
            t.SetPlatformTextureSettings(want);
            return Matches(t.GetPlatformTextureSettings(Web), want, crunch) ? Change.Set : Change.Refused;
        }

        private static bool Matches(TextureImporterPlatformSettings now, TextureImporterPlatformSettings want, bool crunch) =>
            now.overridden && now.maxTextureSize == want.maxTextureSize && now.format == want.format
            && now.textureCompression == want.textureCompression && now.crunchedCompression == want.crunchedCompression
            && (!crunch || now.compressionQuality == want.compressionQuality);

    }

    /// <summary>
    /// D-0398: while a web build runs (WebBuild sets Active), every shader variant with GPU instancing on is left out, so
    /// Unity draws those objects one by one. ANGLE's D3D11 backend, which Firefox and Edge use for WebGL on Windows,
    /// binds the per-instance uniform block of an instanced draw as a shader resource view and trips its own fatal check
    /// there: WinDbg on both Firefox GPU crashes of 4 Dec stopped at StateManager11::setShaderResourceInternal, from
    /// syncUniformBuffersForShader, in drawElementsInstanced. Never active outside a web build.
    /// </summary>
    internal sealed class WebNoInstancing : IPreprocessShaders
    {
        internal static bool Active;
        internal static int Stripped, Kept;

        public int callbackOrder => 100;   // after URP's own stripping (its prefilter runs at -100)

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
        {
            if (!Active || shader == null) return;
            LocalKeyword instancing = shader.keywordSpace.FindKeyword("INSTANCING_ON");
            LocalKeyword procedural = shader.keywordSpace.FindKeyword("PROCEDURAL_INSTANCING_ON");
            LocalKeyword dots = shader.keywordSpace.FindKeyword("DOTS_INSTANCING_ON");
            for (int i = variants.Count - 1; i >= 0; i--)
            {
                ShaderKeywordSet set = variants[i].shaderKeywordSet;
                if (set.IsEnabled(instancing) || set.IsEnabled(procedural) || set.IsEnabled(dots)) { variants.RemoveAt(i); Stripped++; }
                else Kept++;
            }
        }
    }
}
#endif
