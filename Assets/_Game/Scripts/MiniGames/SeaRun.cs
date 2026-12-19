using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>One side's sea (D-0469), no Unity objects: where its ships lie and where it was shot at. Cells run from the bottom
    /// left, row by row. Ships never touch, not even at a corner.</summary>
    public sealed class SeaRun
    {
        public const int Side = 8, Cells = Side * Side;
        public struct Ship { public int First, Length, Hits; public bool Up; public bool Sunk => Hits >= Length; public int Cell(int i) => First + i * (Up ? Side : 1); }
        private readonly int[] _ship = new int[Cells];   // 0 water, otherwise the ship's number from 1
        public readonly bool[] Shot = new bool[Cells];
        public readonly Ship[] Ships;
        public int Afloat { get; private set; }
        public bool Hit(int cell) => Shot[cell] && _ship[cell] > 0;
        public int ShipAt(int cell) => _ship[cell] - 1;

        public SeaRun(int[] lengths, System.Random dice)
        {
            Ships = new Ship[lengths.Length]; Afloat = lengths.Length; bool done = false;
            while (!done)
            {
                System.Array.Clear(_ship, 0, Cells); done = true;
                for (int n = 0; n < lengths.Length && done; n++)
                {
                    bool lies = false;
                    for (int tries = 0; tries < 200 && !lies; tries++)
                    {
                        bool up = dice.Next(2) == 0; int x = dice.Next(up ? Side : Side - lengths[n] + 1), y = dice.Next(up ? Side - lengths[n] + 1 : Side); var ship = new Ship { First = y * Side + x, Length = lengths[n], Up = up };
                        lies = true; for (int i = 0; i < ship.Length && lies; i++) foreach (int c in Round(ship.Cell(i))) if (_ship[c] != 0) { lies = false; break; }
                        if (!lies) continue; for (int i = 0; i < ship.Length; i++) _ship[ship.Cell(i)] = n + 1; Ships[n] = ship;
                    }
                    done = lies;
                }
            }
        }

        /// <summary>A cell and all that touch it.</summary>
        public static IEnumerable<int> Round(int cell) { int x = cell % Side, y = cell / Side; for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (x + dx >= 0 && y + dy >= 0 && x + dx < Side && y + dy < Side) yield return (y + dy) * Side + x + dx; }

        /// <returns>0 water, 1 a hit, 2 a hit that sinks, -1 there was a shot already.</returns>
        public int Shoot(int cell)
        {
            if (cell < 0 || cell >= Cells || Shot[cell]) return -1; Shot[cell] = true; int n = _ship[cell] - 1; if (n < 0) return 0;
            Ships[n].Hits++; if (!Ships[n].Sunk) return 1; Afloat--; return 2;
        }

        /// <summary>A good shot, from only what the shooter knows: counts for every cell the ways a ship still afloat could lie on it,
        /// those through an open hit far more; careless, any cell.</summary>
        public int Aim(System.Random dice, double careless)
        {
            var free = new List<int>(); for (int i = 0; i < Cells; i++) if (!Shot[i]) free.Add(i); if (free.Count == 0) return -1; if (dice.NextDouble() < careless) return free[dice.Next(free.Count)];
            var never = new bool[Cells]; for (int i = 0; i < Cells; i++) if (Shot[i] && _ship[i] == 0) never[i] = true;
            foreach (Ship s in Ships) if (s.Sunk) for (int i = 0; i < s.Length; i++) foreach (int c in Round(s.Cell(i))) never[c] = true;
            var worth = new int[Cells];
            foreach (Ship s in Ships)
            {
                if (s.Sunk) continue;
                for (int up = 0; up < 2; up++) for (int y = 0; y < Side - (up == 1 ? s.Length - 1 : 0); y++) for (int x = 0; x < Side - (up == 0 ? s.Length - 1 : 0); x++)
                {
                    int hits = 0; bool can = true; for (int i = 0; i < s.Length && can; i++) { int c = (y + i * up) * Side + x + i * (1 - up); if (never[c]) can = false; else if (Shot[c]) hits++; } if (!can) continue;
                    int w = 1; for (int i = 0; i < hits; i++) w *= 30; for (int i = 0; i < s.Length; i++) worth[(y + i * up) * Side + x + i * (1 - up)] += w;
                }
            }
            int best = -1, pick = free[0], same = 0; foreach (int c in free) { if (worth[c] > best) { best = worth[c]; pick = c; same = 1; } else if (worth[c] == best && dice.Next(++same) == 0) pick = c; }
            return pick;
        }
    }
}
