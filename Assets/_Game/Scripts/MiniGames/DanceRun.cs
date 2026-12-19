using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One dance (D-0459), no scene objects: steps on the track's beats, pads three by three counted row by row.</summary>
    public sealed class DanceRun
    {
        public struct Step { public float At; public int Pad; }
        public const int Across = 3;
        private readonly DanceSettings _s;
        private int _next;
        private bool _on;
        public readonly List<Step> Steps = new List<Step>();
        public int Hits { get; private set; }
        public int Done => _next;
        public bool Over => _next >= Steps.Count;
        public int Needed => Mathf.CeilToInt(Steps.Count * _s.starShare);

        public DanceRun(DanceSettings s, int seed)
        {
            _s = s; var dice = new System.Random(seed); float beat = 60f / s.beatsAMinute; int pad = 4;
            for (int i = s.leadIn; ; i += s.firstBeat + i * beat < s.quickerFrom ? s.slow : s.quick)
            {
                float at = s.firstBeat + i * beat; if (at > s.length) break; bool near = at >= s.quickerFrom; int to;
                // quick steps go to a pad next to the last one
                do to = dice.Next(Across * Across); while (to == pad || (near && Mathf.Max(Mathf.Abs(to % Across - pad % Across), Mathf.Abs(to / Across - pad / Across)) > 1));
                Steps.Add(new Step { At = at, Pad = pad = to });
            }
        }

        /// <param name="time">Seconds into the track.</param>
        /// <param name="under">The pad under the feet, or -1.</param>
        /// <returns>1 a step on the beat, -1 a missed one, 0 nothing decided.</returns>
        public int Tick(float time, int under)
        {
            if (Over) return 0; Step s = Steps[_next];
            if (Mathf.Abs(time - s.At) <= _s.window && under == s.Pad) _on = true;
            // good as soon as its beat is there, missed only when the window has passed
            if (_on && time >= s.At) { _on = false; _next++; Hits++; return 1; }
            if (time > s.At + _s.window) { _on = false; _next++; return -1; }
            return 0;
        }
        /// <summary>How full the ring of a pad is, 0 to 1.</summary>
        public float Ring(int pad, float time)
        {
            for (int i = _next; i < Steps.Count && Steps[i].At - time < _s.shows; i++) if (Steps[i].Pad == pad) return Mathf.Clamp01(1f - (Steps[i].At - time) / _s.shows);
            return 0f;
        }
    }
}
