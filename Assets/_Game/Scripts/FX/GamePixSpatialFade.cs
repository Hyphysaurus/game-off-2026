#if SHIFTJAM_GAMEPIX
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftJam
{
    /// <summary>
    /// GamePix build only. GamePix's player swaps Unity's web audio for its own (sdk.js 115.0.0, read 6 Dec 2026), which
    /// leaves out things the game relies on; this puts them back by hand, once a frame, after every other script.
    /// <list type="bullet">
    /// <item>D-0413: 3D placement does nothing (`changePosition(){}`): every 3D sound played at full volume wherever the
    /// listener was. Each 3D source's volume is multiplied by the gain Unity's own rolloff (linear, logarithmic or custom,
    /// between its min and max distance) gives at its distance from the listener, blended by its spatial blend. No
    /// left/right: their player has no panning to drive.</item>
    /// <item>D-0414 + D-0420: the master volume (AudioListener.volume, the Options Volume) does not reach it: every source
    /// is multiplied by it, the streamed music included (D-0420: GamePix plays the music too; his v34 console showed
    /// Music A at 0.44 with the master at 0).</item>
    /// <item>D-0414: it never notices a sound end (a channel counts as playing until it is stopped; the end callback is
    /// never called), so a sound started with Play() stays "playing" for good and keeps its voice. A non-looping source
    /// is stopped once it has played its clip's length (at its pitch; the clock waits while the listener is paused and
    /// the source is paused with it).</item>
    /// </list>
    /// A script that sets a volume is seen (the volume is no longer the one this wrote) and becomes the new base.
    /// Every 5 s it logs every playing source to the browser console (F12, filter "GamePixSpatialFade").
    /// D-0420 sound test: F4 stops and switches off every AudioSource in the game (and any that appears later) and says
    /// so on screen; F4 again switches them back on and restarts the loops that were playing. Whatever is still heard
    /// while it is on is not a sound the game is playing.
    /// </summary>
    [DefaultExecutionOrder(10000)]   // after every script that sets a volume this frame
    public sealed class GamePixSpatialFade : MonoBehaviour
    {
        private const float RescanSeconds = 0.5f;
        private const float ReportSeconds = 5f;
        private const float EndSlackSeconds = 0.25f;   // past the clip's length before a "playing" sound counts as ended
        private const int ReportMost = 24;

        private struct Fade { public float baseVolume, applied; }

        private readonly Dictionary<AudioSource, Fade> _fades = new Dictionary<AudioSource, Fade>();
        private readonly Dictionary<AudioSource, float> _played = new Dictionary<AudioSource, float>();   // seconds of clip played
        private readonly List<AudioSource> _sources = new List<AudioSource>();
        private readonly List<AudioSource> _gone = new List<AudioSource>();
        private readonly Dictionary<AudioSource, bool> _hushed = new Dictionary<AudioSource, bool>();   // switched off by F4: was a playing loop
        private AudioListener _ears;
        private float _nextScan, _nextReport;
        private int _ended;
        private GUIStyle _banner;

        /// <summary>The F4 sound test is on: every AudioSource is stopped and switched off.</summary>
        public static bool Hushed { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject("GamePix Spatial Fade");
            DontDestroyOnLoad(go);
            go.AddComponent<GamePixSpatialFade>();
            Debug.unityLogger.logHandler = new QuietDisabledPlays(Debug.unityLogger.logHandler);
            Debug.Log("[GamePixSpatialFade] sound test: press F4 to stop every sound the game plays, F4 again to bring them back.");
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (now >= _nextScan || _ears == null || !_ears.isActiveAndEnabled) { Rescan(); _nextScan = now + RescanSeconds; }

            Keyboard keys = Keyboard.current;
            if (keys != null && keys.f4Key.wasPressedThisFrame) { if (Hushed) Unhush(); else Hush(); }

            Vector3 ears = _ears != null ? _ears.transform.position : Vector3.zero;
            float master = Mathf.Clamp01(AudioListener.volume);
            bool held = AudioListener.pause;
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < _sources.Count; i++)
            {
                AudioSource s = _sources[i];
                if (s == null) continue;
                if (Hushed) { Silence(s); continue; }
                AudioClip clip = s.clip;

                if (!_fades.TryGetValue(s, out Fade f) || s.volume != f.applied) f.baseVolume = s.volume;   // a script set it
                float gain = master;
                if (s.spatialBlend > 0f && _ears != null)
                    gain *= Mathf.Lerp(1f, Rolloff(s, Vector3.Distance(ears, s.transform.position)), s.spatialBlend);
                s.volume = f.baseVolume * gain;
                f.applied = s.volume;   // as stored, so the next frame's comparison is exact
                _fades[s] = f;

                Ending(s, clip, held, dt);
            }

            if (now >= _nextReport) { _nextReport = now + ReportSeconds; Report(ears, master, held); }
        }

        private void Hush()
        {
            Rescan();
            Hushed = true;
            var list = new StringBuilder();
            int playing = 0;
            foreach (AudioSource s in _sources)
            {
                if (s == null) continue;
                if (s.isPlaying) { playing++; list.Append($"\n  {Name(s)}{(s.loop ? " (loop)" : "")}"); }
                Silence(s);
            }
            Debug.Log($"[GamePixSpatialFade] SOUND TEST ON (F4): every AudioSource ({_sources.Count}) stopped and switched off; " +
                      $"{playing} were playing. Anything still heard is not a sound the game is playing.{list}");
        }

        /// <summary>Stops <paramref name="s"/> and switches it off (a game script's Play() then does nothing), once.</summary>
        private void Silence(AudioSource s)
        {
            if (!s.enabled) { if (s.isPlaying) s.Stop(); return; }
            bool wasLoop = s.isPlaying && s.loop;
            s.Stop();
            s.enabled = false;
            if (!_hushed.ContainsKey(s)) _hushed[s] = wasLoop;
        }

        private void Unhush()
        {
            Hushed = false;
            int back = 0;
            foreach (KeyValuePair<AudioSource, bool> kv in _hushed)
            {
                AudioSource s = kv.Key;
                if (s == null) continue;
                s.enabled = true;   // playOnAwake sources start themselves here
                if (kv.Value && !s.isPlaying) s.Play();
                back++;
            }
            _hushed.Clear();
            _played.Clear();
            Debug.Log($"[GamePixSpatialFade] SOUND TEST OFF (F4): {back} sources switched back on; the game restarts its own music and ambience.");
        }

        /// <summary>Stops a non-looping source that has played its whole clip: GamePix's player would call it playing for good.</summary>
        private void Ending(AudioSource s, AudioClip clip, bool held, float dt)
        {
            if (!s.isPlaying || s.loop || clip == null || clip.length <= 0f) { _played.Remove(s); return; }
            _played.TryGetValue(s, out float played);
            if (!(held && !s.ignoreListenerPause)) played += dt * Mathf.Abs(s.pitch);
            if (played >= clip.length + EndSlackSeconds) { s.Stop(); _played.Remove(s); _ended++; }
            else _played[s] = played;
        }

        private void Rescan()
        {
            _ears = null;
            foreach (AudioListener l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.isActiveAndEnabled) { _ears = l; break; }
            _sources.Clear();
            _sources.AddRange(FindObjectsByType<AudioSource>(FindObjectsSortMode.None));
            _gone.Clear();
            foreach (AudioSource s in _fades.Keys) if (s == null) _gone.Add(s);
            foreach (AudioSource s in _gone) { _fades.Remove(s); _played.Remove(s); }
            _gone.Clear();
            foreach (AudioSource s in _hushed.Keys) if (s == null) _gone.Add(s);
            foreach (AudioSource s in _gone) _hushed.Remove(s);
        }

        /// <summary>Unity's distance gain for <paramref name="s"/> at <paramref name="distance"/> metres.</summary>
        private static float Rolloff(AudioSource s, float distance)
        {
            float min = Mathf.Max(0.0001f, s.minDistance);
            float max = Mathf.Max(min, s.maxDistance);
            switch (s.rolloffMode)
            {
                case AudioRolloffMode.Linear:
                    return max <= min ? (distance <= min ? 1f : 0f) : 1f - Mathf.Clamp01((distance - min) / (max - min));
                case AudioRolloffMode.Custom:
                    AnimationCurve curve = s.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
                    return curve == null ? 1f : Mathf.Clamp01(curve.Evaluate(Mathf.Clamp01(distance / max)));
                default:   // Logarithmic: min/d, held from max outwards
                    return Mathf.Clamp01(min / Mathf.Clamp(distance, min, max));
            }
        }

        private static string Name(AudioSource s) => $"{(s.clip != null ? s.clip.name : "(none)")} on {s.gameObject.name}";

        private void Report(Vector3 ears, float master, bool held)
        {
            int playing = 0;
            foreach (AudioSource s in _sources) if (s != null && s.isPlaying) playing++;
            var sb = new StringBuilder($"[GamePixSpatialFade] {(Hushed ? "SOUND TEST ON (F4), " : "")}master volume {master:0.00}, " +
                                       $"listener paused {held}, {playing} sources playing, {_ended} ended sounds stopped in the last " +
                                       $"{ReportSeconds:0} s. Playing:");
            _ended = 0;
            int n = 0;
            foreach (AudioSource s in _sources)
            {
                if (s == null || !s.isPlaying) continue;
                if (++n > ReportMost) continue;
                _fades.TryGetValue(s, out Fade f);
                sb.Append($"\n  {Name(s)}: volume {s.volume:0.00} (set {f.baseVolume:0.00})");
                sb.Append(s.loop ? ", loop" : ", one-shot");
                if (s.clip != null && s.clip.loadType == AudioClipLoadType.Streaming) sb.Append(", streamed clip");
                if (s.spatialBlend > 0f)
                    sb.Append($", {Vector3.Distance(ears, s.transform.position):0.0} m, reach {s.minDistance:0.#}-{s.maxDistance:0.#} m");
                else sb.Append(", 2D");
                sb.Append($", pitch {s.pitch:0.00}");
                if (s.ignoreListenerPause) sb.Append(", plays through pause");
            }
            if (n == 0) sb.Append(" none");
            else if (n > ReportMost) sb.Append($"\n  ... and {n - ReportMost} more");
            Debug.Log(sb.ToString());
        }

        private void OnGUI()
        {
            if (!Hushed || Event.current.type != EventType.Repaint) return;
            if (_banner == null)
            {
                _banner = new GUIStyle(GUI.skin.box) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _banner.normal.textColor = Color.yellow;
            }
            GUI.Box(new Rect(20, 20, 640, 56), "SOUND TEST: every game sound stopped (F4 = back)", _banner);
        }

        /// <summary>While the sound test is on, drops Unity's "Can not play a disabled audio source" warnings (a game script
        /// asks every frame), so the console stays readable. Everything else passes through.</summary>
        private sealed class QuietDisabledPlays : ILogHandler
        {
            private readonly ILogHandler _inner;
            public QuietDisabledPlays(ILogHandler inner) { _inner = inner; }

            public void LogFormat(LogType logType, Object context, string format, params object[] args)
            {
                if (Hushed && logType == LogType.Warning)
                {
                    string text = args != null && args.Length > 0 ? string.Format(format, args) : format;
                    if (text.Contains("disabled audio source")) return;
                }
                _inner.LogFormat(logType, context, format, args);
            }

            public void LogException(System.Exception exception, Object context) => _inner.LogException(exception, context);
        }
    }
}
#endif
