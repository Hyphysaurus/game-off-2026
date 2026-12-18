using UnityEngine;

namespace ShiftJam
{
    /// <summary>One sound source for a mini game's cues (D-0422). An empty cue is silence, never an error.</summary>
    public sealed class MiniGameVoice
    {
        private readonly GameObject _on;
        private readonly float _space, _near, _far;
        private AudioSource _source;

        /// <summary><paramref name="space"/>: 0 heard the same everywhere, 1 from its place (full up to near, silent at far).</summary>
        public MiniGameVoice(GameObject on, float space = 0.6f, float near = 25f, float far = 160f) { _on = on; _space = space; _near = near; _far = far; }

        public void Play(CourseSounds.Cue cue, float loud = 1f, float pitch = 1f)
        {
            if (cue.clip == null || _on == null || !Application.isPlaying) return;
            if (_source == null)
            {
                _source = _on.AddComponent<AudioSource>();
                _source.playOnAwake = false; _source.dopplerLevel = 0f; _source.spatialBlend = _space;
                _source.rolloffMode = AudioRolloffMode.Linear; _source.minDistance = _near; _source.maxDistance = _far;
            }
            _source.pitch = pitch * (1f + Random.Range(-cue.pitchSpread, cue.pitchSpread));
            _source.PlayOneShot(cue.clip, cue.volume * loud);
        }
    }
}
