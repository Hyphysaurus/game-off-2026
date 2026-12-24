using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0576: the toy box, the inventory (ToyBoxView), as a page of the pause menu like the house map: I, or a tap on the pad's
    /// View button, opens it over the resting game; the same key, Esc or B shuts the lid. (View held down shows the keys.)
    /// The 3D map opens in full from its side of the box and comes back to it. F shuts the lid and shifts.
    /// </summary>
    public sealed partial class PauseMenu
    {
        /// <summary>View held this long shows the keys, a shorter tap opens the box.</summary>
        internal const float ViewHold = 0.4f;
        private static bool _boxOpen;
        private ToyBoxView _boxView;
        private bool _wantsBox, _mapFromBox;
        private float _viewDown = -1f;

        /// <summary>The pad's View button is the toy box's here (KeyHelp then asks for a longer press).</summary>
        internal static bool BoxTakesView => _boxOpen || (HouseMapState.ActiveGameplay && BoxThere(out _));

        private static bool BoxThere(out GameObject player)
        {
            player = null;
            ToyBoxSettings s = ToyBoxSettings.Get();
            if (s == null || !s.on || NetSession.InParty || HouseCarry.Arriving) return false;
            player = GameObject.Find("Player");
            return player != null && player.TryGetComponent(out ToyBox box) && box.Live;
        }

        private bool AsksForBox(Keyboard k, Gamepad pad)
        {
            if (pad != null && pad.selectButton.wasPressedThisFrame) _viewDown = BoxTakesView ? Time.unscaledTime : -1f;   // not the press that shuts the key sheet
            bool tap = pad != null && pad.selectButton.wasReleasedThisFrame && _viewDown >= 0f && Time.unscaledTime - _viewDown < ViewHold;
            if (pad == null || pad.selectButton.wasReleasedThisFrame) _viewDown = -1f;
            return tap || (k != null && k.iKey.wasPressedThisFrame);
        }

        private bool TryOpenBox()
        {
            if (!HouseMapState.ActiveGameplay || !CanPause(true) || !BoxThere(out _)) return false;
            _wantsBox = true;
            Open(true);
            _wantsBox = false;
            return _boxOpen;
        }

        private void OpenBox(ToyBoxView.Side? at)
        {
            _root.SetActive(false);
            HideModel();
            if (_prompts != null) _prompts.Hide();
            if (_boxView == null)
            {
                var host = new GameObject("Toy Box", typeof(RectTransform));
                host.transform.SetParent(transform, false);
                var canvas = host.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = FoldoutSorting;
                host.AddComponent<GraphicRaycaster>();
                _boxView = host.AddComponent<ToyBoxView>();
            }
            _boxOpen = _boxView.Open(_input.gameObject, HouseForBox, DrivingHud.UsingPad(), at);
            if (!_boxOpen) { _boxView.gameObject.SetActive(false); Resume(); return; }
            UiAudio.Play(UiAudio.Kind.Open);
        }

        /// <summary>The 3D map's own model, the one M shows.</summary>
        private HouseDollhouse HouseForBox()
        {
            MakeDollhouse();
            _dollhouse.gameObject.SetActive(false);   // only its model: the wall of the box shows the picture
            return MapRoom.All.Count > 0 && _dollhouse.Model.Build(MapRoom.All) ? _dollhouse.Model : null;
        }

        private void ReadBox(Keyboard k, Gamepad pad)
        {
            if (_input == null || !BoxThere(out _)) { ShutBox(); return; }
            switch (_boxView.Read(k, Mouse.current, pad))
            {
                case ToyBoxView.Ask.Close: ShutBox(); break;
                case ToyBoxView.Ask.Shift:
                    PlayerInput input = _input;
                    ShutBox();
                    if (input.TryGetComponent(out ShiftCharge charge)) charge.Press();
                    break;
                case ToyBoxView.Ask.Map:
                    if (!CanReadFoldout()) { UiAudio.Play(UiAudio.Kind.Denied); break; }
                    _boxView.Close();
                    _boxOpen = false; _mapFromBox = true;
                    OpenFoldout(true);
                    break;
            }
        }

        private void ShutBox()
        {
            if (!_boxOpen) return;
            _boxView.Close();
            _boxOpen = false;
            _foldoutClosedFrame = Time.frameCount;   // the key that shut it does nothing else this frame
            Resume();
        }
    }
}
