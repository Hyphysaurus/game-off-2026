using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// On something built round a whole house or room in a few large pieces (the house's outside, D-0621). Such a piece reaches past both sides of a
    /// Flat Zone's lane, so by its size alone it reads as a thing that crosses the lane, which a zone never cuts away. This says it is a shell: every
    /// zone it stands round takes all of it out of the picture while someone is in there (its shadow stays), and puts it back.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FlatShell : MonoBehaviour { }
}
