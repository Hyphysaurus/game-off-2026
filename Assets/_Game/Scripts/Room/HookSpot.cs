using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A place made for the grappling hook (D-0575), his "make sure youre setting up bespoke grappling hook locations": a peg of the coat
    /// stand, a bauble, the cord of a lamp, the crane on the castle. His Goblin Adventure's HookPoint, with this house's things. Of all there
    /// is to hold near the middle of the view the hook takes these first (Grapple), from further off than a bare wall, and from the ground too.
    /// - Swing: the toy hangs from it. Up: it is hauled up and over onto Land.
    /// - Gives Way: it holds only so long and shakes before it goes; then what it hangs on drops off, and is back a little later.
    /// - Leans: what it sits on bends towards the toy's weight.
    /// A glint tells it from the rest once the toy has the hook. The point is wherever this object is: it may move (HookRide, a fan's blade).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HookSpot : MonoBehaviour
    {
        public enum Kind { Swing, Up }

        [SerializeField, Tooltip("Swing: the toy hangs from it. Up: it is hauled up and over onto Land.")] private Kind kind;
        [SerializeField, Tooltip("Up: where its feet end, on something to stand on.")] private Transform land;
        [SerializeField, Tooltip("Up: the edge it comes over on the way there. None: the hook finds it by itself.")] private Transform edge;
        [SerializeField, Min(5f), Tooltip("How far off the hook gets it, in the toy's own units (a wall holds up to 56).")] private float reach = 80f;
        [SerializeField, Min(0f), Tooltip("Swing: how long the rope ends up. 0 = the hook's own length. Never so long that the feet drag.")] private float rope;

        [Header("It does not hold for ever")]
        [SerializeField, Min(0f), Tooltip("It gives way this many seconds after the toy hangs from it. 0 = it holds.")] private float givesWay;
        [SerializeField, Tooltip("What drops off then (this spot is on it).")] private Transform falls;
        [SerializeField, Min(0.5f), Tooltip("Seconds until it is back.")] private float backAfter = 4f;

        [Header("It bends")]
        [SerializeField, Tooltip("This tips towards the toy while it hangs here; its own middle is the foot.")] private Transform leans;
        [SerializeField, Range(0f, 25f)] private float lean = 3f;

        [Header("Look")]
        [SerializeField, Tooltip("A twinkle here once the toy has the hook.")] private bool glints = true;

        public static readonly List<HookSpot> All = new List<HookSpot>();
        private static Mesh _quad;

        private Transform _who, _glint;
        private bool _off, _falling, _hung;
        private float _since, _fallSpeed, _fellAt, _phase, _leanSpeed, _leanNow;
        private Vector3 _home, _size, _axis = Vector3.right;
        private Quaternion _turn, _upright;

        public bool Stands => kind == Kind.Up;
        public float Reach => reach;
        public float Rope => rope;
        /// <summary>It shakes before it goes: no way anywhere, so the swing takes no notice.</summary>
        public bool Shakes => givesWay > 0f;
        public Vector3 Point => transform.position;
        public Vector3 Land => land != null ? land.position : transform.position;
        /// <summary>The edge on the way to Land, when one is given.</summary>
        public bool Edge(out Vector3 at) { at = edge != null ? edge.position : default; return edge != null; }
        /// <summary>There to be held right now.</summary>
        public bool Open => isActiveAndEnabled && !_off;
        /// <summary>A toy hangs from it.</summary>
        public bool Held => _who != null;
        /// <summary>What it is on has got where it was going: the hook lets go.</summary>
        public bool Frees { get; private set; }
        /// <summary>With this push then, in the toy's own units a second (none: a little hop the way it was going).</summary>
        public Vector3 Throw { get; private set; }
        /// <summary>The hook bit (true) or let go (false).</summary>
        public event Action<bool> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { All.Clear(); _quad = null; }

        private void Awake()
        {
            _phase = Mathf.Repeat(transform.position.x * 0.37f + transform.position.z * 0.23f, 3f);
            if (falls != null) { _home = falls.localPosition; _turn = falls.localRotation; _size = falls.localScale; }
            if (leans != null) _upright = leans.rotation;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() { All.Remove(this); Loosed(); if (_glint != null) _glint.gameObject.SetActive(false); }

        internal void Bitten(Transform who) { _who = who; _since = Time.time; _hung = false; Frees = false; Changed?.Invoke(true); }
        /// <summary>The rope is wound in: from now on it counts down, if it does not hold for ever.</summary>
        internal void Hung() { if (_hung) return; _hung = true; _since = Time.time; }
        internal void Loosed() { if (_who == null) return; _who = null; Frees = false; Settle(); Changed?.Invoke(false); }
        /// <summary>Lets the toy go (the end of a ride).</summary>
        public void Free(Vector3 push = default) { if (!Held) return; Throw = push; Frees = true; }

        private void Update()
        {
            if (_falling) Fall();
            else if (Held && givesWay > 0f) Hold();
            if (leans != null) Bend();
        }

        private void LateUpdate() => Glint();

        // ---------- it gives way ----------

        private void Hold()
        {
            if (!_hung && Time.time - _since < 4f) return;   // the toy is still on its way up
            float k = (Time.time - _since) / givesWay;
            if (k < 0.45f || falls == null) { if (k >= 1f) Drop(); return; }
            float hard = Mathf.InverseLerp(0.45f, 1f, k);
            falls.localRotation = _turn * Quaternion.Euler(Mathf.Sin(Time.time * 61f) * 7f * hard, 0f, Mathf.Sin(Time.time * 47f) * 9f * hard);
            if (k >= 1f) Drop();
        }

        private void Settle() { if (falls != null && !_falling && !_off) falls.localRotation = _turn; }

        private void Drop()
        {
            _off = true; _falling = true; _fellAt = Time.time; _fallSpeed = 0f;
            GrappleSettings s = GrappleSettings.Load();
            if (s != null && s.twang != null) AudioSource.PlayClipAtPoint(s.twang, transform.position, 0.7f);
        }

        private void Fall()
        {
            float t = Time.time - _fellAt;
            if (t < 1.6f)
            {
                if (falls == null) return;
                _fallSpeed += 30f * Time.deltaTime;
                falls.position += Vector3.down * (_fallSpeed * Time.deltaTime);
                falls.Rotate(0f, 0f, 200f * Time.deltaTime, Space.Self);
                if (t > 1.1f) falls.localScale = _size * Mathf.InverseLerp(1.6f, 1.1f, t);
                return;
            }
            if (t < 1.6f + backAfter) return;
            float back = Mathf.Clamp01((t - 1.6f - backAfter) / 0.35f);
            if (falls != null) { falls.localPosition = _home; falls.localRotation = _turn; falls.localScale = _size * Mathf.SmoothStep(0f, 1f, back); }
            if (back >= 1f) { _off = false; _falling = false; }
        }

        // ---------- it bends ----------

        private void Bend()
        {
            if (Held)
            {
                Vector3 to = _who.position - leans.position; to.y = 0f;
                if (to.sqrMagnitude > 0.25f) _axis = Vector3.Slerp(_axis, Vector3.Cross(Vector3.up, to.normalized), 1f - Mathf.Exp(-5f * Time.deltaTime)).normalized;
            }
            else if (Mathf.Abs(_leanNow) < 0.01f && Mathf.Abs(_leanSpeed) < 0.01f) return;
            float dt = Mathf.Min(Time.deltaTime, 0.03f);
            _leanSpeed += ((Held ? lean : 0f) - _leanNow) * 55f * dt; _leanSpeed *= Mathf.Exp(-3.2f * dt); _leanNow += _leanSpeed * dt;
            leans.rotation = Quaternion.AngleAxis(_leanNow, _axis) * _upright;
        }

        // ---------- the glint ----------

        private void Glint()
        {
            Grapple hook = glints ? Grapple.Local : null;
            GrappleSettings s = hook != null ? hook.Settings : null;
            Camera eye = null;
            bool show = s != null && s.glintMaterial != null && Open && !_falling && hook.Owned && !Held && hook.Scale < 3f
                && (transform.position - hook.transform.position).sqrMagnitude < reach * reach * 3.2f && (eye = Camera.main) != null;
            if (!show) { if (_glint != null && _glint.gameObject.activeSelf) _glint.gameObject.SetActive(false); return; }
            if (_glint == null) _glint = MakeGlint(s.glintMaterial);
            if (!_glint.gameObject.activeSelf) _glint.gameObject.SetActive(true);
            Vector3 back = eye.transform.position - transform.position; float far = back.magnitude;
            float beat = Mathf.Repeat(Time.time * 0.55f + _phase, 1f), pulse = beat < 0.34f ? Mathf.Sin(beat / 0.34f * Mathf.PI) : 0f;
            float wide = s.glintSize * Mathf.Clamp(far / 34f, 0.7f, 2.6f) * (0.5f + 0.75f * pulse);   // much the same size from near and far
            _glint.position = transform.position + (far > 0.01f ? back / far : Vector3.up) * Mathf.Min(1.1f, far * 0.3f);
            _glint.rotation = eye.transform.rotation * Quaternion.Euler(0f, 0f, 20f * pulse);
            Vector3 mine = transform.lossyScale; float unit = Mathf.Max(1e-3f, Mathf.Abs(mine.x));
            _glint.localScale = Vector3.one * (wide / unit);
        }

        private Transform MakeGlint(Material material)
        {
            if (_quad == null)
            {
                _quad = new Mesh { name = "Glint", hideFlags = HideFlags.DontSave };
                _quad.SetVertices(new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) });
                _quad.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
                _quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
                _quad.RecalculateBounds();
            }
            var go = new GameObject("Glint") { layer = 2 };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.78f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, 0.8f);
            if (kind == Kind.Up && land != null) { Gizmos.DrawLine(transform.position, land.position); Gizmos.DrawWireCube(land.position + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f)); }
        }
    }
}
