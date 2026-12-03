namespace ShiftJam
{
    /// <summary>A thing only one size of the player can use (a fan's wind, a launch pad, a portal, a switch), unless Any
    /// Size is on. The house map reads it (D-0394) to light what the player can use at the size they are.</summary>
    public interface ISizeGated
    {
        bool AnySize { get; }
        ShiftSize RequiredSize { get; }
    }
}
