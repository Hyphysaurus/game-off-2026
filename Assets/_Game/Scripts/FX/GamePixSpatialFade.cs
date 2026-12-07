#if SHIFTJAM_GAMEPIX
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// GamePix build only. GamePix's player swaps Unity's web audio for its own (sdk.js 115.0.0, read 6 Dec 2026), which
    /// leaves out three things the game relies on; this puts them back by hand, once a frame, after every other script.
    /// <list type="bullet">
    /// <item>D-0413: 3D placement does nothing (`changePosition(){}`): every 3D sound played at full volume wherever the
    /// listener was. Each 3D source's volume is multiplied by the gain Unity's own rolloff (linear, logarithmic or custom,
    /// between its min and max distance) gives at its distance from the listener, blended by its spatial blend. No
    /// left/right: their player has no panning to drive.</item>
    /// <item>D-0414: the master volume (AudioListener.volume, the Options Volume) does not reach it: every source but the
    /// streamed music (which still plays through Unity's own audio and follows it) is multiplied by it.</item>
    /// <item>D-0414: it never notices a sound end (a channel counts as playing until it is stopped; the end callback is
    /// never called), so a sound started with Play() stays "playing" for good and keeps its voice. A non-looping source
    /// is stopped once it has played its clip's length (at its pitch; the clock waits while the listener is paused and
    /// the source is paused with it).</item>
    /// </list>
    /// A script that sets a volume is seen (the volume is no longer the one this wrote) and becomes the new base.
    /// Every 5 s it logs what is playing to the browser console (F12, filter "GamePixSpatialFade").
    /// </summary>
    [DefaultExecutionOrder(10000)]   // after every script that sets a volume this frame
    public sealed class GamePixSpatialFade : MonoBehaviour
    {
        private const float RescanSeconds = 0.5f;
        private const float ReportSeconds = 5f;
        private const float EndSlackSeconds = 0.25f;   // past the clip's length before a "playing" sound counts as ended
        private const int ReportMost = 12;

        private struct Fade { public float baseVolume, applied; }

        private readonly Dictionary<AudioSource, Fade> _fades = new Dictionary<AudioSource, Fade>();
        private readonly Dictionary<AudioSource, float> _played = new Dictionary<AudioSource, float>();   // seconds of clip played
        private readonly HashSet<AudioSource> _streamed = new HashSet<AudioSource>();   // has played a streamed clip: left alone
        private readonly List<AudioSource> _sources = new List<AudioSource>();
        private readonly List<AudioSource> _gone = new List<AudioSource>();
        private AudioListener _ears;
        private float _nextScan, _nextReport;
        private int _ended;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject("GamePix Spatial Fade");
            DontDestroyOnLoad(go);
            go.AddComponent<GamePixSpatialFade>();
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (now >= _nextScan || _ears == null || !_ears.isActiveAndEnabled) { Rescan(); _nextScan = now + RescanSeconds; }
            Vector3 ears = _ears != null ? _ears.transform.position : Vector3.zero;
            float master = Mathf.Clamp01(AudioListener.volume);
            bool held = AudioListener.pause;
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < _sources.Count; i++)
            {
                AudioSource s = _sources[i];
                if (s == null) continue;
                AudioClip clip = s.clip;
                if (clip != null && clip.loadType == AudioClipLoadType.Streaming) _streamed.Add(s);
                if (_streamed.Contains(s)) continue;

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
            foreach (AudioSource s in _gone) { _fades.Remove(s); _played.Remove(s); _streamed.Remove(s); }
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

        private void Report(Vector3 ears, float master, bool held)
        {
            int playing = 0;
            foreach (AudioSource s in _sources) if (s != null && s.isPlaying) playing++;
            var sb = new StringBuilder($"[GamePixSpatialFade] master volume {master:0.00}, listener paused {held}, " +
                                       $"{playing} sources playing, {_ended} ended sounds stopped in the last {ReportSeconds:0} s. Looping:");
            _ended = 0;
            int n = 0;
            foreach (AudioSource s in _sources)
            {
                if (s == null || !s.isPlaying || !s.loop || n >= ReportMost) continue;
                n++;
                _fades.TryGetValue(s, out Fade f);
                sb.Append($"\n  {(s.clip != null ? s.clip.name : "(none)")} on {s.gameObject.name}: volume {s.volume:0.00}");
                if (_streamed.Contains(s)) sb.Append(" (streamed, Unity's own audio)");
                else sb.Append($" (set {f.baseVolume:0.00})");
                if (s.spatialBlend > 0f)
                    sb.Append($", {Vector3.Distance(ears, s.transform.position):0.0} m, reach {s.minDistance:0.#}-{s.maxDistance:0.#} m");
                else sb.Append(", 2D");
                sb.Append($", pitch {s.pitch:0.00}");
                if (s.isPlaying && s.ignoreListenerPause) sb.Append(", plays through pause");
            }
            if (n == 0) sb.Append(" none");
            Debug.Log(sb.ToString());
        }
    }
}
#endif
