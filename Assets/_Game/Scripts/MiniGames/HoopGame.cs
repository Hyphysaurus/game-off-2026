using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The playroom's basketball hoop (D-0423). LIFE SIZE: E at the throw line starts a timed round: a light sweeps across the hoop,
    /// a press stops it (left and right), it sweeps front to back, a press shoots there. Near the middle goes in, a little long
    /// and straight goes in off the board, near the ring bounces out. THE TOY: dropping through the hoop itself is a slam dunk
    /// (<see cref="HoopRing"/>). The flight is drawn, not simulated: the pack's net is narrower than its ball, so a real ball
    /// sticks in it. Numbers, words, sounds: Resources/HoopSettings. Lander: Shift Jam > Mini Games > Land Hoop (D-0423).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class HoopGame : MonoBehaviour, IInteractable
    {
        private enum State { Idle, Across, Along, Flying, Done }
        public enum Shot { Clean, Board, Rim, Miss }

        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the ring; its forward points at the wall.")] private Transform ring;
        [SerializeField, Tooltip("Where the ball waits to be shot.")] private Transform hand;
        [SerializeField] private Rigidbody ball;
        [SerializeField, Tooltip("The sweeping light.")] private Transform marker;
        [SerializeField, Tooltip("From the ring's middle to the board, world units.")] private float toBoard = 12f;
        [SerializeField] private float ballRadius = 7.47f;

        private HoopSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private State _state;
        private Interactor _asked;
        private float _left, _sweep, _across;
        private int _baskets;
        private bool _ownsBall, _wasKinematic;
        private Vector3 _ballHome;
        private Quaternion _ballTurn;
        private Sequence _flight;

        private void Awake()
        {
            _s = HoopSettings.Load();
            _voice = new MiniGameVoice(gameObject);
            if (marker != null) marker.gameObject.SetActive(false);
        }

        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        private bool Playable => _s.on && ball != null && (!NetSession.InParty || _s.online);

        public string PromptFor(Interactor who) =>
            Playable && who != null && !session.Active && who.Shifter != null && who.Shifter.Size == ShiftSize.Kid && !who.Shifter.Shifting ? _s.prompt : "";

        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { TakeBall(); NewRound(); }
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_state == State.Done) { if (k.Confirm) NewRound(); return; }

            _left -= Time.deltaTime;
            _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_left)), "{0}");
            if (_state == State.Flying) return;   // the last ball in the air still counts
            if (_left <= 0f) { Finish(); return; }

            _sweep += Time.deltaTime / Mathf.Max(_s.quickestSweep, _s.sweepSeconds * Mathf.Pow(_s.quicker, _baskets));
            float at = (Mathf.PingPong(_sweep, 1f) * 2f - 1f) * _s.sweepWidth;
            Vector3 offset = _state == State.Across ? ring.right * at : ring.right * _across + ring.forward * at;
            marker.position = ring.position + offset + Vector3.up * 1.5f;
            if (!k.Confirm) return;
            if (_state == State.Across) { _across = at; _state = State.Along; _sweep = 0f; _voice.Play(_s.shoot, 0.6f, 1.3f); return; }
            Shoot(_across, at);
        }

        private void TakeBall()
        {
            _ownsBall = true; _wasKinematic = ball.isKinematic;
            _ballHome = ball.position; _ballTurn = ball.rotation;
            if (!ball.isKinematic) { ball.linearVelocity = Vector3.zero; ball.angularVelocity = Vector3.zero; }
            ball.isKinematic = true;
        }

        private void NewRound()
        {
            _baskets = 0; _left = _s.seconds;
            Ready();
            _hud.Show(string.Format(_s.title, 0), _s.aimKeys);
        }

        private void Ready()
        {
            _state = State.Across; _sweep = Random.value > 0.5f ? 0f : 1f;   // starts at a side, never over the hoop
            ball.transform.SetPositionAndRotation(hand.position, hand.rotation);
            marker.gameObject.SetActive(true);
        }

        /// <summary>What a shot that comes down this far right and this far long of the ring's middle does.</summary>
        public static Shot Judge(HoopSettings s, float right, float over)
        {
            float off = new Vector2(right, over).magnitude;
            if (off <= s.cleanWithin) return Shot.Clean;
            if (over > 0f && over <= s.bankUpTo && Mathf.Abs(right) <= s.cleanWithin) return Shot.Board;
            return off <= s.rimWithin ? Shot.Rim : Shot.Miss;
        }

        private void Shoot(float right, float over)
        {
            _state = State.Flying;
            marker.gameObject.SetActive(false);
            Shot shot = Judge(_s, right, over);
            Transform b = ball.transform;
            float floor = transform.position.y + ballRadius;
            Vector3 down = ring.position + ring.right * right + ring.forward * Mathf.Min(over, toBoard - ballRadius);
            _voice.Play(_s.shoot);
            _flight = DOTween.Sequence().SetLink(gameObject);
            if (shot == Shot.Clean || shot == Shot.Board)
            {
                if (shot == Shot.Board)
                {
                    Vector3 board = ring.position + ring.right * right + ring.forward * (toBoard - ballRadius) + Vector3.up * 11f;
                    _flight.Append(b.DOJump(board, _s.arc * 0.8f, 1, _s.flySeconds).SetEase(Ease.Linear));
                    _flight.AppendCallback(() => _voice.At(ring).Play(_s.rim));
                    _flight.Append(b.DOMove(ring.position + Vector3.up * 2f, 0.22f).SetEase(Ease.InSine));
                }
                else _flight.Append(b.DOJump(ring.position + (down - ring.position) * 0.3f, _s.arc, 1, _s.flySeconds).SetEase(Ease.Linear));
                _flight.AppendCallback(In);
                Vector3 under = ring.position; under.y = floor;
                _flight.Append(b.DOMove(under, 0.42f).SetEase(Ease.InQuad));
                _flight.AppendCallback(() => _voice.Play(_s.floor, 0.7f));
            }
            else
            {
                Vector3 land = down;
                if (shot == Shot.Miss) land.y = floor;
                _flight.Append(b.DOJump(land, shot == Shot.Miss ? _s.arc + 18f : _s.arc, 1, _s.flySeconds * (shot == Shot.Miss ? 1.2f : 1f)).SetEase(Ease.Linear));
                _flight.AppendCallback(() => _voice.Play(shot == Shot.Rim ? _s.rim : _s.floor));
                Vector3 outward = ring.right * right + ring.forward * over;
                outward = outward.sqrMagnitude < 0.01f ? -ring.forward : outward.normalized;
                if (Vector3.Dot(outward, ring.forward) > 0f) outward = Vector3.Reflect(outward, ring.forward);   // never through the wall
                Vector3 off = land + outward * 22f; off.y = floor;
                _flight.Append(b.DOJump(off, shot == Shot.Rim ? 7f : 5f, 1, 0.5f).SetEase(Ease.Linear));
                if (shot == Shot.Rim) _flight.AppendCallback(() => _voice.Play(_s.floor));
            }
            _flight.Insert(0f, b.DORotate(new Vector3(-360f, 0f, 0f), _s.flySeconds, RotateMode.LocalAxisAdd));
            _flight.AppendInterval(0.1f);
            _flight.OnComplete(() => { if (_left > 0f) Ready(); else Finish(); });
        }

        private void In()
        {
            _baskets++;
            _voice.At(ring).Good(_s.score, 1f, 1f + 0.04f * Mathf.Min(_baskets, 8));
            _hud.Show(string.Format(_s.title, _baskets), _s.aimKeys);
            if (_baskets == _s.starBaskets) Objectives.AwardStar(_s.star);
        }

        private void Finish()
        {
            _state = State.Done;
            marker.gameObject.SetActive(false);
            _voice.Good(_s.done);
            MiniGameScores.Keep("hoop", _baskets);
            string words = _baskets < _s.starBaskets && !Objectives.HasStar(_s.star)
                ? string.Format(_s.starHint, _baskets, _s.starBaskets) : string.Format(_s.over, _baskets, MiniGameScores.Best("hoop"));
            if (session.User != null) Toasts.ShowFor(session.User, words);
            _hud.Show(string.Format(_s.again, _baskets), _s.againKeys);
            PlayLog.Tell("hoop: a round of " + _baskets);
        }

        private void Stop()
        {
            _hud.Hide();
            if (marker != null) marker.gameObject.SetActive(false);
            if (_flight != null && _flight.IsActive()) _flight.Kill();
            _state = State.Idle;
            if (!_ownsBall || ball == null) return;
            _ownsBall = false;
            ball.transform.SetPositionAndRotation(_ballHome, _ballTurn);
            ball.isKinematic = _wasKinematic;
        }

        /// <summary>Something real came down through the ring (HoopRing): the toy, or the ball thrown by hand.</summary>
        public void CameThrough(Shifter toy)
        {
            if (!Playable || session.Active) return;
            _voice.At(ring).Good(_s.score);
            if (toy == null) { Toasts.Show(_s.basket); return; }
            Toasts.ShowFor(toy, _s.dunk, ToastKind.Got);
            MiniGameRewards.CoinsOnce("dunk", _s.dunkCoins);
            PlayLog.Tell("hoop: the toy dunked");
        }
        public Rigidbody Ball => ball;
        public bool Busy => _ownsBall;
    }
}
