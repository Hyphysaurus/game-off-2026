using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0637: a lift for toy cars, the way down of the road loop. A driven car that stops on the platform is held there and set
    /// straight, the platform sinks <see cref="drop"/>, turning half round on the way so the car faces out again, and lets it go
    /// at the bottom. Once the car has driven off, it comes back up empty. Whoever stands on it rides along; it waits when
    /// something is under it. It stays up, shut, until the star gate it belongs to has opened. F9 puts it back at the top.
    /// </summary>
    public sealed class CarLift : MonoBehaviour, IResettable
    {
        private enum Stage { Top, Down, Bottom, Up }

        [SerializeField, Tooltip("What moves: a kinematic body with the platform's shape.")] private Rigidbody platform;
        [SerializeField, Tooltip("The middle of the platform's floor, a child of the platform; its forward is the way a car drives on.")] private Transform deck;
        [SerializeField, Tooltip("The pole that carries it: its foot stays, its height follows the platform. May be empty.")] private Transform pole;
        [SerializeField, Tooltip("Half the platform's floor, across and along (world units).")] private Vector2 half = new Vector2(4f, 6f);
        [SerializeField, Min(0f), Tooltip("How far down it goes.")] private float drop = 160f;
        [SerializeField, Min(0.5f), Tooltip("Seconds for one way.")] private float seconds = 7f;
        [SerializeField, Tooltip("The share of the way down during which it turns half round (clear of the shaft at both ends).")] private Vector2 turnBetween = new Vector2(0.3f, 0.85f);
        [SerializeField, Min(0f), Tooltip("A car slower than this, in the middle of the platform, is taken.")] private float takeSpeed = 6f;
        [SerializeField, Min(0.05f), Tooltip("Seconds to set the car straight.")] private float straighten = 0.5f;
        [SerializeField, Min(0f), Tooltip("Seconds it waits empty at the bottom before it comes back up.")] private float wait = 1.5f;
        [SerializeField, Tooltip("Shut until this star gate has opened. Empty: always in use.")] private StarGate gate;

        private static readonly Collider[] Hits = new Collider[24];
        private Stage _stage;
        private Vector3 _topAt; private Quaternion _topTurn;
        private float _way, _held, _empty;   // 0 at the top, 1 at the bottom
        private ArcadeCar _car;
        private Vector3 _carAt; private Quaternion _carTurn;   // the car in the platform's own space, as it was taken
        private float _poleFoot, _poleHigh, _poleScale;

        /// <summary>The star gate has opened: the lift is in use.</summary>
        public bool Unlocked => gate == null || gate.IsOpen;
        /// <summary>It stands at the top, free for a car.</summary>
        public bool Ready => Unlocked && _stage == Stage.Top;

        private void Awake()
        {
            _topAt = platform.position; _topTurn = platform.rotation;
            if (pole == null) return;
            _poleFoot = pole.position.y; _poleHigh = platform.position.y - _poleFoot; _poleScale = pole.localScale.y;
        }

        private void OnDisable() => LetGo();

        public void ResetState()
        {
            LetGo();
            _stage = Stage.Top; _way = _held = _empty = 0f;
            platform.position = _topAt; platform.rotation = _topTurn;
            platform.transform.SetPositionAndRotation(_topAt, _topTurn);
        }

        private void LetGo()
        {
            if (_car != null && _car.Parked) _car.Park(false);
            _car = null;
        }

        private void FixedUpdate()
        {
            switch (_stage)
            {
                case Stage.Top:
                    if (Unlocked) Take(CarOnDeck());
                    break;
                case Stage.Down:
                    if (_car == null) { _stage = Stage.Up; break; }   // it is gone (Build Mode, a body swap): nothing to carry
                    _held += Time.fixedDeltaTime;
                    if (_held >= straighten && !Under()) _way = Mathf.Min(1f, _way + Time.fixedDeltaTime / seconds);
                    Move();
                    if (_way >= 1f) { LetGo(); _stage = Stage.Bottom; _empty = 0f; }
                    break;
                case Stage.Bottom:
                    _empty = CarOnDeck(false) != null ? 0f : _empty + Time.fixedDeltaTime;
                    if (_empty >= wait) _stage = Stage.Up;
                    break;
                case Stage.Up:
                    _way = Mathf.Max(0f, _way - Time.fixedDeltaTime / seconds);
                    Move();
                    if (_way <= 0f) _stage = Stage.Top;
                    break;
            }
        }

        private void Update()
        {
            if (pole == null || _poleHigh <= 0f) return;
            Vector3 s = pole.localScale; s.y = _poleScale * Mathf.Max(0.001f, (platform.transform.position.y - _poleFoot) / _poleHigh); pole.localScale = s;
        }

        private void Take(ArcadeCar car)
        {
            if (car == null || car.Speed > takeSpeed * car.Scale) return;
            _car = car; _held = 0f;
            car.Park(true);
            _carAt = Quaternion.Inverse(platform.rotation) * (car.Body.position - platform.position);
            _carTurn = Quaternion.Inverse(platform.rotation) * car.Body.rotation;
            _stage = Stage.Down;
        }

        private void Move()
        {
            float k = _way * _way * (3f - 2f * _way);   // ease in and out
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(turnBetween.x, turnBetween.y, k));
            Vector3 at = _topAt + Vector3.down * (drop * k); Quaternion facing = Quaternion.Euler(0f, 180f * turn, 0f) * _topTurn;
            Carry(at - platform.position, facing * Quaternion.Inverse(platform.rotation));
            platform.MovePosition(at); platform.MoveRotation(facing);
            if (_car == null) return;
            float set = Mathf.SmoothStep(0f, 1f, _held / straighten);
            Vector3 middle = platform.transform.InverseTransformPoint(deck.position); middle = Vector3.Scale(middle, platform.transform.lossyScale);
            Vector3 local = Vector3.Lerp(_carAt, new Vector3(middle.x, _carAt.y, middle.z), set);
            Quaternion straight = Quaternion.Inverse(platform.transform.rotation) * deck.rotation;
            _car.Body.MovePosition(at + facing * local); _car.Body.MoveRotation(facing * Quaternion.Slerp(_carTurn, straight, set));
        }

        /// <summary>Whoever stands on the platform goes with it (a driver's own body is off while driving).</summary>
        private void Carry(Vector3 step, Quaternion turn)
        {
            int n = Physics.OverlapBoxNonAlloc(deck.position + Vector3.up * 0.4f, new Vector3(half.x, 0.6f, half.y), Hits, deck.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Hits[i] is not CharacterController cc || !cc.enabled) continue;
                Vector3 off = cc.transform.position - platform.position; off.y = 0f;
                cc.Move(step + (turn * off - off));
            }
        }

        /// <summary>The car on the platform's floor: one with a driver that no one holds, or (to wait for) any at all.</summary>
        private ArcadeCar CarOnDeck(bool toTake = true)
        {
            Vector3 box = toTake ? new Vector3(half.x * 0.6f, 1f, half.y * 0.5f) : new Vector3(half.x + 1f, 1f, half.y + 1f);
            int n = Physics.OverlapBoxNonAlloc(deck.position + Vector3.up, new Vector3(half.x + 1f, 1.2f, half.y + 1f), Hits, deck.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Rigidbody body = Hits[i].attachedRigidbody; ArcadeCar car = body != null && body != platform ? body.GetComponent<ArcadeCar>() : null;
                if (car == null) continue;
                if (!toTake) return car;
                Vector3 at = Quaternion.Inverse(deck.rotation) * (car.Body.position - deck.position);
                if (car.Occupied && !car.Parked && !car.Wrecked && Mathf.Abs(at.x) <= box.x && Mathf.Abs(at.z) <= box.z) return car;
            }
            return null;
        }

        /// <summary>Someone, or a car, stands where the platform is about to come down.</summary>
        private bool Under()
        {
            float left = drop * (1f - _way * _way * (3f - 2f * _way));
            if (left > 14f || left < 0.2f) return false;
            float foot = _topAt.y - drop;
            int n = Physics.OverlapBoxNonAlloc(new Vector3(_topAt.x, foot + left * 0.5f, _topAt.z), new Vector3(half.x, left * 0.45f, half.y), Hits, deck.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Hits[i] is CharacterController) return true;
                Rigidbody body = Hits[i].attachedRigidbody;
                if (body != null && body != platform && (_car == null || body != _car.Body) && body.GetComponent<ArcadeCar>() != null) return true;
            }
            return false;
        }
    }
}
