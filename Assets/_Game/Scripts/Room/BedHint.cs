using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// At the monsters' way in under the bed (D-0251, his 26 Nov: "it isnt clear that we must SHIFT to regular size when we
    /// need to go under the bed"): the first time this PC's player comes within Bed Hint Radius of it at kid size, the
    /// player says Bed Line (Resources/ShiftMoments; once a save). Placed by Land Under Bed Dark at the way in. A look a
    /// few times a second, not every frame.
    /// </summary>
    public sealed class BedHint : MonoBehaviour
    {
        private const string Id = "moment:bed-too-big";
        private const float LookEvery = 0.25f;

        private Shifter _player;
        private ShiftCharge _charge;
        private float _nextLook;
        private bool _done;

        private void Update()
        {
            if (_done || Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + LookEvery;
            ShiftMomentsSettings s = ShiftMomentsSettings.Load();
            if (!s.bedHintOn) return;
            if (Opening.Playing || StarGot.TakesScreen || GunSnatch.CameraBusy || ToastHud.Busy || ShiftMoments.Realizing ||
                TitleMenu.IsOpen || PauseMenu.IsOpen || KeyHelp.IsOpen || StickerChart.IsOpen || DebugConsole.IsOpen || Time.timeScale <= 0f) return;
            if (_player == null && !FindMine()) return;
            if (SaveGame.Seen(SaveGame.Slot, Id)) { _done = true; return; }
            if (_player.Size != ShiftSize.Kid || _player.Shifting) return;
            Vector3 d = _player.transform.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > s.bedHintRadius * s.bedHintRadius) return;
            SaveGame.MarkSeen(SaveGame.Slot, Id);
            _done = true;
            Toasts.Say(s.bedLine, ShiftMomentsSettings.Style(s.bedLineWobble));
        }

        /// <summary>The player played on this PC (its shift charge has a HUD).</summary>
        private bool FindMine()
        {
            foreach (ShiftCharge c in FindObjectsByType<ShiftCharge>(FindObjectsSortMode.None))
            {
                if (c == null || !c.HasHud) continue;
                _charge = c;
                _player = c.GetComponent<Shifter>();
                return _player != null;
            }
            return false;
        }
    }
}
