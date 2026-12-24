// A note to the developer's agent, written without leaving the game (D-0546). Editor and development builds only: the symbols
// below leave every line of it out of a release build, and DevNotesBuildCheck fails a release build that has it all the same.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Playtest
{
    /// <summary>
    /// F4 (F1 until D-0554: that is the key sheet now): a picture of the frame as it is, then a small window to write a line about it. Enter or Send saves both into .devnotes/ in
    /// the project's folder (STAMP.png and STAMP.json); Esc drops them. While the window is open time stands still and every input
    /// device is off, so nothing in the game hears the typing, and nothing has to know about this window. Knows no game: the game
    /// tells it about itself through <see cref="Describe"/>, <see cref="Player"/> and <see cref="MayPause"/>. Spawns itself.
    /// The agent's side is the /devnotes skill.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class DevNotes : MonoBehaviour
    {
        /// <summary>Adds what the game knows about this moment, as name and value.</summary>
        public static event Action<Action<string, string>> Describe;
        public static Func<Transform> Player;
        /// <summary>False while others play on (online).</summary>
        public static Func<bool> MayPause;
        public static Key Opens = Key.F4;
        public static bool IsOpen { get; private set; }
        /// <summary>Told after a note is saved: its words and its file's name.</summary>
        public static event Action<string, string> Saved;

        [Serializable] private struct Fact { public string name, value; }
        [Serializable]
        private sealed class Record
        {
            public string id, status = "new", note, screenshot, time, project, commit, version, scene, playerPosition, playerTurn, cameraPosition, cameraTurn;
            public float cameraFieldOfView;
            public string screen;
            public Fact[] state;
            public string[] errors;
        }

        private const int KeepErrors = 12;
        private const string Field = "DevNoteText";
        private static readonly List<string> Errors = new List<string>();
        private readonly List<InputDevice> _off = new List<InputDevice>();
        private Record _record;
        private Texture2D _shot;
        private string _text = "", _toast = "";
        private float _toastUntil, _timeScale = 1f, _wakeAt;
        private bool _busy, _focus, _paused, _soundWas, _cursorWas, _waking, _failed;
        private CursorLockMode _lockWas;
        private GUIStyle _back, _title, _write, _button, _small;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { IsOpen = false; Errors.Clear(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("DevNotes"); DontDestroyOnLoad(go); go.AddComponent<DevNotes>();
        }

        private void OnEnable() => Application.logMessageReceived += OnLog;
        private void OnDisable() { Application.logMessageReceived -= OnLog; if (IsOpen) Close(); if (_waking) Wake(); }

        private static void OnLog(string text, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            string[] lines = (stack ?? "").Split('\n'); string from = string.Join("\n", lines, 0, Mathf.Min(6, lines.Length)).Trim();
            Errors.Add($"{DateTime.Now:HH:mm:ss} {type}: {text}" + (from.Length > 0 ? "\n" + from : "")); if (Errors.Count > KeepErrors) Errors.RemoveAt(0);
        }

        private void Update()
        {
            if (_waking && Time.unscaledTime >= _wakeAt) Wake();
            Keyboard k = Keyboard.current;
            if (!IsOpen && !_busy && !_waking && k != null && k[Opens].wasPressedThisFrame) StartCoroutine(Open());
        }

        // after everyone else's Update: the cursor stays free and time stays still whatever else asks for
        private void LateUpdate() { if (!IsOpen) return; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; if (_paused) Time.timeScale = 0f; }

        private IEnumerator Open()
        {
            _busy = true; _toastUntil = 0f;
            yield return new WaitForEndOfFrame();
            _shot = ScreenCapture.CaptureScreenshotAsTexture(); _record = Look();
            _text = ""; _failed = false; _focus = true; _lockWas = Cursor.lockState; _cursorWas = Cursor.visible;
            _paused = MayPause == null || MayPause(); if (_paused) { _timeScale = Time.timeScale; _soundWas = AudioListener.pause; Time.timeScale = 0f; AudioListener.pause = true; }
            // after time stands still, so that a key let go by this does not throw or fire what it was holding
            _off.Clear(); foreach (InputDevice d in InputSystem.devices) if (d.enabled) _off.Add(d);
            foreach (InputDevice d in _off) InputSystem.DisableDevice(d, true);
            IsOpen = true; _busy = false;
        }

        private void Close()
        {
            IsOpen = false; if (_shot != null) Destroy(_shot); _shot = null; _record = null;
            Cursor.lockState = _lockWas; Cursor.visible = _cursorWas; if (_paused) AudioListener.pause = _soundWas;
            // the key that closed this is still down: the game may not hear it, so the devices wait for it to come up
            _waking = true; _wakeAt = Time.unscaledTime + 0.6f;
        }
        private void Wake()
        {
            _waking = false; foreach (InputDevice d in _off) if (d.added) InputSystem.EnableDevice(d); _off.Clear();
            if (_paused && Mathf.Approximately(Time.timeScale, 0f)) Time.timeScale = _timeScale; _paused = false;
        }

        private Record Look()
        {
            DateTime now = DateTime.Now; string id = now.ToString("yyyy-MM-dd_HH-mm-ss"), project = ProjectFolder(); for (int n = 2; File.Exists(Path.Combine(Folder(), id + ".json")); n++) id = now.ToString("yyyy-MM-dd_HH-mm-ss") + "_" + n;
            var facts = new List<Fact>(); void Add(string name, string value) => facts.Add(new Fact { name = name, value = value ?? "" });
            Transform who = null; try { who = Player?.Invoke(); } catch (Exception e) { Add("player", "could not be read: " + e.Message); }
            if (Describe != null) foreach (Delegate one in Describe.GetInvocationList()) try { ((Action<Action<string, string>>)one)(Add); } catch (Exception e) { Add("state", "could not be read: " + e.Message); }
            Camera view = Camera.main;
            return new Record
            {
                id = id, screenshot = id + ".png", time = now.ToString("yyyy-MM-dd HH:mm:ss"), project = Application.productName, version = Application.version, commit = project != null ? Head(project) : "", scene = SceneManager.GetActiveScene().name,
                playerPosition = who != null ? Say(who.position) : "", playerTurn = who != null ? Say(who.eulerAngles) : "", cameraPosition = view != null ? Say(view.transform.position) : "", cameraTurn = view != null ? Say(view.transform.eulerAngles) : "", cameraFieldOfView = view != null ? view.fieldOfView : 0f,
                screen = Screen.width + " x " + Screen.height, state = facts.ToArray(), errors = Errors.ToArray()
            };
        }
        private static string Say(Vector3 v) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00}, {1:0.00}, {2:0.00}", v.x, v.y, v.z);

        private void Send()
        {
            string text = _text.Trim(); if (text.Length == 0) { _focus = true; return; }
            try
            {
                string folder = Folder(), file = Path.Combine(folder, _record.id + ".json"); Directory.CreateDirectory(folder); _record.note = text;
                // the picture first and the note last, under another name until it is whole: whoever finds the note finds all of it
                File.WriteAllBytes(Path.Combine(folder, _record.screenshot), _shot.EncodeToPNG());
                File.WriteAllText(file + ".part", JsonUtility.ToJson(_record, true)); File.Move(file + ".part", file);
                string id = _record.id; Close(); Toast($"Note saved. Waiting for /devnotes: {Waiting()}"); Saved?.Invoke(text, id);
            }
            catch (Exception e) { _failed = true; _toast = "Not saved: " + e.Message; Debug.LogWarning("[DevNotes] " + _toast); }
        }
        private void Toast(string words) { _toast = words; _toastUntil = Time.unscaledTime + 3.5f; }
        private static int Waiting() { int n = 0; foreach (string f in Directory.GetFiles(Folder(), "*.json")) if (File.ReadAllText(f).Contains("\"status\": \"new\"")) n++; return n; }

        // ------------------------------------------------------------------ where
        private static string _project; private static bool _searched;
        /// <summary>The Unity project this runs in: also from a development build inside its Builds folder. Null elsewhere.</summary>
        private static string ProjectFolder()
        {
            if (_searched) return _project; _searched = true;
            for (DirectoryInfo d = Directory.GetParent(Application.dataPath); d != null; d = d.Parent) if (Directory.Exists(Path.Combine(d.FullName, "Assets")) && Directory.Exists(Path.Combine(d.FullName, "ProjectSettings"))) { _project = d.FullName; break; }
            return _project;
        }
        public static string Folder() => Path.Combine(ProjectFolder() ?? Application.persistentDataPath, ".devnotes");
        private static string Head(string project)
        {
            try
            {
                string git = Path.Combine(project, ".git"), head = File.ReadAllText(Path.Combine(git, "HEAD")).Trim(); if (!head.StartsWith("ref: ")) return head;
                string name = head.Substring(5), loose = Path.Combine(git, name); string branch = name.Replace("refs/heads/", "");
                if (File.Exists(loose)) return File.ReadAllText(loose).Trim() + " (" + branch + ")";
                string packed = Path.Combine(git, "packed-refs"); if (File.Exists(packed)) foreach (string line in File.ReadAllLines(packed)) if (line.EndsWith(" " + name)) return line.Split(' ')[0] + " (" + branch + ")";
            }
            catch (Exception) { }
            return "";
        }

        // ------------------------------------------------------------------ the window
        private static Texture2D Plain(Color c) { var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; t.SetPixel(0, 0, c); t.Apply(); return t; }
        private void Styles()
        {
            if (_back != null && _back.normal.background != null) return;
            _back = new GUIStyle(GUI.skin.box) { normal = { background = Plain(new Color(0.07f, 0.08f, 0.11f, 0.96f)) } };
            _title = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, normal = { textColor = new Color(0.72f, 0.77f, 0.84f) } };
            Texture2D paper = Plain(new Color(0.15f, 0.17f, 0.22f, 1f)); var ink = new GUIStyleState { background = paper, textColor = Color.white };
            _write = new GUIStyle(GUI.skin.textArea) { fontSize = 21, wordWrap = true, padding = new RectOffset(10, 10, 8, 8), normal = ink, hover = ink, focused = ink, active = ink };
            var blue = new GUIStyleState { background = Plain(new Color(0.16f, 0.43f, 0.72f, 1f)), textColor = Color.white }; _button = new GUIStyle(GUI.skin.button) { fontSize = 20, normal = blue, hover = new GUIStyleState { background = Plain(new Color(0.22f, 0.53f, 0.85f, 1f)), textColor = Color.white }, active = blue, focused = blue };
        }

        private void OnGUI()
        {
            bool toast = Time.unscaledTime < _toastUntil; if (!IsOpen && !_waking && !toast) return;
            Event e = Event.current;
            if (_waking) { if (e.rawType == EventType.KeyUp || e.rawType == EventType.MouseUp) _wakeAt = Mathf.Min(_wakeAt, Time.unscaledTime + 0.05f); if (e.isKey || e.isMouse) e.Use(); }
            Styles(); GUI.depth = -1000; float k = Mathf.Max(0.5f, Screen.height / 1080f); GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f)); float w = Screen.width / k, h = Screen.height / k;
            if (!IsOpen) { if (toast) { GUI.Box(new Rect(w * 0.5f - 260f, 24f, 520f, 48f), GUIContent.none, _back); GUI.Label(new Rect(w * 0.5f - 240f, 34f, 480f, 30f), _toast, _small); } return; }

            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Escape) { e.Use(); Close(); return; }
                bool enter = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n';
                if (enter && !e.shift) { bool send = e.keyCode != KeyCode.None; e.Use(); if (send) { Send(); return; } }
            }
            const float W = 900f, H = 300f, Pad = 18f, Pic = 330f; var box = new Rect((w - W) * 0.5f, h - H - 60f, W, H); GUI.Box(box, GUIContent.none, _back);
            float high = _shot != null ? Mathf.Min(H - Pad * 2f, Pic * _shot.height / _shot.width) : 0f; if (_shot != null) GUI.DrawTexture(new Rect(box.x + Pad, box.y + Pad, Pic, high), _shot, ScaleMode.ScaleToFit);
            float x = box.x + Pad * 2f + Pic, wide = W - Pic - Pad * 3f; GUI.Label(new Rect(x, box.y + Pad - 4f, wide, 32f), "Note to Claude", _title);
            GUI.SetNextControlName(Field); _text = GUI.TextArea(new Rect(x, box.y + 54f, wide, 150f), _text, 4000, _write); if (_focus) { GUI.FocusControl(Field); if (e.type == EventType.Repaint) _focus = false; }
            GUI.Label(new Rect(x, box.yMax - 66f, wide - 140f, 52f), _failed ? _toast : "Enter sends   Shift+Enter new line   Esc drops it", _small);
            if (GUI.Button(new Rect(x + wide - 120f, box.yMax - 66f, 120f, 46f), "Send", _button)) Send();
        }
    }
}
#endif
