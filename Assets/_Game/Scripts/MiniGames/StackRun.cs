using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The rules of the block tower (D-0431), no Unity objects: a block swings over the tower, now along x, now along
    /// y; dropped, what hangs over is cut off.</summary>
    public sealed class StackRun
    {
        private readonly StackSettings _s;
        public readonly List<Rect> Blocks = new List<Rect>();   // the first is the ground block and does not count
        public Vector2 At { get; private set; }
        public Vector2 Size { get; private set; }
        public bool AlongX { get; private set; }
        public bool Over { get; private set; }
        public int Count => Blocks.Count - 1;
        /// <summary>The last drop: what fell off (empty when nothing did), and was it exact.</summary>
        public Rect Cut { get; private set; }
        public bool Exact { get; private set; }
        private float _out, _way = 1f;

        public StackRun(StackSettings s)
        {
            _s = s; Size = Vector2.one * s.width;
            Blocks.Add(new Rect(-s.width * 0.5f, -s.width * 0.5f, s.width, s.width));
            Next();
        }

        private Rect Last => Blocks[Blocks.Count - 1];
        public float Speed => Mathf.Min(_s.topSpeed, _s.speed + _s.quicker * Count);
        /// <summary>How far off the middle of the tower the swinging block is.</summary>
        public float Off => _out;

        private void Next() { AlongX = !AlongX; _out = -_s.swing; _way = 1f; Place(); }
        private void Place() => At = Last.center + (AlongX ? new Vector2(_out, 0f) : new Vector2(0f, _out));

        public void Tick(float dt)
        {
            if (Over) return;
            _out += _way * Speed * Mathf.Min(dt, 0.1f);
            if (Mathf.Abs(_out) >= _s.swing) { _out = Mathf.Sign(_out) * _s.swing; _way = -Mathf.Sign(_out); }
            Place();
        }

        public void Drop()
        {
            if (Over) return;
            Rect under = Last; Cut = default; Exact = false;
            float wide = AlongX ? Size.x : Size.y, left = wide - Mathf.Abs(_out);
            if (left <= 0.05f) { Cut = new Rect(At - Size * 0.5f, Size); Over = true; return; }
            if (Mathf.Abs(_out) <= _s.exact)
            {
                Exact = true;
                Vector2 grown = Vector2.Min(Size + Vector2.one * _s.giveBack, Vector2.one * _s.width);
                Blocks.Add(new Rect(under.center - grown * 0.5f, grown)); Size = grown;
                Next(); return;
            }
            Vector2 size = AlongX ? new Vector2(left, Size.y) : new Vector2(Size.x, left);
            Vector2 middle = under.center + (AlongX ? new Vector2(_out * 0.5f, 0f) : new Vector2(0f, _out * 0.5f));
            float side = Mathf.Sign(_out), lost = wide - left;
            Vector2 cutSize = AlongX ? new Vector2(lost, Size.y) : new Vector2(Size.x, lost);
            Cut = new Rect(middle + (AlongX ? new Vector2(side * wide * 0.5f, 0f) : new Vector2(0f, side * wide * 0.5f)) - cutSize * 0.5f, cutSize);
            Blocks.Add(new Rect(middle - size * 0.5f, size)); Size = size;
            Next();
        }
    }
}
