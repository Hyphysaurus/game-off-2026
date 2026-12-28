using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A trellis as sums only (Trellis draws it, TrellisMotion moves along it; a check can run both without Unity's scene): a lattice as wide as it is, bent
    /// along a curve. A place on it is two numbers: along (from its foot) and aside (from its middle, to the right). World units.
    /// </summary>
    public sealed class TrellisShape
    {
        /// <summary>A way through, or a hole to climb round: its middle and size, along and aside.</summary>
        [System.Serializable]
        public struct Hole { public Vector2 at, size; }

        private const int Steps = 16;
        private readonly Vector3[] _p, _t, _n; private readonly bool[,] _there; private readonly float _each;
        public readonly float Length, Wide, CellAlong, CellAside; public readonly int Along, Aside; public readonly Vector3 Across;

        /// <param name="way">Its curve goes through these, from the foot up.</param>
        /// <param name="across">To the right of somebody who climbs up it.</param>
        public TrellisShape(IReadOnlyList<Vector3> way, Vector3 across, float wide, float cell, IReadOnlyList<Hole> holes)
        {
            Across = across.normalized; Wide = wide; var fine = new List<Vector3> { way[0] }; int n = way.Count;
            Vector3 K(int i) => i < 0 ? 2f * way[0] - way[1] : i >= n ? 2f * way[n - 1] - way[n - 2] : way[i];
            for (int i = 0; i < n - 1; i++) for (int k = 1; k <= Steps; k++) fine.Add(Curve(K(i - 1), K(i), K(i + 1), K(i + 2), k / (float)Steps));
            var far = new float[fine.Count]; for (int i = 1; i < fine.Count; i++) far[i] = far[i - 1] + Vector3.Distance(fine[i - 1], fine[i]); Length = far[fine.Count - 1];

            // the same again in even steps
            int count = Mathf.Max(8, Mathf.CeilToInt(Length / 0.1f)); _each = Length / count; _p = new Vector3[count + 1]; _t = new Vector3[count + 1]; _n = new Vector3[count + 1];
            for (int i = 0, at = 0; i <= count; i++) { float d = i * _each; while (at < far.Length - 2 && far[at + 1] < d) at++; _p[i] = Vector3.Lerp(fine[at], fine[at + 1], Mathf.InverseLerp(far[at], far[at + 1], d)); }
            for (int i = 0; i <= count; i++) { Vector3 t = _p[Mathf.Min(i + 1, count)] - _p[Mathf.Max(i - 1, 0)]; _t[i] = t.normalized; _n[i] = Vector3.Cross(t, Across).normalized; }

            Along = Mathf.Max(1, Mathf.RoundToInt(Length / cell)); Aside = Mathf.Max(1, Mathf.RoundToInt(wide / cell)); CellAlong = Length / Along; CellAside = wide / Aside; _there = new bool[Along, Aside];
            for (int i = 0; i < Along; i++) for (int j = 0; j < Aside; j++)
            {
                float a = (i + 0.5f) * CellAlong, u = (j + 0.5f) * CellAside - wide * 0.5f; bool there = true;
                if (holes != null) foreach (Hole h in holes) if (Mathf.Abs(a - h.at.x) < h.size.x * 0.5f && Mathf.Abs(u - h.at.y) < h.size.y * 0.5f) there = false;
                _there[i, j] = there;
            }
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        private int Find(float along, out float k) { float f = Mathf.Clamp(along, 0f, Length) / _each; int i = Mathf.Min((int)f, _p.Length - 2); k = f - i; return i; }
        public Vector3 At(float along, float aside) { int i = Find(along, out float k); return Vector3.Lerp(_p[i], _p[i + 1], k) + Across * aside; }
        /// <summary>The way on, along it.</summary>
        public Vector3 On(float along) { int i = Find(along, out float k); return Vector3.Lerp(_t[i], _t[i + 1], k).normalized; }
        /// <summary>Out of it, to the side it is climbed on: flat on a wall, straight down under a roof.</summary>
        public Vector3 Out(float along) { int i = Find(along, out float k); return Vector3.Lerp(_n[i], _n[i + 1], k).normalized; }

        public bool Cell(int i, int j) => i >= 0 && j >= 0 && i < Along && j < Aside && _there[i, j];
        /// <summary>There is lattice there, not a hole and not the air beside it.</summary>
        public bool Holds(float along, float aside) => along >= 0f && along <= Length && Mathf.Abs(aside) <= Wide * 0.5f && Cell(Mathf.Min((int)(along / CellAlong), Along - 1), Mathf.Min((int)((aside + Wide * 0.5f) / CellAside), Aside - 1));
        /// <summary>Where two laths cross: counted from the foot and from the left.</summary>
        public bool Crossing(int i, int j) => Cell(i, j) || Cell(i - 1, j) || Cell(i, j - 1) || Cell(i - 1, j - 1);
        public Vector3 CrossingAt(int i, int j) => At(i * CellAlong, j * CellAside - Wide * 0.5f);

        /// <summary>The crossing nearest to a place, but not <paramref name="taken"/>. False: none within two cells.</summary>
        public bool Nearest(float along, float aside, Vector2Int taken, out Vector2Int best)
        {
            float a = along / CellAlong, u = (aside + Wide * 0.5f) / CellAside, near = float.MaxValue; best = default; int i0 = Mathf.RoundToInt(a), j0 = Mathf.RoundToInt(u);
            for (int i = i0 - 2; i <= i0 + 2; i++) for (int j = j0 - 2; j <= j0 + 2; j++)
            {
                if (i == taken.x && j == taken.y || !Crossing(i, j)) continue; float x = (i - a) * CellAlong, y = (j - u) * CellAside, d = x * x + y * y; if (d < near) { near = d; best = new Vector2Int(i, j); }
            }
            return near < float.MaxValue;
        }
    }
}
