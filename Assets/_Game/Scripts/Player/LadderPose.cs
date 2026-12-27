using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The body on a ladder (D-0620, his note "climbing up ladders animation needs work too"). The climb clip runs by how far the body has climbed, not by
    /// the clock, and each hand and foot stays on a real rung until it is its turn to move up. Everything follows from the height alone, so going down is
    /// the same backwards, and standing still both hands and both feet are on a rung. LineRider calls it; the numbers are in Resources/Rope.
    /// </summary>
    public static class LadderPose
    {
        private struct Limb
        {
            public HumanBodyBones a, b, c;
            public float takes;    // where in a round of the climb clip it takes its rung (measured on the clip: 0 to 1)
            public float high;     // the rung it takes, above the feet, own units
            public Vector3 off;    // the wrist or ankle from the rung: aside, up, toward the ladder
            public float rest;     // standing still: the rung nearest this height
        }

        private const float FootHigh = 0.33f;
        private static readonly Limb[] Limbs =
        {
            new Limb { a = HumanBodyBones.RightUpperArm, b = HumanBodyBones.RightLowerArm, c = HumanBodyBones.RightHand, takes = 0.5f, high = 1.5f, off = new Vector3(0.17f, -0.03f, -0.07f), rest = 1.42f },
            new Limb { a = HumanBodyBones.LeftUpperArm, b = HumanBodyBones.LeftLowerArm, c = HumanBodyBones.LeftHand, takes = 0f, high = 1.5f, off = new Vector3(-0.17f, -0.03f, -0.07f), rest = 1.1f },
            new Limb { a = HumanBodyBones.LeftUpperLeg, b = HumanBodyBones.LeftLowerLeg, c = HumanBodyBones.LeftFoot, takes = 0.6f, high = FootHigh, off = new Vector3(-0.12f, 0.12f, -0.06f), rest = 0.26f },
            new Limb { a = HumanBodyBones.RightUpperLeg, b = HumanBodyBones.RightLowerLeg, c = HumanBodyBones.RightFoot, takes = 0.1f, high = FootHigh, off = new Vector3(0.12f, 0.12f, -0.06f), rest = -0.06f },
        };

        /// <summary>How the rungs of one ladder are climbed by a body of one size. World units.</summary>
        public struct Steps
        {
            /// <summary>Up in one round of the clip: a whole number of rungs.</summary>
            public float round;
            /// <summary>From one rung to the next, on average, and how many of them a round takes.</summary>
            public float gap; public int each;
            /// <summary>Share of a round a hand or foot stays on its rung.</summary>
            public float holds;
            /// <summary>So much later than the ladder's foot the first round begins: a foot then lands on a rung, not between two.</summary>
            public float lead;

            /// <summary>Where in the clip, 0 to 1, a body is that has climbed so far.</summary>
            public float At(float climbed) => round <= 0f ? 0f : Mathf.Repeat((climbed - lead) / round, 1f);
        }

        /// <param name="rungs">Their middles, from the lowest up.</param>
        /// <param name="foot">The height the feet start from.</param>
        /// <param name="least">At least this far up in a round, own units.</param>
        /// <param name="reach">How far a hand or foot can stay behind, own units.</param>
        public static Steps StepsOf(Vector3[] rungs, float foot, float scale, float least, float reach)
        {
            float gap = (rungs[rungs.Length - 1].y - rungs[0].y) / (rungs.Length - 1), round; int each = Mathf.Max(1, Mathf.CeilToInt(least * scale / gap - 0.01f)); round = gap * each;
            return new Steps { round = round, gap = gap, each = each, holds = Mathf.Clamp(reach * scale / round, 0.2f, 0.6f), lead = Mathf.Repeat(rungs[0].y - foot - (FootHigh * scale + 0.1f * round), gap) };
        }

        /// <summary>After the Animator, once a frame: the body is brought to the rungs, then the hands and feet onto them.</summary>
        /// <param name="ahead">Flat, toward the ladder.</param>
        /// <param name="climbed">How far up from <paramref name="foot"/>, world units.</param>
        /// <param name="still">0 climbing, 1 standing still on it.</param>
        public static void Put(Animator body, Vector3[] rungs, in Steps steps, float foot, Vector3 feet, Vector3 ahead, float climbed, float scale, float hipsOut, float still, float weight)
        {
            if (body == null || !body.isHuman || weight <= 0f || steps.round <= 0f) return;
            Transform hips = body.GetBoneTransform(HumanBodyBones.Hips); if (hips == null) return;
            Vector3 side = Vector3.Cross(Vector3.up, ahead), middle = rungs[0];
            Vector3 to = middle - hips.position; hips.position += ahead * ((Vector3.Dot(to, ahead) - hipsOut * scale) * weight) + side * (Vector3.Dot(to, side) * 0.5f * weight);
            foreach (Limb l in Limbs)
            {
                Transform a = body.GetBoneTransform(l.a), b = body.GetBoneTransform(l.b), c = body.GetBoneTransform(l.c); if (a == null || b == null || c == null) continue;
                float t = (climbed - steps.lead) / steps.round - l.takes, n = Mathf.Floor(t), u = t - n;
                int rung = Mathf.RoundToInt((foot + steps.lead + l.takes * steps.round + l.high * scale - rungs[0].y) / steps.gap + 0.01f) + (int)n * steps.each;   // counted, never looked for: it cannot change its mind on the way
                Vector3 at = Rung(rungs, rung); float swing = 0f;
                if (u > steps.holds) { float k = (u - steps.holds) / (1f - steps.holds); swing = Mathf.Sin(k * Mathf.PI); at = Vector3.Lerp(at, Rung(rungs, rung + steps.each), Mathf.SmoothStep(0f, 1f, k)); }
                at = Vector3.Lerp(at, Nearest(rungs, feet.y + l.rest * scale), still); swing *= 1f - still;
                at += (side * l.off.x + Vector3.up * l.off.y + ahead * (l.off.z - 0.09f * swing)) * scale;   // on its way it swings out round the rungs
                float far = (at - a.position).magnitude / Mathf.Max(1e-5f, (b.position - a.position).magnitude + (c.position - b.position).magnitude);
                float w = weight * (1f - Mathf.InverseLerp(1.1f, 1.4f, far)); if (w <= 0f) continue;   // no rung within reach (over the edge at the top): the clip's own
                Quaternion was = c.rotation; Reach(a, b, c, Vector3.Lerp(c.position, at, w)); c.rotation = was;
            }
        }

        private static Vector3 Rung(Vector3[] rungs, int i) => rungs[Mathf.Clamp(i, 0, rungs.Length - 1)];

        private static Vector3 Nearest(Vector3[] rungs, float y)
        {
            int best = 0; for (int i = 1; i < rungs.Length; i++) if (Mathf.Abs(rungs[i].y - y) < Mathf.Abs(rungs[best].y - y)) best = i; return rungs[best];
        }

        /// <summary>Bends an arm or a leg so that its end is at <paramref name="target"/>; the elbow or knee stays on the side it is on.</summary>
        internal static void Reach(Transform a, Transform b, Transform c, Vector3 target)
        {
            Vector3 ba = a.position - b.position, bc = c.position - b.position; float ab = ba.magnitude, cb = bc.magnitude; if (ab < 1e-5f || cb < 1e-5f) return;
            float d = Mathf.Clamp((target - a.position).magnitude, Mathf.Abs(ab - cb) * 1.05f + 1e-4f * ab, (ab + cb) * 0.995f);
            float now = Vector3.Angle(ba, bc), want = Mathf.Acos(Mathf.Clamp((ab * ab + cb * cb - d * d) / (2f * ab * cb), -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 axis = Vector3.Cross(ba / ab, bc / cb); if (axis.sqrMagnitude < 1e-8f) axis = b.right; b.rotation = Quaternion.AngleAxis(want - now, axis.normalized) * b.rotation;
            a.rotation = Quaternion.FromToRotation(c.position - a.position, target - a.position) * a.rotation;
        }

        /// <summary>The rungs among a ladder's own pieces (they are called so), from the lowest up.</summary>
        public static Vector3[] Rungs(Transform ladder)
        {
            var at = new System.Collections.Generic.List<Vector3>();
            foreach (Transform t in ladder) if (t.name.IndexOf("rung", StringComparison.OrdinalIgnoreCase) >= 0) at.Add(t.TryGetComponent(out Renderer r) ? r.bounds.center : t.position);
            at.Sort((p, q) => p.y.CompareTo(q.y)); return at.ToArray();
        }
    }
}
