using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One board of the parking jam (D-0447), no scene objects: cars that only drive along their own line on six by six
    /// places. Row 0 is the far one; the first car leaves to the right of row <see cref="ExitRow"/>.</summary>
    public sealed class JamRun
    {
        public const int Size = 6, ExitRow = 2;
        public struct Car { public int X, Y, Long; public bool Across; }
        public readonly List<Car> Cars = new List<Car>();
        private readonly string _cells;
        private int _last = -1, _lastFrom;
        public int Moves { get; private set; }
        public bool Won => Cars.Count > 0 && Cars[0].X + Cars[0].Long == Size;

        public JamRun(string cells) { _cells = cells; Reset(); }

        public void Reset()
        {
            Cars.Clear(); Moves = 0; _last = -1; if (_cells == null || _cells.Length != Size * Size) return;
            for (char c = 'A'; c <= 'Z'; c++)
            {
                int at = _cells.IndexOf(c); if (at < 0) continue;
                int count = 0; foreach (char other in _cells) if (other == c) count++;
                Cars.Add(new Car { X = at % Size, Y = at / Size, Long = count, Across = at % Size < Size - 1 && _cells[at + 1] == c });
            }
        }

        public int At(int x, int y)
        {
            for (int i = 0; i < Cars.Count; i++) { Car c = Cars[i]; if (c.Across ? y == c.Y && x >= c.X && x < c.X + c.Long : x == c.X && y >= c.Y && y < c.Y + c.Long) return i; }
            return -1;
        }

        /// <summary>Drives a car along its line as far as it goes, at most <paramref name="by"/> places (right and near are
        /// plus). Driving one car on and on is one move; driven back to where it was, none.</summary>
        /// <returns>The places it went.</returns>
        public int Drive(int car, int by)
        {
            Car c = Cars[car]; int step = by > 0 ? 1 : -1, went = 0, from = c.Across ? c.X : c.Y;
            while (went != by)
            {
                int front = (c.Across ? c.X : c.Y) + (step > 0 ? c.Long : -1);
                if (front < 0 || front >= Size || At(c.Across ? front : c.X, c.Across ? c.Y : front) >= 0) break;
                if (c.Across) c.X += step; else c.Y += step;
                Cars[car] = c; went += step;
            }
            if (went == 0) return 0;
            if (_last != car) { _last = car; _lastFrom = from; Moves++; }
            else if ((c.Across ? c.X : c.Y) == _lastFrom) { _last = -1; Moves--; }
            return went;
        }

        /// <summary>The places a click at (x, y) asks this car to go: 0 when it is not in its line.</summary>
        public int Toward(int car, int x, int y)
        {
            Car c = Cars[car]; int at = c.Across ? x : y, from = c.Across ? c.X : c.Y;
            if (c.Across ? y != c.Y : x != c.X) return 0;
            return at < from ? at - from : at >= from + c.Long ? at - (from + c.Long - 1) : 0;
        }
    }
}
