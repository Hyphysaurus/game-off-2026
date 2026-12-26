using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0346, his "physics ragdoll fun ... first explore on grenade launcher": a toy knocked out by a blast goes floppy and
    /// is flung before it pops. A humanoid body (a soldier, a funny character) gets a ragdoll on its bones as it is hit: a
    /// rigid body and a capsule per main bone (hips, spine, head, upper and lower arms and legs), joined to its parent bone
    /// by a CharacterJoint; its animation and its walking collider are switched off; every part is thrown away from the
    /// blast and up, with a spin. A body with no human skeleton (a slime) tumbles whole on one rigid body. ToyBreak waits
    /// while it flies (Flying) and pops it where it settles, in the pose it landed in. At the pop (the body hidden) Undo puts
    /// everything back as it was at the knock-out (its spot and bone poses, animation and colliders), so a pop leaves the
    /// toy just as a pop without a ragdoll does and its owner builds it back as before. Added by ToyBreak the first time; nothing to
    /// place. Numbers on Resources/ToyPop > Flung by a blast.
    /// </summary>
    public sealed class ToyRagdoll : MonoBehaviour
    {
        private static readonly HumanBodyBones[] Main =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
        };

        private readonly List<Component> _added = new List<Component>();
        private readonly List<(Transform bone, Vector3 pos, Quaternion rot)> _poses = new List<(Transform, Vector3, Quaternion)>();
        private readonly List<(Behaviour what, bool was)> _switched = new List<(Behaviour, bool)>();
        private readonly List<(Collider what, bool was)> _colliders = new List<(Collider, bool)>();
        private readonly List<Rigidbody> _bodies = new List<Rigidbody>();
        private const float MostShoved = 6f;   // seconds after the first hit it can still be kept in the air
        private bool _on;
        private float _since, _most, _least;

        public static ToyRagdoll Of(Component owner) =>
            owner.TryGetComponent(out ToyRagdoll r) ? r : owner.gameObject.AddComponent<ToyRagdoll>();

        /// <summary>True while it is still in the air or tumbling (ToyBreak holds the pop till it is not).</summary>
        public bool Flying
        {
            get
            {
                if (!_on) return false;
                float t = Time.time - _since;
                if (t < _least) return true;
                if (t < _most)
                    foreach (Rigidbody b in _bodies) if (b != null && !b.IsSleeping() && b.linearVelocity.sqrMagnitude > 0.04f) return true;
                // landed (or out of time): held still where it lies, so the pop's squash does not fight the bodies
                foreach (Rigidbody b in _bodies) if (b != null) b.isKinematic = true;
                return false;
            }
        }

        /// <summary>Goes floppy and is flung from <paramref name="blastAt"/> at about <paramref name="push"/> a second.
        /// False when there is nothing to fling (no renderers).</summary>
        public bool Go(Vector3 blastAt, float push, ToyPopSettings s)
        {
            Undo();
            _since = Time.time; _most = s.ragdollMostSeconds; _least = s.ragdollLeastSeconds;
            Animator anim = GetComponentInChildren<Animator>();
            // what kept it standing and walking: off for the flight
            // (a CharacterController is a Collider too, so this covers it)
            foreach (Collider c in GetComponents<Collider>()) { _colliders.Add((c, c.enabled)); c.enabled = false; }
            if (anim != null) { _switched.Add((anim, anim.enabled)); anim.enabled = false; }
            if (TryGetComponent(out UnityEngine.AI.NavMeshAgent agent)) { _switched.Add((agent, agent.enabled)); agent.enabled = false; }

            float scale = Mathf.Max(1e-3f, transform.lossyScale.y);
            if (anim != null && anim.isHuman && anim.avatar != null)
            {
                var made = new Dictionary<HumanBodyBones, Rigidbody>();
                foreach (HumanBodyBones hb in Main)
                {
                    Transform bone = anim.GetBoneTransform(hb);
                    if (bone == null || bone.GetComponent<Rigidbody>() != null) continue;
                    _poses.Add((bone, bone.localPosition, bone.localRotation));
                    Transform tip = Tip(anim, hb);
                    float length = tip != null ? Vector3.Distance(bone.position, tip.position) : 0.15f * scale;
                    var body = bone.gameObject.AddComponent<Rigidbody>();
                    body.mass = hb == HumanBodyBones.Hips || hb == HumanBodyBones.Spine ? 2f : 0.6f;
                    body.interpolation = RigidbodyInterpolation.Interpolate;
                    body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                    var cap = bone.gameObject.AddComponent<CapsuleCollider>();
                    Vector3 local = tip != null ? bone.InverseTransformPoint(tip.position) : Vector3.up * length;
                    float localLength = Mathf.Max(1e-4f, local.magnitude);
                    cap.direction = Axis(local);
                    cap.center = local * 0.5f;
                    cap.height = localLength;
                    cap.radius = localLength * (hb == HumanBodyBones.Hips || hb == HumanBodyBones.Spine ? 0.45f : hb == HumanBodyBones.Head ? 0.5f : 0.22f);
                    _added.Add(cap); _added.Add(body);
                    _bodies.Add(body);
                    made[hb] = body;
                }
                foreach (var kv in made)
                {
                    Rigidbody parent = ParentOf(kv.Key, made);
                    if (parent == null) continue;
                    var joint = kv.Value.gameObject.AddComponent<CharacterJoint>();
                    joint.connectedBody = parent;
                    joint.lowTwistLimit = new SoftJointLimit { limit = -30f };
                    joint.highTwistLimit = new SoftJointLimit { limit = 30f };
                    joint.swing1Limit = new SoftJointLimit { limit = 45f };
                    joint.swing2Limit = new SoftJointLimit { limit = 30f };
                    joint.enableProjection = true;
                    _added.Insert(0, joint);   // joints go first on undo
                }
            }
            if (_bodies.Count == 0)
            {
                // no skeleton: it tumbles whole
                Bounds b = Box();
                var body = gameObject.AddComponent<Rigidbody>();
                body.mass = 1f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = transform.InverseTransformPoint(b.center);
                Vector3 ls = transform.lossyScale;
                box.size = new Vector3(b.size.x / Mathf.Abs(ls.x), b.size.y / Mathf.Abs(ls.y), b.size.z / Mathf.Abs(ls.z));
                _added.Insert(0, box); _added.Add(body);
                _poses.Add((transform, transform.localPosition, transform.localRotation));
                _bodies.Add(body);
            }
            foreach (Rigidbody body in _bodies)
            {
                Vector3 away = body.worldCenterOfMass - blastAt; away.y = 0f;
                Vector3 way = (away.sqrMagnitude > 1e-6f ? away.normalized : Random.insideUnitSphere) + Vector3.up * 0.9f;
                body.linearVelocity = way.normalized * push * Random.Range(0.85f, 1.15f);
                body.angularVelocity = Random.insideUnitSphere * 8f;
            }
            _on = true;
            return true;
        }

        /// <summary>Hit again while it lies or flies (D-0608): the part nearest <paramref name="at"/> takes the shove, the rest a share, and it
        /// has a while longer to settle.</summary>
        public void Shove(Vector3 velocity, Vector3 at)
        {
            float t = Time.time - _since; if (!_on || t > MostShoved) return;
            Rigidbody near = null; float best = float.MaxValue;
            foreach (Rigidbody b in _bodies) if (b != null) { b.isKinematic = false; float d = (b.worldCenterOfMass - at).sqrMagnitude; if (d < best) { best = d; near = b; } }
            foreach (Rigidbody b in _bodies) if (b != null) b.AddForce(b == near ? velocity : velocity * 0.35f, ForceMode.VelocityChange);
            _least = t + 0.3f; _most = t + 1.6f;
        }

        /// <summary>Everything as it was: the added joints, capsules and bodies gone, the bones in their own poses, the
        /// animation and the walking collider back.</summary>
        public void Undo()
        {
            if (!_on && _added.Count == 0) return;
            foreach (Component c in _added) if (c != null) DestroyImmediate(c);
            _added.Clear(); _bodies.Clear();
            foreach (var (bone, pos, rot) in _poses) if (bone != null) { bone.localPosition = pos; bone.localRotation = rot; }
            _poses.Clear();
            foreach (var (what, was) in _switched) if (what != null) what.enabled = was;
            _switched.Clear();
            foreach (var (what, was) in _colliders) if (what != null) what.enabled = was;
            _colliders.Clear();
            _on = false;
        }

        private static Transform Tip(Animator a, HumanBodyBones hb)
        {
            HumanBodyBones next = hb switch
            {
                HumanBodyBones.Hips => HumanBodyBones.Spine,
                HumanBodyBones.Spine => HumanBodyBones.Neck,
                HumanBodyBones.Head => HumanBodyBones.LastBone,
                HumanBodyBones.LeftUpperArm => HumanBodyBones.LeftLowerArm,
                HumanBodyBones.LeftLowerArm => HumanBodyBones.LeftHand,
                HumanBodyBones.RightUpperArm => HumanBodyBones.RightLowerArm,
                HumanBodyBones.RightLowerArm => HumanBodyBones.RightHand,
                HumanBodyBones.LeftUpperLeg => HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftLowerLeg => HumanBodyBones.LeftFoot,
                HumanBodyBones.RightUpperLeg => HumanBodyBones.RightLowerLeg,
                HumanBodyBones.RightLowerLeg => HumanBodyBones.RightFoot,
                _ => HumanBodyBones.LastBone,
            };
            return next == HumanBodyBones.LastBone ? null : a.GetBoneTransform(next);
        }

        private static Rigidbody ParentOf(HumanBodyBones hb, Dictionary<HumanBodyBones, Rigidbody> made)
        {
            HumanBodyBones p = hb switch
            {
                HumanBodyBones.Spine => HumanBodyBones.Hips,
                HumanBodyBones.Head => HumanBodyBones.Spine,
                HumanBodyBones.LeftUpperArm or HumanBodyBones.RightUpperArm => HumanBodyBones.Spine,
                HumanBodyBones.LeftLowerArm => HumanBodyBones.LeftUpperArm,
                HumanBodyBones.RightLowerArm => HumanBodyBones.RightUpperArm,
                HumanBodyBones.LeftUpperLeg or HumanBodyBones.RightUpperLeg => HumanBodyBones.Hips,
                HumanBodyBones.LeftLowerLeg => HumanBodyBones.LeftUpperLeg,
                HumanBodyBones.RightLowerLeg => HumanBodyBones.RightUpperLeg,
                _ => HumanBodyBones.LastBone,
            };
            return p != HumanBodyBones.LastBone && made.TryGetValue(p, out Rigidbody r) ? r : null;
        }

        private static int Axis(Vector3 v)
        {
            Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
            return a.x >= a.y && a.x >= a.z ? 0 : a.y >= a.z ? 1 : 2;
        }

        private Bounds Box()
        {
            Renderer[] rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(transform.position, Vector3.one * 0.5f);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
