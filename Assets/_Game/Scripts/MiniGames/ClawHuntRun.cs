using UnityEngine;

namespace ShiftJam
{
    /// <summary>The rules of the hunt in the claw machine (D-0432), no Unity objects: the claw follows the toy, hangs still,
    /// drops; the toy picks up coins, one at a time. All places are the machine's own x and z.</summary>
    public sealed class ClawHuntRun
    {
        public enum Phase { Follow, Warn, Drop, Hold, Rise }
        private readonly ClawHuntSettings _s;
        private readonly Vector4 _area;
        private readonly Vector2[] _spots;
        private readonly System.Random _dice;
        private float _clock, _lead;
        private Vector2 _last, _walk;

        public Phase Now { get; private set; }
        public Vector2 Claw { get; private set; }
        public float Depth { get; private set; }
        public Vector2 Coin { get; private set; }
        public int Coins { get; private set; }
        public bool Caught { get; private set; }

        public ClawHuntRun(ClawHuntSettings s, Vector4 area, Vector2[] spots, Vector2 claw, Vector2 toy, int seed)
        {
            _s = s; _area = area; _spots = spots; _dice = new System.Random(seed); Claw = claw; _last = toy; _lead = (float)_dice.NextDouble();
            Next(toy);
        }

        private float Hard => Mathf.Clamp01(Coins / (float)_s.quickestAt);
        private Vector2 Kept(Vector2 p) => new Vector2(Mathf.Clamp(p.x, _area.x, _area.y), Mathf.Clamp(p.y, _area.z, _area.w));

        /// <summary>The next coin: one of the open places, not near the toy.</summary>
        private void Next(Vector2 toy)
        {
            Vector2 best = _spots[0]; float far = -1f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = _spots[_dice.Next(_spots.Length)]; float d = Mathf.Min(0.3f, Vector2.Distance(p, toy));
                if (d > far) { far = d; best = p; }
            }
            Coin = best;
        }

        /// <param name="floor">How deep the claw can go where it is.</param>
        /// <param name="open">False when it would land on a toy monster there: then nobody is caught.</param>
        public void Tick(float dt, Vector2 toy, float floor, bool open)
        {
            if (Caught) return;
            if (Vector2.Distance(toy, Coin) <= _s.pickReach) { Coins++; Next(toy); }
            _clock += dt;
            if (dt > 0f) { _walk = Vector2.Lerp(_walk, (toy - _last) / dt, 1f - Mathf.Exp(-12f * dt)); _last = toy; }
            switch (Now)
            {
                case Phase.Follow:
                    // now right on the toy, now ahead of it: where it will be as the claw lands
                    Vector2 to = Kept(toy + Vector2.ClampMagnitude(_walk * (Mathf.Lerp(_s.warn.x, _s.warn.y, Hard) + floor / _s.dropSpeed), _s.ahead) * _lead);
                    Claw = Vector2.MoveTowards(Claw, to, Mathf.Lerp(_s.speed.x, _s.speed.y, Hard) * dt);
                    if (_clock > 0.3f && (Vector2.Distance(Claw, to) <= _s.near || _clock > _s.longest)) Go(Phase.Warn);
                    break;
                case Phase.Warn:
                    if (_clock >= Mathf.Lerp(_s.warn.x, _s.warn.y, Hard)) Go(Phase.Drop);
                    break;
                case Phase.Drop:
                    Depth = Mathf.Min(floor, Depth + _s.dropSpeed * dt);
                    if (Depth < floor) break;
                    if (open && Vector2.Distance(toy, Claw) <= _s.catchReach) Caught = true;
                    Go(Phase.Hold);
                    break;
                case Phase.Hold:
                    if (_clock >= _s.hold) Go(Phase.Rise);
                    break;
                case Phase.Rise:
                    Depth = Mathf.Max(0f, Depth - _s.riseSpeed * dt);
                    if (Depth <= 0f) { _lead = (float)_dice.NextDouble(); Go(Phase.Follow); }
                    break;
            }
        }
        private void Go(Phase p) { Now = p; _clock = 0f; }
    }
}
