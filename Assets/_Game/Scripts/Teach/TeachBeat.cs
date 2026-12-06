using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0368, his "we are missing key components about TEACHING our players how to play ... toasts or beats in gently, and
    /// way before" and "modular components, avoid hardcoding": ONE thing to teach, as data. Its words go out through the
    /// game's own toasts (a Tip card with key caps: &lt;b&gt;Space&lt;/b&gt; draws as a key, its pop and its sound), or as the toy's
    /// own line (Say, the wobbling words), once per save slot. Which moment shows it is not here: a trigger component holds
    /// the beat (TeachAfterOpening, TeachAfterMoving, TeachNearby, TeachOnEvent), so any beat can be fired by any moment,
    /// and a moment can be put on anything. Assets in Data/Teach (made by Shift Jam > Teach > Land Teaching Beats).
    /// Every word is a PLACEHOLDER for him to rewrite.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Teach Beat", fileName = "Teach_")]
    public sealed class TeachBeat : ScriptableObject
    {
        public enum Voice { Tip, Toy }

        [Tooltip("Remembered per save slot as teach:<id>: shown once.")] public string id = "";
        [Tooltip("Off: never shown.")] public bool on = true;
        [Tooltip("Tip: a card with key caps. Toy: the toy says it.")] public Voice voice = Voice.Tip;
        [Tooltip("The card's small title (Tip only). Empty = none.")] public string title = "";
        [TextArea(1, 3), Tooltip("The words. <b>Key</b> draws as a key cap.")] public string words = "";
        [Min(0f), Tooltip("Seconds after its moment before it shows (a beat, not a jump-scare).")] public float delay = 1f;
        [Tooltip("Only at this size (Any = both).")] public SizeRule size = SizeRule.Any;

        public enum SizeRule { Any, Toy, Kid }

        private string Key => "teach:" + id;

        /// <summary>True once this slot has been shown it.</summary>
        public bool Done => string.IsNullOrEmpty(id) || SaveGame.Seen(SaveGame.Slot, Key);

        /// <summary>Whether it may show to <paramref name="player"/> now (on, not done, offline, the right size, no menu up).</summary>
        public bool CanShow(Component player)
        {
            if (!on || Done || player == null || NetSession.InParty || string.IsNullOrWhiteSpace(words)) return false;
            if (TitleMenu.IsOpen || PauseMenu.IsOpen || Opening.Playing || StarGot.TakesScreen || GameMode.Current != GameMode.Mode.Play && GameMode.Current != GameMode.Mode.FirstPerson) return false;
            if (size != SizeRule.Any && player.TryGetComponent(out Shifter s))
                if ((size == SizeRule.Toy) != (s.Size == ShiftSize.Toy)) return false;
            return true;
        }

        /// <summary>Shows it to <paramref name="player"/> and remembers it for this slot. False when it may not show now.</summary>
        public bool Show(Component player)
        {
            if (!CanShow(player)) return false;
            SaveGame.MarkSeen(SaveGame.Slot, Key);
            if (voice == Voice.Toy) Toasts.Say(words, SayStyle.Default);
            else Toasts.ShowFor(player, words, ToastKind.Tip, string.IsNullOrWhiteSpace(title) ? null : title);
            Playtest.PlayLog.Tell("teach: " + id);
            return true;
        }
    }
}
