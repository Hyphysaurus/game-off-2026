using UnityEngine;

namespace ShiftJam
{
    /// <summary>The spinning tops' rules (D-0443), no scene objects: two tops on a shallow round tray; off the edge or out of
    /// spin loses the round. Top 0 is the player's.</summary>
    public sealed class TopRun
    {
        public struct Top { public Vector2 At, Speed; public float Spin, Wait; public bool Out; }
        private readonly TopSettings _s;
        private readonly System.Random _dice;
        public readonly Top[] Tops = new Top[2];
        private readonly int[] _won = new int[2];
        private float _pause, _think, _off;
        private bool _wantDash;
        /// <summary>How hard they met in the last tick.</summary>
        public float Knock { get; private set; }
        public bool Dashed { get; private set; }
        /// <summary>Who won a round in the last tick: 0, 1 or -1.</summary>
        public int RoundTo { get; private set; } = -1;
        public bool Pausing => _pause > 0f;
        public int Won(int who) => _won[who];
        public bool Over => _won[0] >= _s.rounds || _won[1] >= _s.rounds;

        public TopRun(TopSettings s, int seed) { _s = s; _dice = new System.Random(seed); Round(); }

        private void Round()
        {
            for (int i = 0; i < 2; i++) Tops[i] = new Top { At = new Vector2(0f, (i == 0 ? -0.6f : 0.6f) * _s.tray), Spin = 1f, Wait = 0.8f };
        }

        public void Tick(float dt, Vector2 stick, bool dash)
        {
            Knock = 0f; Dashed = false; RoundTo = -1;
            if (Over) return;
            dt = Mathf.Min(dt, 0.1f); int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.008f));
            for (int i = 0; i < steps; i++) { Step(dt / steps, stick, dash && i == 0); if (RoundTo >= 0) return; }
        }

        private void Step(float dt, Vector2 stick, bool dash)
        {
            if (_pause > 0f)
            {
                _pause -= dt;   // whoever is off the tray rolls on
                for (int i = 0; i < 2; i++) if (Tops[i].Out) Tops[i].At += Tops[i].Speed * dt;
                if (_pause <= 0f) Round();
                return;
            }
            Think(dt, out Vector2 go, out bool jump);
            Drive(ref Tops[0], dt, stick, dash, _s.push); Drive(ref Tops[1], dt, go, jump, _s.push * _s.itsPush);
            Vector2 off = Tops[1].At - Tops[0].At; float far = off.magnitude;
            if (far < _s.size * 2f)
            {
                Vector2 n = far > 0.001f ? off / far : Vector2.up; float into = Vector2.Dot(Tops[0].Speed - Tops[1].Speed, n);
                float apart = (_s.size * 2f - far) * 0.5f; Tops[0].At -= n * apart; Tops[1].At += n * apart;
                if (into > 0f)
                {
                    // the one that rams, and the one with more spin, throws the other further and takes more of its spin
                    float mine = Mathf.Max(0f, Vector2.Dot(Tops[0].Speed, n)), its = Mathf.Max(0f, -Vector2.Dot(Tops[1].Speed, n));
                    float share = Mathf.Clamp(0.5f + 0.35f * (mine - its) / Mathf.Max(0.01f, mine + its) + (Tops[0].Spin - Tops[1].Spin) * 0.3f, 0.15f, 0.85f), hard = into + Mathf.Min(into, _s.kick);
                    Tops[0].Speed -= n * (hard * (1f - share) * 1.6f); Tops[1].Speed += n * (hard * share * 1.6f);
                    Tops[0].Spin -= _s.knockCost * Mathf.Clamp01(its / 20f); Tops[1].Spin -= _s.knockCost * Mathf.Clamp01(mine / 20f); Knock = Mathf.Max(Knock, into);
                }
            }
            for (int i = 0; i < 2; i++)
            {
                if (Tops[i].At.magnitude <= _s.tray && Tops[i].Spin > 0f) continue;
                Tops[i].Out = true; RoundTo = 1 - i; _won[1 - i]++; _pause = _s.roundPause;
                return;
            }
        }

        private void Drive(ref Top t, float dt, Vector2 stick, bool dash, float push)
        {
            stick = Vector2.ClampMagnitude(stick, 1f); t.Wait -= dt; t.Spin -= dt / _s.spinSeconds;
            t.Speed += (stick * push - t.At * _s.bowl) * dt; t.Speed *= Mathf.Exp(-_s.drag * dt);
            if (dash && t.Wait <= 0f && stick.sqrMagnitude > 0.04f) { t.Speed += stick.normalized * _s.dash; t.Spin -= _s.dashCost; t.Wait = _s.dashWait; Dashed = true; }
            t.At += t.Speed * dt;
        }

        /// <summary>The computer's top: at the player's, never past the edge; it changes its aim a little twice a second.</summary>
        private void Think(float dt, out Vector2 go, out bool jump)
        {
            _think -= dt;
            if (_think <= 0f) { _think = 0.5f; _off = ((float)_dice.NextDouble() - 0.5f) * 50f; _wantDash = _dice.NextDouble() < _s.itsDash; }
            go = Aim(1, _off, out jump); jump &= _wantDash;
        }

        /// <summary>Which way a top should go: to the other one, or back from the edge. Also the checks' robot.</summary>
        public Vector2 Aim(int who, float off, out bool jump)
        {
            Top me = Tops[who], it = Tops[1 - who]; Vector2 soon = me.At + me.Speed * 0.35f; jump = false;
            if (soon.magnitude > _s.tray * 0.8f) return -soon.normalized;
            Vector2 to = it.At + it.Speed * 0.15f - me.At;
            jump = to.magnitude < 9f && (me.At + to.normalized * (_s.dash / _s.drag * 0.6f)).magnitude < _s.tray;   // only where it would not carry it off
            return Quaternion.Euler(0f, 0f, off) * to.normalized;
        }
    }
}
