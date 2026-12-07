#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
            string[] args = Environment.GetCommandLineArgs();
            bool ok = Array.IndexOf(args, "-gamepix") >= 0 ? BuildGamePix(imports)
                    : Build(imports, Array.IndexOf(args, "-webTest") >= 0);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Shift Jam/Build/GamePix (.gpx upload, Builds/GamePix)")]
        public static void GamePixMenu() => BuildGamePix(null);

        /// <summary>Where the GamePix build goes: Builds/GamePix/SHIFTBOX_gpx_vN (the plugin empties it first), the .gpx
        /// inside it.</summary>
        public static string GamePixDir => Path.Combine("Builds", "GamePix", "SHIFTBOX_gpx_v" + PlayerSettings.bundleVersion);

        /// <summary>
        /// D-0399: the upload for GamePix, a .gpx made by their Unity plugin (6.8, installed in the web copy ONLY, at
        /// Assets/Plugins/GamePix; partners.gamepix.com/sdk/doc/unity-plugin). Called by reflection, so the project compiles
        /// without the plugin. The plugin's own menu build would set every texture and sound to its own settings (undoing
        /// D-0397) and checks for updates over the network first; this runs its two public steps instead:
        /// UnityConfigurator.SetWebGLSettings with NoOverride (its player settings: no Unity frame (Minimal template),
        /// uncompressed files (GamePix compresses them), its Emscripten arguments, exceptions without stack traces), then
        /// Builder.BuildArchive (build, add its library and logs, pack the .gpx). Two of its settings are put back to the
        /// project's, as risks this game never ran with: High managed code stripping (the game and its kits find types by
        /// reflection) and full vertex compression (positions too). D-0398's no-instancing stripper runs as in Build.
        /// </summary>
        /// <summary>D-0412: GamePix's player has its own web audio that throws on a clip made from samples at run time
        /// ("JS_Sound_Load_PCM is not implemented"): the v31 upload stopped before its first frame. This refuses the GamePix
        /// build while any game script still makes one; bake the sound instead (see ProceduralClips).</summary>
        private static bool NoClipsMadeAtRunTime()
        {
            string call = "AudioClip" + ".Create(";   // split, so this line does not match itself
            var found = new List<string>();
            foreach (string file in Directory.GetFiles("Assets/_Game/Scripts", "*.cs", SearchOption.AllDirectories))
            {
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].TrimStart();
                    if (!line.StartsWith("//") && line.Contains(call)) found.Add($"{file.Replace('\\', '/')}:{i + 1}");
                }
            }
            if (found.Count == 0) return true;
            Debug.LogError("[WebBuild] GamePix build refused: these lines make an audio clip at run time, which GamePix's " +
                           "player cannot play (it stops the game at start). Bake the sound instead (ProceduralClips):\n  " +
                           string.Join("\n  ", found));
            return false;
        }

        public static bool BuildGamePix(string imports)
        {
            const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;
            Type configurator = Type.GetType("GamePix.Editor.UnityConfigurator, GamePix.Editor");
            Type builder = Type.GetType("GamePix.Editor.Builder, GamePix.Editor");
            Type emscripten = Type.GetType("GamePix.Editor.Emscripten, GamePix.Editor");
            Type compression = Type.GetType("GamePix.Editor.AssetsCompression, GamePix.Editor");
            Type dataCompression = Type.GetType("GamePix.Editor.DataFileCompression, GamePix.Editor");
            if (configurator == null || builder == null || emscripten == null || compression == null || dataCompression == null)
            {
                Debug.LogError("[WebBuild] The GamePix plugin is not installed (Assets/Plugins/GamePix; the web copy only).");
                return false;
            }
            string editorEmsdk = (string)emscripten.GetProperty("editorVersion", Static).GetValue(null);
            string pluginEmsdk = (string)emscripten.GetProperty("pluginVersion", Static).GetValue(null);
            if (editorEmsdk != pluginEmsdk)
            {
                Debug.LogError($"[WebBuild] The GamePix plugin does not fit this Unity: Emscripten {pluginEmsdk} (plugin) vs {editorEmsdk} (editor).");
                return false;
            }
            if (!NoClipsMadeAtRunTime()) return false;

            ManagedStrippingLevel stripping = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL);
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            int vertexMask = settings.FindProperty("VertexChannelCompressionMask").intValue;
            configurator.GetMethod("SetWebGLSettings", Static).Invoke(null, new object[] { true, Enum.ToObject(compression, 0) });   // safe mode, NoOverride
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, stripping);
            settings.Update();
            settings.FindProperty("VertexChannelCompressionMask").intValue = vertexMask;
            settings.ApplyModifiedProperties();

            string dir = GamePixDir;
            string logs = Path.Combine(BuildsDir, "logs");
            Directory.CreateDirectory(logs);
            Debug.Log($"[WebBuild] GamePix build → {Path.GetFullPath(dir)}");
            var started = DateTime.Now;
            bool ok;
            WebNoInstancing.Active = true; WebNoInstancing.Stripped = WebNoInstancing.Kept = WebNoInstancing.ClusterStripped = 0;
            try
            {
                ok = (bool)builder.GetMethod("BuildArchive", Static).Invoke(null,
                    new object[] { dir, Enum.ToObject(compression, 0), Enum.ToObject(dataCompression, 0), false });   // NoOverride, Uncompressed, no auto-run
            }
            finally { WebNoInstancing.Active = false; }

            var text = new StringBuilder();
            text.AppendLine($"SHIFTBOX GamePix build ({Path.GetFileName(dir)}): {(ok ? "Succeeded" : "FAILED")}, {(DateTime.Now - started).TotalMinutes:0.0} min");
            if (imports != null) text.AppendLine(imports);
            text.AppendLine($"Managed stripping kept at {stripping}; vertex compression mask kept at {vertexMask}");
            text.AppendLine($"GPU instancing variants left out (D-0398): {WebNoInstancing.Stripped} of {WebNoInstancing.Stripped + WebNoInstancing.Kept} shader variants");
            text.AppendLine($"Forward+ variants left out of the 15+ sampler shaders (D-0401): {WebNoInstancing.ClusterStripped}");
            if (Directory.Exists(dir))
                foreach (var f in new DirectoryInfo(dir).EnumerateFiles("*", SearchOption.AllDirectories).OrderByDescending(f => f.Length).Take(12))
                    text.AppendLine($"  {f.FullName.Substring(Path.GetFullPath(dir).Length + 1)}: {f.Length / (1024f * 1024f):0.00} MB");
            File.WriteAllText(Path.Combine(logs, Path.GetFileName(dir) + "-build-report.txt"), text.ToString());
            Debug.Log("[WebBuild] " + text.ToString().Replace("\n", " | "));
            return ok;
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
            // D-0402: this build is the plain web game (itch, tests): never GamePix's. In the web copy their plugin
            // compiles only with SHIFTJAM_GAMEPIX (webpatch step 13), and their settings step left its Emscripten
            // arguments (its exported functions, a page that makes the GL context): both are off for this build only.
            string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.WebGL);
            string emscripten = PlayerSettings.WebGL.emscriptenArgs;
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.WebGL,
                string.Join(";", defines.Split(';').Where(d => d.Length > 0 && d != "SHIFTJAM_GAMEPIX")));
            PlayerSettings.WebGL.emscriptenArgs = "";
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
            WebNoInstancing.Active = true; WebNoInstancing.Stripped = WebNoInstancing.Kept = WebNoInstancing.ClusterStripped = 0;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally
            {
                WebNoInstancing.Active = false;
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.WebGL, defines);
                PlayerSettings.WebGL.emscriptenArgs = emscripten;
            }
            BuildSummary sum = report.summary;
            bool ok = sum.result == BuildResult.Succeeded;

            var text = new StringBuilder();
            text.AppendLine($"SHIFTBOX web build ({name}): {sum.result}");
            text.AppendLine($"Time {sum.totalTime.TotalMinutes:0.0} min, errors {sum.totalErrors}, warnings {sum.totalWarnings}");
            text.AppendLine($"Scenes: {string.Join(", ", scenes)}");
            if (test) text.AppendLine($"Test build: {TestDefine} on (F1 readout with the frame rate, ` console). Not for players.");
            if (imports != null) text.AppendLine(imports);
            text.AppendLine($"GPU instancing variants left out (D-0398): {WebNoInstancing.Stripped} of {WebNoInstancing.Stripped + WebNoInstancing.Kept} shader variants");
            text.AppendLine($"Forward+ variants left out of the 15+ sampler shaders (D-0401): {WebNoInstancing.ClusterStripped}");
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
        internal static int Stripped, Kept, ClusterStripped;

        /// <summary>D-0401: shaders whose Forward+ (cluster) variants sample 15+ textures in the fragment stage.</summary>
        private static readonly string[] TooManySamplers =
        {
            "Universal Render Pipeline/Terrain/Lit",
            "Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)",
            "Shader Graphs/Water",
        };

        public int callbackOrder => 100;   // after URP's own stripping (its prefilter runs at -100)

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
        {
            if (!Active || shader == null) return;
            // D-0401: with Forward+, URP's cluster blocks go after a stage's samplers, and ANGLE's D3D11 backend has 16
            // slots: a fragment program with 15+ samplers and its cluster blocks crashes Firefox (the 4 Dec hunt). A scan
            // of the 5 Dec build found only these shaders there (Terrain/Lit 15, Water 15-19), so their cluster variants
            // are left out of a web build and Unity draws them with their nearest variant (sun, shadows and textures as
            // before, no nearby lamps): the pond and the Mountain Backdrop, both outdoors.
            if (Array.IndexOf(TooManySamplers, shader.name) >= 0)
            {
                LocalKeyword cluster = shader.keywordSpace.FindKeyword("_CLUSTER_LIGHT_LOOP");
                LocalKeyword forwardPlus = shader.keywordSpace.FindKeyword("_FORWARD_PLUS");
                for (int i = variants.Count - 1; i >= 0; i--)
                {
                    ShaderKeywordSet set = variants[i].shaderKeywordSet;
                    if (set.IsEnabled(cluster) || set.IsEnabled(forwardPlus)) { variants.RemoveAt(i); ClusterStripped++; }
                }
            }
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
