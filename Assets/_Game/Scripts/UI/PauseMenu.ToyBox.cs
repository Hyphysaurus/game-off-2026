using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The toy box (ToyBoxView) as the one menu of the game (D-0612, the inventory of D-0576 with a lid). Esc and Start open it at the
    /// lid, I or a tap on the pad's View at the gear, M at the map, a tap on Tab at the stars; the key that opened a side shuts
    /// the box, and so does Esc. (Tab held stays the quick look at the goal, View held the keys.) This half stops and starts the
    /// game round it and does what the box asks for; the box draws. In other scenes and in a car it has the sides that work
    /// there, in a party the lid alone. Off (ToyBoxSettings > Lid Is Pause): the slabs of D-0204 pause, M is the full map.
    /// </summary>
    public sealed partial class PauseMenu
    {
        /// <summary>View held this long shows the keys, a shorter tap opens the box.</summary>
        internal const float ViewHold = 0.4f;
        private static bool _boxOpen;
        private ToyBoxView _boxView;
        private GameObject _boxPlayer;
        private ToyBoxView.Side? _wantsBox;   // the side this pause opens at; null: the slabs, or the full map
        private bool _mapFromBox, _boxGear, _leaving;
        private float _viewDown = -1f, _tabDown = -1f;

        private static bool LidIsPause { get { ToyBoxSettings s = ToyBoxSettings.Get(); return s != null && s.lidIsPause; } }

        /// <summary>The pad's View button is the toy box's here (KeyHelp then asks for a longer press).</summary>
        internal static bool BoxTakesView => _boxOpen || (HouseMapState.ActiveGameplay && BoxThere(out _));

        /// <summary>A tap on Tab opens the stars here, so the quick look (StickerChart) waits until it is no tap. 0: it does not wait.</summary>
        internal static float TabTap => LidIsPause && HouseMapState.ActiveGameplay && MiniGameSession.Sitting == null && StickerChart.CanOpen(false) ? ToyBoxSettings.Get().tabTap : 0f;

        private static bool BoxThere(out GameObject player)
        {
            player = null;
            ToyBoxSettings s = ToyBoxSettings.Get();
            if (s == null || !s.on || NetSession.InParty || HouseCarry.Arriving) return false;
            player = GameObject.Find("Player");
            return player != null && player.TryGetComponent(out ToyBox box) && box.Live;
        }

        /// <summary>A key asks for a side of the box, and it opened there.</summary>
        private bool ReadBoxKeys(Keyboard k, Gamepad pad)
        {
            if (pad != null && pad.selectButton.wasPressedThisFrame) _viewDown = BoxTakesView ? Time.unscaledTime : -1f;   // not the press that shuts the key sheet
            bool gear = pad != null && pad.selectButton.wasReleasedThisFrame && _viewDown >= 0f && Time.unscaledTime - _viewDown < ViewHold;
            if (pad == null || pad.selectButton.wasReleasedThisFrame) _viewDown = -1f;
            gear |= k != null && k.iKey.wasPressedThisFrame;

            if (k != null && k.tabKey.wasPressedThisFrame) _tabDown = TabTap > 0f ? Time.unscaledTime : -1f;
            bool stars = k != null && k.tabKey.wasReleasedThisFrame && _tabDown >= 0f && Time.unscaledTime - _tabDown < TabTap;
            if (k == null || k.tabKey.wasReleasedThisFrame) _tabDown = -1f;

            bool map = LidIsPause && k != null && k.mKey.wasPressedThisFrame;
            if (IsOpen || !(gear || stars || map) || !HouseMapState.ActiveGameplay || !CanPause(true)) return false;
            if (gear && BoxThere(out _)) return OpenAt(ToyBoxView.Side.Gear);
            if (map && BoxThere(out _) && CanReadFoldout()) return OpenAt(ToyBoxView.Side.Map);
            return stars && OpenAt(ToyBoxView.Side.Stars);
        }

        private bool OpenAt(ToyBoxView.Side side)
        {
            _wantsBox = side;
            Open(true);
            _wantsBox = null;
            return _boxOpen;
        }

        private ToyBoxView.Here BoxNow() => new ToyBoxView.Here
        {
            Lid = LidIsPause, Gear = _boxGear, Stars = StickerChart.CanOpen(true),
            Online = NetSession.Online, Browser = TitleMenu.InBrowser, Car = Driving.Vehicle != null, Recover = CanRecover(),
        };

        /// <summary>The box over the resting game. False: it could not open.</summary>
        private bool OpenBox(ToyBoxView.Side at, bool lid)
        {
            _root.SetActive(false);
            HideModel();
            if (_prompts != null) _prompts.Hide();
            if (_boxPlayer == null) return false;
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
            _boxGear = BoxThere(out _);
            _leaving = false;
            _boxOpen = _boxView.Open(_boxPlayer, HouseForBox, ShootView, DrivingHud.UsingPad(), at, lid, BoxNow());
            if (!_boxOpen) { _boxView.gameObject.SetActive(false); return false; }
            Playtest.PlayLog.Tell("toy box: opens at " + _boxView.Showing);
            UiAudio.Play(UiAudio.Kind.Open);
            return true;
        }

        /// <summary>The 3D map's own model, the one M shows.</summary>
        private HouseDollhouse HouseForBox()
        {
            MakeDollhouse();
            _dollhouse.gameObject.SetActive(false);   // only its model: the wall of the box shows the picture
            return MapRoom.All.Count > 0 && _dollhouse.Model.Build(MapRoom.All) ? _dollhouse.Model : null;
        }

        /// <summary>The view the game was paused on, for the card of the save. Not when the screen is shared.</summary>
        private bool ShootView(RenderTexture to)
        {
            Camera view = PlayerSlot.ViewFor(_input);
            if (view == null || !view.isActiveAndEnabled || view.rect.width < 0.999f || view.rect.height < 0.999f) return false;
            var ask = new UniversalRenderPipeline.SingleCameraRequest { destination = to };
            if (!RenderPipeline.SupportsRenderRequest(view, ask)) return false;
            RenderPipeline.SubmitRenderRequest(view, ask);
            return true;
        }

        private void ReadBox(Keyboard k, Gamepad pad)
        {
            if (_leaving || KeyHelp.IsOpen) return;   // the title is on its way; the key sheet lies over the box and shuts itself
            _boxGear = _boxGear && BoxThere(out _);
            if (_boxPlayer == null || !_boxView.Now(BoxNow())) { ShutBox(); return; }
            switch (_boxView.Read(k, Mouse.current, pad))
            {
                case ToyBoxView.Ask.Close: ShutBox(); break;
                case ToyBoxView.Ask.Shift:
                    GameObject player = _boxPlayer;
                    ShutBox();
                    if (player.TryGetComponent(out ShiftCharge charge)) charge.Press();
                    break;
                case ToyBoxView.Ask.Map:
                    if (!CanReadFoldout()) { UiAudio.Play(UiAudio.Kind.Denied); break; }
                    CloseBox();
                    _mapFromBox = true;
                    OpenFoldout(true);
                    break;
                case ToyBoxView.Ask.Keys: KeyHelp.OpenOver(FoldoutSorting + 1); break;
                case ToyBoxView.Ask.Recover:
                    if (!CanRecover()) { UiAudio.Play(UiAudio.Kind.Denied); break; }
                    CloseBox();
                    ReturnToCheckpoint();   // resumes the game itself
                    break;
                case ToyBoxView.Ask.Title:
                    if (NetSession.Online) CloseBox(); else _leaving = true;   // alone the box stays up until the title's scene is there
                    BackToTitle();
                    break;
                case ToyBoxView.Ask.Quit: Quit(); break;
            }
        }

        private void CloseBox()
        {
            if (!_boxOpen) return;
            _boxView.Close();
            _boxOpen = false;
            _foldoutClosedFrame = Time.frameCount;   // the key that shut it does nothing else this frame
        }

        private void ShutBox()
        {
            if (!_boxOpen) return;
            CloseBox();
            Resume();
        }
    }
}
