using UnityEngine;

/// The BotW-style cel look on characters. Untick On to get the old materials back (from the next scene).
public sealed class BotwLookSettings : ScriptableObject
{
    public bool on = true;
    public bool rim = true;
    [Tooltip("The rim reads the depth picture 24 times per pixel; the web build is already short of frames.")]
    public bool rimOnWeb;
    public Color shadowColor = new(0.55f, 0.52f, 0.75f);
    [Range(0f, 2f)] public float ambient = 0.5f;
    [Tooltip("How much of a self-lit material's emission stays as glow. The rest becomes colour that can be shaded.")]
    [Range(0f, 1f)] public float glowKept = 0.4f;
    [Range(0f, 10f)] public float rimWidth = 4f;
    [Range(0f, 4f)] public float rimAmount = 1.2f;
}
