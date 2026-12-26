using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ShiftJam
{
    /// <summary>A stationary dragon's mounted animation preview. The saddle follows the animated chest; the player keeps their own scale.</summary>
    [DisallowMultipleComponent]
    public sealed class DragonSaddle : MonoBehaviour, IInteractable
    {
        [SerializeField] private Animator dragon;
        [SerializeField] private Transform saddle;
        [SerializeField] private Transform perch;
        [SerializeField] private AnimationClip seatedPose;
        [SerializeField, Min(0f)] private float seatedPoseTime = 0.5f;
        [SerializeField, Min(0.1f)] private float takeoffSeconds = 0.8f, landingSeconds = 0.8f;
        [SerializeField, Min(0f)] private float hoverHeight = 1.5f;

        private static readonly int Idle = Animator.StringToHash("Idle");
        private static readonly int TakeOff = Animator.StringToHash("Take Off");
        private static readonly int Hover = Animator.StringToHash("Fly Float");
        private static readonly int Land = Animator.StringToHash("Land");
        private enum Phase { Idle, Takeoff, Hovering, Landing }
        private Phase _phase;
        private PlayerMotor _motor;
        private Interactor _rider;
        private PlayerInput _input;
        private CharacterController _capsule;
        private Shifter _shifter;
        private PlayableGraph _pose;
        private Vector3 _returnPoint, _perchRest, _seatedHips;
        private Quaternion _returnTurn;
        private float _elapsed;
        public bool Occupied => _rider != null;

        private void Awake()
        {
            if (perch != null) _perchRest = perch.localPosition;
        }

        public string PromptFor(Interactor who)
        {
            if (who == null || Occupied || dragon == null || saddle == null || perch == null || seatedPose == null || !GameMode.OnFoot || NetSession.InParty) return null;
            return who.Shifter != null && who.Shifter.Size == ShiftSize.Toy ? "Ride dragon" : "Shift to toy size to ride";
        }

        public void Interact(Interactor who)
        {
            if (PromptFor(who) != "Ride dragon" || who.Shifter.Shifting || !who.TryGetComponent(out PlayerMotor motor) || !motor.isActiveAndEnabled
                || motor.Pull.HasValue || motor.HoldAt.HasValue || motor.Glide != null || !who.TryGetComponent(out PlayerInput input)
                || !who.TryGetComponent(out CharacterController capsule) || !capsule.enabled || !who.TryGetComponent(out PlayerBody body)
                || body.Animator == null || !body.Animator.isHuman) return;
            if (who.TryGetComponent(out Carrier carrier) && carrier.Held != null) return;

            _motor = motor; _rider = who; _input = input; _capsule = capsule; _shifter = who.Shifter;
            _returnPoint = who.transform.position; _returnTurn = who.transform.rotation;
            _pose = PlayableGraph.Create("Dragon seated pose");
            _pose.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var clip = AnimationClipPlayable.Create(_pose, seatedPose);
            clip.SetApplyFootIK(false);
            clip.SetTime(Mathf.Clamp(seatedPoseTime, 0f, seatedPose.length));
            clip.SetSpeed(0);
            AnimationPlayableOutput.Create(_pose, "Rider", body.Animator).SetSourcePlayable(clip);
            _pose.Play();
            _pose.Evaluate(0f);
            Transform hips = body.Animator.GetBoneTransform(HumanBodyBones.Hips);
            _seatedHips = hips != null ? Quaternion.Inverse(who.transform.rotation) * (hips.position - who.transform.position) : Vector3.zero;
            who.enabled = false;
            _motor.enabled = false;
            _capsule.enabled = false;
            _input.Interact += RequestLanding;
            _shifter.ShiftStarted += OnShift;
            _motor.Warped += OnWarp;
            SetPhase(Phase.Takeoff);
            FollowSaddle();
        }

        private void Update()
        {
            if (_phase == Phase.Idle) return;
            if (!Occupied || !GameMode.OnFoot) { EndRide(Occupied); return; }
            _elapsed += Time.deltaTime;
            if (_phase == Phase.Takeoff)
            {
                SetHeight(Mathf.SmoothStep(0f, hoverHeight, _elapsed / takeoffSeconds));
                if (_elapsed >= takeoffSeconds) SetPhase(Phase.Hovering);
            }
            else if (_phase == Phase.Landing)
            {
                SetHeight(Mathf.SmoothStep(hoverHeight, 0f, _elapsed / landingSeconds));
                if (_elapsed >= landingSeconds) EndRide(true);
            }
        }

        private void LateUpdate()
        {
            if (Occupied) FollowSaddle();
        }

        private void FollowSaddle()
        {
            Quaternion heading = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            _rider.transform.SetPositionAndRotation(saddle.position - heading * _seatedHips, heading);
        }

        private void SetHeight(float height) => perch.localPosition = _perchRest + Vector3.up * height;
        private void RequestLanding() { if (_phase == Phase.Hovering) SetPhase(Phase.Landing); }
        private void OnShift(ShiftSize target) => EndRide(true);
        private void OnWarp(Vector3 position, Quaternion rotation) => EndRide(false);
        private void OnDisable() { if (_phase != Phase.Idle) EndRide(Occupied); }

        private void SetPhase(Phase phase)
        {
            _phase = phase;
            _elapsed = 0f;
            int state = phase == Phase.Takeoff ? TakeOff : phase == Phase.Hovering ? Hover : phase == Phase.Landing ? Land : Idle;
            if (dragon != null && dragon.isActiveAndEnabled && dragon.HasState(0, state)) dragon.CrossFadeInFixedTime(state, 0.12f, 0);
        }

        private void EndRide(bool returnToGround)
        {
            if (_input != null) _input.Interact -= RequestLanding;
            if (_shifter != null) _shifter.ShiftStarted -= OnShift;
            if (_motor != null) _motor.Warped -= OnWarp;
            if (_pose.IsValid()) _pose.Destroy();
            if (returnToGround && _rider != null) _rider.transform.SetPositionAndRotation(_returnPoint, _returnTurn);
            if (_capsule != null) _capsule.enabled = true;
            if (_motor != null) _motor.enabled = true;
            if (_rider != null) _rider.enabled = true;
            _rider = null; _motor = null; _input = null; _capsule = null; _shifter = null;
            if (perch != null) SetHeight(0f);
            SetPhase(Phase.Idle);
        }
    }
}
