using UnityEngine;
using Option = ShiftJam.ToyBoxSettings.Option;

namespace ShiftJam
{
    /// <summary>
    /// What each row of the toy box's options does (D-0612): one place between the rows' words (ToyBoxSettings > Options) and
    /// PlayerOptions, which keeps them. A new setting is one Option, one row in the asset and its lines here.
    /// </summary>
    internal static class PlayerOptionRows
    {
        private static bool _fullscreenWanted;   // Screen.fullScreen changes at the end of the frame: the row says what was asked for

        /// <summary>Before the options are shown.</summary>
        internal static void Begin() => _fullscreenWanted = PlayerOptions.Fullscreen;

        /// <summary>Shown as a bar of blocks; the others are a choice of words, or (Credits) a thing to open.</summary>
        internal static bool IsBar(Option what) => what == Option.Volume || what == Option.LookSpeed;
        internal static bool Opens(Option what) => what == Option.Credits;
        internal static bool Usable(Option what) => what != Option.Body || PlayerBody.Count > 1;
        /// <summary>It does nothing in the editor (it would change the editor itself).</summary>
        internal static bool BuiltOnly(Option what) => Application.isEditor && (what == Option.Fullscreen || what == Option.Graphics);

        /// <summary>How full a bar is, 0 to 1.</summary>
        internal static float Share(Option what) => what == Option.Volume ? PlayerOptions.Volume : what == Option.LookSpeed ? PlayerOptions.LookScale / PlayerOptions.MaxLook : 0f;

        internal static void SetShare(Option what, float share)
        {
            if (what == Option.Volume) PlayerOptions.Volume = share;
            else if (what == Option.LookSpeed) PlayerOptions.LookScale = share * PlayerOptions.MaxLook;
        }

        internal static string Value(ToyBoxSettings.OptionRow row)
        {
            switch (row.what)
            {
                case Option.Volume: return Mathf.RoundToInt(PlayerOptions.Volume * 100f) + "%";
                case Option.LookSpeed: return PlayerOptions.LookScale.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "x";
                case Option.Body: return PlayerBody.Count > 0 ? PlayerBody.NameOf(Mathf.Clamp(PlayerOptions.Body, 0, PlayerBody.Count - 1)).ToUpperInvariant() : "";
                case Option.Credits: return "";
                default: int at = IsOn(row.what) ? 1 : 0; return row.values != null && at < row.values.Length ? row.values[at] : at == 1 ? "ON" : "OFF";
            }
        }

        /// <summary>One step down (-1) or up (+1). A bar stops at its ends, a choice goes round. False: nothing changed.</summary>
        internal static bool Step(Option what, int way)
        {
            switch (what)
            {
                case Option.Volume: { float was = PlayerOptions.Volume; PlayerOptions.Volume += way * PlayerOptions.VolumeStep; return !Mathf.Approximately(was, PlayerOptions.Volume); }
                case Option.LookSpeed: { float was = PlayerOptions.LookScale; PlayerOptions.LookScale += way * PlayerOptions.LookStep; return !Mathf.Approximately(was, PlayerOptions.LookScale); }
                case Option.Body:
                    int count = PlayerBody.Count;
                    if (count < 2) return false;
                    PlayerOptions.Body = ((Mathf.Clamp(PlayerOptions.Body, 0, count - 1) + way) % count + count) % count;
                    return true;
                case Option.Fullscreen: _fullscreenWanted = !_fullscreenWanted; PlayerOptions.Fullscreen = _fullscreenWanted; return true;
                case Option.Graphics: PlayerOptions.HighGraphics = !PlayerOptions.HighGraphics; return true;
                case Option.InvertY: PlayerOptions.InvertY = !PlayerOptions.InvertY; return true;
                case Option.Shots: PlayerOptions.FoamDarts = !PlayerOptions.FoamDarts; return true;
                case Option.Outlines: PlayerOptions.StrongOutline = !PlayerOptions.StrongOutline; return true;
                default: return false;
            }
        }

        private static bool IsOn(Option what)
        {
            switch (what)
            {
                case Option.Fullscreen: return _fullscreenWanted;
                case Option.Graphics: return PlayerOptions.HighGraphics;
                case Option.InvertY: return PlayerOptions.InvertY;
                case Option.Shots: return PlayerOptions.FoamDarts;
                case Option.Outlines: return PlayerOptions.StrongOutline;
                default: return false;
            }
        }
    }
}
