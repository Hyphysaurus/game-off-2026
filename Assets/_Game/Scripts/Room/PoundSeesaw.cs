using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0660: a ruler over an eraser with an apple on the low end. Pound the high end: the apple flies up, and when it comes down on its own end again, whoever
    /// still stands on the other is thrown up in turn. Again as often as he likes.</summary>
    public sealed class PoundSeesaw : PoundTarget
    {
        [SerializeField, Tooltip("Turns about its own z.")] private Transform plank; [SerializeField, Tooltip("Tilt while the load's end is down.")] private float tilt = 9f; [SerializeField] private float half = 8f, wide = 1.6f;
        [SerializeField, Tooltip("Lies on the end at +x of the plank.")] private Transform load; [SerializeField, Min(1f)] private float loadHigh = 9f, throws = 13f; [SerializeField, Min(1f)] private float gravity = 26f;
        [SerializeField] private AudioClip[] flings = new AudioClip[0]; [SerializeField, Range(0f, 1f)] private float flingsLoud = 0.7f;
        private enum Now { Rests, Flies } private Now _now; private float _at, _angle, _goal; private Vector3 _lies; private Quaternion _turn; private PlayerMotor _who;
        /// <summary>Times it threw somebody (for checks).</summary>
        public int Threw { get; private set; }

        private float Airs => 2f * Mathf.Sqrt(2f * loadHigh / gravity);
        private void Awake() { _angle = _goal = tilt; _lies = load.localPosition; _turn = load.localRotation; }

        protected override void Struck(PlayerMotor who, Vector3 at) { _who = who; _now = Now.Flies; _at = Time.time; _goal = -tilt; }

        private void FixedUpdate()
        {
            if (Mathf.Abs(_angle - _goal) > 0.01f) { _angle = Mathf.MoveTowards(_angle, _goal, 190f * Time.fixedDeltaTime); plank.localRotation = Quaternion.Euler(0f, 0f, -_angle); }
            if (_now != Now.Flies) return; float t = Time.time - _at;
            if (t < Airs) { load.localPosition = _lies + Vector3.up * (Mathf.Sqrt(2f * loadHigh * gravity) * t - 0.5f * gravity * t * t); load.localRotation = _turn * Quaternion.Euler(300f * t, 0f, 200f * t); return; }
            _now = Now.Rests; load.localPosition = _lies; load.localRotation = _turn; _goal = tilt;
            if (_who != null && On(_who.transform.position, _who.Scale)) { Threw++; if (_who.TryGetComponent(out Respawn soft)) soft.SoftLandingOnce(); _who.Launch(throws); Say(flings, flingsLoud, 1f, _who.transform.position); Playtest.PlayLog.Tell("seesaw: thrown up"); }
            Again();
        }

        /// <summary>He is still on the end he pounded.</summary>
        private bool On(Vector3 at, float s) { Vector3 p = transform.InverseTransformPoint(at); return p.x < -half * 0.25f && p.x > -half - 0.6f * s && Mathf.Abs(p.z) < wide + 0.4f * s && p.y > -0.5f * s && p.y < 3.2f * s; }
    }
}
