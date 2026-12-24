#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Headless: starts the house in Play for some seconds, collects errors, looks at a few new things, and quits. Nothing is
    /// pressed and nothing is saved. -executeMethod ShiftJam.PlayCheck.Run</summary>
    [InitializeOnLoad]
    public static class PlayCheck
    {
        private const string Key = "ShiftJam.PlayCheck";
        private static readonly HashSet<string> Bad = new HashSet<string>();
        private static bool _done;
        private static float _began = -1f;
        private static float Began() { if (_began < 0f) _began = Time.realtimeSinceStartup; return _began; }
        static PlayCheck() { if (Application.isBatchMode && SessionState.GetBool(Key, false)) { Application.logMessageReceived += Heard; EditorApplication.update += Tick; } }

        public static void Run()
        {
            EditorSceneManager.OpenScene(MiniGameLanding.ScenePath, OpenSceneMode.Single); SessionState.SetBool(Key, true);
            Application.logMessageReceived += Heard; EditorApplication.update += Tick; EditorApplication.EnterPlaymode();
        }

        private static void Heard(string text, string stack, LogType type) { if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) Bad.Add(text.Split('\n')[0] + " @ " + stack.Split('\n').FirstOrDefault(s => s.Contains("ShiftJam")) ); }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) return; EditorApplication.QueuePlayerLoopUpdate(); Time.timeScale = 1f; if (_done) { if (_b != null) { try { Heli(); } catch (System.Exception e) { _b.AppendLine("HELI BROKE " + (e.InnerException ?? e)); _flown = 9; } if (Time.realtimeSinceStartup > _until) End(); } return; } if (Time.frameCount < 120 || Time.realtimeSinceStartup - Began() < 12f) return; _done = true;
            var b = new System.Text.StringBuilder("[PlayCheck]\n");
            try
            {
                foreach (SortGame g in Object.FindObjectsByType<SortGame>(FindObjectsSortMode.None))
                {
                    foreach (Transform d in g.transform.root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Dots")) b.AppendLine($"dots on {d.parent.name}: {d.Cast<Transform>().Take(3).Count(x => x.gameObject.activeSelf)}, y {d.position.y:F1}, seen {d.gameObject.activeInHierarchy}, colour {d.parent.GetComponentInChildren<Renderer>()?.sharedMaterial?.name}");
                    Vector3 at = g.transform.root.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; }).center;
                    var c = new GameObject("eye").AddComponent<Camera>(); c.transform.position = at + new Vector3(9f, 9f, 0f); c.transform.LookAt(at); c.fieldOfView = 60f; c.nearClipPlane = 0.05f; c.farClipPlane = 200f; var lamp = c.gameObject.AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 40f; lamp.intensity = 120f;
                    var rt = new RenderTexture(1100, 700, 24); c.targetTexture = rt; c.Render(); c.Render(); RenderTexture.active = rt; var t = new Texture2D(1100, 700, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1100, 700), 0, 0); t.Apply(); System.IO.File.WriteAllBytes("Logs/minigames/play-belt.png", t.EncodeToPNG()); c.targetTexture = null; Object.Destroy(c.gameObject);
                }
                var hud = ToastHud.Get(); b.AppendLine("toast hud: " + (hud != null));
                if (hud != null) foreach (MethodInfo m in typeof(ToastHud).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Where(m => m.Name.StartsWith("AddCard")))
                {
                    var had = new HashSet<TMPro.TMP_Text>(Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None));
                    m.Invoke(hud, m.GetParameters().Select((p, i) => p.ParameterType == typeof(string) ? "PAINT IT BACK: The monsters stole the colour. Grab a gun and paint the fort back" : p.HasDefaultValue ? p.DefaultValue : p.ParameterType == typeof(float) ? 4f : p.ParameterType == typeof(Color) ? (object)Color.magenta : p.ParameterType.IsValueType ? System.Activator.CreateInstance(p.ParameterType) : null).ToArray());
                    Canvas.ForceUpdateCanvases();
                    foreach (TMPro.TextMeshProUGUI t in Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => !had.Contains(t))) { t.ForceMeshUpdate(); b.AppendLine($"{m.Name}: card {t.rectTransform.rect.size:F0}, words {t.textBounds.size:F0}, lines {t.textInfo.lineCount}, font {t.fontSize:F0}"); }
                }
                // D-0557: shot to pieces, and back; the guns without a player are the code's own business, the shots are real
                FlightSettings fs = FlightSettings.Load();
                foreach (ToyWreck w in Object.FindObjectsByType<ToyWreck>(FindObjectsSortMode.None))
                {
                    var box = w.GetComponentInChildren<BoxCollider>(); Vector3 mid = box.bounds.center; Damageable d = w.GetComponent<Damageable>(); float was = d.Health;
                    bool seen = Physics.Raycast(mid + Vector3.up * 9f, Vector3.down, out RaycastHit h, 12f, ~0, QueryTriggerInteraction.Ignore) && Damageable.Find(h.collider) == d;
                    Projectile shot = Projectile.Fire(w == null ? null : fs.missile, mid + Vector3.up * 9f, Vector3.down, 0f, 0f, fs.missileSize, null, null, fs.missileSpeed, true); b.AppendLine($"{w.name}: health {was}, drawn parts {Parts(w)}, seen from above {seen}, missile away {shot != null}"); Shot.Add(w);
                }
                b.AppendLine("garage zone holds a toy there: " + MiniGameLanding.RoomAt(new Vector3(-50f, -159f, 0f)));
            }
            catch (System.Exception e) { b.AppendLine("CHECK BROKE " + (e.InnerException ?? e)); }
            _b = b; _until = Time.realtimeSinceStartup + 14f; _flown = 0; _next = Time.realtimeSinceStartup + 4f;
        }

        private static readonly List<ToyWreck> Shot = new List<ToyWreck>();
        private static System.Text.StringBuilder _b; private static float _until;
        private static int _flown; private static float _next;
        /// <summary>Sits the player down in the helicopter, fires, crashes it, gets up.</summary>
        private static void Heli()
        {
            var game = Object.FindFirstObjectByType<FlightGame>(); var session = game.GetComponent<MiniGameSession>(); if (Time.realtimeSinceStartup < _next && _flown != 2) return; const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic;
            if (_flown == 0)
            {
                foreach (ToyWreck w in Shot) _b.AppendLine($"{w.name}: broken {w.Broken}, {Parts(w)}");
                var who = GameObject.Find("Player").GetComponent<Interactor>(); _b.AppendLine($"prompt as {who.Shifter.Size}: '{game.PromptFor(who)}', through the lock: {SizeLocks.Check(game, who).PromptFor(who)}"); foreach (TitleMenu m in Object.FindObjectsByType<TitleMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) m.enabled = false;
                typeof(TitleMenu).GetProperty("IsOpen", BindingFlags.Static | BindingFlags.Public)?.GetSetMethod(true)?.Invoke(null, new object[] { false }); who.GetComponent<PlayerInput>().enabled = true; who.enabled = true;
                _b.AppendLine($"may sit: {session.CanBegin(who)} (title {TitleMenu.IsOpen}, opening {Opening.Playing}, mode {GameMode.Current})"); game.Interact(who); _flown = 1; _next = Time.realtimeSinceStartup + 2f; return;
            }
            if (_flown == 1) { _b.AppendLine($"sitting: {session.Active}"); if (!session.Active) { _flown = 9; return; } _flown = 2; _next = Time.realtimeSinceStartup + 2f; return; }
            if (_flown == 2)
            {
                typeof(FlightGame).GetMethod("Guns", Own).Invoke(game, new object[] { new MiniGameInput { FireHeld = true, Alt = true } }); if (Time.realtimeSinceStartup < _next) return;
                _b.AppendLine($"in the air: {Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).Count(p => p.Flying)} shots, {FoamDart.StuckNow} darts stuck"); typeof(FlightGame).GetMethod("Crash", Own).Invoke(game, null); _flown = 3; _next = Time.realtimeSinceStartup + 3f; return;
            }
            if (_flown == 3) { var wreck = game.transform.root.GetComponentInChildren<ToyWreck>(true); _b.AppendLine($"after the crash: body there {wreck.gameObject.activeInHierarchy}, sitting {session.Active}, {Parts(wreck)}"); session.End(true); _flown = 4; _next = Time.realtimeSinceStartup + 1f; return; }
            if (_flown == 4) { _b.AppendLine("got up: " + !session.Active); _flown = 9; }
        }
        private static string Parts(ToyWreck w) { var all = w.GetComponentsInChildren<Renderer>(true); return $"{all.Length} parts, {all.Count(r => r.enabled)} enabled, {all.Count(r => r.forceRenderingOff)} forced off, {all.Count(r => r.gameObject.activeInHierarchy)} active"; }
        private static void End()
        {
            System.Text.StringBuilder b = _b; _b = null; foreach (ToyWreck w in Shot) b.AppendLine($"{w.name}: broken {w.Broken}, health {w.GetComponent<Damageable>().Health:F0}, {Parts(w)}");
            foreach (ToyWreck w in Shot) { w.Playing(true); w.Playing(false); b.AppendLine($"{w.name}: whole again, {Parts(w)}, health {w.GetComponent<Damageable>().Health}"); }
            b.AppendLine($"{Bad.Count} different errors in {Time.frameCount} frames, time scale {Time.timeScale}"); foreach (string s in Bad.Take(25)) b.AppendLine("ERR " + s);
            Debug.Log(b.ToString()); SessionState.SetBool(Key, false); EditorApplication.Exit(0);
        }
    }
}
#endif
