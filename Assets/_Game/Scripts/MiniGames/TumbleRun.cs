using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One thing that knocks a toy back. Places are in the course's own directions: x across, z along, y up from the mats.</summary>
    [Serializable] public sealed class TumblePiece
    {
        [Tooltip("Off: it swings from above. On: it turns on the ground.")] public bool spins;
        public float along;
        [Tooltip("Swinging: how high it hangs, how far down its head's middle is, how big the head is, how thick along the course.")] public float high = 7.6f, down = 5.6f, size = 1.2f, thick = 2.1f;
        [Tooltip("Turning: how far its arms reach, how thick they are, how tall.")] public float reach = 4.1f, arm = 0.55f, tall = 2.4f;
        [Tooltip("Where in its round it starts, 0 to 1; below zero it goes the other way round.")] public float phase;
    }

    /// <summary>One go at the tumble course (D-0488): from the near end to the far end, back to the last safe spot after a knock.</summary>
    public sealed class TumbleRun
    {
        public enum Event { None, Safe, Knocked, Off, Done }
        public const float Toy = 0.35f, Tall = 1.7f;
        private readonly TumbleSettings _s;
        private readonly TumblePiece[] _pieces;
        private readonly float[] _safe;
        private readonly float _half, _end;
        private float _spare;
        public float Time { get; private set; }
        public int Knocks { get; private set; }
        public bool Done { get; private set; }
        /// <summary>The safe spot it goes back to.</summary>
        public int Spot { get; private set; }

        public TumbleRun(TumbleSettings s, TumblePiece[] pieces, float[] safe, float half, float end) { _s = s; _pieces = pieces; _safe = safe; _half = half; _end = end; }

        /// <summary>A swinging piece's angle from hanging straight, a turning one's from lying across; degrees.</summary>
        public static float Angle(TumbleSettings s, TumblePiece p, float time) => p.spins ? (time / s.turnSeconds * Mathf.Sign(p.phase == 0f ? 1f : p.phase) + p.phase) * 360f : s.swing * Mathf.Sin((time / s.swingSeconds + p.phase) * 2f * Mathf.PI);

        public static bool Hits(TumbleSettings s, TumblePiece p, float time, Vector3 toy)
        {
            float a = Angle(s, p, time) * Mathf.Deg2Rad, dz = toy.z - p.along;
            if (!p.spins)
            {
                if (Mathf.Abs(dz) > p.thick * 0.5f + Toy) return false; var head = new Vector2(Mathf.Sin(a) * p.down, p.high - Mathf.Cos(a) * p.down); float near = Mathf.Clamp(head.y, toy.y, toy.y + Tall); return (head - new Vector2(toy.x, near)).magnitude < p.size + Toy;
            }
            if (toy.y > p.tall) return false; var way = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)); var d = new Vector2(toy.x, dz); if (d.magnitude > p.reach + Toy) return false;   // turned about y by a, its arm lies along (cos, -sin)
            return Mathf.Abs(d.x * way.y - d.y * way.x) < p.arm + Toy;
        }

        public Event Tick(float dt, Vector3 toy)
        {
            if (Done) return Event.None; Time += dt; _spare -= dt;
            if (_spare <= 0f)
            {
                bool off = Mathf.Abs(toy.x) > _half || toy.z < -4f; bool hit = false; foreach (TumblePiece p in _pieces) hit |= Hits(_s, p, Time, toy);
                if (hit || off) { if (hit) Knocks++; _spare = 0.35f; return hit ? Event.Knocked : Event.Off; }
            }
            if (toy.z >= _end) { Done = true; return Event.Done; }
            if (Spot + 1 < _safe.Length && toy.z >= _safe[Spot + 1]) { Spot++; return Event.Safe; } return Event.None;
        }
    }
}
