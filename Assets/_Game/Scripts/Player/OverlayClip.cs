using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ShiftJam
{
    /// <summary>
    /// Plays one looped clip over a body's own Animator Controller and fades it in and out, the way Timeline does. The controller is not
    /// touched and runs on underneath, so nothing has to be added to it. Make it once, Tick it every frame, Drop it when its owner goes.
    /// </summary>
    public sealed class OverlayClip
    {
        private PlayableGraph _graph; private AnimationPlayableOutput _out; private AnimationClipPlayable _clip; private Animator _on; private float _time;

        /// <summary>How much of the body it has now, 0 to 1.</summary>
        public float Weight { get; private set; }

        /// <summary>Fades toward <paramref name="want"/> over <paramref name="seconds"/>; at nothing it lets the body go.</summary>
        /// <param name="pace">How fast the clip runs: 1 as made, 0 held still, below 0 backwards.</param>
        /// <param name="at">Not by the clock: the clip stands at this second of it (a ladder: how far up says where). Below 0: by the clock.</param>
        public void Tick(Animator body, AnimationClip clip, float want, float seconds, float dt, float pace = 1f, float at = -1f)
        {
            if (body == null || clip == null || !body.isActiveAndEnabled) { Drop(); return; }
            if (_graph.IsValid() && _on != body) Drop();   // the body was changed
            Weight = Mathf.MoveTowards(Weight, Mathf.Clamp01(want), dt / Mathf.Max(0.01f, seconds));
            if (Weight <= 0f) { Drop(); return; }
            if (!_graph.IsValid()) Make(body, clip);
            _time = Mathf.Repeat(at >= 0f ? at : _time + dt * pace, Mathf.Max(0.01f, clip.length));
            _clip.SetTime(_time);
            _out.SetWeight(Weight * Weight * (3f - 2f * Weight));
        }

        private void Make(Animator body, AnimationClip clip)
        {
            _on = body; _time = 0f;
            _graph = PlayableGraph.Create("OverlayClip"); _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _clip = AnimationClipPlayable.Create(_graph, clip); _clip.SetApplyFootIK(false); _clip.SetSpeed(0d);
            _out = AnimationPlayableOutput.Create(_graph, "OverlayClip", body); _out.SetSourcePlayable(_clip); _out.SetWeight(0f);
            _graph.Play();
        }

        public void Drop() { if (_graph.IsValid()) _graph.Destroy(); Weight = 0f; _on = null; }
    }
}
