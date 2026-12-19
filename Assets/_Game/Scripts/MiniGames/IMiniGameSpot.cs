namespace ShiftJam
{
    /// <summary>Marks a mini game that has no <see cref="MiniGameSession"/> (the player walks about freely in it), so that the
    /// console's `game` command and the headless check find it too.</summary>
    public interface IMiniGameSpot { }
}
