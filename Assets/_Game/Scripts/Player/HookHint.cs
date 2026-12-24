using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0577, his "i wasnt sure where to find the hookshot": a toy without a hook thinks aloud (D-0253) where one is to be found. When it
    /// looks at something made for the hook (HookSpot) from near enough, or presses the hook's key in the air with nothing to fire.
    /// Seldom: minutes apart, and once for each thing. The words, and which place is near where: Resources/Grapple. Added by Grapple.
    /// </summary>
    public sealed class HookHint : MonoBehaviour
    {
        private const float Look = 0.7f, Off = 32f;      // seconds between looks; degrees from the middle of the view
        private const float AfterKey = 12f;

        private Grapple _hook;
        private PlayerInput _input;
        private PlayerMotor _motor;
        private Shifter _shifter;
        private readonly HashSet<HookSpot> _told = new HashSet<HookSpot>();
        private float _nextLook, _next, _nextKey;

        /// <summary>What it said last (for the checks).</summary>
        internal string Last { get; private set; } = "";

        private void Awake()
        {
            _hook = GetComponent<Grapple>(); _motor = GetComponent<PlayerMotor>(); _shifter = GetComponent<Shifter>();
            _input = _motor != null && _motor.Controls != null ? _motor.Controls : GetComponent<PlayerInput>();
            _next = Time.time + 6f;                      // not over the first words of a game
        }

        private void OnEnable() { if (_input != null) _input.BlockPressed += OnKey; }
        private void OnDisable() { if (_input != null) _input.BlockPressed -= OnKey; }

        private bool Wants => _hook != null && Grapple.Local == _hook && !_hook.Owned && _hook.Settings != null && _hook.Settings.hints.Length > 0 && _motor != null && _motor.isActiveAndEnabled
            && (_shifter == null || (_shifter.Size == ShiftSize.Toy && !_shifter.Shifting)) && GameMode.OnFoot && !_motor.InFlat && MiniGameSession.Sitting == null && HouseMapState.ActiveGameplay;

        // The hook's key in the air: that is what it is for.
        private void OnKey()
        {
            if (Time.time < _nextKey || _motor == null || _motor.Grounded || !Wants) return;
            _nextKey = Time.time + AfterKey;
            Think(_hook.Settings.hintKey);
        }

        private void Update()
        {
            if (Time.time < _nextLook) return;
            _nextLook = Time.time + Look;
            if (Time.time < _next || !_motor.Grounded || !Wants || _motor.View == null) return;
            GrappleSettings s = _hook.Settings;
            HookSpot near = null; float best = s.hintNear;
            Vector3 eye = _motor.View.position, ahead = _motor.View.forward, me = transform.position;
            foreach (HookSpot spot in HookSpot.All)
            {
                if (!spot.Open || _told.Contains(spot)) continue;
                float far = Vector3.Distance(spot.Point, me);
                if (far > best || Vector3.Angle(ahead, spot.Point - eye) > Off) continue;
                if (!Clear(eye, spot.Point) && !Clear(me + Vector3.up * 12f, spot.Point)) continue;   // over a chopping block, not through a wall
                near = spot; best = far;
            }
            if (near == null) return;
            _told.Add(near);
            _next = Time.time + s.hintEvery;
            Think(s.hintSeen);
        }

        private bool Clear(Vector3 from, Vector3 to) => !Physics.Linecast(from, to, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || (hit.point - to).sqrMagnitude < 9f || hit.transform.IsChildOf(transform);

        private void Think(string first)
        {
            string where = Where(transform.position);
            Last = string.IsNullOrWhiteSpace(first) ? where : string.IsNullOrWhiteSpace(where) ? first : first + " " + where;
            Toasts.Say(Last, SayStyle.Default);
        }

        /// <summary>The words for where the toy stands: the first box that holds it, else the one without a box.</summary>
        internal string Where(Vector3 at)
        {
            foreach (GrappleSettings.Hint h in _hook.Settings.hints)
                if (h != null && (h.size == Vector3.zero || new Bounds(h.centre, h.size).Contains(at))) return h.words;
            return "";
        }
    }
}
