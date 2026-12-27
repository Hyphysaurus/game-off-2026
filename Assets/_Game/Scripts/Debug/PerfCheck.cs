#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// Where the time goes (D-0616), with the editor closed: Unity.exe -batchmode -executeMethod ShiftJam.PerfCheck.Run (with graphics).
    /// Starts the house in Play and writes Logs/scene-check/perf/report.txt:
    /// 1. the first frames: what each costs and which scripts and engine parts it goes to;
    /// 2. a second of ordinary frames, drawing aside: the scripts, physics and animation;
    /// 3. the flags' places at both sizes: the milliseconds of one 1920 x 1080 picture (processor, and with the graphics card's work waited
    ///    for), and the same with one costly thing off at a time, so each has its price.
    /// It is the editor, so the numbers are for comparing with each other; a build is quicker. Nothing is saved: the settings it switches go
    /// back, and the run ends without writing assets.
    /// </summary>
    [InitializeOnLoad]
    internal static class PerfCheck
    {
        private const string Key = "ShiftJam.PerfCheck", Folder = "Logs/scene-check/perf/", Raw = Folder + "start-";
        private const int FirstFrames = 14, Warm = 3, Pairs = 8, Inside = 8, Wide = 1920, High = 1080;
        /// <summary>The places by the flags' titles; whatever is not found is said in the report.</summary>
        private static readonly string[] Places = { "Bedroom", "Kitchen", "Living", "Backyard", "Cul-de-sac" };

        private static readonly Dictionary<string, int> Wrong = new Dictionary<string, int>();
        private static readonly StringBuilder Report = new StringBuilder();
        private static string _place = ""; private static IEnumerator _run; private static string _failed;

        static PerfCheck()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            RoomShadows.InBatch = true; EditorApplication.update += Tick;
            Application.logMessageReceived += (text, trace, type) => { if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return; string line = text.Split('\n')[0]; Wrong.TryGetValue(line, out int n); Wrong[line] = n + 1; };
        }

        /// <summary>-perf start,usual,prices,lamps,grouped,inside (all without it) and -places Kitchen,Living pick what a run measures.</summary>
        private static string[] Asked(string what)
        {
            string[] args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, what); return i >= 0 && i + 1 < args.Length ? args[i + 1].Split(',') : null;
        }
        private static bool Wants(string part) { string[] a = Asked("-perf"); return a == null || a.Contains(part); }

        internal static void Run()
        {
            Directory.CreateDirectory(Folder); ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.OpenScene(MiniGameLanding.ScenePath, OpenSceneMode.Single);
            SessionState.SetBool(Key, true); EditorApplication.EnterPlaymode();
        }

        private static void Record(string file)
        {
            Profiler.maxUsedMemory = 1024 * 1024 * 1024;
            foreach (ProfilerArea a in Enum.GetValues(typeof(ProfilerArea))) Profiler.SetAreaEnabled(a, a == ProfilerArea.CPU);
            Profiler.logFile = Path.GetFullPath(file); Profiler.enableBinaryLog = true; Profiler.enabled = true;
        }

        // a loaded recording has to fit in the profiler's own memory
        private static void RoomToRead() => Profiler.maxUsedMemory = int.MaxValue;

        private static void Stop() { Profiler.enabled = false; Profiler.enableBinaryLog = false; Profiler.logFile = ""; }

        /// <summary>From the play's first moment, before the scene's own Awake.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void FromTheStart() { if (Application.isBatchMode && SessionState.GetBool(Key, false) && Wants("start")) Record(Raw + 0); }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate(); _run ??= Steps();
            bool more; try { more = _run.MoveNext(); } catch (Exception e) { _failed = e.ToString(); more = false; }
            if (more) return;
            EditorApplication.update -= Tick; SessionState.SetBool(Key, false); if (_failed != null) Report.AppendLine("BROKE: " + _failed);
            Report.AppendLine($"\n== {Wrong.Count} different errors =="); foreach (var w in Wrong) Report.AppendLine($"   x{w.Value}  {w.Key}");
            File.WriteAllText(Folder + "report.txt", Report.ToString()); Debug.Log("PerfCheck: " + Folder + "report.txt" + (_failed != null ? " BROKE " + _failed : "")); EditorApplication.Exit(_failed != null ? 1 : 0);
        }

        // One step a tick. Frames count on by themselves.
        private static IEnumerator Steps()
        {
            if (Wants("start"))
            {
                // a file a frame: a recording over half a GB cannot be read again
                for (int i = 1; i <= FirstFrames; i++) { Record(Raw + i); yield return null; }
                Stop(); yield return null;
                Report.AppendLine("== THE FIRST FRAMES =="); for (int i = 0; i <= FirstFrames; i++) Frames(Raw + i, 40, true);
            }
            int until = Time.frameCount + 120; while (Time.frameCount < until) yield return null;
            if (Wants("usual"))
            {
                Record(Folder + "usual"); until = Time.frameCount + 60; while (Time.frameCount < until) yield return null;
                Stop(); yield return null;
                Report.AppendLine("\n== ORDINARY FRAMES (no drawing in here) =="); Frames(Folder + "usual", 40, false);
            }
            if (!Wants("prices") && !Wants("lamps") && !Wants("grouped") && !Wants("inside")) yield break;
            IEnumerator views = Views(); while (views.MoveNext()) yield return null;
        }

        // ------------------------------------------------------------------ what the frames are made of

        private static void Frames(string file, int most, bool each, string thread = null)
        {
            ProfilerDriver.ClearAllFrames();
            RoomToRead(); if (!ProfilerDriver.LoadProfile(file + ".raw", false)) { Report.AppendLine("no profile at " + file); return; }
            int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex; var sum = new Dictionary<string, (float own, float all, float calls)>(); int frames = 0; float whole = 0f;
            for (int i = first; i >= 0 && i <= last; i++)
            {
                using HierarchyFrameDataView v = ProfilerDriver.GetHierarchyFrameDataView(i, thread == null ? 0 : ThreadOf(i, thread), HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnDontSort, false);
                if (v == null || !v.valid) continue;
                float ms = v.frameTimeMs; frames++; whole += ms; if (each) sum.Clear(); else if (ms > 500f) continue;
                Add(v, v.GetRootItemID(), sum, new HashSet<string>());
                if (each && ms > 200f) { Report.AppendLine($"\n-- {Path.GetFileName(file)}, frame {i - first}: {ms:0} ms"); Top(sum, most, 1f); }
            }
            if (!each) { Report.AppendLine($"{frames} frames, {whole / Mathf.Max(1, frames):0.0} ms each"); Top(sum, most, 1f / Mathf.Max(1, frames)); }
        }

        private static int ThreadOf(int frame, string name)
        {
            for (int t = 0; t < 200; t++) { using RawFrameDataView v = ProfilerDriver.GetRawFrameDataView(frame, t); if (v == null || !v.valid) break; if (v.threadName == name) return t; }
            return 0;
        }

        private static void Add(HierarchyFrameDataView v, int id, Dictionary<string, (float own, float all, float calls)> sum, HashSet<string> above)
        {
            var under = new List<int>(); v.GetItemChildren(id, under);
            foreach (int c in under)
            {
                string name = v.GetItemName(c); bool first = above.Add(name); sum.TryGetValue(name, out var s);
                s.own += v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnSelfTime); s.calls += v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnCalls);
                if (first) s.all += v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnTotalTime);
                sum[name] = s; Add(v, c, sum, above); if (first) above.Remove(name);
            }
        }

        private static void Top(Dictionary<string, (float own, float all, float calls)> sum, int most, float share)
        {
            Report.AppendLine("   by its own time:"); foreach (var s in sum.OrderByDescending(s => s.Value.own).Take(most)) Report.AppendLine($"   {s.Value.own * share,9:0.00} own {s.Value.all * share,9:0.00} with all under it  x{s.Value.calls * share:0.#}  {s.Key}");
            Report.AppendLine("   the scripts, with all under them:");
            foreach (var s in sum.Where(s => s.Key.Contains("()") || s.Key.Contains("[Invoke]") || s.Key.Contains("Coroutine")).OrderByDescending(s => s.Value.all).Take(most)) Report.AppendLine($"   {s.Value.all * share,9:0.00}  x{s.Value.calls * share:0.#}  {s.Key}");
        }

        // ------------------------------------------------------------------ the pictures

        private static IEnumerator Views()
        {
            Report.AppendLine("\n== ONE PICTURE, 1920 x 1080 (ms: processor / with the graphics card waited for) ==");
            GameObject player = GameObject.Find("Player"); Camera main = Camera.main; Shifter size = player != null ? player.GetComponent<Shifter>() : null;
            if (size == null || main == null) { Report.AppendLine("no player or no camera"); yield break; }
            foreach (Behaviour b in new Behaviour[] { player.GetComponent<PlayerMotor>() }) if (b != null) b.enabled = false;
            if (player.TryGetComponent(out CharacterController body)) body.enabled = false;
            Report.AppendLine("flags: " + string.Join(", ", WarpPoint.All.Select(w => w.Title)) + "\nrenderers " + Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length + ", lights on " + Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled));

            var picture = new RenderTexture(Wide, High, 24, RenderTextureFormat.DefaultHDR); Camera eye = new GameObject("Perf eye").AddComponent<Camera>(); eye.CopyFrom(main); eye.enabled = false;
            UniversalAdditionalCameraData from = main.GetUniversalAdditionalCameraData(), to = eye.GetUniversalAdditionalCameraData();
            to.renderShadows = from.renderShadows; to.renderPostProcessing = from.renderPostProcessing; to.volumeLayerMask = from.volumeLayerMask; to.requiresColorOption = from.requiresColorOption; to.requiresDepthOption = from.requiresDepthOption; to.antialiasing = from.antialiasing;
            eye.targetTexture = picture;
            foreach (string place in Asked("-places") ?? Places)
            {
                WarpPoint at = WarpPoint.All.FirstOrDefault(w => w.Title.IndexOf(place, StringComparison.OrdinalIgnoreCase) >= 0);
                if (at == null) { Report.AppendLine("no flag called " + place); continue; }
                foreach (ShiftSize as_ in new[] { ShiftSize.Toy, ShiftSize.Kid })
                {
                    size.SetSizeNow(as_); player.transform.position = at.ArrivePosition; Physics.SyncTransforms();
                    double until = EditorApplication.timeSinceStartup + 0.8; while (EditorApplication.timeSinceStartup < until) yield return null;   // the rooms' shadows look round
                    _place = place + " " + as_; float tall = size.ScaleOf(as_); eye.transform.position = at.ArrivePosition + Vector3.up * (1.6f * tall); eye.nearClipPlane = main.nearClipPlane;
                    float worst = 0f, way = 0f;   // the dearest way to look from here
                    for (int i = 0; i < 4; i++) { eye.transform.rotation = Quaternion.Euler(8f, i * 90f, 0f); (float _, float all) = Time1(eye, picture, 3); if (all > worst) { worst = all; way = i * 90f; } }
                    eye.transform.rotation = Quaternion.Euler(8f, way, 0f); (float cpu, float gpu) = Time1(eye, picture, Pairs);
                    Report.AppendLine($"\n{at.Title}, {as_}, looking {way:0}: {cpu:0.0} / {gpu:0.0}");
                    if (Wants("lamps")) Lamps(eye);
                    if (Wants("prices")) foreach ((string what, Func<Action> off) in Switches(eye))
                    {
                        // on, off, on, off: whatever else the PC is doing touches both the same
                        var saves = new List<float>(); float c = 0f, g = 0f; bool there = true;
                        for (int i = 0; i < Pairs && there; i++)
                        {
                            (float _, float with) = Time1(eye, picture, 1); Action back = off(); if (back == null) { there = false; break; }
                            float without; try { (c, without) = Time1(eye, picture, 1); } finally { back(); }
                            g += without; saves.Add(with - without);
                        }
                        if (!there) continue;
                        saves.Sort(); yield return null;
                        Report.AppendLine($"   {what,-38} {g / Pairs,6:0.0}   saves {saves[Pairs / 2],5:0.0}   (from {saves[Pairs / 4]:0.0} to {saves[Pairs * 3 / 4]:0.0})");
                    }
                    if (as_ == ShiftSize.Kid && Wants("grouped"))
                    {
                        IEnumerator rooms = Turns(eye, picture, "every lamp the whole house", on => RoomShadows.Paused = on, false, RoomShadows.Report); while (rooms.MoveNext()) yield return null;
                        IEnumerator grouped = Turns(eye, picture, "grouped drawing", Group, true, () => GPUResidentDrawerIsOn() ? "working" : "REFUSED"); while (grouped.MoveNext()) yield return null;
                    }
                    if (as_ == ShiftSize.Kid && Wants("inside"))
                    {
                        string file = Folder + "picture-" + place; Record(file); yield return null;
                        for (int i = 0; i < Inside; i++) { eye.Render(); yield return null; }
                        Stop(); yield return null; Report.AppendLine("   what the frame with the picture is made of, the main thread:"); Frames(file, 45, false); Report.AppendLine("   the render thread:"); Frames(file, 25, false, "Render Thread");
                    }
                    File.WriteAllText(Folder + "report.txt", Report.ToString());
                }
            }
            eye.targetTexture = null; Object.Destroy(eye.gameObject); Object.Destroy(picture);
        }

        /// <summary>Things that need some frames to take over: in turns of several, off and on and off and on.</summary>
        private static IEnumerator Turns(Camera eye, RenderTexture picture, string what, Action<bool> put, bool usual, Func<string> state)
        {
            var off = new List<float>(); var on = new List<float>(); string now = "";
            for (int turn = 0; turn < 6; turn++)
            {
                bool isOn = turn % 2 == 1; put(isOn); int until = Time.frameCount + 12; while (Time.frameCount < until) { eye.Render(); yield return null; }
                if (turn == 1) now = state(); (isOn ? on : off).Add(Time1(eye, picture, Pairs).gpu);
                if (turn < 2) Save(picture, _place + " " + what + (isOn ? " on" : " off"));
            }
            put(usual); yield return null;
            Report.AppendLine($"   {what}: on {string.Join(", ", on.Select(g => g.ToString("0.0")))}; off {string.Join(", ", off.Select(g => g.ToString("0.0")))}   ({now})");
        }

        /// <summary>Unity's own grouping of like things (GPU Resident Drawer).</summary>
        private static void Group(bool on)
        {
            var graphics = new SerializedObject(GraphicsSettings.GetGraphicsSettings()); SerializedProperty strip = graphics.FindProperty("m_BrgStripping");
            _strip ??= strip.intValue; strip.intValue = on ? 2 : _strip.Value; graphics.ApplyModifiedPropertiesWithoutUndo();   // Keep All, or Unity refuses
            UniversalRenderPipeline.asset.gpuResidentDrawerMode = on ? GPUResidentDrawerMode.InstancedDrawing : GPUResidentDrawerMode.Disabled;
        }
        private static int? _strip;

        private static void Save(RenderTexture from, string name)
        {
            RenderTexture small = RenderTexture.GetTemporary(Wide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(from, small); RenderTexture.active = small;
            var t = new Texture2D(Wide, High, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Wide, High), 0, 0); t.Apply(); RenderTexture.active = null; RenderTexture.ReleaseTemporary(small);
            File.WriteAllBytes(Folder + name + ".png", t.EncodeToPNG()); Object.Destroy(t);
        }

        private static bool GPUResidentDrawerIsOn()
        {
            Type t = typeof(UnityEngine.Rendering.RenderPipelineManager).Assembly.GetType("UnityEngine.Rendering.GPUResidentDrawer") ?? AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEngine.Rendering.GPUResidentDrawer")).FirstOrDefault(x => x != null);
            return t?.GetProperty("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(null) != null;
        }

        /// <summary>What each lamp with shadows has to draw into them: how many things, how big, how many that move.</summary>
        private static void Lamps(Camera eye)
        {
            Renderer[] all = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && !r.forceRenderingOff && r.shadowCastingMode != ShadowCastingMode.Off && r is not ParticleSystemRenderer).ToArray();
            Report.AppendLine("   " + RoomShadows.Report());
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.isActiveAndEnabled && l.shadows != LightShadows.None))
            {
                UniversalAdditionalLightData d = l.GetUniversalAdditionalLightData(); uint mask = d.customShadowLayers ? (uint)d.shadowRenderingLayers : uint.MaxValue; float reach = l.range;
                Renderer[] mine = all.Where(r => (r.renderingLayerMask & mask) != 0 && (l.type == LightType.Directional || r.bounds.SqrDistance(l.transform.position) < reach * reach)).ToArray();
                int Of(float from, float to) => mine.Count(r => { Vector3 s = r.bounds.size; float w = Mathf.Max(s.x, Mathf.Max(s.y, s.z)); return w >= from && w < to; });
                Report.AppendLine($"   {l.name} ({l.type}, reach {reach:0}, {Vector3.Distance(l.transform.position, eye.transform.position):0} away): {mine.Length} things, {mine.Count(r => r is SkinnedMeshRenderer)} of them bodies, {mine.Count(r => (r.renderingLayerMask & 1u << 30) != 0)} that move; under 5: {Of(0, 5)}, 5-10: {Of(5, 10)}, 10-20: {Of(10, 20)}, 20-50: {Of(20, 50)}, bigger: {Of(50, 1e9f)}; {mine.Select(r => r.sharedMaterial).Distinct().Count()} materials, {mine.Select(r => r is SkinnedMeshRenderer k ? k.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null).Distinct().Count()} meshes");
            }
        }

        /// <summary>The middle of several takes: the processor's time to draw it, and with the graphics card's work waited for.</summary>
        private static (float cpu, float gpu) Time1(Camera eye, RenderTexture picture, int times)
        {
            var c = new List<double>(); var g = new List<double>(); var clock = new Stopwatch();
            for (int i = times > 1 ? -Warm : -1; i < times; i++)
            {
                clock.Restart(); eye.Render(); double cpu = clock.Elapsed.TotalMilliseconds;
                AsyncGPUReadback.Request(picture, 0, 0, 1, 0, 1, 0, 1).WaitForCompletion(); double all = clock.Elapsed.TotalMilliseconds;
                if (i >= 0) { c.Add(cpu); g.Add(all); }
            }
            c.Sort(); g.Sort(); return ((float)c[c.Count / 2], (float)g[g.Count / 2]);
        }

        /// <summary>Each switches one thing off and hands back what puts it on again (null: it is not there).</summary>
        private static IEnumerable<(string, Func<Action>)> Switches(Camera eye)
        {
            UniversalRenderPipelineAsset urp = UniversalRenderPipeline.asset; UniversalAdditionalCameraData data = eye.GetUniversalAdditionalCameraData();
            yield return ("no shadows at all", () => { data.renderShadows = false; return () => data.renderShadows = true; });
            yield return ("shadows to 200, not 500", () => { float was = urp.shadowDistance; urp.shadowDistance = 200f; return () => urp.shadowDistance = was; });
            yield return ("sun's shadows in 2 steps, not 4", () => { int was = urp.shadowCascadeCount; urp.shadowCascadeCount = 2; return () => urp.shadowCascadeCount = was; });
            yield return ("lamps without shadows", () => { var had = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type != LightType.Directional && l.shadows != LightShadows.None).Select(l => (l, l.shadows)).ToList(); foreach (var h in had) h.l.shadows = LightShadows.None; return () => { foreach (var h in had) h.l.shadows = h.shadows; }; });
            yield return ("edges smoothed 2 times, not 4", () => { int was = urp.msaaSampleCount; urp.msaaSampleCount = 2; return () => urp.msaaSampleCount = was; });
            foreach (ScriptableRendererFeature f in Features(urp)) if (f != null && f.isActive) { ScriptableRendererFeature one = f; yield return ("without " + one.name, () => { one.SetActive(false); return () => one.SetActive(true); }); }
            yield return ("no after-effects (post)", () => { if (!data.renderPostProcessing) return null; data.renderPostProcessing = false; return () => data.renderPostProcessing = true; });
            yield return ("no copy of the picture for glass", () => { CameraOverrideOption was = data.requiresColorOption; data.requiresColorOption = CameraOverrideOption.Off; return () => data.requiresColorOption = was; });
            yield return ("sees 600 far", () => { float was = eye.farClipPlane; eye.farClipPlane = 600f; return () => eye.farClipPlane = was; });
        }

        private static IEnumerable<ScriptableRendererFeature> Features(UniversalRenderPipelineAsset urp)
        {
            var renderers = new SerializedObject(urp).FindProperty("m_RendererDataList");
            for (int i = 0; i < renderers.arraySize; i++) if (renderers.GetArrayElementAtIndex(i).objectReferenceValue is ScriptableRendererData d) foreach (ScriptableRendererFeature f in d.rendererFeatures) yield return f;
        }
    }
}
#endif
