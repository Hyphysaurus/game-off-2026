using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Floor golf's rules and its rolling ball (D-0444). It asks the room what is in the way, like the helicopter, so
    /// the checks play the real room. The places run from the tee through every hole; each hole is the next one's tee.</summary>
    public sealed class GolfRun
    {
        public enum Event { None, Holed, GaveUp, Lost }
        private const float Slice = 1f / 60f;
        private readonly GolfSettings _s;
        private readonly Vector3[] _places;
        private readonly int[] _pars;
        private readonly FlightRun.Look _look;
        private readonly Func<Vector3, bool> _floor;
        private Vector3 _speed, _from;
        private float _left;
        public Vector3 At { get; private set; }
        public Vector3 Speed => _speed;
        /// <summary>The hole being played, from 1.</summary>
        public int Hole { get; private set; } = 1;
        public int Holes => _places.Length - 1;
        public int Strokes { get; private set; }
        public int Total { get; private set; }
        public bool Moving { get; private set; }
        public bool Done => Hole > Holes;
        public Vector3 Goal => _places[Mathf.Min(Hole, Holes)];
        public int Par => _pars[Mathf.Min(Hole, Holes) - 1];
        public int ParOfAll { get { int sum = 0; foreach (int p in _pars) sum += p; return sum; } }
        /// <summary>How hard it met a wall in the last tick.</summary>
        public float Wall { get; private set; }
        /// <summary>The strokes of the hole just finished.</summary>
        public int Last { get; private set; }

        public GolfRun(GolfSettings s, Vector3[] places, int[] pars, FlightRun.Look look, Func<Vector3, bool> floor)
        { _s = s; _places = places; _pars = pars; _look = look; _floor = floor; At = places[0]; }

        public void Hit(Vector3 way, float strength)
        {
            if (Moving || Done) return;
            _speed = Vector3.ProjectOnPlane(way, Vector3.up).normalized * Mathf.Lerp(_s.leastSpeed, _s.topSpeed, strength); _from = At; _left = 0f;
            Moving = true; Strokes++; Total++;
        }

        public Event Tick(float dt)
        {
            Wall = 0f;
            if (!Moving) return Event.None;
            _left += Mathf.Min(dt, 0.1f);
            while (_left >= Slice)
            {
                _left -= Slice; Vector3 at = At; int how = Roll(ref at, ref _speed, Goal, out float wall); At = at; Wall = Mathf.Max(Wall, wall);
                if (how == 0) continue;
                Moving = false; _speed = Vector3.zero;
                if (how == 2) return Next(Event.Holed);
                if (how == 3) { At = _from; Strokes++; Total++; if (Strokes < _s.mostStrokes) return Event.Lost; }
                return Strokes >= _s.mostStrokes ? Next(Event.GaveUp) : Event.None;
            }
            return Event.None;
        }

        private Event Next(Event why) { At = Goal; Last = Strokes; Strokes = 0; Hole++; return why; }

        /// <returns>0 it rolls on, 1 it lies still, 2 it is in the hole, 3 it is off the floor.</returns>
        private int Roll(ref Vector3 at, ref Vector3 speed, Vector3 goal, out float wall)
        {
            wall = 0f; float fast = speed.magnitude - _s.brake * Slice;
            if (fast <= 0.5f) return 1;
            speed = speed.normalized * fast; Vector3 was = at, move = speed * Slice;
            if (_look(at, move, out float free, out Vector3 face) && new Vector2(face.x, face.z).magnitude > 0.5f)
            {
                face.y = 0f; face.Normalize(); at += move * Mathf.Clamp01(free);
                float into = -Vector3.Dot(speed, face);
                if (into > 0f) { speed += face * (into * (1f + _s.bounce)); wall = into; }
            }
            else at += move;
            if (!_floor(at)) return 3;
            Vector3 way = at - was; float along = way.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(goal - was, way) / way.sqrMagnitude) : 0f;
            return fast <= _s.holeSpeed && Vector3.ProjectOnPlane(was + way * along - goal, Vector3.up).magnitude <= _s.holeReach ? 2 : 0;
        }

        /// <summary>For the checks: tries shots all round and takes the one that ends in, or nearest with a clear way on.</summary>
        public void Robot(int ways, int strengths, out Vector3 way, out float strength)
        {
            way = Vector3.forward; strength = 0.5f; float best = float.MaxValue;
            Vector3 to = Vector3.ProjectOnPlane(Goal - At, Vector3.up);
            for (int a = 0; a < ways; a++)
            {
                Vector3 dir = Quaternion.Euler(0f, a * 360f / ways, 0f) * to.normalized;
                for (int p = 1; p <= strengths; p++)
                {
                    Vector3 at = At, speed = dir * Mathf.Lerp(_s.leastSpeed, _s.topSpeed, p / (float)strengths); int how = 0;
                    for (int i = 0; i < 400 && how == 0; i++) how = Roll(ref at, ref speed, Goal, out _);
                    if (how == 3) continue;
                    Vector3 rest = Vector3.ProjectOnPlane(Goal - at, Vector3.up);
                    float cost = how == 2 ? -1f : rest.magnitude + (rest.magnitude > 0.5f && _look(at, rest, out _, out _) ? 35f : 0f);
                    if (cost < best) { best = cost; way = dir; strength = p / (float)strengths; }
                    if (how == 2) return;
                }
            }
        }
    }
}
