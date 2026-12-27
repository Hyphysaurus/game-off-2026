using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A line to hold on to with both hands (D-0581): the treehouse's zipline, its rope ladder. E takes hold; LineRider, on the player, rides.
    /// - Zip: the handle runs down the wire by itself, faster and faster. The stick leans the body out to a side (round a branch, a crow),
    ///   Crouch brakes, Jump lets go with the speed there is. Near the end it slows down and sets the rider down, then it rolls back.
    /// - Ladder: forward climbs, back goes down, from either end; at both ends it sets the rider down. Jump lets go.
    /// Toy, Life Size: who may; the other size reads why. (A rope, D-0170, and the grappling hook are the toy's only.)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HandLine : MonoBehaviour, IInteractable
    {
        public enum Kind { Zip, Ladder }

        [SerializeField] private Kind kind;
        [SerializeField, Tooltip("Its way in this object's own space. Zip: the wire, from where it is taken hold of. Ladder: where the feet go, from its foot up, over the edge and on to where they stand.")] private Vector3[] way = new Vector3[0];
        [SerializeField, Tooltip("Who may.")] private bool toy = true;
        [SerializeField] private bool lifeSize;
        [SerializeField, Tooltip("The words beside E.")] private string prompt = "Hold on";
        [SerializeField, Tooltip("What the other size reads. Empty: nothing.")] private string wrongSize = "";
        [SerializeField, Tooltip("Shown the first time.")] private string howTitle = "";
        [SerializeField, TextArea] private string how = "";
        [SerializeField, Min(0.2f), Tooltip("The rider's own units a second (a toy sprints 12): the zip's top speed, or the climb.")] private float speed = 40f;

        [Header("Zip")]
        [SerializeField, Tooltip("Runs on the wire.")] private Transform trolley;
        [SerializeField, Tooltip("What the hands hold, on a strap under it.")] private Transform grip;
        [SerializeField, Min(0.05f), Tooltip("The strap, in the rider's own units: a long one swings wide.")] private float strap = 3f;
        [SerializeField, Min(0.1f), Tooltip("Seconds until it is up to speed.")] private float gathers = 2.2f;
        [SerializeField, Min(0f), Tooltip("World units before the end from where it slows down.")] private float brakes = 70f;
        [SerializeField, Min(0f), Tooltip("It stops this far before the end of the wire.")] private float shortBy = 6f;
        [SerializeField, Range(0.05f, 1f), Tooltip("Share of the speed left with Crouch held.")] private float braked = 0.3f;
        [SerializeField, Range(0f, 80f), Tooltip("Degrees the stick can lean the body out to a side.")] private float mostLean = 54f;
        [SerializeField, Range(0f, 30f), Tooltip("Degrees the view widens at full speed.")] private float widens = 12f;
        [SerializeField, Min(0f)] private float backAfter = 1.2f, backSpeed = 160f;
        [SerializeField, Tooltip("While it runs.")] private AudioClip runs;
        [SerializeField, Tooltip("Taken hold of; the end.")] private AudioClip takes, stops;
        [SerializeField, Range(0f, 1f)] private float loud = 0.5f;

        private LineRider _rider;
        private float _length, _at, _freeAt = -100f, _phase;
        private AudioSource _sound;

        public bool IsZip => kind == Kind.Zip;
        public float Speed => speed;
        public float Strap => strap;
        public float Gathers => gathers;
        public float Brakes => brakes;
        public float Braked => braked;
        public float MostLean => mostLean;
        public float Widens => widens;
        /// <summary>The whole way's length, and where the ride ends (world units along it).</summary>
        public float Length { get { if (_length <= 0f) Measure(); return _length; } }
        public float End => Mathf.Max(0.1f, Length - (IsZip ? shortBy : 0f));
        public bool Held => _rider != null;
        /// <summary>Ladder: the part that goes up, before it bends in over the edge (world units).</summary>
        public float Rise => way.Length < 2 ? 0f : Vector3.Distance(World(0), World(1));
        private Vector3[] _rungs;
        /// <summary>Ladder: the middles of its rungs, from the lowest up (its own pieces called a rung).</summary>
        public Vector3[] Rungs => _rungs ??= LadderPose.Rungs(transform);

        private void Measure() { _length = 0f; for (int i = 1; i < way.Length; i++) _length += Vector3.Distance(World(i - 1), World(i)); }
        private Vector3 World(int i) => transform.TransformPoint(way[i]);

        /// <summary>The point so far along it, and which way it goes there.</summary>
        public Vector3 Point(float along) => On(along, out _);
        public Vector3 Ahead(float along) { On(along, out Vector3 way); return way; }

        private Vector3 On(float d, out Vector3 ahead)
        {
            ahead = transform.forward; if (way.Length < 2) return transform.position;
            for (int i = 1; i < way.Length; i++)
            {
                Vector3 a = World(i - 1), b = World(i); float l = Vector3.Distance(a, b); if (l <= 1e-4f) continue; ahead = (b - a) / l;
                if (d <= l || i == way.Length - 1) return a + ahead * Mathf.Clamp(d, 0f, l);
                d -= l;
            }
            return World(way.Length - 1);
        }

        private bool Fits(Interactor who, out bool right)
        {
            right = false; if (who == null || who.Shifter == null || who.Shifter.Shifting || Held || way.Length < 2) return false;
            right = who.Shifter.Size == ShiftSize.Toy ? toy : lifeSize; return true;
        }

        // the handle is only there to be taken once it is back
        private bool Home => !IsZip || _at < 0.5f;

        public string PromptFor(Interactor who) => !Fits(who, out bool right) ? "" : !right ? wrongSize : Home && (!who.TryGetComponent(out LineRider r) || r.Ready) ? prompt : "";

        public void Interact(Interactor who)
        {
            if (!Fits(who, out bool right) || !right || !Home) return;
            LineRider rider = who.GetComponent<LineRider>(); if (rider == null) rider = who.gameObject.AddComponent<LineRider>();
            if (!rider.Take(this)) return;
            _rider = rider; Play(takes, 0.8f);
            if (how.Length > 0) Toasts.OnceFor(rider, "line:" + kind, how, ToastKind.Tip, howTitle.Length > 0 ? howTitle : null);
        }

        /// <summary>The rider is off it.</summary>
        internal void Left(bool atEnd) { if (atEnd) Play(stops, 0.8f); _rider = null; _freeAt = Time.time; }

        private void OnDisable() { if (_rider != null) _rider.LineGone(); _rider = null; if (_sound != null) _sound.Stop(); }

        private void LateUpdate()
        {
            if (!IsZip) return;
            float dt = Time.deltaTime, was = _at; if (dt <= 0f) return;
            if (_rider != null) _at = _rider.At;
            else if (_at > 0f && Time.time - _freeAt >= backAfter) _at = Mathf.Max(0f, _at - backSpeed * dt);
            Vector3 on = On(_at, out Vector3 ahead), flat = new Vector3(ahead.x, 0f, ahead.z).normalized;
            if (trolley != null) trolley.SetPositionAndRotation(on, Quaternion.LookRotation(ahead, Vector3.up));
            if (grip != null)
            {
                Vector3 hands;
                if (_rider != null) hands = _rider.HandPoint;
                else { _phase += dt; float left = Mathf.Exp(-(Time.time - _freeAt) * 0.9f) * 9f; hands = on + Quaternion.AngleAxis(Mathf.Sin(_phase * 3.1f) * (left + 1.2f), Vector3.Cross(Vector3.up, flat)) * Vector3.down * (strap * RestScale); }
                Vector3 up = on - hands; grip.position = hands; if (up.sqrMagnitude > 1e-4f) grip.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(flat, up).normalized, up.normalized);
            }
            Hum(Mathf.Abs(_at - was) / dt / Mathf.Max(1f, speed * RestScale));
        }

        private float RestScale => lifeSize && !toy ? 35f : 1f;

        private void Hum(float share)
        {
            if (runs == null) return;
            if (_sound == null) { if (share < 0.02f || trolley == null) return; _sound = Source(); _sound.clip = runs; _sound.loop = true; _sound.volume = 0f; }
            _sound.volume = Mathf.MoveTowards(_sound.volume, loud * Mathf.Clamp01(share) * (_rider != null ? 1f : 0.35f), 2.5f * Time.deltaTime); _sound.pitch = 0.8f + 0.7f * Mathf.Clamp01(share);
            if (_sound.volume > 0.005f) { if (!_sound.isPlaying) _sound.Play(); } else if (_sound.isPlaying) _sound.Stop();
        }

        private AudioSource Source()
        {
            var s = trolley.gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0.9f; s.dopplerLevel = 0f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 10f; s.maxDistance = lifeSize ? 420f : 150f; return s;
        }

        private void Play(AudioClip clip, float volume) { if (clip != null) AudioSource.PlayClipAtPoint(clip, _rider != null ? _rider.transform.position : transform.position, volume * loud * 1.4f); }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsZip ? new Color(1f, 0.9f, 0.3f) : new Color(0.5f, 1f, 0.5f);
            for (int i = 1; i < way.Length; i++) Gizmos.DrawLine(World(i - 1), World(i));
        }
    }
}
