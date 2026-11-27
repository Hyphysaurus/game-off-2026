using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Use the existing Interact action to aim, roll and re-rack; never takes input or camera ownership.</summary>
    [DisallowMultipleComponent]
    public sealed class HouseSkittles : MonoBehaviour, IInteractable
    {
        private const string ResetPrompt = "Reset skittles";
        private const string CancelPrompt = "Cancel roll and reset";
        private const string ResultTitle = "Skittles";
        private const float FlatHeadingMinimum = 0.001f;
        private const float PreviewHeight = 0.24f;
        private const float PreviewWidth = 0.34f;
        private const float PreviewDash = 0.22f;
        private const float PreviewRing = 0.75f;
        private const float SettleHold = 0.25f;
        private static readonly Color AimColor = new Color(0.36f, 0.96f, 0.84f, 1f);

        [SerializeField, Tooltip("Rack and coordinate frame for this launch spot.")] private HouseSkittlesRack rack;
        [SerializeField, Tooltip("Allowed kid foot positions, in lane-local coordinates just behind the mat.")] private Bounds standingArea;

        private enum State { Idle, Aiming, Rolling, Result }
        private State _state;
        private HouseSkittlesSettings _settings;
        private Interactor _owner;
        private PlayerInput _ownerInput;
        private PlayerMoves _ownerMoves;
        private Camera _view;
        private GameMode.Mode _startMode;
        private ArcPreview _preview;
        private readonly List<Vector3> _aimPath = new List<Vector3>(2) { Vector3.zero, Vector3.zero };
        private float _rollTime, _stillTime;
        private string _resultPrompt;

        private void Awake() => _settings = HouseSkittlesSettings.Load();

        /// <summary>Offers the next step to a local, stable kid at the approach end of the mat.</summary>
        public string PromptFor(Interactor who)
        {
            if (!CanUse(who)) return "";
            if (_state != State.Idle && (_owner != who || _startMode != GameMode.Current)) return "";
            switch (_state)
            {
                case State.Aiming: return TryAim(out _) ? _settings.rollPrompt : _settings.turnPrompt;
                case State.Rolling: return CancelPrompt;
                case State.Result: return _resultPrompt;
                default: return _settings.aimPrompt;
            }
        }

        /// <summary>Enters aim, commits the current line, or resets without changing the player's controls.</summary>
        public void Interact(Interactor who)
        {
            if (!CanUse(who)) return;
            if (_state != State.Idle && (_owner != who || _startMode != GameMode.Current)) return;
            PlayerInput input = who.GetComponent<PlayerInput>();
            PlayerMoves moves = who.GetComponent<PlayerMoves>();
            if (input == null || !input.isActiveAndEnabled || (moves != null && !moves.Free)) return;

            switch (_state)
            {
                case State.Idle:
                    Camera view = PlayerSlot.ViewFor(who);
                    if (view == null || !view.isActiveAndEnabled) return;
                    _owner = who;
                    _ownerInput = input;
                    _ownerMoves = moves;
                    _view = view;
                    _startMode = GameMode.Current;
                    _state = State.Aiming;
                    if (_preview == null) _preview = ArcPreview.For(transform);
                    Toasts.ShowFor(who, _settings.aimTip, ToastKind.Tip, ResultTitle);
                    break;
                case State.Aiming:
                    if (!TryAim(out Vector3 direction)) return;
                    if (_preview != null) _preview.Hide();
                    _rollTime = _stillTime = 0f;
                    rack.Launch(direction, Mathf.Max(1f, _settings.launchSpeed));
                    _state = State.Rolling;
                    break;
                default:
                    ResetRound();
                    break;
            }
        }

        private bool CanUse(Interactor who)
        {
            if (!isActiveAndEnabled || _settings == null || !_settings.on || rack == null || !rack.Ready || who == null ||
                NetSession.InParty || !GameMode.OnFoot || Driving.Vehicle != null || Time.timeScale <= 0f ||
                PauseMenu.IsOpen || DebugConsole.IsOpen || TitleMenu.IsOpen || KeyHelp.IsOpen || Opening.Playing) return false;
            Shifter shifter = who.Shifter;
            if (shifter == null || shifter.Size != ShiftSize.Kid || shifter.Shifting) return false;
            Vector3 feet = who.transform.position;
            if (GameMode.Current == GameMode.Mode.FirstPerson)
            {
                FirstPersonMode firstPerson = FirstPersonMode.Active;
                FirstPersonBody body = firstPerson != null ? firstPerson.Body : null;
                if (body != null && !body.Riding && body.Owner == who.transform) feet = body.transform.position;
            }
            return standingArea.Contains(rack.transform.InverseTransformPoint(feet));
        }

        private bool TryAim(out Vector3 direction)
        {
            Transform lane = rack.transform;
            direction = lane.forward;
            if (_view == null || !_view.isActiveAndEnabled) return false;
            Vector3 looking = Vector3.ProjectOnPlane(_view.transform.forward, lane.up);
            if (looking.sqrMagnitude < FlatHeadingMinimum && _owner != null)
                looking = Vector3.ProjectOnPlane(_owner.transform.forward, lane.up);
            if (looking.sqrMagnitude < FlatHeadingMinimum) return false;
            float angle = Vector3.SignedAngle(lane.forward, looking, lane.up);
            if (Mathf.Abs(angle) > _settings.lookHalfAngle) return false;
            direction = Quaternion.AngleAxis(Mathf.Clamp(angle, -_settings.aimHalfAngle, _settings.aimHalfAngle), lane.up) * lane.forward;
            return true;
        }

        private void Update()
        {
            if (_state == State.Idle) return;
            if (!CanUse(_owner) || _ownerInput == null || !_ownerInput.isActiveAndEnabled || _startMode != GameMode.Current ||
                _view == null || !_view.isActiveAndEnabled || (_ownerMoves != null && _ownerMoves.Current == PlayerMoves.Move.Dead))
            {
                ResetRound();
                return;
            }
            if (_state != State.Rolling) return;

            _rollTime += Time.deltaTime;
            _stillTime = rack.Settled() ? _stillTime + Time.deltaTime : 0f;
            if (_rollTime < _settings.earliestScore || (_stillTime < SettleHold && _rollTime < _settings.latestScore)) return;

            int fallen = rack.Finish(_settings.fallenAngle);
            string score = $"{fallen}/{rack.PinCount} pins down";
            _resultPrompt = $"{ResetPrompt} · {score}";
            Toasts.ShowFor(_owner, score, fallen == rack.PinCount ? ToastKind.Got : ToastKind.Tip, ResultTitle);
            _state = State.Result;
        }

        private void LateUpdate()
        {
            if (_state != State.Aiming || _preview == null) return;
            if (!TryAim(out Vector3 direction)) { _preview.Hide(); return; }
            Transform lane = rack.transform;
            Vector3 head = rack.HeadPosition;
            Vector3 start = rack.BallPosition + lane.up * Vector3.Dot(head - rack.BallPosition, lane.up);
            float distance = Vector3.Dot(head - start, lane.forward) / Vector3.Dot(direction, lane.forward);
            Vector3 lifted = lane.up * PreviewHeight;
            _aimPath[0] = start + lifted;
            _aimPath[1] = start + direction * distance + lifted;
            _preview.Show(_aimPath, PreviewWidth, AimColor, PreviewDash, _aimPath[1], lane.up, PreviewRing, AimColor);
        }

        private void OnDisable() => ResetRound();

        private void ResetRound()
        {
            if (_preview != null) _preview.Hide();
            if (_state != State.Idle && rack != null) rack.ResetPieces();
            _state = State.Idle;
            _owner = null;
            _ownerInput = null;
            _ownerMoves = null;
            _view = null;
            _resultPrompt = null;
        }
    }
}
