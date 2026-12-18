using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The gold star inside the claw machine (D-0421), the one prize that needs both sizes. It is wedged in the case's front
    /// corner, under where the claw rests, where the claw can be seen not to reach. The toy gets into the case (ClawCaseDoor: the
    /// cup on the machine's roof), shoves it out of the corner, and then the adult wins it with the claw like any prize; a drop
    /// on it never fails by luck. The claw machine (ClawGame) owns the winning; this is the star as a thing on the case's floor:
    /// shoved by the toy (a Pushable), never out of the case, back in its corner when it ends up in the chute's hole, when the
    /// toy comes in again before it is in reach, or on a New Game.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class ClawStar : MonoBehaviour
    {
        [SerializeField, Tooltip("The star's id on ObjectiveSet > Gold stars.")] private string starId = "claw-inside";
        [SerializeField, Tooltip("The machine's model (Toy_Claw_01): its own space is the case's.")] private Transform machine;
        [SerializeField, Tooltip("The part that sways and glows.")] private Transform model;
        [SerializeField, Tooltip("Its light: brighter once the claw can reach it.")] private Light glow;
        [SerializeField, Tooltip("Lower than this (the machine's own height) it has gone into the chute's hole: back to its corner.")] private float lowest = 1.12f;
        [SerializeField, Tooltip("The case's floor it must stay on, the machine's own x and z (min x, max x, min z, max z).")] private Vector4 floor = new Vector4(-0.5f, 0.5f, -0.43f, 0.4f);

        private Rigidbody _body;
        private SphereCollider _ball;
        private Vector3 _home;
        private Quaternion _homeTurn = Quaternion.identity;
        private float _dim;
        private bool _held, _known;

        public string Id => starId;
        /// <summary>Set by the machine each frame: the claw could take it where it is now.</summary>
        public bool InReach { get; set; }

        private void Awake() => Know();

        private void Know()
        {
            if (_known) return;
            _known = true;
            _body = GetComponent<Rigidbody>();
            _ball = GetComponent<SphereCollider>();
            _home = transform.localPosition; _homeTurn = transform.localRotation;
            _body.constraints = RigidbodyConstraints.FreezeRotation;
            if (glow != null) _dim = glow.intensity;
        }

        /// <summary>Its box in the world: the ball it is shoved by.</summary>
        public Bounds WorldBounds
        {
            get
            {
                Know();
                float r = _ball.radius * Mathf.Abs(transform.lossyScale.x);
                return new Bounds(transform.TransformPoint(_ball.center), Vector3.one * (2f * r));
            }
        }

        /// <summary>Where it is, the machine's own x and z.</summary>
        public Vector2 At
        {
            get
            {
                Vector3 p = machine.InverseTransformPoint(WorldBounds.center);
                return new Vector2(p.x, p.z);
            }
        }

        /// <summary>In the claw's grip (or on its way out): the physics lets it alone.</summary>
        public void Hold(bool on)
        {
            Know();
            _held = on;
            if (on && !_body.isKinematic) { _body.linearVelocity = Vector3.zero; _body.angularVelocity = Vector3.zero; }
            _body.interpolation = on ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;
            _body.isKinematic = on;
            _ball.enabled = !on;
        }

        /// <summary>Back in its corner, out again.</summary>
        public void Return()
        {
            Know();
            gameObject.SetActive(true);
            Hold(true);
            transform.localPosition = _home; transform.localRotation = _homeTurn;
            Physics.SyncTransforms();
            Hold(false);
            InReach = false;
        }

        public void PutAway()
        {
            Know();
            Hold(true);
            gameObject.SetActive(false);
        }

        private void FixedUpdate()
        {
            if (_held) return;
            Vector3 p = machine.InverseTransformPoint(WorldBounds.center);
            if (p.y < lowest || p.x < floor.x || p.x > floor.y || p.z < floor.z || p.z > floor.w) Return();
        }

        private void Update()
        {
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * (InReach ? 6f : 2.2f));
            if (model != null) model.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.3f) * 22f, 0f);
            if (glow != null) glow.intensity = _dim * (InReach ? 1.2f + 0.9f * beat : 0.75f + 0.25f * beat);
        }
    }
}
