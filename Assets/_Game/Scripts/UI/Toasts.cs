using UnityEngine;

namespace ShiftJam
{
    /// <summary>What a toast is about: picks its colour, icon, label and sound. Say is the toy itself talking (D-0213):
    /// a speech sticker with a tail, its words typed out (<see cref="Toasts.Say"/>).</summary>
    public enum ToastKind { Tip, Got, Refused, Warning, Core, Say }

    /// <summary>D-0406: a gold star just earned, for the star toast (<see cref="Toasts.Star"/>): its name, the stars held of
    /// all, and its room's stars held of the room's (0 of 0 when the star names no room).</summary>
    public sealed class StarNews
    {
        public string title = "";
        public int held, total, roomHeld, roomTotal;
    }

    /// <summary>
    /// How a line the toy says is shown (D-0213): how fast its letters type, the beat after a full stop, how long it stays
    /// once typed, how long it waits before it drops in, one word that wobbles (and the Text Animator effect that does it)
    /// and its sound. The wake-up line fills it from OpeningSettings; <see cref="Default"/> serves a plain
    /// Toasts.Show(text, ToastKind.Say).
    /// </summary>
    public struct SayStyle
    {
        public float lettersPerSecond, pauseSeconds, holdSeconds, delay;
        public string wobbleWord, wobbleTag;
        public UiAudio.Kind sound;

        public static SayStyle Default => new SayStyle
        {
            lettersPerSecond = 30f, pauseSeconds = 0.3f, holdSeconds = 4.5f, delay = 0f,
            wobbleWord = "", wobbleTag = "wave", sound = UiAudio.Kind.Toast,
        };
    }

    /// <summary>
    /// The one way to put a short message on screen (D-0162): sticker cards at the top middle, up to three stacked, a
    /// repeat merged into its card (x2), each kind with its own sound. Any script, any scene: the HUD makes itself on the
    /// first message. <b>Bold</b> words show as key caps. A message about one player goes through <see cref="ShowFor"/>
    /// so only that player's own screen shows it (online, the other PCs hold copies of everyone). A moment that wants
    /// the whole screen for a breath (a Flat Zone's way in and out) is a big card instead: <see cref="CardFor"/>. The toy
    /// itself talking is a speech sticker: <see cref="Say"/> (D-0213).
    /// </summary>
    public static class Toasts
    {
        public static void Show(string text, ToastKind kind = ToastKind.Tip, string title = null)
        {
            if (string.IsNullOrEmpty(text) && string.IsNullOrEmpty(title)) return;
            if (Application.isBatchMode) return;   // batch runs draw nothing
            if (kind == ToastKind.Say) { Say(text, SayStyle.Default, title); return; }
            ToastHud.Get().Add(text, kind, title);
        }

        /// <summary>D-0300: a line of a running count named <paramref name="topic"/> ("Monsters knocked out: 2 of 4"). A
        /// line of the same count still waiting its turn takes these words in its place (a count never shows an older
        /// number after a newer one); one up now leaves early. <see cref="Withdraw"/> ends the count.</summary>
        public static void ShowLatest(string topic, string text, ToastKind kind = ToastKind.Tip, string title = null)
        {
            if (string.IsNullOrEmpty(text) && string.IsNullOrEmpty(title)) return;
            if (Application.isBatchMode) return;   // batch runs draw nothing
            if (kind == ToastKind.Say) { Say(text, SayStyle.Default, title); return; }
            ToastHud.Get().Add(text, kind, title, false, topic);
        }

        /// <summary>D-0406: a gold star earned: the star toast (SHINY! in block letters, the star's name, its room's stars as
        /// pips, the count) when the pixel look, the block letters and StarGot > Star Toast On allow; otherwise the plain
        /// gold toast of <paramref name="text"/> under <paramref name="title"/>, as before.</summary>
        public static void Star(StarNews news, string text, string title)
        {
            if (Application.isBatchMode || news == null) return;
            ToastHud.Get().Add(text, ToastKind.Got, title, true, null, news);
        }

        /// <summary>D-0300: the running count <paramref name="topic"/> is over: its waiting line is dropped and its line up
        /// now leaves early. Makes no HUD.</summary>
        public static void Withdraw(string topic)
        {
            if (Application.isBatchMode || !ToastHud.Exists) return;
            ToastHud.Get().Withdraw(topic);
        }

        /// <summary>The toy says <paramref name="text"/> (D-0213): a speech sticker at the top of the stack, its letters
        /// typed out on real time, <see cref="SayStyle.wobbleWord"/> wobbling, held a while once typed. Never pushed out
        /// early by other toasts. <paramref name="title"/> (optional) is a small name over the words.</summary>
        public static void Say(string text, SayStyle style, string title = null)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (Application.isBatchMode) return;   // batch runs draw nothing
            ToastHud.Get().AddSay(text, style, title);
        }

        /// <summary>D-0609: someone in the world says <paramref name="text"/> to <paramref name="player"/>, under the name
        /// <paramref name="speaker"/>, on that player's own screen: the toy's speech card, at once. A new line of theirs takes
        /// the place of the last one, so E can be pressed as fast as one reads.</summary>
        public static void SpeakFor(Component player, string text, string speaker)
        {
            if (player == null || string.IsNullOrWhiteSpace(text) || Application.isBatchMode) return;
            var charge = player.GetComponentInParent<ShiftCharge>();
            if (charge == null || !charge.HasHud) return;
            SayStyle style = SayStyle.Default;
            style.lettersPerSecond = 42f; style.pauseSeconds = 0.18f; style.holdSeconds = Mathf.Clamp(1.4f + text.Length * 0.045f, 2f, 5f);
            ToastHud.Get().Speak(text, style, speaker ?? "");
        }

        /// <summary>A message about <paramref name="player"/>: shown only where that player is played (its shift charge has a HUD).</summary>
        public static void ShowFor(Component player, string text, ToastKind kind = ToastKind.Tip, string title = null)
        {
            if (player == null) return;
            var charge = player.GetComponentInParent<ShiftCharge>();
            if (charge == null || !charge.HasHud) return;
            Show(text, kind, title);
        }

        /// <summary>A moment's big card for <paramref name="player"/> (D-0203: a Flat Zone's "FLAT SHIFT" and "BACK TO
        /// 3D"): one short line, big, in the middle of the screen, on a sticker card of <paramref name="colour"/>, gone
        /// in under two seconds. Shown only where that player is played, like <see cref="ShowFor"/>; silent (the moment
        /// has its own sound). A new card takes the place of one still showing.</summary>
        public static void CardFor(Component player, string text, Color colour)
        {
            if (player == null || string.IsNullOrEmpty(text)) return;
            var charge = player.GetComponentInParent<ShiftCharge>();
            if (charge == null || !charge.HasHud) return;
            if (Application.isBatchMode) return;   // batch runs draw nothing
            ToastHud.Get().AddCard(text, colour);
        }

        /// <summary>Shown the first time only, once per save slot (a first-time tip).</summary>
        public static void Once(string id, string text, ToastKind kind = ToastKind.Tip, string title = null)
        {
            if (Application.isBatchMode) return;
            if (!FirstTime(id)) return;
            if (kind == ToastKind.Say) Show(text, kind, title);
            else ToastHud.Get().Add(text, kind, title, essential: true);
        }

        /// <summary><see cref="Once"/> for a message about one player.</summary>
        public static void OnceFor(Component player, string id, string text, ToastKind kind = ToastKind.Tip, string title = null)
        {
            if (player == null) return;
            var charge = player.GetComponentInParent<ShiftCharge>();
            if (charge == null || !charge.HasHud) return;
            Once(id, text, kind, title);
        }

        /// <summary>True once <paramref name="id"/>'s first-time message has been used up in this save slot. Marks nothing.</summary>
        public static bool Told(string id) => SaveGame.Seen(SaveGame.Slot, "toast:" + id);

        /// <summary>True the first time <paramref name="id"/> is asked about in this save slot (and marks it). Ask on
        /// events, not every frame (it reads the save's list).</summary>
        public static bool FirstTime(string id)
        {
            string key = "toast:" + id;
            if (SaveGame.Seen(SaveGame.Slot, key)) return false;
            SaveGame.MarkSeen(SaveGame.Slot, key);
            return true;
        }
    }
}
