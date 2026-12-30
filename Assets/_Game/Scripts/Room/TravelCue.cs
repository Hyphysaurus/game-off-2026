using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Makes a way through the house show itself (D-0641): pulses of blue-green light run along it, away from the end you come from, lamps on it come
    /// on, it hums at its nearest place, and there is one chime when you are in reach. Its line is a GrindRail's, or this object's children in their
    /// order. Nothing is drawn, lit or heard while the view is far away. Numbers: Resources/Travel.
    /// </summary>
    public sealed class TravelCue : MonoBehaviour
    {
        private const float Every = 2f;

        [SerializeField, Tooltip("The rail it runs along. Empty: this object's children, in their order.")] private GrindRail rail;
        [SerializeField, Tooltip("The pulses run this far over the line (a rail: over its middle).")] private float over = 0.62f;
        [SerializeField] private AudioClip hum;
        [SerializeField, Range(0f, 2f), Tooltip("Its own share of the hum's loudness.")] private float loud = 1f;
        [SerializeField, Range(0.5f, 2f)] private float pitch = 1f;
        [SerializeField, Tooltip("Lamps that are on only while somebody is near.")] private Light[] lamps = new Light[0];

        private TravelSettings _s; private readonly List<Vector3> _at = new List<Vector3>(); private readonly List<Vector3> _way = new List<Vector3>(); private float[] _bright; private float _length, _lookAt, _far = float.MaxValue, _run, _on;
        private bool _back, _chimed, _near; private int _here; private AudioSource _hum, _bell; private Camera _view; private float _viewAt; private RenderParams _look;

        private bool _ridden;
        /// <summary>The view is near enough for it to be seen.</summary>
        public bool Near => _near;

        private void Start()
        {
            _s = TravelSettings.Load(); if (_s == null) { enabled = false; return; }
            Line(); if (_at.Count < 2) { enabled = false; return; }
            _bright = new float[lamps.Length]; for (int i = 0; i < lamps.Length; i++) if (lamps[i] != null) { _bright[i] = lamps[i].intensity; lamps[i].enabled = false; }
            if (_s.pulseLook != null) _look = new RenderParams(_s.pulseLook) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false, layer = gameObject.layer };
            _lookAt = Time.time + Random.value * 0.2f;
        }

        /// <summary>The line cut into even steps.</summary>
        private void Line()
        {
            if (rail != null) { if (rail.Length <= 0f) rail.Build(); if (_s.railOver > 0f) over = rail.Thick + _s.railOver; int n = Mathf.Max(1, Mathf.RoundToInt(rail.Length / Every)); for (int i = 0; i <= n; i++) { _at.Add(rail.Point(rail.Length * i / n, out Vector3 to) + Vector3.up * over); _way.Add(to); } _length = rail.Length; return; }
            for (int c = 1; c < transform.childCount; c++)
            {
                Vector3 a = transform.GetChild(c - 1).position, b = transform.GetChild(c).position; float far = Vector3.Distance(a, b); if (far < 0.01f) continue; int n = Mathf.Max(1, Mathf.RoundToInt(far / Every)); Vector3 to = (b - a) / far;
                for (int i = c == 1 ? 0 : 1; i <= n; i++) { _at.Add(Vector3.Lerp(a, b, i / (float)n) + Vector3.up * over); _way.Add(to); } _length += far;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (Time.time >= _lookAt) { _lookAt = Time.time + (_near ? 0.08f : 0.3f); Look(); }
            _on = Mathf.MoveTowards(_on, _far <= _s.lampsWithin ? 1f : 0f, dt / _s.lampsFade);
            for (int i = 0; i < lamps.Length; i++) if (lamps[i] != null) { lamps[i].enabled = _on > 0.01f; lamps[i].intensity = _bright[i] * _on * _s.lampsShare; }
            Hum(dt); if (!_near || _s.pulse == null || _s.pulseLook == null) return; if (rail == null && !_s.onWays) return;
            if (rail != null && _s.untilRidden) { if (!_ridden) for (int i = 0; i < RailGrinder.All.Count; i++) if (RailGrinder.All[i].Current == rail) _ridden = true; if (_ridden) return; }
            _run = Mathf.Repeat(_run + _s.pulsesSpeed * dt, _s.pulsesEvery); float step = _length / (_at.Count - 1), seen = _s.seen * _s.seen; Vector3 eye = _view.transform.position;
            for (float d = _run; d < _length; d += _s.pulsesEvery)
            {
                float along = _back ? _length - d : d; int i = Mathf.Clamp((int)(along / step), 0, _at.Count - 2); Vector3 p = Vector3.Lerp(_at[i], _at[i + 1], along / step - i); float off = (p - eye).magnitude; if (off * off > seen) continue;
                float close = Mathf.Clamp01((off - _s.pulseGone) / Mathf.Max(0.1f, _s.pulseWhole - _s.pulseGone)); if (close <= 0f) continue;   // one that ran past the view filled it (his note, 29 Dec)
                float end = Mathf.Clamp01(Mathf.Min(d, _length - d) / 5f); Vector3 size = new Vector3(_s.pulseSize.x, _s.pulseSize.x * (rail != null ? 0.4f : 1f), _s.pulseSize.y) * (2f * end * close);   // it grows out of one end and into the other
                Graphics.RenderMesh(_look, _s.pulse, 0, Matrix4x4.TRS(p, Quaternion.LookRotation(_way[i]), size));
            }
        }

        private void Look()
        {
            if (_view == null || !_view.isActiveAndEnabled || Time.time >= _viewAt) { _view = Camera.main; _viewAt = Time.time + 1f; }
            if (_view == null) { _near = false; _far = float.MaxValue; return; }
            Vector3 eye = _view.transform.position; float best = float.MaxValue; for (int i = 0; i < _at.Count; i++) { float d = (_at[i] - eye).sqrMagnitude; if (d < best) { best = d; _here = i; } }
            _far = Mathf.Sqrt(best); bool near = _far <= _s.seen; if (near && !_near) _back = _here > _at.Count / 2; _near = near;
            if (_far > _s.reach * 2.5f) _chimed = false; else if (_far <= _s.reach && !_chimed) { _chimed = true; if (_s.chime != null) { if (_bell == null) _bell = Ear("Chime", null, 0.75f, _s.reach * 4f); _bell.transform.position = _at[_here]; _bell.PlayOneShot(_s.chime, _s.chimeLoud); } }
        }

        private AudioSource Ear(string called, AudioClip plays, float high, float far)
        {
            var a = new GameObject(called).AddComponent<AudioSource>(); a.transform.SetParent(transform, false); a.playOnAwake = false; a.loop = plays != null; a.clip = plays; a.pitch = high;
            a.spatialBlend = 1f; a.dopplerLevel = 0f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 4f; a.maxDistance = far; return a;
        }

        private void Hum(float dt)
        {
            if (hum == null) return; bool heard = _far <= _s.hum; if (heard && _hum == null) _hum = Ear("Hum", hum, pitch, _s.hum * 1.2f); if (_hum == null) return;
            if (!heard) { if (_hum.isPlaying && _far > _s.hum * 1.3f) _hum.Stop(); return; }
            _hum.transform.position = Vector3.MoveTowards(_hum.transform.position, _at[_here], dt * 80f); if (!_hum.isPlaying) { _hum.transform.position = _at[_here]; _hum.Play(); }
            _hum.volume = _s.humLoud * loud;
        }
    }
}
