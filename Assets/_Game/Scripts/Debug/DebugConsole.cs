using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Playtest tools, on screen. F4 = a note to Claude (DevNotes), F3 = the readout (speed, size, ground, last drop, what E would do); ` (backquote) = the
    /// console (log tail + commands). Hotkeys: F5 respawn, F6 fly, F7 god (no fall rule), F8 toy/kid, PgUp/PgDn previous
    /// /next checkpoint, F12 mark (a numbered note + a still in the play log, see PlayLog). Spawns itself in the editor and in development
    /// builds, and in a web test build (SHIFTJAM_WEB_TEST, WebBuild -webTest, D-0398); nothing to place in a scene. Type "help" in the console.
    /// </summary>
    public sealed class DebugConsole : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
#if !SHIFTJAM_WEB_TEST
            if (!Application.isEditor && !Debug.isDebugBuild) return;
#endif
            if (FindFirstObjectByType<DebugConsole>() != null) return;
            var go = new GameObject("DebugConsole"); DontDestroyOnLoad(go); go.AddComponent<DebugConsole>();
        }

        private struct Line { public string text; public LogType type; }
        private readonly List<Line> _log = new List<Line>();
        private readonly List<string> _history = new List<string>();
        private int _historyAt = -1;
        private string _input = "";
        private bool _hud = true, _open, _fly, _god;
        private Vector2 _scroll;
        private float _dt = 1f / 60f, _worst, _worstNow, _worstClock, _lastDrop = -1f, _godKeep = 12f;
        private List<Checkpoint> _cpHud; private float _cpHudNext;
        private string _lastDropRoom = "";
        private CursorLockMode _cursorKeep; private bool _cursorVisibleKeep;
        private GUIStyle _box, _mono, _monoSmall;

        private GameObject _player; private PlayerMotor _motor; private Shifter _shifter; private Interactor _interactor;
        private Respawn _respawn; private CharacterController _cc; private PlayerInput _input2; private int _cpIndex = -1;

        private static string DocsDir => Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs")) : Application.persistentDataPath;

        private void OnEnable() { Application.logMessageReceived += OnLog; }
        private void OnDisable() { Application.logMessageReceived -= OnLog; }

        private void OnLog(string text, string stack, LogType type)
        {
            _log.Add(new Line { text = text.Split('\n')[0], type = type });
            if (_log.Count > 300) _log.RemoveRange(0, _log.Count - 300);
            _scroll.y = float.MaxValue;
        }
        private void Say(string s) => _log.Add(new Line { text = "> " + s, type = LogType.Log });

        private bool Bind()
        {
            if (_player != null) return true;
            _player = GameObject.Find("Player"); if (_player == null) return false;
            _motor = _player.GetComponent<PlayerMotor>(); _shifter = _player.GetComponent<Shifter>(); _interactor = _player.GetComponent<Interactor>();
            _respawn = _player.GetComponent<Respawn>(); _cc = _player.GetComponent<CharacterController>(); _input2 = _player.GetComponent<PlayerInput>();
            _motor.Landed += OnLanded; _fly = false;
            return true;
        }

        private void OnLanded(float fallSpeed)
        {
            float g = 25f; var s = MotorSettings(); if (s != null) g = s.gravity;
            _lastDrop = fallSpeed * fallSpeed / (2f * g);
            _lastDropRoom = Room();
        }

        private void Update()
        {
            if (PauseMenu.FoldoutOwnsInput) return;
            // Smooth the frame time, not 1/frame time: the mean of 1/dt reads high when frames are uneven (D-0398).
            float dt = Time.unscaledDeltaTime;
            _dt = Mathf.Lerp(_dt, dt, 0.05f);
            _worstNow = Mathf.Max(_worstNow, dt); _worstClock += dt;
            if (_worstClock >= 1f) { _worst = _worstNow; _worstNow = 0f; _worstClock = 0f; }   // the slowest frame of the last second
            var k = Keyboard.current; if (k == null) return;
            if (k.backquoteKey.wasPressedThisFrame) SetOpen(!_open);
            if (_open) return;
            if (k.f3Key.wasPressedThisFrame) _hud = !_hud;
            if (!Bind()) return;
            if (k.f5Key.wasPressedThisFrame) Run("respawn");
            if (k.f6Key.wasPressedThisFrame) Run("fly");
            if (k.f7Key.wasPressedThisFrame) Run("god");
            if (k.f8Key.wasPressedThisFrame) Run("shift");
            if (k.f9Key.wasPressedThisFrame) Run("shots");
            if (k.pageDownKey.wasPressedThisFrame) Run("next");
            if (k.pageUpKey.wasPressedThisFrame) Run("prev");
            if (k.f12Key.wasPressedThisFrame) Run("mark");
            if (k.f2Key.wasPressedThisFrame) Run("core");
            if (_fly && GameMode.Current == GameMode.Mode.Play) Fly(k);   // Build Mode's WASD is its camera's
        }

        private void Fly(Keyboard k)
        {
            float s = (_shifter != null ? _shifter.Scale : 1f) * (k.leftShiftKey.isPressed ? 40f : 12f) * Time.unscaledDeltaTime;
            Camera view = PlayerSlot.ViewFor(_player.transform);   // the player's own view (D-0276)
            var cam = view != null ? view.transform : _player.transform;
            Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized, r = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized, d = Vector3.zero;
            if (k.wKey.isPressed) d += f; if (k.sKey.isPressed) d -= f; if (k.dKey.isPressed) d += r; if (k.aKey.isPressed) d -= r;
            if (k.spaceKey.isPressed) d += Vector3.up; if (k.leftCtrlKey.isPressed || k.cKey.isPressed) d -= Vector3.up;
            _player.transform.position += d.normalized * s;
            if (d.sqrMagnitude > 0.01f && new Vector3(d.x, 0, d.z).sqrMagnitude > 0.01f) _player.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.z));
        }

        /// <summary>True while the console is open and typing: other key readers (Build Mode, the garage) stand back.</summary>
        public static bool IsOpen { get; private set; }

        private void SetOpen(bool open)
        {
            _open = open;
            IsOpen = open;
            if (_input2 != null) _input2.enabled = !open;
            if (open) { _cursorKeep = Cursor.lockState; _cursorVisibleKeep = Cursor.visible; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else { Cursor.lockState = _cursorKeep; Cursor.visible = _cursorVisibleKeep; }
        }

        // ------------------------------------------------------------------ commands
        private void Run(string line)
        {
            line = line.Trim(); if (line.Length == 0) return;
            string[] a = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string cmd = a[0].ToLowerInvariant();
            if (cmd != "help" && cmd != "clear" && !Bind()) { Say("no Player in the scene"); return; }
            try
            {
                switch (cmd)
                {
                    case "help":
                        Say("tp <part of a place's name, as on the buttons> | tp outside | tp list | tp <n> | tp <object> | tp <x> <y> <z>   next / prev (PgDn/PgUp): checkpoints in order");
                        Say("game (the next mini game) | game prev | game list | game <n> | game <part of its name>: stand at a mini game, at your size now");
                        Say("toy | kid | shift (F8)   fly (F6, WASD + Space/Ctrl, Shift fast)   god (F7: no fall rule)   respawn (F5)   reload");
                        Say("shots (F9): flips between foam darts (fly, fall, stick) and instant shots (land at once on what is under the dot)");
                        Say("time <scale>   tune <MovementSettings field> [value] (no value = read; edits the ASSET in the editor)");
                        Say("feel | feel old | feel new: flips the movement between the jam build's and the new one (nothing is saved; new at every start)");
                        Say("set <object> <Component> <field> <value>   get <object> <Component> <field>   (live, any serialized field)");
                        Say("reveal (replays the playroom reveal from wherever you stand)");
                        Say("core (F2): calls the Pocket Core, a shift core you can use anywhere, a step in front of you");
                        Say("CODES (never written to your save, gone at the next start; buttons above this line):");
                        Say("  unlock: every door, gate and hatch stands open   relock: every one shut, also what your save has opened   locks: back to what your save has earned");
                        Say("  devices: every tool that moves you (hook, paper plane, spring shoes, jetpack), a full shift charge, the house map   (warps: also raises the map's flags, that one IS kept)");
                        Say("all: the hook, the paper plane, the spring shoes and the jetpack at once");
                        Say("chest <hook|plane|springs|jetpack|shiftbox>: a treasure chest in front of you, to try the get scene (never saved)");
                        Say("glider: gives (or takes back) the paper-plane glider; as a toy, Jump in the air opens it");
                        Say("hook: gives (or takes back) the grappling hook; as a toy, Q in the air fires it");
                        Say("skates: gives (or takes back) the skates");
                        Say("springs: gives (or takes back) the spring shoes; as a toy, Jump again in the air");
                        Say("workshop (load the Workshop sandbox) | course (back to the course scene)");
                        Say("save (here, active slot) | save clear (empties the active slot)");
                        Say("bedroom reset: the slot forgets the bedroom's lights and star lamp; dark room, lamp asleep, the monsters back whole (D-0228)");
                        Say("note <text> -> docs/PLAYTEST_NOTES.md with room, size, position   mark (F12) = numbered note + still in the play log (Playtests/)   shot   clear");
                        break;
                    case "clear": _log.Clear(); break;
                    case "toy": _shifter.ShiftTo(ShiftSize.Toy); Say("toy"); break;
                    case "kid": _shifter.ShiftTo(ShiftSize.Kid); Say("kid"); break;
                    case "shift": _shifter.Toggle(); Say("shift -> " + (_shifter.Size == ShiftSize.Toy ? "kid" : "toy")); break;
                    case "respawn": _respawn.Reset(); Say("respawn"); break;
                    case "reload": Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); break;
                    case "time":
                        if (a.Length > 1) Time.timeScale = Mathf.Clamp(float.Parse(a[1]), 0f, 4f);
                        Say("time scale " + Time.timeScale); break;
                    case "fly":
                        // only on foot in play: Build Mode, first person and the car seats own the motor and capsule
                        // while they are on, and switching them back on under those fights them (D-0030)
                        if (GameMode.Current != GameMode.Mode.Play) { Say("fly: back to play first (F3 / V off)"); break; }
                        if (!_fly && (!_motor.enabled || !_cc.enabled)) { Say("fly: not while driving or waking up"); break; }
                        _fly = !_fly; _motor.enabled = !_fly; _cc.enabled = !_fly;
                        if (!_fly) _motor.Warp(_player.transform.position, _player.transform.rotation);
                        Say("fly " + (_fly ? "ON" : "off")); break;
                    case "god":
                        _god = !_god;
                        var f = typeof(Respawn).GetField("fatalFallHeight", BindingFlags.NonPublic | BindingFlags.Instance);
                        if (_god) { _godKeep = (float)f.GetValue(_respawn); f.SetValue(_respawn, 0f); } else f.SetValue(_respawn, _godKeep);
                        Say("god " + (_god ? "ON (no fall rule)" : "off")); break;
                    case "shots":
                    {
                        // D-0172, D-0176: try both kinds of shot anywhere (a scene's own ShotRules sets it again when it loads).
                        bool now = ShotRules.Flip();
                        string what = now ? "Shots: HIT SCAN (decided at the click; the dart flies to what was under the dot)" : "Shots: FOAM DARTS (fly, fall and stick)";
                        Say(what); Toasts.Show(what);
                        Playtest.PlayLog.Tell(what);   // so a play's log shows which kind its shots were
                        break;
                    }
                    case "next": case "prev": StepCheckpoint(cmd == "next" ? 1 : -1); break;
                    case "tp": Teleport(a); break;
                    case "outside": Teleport(new[] { "tp", "outside" }); break;
                    case "tune": Tune(a); break;
                    case "game": case "games": ToGame(a); break;   // D-0446
                    case "warps":   // D-0393: raise every warp flag in this scene, to try the map's travel without the walk
                        Say("warp flags raised: " + WarpPoint.RaiseAll() + " (of " + WarpPoint.All.Count + " here)");
                        break;
                    case "rooms":   // D-0394: every map room of the open scene counts as visited (their boxes open on the map)
                        foreach (MapRoom room in MapRoom.All) room.MarkVisited();
                        Say("map rooms visited: " + MapRoom.All.Count);
                        break;
                    case "feel":   // D-0391: the jam build's movement against the new one, in the same play
                        MovementSettings.JamFeel = a.Length >= 2 ? a[1] == "old" || a[1] == "jam" : !MovementSettings.JamFeel;
                        Say(MovementSettings.JamFeel ? "feel: OLD (the jam build: walk 7, sprint 11, slow fall, long worn-out wait)" : "feel: NEW (quicker fall, more air steering, faster walk and sprint, shorter worn-out wait)");
                        break;
                    case "set": case "get": SetGet(a, cmd == "set"); break;
                    case "note": Note(line.Substring(4).Trim()); break;
                    case "mark":
                        // the still goes beside the play's record when one is being kept, named after the note's number
                        Note("mark");
                        if (Playtest.PlayLog.On) Say("still " + System.IO.Path.GetFileName(Playtest.PlayLog.Still())); else Shot();
                        break;
                    case "core": Say(PocketCore.Summon()); break;
                    case "glider":
                    {
                        var g = _player.GetComponent<Glider>();
                        if (g == null) { Say("no glider on the player"); break; }
                        g.SetOwned(!g.Owned);
                        Say(g.Owned ? "glider ON (as a toy, Jump in the air)" : "glider off");
                        break;
                    }
                    case "hook":
                    {
                        var h = _player.GetComponent<Grapple>();
                        if (h == null) { Say("no grappling hook on the player"); break; }
                        h.SetOwned(!h.Owned);
                        Say(h.Owned ? "hook ON (as a toy, Q in the air)" : "hook off");
                        break;
                    }
                    case "springs":
                    {
                        var shoes = _player.GetComponent<SpringShoes>();
                        if (shoes == null) { Say("no spring shoes on the player"); break; }
                        shoes.SetOwned(!shoes.Owned);
                        Say(shoes.Owned ? "spring shoes ON (as a toy, Jump again in the air)" : "spring shoes off");
                        break;
                    }
                    case "skates":
                    {
                        var skates = _player.GetComponent<Skates>(); if (skates == null) { Say("no skates on the player"); break; } skates.SetOwned(!skates.Owned); Say(skates.Owned ? "skates ON (jump on a rail)" : "skates off: no rail holds you"); break;
                    }
                    case "unlock": Locks(LockCode.Mode.Open, "unlock: every door, gate and hatch stands open"); break;   // D-0643
                    case "relock": Locks(LockCode.Mode.Shut, "relock: everything is shut. Doors open by hand again; gates stay shut until \"unlock\" or \"locks\""); break;
                    case "locks": Locks(LockCode.Mode.Earned, "locks: back to what your save has earned"); break;
                    case "all": case "devices":
                    {
                        var g = _player.GetComponent<Glider>(); if (g != null) g.SetOwned(true);
                        var h = _player.GetComponent<Grapple>(); if (h != null) h.SetOwned(true);
                        var shoes = _player.GetComponent<SpringShoes>(); if (shoes != null) shoes.SetOwned(true); var skates = _player.GetComponent<Skates>(); if (skates != null) skates.SetOwned(true);
                        var pack = _player.GetComponent<Jetpack>(); if (pack != null) pack.SetOwned(true);
                        if (cmd == "devices")
                        {
                            HouseMapState.Lend(); if (_player.TryGetComponent(out ShiftCharge charge)) charge.SetCharges(charge.Max);
                            Playtest.PlayLog.Tell("code: devices"); Toasts.Show("All travel tools. As a toy: Q hook, Jump in the air plane or shoes, B jetpack");
                        }
                        Say("all tools ON: hook (Q in the air), paper plane and spring shoes (Jump again in the air), jetpack (B puts it on in the plane's place, and off). F2 = a shift core anywhere");
                        break;
                    }
                    case "chest": Chest(a); break;
                    case "shot": Shot(); break;
                    case "workshop": Time.timeScale = 1f; SceneManager.LoadScene(TitleMenu.WorkshopScene); break;
                    case "raceway": Time.timeScale = 1f; SceneManager.LoadScene(TitleMenu.RacewayScene); break;
                    case "course": Time.timeScale = 1f; SceneManager.LoadScene("Greybox"); break;
                    case "reveal": { var rv = FindFirstObjectByType<RoomReveal>(); if (rv != null) { rv.Play(true); Say("reveal"); } else Say("no reveal in the scene"); break; }
                    case "save":
                        if (a.Length > 1 && a[1] == "clear") { SaveGame.Clear(SaveGame.Slot); Say("slot " + (SaveGame.Slot + 1) + " cleared"); }
                        else { SaveGame.Save(_player.transform.position, _player.transform.eulerAngles.y, _shifter.Size, Room()); Say("saved to slot " + (SaveGame.Slot + 1)); }
                        break;
                    case "bedroom":
                        if (a.Length > 1 && a[1].ToLowerInvariant() == "reset") Say(BedroomReset.Run());
                        else Say("bedroom reset: the slot forgets the bedroom's lights and star lamp; dark room, lamp asleep, the monsters back whole");
                        break;
                    default: Say("unknown: " + cmd + " (help)"); break;
                }
            }
            catch (Exception e) { Say("error: " + e.Message); }
        }

        /// <summary>D-0643: the lock codes, said in the console, on screen and in the play log.</summary>
        private void Locks(LockCode.Mode mode, string words) { LockCode.Set(mode); Say(words); Toasts.Show(words); Playtest.PlayLog.Tell("code: " + words); }

        /// <summary>The quality level and render pipeline asset in use (D-0398: the web build had been assumed to run PC).</summary>
        private static string Gfx()
        {
            string[] names = QualitySettings.names; int level = QualitySettings.GetQualityLevel();
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            return (level >= 0 && level < names.Length ? names[level] : "#" + level) + " / " + (pipeline != null ? pipeline.name : "built-in");
        }

        private List<Checkpoint> Checkpoints() => FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .OrderBy(c => PathOf(c.transform)).ToList();
        private static string PathOf(Transform t) { string p = t.name; while (t.parent != null) { t = t.parent; p = t.name + "/" + p; } return p; }

        private void StepCheckpoint(int step)
        {
            var cps = Checkpoints(); if (cps.Count == 0) { Say("no checkpoints"); return; }
            _cpIndex = ((_cpIndex + step) % cps.Count + cps.Count) % cps.Count;
            Go(cps[_cpIndex].transform.position, cps[_cpIndex].transform.rotation, _cpIndex + " " + cps[_cpIndex].name + " (" + cps[_cpIndex].transform.parent.name + ")");
        }

        /// <summary>D-0574: the places on the console's buttons: every warp flag of the scene, raised or not (nothing is saved), and the
        /// cores' checkpoints where no flag stands.</summary>
        private List<(string name, Vector3 at, Quaternion facing)> Places()
        {
            var list = new List<(string name, Vector3 at, Quaternion facing)>();
            foreach (WarpPoint w in WarpPoint.All.OrderBy(w => w.Order)) list.Add((w.Title, w.ArrivePosition, w.ArriveFacing));
            foreach (Checkpoint c in Checkpoints())
            {
                string home = c.transform.parent != null ? c.transform.parent.name : "";
                if (!c.name.StartsWith("CP_") || (home != "Cores" && !home.StartsWith("Lantern "))) continue;
                string name = c.name.Substring(3).Replace("ToolRoom", "Tool Room");
                if (!list.Any(p => p.name.Equals(name, StringComparison.OrdinalIgnoreCase))) list.Add((name, c.transform.position, c.transform.rotation));
            }
            return list;
        }

        private void Teleport(string[] a)
        {
            if (a.Length < 2 || a[1] == "list")
            {
                var cps = Checkpoints(); for (int i = 0; i < cps.Count; i++) Say(i + "  " + cps[i].transform.parent.name + "/" + cps[i].name + "  " + cps[i].transform.position.ToString("0"));
                return;
            }
            if (a.Length >= 4) { Go(new Vector3(float.Parse(a[1]), float.Parse(a[2]), float.Parse(a[3])), _player.transform.rotation, "xyz"); return; }
            if (int.TryParse(a[1], out int n)) { var cps = Checkpoints(); _cpIndex = Mathf.Clamp(n, 0, cps.Count - 1); Go(cps[_cpIndex].transform.position, cps[_cpIndex].transform.rotation, cps[_cpIndex].name); return; }
            string asked = string.Join(" ", a.Skip(1)); if (asked == "outside" || asked == "garden" || asked == "yard") asked = "Backyard";
            foreach (var place in Places()) if (place.name.IndexOf(asked, StringComparison.OrdinalIgnoreCase) >= 0) { Go(place.at, place.facing, place.name); return; }
            var go = GameObject.Find(a[1]) ?? FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name.Equals(a[1], StringComparison.OrdinalIgnoreCase))?.gameObject;
            if (go == null) { Say("nothing named " + a[1]); return; }
            var rs = go.GetComponentsInChildren<Renderer>(); Vector3 p = go.transform.position;
            if (rs.Length > 0) { Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); p = new Vector3(b.center.x, b.max.y + 0.5f, b.center.z); }
            Go(p, _player.transform.rotation, go.name);
        }

        private TreasureChest _chest;
        /// <summary>A try-out treasure chest two steps ahead, holding the item of that name in Resources/Treasure.</summary>
        private void Chest(string[] a)
        {
            var item = a.Length > 1 ? Resources.Load<TreasureItem>(TreasureItem.Folder + "/" + a[1].ToLowerInvariant()) : null;
            if (item == null) { Say("chest <" + string.Join("|", Resources.LoadAll<TreasureItem>(TreasureItem.Folder).Select(i => i.name)) + ">"); return; }
            if (_shifter.Size != ShiftSize.Toy) { Say("chest: shrink to toy size first (F8)"); return; }
            if (_chest != null) Destroy(_chest.gameObject);
            float unit = _cc.bounds.size.y;
            Vector3 ahead = Vector3.ProjectOnPlane(_player.transform.forward, Vector3.up).normalized;
            Vector3 at = _player.transform.position + ahead * 1.8f * unit;
            if (Physics.Raycast(at + Vector3.up * unit, Vector3.down, out RaycastHit ground, 3f * unit, ~0, QueryTriggerInteraction.Ignore)) at = ground.point;
            _chest = TreasureChest.Preview(item, unit, at, -ahead);
            Say("a " + item.name + " chest ahead: close this (`) and press E");
        }

        private int _gameIndex = -1;
        /// <summary>D-0446: stands the player at a mini game, facing it, where E reaches it.</summary>
        private void ToGame(string[] a)
        {
            var games = GameStops.All(); if (games.Count == 0) { Say("no mini games in this scene"); return; }
            string what = a.Length < 2 ? "next" : string.Join(" ", a.Skip(1)).ToLowerInvariant();
            if (what == "list") { for (int i = 0; i < games.Count; i++) Say(i + "  " + GameStops.Name(games[i])); return; }
            int at;
            if (what == "next" || what == "prev") at = _gameIndex < 0 && what == "prev" ? games.Count - 1 : _gameIndex + (what == "next" ? 1 : -1);
            else if (!int.TryParse(what, out at)) at = games.FindIndex(g => GameStops.Name(g).ToLowerInvariant().Contains(what));
            if (at < 0 && what != "prev") { Say("no mini game called " + what + " (game list)"); return; }
            _gameIndex = (at % games.Count + games.Count) % games.Count; Component game = games[_gameIndex];
            string name = _gameIndex + " " + GameStops.Name(game);
            if (!GameStops.Stand(game, _shifter.Size, _shifter.Scale, _player.transform, out Vector3 p, out Quaternion r)) { Say(name + ": no room to stand there at this size (F8 changes it)"); return; }
            Go(p, r, name);
            IInteractable use = game.GetComponent<IInteractable>();
            if (use != null && string.IsNullOrEmpty(use.PromptFor(_interactor))) Say("it has nothing for this size (F8 changes it), or it is switched off");
        }

        /// <summary>The body as it is now fits there (loose things do not count).</summary>
        private bool FitsAt(Vector3 feet)
        {
            float s = _shifter.Scale, r = _cc.radius * s; Vector3 low = feet + Vector3.up * (r + _cc.stepOffset * s), high = feet + Vector3.up * Mathf.Max(r + _cc.stepOffset * s, _cc.height * s - r);
            foreach (Collider c in Physics.OverlapCapsule(low, high, r * 0.8f, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(_player.transform) && (c.attachedRigidbody == null || c.attachedRigidbody.isKinematic)) return false;
            return true;
        }

        /// <summary>Too big for the place: he shrinks where he stands and goes there after that (his note 2026-12-29: life size, he was put into the hallway and pushed out on the roof).</summary>
        private System.Collections.IEnumerator GoSmall(Vector3 p, Quaternion r, string what)
        {
            _shifter.ShiftTo(ShiftSize.Toy); while (_shifter.Shifting) yield return null;
            if (_shifter.Size == ShiftSize.Toy) Go(p, r, what); else Say("tp " + what + ": he cannot shrink here, and is too big for it");
        }

        private void Go(Vector3 p, Quaternion r, string what)
        {
            if (!_fly && _shifter.Size == ShiftSize.Kid && !FitsAt(p + Vector3.up * 0.2f)) { Say("tp " + what + ": too small for life size, he shrinks first (close this: `)"); StartCoroutine(GoSmall(p, r, what)); return; }
            if (_fly) _player.transform.SetPositionAndRotation(p, r); else _motor.Warp(p + Vector3.up * 0.2f, r);
            Say("tp " + what + " " + p.ToString("0.0"));
        }

        private MovementSettings MotorSettings() => _motor == null ? null : typeof(PlayerMotor).GetField("settings", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(_motor) as MovementSettings;

        private void Tune(string[] a)
        {
            var s = MotorSettings(); if (s == null) { Say("no settings"); return; }
            if (a.Length < 2) { foreach (var fi in typeof(MovementSettings).GetFields()) Say(fi.Name + " = " + fi.GetValue(s)); return; }
            var field = typeof(MovementSettings).GetField(a[1]); if (field == null) { Say("no field " + a[1]); return; }
            if (a.Length >= 3) field.SetValue(s, field.FieldType == typeof(bool) ? (object)(a[2] == "1" || a[2] == "on" || a[2] == "true") : field.FieldType == typeof(int) ? int.Parse(a[2]) : float.Parse(a[2]));
            Say(a[1] + " = " + field.GetValue(s));
        }

        private void SetGet(string[] a, bool set)
        {
            if (a.Length < 4 || (set && a.Length < 5)) { Say("set <object> <Component> <field> <value>"); return; }
            var go = GameObject.Find(a[1]) ?? FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == a[1])?.gameObject;
            if (go == null) { Say("nothing named " + a[1]); return; }
            var comp = go.GetComponents<Component>().FirstOrDefault(c => c.GetType().Name.Equals(a[2], StringComparison.OrdinalIgnoreCase));
            if (comp == null) { Say(a[1] + " has no " + a[2]); return; }
            FieldInfo fi = null; for (var t = comp.GetType(); t != null && fi == null; t = t.BaseType) fi = t.GetField(a[3], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (fi == null) { Say("no field " + a[3]); return; }
            if (set)
            {
                object v = fi.FieldType == typeof(float) ? float.Parse(a[4]) : fi.FieldType == typeof(int) ? int.Parse(a[4]) : fi.FieldType == typeof(bool) ? (object)bool.Parse(a[4]) : a[4];
                fi.SetValue(comp, v);
            }
            Say(a[1] + "." + a[2] + "." + a[3] + " = " + fi.GetValue(comp));
        }

        private string Room()
        {
            if (_player == null) return "";
            if (Physics.Raycast(_player.transform.position + Vector3.up * 0.5f * Scale, Vector3.down, out var hit, 5f * Scale, ~0, QueryTriggerInteraction.Ignore))
                for (var t = hit.collider.transform; t != null; t = t.parent) if (t.name.Length > 2 && (t.name[0] == 'R' && char.IsDigit(t.name[1]) || t.name == "Bedroom" || t.name == "ToyBox")) return t.name;
            return "?";
        }
        private float Scale => _shifter != null ? _shifter.Scale : 1f;

        private Animator _anim;

        private void Note(string text)
        {
            Directory.CreateDirectory(DocsDir);
            string file = System.IO.Path.Combine(DocsDir, "PLAYTEST_NOTES.md");
            string line = $"- {DateTime.Now:MM-dd HH:mm:ss} [{Room()}] {(_shifter != null ? _shifter.Size.ToString() : "?")} at {_player.transform.position:0.0}: {text}   ({Footing()})";
            File.AppendAllText(file, line + Environment.NewLine);
            // the same note goes into this play's record (the play log), numbered, so his words afterwards find their moment
            int number = Playtest.PlayLog.Note($"[{Room()}] {(_shifter != null ? _shifter.Size.ToString() : "?")}: {text}");
            Say("noted" + (number > 0 ? " #" + number : "") + ": " + text);
        }

        /// <summary>How the body sits on what is under it, in the player's own units (so toy and kid read alike): "sunk" is
        /// how far the root (capsule bottom) is below the surface straight under the centre; each foot's gap is its toe height
        /// over the surface under that foot (negative = in it). For the "feet sink into cardboard / foam mats" report.</summary>
        private string Footing()
        {
            if (_player == null) return "";
            float sc = Scale; Vector3 root = _player.transform.position;
            string centre = "-";
            if (Physics.Raycast(root + Vector3.up * 0.6f * sc, Vector3.down, out var h, 2f * sc, ~0, QueryTriggerInteraction.Ignore))
                centre = $"{(h.point.y - root.y) / sc:+0.00;-0.00}";
            if (_anim == null) _anim = _player.GetComponentInChildren<Animator>();
            string Foot(HumanBodyBones bone)
            {
                var t = _anim != null && _anim.isHuman ? _anim.GetBoneTransform(bone) : null; if (t == null) return "-";
                return Physics.Raycast(t.position + Vector3.up * 0.6f * sc, Vector3.down, out var fh, 2f * sc, ~0, QueryTriggerInteraction.Ignore)
                    ? $"{(t.position.y - fh.point.y) / sc:+0.00;-0.00} on {fh.collider.name}" : "-";
            }
            return $"sunk {centre}   toe L {Foot(HumanBodyBones.LeftToes)}  R {Foot(HumanBodyBones.RightToes)}";
        }

        private void Shot()
        {
            string dir = System.IO.Path.Combine(DocsDir, "stills"); Directory.CreateDirectory(dir);
            string file = System.IO.Path.Combine(dir, $"play_{DateTime.Now:MMdd_HHmmss}.png");
            ScreenCapture.CaptureScreenshot(file); Say("shot " + System.IO.Path.GetFileName(file));
        }

        // ------------------------------------------------------------------ drawing
        private void Styles()
        {
            if (_box != null) return;
            var bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.62f)); bg.Apply();
            _box = new GUIStyle(GUI.skin.box) { normal = { background = bg }, alignment = TextAnchor.UpperLeft, padding = new RectOffset(8, 8, 6, 6) };
            _mono = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, normal = { textColor = Color.white } };
            _monoSmall = new GUIStyle(_mono) { fontSize = 13 };
        }

        private void OnGUI()
        {
            if (PauseMenu.FoldoutOwnsInput) return;
            Styles();
            // Repaint only: OnGUI runs once per GUI event, and the readout's searches and raycasts need not (D-0398).
            if (_hud && Event.current.type == EventType.Repaint && Bind() && GameMode.Current != GameMode.Mode.Build) DrawHud();   // Build Mode has its own toolbar and status line there
            if (_open) DrawConsole();
        }

        private void DrawHud()
        {
            Vector3 v = _motor.Velocity; float sc = Scale;
            float planar = new Vector3(v.x, 0, v.z).magnitude / sc, vert = v.y / sc;
            string ground = "-"; float slope = 0f;
            if (Physics.Raycast(_player.transform.position + Vector3.up * 0.5f * sc, Vector3.down, out var hit, 3f * sc, ~0, QueryTriggerInteraction.Ignore))
            { slope = Vector3.Angle(hit.normal, Vector3.up); ground = hit.collider.name; }
            float fatal = 12f; var f = typeof(Respawn).GetField("fatalFallHeight", BindingFlags.NonPublic | BindingFlags.Instance); if (f != null) fatal = _god ? _godKeep : (float)f.GetValue(_respawn);
            string drop = _lastDrop < 0 ? "-" : $"{_lastDrop:0.0} / {fatal:0}" + (_lastDrop >= fatal && !_god && _shifter.Size == ShiftSize.Toy ? " <color=#ff6666>RESPAWN</color>" : "");
            string target = _interactor != null && _interactor.Target != null ? (_interactor.Target is Component thing ? thing.name : _interactor.Target.GetType().Name) + ": \"" + _interactor.Target.PromptFor(_interactor) + "\"" : "-";
            if (_cpHud == null || Time.unscaledTime >= _cpHudNext) { _cpHud = Checkpoints(); _cpHudNext = Time.unscaledTime + 1f; }   // one scene search a second
            var cps = _cpHud; int claimed = cps.Count(c => c != null && c.Claimed);
            string flags = (_fly ? "<color=#7fd4ff>FLY</color> " : "") + (_god ? "<color=#ffd27f>GOD</color> " : "") + (Time.timeScale != 1f ? $"<color=#ff9f7f>x{Time.timeScale:0.##}</color>" : "");
            string text =
                $"<b>{1f / Mathf.Max(0.0001f, _dt):0} fps</b> {_dt * 1000f:0.0} ms (worst {_worst * 1000f:0})   {Room()}   <b>{_shifter.Size}</b> (scale {sc:0.##})  {flags}\n" +
                $"pos {_player.transform.position:0.0}   quality {Gfx()}\n" +
                $"speed {planar:0.0} u/s   vertical {vert:0.0}   {(_motor.Grounded ? "grounded" : "<color=#ffd27f>air</color>")}\n" +
                $"ground {ground}  slope {slope:0}°{(slope > (_cc != null ? _cc.slopeLimit : 45f) ? " <color=#ff6666>TOO STEEP</color>" : "")}\n" +
                $"{Footing()}\n" +
                $"last drop {drop}  {(_lastDropRoom.Length > 0 ? "(" + _lastDropRoom + ")" : "")}\n" +
                $"E: {target}\n" +
                $"checkpoints {claimed}/{cps.Count}";
            GUI.Box(new Rect(10, 10, 600, 186), GUIContent.none, _box);
            GUI.Label(new Rect(18, 14, 590, 182), text, _mono);
            GUI.Label(new Rect(18, Screen.height - 26, 900, 22), "F1 keys   F4 note to Claude   F3 readout   ` console   F5 respawn   F6 fly   F7 god   F8 toy/kid   F9 shots   PgUp/PgDn checkpoints   F12 mark", _monoSmall);
        }

        private void DrawConsole()
        {
            var e = Event.current;
            Type(e);
            float h = Screen.height * 0.45f, low = h - 30f;
            // the buttons, as many rows as it takes, right above the line
            if (_places == null || Time.unscaledTime >= _placesNext) { _places = Places(); _placesNext = Time.unscaledTime + 2f; }
            float x = 8f; int rows = 2;   // the codes' row, then the places
            foreach (var place in _places) { float w = GUI.skin.button.CalcSize(new GUIContent(place.name)).x + 10f; if (x + w > Screen.width - 8f) { x = 8f; rows++; } x += w + 4f; }
            float top = low - rows * 28f - 4f;
            GUI.Box(new Rect(0, 0, Screen.width, h), GUIContent.none, _box);
            _scroll = GUI.BeginScrollView(new Rect(8, 6, Screen.width - 16, top - 10), _scroll, new Rect(0, 0, Screen.width - 40, _log.Count * 18f));
            for (int i = 0; i < _log.Count; i++)
            {
                var l = _log[i]; string c = l.type == LogType.Error || l.type == LogType.Exception ? "#ff7f7f" : l.type == LogType.Warning ? "#ffd27f" : l.text.StartsWith("> ") ? "#7fd4ff" : "#dddddd";
                GUI.Label(new Rect(0, i * 18f, Screen.width - 40, 18), $"<color={c}>{Escape(l.text)}</color>", _monoSmall);
            }
            GUI.EndScrollView();
            x = 8f; float y = top;
            foreach (string code in Codes)   // D-0643
            {
                float w = GUI.skin.button.CalcSize(new GUIContent(code)).x + 10f;
                if (GUI.Button(new Rect(x, y, w, 24f), code)) { Run(code); SetOpen(false); GUIUtility.ExitGUI(); }
                x += w + 4f;
            }
            x = 8f; y += 28f;
            foreach (var place in _places)
            {
                float w = GUI.skin.button.CalcSize(new GUIContent(place.name)).x + 10f;
                if (x + w > Screen.width - 8f) { x = 8f; y += 28f; }
                if (GUI.Button(new Rect(x, y, w, 24f), place.name) && Bind()) { Go(place.at, place.facing, place.name); SetOpen(false); GUIUtility.ExitGUI(); }
                x += w + 4f;
            }
            GUI.Label(new Rect(8, low, Screen.width - 16, 24), "<color=#7fd4ff>></color> " + Escape(_input) + (Time.unscaledTime % 1f < 0.55f ? "_" : ""), _mono);
        }

        private static readonly string[] Codes = { "unlock", "relock", "locks", "devices" };
        private List<(string name, Vector3 at, Quaternion facing)> _places; private float _placesNext;

        /// <summary>D-0574: the line is typed by hand, not in a GUI text field. WHY: Unity 6's field keeps the old text's selection when a
        /// script changes the text (Return clears it, the ` that opens the console is taken out), and then threw on every key, so nothing
        /// could be typed (his "cant enter it into the console"). Backspace, Ctrl+Backspace, Ctrl+V, and Up / Down for the last lines.</summary>
        private void Type(Event e)
        {
            if (e.type != EventType.KeyDown) return;
            bool ctrl = e.control || e.command;
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { string line = _input.Trim(); _input = ""; _historyAt = -1; if (line.Length > 0) { _history.Add(line); Run(line); } }
            else if (e.keyCode == KeyCode.UpArrow) { if (_history.Count > 0) { _historyAt = _historyAt < 0 ? _history.Count - 1 : Mathf.Max(0, _historyAt - 1); _input = _history[_historyAt]; } }
            else if (e.keyCode == KeyCode.DownArrow) { if (_historyAt >= 0) { _historyAt++; _input = _historyAt < _history.Count ? _history[_historyAt] : ""; if (_historyAt >= _history.Count) _historyAt = -1; } }
            else if (e.keyCode == KeyCode.Backspace) { if (_input.Length > 0) _input = ctrl ? "" : _input.Substring(0, _input.Length - 1); }
            else if (ctrl && e.keyCode == KeyCode.V) { foreach (char c in GUIUtility.systemCopyBuffer ?? "") if (!char.IsControl(c) && c != '`') _input += c; }
            else if (!ctrl && e.character != '\0' && e.character != '`' && !char.IsControl(e.character)) _input += e.character;
            else return;
            e.Use();
        }

        private static string Escape(string s) => s.Replace("<", "‹").Replace(">", "›");
    }
}
