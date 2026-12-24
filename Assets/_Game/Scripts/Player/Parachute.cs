using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy's parachute as it is seen (D-0571): the canopy out of the backpack, its lines in both hands. The Glider opens and folds
    /// it (Jump in the air, while there is no paper plane yet) and does the falling; this only shows it: the canopy snaps open over the
    /// hands, breathes, tips the way the stick steers it (the motor does the drifting: GlideSettings > Drifts), swings past and settles, and
    /// falls in on itself when it is let go. The hang is the rope's (RopeHang) with a hand on each side, through CarryPose: the hand on the
    /// inside of a turn pulls its line down, the legs trail behind. The canopy: Resources/Parachute > Plane Prefab, its origin where the lines meet the hands.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Parachute : MonoBehaviour, ICarryHands
    {
        private static readonly Vector3 Hands = new Vector3(0f, 1.62f, 0.1f);   // own units: between the two hands, over the head
        private const float Apart = 0.34f, OpenSeconds = 0.42f, FoldSeconds = 0.28f, HandsFade = 0.18f;
        private const float Tip = 24f, TrailPerSpeed = 0.9f, Breath = 0.025f, LineDown = 0.26f, LegsBack = 26f;   // degrees it tips at full stick, degrees a unit of speed leans it back again, own units the inside hand pulls, degrees

        private PlayerMotor _motor;
        private PlayerAnimation _animation;
        private PlayerBody _body;
        private CarryPose _pose;
        private Transform _rig;
        private bool _open, _posed;
        private float _at, _weight;
        private Vector2 _swing, _swingSpeed;
        private float _turn, _legs;   // -1..1: how hard it is steered to a side; the legs behind, degrees
        private Transform _hipL, _hipR; private Animator _boned;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>(); _animation = GetComponent<PlayerAnimation>(); _body = GetComponent<PlayerBody>();
        }

        private void OnDisable() { _open = false; _weight = 0f; if (_rig != null) _rig.gameObject.SetActive(false); }

        public void Open(GlideSettings look)
        {
            if (_rig == null && look != null && look.planePrefab != null)
            {
                _rig = Instantiate(look.planePrefab, transform, false).transform;
                _rig.name = "Parachute";
                foreach (Collider c in _rig.GetComponentsInChildren<Collider>(true)) Destroy(c);
                _rig.localPosition = Hands;
            }
            _open = true; _at = 0f; _swing = _swingSpeed = Vector2.zero; _turn = _legs = 0f;
            if (_rig != null) { _rig.localRotation = Quaternion.identity; _rig.localScale = new Vector3(0.12f, 0.5f, 0.12f); _rig.gameObject.SetActive(true); }
            Animator body = _body != null && _body.Animator != null ? _body.Animator : GetComponentInChildren<Animator>();
            CarryPose pose = CarryPose.On(body);
            if (pose != _pose && _pose != null) _pose.Remove(this);
            _pose = pose;
            if (_pose != null) _pose.Add(this);
            _posed = _animation != null && _animation.Has(PlayerAnimation.RopeHang);
            if (_posed) _animation.Play(PlayerAnimation.RopeHang, 1f);
        }

        public void Fold(string why)
        {
            if (!_open) return;
            _open = false; _at = 0f;
            if (_posed && _animation != null && _animation.Playing) { if (why == "landed") _animation.Resume(); else _animation.ResumeInto(PlayerAnimation.Air); }
            _posed = false;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _rig == null) return;
            _at += dt;
            _weight = Mathf.MoveTowards(_weight, _open ? 1f : 0f, dt / HandsFade);
            if (!_open)
            {
                if (!_rig.gameObject.activeSelf) return;
                float gone = Mathf.Clamp01(_at / FoldSeconds);
                _rig.localScale = new Vector3(1f - 0.85f * gone, Mathf.Max(0.05f, 1f - gone * gone), 1f - 0.85f * gone);
                _rig.localRotation = Quaternion.Euler(_swing.y - 70f * gone, 0f, _swing.x);
                if (gone >= 1f) _rig.gameObject.SetActive(false);
                return;
            }
            // open: up first, then wide, a little too far and back
            float t = Mathf.Clamp01(_at / OpenSeconds), wide = 1f + Mathf.Pow(2f, -9f * t) * Mathf.Sin((t * 9f - 0.75f) * Mathf.PI * 0.667f);
            wide = Mathf.Lerp(0.12f, wide, Mathf.Clamp01(t * 6f));
            float breath = 1f + Breath * Mathf.Sin(Time.time * 3.1f);
            _rig.localScale = new Vector3(wide * breath, Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(t * 3.5f)) / breath, wide * breath);
            // it tips where the stick steers it, and leans back a little against the wind of the drift
            float scale = Mathf.Max(1e-4f, _motor.Scale);
            Vector3 v = transform.InverseTransformDirection(_motor.Velocity) / scale;
            Vector3 push = _motor.Controls != null ? transform.InverseTransformDirection(_motor.Stick(_motor.Controls.Move)) : Vector3.zero;
            var want = new Vector2(-push.x * Tip + v.x * TrailPerSpeed, push.z * Tip - v.z * TrailPerSpeed);
            _turn = Mathf.Lerp(_turn, Mathf.Clamp(push.x * 1.4f, -1f, 1f), 1f - Mathf.Exp(-9f * dt));
            _legs = Mathf.Lerp(_legs, Mathf.Clamp(v.z / 9f, -0.4f, 1f) * LegsBack, 1f - Mathf.Exp(-4f * dt));
            _swingSpeed += ((want - _swing) * 26f - _swingSpeed * 4.2f) * dt;
            _swing += _swingSpeed * dt;
            _rig.localRotation = Quaternion.Euler(_swing.y, 0f, _swing.x + Mathf.Sin(Time.time * 1.7f) * 2f);
            Legs();
        }

        /// <summary>After the animator: the legs trail behind the drift.</summary>
        private void Legs()
        {
            Animator body = _body != null && _body.Animator != null ? _body.Animator : null;
            if (body == null || !body.isHuman) return;
            if (_boned != body) { _boned = body; _hipL = body.GetBoneTransform(HumanBodyBones.LeftUpperLeg); _hipR = body.GetBoneTransform(HumanBodyBones.RightUpperLeg); }
            if (_hipL == null || _hipR == null) return;
            Vector3 right = transform.right;
            _hipL.rotation = Quaternion.AngleAxis((_legs + Mathf.Sin(Time.time * 2.1f) * 3f) * _weight, right) * _hipL.rotation;
            _hipR.rotation = Quaternion.AngleAxis((_legs + Mathf.Sin(Time.time * 2.1f + 1.1f) * 3f) * _weight, right) * _hipR.rotation;
        }

        // ---------- the hands, one on each side (CarryPose) ----------

        public float CarryWeight => _weight;

        public bool CarryGoals(out HandGoal right, out HandGoal left)
        {
            right = left = default;
            if (_weight <= 0f) return false;
            Vector3 up = _rig != null ? _rig.up : transform.up, side = transform.right;
            right = new HandGoal { palm = transform.TransformPoint(Hands + Vector3.right * Apart * 0.5f + Vector3.down * (LineDown * Mathf.Max(0f, _turn))), fingers = (up + transform.forward * 0.4f).normalized, normal = -side };
            left = new HandGoal { palm = transform.TransformPoint(Hands - Vector3.right * Apart * 0.5f + Vector3.down * (LineDown * Mathf.Max(0f, -_turn))), fingers = (up + transform.forward * 0.4f).normalized, normal = side };
            return true;
        }
    }
}
