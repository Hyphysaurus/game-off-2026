using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0368: its beat once the game is the player's: the opening over (or, on a Continue, no opening at all) and
    /// no title on the screen. The very first things to learn (move, look).</summary>
    public sealed class TeachAfterOpening : TeachTrigger
    {
        protected override void Update()
        {
            if (beat != null && !beat.Done && !TitleMenu.IsOpen && !Opening.Playing && Player != null) Due();
            base.Update();
        }
    }
}
