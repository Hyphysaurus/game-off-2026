using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Every toast and toy line that actually showed (D-0266, his 26 Nov: "feel free to create a log that can be accessed
    /// to review those toasts"): the last <see cref="Most"/>, oldest first, with the game time each came, kept for this
    /// play; each one is also written to the play log (Playtests/play-*.txt) as "toast: ..." or "says: ...", so a play
    /// can be read back afterwards. ToastHud adds to it the moment a card appears (after the queue), not when asked.
    /// </summary>
    public static class ToastLog
    {
        public const int Most = 60;

        public struct Entry
        {
            public float at;          // Time.realtimeSinceStartup when it showed
            public bool say;          // the toy talking (else a toast)
            public ToastKind kind;
            public string title, text;
        }

        private static readonly List<Entry> Entries = new List<Entry>();

        /// <summary>Raised when one is added (a review panel can refresh).</summary>
        public static event System.Action Added;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetAll() { Entries.Clear(); Added = null; }

        /// <summary>The entries, oldest first.</summary>
        public static IReadOnlyList<Entry> All => Entries;

        public static void Add(bool say, ToastKind kind, string title, string text)
        {
            var e = new Entry { at = Time.realtimeSinceStartup, say = say, kind = kind, title = title ?? "", text = text ?? "" };
            if (Entries.Count >= Most) Entries.RemoveAt(0);
            Entries.Add(e);
            string words = Plain(e.text);
            Playtest.PlayLog.Tell(say ? "says: " + words : "toast: [" + kind + "] " + (e.title.Length > 0 ? Plain(e.title) + " | " : "") + words);
            Added?.Invoke();
        }

        /// <summary>Words without rich-text tags or line breaks, for a log line.</summary>
        public static string Plain(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder(s.Length);
            bool tag = false;
            foreach (char c in s)
            {
                if (c == '<') { tag = true; continue; }
                if (tag) { if (c == '>') tag = false; continue; }
                sb.Append(c == '\n' ? ' ' : c);
            }
            return sb.ToString();
        }
    }
}
