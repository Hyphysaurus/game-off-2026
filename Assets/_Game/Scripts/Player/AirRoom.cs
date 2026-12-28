using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// How much higher he may still be lifted in this flight (D-0633). Every move in the air lifts a little, and one after the other they came to more than any jump
    /// there is: the steps that want the spring shoes were no longer theirs. So the lifts together end at <c>most</c> over where he last stood or held on, or where plain
    /// jumps, wall kicks, the shoes or a pad would have taken him, if that is higher. Without one of the new moves in the flight nothing is ever cut.
    /// World units, nothing of Unity's scene in it.
    /// </summary>
    public struct AirRoom
    {
        private float _stood, _plain; private bool _moved;

        /// <summary>He stands here, or a line, a wall or a bar holds him: it counts from here again.</summary>
        public void Stand(float y, float jump) { _stood = y; _plain = y + jump; _moved = false; }
        /// <summary>A pad throws him: a flight of its own, to the pad's height.</summary>
        public void Throw(float y, float high) { _stood = y; _plain = y + high; _moved = false; }
        /// <summary>Something else brings him this high: a line that lets go, a hit, wind, the jetpack.</summary>
        public void Reaches(float y) => _plain = Mathf.Max(_plain, y);
        /// <summary>He took off higher than a plain jump: from here on it is counted.</summary>
        public void Big() => _moved = true;

        /// <summary>What is left of a new move's lift, from the height it starts at (<paramref name="from"/>: where a rise still going would end).</summary>
        public float Move(float from, float rises, float most) { _moved = true; return Left(from, rises, most); }
        /// <summary>The same for a jump in the air the game had before: a wall kick, the spring shoes. Two walls facing each other are still kicked up as high as they go.</summary>
        public float Jump(float from, float rises, float most) { _plain += rises; return _moved ? Left(from, rises, most) : rises; }

        private float Left(float from, float rises, float most) => Mathf.Clamp(Mathf.Max(_stood + most, _plain) - from, 0f, rises);
    }
}
