#if SHIFTJAM_GAMEPIX
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0413, GamePix build only. GamePix's player swaps in its own web audio, and its 3D placement does nothing
    /// (`changePosition(){}` in their sdk.js 115.0.0): every 3D sound played at full volume wherever the listener was, so
    /// every sleeping core's hum and every night-light's hum in the house played at once (his v32 preview). This puts the
    /// distance back by hand: each frame, every 3D source's volume becomes the volume its script set times the gain Unity's
    /// own rolloff (linear, logarithmic or custom, between its min and max distance) gives at its distance from the listener,
    /// blended by its spatial blend. A script that sets a volume is seen (the volume is no longer the one this wrote) and
    /// becomes the new base. No left/right: their player has no panning to drive.
    /// Every 5 s it logs the looping sounds playing (clip, volume, gain, pitch, distance) to the browser console (F12).
    /// </summary>
    [DefaultExecutionOrder(10000)]   // after every script that sets a volume this frame
    public sealed class GamePixSpatialFade : MonoBehaviour
    {
        private const float RescanSeconds = 0.5f;
        private const float ReportSeconds = 5f;
        private const int ReportMost = 12;

        private struct Fade { public float baseVolume, applied; }

        private readonly Dictionary<AudioSource, Fade> _fades = new Dictionary<AudioSource, Fade>();
        private readonly List<AudioSource> _sources = new List<AudioSource>();
        private readonly List<AudioSource> _gone = new List<AudioSource>();
        private AudioListener _ears;
        private float _nextScan, _nextReport;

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
            if (_ears == null) return;
            Vector3 ears = _ears.transform.position;

            for (int i = 0; i < _sources.Count; i++)
            {
                AudioSource s = _sources[i];
                if (s == null || s.spatialBlend <= 0f) continue;
                if (!_fades.TryGetValue(s, out Fade f) || s.volume != f.applied) f.baseVolume = s.volume;   // a script set it
                float gain = Mathf.Lerp(1f, Rolloff(s, Vector3.Distance(ears, s.transform.position)), s.spatialBlend);
                f.applied = f.baseVolume * gain;
                s.volume = f.applied;
                f.applied = s.volume;   // as stored, so the next frame's comparison is exact
                _fades[s] = f;
            }

            if (now >= _nextReport) { _nextReport = now + ReportSeconds; Report(ears); }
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
            foreach (AudioSource s in _gone) _fades.Remove(s);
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

        private void Report(Vector3 ears)
        {
            var sb = new StringBuilder("[GamePixSpatialFade] looping sounds playing:");
            int n = 0;
            foreach (AudioSource s in _sources)
            {
                if (s == null || !s.isPlaying || !s.loop || n >= ReportMost) continue;
                n++;
                float d = Vector3.Distance(ears, s.transform.position);
                _fades.TryGetValue(s, out Fade f);
                sb.Append($"\n  {(s.clip != null ? s.clip.name : "(none)")} on {s.gameObject.name}: volume {s.volume:0.00}");
                if (s.spatialBlend > 0f) sb.Append($" (set {f.baseVolume:0.00}), {d:0.0} m, reach {s.minDistance:0.#}-{s.maxDistance:0.#} m");
                else sb.Append(" (2D)");
                sb.Append($", pitch {s.pitch:0.00}");
            }
            if (n == 0) sb.Append(" none");
            Debug.Log(sb.ToString());
        }
    }
}
#endif
