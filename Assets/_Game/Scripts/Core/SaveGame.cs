using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Three save slots in PlayerPrefs (they survive stopping Play and quitting). A slot holds where the player stood at
    /// the last save point, their facing, size and the room's name. Slot is the active one; the title menu picks it,
    /// save points write to it, Respawn reads it.
    /// <see cref="Changed"/> (D-0208) tells parts that show what a slot holds (the Flat Zone letters) to read it again.
    /// </summary>
    public static class SaveGame
    {
        public const int Slots = 3;
        private const string SlotKey = "ShiftJam.Slot";
        private const string SeenSeparator = "|";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static string Key(int slot) => "ShiftJam.Save.v2." + slot;

        public struct Data { public Vector3 position; public float yaw; public ShiftSize size; public string room; public string when; }

        /// <summary>Raised when what the game in play reads from the saves may have changed: another slot made the active
        /// one, a slot cleared (New Game), a moment marked seen (D-0208: the Flat Zone letters read again what was found).
        /// Nothing in a save's format changed for it.</summary>
        public static event System.Action Changed;

        /// <summary>Changes before notifying listeners, so cached seen lists also stay current in a Changed callback.</summary>
        internal static int SeenVersion { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            SeenVersion = 0;
        }

        private static void NotifyChanged()
        {
            SeenVersion++;
            Changed?.Invoke();
        }

        /// <summary>The active slot, 0..2.</summary>
        public static int Slot
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 0), 0, Slots - 1);
            set { PlayerPrefs.SetInt(SlotKey, Mathf.Clamp(value, 0, Slots - 1)); PlayerPrefs.Save(); NotifyChanged(); }
        }

        public static bool Has(int slot) => PlayerPrefs.HasKey(Key(slot));

        public static void Save(Vector3 position, float yaw, ShiftSize size, string room) => Save(Slot, position, yaw, size, room);

        public static void Save(int slot, Vector3 position, float yaw, ShiftSize size, string room)
        {
            string clean = (room ?? "").Replace(";", " ");
            PlayerPrefs.SetString(Key(slot), string.Join(";", position.x.ToString(Inv), position.y.ToString(Inv), position.z.ToString(Inv), yaw.ToString(Inv), ((int)size).ToString(Inv), clean, System.DateTime.Now.ToString("MMM d HH:mm", Inv)));
            PlayerPrefs.Save();
        }

        public static bool TryLoad(int slot, out Data data)
        {
            data = default;
            if (!PlayerPrefs.HasKey(Key(slot))) return false;
            string[] p = PlayerPrefs.GetString(Key(slot)).Split(';');
            if (p.Length < 5) return false;
            data.position = new Vector3(float.Parse(p[0], Inv), float.Parse(p[1], Inv), float.Parse(p[2], Inv));
            data.yaw = float.Parse(p[3], Inv);
            data.size = (ShiftSize)int.Parse(p[4], Inv);
            data.room = p.Length > 5 ? p[5] : "";
            data.when = p.Length > 6 ? p[6] : "";
            return true;
        }

        /// <summary>Clears the slot, and what it has seen (reveals play again).</summary>
        public static void Clear(int slot) { PlayerPrefs.DeleteKey(Key(slot)); PlayerPrefs.DeleteKey(SeenKey(slot)); PlayerPrefs.DeleteKey(BoxKey(slot)); PlayerPrefs.Save(); NotifyChanged(); }

        // D-0576: what lies in the toy box (ToyBox writes and reads it). Its own key, so nothing in a save's format changed for it.
        private static string BoxKey(int slot) => "ShiftJam.Box.v1." + slot;
        public static string Box(int slot) => PlayerPrefs.GetString(BoxKey(slot), "");
        public static void SetBox(int slot, string things) { if (Box(slot) == things) return; PlayerPrefs.SetString(BoxKey(slot), things); PlayerPrefs.Save(); }

        private static string SeenKey(int slot) => "ShiftJam.Seen.v1." + slot;
        /// <summary>One-time moments (the playroom reveal) this slot has already played.</summary>
        public static bool Seen(int slot, string id) => (SeenSeparator + PlayerPrefs.GetString(SeenKey(slot), "") + SeenSeparator).Contains(SeenSeparator + id + SeenSeparator);

        /// <summary>Replaces <paramref name="ids"/> with this slot's seen entries that have the prefix, removing the prefix from each.</summary>
        internal static void CopySeenIds(int slot, string prefix, HashSet<string> ids)
        {
            ids.Clear();
            string entries = PlayerPrefs.GetString(SeenKey(slot), "");
            for (int start = 0; start < entries.Length;)
            {
                int end = entries.IndexOf(SeenSeparator[0], start);
                if (end < 0) end = entries.Length;
                int idStart = start + prefix.Length;
                // Skip other systems' entries without splitting or allocating strings for them.
                if (idStart < end && string.CompareOrdinal(entries, start, prefix, 0, prefix.Length) == 0)
                    ids.Add(entries.Substring(idStart, end - idStart));
                start = end + 1;
            }
        }

        /// <summary>D-0317: how many of this slot's seen entries start with <paramref name="prefix"/>.</summary>
        public static int CountSeen(int slot, string prefix)
        {
            string entries = PlayerPrefs.GetString(SeenKey(slot), "");
            int n = 0;
            for (int start = 0; start < entries.Length;)
            {
                int end = entries.IndexOf(SeenSeparator[0], start);
                if (end < 0) end = entries.Length;
                if (end - start >= prefix.Length && string.CompareOrdinal(entries, start, prefix, 0, prefix.Length) == 0) n++;
                start = end + 1;
            }
            return n;
        }

        /// <summary>D-0317: the sum of the numbers after the last 'x' of this slot's seen entries that start with
        /// <paramref name="prefix"/> ("spent:3x10" counts 10).</summary>
        public static int SumSeen(int slot, string prefix)
        {
            var ids = new HashSet<string>();
            CopySeenIds(slot, prefix, ids);
            int sum = 0;
            foreach (string id in ids)
            {
                int x = id.LastIndexOf('x');
                if (x >= 0 && int.TryParse(id.Substring(x + 1), out int v)) sum += v;
            }
            return sum;
        }

        /// <summary>Records a seen entry in this slot once.</summary>
        public static void MarkSeen(int slot, string id)
        {
            if (Seen(slot, id)) return;
            string s = PlayerPrefs.GetString(SeenKey(slot), ""); PlayerPrefs.SetString(SeenKey(slot), s.Length == 0 ? id : s + SeenSeparator + id); PlayerPrefs.Save();
            NotifyChanged();
        }
        /// <summary>Takes one moment off this slot's seen list, so it plays again (D-0228: the console's "bedroom reset");
        /// raises <see cref="Changed"/> when it was there. The rest of the slot is untouched.</summary>
        public static void Forget(int slot, string id)
        {
            if (string.IsNullOrEmpty(id) || !Seen(slot, id)) return;
            var kept = new System.Text.StringBuilder();
            foreach (string s in PlayerPrefs.GetString(SeenKey(slot), "").Split(SeenSeparator[0]))
                if (s.Length > 0 && s != id) kept.Append(kept.Length > 0 ? SeenSeparator : "").Append(s);
            PlayerPrefs.SetString(SeenKey(slot), kept.ToString()); PlayerPrefs.Save();
            NotifyChanged();
        }
    }
}
