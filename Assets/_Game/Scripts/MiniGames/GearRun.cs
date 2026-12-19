using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One gear turns by itself, one has to; the gears between them go on pegs (D-0526). Places are seen from the board's
    /// middle. Spots are the pegs, then the tray's places, one for each gear.</summary>
    public sealed class GearRun
    {
        public enum Event { None, Take, Put, Wrong, Turns }
        public const float HalfX = 8f, HalfY = 4.6f, Mesh = 0.06f;
        /// <summary>From the middle to where two gears meet; teeth are ten to a unit.</summary>
        public static readonly float[] Radius = { 0.8f, 1.2f, 1.6f };
        public const int Motor = -2, Wheel = -3;
        private readonly GearSettings _s;
        private readonly System.Random _dice;
        public int Round { get; private set; }
        public readonly List<Vector2> Pegs = new List<Vector2>();
        /// <summary>For each gear its size, and the peg it is on, or -1.</summary>
        public readonly List<int> Size = new List<int>(), On = new List<int>();
        /// <summary>Which gear belongs on which of the first pegs; the checks use it.</summary>
        public readonly List<int> Answer = new List<int>();
        public Vector2 MotorAt { get; private set; }
        public Vector2 WheelAt { get; private set; }
        public const int MotorSize = 1, WheelSize = 1;
        public int Held { get; private set; } = -1;
        /// <summary>Speed of each gear, the motor's is 1; 0 stands still.</summary>
        public readonly List<float> Spin = new List<float>();
        public float WheelSpin { get; private set; }
        /// <summary>Gears in a ring hold each other.</summary>
        public bool Stuck { get; private set; }
        public bool Won => Round >= _s.gears.Length;
        public int Spots => Pegs.Count + Size.Count;

        public GearRun(GearSettings s, int seed) { _s = s; _dice = new System.Random(seed); Deal(); }
        private float Between(float a, float b) => Mathf.Lerp(a, b, (float)_dice.NextDouble());

        private void Deal()
        {
            int n = _s.gears[Round], spare = Round < _s.spare.Length ? _s.spare[Round] : 0; for (int again = 0; again < 4000 && !Chain(n); again++) { }
            for (int i = 0; i < spare; i++) for (int again = 0; again < 60; again++) { var p = new Vector2(Between(-HalfX + 1f, HalfX - 1f), Between(-HalfY + 1f, HalfY - 1f)); if ((p - MotorAt).magnitude < Radius[MotorSize] + 0.9f || (p - WheelAt).magnitude < Radius[WheelSize] + 0.9f) continue; bool near = false; foreach (Vector2 q in Pegs) near |= (p - q).magnitude < 1.15f; if (near) continue; Pegs.Add(p); break; }
            for (int i = Size.Count - 1; i > 0; i--) { int k = _dice.Next(i + 1); (Size[i], Size[k]) = (Size[k], Size[i]); (Answer[i], Answer[k]) = (Answer[k], Answer[i]); }
            for (int i = Pegs.Count - 1; i > 0; i--) { int k = _dice.Next(i + 1); (Pegs[i], Pegs[k]) = (Pegs[k], Pegs[i]); for (int g = 0; g < Answer.Count; g++) Answer[g] = Answer[g] == i ? k : Answer[g] == k ? i : Answer[g]; }
            On.Clear(); Spin.Clear(); for (int i = 0; i < n; i++) { On.Add(-1); Spin.Add(0f); } Held = -1; Turn();
        }
        private bool Chain(int n)
        {
            Pegs.Clear(); Size.Clear(); Answer.Clear(); float r = Radius[MotorSize]; MotorAt = new Vector2(-HalfX + r + 0.3f, Between(-HalfY + r + 0.3f, HalfY - r - 0.3f)); var at = new List<Vector2> { MotorAt }; var size = new List<float> { r };
            for (int i = 0; i <= n; i++)
            {
                int k = i == n ? WheelSize : _dice.Next(Radius.Length); float a = Between(-1.35f, 1.35f), far = size[i] + Radius[k]; Vector2 p = at[i] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far; if (Mathf.Abs(p.x) > HalfX - Radius[k] - 0.2f || Mathf.Abs(p.y) > HalfY - Radius[k] - 0.2f) return false;
                for (int q = 0; q < i; q++) if ((p - at[q]).magnitude < size[q] + Radius[k] + 0.35f) return false; at.Add(p); size.Add(Radius[k]); if (i == n) WheelAt = p; else { Pegs.Add(p); Size.Add(k); Answer.Add(i); }
            }
            return true;
        }

        public int GearOn(int peg) => On.IndexOf(peg);
        /// <summary>Takes what is there, or puts down what is held.</summary>
        public Event Choose(int spot)
        {
            if (Won || spot < 0 || spot >= Spots || WheelSpin != 0f) return Event.None; bool peg = spot < Pegs.Count; int there = peg ? GearOn(spot) : spot - Pegs.Count; if (!peg && (there == Held || On[there] >= 0)) there = -1;
            if (Held < 0) { if (there < 0) return Event.Wrong; Held = there; On[there] = -1; Turn(); return Event.Take; }
            if (!peg) { Held = -1; return Event.Put; } if (there >= 0 || !Fits(Held, Pegs[spot])) return Event.Wrong; On[Held] = spot; Held = -1; Turn(); return WheelSpin != 0f ? Event.Turns : Event.Put;
        }
        public bool Fits(int gear, Vector2 at)
        {
            float r = Radius[Size[gear]] - Mesh; if ((at - MotorAt).magnitude < r + Radius[MotorSize] || (at - WheelAt).magnitude < r + Radius[WheelSize]) return false; for (int i = 0; i < Size.Count; i++) if (i != gear && On[i] >= 0 && (at - Pegs[On[i]]).magnitude < r + Radius[Size[i]]) return false; return true;
        }
        public void Next() { if (WheelSpin == 0f || Won) return; Round++; if (!Won) Deal(); }

        private Vector2 At(int g) => g == Motor ? MotorAt : g == Wheel ? WheelAt : Pegs[On[g]];
        private float Of(int g) => Radius[g == Motor ? MotorSize : g == Wheel ? WheelSize : Size[g]];
        private void Turn()
        {
            var spin = new Dictionary<int, float> { { Motor, 1f } }; var open = new Queue<int>(); open.Enqueue(Motor); Stuck = false;
            while (open.Count > 0) { int a = open.Dequeue(); for (int b = Wheel; b < Size.Count; b++) { if (b == -1 || b == a || (b >= 0 && On[b] < 0) || (At(a) - At(b)).magnitude > Of(a) + Of(b) + Mesh) continue; float w = -spin[a] * Of(a) / Of(b); if (!spin.TryGetValue(b, out float had)) { spin[b] = w; open.Enqueue(b); } else if (had * w < 0f) Stuck = true; } }
            for (int i = 0; i < Spin.Count; i++) Spin[i] = !Stuck && spin.TryGetValue(i, out float w) ? w : 0f; WheelSpin = !Stuck && spin.TryGetValue(Wheel, out float v) ? v : 0f;
        }
        /// <summary>The angle in degrees at which this gear's teeth fall between those of what drives it; `motor` is the motor's angle now.</summary>
        public float Angle(int g, float motor) { _seen.Clear(); return Find(g, motor, out float a) ? a : 0f; }
        private readonly HashSet<int> _seen = new HashSet<int>();
        private static float Teeth(float r) => Mathf.Round(r * 10f);
        private bool Find(int g, float motor, out float angle)
        {
            angle = motor; if (g == Motor) return true; _seen.Add(g); for (int b = Wheel; b < Size.Count; b++)
            {
                if (b == -1 || _seen.Contains(b) || (b >= 0 && On[b] < 0)) continue; Vector2 d = At(g) - At(b); if (d.magnitude > Of(g) + Of(b) + Mesh || !Find(b, motor, out float by)) continue;
                float way = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, na = Teeth(Of(b)), nb = Teeth(Of(g)); angle = way + 180f - (180f - na * (way - by)) / nb; return true;
            }
            return false;
        }
    }
}
