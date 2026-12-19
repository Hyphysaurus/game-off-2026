using UnityEngine;

namespace ShiftJam
{
    /// <summary>One sound source for a mini game's cues (D-0422). An empty cue is silence, never an error.</summary>
    public sealed class MiniGameVoice
    {
        private readonly GameObject _on;
        private readonly float _space, _near, _far;
        private AudioSource _source;
        private MiniGameSpot _spot;

        /// <summary><paramref name="space"/>: 0 heard the same everywhere, 1 from its place (full up to near, silent at far).</summary>
        public MiniGameVoice(GameObject on, float space = 0.6f, float near = 25f, float far = 160f) { _on = on; _space = space; _near = near; _far = far; }

        /// <summary>The next cue happens to this piece (D-0547): it squashes, pops or shivers, and a puff shows where. Said right before
        /// the cue, and forgotten with it: <c>voice.At(ball).Good(cue)</c>.</summary>
        public MiniGameVoice At(Transform piece) { _spot = Application.isPlaying ? MiniGameSpot.Of(piece, false) : default; return this; }
        /// <summary>The same on water: a splash for the puff.</summary>
        public MiniGameVoice Wet(Transform piece) { _spot = Application.isPlaying ? MiniGameSpot.Of(piece, true) : default; return this; }
        /// <summary>A board's cursor: it glides from now on, and ticks at each step.</summary>
        public void Cursor(Transform cursor) => MiniGameCursorFeel.On(cursor, this);
        private MiniGameSpot Spot() { MiniGameSpot s = _spot; _spot = default; return s; }

        /// <summary>The same with the shared feel (D-0541): a good moment climbs a scale with each one in a row.</summary>
        public void Good(CourseSounds.Cue cue, float loud = 1f, float pitch = 1f) { float up = MiniGameJuice.Good(_on, Spot()); Play(cue, loud, Mathf.Approximately(pitch, 1f) ? up : pitch); }
        public void Bad(CourseSounds.Cue cue, float loud = 1f, float pitch = 1f) { MiniGameJuice.Bad(_on, Spot()); Play(cue, loud, pitch); }
        public void Judge(bool good, CourseSounds.Cue right, CourseSounds.Cue wrong) { if (good) Good(right); else Bad(wrong); }
        /// <summary>A round of several is done; the last one is the win.</summary>
        public void Next(bool last, CourseSounds.Cue win, CourseSounds.Cue round) { if (last) End(true, win, win); else Good(round); }
        public void End(bool won, CourseSounds.Cue win, CourseSounds.Cue lose) { MiniGameSpot at = Spot(); if (won) MiniGameJuice.Win(_on, at); else MiniGameJuice.Bad(_on, at); Play(won ? win : lose); }

        public void Play(CourseSounds.Cue cue, float loud = 1f, float pitch = 1f)
        {
            if (_spot.Is) MiniGameJuice.Touch(_on, Spot());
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
