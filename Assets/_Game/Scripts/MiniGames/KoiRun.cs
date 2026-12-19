using UnityEngine;

namespace ShiftJam
{
    /// <summary>One round of fishing (D-0450), no scene objects. Flat: x to the right, y away from the shore, 0 in the middle
    /// of the water that is fished.</summary>
    public sealed class KoiRun
    {
        public enum Phase { Float, Nibble, Bite, Reel, Shown, Over }
        public enum Word { None, Landed, Scared, Missed, Broke, Off }
        public struct Koi { public Vector2 At, To; public float Way, Fright; }
        private readonly KoiSettings _s;
        private readonly System.Random _dice;
        public readonly Koi[] Fish;
        private float _still, _clock;
        private int _nibbles;
        public Phase Now { get; private set; }
        public Word Last { get; private set; }
        public Vector2 Float { get; private set; }
        /// <summary>The koi at the float, or -1.</summary>
        public int On { get; private set; } = -1;
        public int Landed { get; private set; }
        public int Lost { get; private set; }
        /// <summary>1 where it was hooked, 0 at the shore.</summary>
        public float Far { get; private set; }
        public float Strain { get; private set; }
        public bool Pulling { get; private set; }
        /// <summary>Seconds since the last nibble, for the float's dip.</summary>
        public float SinceNibble { get; private set; } = 9f;
        private Vector2 _hooked;

        public KoiRun(KoiSettings s, int fish, int seed)
        {
            _s = s; _dice = new System.Random(seed); Fish = new Koi[fish]; Float = new Vector2(0f, -s.half.y * 0.4f);
            for (int i = 0; i < fish; i++) { Fish[i].At = Spot(); Fish[i].To = Spot(); Fish[i].Way = R(0f, 360f); }
        }
        private float R(float a, float b) => a + (float)_dice.NextDouble() * (b - a);
        private Vector2 Spot() => new Vector2(R(-_s.half.x, _s.half.x), R(-_s.half.y * 0.6f, _s.half.y));

        public void Tick(float dt, Vector2 stick, bool press, bool hold)
        {
            dt = Mathf.Min(dt, 0.1f); if (Now == Phase.Over) return;
            SinceNibble += dt; Swim(dt);
            switch (Now)
            {
                case Phase.Float:
                    Move(stick, dt); if (_still < _s.still) { On = -1; break; }
                    if (On < 0) { float near = _s.notice; for (int i = 0; i < Fish.Length; i++) { float d = (Fish[i].At - Float).magnitude; if (Fish[i].Fright <= 0f && d < near) { near = d; On = i; } } }
                    if (On >= 0 && (Fish[On].At - Float).magnitude < 1.1f) { Now = Phase.Nibble; _nibbles = _dice.Next(_s.nibbles.x, _s.nibbles.y + 1); _clock = R(_s.between.x, _s.between.y); }
                    break;
                case Phase.Nibble:
                    if (press || stick.sqrMagnitude > 0.1f) { Last = Word.Scared; Scare(); Now = Phase.Float; _still = 0f; break; }
                    if ((_clock -= dt) > 0f) break;
                    if (_nibbles-- > 0) { SinceNibble = 0f; _clock = R(_s.between.x, _s.between.y); }
                    else { Now = Phase.Bite; _clock = Mathf.Lerp(_s.strike.x, _s.strike.y, Mathf.Clamp01(Landed / (float)Mathf.Max(1, _s.starKoi - 1))); }
                    break;
                case Phase.Bite:
                    if (press) { Now = Phase.Reel; _hooked = Float; Far = 1f; Strain = 0f; Pulling = false; _clock = R(_s.calm.x, _s.calm.y) * 0.6f; }
                    else if ((_clock -= dt) <= 0f) Lose(Word.Missed);
                    break;
                case Phase.Reel:
                    if ((_clock -= dt) <= 0f) { Pulling = !Pulling; _clock = Pulling ? R(_s.pull.x, _s.pull.y) : R(_s.calm.x, _s.calm.y); }
                    Far += dt * (hold ? -_s.reel * (Pulling ? 0.25f : 1f) : Pulling ? _s.reel * 0.4f : _s.reel * 0.15f);
                    Strain = Mathf.Max(0f, Strain + dt * (!hold ? -_s.ease : Pulling ? _s.strain * (1f + _s.strainMore * Landed) : -_s.ease * 0.15f));
                    Float = Fish[On].At = Vector2.LerpUnclamped(new Vector2(_hooked.x * 0.3f, -_s.half.y - 1f), _hooked, Far);
                    if (Strain >= 1f) Lose(Word.Broke); else if (Far > 1.35f) Lose(Word.Off);
                    else if (Far <= 0f) { Landed++; Last = Word.Landed; Now = Phase.Shown; _clock = _s.shown; }
                    break;
                case Phase.Shown:
                    if ((_clock -= dt) > 0f) break;
                    if (Last == Word.Landed) { Fish[On].At = new Vector2(R(-_s.half.x, _s.half.x), _s.half.y); Fish[On].To = Spot(); Fish[On].Fright = _s.fright; }
                    On = -1; _still = 0f; Strain = 0f; Float = new Vector2(Mathf.Clamp(Float.x, -_s.half.x, _s.half.x), -_s.half.y * 0.4f); Now = Lost >= _s.lost ? Phase.Over : Phase.Float;
                    break;
            }
        }

        private void Move(Vector2 stick, float dt)
        {
            if (stick.sqrMagnitude < 0.02f) { _still += dt; return; }
            _still = 0f; Vector2 to = Float + Vector2.ClampMagnitude(stick, 1f) * (_s.floatSpeed * dt); Float = new Vector2(Mathf.Clamp(to.x, -_s.half.x, _s.half.x), Mathf.Clamp(to.y, -_s.half.y, _s.half.y));
        }
        private void Scare() { if (On >= 0) { Fish[On].Fright = _s.fright; Fish[On].To = Float + (Fish[On].At - Float + new Vector2(0.01f, 0.02f)).normalized * 14f; } On = -1; }
        private void Lose(Word why) { Lost++; Last = why; int was = On; Scare(); On = was; Now = Phase.Shown; _clock = _s.shown; }

        private void Swim(float dt)
        {
            for (int i = 0; i < Fish.Length; i++)
            {
                if (i == On && (Now == Phase.Reel || (Now == Phase.Shown && Last == Word.Landed))) continue;
                Koi f = Fish[i]; f.Fright -= dt; bool called = i == On && Now <= Phase.Bite; Vector2 to = called ? Float : f.To, way = to - f.At;
                if (called && way.magnitude < 0.9f) { Fish[i] = f; continue; }
                if (!called && way.magnitude < 1f) { f.To = Spot(); way = f.To - f.At; }
                f.Way = Mathf.MoveTowardsAngle(f.Way, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, (f.Fright > _s.fright - 1.5f ? 900f : called ? 400f : 90f) * dt);
                float v = f.Fright > _s.fright - 1.2f ? _s.swim.y : called ? _s.swim.x * 1.6f : _s.swim.x, a = f.Way * Mathf.Deg2Rad; f.At += new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (v * dt);
                f.At = new Vector2(Mathf.Clamp(f.At.x, -_s.half.x - 1f, _s.half.x + 1f), Mathf.Clamp(f.At.y, -_s.half.y, _s.half.y + 1f)); Fish[i] = f;
            }
        }
    }
}
