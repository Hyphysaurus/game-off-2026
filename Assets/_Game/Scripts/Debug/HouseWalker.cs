#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0565: the player's own character controller, at its own numbers and speeds, walked through the scene in the editor: the
    /// same Move calls as PlayerMotor's, the same step at life size (BigStep). For a lander's checks: a way that this walks, he walks.</summary>
    internal sealed class HouseWalker
    {
        private readonly MiniGameLanding _l;
        private readonly CharacterController _like;
        private readonly List<Collider> _off = new List<Collider>();
        private const float Frame = 1f / 60f, Walk = 7.75f, Gravity = 25f, Fall = 37.5f, Leap = 10f, Life_ = 35f;

        internal HouseWalker(MiniGameLanding l) { _l = l; _like = Object.FindFirstObjectByType<PlayerMotor>(FindObjectsInactive.Include)?.GetComponent<CharacterController>(); l.Check(_like != null, "the player's controller to walk like"); }

        /// <summary>The house's doors stand open, their leaves solid where they come to rest, and nobody else is in the way; put back with true.</summary>
        internal void Doors(bool back)
        {
            CourseBuilder.HouseDoorsOpen(!back); if (back) { foreach (Collider c in _off) if (c != null) c.enabled = true; _off.Clear(); Physics.SyncTransforms(); return; }
            void Off(Collider c) { if (c != null && c.enabled) { c.enabled = false; _off.Add(c); } }
            foreach (HouseDoor d in Object.FindObjectsByType<HouseDoor>(FindObjectsSortMode.None)) { Off(d.GetComponent<Collider>()); Off(new SerializedObject(d).FindProperty("shut")?.objectReferenceValue as Collider); }
            foreach (CharacterController c in Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None)) foreach (Collider k in c.GetComponentsInChildren<Collider>()) Off(k);
            Physics.SyncTransforms();
        }

        private CharacterController Body(Vector3 at, float scale)
        {
            var g = new GameObject("walked"); g.transform.localScale = Vector3.one * scale; g.transform.position = at + Vector3.up * (0.1f * scale);
            var c = g.AddComponent<CharacterController>(); c.height = _like.height; c.radius = _like.radius; c.center = _like.center; c.stepOffset = _like.stepOffset; c.slopeLimit = _like.slopeLimit; c.skinWidth = _like.skinWidth; c.minMoveDistance = 0f;
            Physics.SyncTransforms(); for (int i = 0; i < 40 && !c.isGrounded; i++) c.Move(Vector3.down * (0.02f * scale)); return c;
        }

        private static void Step(CharacterController c, Vector3 planar, ref float vertical, float scale)
        {
            bool stood = c.isGrounded && vertical <= 0f; vertical = stood ? -2f * scale : vertical - (vertical > 0f ? Gravity : Fall) * scale * Frame; Vector3 from = c.transform.position;
            c.Move((planar + Vector3.up * vertical) * Frame); if (stood && !BigStep.Up(c, planar * Frame - (c.transform.position - from), scale) && !c.isGrounded) BigStep.Down(c, scale);
        }

        /// <summary>The highest its feet were over where the last walk began.</summary>
        internal float High { get; private set; }

        /// <summary>A life-size body walked from point to point, never jumping.</summary>
        internal bool Life(string what, Vector3 from, params Vector2[] to)
        {
            if (_like == null) return false; CharacterController c = Body(from, Life_); float vertical = 0f, seconds = 0f, start = c.transform.position.y; string stuck = null; High = 0f;
            foreach (Vector2 goal in to)
            {
                float best = float.MaxValue; int still = 0;
                while (stuck == null)
                {
                    Vector3 left = new Vector3(goal.x, 0f, goal.y) - c.transform.position; left.y = 0f; float far = left.magnitude; if (far < 2f) break;
                    Step(c, left / far * Mathf.Min(Walk * Life_, far / Frame), ref vertical, Life_); seconds += Frame; High = Mathf.Max(High, c.transform.position.y - start);
                    if (far < best - 0.3f) { best = far; still = 0; } else if (++still > 45) stuck = $"stops at {c.transform.position:F0} on the way to ({goal.x:F0}, {goal.y:F0}), against {Against(c, left / far)}";
                }
                if (stuck != null) break;
            }
            Vector3 end = c.transform.position; Object.DestroyImmediate(c.gameObject); return _l.Check(stuck == null, $"life size walks {what} ({(stuck ?? $"{seconds:F1} s, to {end:F0}")})");
        }

        /// <summary>A toy that keeps pushing one way: does it fall more than its fall rule allows?</summary>
        internal bool Falls(Vector3 from, Vector3 way, bool jumps)
        {
            if (_like == null) return true; CharacterController c = Body(from, 1f); float vertical = 0f, start = c.transform.position.y; bool fell = false;
            for (int i = 0; i < 120 && !fell; i++) { if (jumps && c.isGrounded && i % 30 == 5) vertical = Leap; Vector3 at = c.transform.position; bool stood = c.isGrounded && vertical <= 0f; if (stood) vertical = -2f; else vertical -= (vertical > 0f ? Gravity : Fall) * Frame; c.Move((way.normalized * Walk + Vector3.up * vertical) * Frame); fell = c.transform.position.y < start - 6f; }
            Object.DestroyImmediate(c.gameObject); return fell;
        }

        private static string Against(CharacterController c, Vector3 way)
        {
            float r = c.radius * Life_, h = c.height * Life_; Vector3 p = c.transform.position + way * 3f;
            return string.Join(", ", Physics.OverlapCapsule(p + Vector3.up * (r + 1f), p + Vector3.up * (h - r), r, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(k => k != c).Select(k => k.transform.root.name.Split('(')[0].Trim() + "/" + k.name).Distinct().Take(5));
        }
    }
}
#endif
