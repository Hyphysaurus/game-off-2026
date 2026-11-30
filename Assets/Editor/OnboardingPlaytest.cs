#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>Opt-in integration review. Save slots are backed up before entering Play and restored on exit/recovery.</summary>
    [InitializeOnLoad]
    internal static class OnboardingPlaytest
    {
        private const string Active = "ShiftJam.OnboardingReview.Active", Backup = "Logs/onboarding-save-backup.json";
        private const string Report = "Logs/onboarding-playtest.txt";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [Serializable] private class Key { public string name, value; public bool exists; }
        [Serializable] private class Saved { public int slot; public bool hadSlot; public Key[] keys; }
        private static readonly List<string> Results = new List<string>();
        private static Shifter _player;
        private static GunSnatch _snatch;
        private static ShiftSource _core;
        private static int _phase, _maximumCards;
        private static double _at, _growAt, _beginAt, _quietAt;
        private static float _settled;
        private static PickupCue _cue;
        private static string _lastState;

        static OnboardingPlaytest()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore(); };
        }

        public static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play before the integration review.");
            Restore();
            var keys = new List<Key>();
            for (int i = 0; i < SaveGame.Slots; i++)
                foreach (string name in new[] {"ShiftJam.Save.v2." + i, "ShiftJam.Seen.v1." + i})
                    keys.Add(new Key { name = name, exists = PlayerPrefs.HasKey(name), value = PlayerPrefs.GetString(name, "") });
            File.WriteAllText(Backup, JsonUtility.ToJson(new Saved { slot = SaveGame.Slot, hadSlot = PlayerPrefs.HasKey("ShiftJam.Slot"), keys = keys.ToArray() }, true));
            SessionState.SetBool(Active, true);
            File.WriteAllText(Report, "Integration review starting. Save backup written.\n");
            EditorApplication.isPlaying = true;
        }

        private static void Changed(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Active, false))
            { _phase = 0; _maximumCards = 0; _beginAt = _at = EditorApplication.timeSinceStartup; Results.Clear(); _lastState = null; File.WriteAllText("Logs/onboarding-timeline.txt", ""); }
            if (state == PlayModeStateChange.EnteredEditMode) Restore();
        }

        private static void Check(bool pass, string text)
        {
            Results.Add((pass ? "PASS " : "FAIL ") + text);
            File.WriteAllLines(Report, Results);
        }
        private static object Field(object value, string name) => value.GetType().GetField(name, Private)?.GetValue(value);
        private static object Call(object value, string name, params object[] args) => value.GetType().GetMethod(name, Private)?.Invoke(value, args);
        private static void Next(int phase) { _phase = phase; _at = EditorApplication.timeSinceStartup; }
        private static void Shot(string name) => ScreenCapture.CaptureScreenshot("Logs/onboarding-" + name + ".png");
        private static void Note(string text) => File.AppendAllText("Logs/onboarding-timeline.txt", $"{EditorApplication.timeSinceStartup - _beginAt:F1}s {text}\n");
        private static void Diagnose(string label)
        {
            var interactor = _player.GetComponent<Interactor>();
            var target = interactor.FindInReach();
            var guide = _player.GetComponent<PickupGuide>();
            Note($"{label}: guide={guide.VisibleTarget?.name ?? "none"}; E target={(target as Component)?.name ?? "none"}; prompt={target?.PromptFor(interactor)}; reading={ToastHud.Reading}; busy={ToastHud.Busy}; player={_player.transform.position}; camera={Camera.main.transform.position}");
            var hud = Object.FindFirstObjectByType<ToastHud>();
            if (hud != null) Note("Visible messages: " + string.Join(" | ", hud.GetComponentsInChildren<TMPro.TMP_Text>().Where(t => t.isActiveAndEnabled).Select(t => t.text)));
        }

        private static void Tick()
        {
            if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            double now = EditorApplication.timeSinceStartup, elapsed = now - _at;
            if (now - _beginAt > 180) { Check(false, "Review timed out at phase " + _phase); Finish(); return; }
            try
            {
                var hud = Object.FindFirstObjectByType<ToastHud>();
                if (hud != null && Field(hud, "_cards") is ICollection cards) _maximumCards = Mathf.Max(_maximumCards, cards.Count);
                string state = $"phase={_phase}, opening={Opening.Playing}, reading={ToastHud.Reading}, busy={ToastHud.Busy}, realizing={ShiftMoments.Realizing}, monster={(_snatch != null && _snatch.Playing)}, objective={Objectives.Current?.id}";
                if (state != _lastState) { _lastState = state; Note(state); }
                switch (_phase)
                {
                    case 0:
                        var title = Object.FindFirstObjectByType<TitleMenu>();
                        _player = GameObject.Find("Player")?.GetComponent<Shifter>();
                        if (title == null || _player == null || !TitleMenu.IsOpen || elapsed < 2) return;
                        Check(Resources.Load<Material>("InteractionOutline") != null, "Interaction outline material loads at runtime.");
                        var debug = Object.FindFirstObjectByType<DebugConsole>();
                        if (debug != null) debug.GetType().GetField("_hud", Private)?.SetValue(debug, false);
                        Call(title, "NewGame"); Next(1); break;
                    case 1:
                        if (Opening.Playing || elapsed < 3) return;
                        _snatch = Object.FindFirstObjectByType<GunSnatch>();
                        _core = GameObject.Find("Room/ToyBox/ShiftCore")?.GetComponent<ShiftSource>();
                        Check(_player.Size == ShiftSize.Toy && _core != null && _core.Dormant, "New Game begins as a toy with dormant core.");
                        Check(_snatch != null && !_snatch.Playing && !_snatch.Waiting, "No monster interruption during wake-up.");
                        Next(2); break;
                    case 2:
                        if (elapsed < 9 || ToastHud.Busy) return;
                        Shot("opening");
                        Check(_maximumCards <= 1, "Opening shows at most one message card.");
                        _core.Awaken();
                        Check(Objectives.Current?.id == "first-grow", "Waking the core teaches growth before the bed objective.");
                        Next(3); break;
                    case 3:
                        if (elapsed < 3) return;
                        _core.Interact(_player.GetComponent<Interactor>());
                        Next(4); break;
                    case 4:
                        if (_player.Shifting || elapsed < 2) return;
                        Check(_player.Size == ShiftSize.Kid && Objectives.StepDone("first-grow"), "Using the core grows the player and completes the growth lesson.");
                        Check(_snatch.Waiting && !_snatch.Playing, "First growth arms a delayed encounter instead of stealing the camera.");
                        _growAt = now;
                        _settled = (float)Field(_snatch, "_settledPlay");
                        Time.timeScale = 0; Next(5); break;
                    case 5:
                        if (elapsed < 3) return;
                        Check(Mathf.Approximately(_settled, (float)Field(_snatch, "_settledPlay")) && !_snatch.Playing, "Paused time never advances the monster delay.");
                        Time.timeScale = 1;
                        Vector3 position = _player.transform.position;
                        _player.transform.position += Vector3.right * 1000;
                        Check(!(bool)Call(_snatch, "NearBed"), "Exploring away from the bed blocks the cinematic.");
                        _player.transform.position = position;
                        Next(6); break;
                    case 6:
                        if (elapsed < 35 || ToastHud.Busy || ShiftMoments.Realizing) return;
                        Check(!_snatch.Playing && _snatch.Waiting, "Idle time beside the starting box does not trigger the reveal.");
                        Check(!(bool)Call(_snatch, "NearBed"), "The starting box is outside the deliberate bed approach.");
                        var mouth = (Vector3)Field(_snatch, "mouth");
                        Vector3 approach = mouth + new Vector3(-25f, 0.4f, -40f);
                        _player.GetComponent<PlayerMotor>().Warp(approach, Quaternion.LookRotation(Vector3.ProjectOnPlane(mouth - approach, Vector3.up)));
                        Note("Controlled approach setup; normal shoulder camera retained.");
                        Next(60); break;
                    case 60:
                        if (!_snatch.Playing)
                        {
                            if (elapsed > 75) { Check(false, "Encounter failed to become eligible after quiet play."); Next(8); }
                            return;
                        }
                        Check((float)Field(_snatch, "_settledPlay") >= 12 && now - _growAt >= 12, "Monster waits for at least twelve eligible play seconds.");
                        Check(!ShiftMoments.Realizing, "The monster does not interrupt the carried-shift lesson.");
                        Note($"Encounter starts {now - _growAt:F1}s after growth verification.");
                        Next(61); break;
                    case 61:
                        if (elapsed < 2) return;
                        var prompt = Object.FindFirstObjectByType<InteractPrompt>();
                        Check(prompt != null && string.IsNullOrEmpty((string)Field(prompt, "_shown")), "Ordinary interaction text is suppressed during the reveal.");
                        Shot("monster"); Next(7); break;
                    case 7:
                        if (elapsed >= 2 && elapsed < 2.2) Shot("monster-late");
                        if (_snatch.Playing || elapsed < 3) return;
                        Check(_snatch.Under, "Monster sequence completes and leaves the dart gun available.");
                        Next(8); break;
                    case 8:
                        ToastHud.ClearForOpening();
                        foreach (var monster in Object.FindObjectsByType<DarkMonster>(FindObjectsSortMode.None)) monster.enabled = false;
                        _cue = Object.FindObjectsByType<PickupCue>(FindObjectsSortMode.None).FirstOrDefault(x => !x.IsPlane && x.name == "Flashlight_01");
                        Check(_cue != null, "The opening flashlight has a discovery cue.");
                        if (_cue == null) { Next(10); break; }
                        _player.SetSizeNow(ShiftSize.Kid);
                        Frame(_cue, false); Next(9); break;
                    case 9:
                        if (elapsed < 2) return;
                        Shot("flashlight");
                        var guide = _player.GetComponent<PickupGuide>();
                        Diagnose("Flashlight initial");
                        Check(guide.VisibleTarget == _cue || ToastHud.Reading, "Flashlight label appears or is intentionally suppressed by a readable message.");
                        _quietAt = now; Next(91); break;
                    case 91:
                        if (ToastHud.Reading) _quietAt = now;
                        if (elapsed < 20 && now - _quietAt < 1) return;
                        Diagnose("Flashlight after message");
                        Check(_player.GetComponent<PickupGuide>().VisibleTarget == _cue, "Flashlight label returns once the message clears.");
                        Shot("flashlight-quiet"); Next(92); break;
                    case 92:
                        if (elapsed < 1) return;
                        var carry = _cue.GetComponent<Carryable>();
                        Call(_player.GetComponent<Interactor>(), "OnInteract");
                        Check(carry.IsCarried, "Normal E interaction picks up the centered flashlight from the fixture position.");
                        if (!carry.IsCarried)
                        _cue.GetComponent<Flashlight>().Interact(_player.GetComponent<Interactor>());
                        Check(carry.IsCarried, "Direct flashlight interaction supports pickup at life size (selection bypassed).");
                        Next(10); break;
                    case 10:
                        if (elapsed < 1) return;
                        if (_cue != null)
                        {
                            Check(_cue.Visual.GetComponentsInChildren<MeshRenderer>().All(r => !r.sharedMaterials.Any(m => m != null && m.name.Contains("(pickup cue)"))), "Flashlight discovery materials restore after pickup.");
                        }
                        ToastHud.ClearForOpening();
                        _player.GetComponent<Carrier>().Stow();
                        _cue = Object.FindObjectsByType<PickupCue>(FindObjectsSortMode.None).FirstOrDefault(x => x.IsPlane && x.name.Contains("Glider_Bed"));
                        Check(_cue != null, "The bed paper plane has a discovery cue.");
                        if (_cue == null) { Finish(); break; }
                        _player.SetSizeNow(ShiftSize.Toy); Frame(_cue, true); Next(11); break;
                    case 11:
                        if (elapsed < 2) return;
                        Shot("paper-plane");
                        Diagnose("Paper plane");
                        Check(_player.GetComponent<PickupGuide>().VisibleTarget == _cue, "Paper-plane label identifies its gliding purpose before pickup.");
                        var glow = _cue.GetComponentInChildren<LightGlow>(true);
                        if (glow != null)
                        {
                            var paper = _cue.Visual.GetComponentInChildren<MeshRenderer>();
                            var block = new MaterialPropertyBlock();
                            paper.GetPropertyBlock(block);
                            Color emission = block.GetColor("_EmissionColor");
                            Check(emission.r >= 0.49f && emission.g >= 0.46f && emission.b >= 0.35f,
                                "Paper keeps a readable emission floor beneath its glint.");
                        }
                        Next(111); break;
                    case 111:
                        if (elapsed < 1) return;
                        _cue.GetComponent<GliderPickup>().Interact(_player.GetComponent<Interactor>());
                        Check(_player.GetComponent<Glider>().Owned, "The labelled paper plane grants gliding.");
                        Next(12); break;
                    case 12:
                        if (elapsed < 1) return;
                        Check(!_cue.Visual.gameObject.activeInHierarchy, "Collected plane display disappears.");
                        Check(_maximumCards <= 1, "Messages remain single-card throughout the opening.");
                        SaveGame.Clear(SaveGame.Slot);
                        SaveGame.MarkSeen(SaveGame.Slot, "step:under-bed");
                        Check(Objectives.StepDone("first-grow"), "Older saves with later progress do not replay the new growth objective.");
                        Call(Object.FindFirstObjectByType<TitleMenu>(), "NewGame");
                        Next(13); break;
                    case 13:
                        if (elapsed < 0.5) return;
                        var opening = Object.FindFirstObjectByType<Opening>();
                        if (opening == null) { Check(false, "Second opening was not created."); Finish(); break; }
                        Call(opening, "Skip");
                        Check(!Opening.Playing && Opening.LastSkipped, "Skipping the opening returns player control normally.");
                        Check(!_snatch.Waiting && !_snatch.Playing && Objectives.Current?.id == "wake-box", "New Game resets the encounter timer and the first lesson.");
                        Next(14); break;
                    case 14:
                        if (elapsed < 3) return;
                        Check(_maximumCards <= 1, "Skipped intro also keeps one message on screen.");
                        Finish(); break;
                }
            }
            catch (Exception error) { Check(false, error.ToString()); Finish(); }
        }

        private static void Frame(PickupCue cue, bool toy)
        {
            Vector3 at = cue.Bounds.center;
            _player.GetComponent<PlayerMotor>().Warp(toy ? at + new Vector3(0, 0.7f, -4) : new Vector3(at.x, 0.2f, at.z - 30), Quaternion.identity);
            var rig = Object.FindFirstObjectByType<ShoulderCamera>();
            if (rig != null) rig.enabled = false;
            Camera cam = Camera.main;
            cam.transform.position = at + (toy ? new Vector3(5, 4, -11) : new Vector3(10, 15, -35));
            cam.transform.rotation = Quaternion.LookRotation(at - cam.transform.position);
        }

        private static void Finish() { Time.timeScale = 1; EditorApplication.isPlaying = false; }

        private static void Restore()
        {
            if (!File.Exists(Backup)) { SessionState.EraseBool(Active); return; }
            var saved = JsonUtility.FromJson<Saved>(File.ReadAllText(Backup));
            foreach (var key in saved.keys)
            {
                if (key.exists) PlayerPrefs.SetString(key.name, key.value);
                else PlayerPrefs.DeleteKey(key.name);
            }
            if (saved.hadSlot) PlayerPrefs.SetInt("ShiftJam.Slot", saved.slot); else PlayerPrefs.DeleteKey("ShiftJam.Slot");
            PlayerPrefs.Save();
            bool same = saved.keys.All(k => PlayerPrefs.HasKey(k.name) == k.exists && (!k.exists || PlayerPrefs.GetString(k.name) == k.value));
            same &= PlayerPrefs.HasKey("ShiftJam.Slot") == saved.hadSlot && (!saved.hadSlot || PlayerPrefs.GetInt("ShiftJam.Slot") == saved.slot);
            if (!same) throw new InvalidOperationException("Save restoration did not verify; backup retained.");
            File.Delete(Backup); SessionState.EraseBool(Active);
            File.AppendAllText(Report, "PASS Original save slots restored and verified.\n");
        }
    }
}
#endif
