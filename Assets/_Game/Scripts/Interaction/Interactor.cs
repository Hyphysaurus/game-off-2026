using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Finds an IInteractable within reach and uses it on Interact. Toy size chooses the nearest in front of the body;
    /// life size gives a little extra reach and favours what the camera faces. Reach scales with the Shifter.
    /// </summary>
    public sealed class Interactor : MonoBehaviour
    {
        [SerializeField] private PlayerInput input;
        [SerializeField, Tooltip("Optional. Found on this object if empty.")] private Shifter shifter;
        [SerializeField, Tooltip("Optional. Found on this object if empty. Whatever it holds is never a target.")] private Carrier carrier;
        [SerializeField, Tooltip("Optional. Found on this object, or added, if empty. On E it goes first: what it holds or aims at.")] private ThirdPersonGrab grab;
        [SerializeField, Tooltip("How far in front of the feet the search reaches, at kid size.")] private float reach = 1.6f;
        [SerializeField, Tooltip("Height of the search centre above the feet, at kid size.")] private float height = 0.9f;
        [SerializeField] private LayerMask mask = ~0;
        [SerializeField, Range(1f, 1.5f), Tooltip("Extra reach at life size, so small floor and shelf objects do not need an exact standing spot.")] private float kidReach = 1.2f;

        // 24 filled up beside the desk (its keyboard is 20 keys) and core B went unseen (D-0081); on the desk top a kid's search
        // holds 72 and core B came 67th, past 64 (walk check 20 Nov, D-0093)
        private Collider[] _hits = new Collider[128];
        private RaycastHit[] _sightHits = new RaycastHit[32];
        private readonly List<IInteractable> _parts = new List<IInteractable>();   // one thing's parts, reused (no new array a hit)
        private Camera _view;
        private IInteractable _pendingTarget;
        private float _pendingSince;
        private bool _targetStillValid;

        public Shifter Shifter => shifter;
        public IInteractable Target { get; private set; }
        /// <summary>Raised when the thing in reach changes, with null when nothing is.</summary>
        public event Action<IInteractable> TargetChanged;

        private void Awake()
        {
            if (shifter == null) shifter = GetComponent<Shifter>();
            if (carrier == null) carrier = GetComponent<Carrier>();
            if (grab == null) grab = GetComponent<ThirdPersonGrab>();
            if (grab == null) grab = gameObject.AddComponent<ThirdPersonGrab>();   // every player gets the grab
            if (GetComponent<InteractionOutline>() == null) gameObject.AddComponent<InteractionOutline>();
            if (GetComponent<PickupGuide>() == null) gameObject.AddComponent<PickupGuide>();
        }

        private void OnEnable() { input.Interact += OnInteract; }

        private void OnDisable()
        {
            input.Interact -= OnInteract;
            // Parked (first person): nothing is in reach, or the HUD would show the last prompt the whole time.
            if (Target == null) return;
            Target = null;
            TargetChanged?.Invoke(null);
        }

        private void Update()
        {
            IInteractable best = FindInReach();
            if (!ReferenceEquals(best, Target) && best != null && _targetStillValid)
            {
                if (!ReferenceEquals(best, _pendingTarget)) { _pendingTarget = best; _pendingSince = Time.unscaledTime; }
                if (Time.unscaledTime - _pendingSince < 0.12f) return;
            }
            else _pendingTarget = null;
            if (!ReferenceEquals(best, Target))
            {
                Target = best;
                TargetChanged?.Invoke(best);
            }
        }

        /// <summary>
        /// What E would use from where the player stands: the nearest thing in reach in front of the feet with something to
        /// say, or a hint (words, no key) when nothing E works on is in reach; null when nothing is. Third person asks every
        /// frame; first person asks when nothing usable is under its dot (D-0235), so it reaches whatever third person does.
        /// </summary>
        public IInteractable FindInReach()
        {
            _targetStillValid = false;
            float scale = shifter != null ? shifter.Scale : 1f;
            bool kid = shifter != null && shifter.Size == ShiftSize.Kid;
            if (_view == null) _view = PlayerSlot.ViewFor(this);
            float radius = reach * scale * 0.5f * (kid ? kidReach : 1f);
            Vector3 forward = transform.forward;
            // At life size the camera can see a little switch beside the player's feet while the body still faces
            // elsewhere. Looking toward it should be enough; toy-size platforming keeps its original reach.
            if (kid && _view != null)
            {
                Vector3 facing = Vector3.ProjectOnPlane(_view.transform.forward, Vector3.up);
                if (facing.sqrMagnitude > 0.01f) forward = facing.normalized;
            }
            Vector3 centre = transform.position + Vector3.up * (height * scale) + forward * radius;
            // The search runs from the chest sphere down to just over the feet: a ruler or a torch lying flat on the floor
            // was below a kid's sphere (its bottom is 3.5 above the feet at kid size) and could never be picked up (walk
            // check 19 Nov, D-0081). The nearest to the chest still wins, so nothing at chest height loses to the floor.
            Vector3 low = transform.position + Vector3.up * Mathf.Min(height * scale, radius * 0.8f) + forward * radius;   // its bottom just under the floor
            int count = Physics.OverlapCapsuleNonAlloc(low, centre, radius, _hits, mask, QueryTriggerInteraction.Collide);
            // A life-size search can cover a whole keyboard or rack. Grow once when needed instead of silently
            // losing whichever interactable PhysX happened to return after the first 128 colliders.
            while (count == _hits.Length && _hits.Length < 2048)
            {
                Array.Resize(ref _hits, _hits.Length * 2);
                count = Physics.OverlapCapsuleNonAlloc(low, centre, radius, _hits, mask, QueryTriggerInteraction.Collide);
            }

            IInteractable best = null;
            float bestDistance = float.MaxValue;
            // A hint (words, no key) is the target only when nothing E works on is in reach (D-0185): Gap, a talking toy,
            // stands inside the gap's hint box, and with the search's centre inside both the hint won as often as not, so
            // E did nothing.
            IInteractable bestHint = null;
            float bestHintDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].transform.IsChildOf(transform)) continue;
                if (carrier != null && carrier.Held != null && _hits[i].transform.IsChildOf(carrier.Held.transform)) continue;
                if (grab != null && grab.HeldTransform != null && _hits[i].transform.IsChildOf(grab.HeldTransform)) continue;
                // The first part on it with something to say (a toy finds a giant flashlight's Grab past its silent pick-up, D-0156).
                IInteractable candidate = null;
                _hits[i].GetComponentsInParent(false, _parts);
                foreach (var part in _parts)
                {
                    if (part is Behaviour behaviour && !behaviour.isActiveAndEnabled) continue;
                    if (!string.IsNullOrEmpty(part.PromptFor(this))) { candidate = part; break; }
                }
                if (candidate == null) continue;   // nothing to say = not a target
                candidate = SizeLocks.Check(candidate, this);   // D-0556: made for the other size: words only
                var hit = _hits[i];
                bool exact = hit is BoxCollider || hit is SphereCollider || hit is CapsuleCollider || (hit is MeshCollider mc && mc.convex);
                if (ReferenceEquals(candidate, Target) && !(candidate is IHintOnly) && (!kid || Visible(candidate, hit, exact))) _targetStillValid = true;
                float distance = ((exact ? hit.ClosestPoint(centre) : hit.bounds.ClosestPoint(centre)) - centre).sqrMagnitude;
                if (kid)
                {
                    distance /= Mathf.Max(0.0001f, radius * radius);
                    if (_view != null)
                    {
                        Vector3 screen = _view.WorldToViewportPoint(hit.bounds.center);
                        Vector2 fromAim = new Vector2((screen.x - 0.5f) * _view.aspect, screen.y - 0.5f);
                        distance += screen.z > 0f ? Mathf.Min(4f, fromAim.sqrMagnitude * 2f) : 8f;
                    }
                    // A small preference for the existing choice prevents flickering between adjacent pickups.
                    if (ReferenceEquals(candidate, Target)) distance -= 0.12f;
                }
                if (candidate is IHintOnly) { if (distance < bestHintDistance) { bestHintDistance = distance; bestHint = candidate; } }
                else if (distance < bestDistance && (!kid || Visible(candidate, hit, exact))) { bestDistance = distance; best = candidate; }
            }
            if (best == null) best = bestHint;
            return best;
        }

        /// <summary>A larger life-size reach must not choose a switch through a wall or furniture. Ignore our own
        /// body, the target's own solid shell and invisible trigger volumes on the way to its nearest surface.</summary>
        private bool Visible(IInteractable candidate, Collider hit, bool exact)
        {
            if (_view == null || !(candidate is Component part)) return true;
            Vector3 origin = _view.transform.position;
            Vector3 end = exact ? hit.ClosestPoint(origin) : hit.bounds.ClosestPoint(origin);
            Vector3 delta = end - origin;
            float distance = delta.magnitude;
            if (distance < 0.001f) return true;
            int count = Physics.RaycastNonAlloc(origin, delta / distance, _sightHits, distance,
                Layers.Seen(Physics.DefaultRaycastLayers), QueryTriggerInteraction.Ignore);
            while (count == _sightHits.Length && _sightHits.Length < 256)
            {
                Array.Resize(ref _sightHits, _sightHits.Length * 2);
                count = Physics.RaycastNonAlloc(origin, delta / distance, _sightHits, distance,
                    Layers.Seen(Physics.DefaultRaycastLayers), QueryTriggerInteraction.Ignore);
            }
            for (int i = 0; i < count; i++)
            {
                Transform blocker = _sightHits[i].collider.transform;
                if (blocker.IsChildOf(transform) || blocker.IsChildOf(part.transform)) continue;
                if (_sightHits[i].distance < distance - 0.01f) return false;
            }
            return true;
        }

        /// <summary>The player's third-person grab, or null.</summary>
        public ThirdPersonGrab Grab => grab;

        private void OnInteract()
        {
            // Mid-move (a roll, a punch, a block, a hit) the hands are busy: no grabbing, no cores (no size shift mid-roll).
            var moves = GetComponent<PlayerMoves>();   // plain form: Fast Script Reload breaks `TryGetComponent(out ...) &&`
            if (moves != null && !moves.Free) return;
            if (grab != null && grab.isActiveAndEnabled && grab.TryUse()) return;   // set down what is held, or grab what is aimed at
            if (Grabbable.Release(gameObject)) return;   // holding a heavy thing: E lets go (D-0156)
            Target?.Interact(this);
        }
    }
}
