#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>What SHIFTBOX tells a developer note about the moment it was written (D-0546): see <see cref="DevNotes"/>.</summary>
    public static class DevNotesState
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            DevNotes.Describe -= Tell; DevNotes.Describe += Tell; DevNotes.Saved -= Keep; DevNotes.Saved += Keep;
            DevNotes.Player = () => { GameObject p = GameObject.Find("Player"); return p != null ? p.transform : null; };
            DevNotes.MayPause = () => !NetSession.Online;
        }
        // the same words go into the play's own record, so that the two can be laid side by side
        private static void Keep(string words, string id) => PlayLog.Note("dev note " + id + ": " + words);

        private static void Tell(Action<string, string> add)
        {
            GameObject player = GameObject.Find("Player"); add("save slot", SaveGame.Slot.ToString()); add("game mode", GameMode.Current.ToString()); add("online", NetSession.Online ? "yes" : "no"); add("frame", $"{Time.smoothDeltaTime * 1000f:0.0} ms"); add("quality", QualitySettings.names[QualitySettings.GetQualityLevel()]);
            string open = string.Join(", ", new[] { (PauseMenu.IsOpen, "pause menu"), (TitleMenu.IsOpen, "title menu"), (KeyHelp.IsOpen, "key sheet"), (StickerChart.IsOpen, "sticker chart"), (DebugConsole.IsOpen, "debug console"), (Opening.Playing, "opening") }.Where(m => m.Item1).Select(m => m.Item2)); if (open.Length > 0) add("open", open);
            MiniGameSession game = UnityEngine.Object.FindObjectsByType<MiniGameSession>(FindObjectsSortMode.None).FirstOrDefault(s => s.Active); if (game != null) add("mini game", game.transform.root.name);
            if (player == null) return;
            if (player.TryGetComponent(out Shifter shifter)) add("size", shifter.Size.ToString());
            if (player.TryGetComponent(out PlayerMotor motor)) { add("velocity", motor.Velocity.ToString("F1")); add("on the ground", motor.Grounded ? "yes" : "no"); }
            if (player.TryGetComponent(out Interactor hand) && hand.Target != null) add("E would use", hand.Target is Component thing ? thing.name : hand.Target.GetType().Name);
            if (Physics.Raycast(player.transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit under, 60f, ~0, QueryTriggerInteraction.Ignore)) add("standing on", Path(under.collider.transform));
            Camera view = Camera.main; if (view != null && Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit seen, 2000f, ~0, QueryTriggerInteraction.Ignore)) add("middle of the picture", $"{Path(seen.collider.transform)} at {seen.point:F1}");
        }
        private static string Path(Transform t) { string s = t.name; for (t = t.parent; t != null; t = t.parent) s = t.name + "/" + s; return s; }
    }
}
#endif
