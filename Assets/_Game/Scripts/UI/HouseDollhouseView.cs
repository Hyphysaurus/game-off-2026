using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The house map's screen (D-0394): the dollhouse (HouseDollhouse) filling the screen, turned, tilted, zoomed and slid
    /// by the player, with the rooms' names, the raised warp flags' plates and "YOU" pinned over the model, and the
    /// travel bar (D-0393). Its host (PauseMenu's map part) opens and shuts it and asks it to read the controls each frame:
    ///   turn and tilt  drag the mouse (either button), Q / E, the right stick
    ///   zoom           the wheel, - / =, the triggers
    ///   slide          W A S D, the left stick; Space / A puts the view back on the player
    ///   storey         Up / Down, the d-pad's, the shoulders
    ///   flag           Left / Right, the d-pad's; sliding near a raised flag picks it; a click on its plate
    ///   flat zone      F, pad Y, a click on its plate: the view swings side-on to it, as the zone is played
    ///   travel         Enter, X / Square, a click on the chosen flag's plate or on the bar
    /// TOY AND KID: a toy's map opens close on its room and a kid's on the storey; the icons of what the size in play
    /// cannot use are faint; close in, the room under the view shows its small things. Icons come from the icon set
    /// (Resources/Map/MapIcons: his sprites, or a letter on a chip).
    /// Built in code like the other HUDs; every part is made once and only placed while it is open.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class HouseDollhouseView : MonoBehaviour
    {
        private const string FontPath = "HUD/Fredoka SDF";
        private const float MinPitch = 24f, MaxPitch = 82f, StartPitch = 50f, StartYaw = 28f;
        private const float DragTurn = 0.28f, DragTilt = 0.2f, KeyTurn = 110f, StickTurn = 130f, StickTilt = 70f;
        private const float ZoomStep = 0.86f, ZoomRate = 1.4f, SlideShare = 0.75f, Ease = 9f, PickRadius = 46f;
        private const int MaxLabels = 24, MaxPlates = 24, MaxIcons = 72, MaxZonePlates = 8;
        private const float DetailZoom = 210f, IconZoom = 560f, ToyOpenZoom = 200f, Nearest = 60f, FaintIcon = 0.3f;
        private const string FoundLetter = "#F5C84C", MissingLetter = "#7A6A99";
        private static readonly Color32 ZonePink = new Color32(0xFF, 0x7E, 0xB9, 0xFF), DarkInk = new Color32(20, 13, 31, 255);
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        private static readonly Color32 Ink = new Color32(30, 21, 44, 235), Edge = new Color32(82, 61, 111, 255),
            Quiet = new Color32(205, 190, 230, 255), Face = new Color32(46, 32, 65, 255);

        internal enum Ask { Nothing, Travel }

        private sealed class Plate { public RectTransform Root; public Image Rim; public TextMeshProUGUI Words; public Button Click; public WarpPoint Flag; public int Zone = -1; }
        private sealed class Icon { public RectTransform Root; public Image Chip, Art; public TextMeshProUGUI Letter; public CanvasGroup Group; public int Kind = -1; }

        private HouseDollhouse _model;
        private RectTransform _screen, _pins, _bar, _you;
        private RawImage _picture;
        private TMP_FontAsset _font;
        private TextMeshProUGUI _title, _storey, _hints, _barWords, _barKey;
        private Button _barButton;
        private CanvasGroup _keysGroup;
        private float _keysShownAt;   // D-0405: the keys line shows in full this long after the map opens, then fades back
        private readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[MaxLabels];
        private readonly Plate[] _plates = new Plate[MaxPlates];
        private readonly Plate[] _zonePlates = new Plate[MaxZonePlates];
        private readonly Icon[] _icons = new Icon[MaxIcons];
        private MapIconSet.Entry[] _iconEntries;
        private TextMeshProUGUI _youWords;
        private ShiftSize _size;
        private int _zone = -1;
        private readonly List<WarpPoint> _flags = new List<WarpPoint>();
        private readonly List<MapRoom> _rooms = new List<MapRoom>();
        private int _flag = -1;
        private string _block;
        private bool _pad, _travelAsked, _hasPlayer;
        private Vector3 _playerAt, _playerFacing;
        private Vector3 _focus, _focusTo;
        private float _yaw, _yawTo, _pitch, _pitchTo, _distance, _distanceTo, _nearest, _farthest;
        private HouseDollhouse.RoomModel _under;
        private Vector2 _pictureSize;

        /// <summary>The flag to travel to, after <see cref="Read"/> answered Travel.</summary>
        internal HouseDollhouse Model => _model;
        internal WarpPoint TravelTo => _flag >= 0 && _flag < _flags.Count ? _flags[_flag] : null;

        internal void Initialize()
        {
            if (_screen != null) return;
            _screen = (RectTransform)transform;
            _font = Resources.Load<TMP_FontAsset>(FontPath);
            _model = new GameObject("Dollhouse").AddComponent<HouseDollhouse>();
            _model.transform.SetParent(transform, false);

            _picture = BuildUiKit.Fill("Dollhouse picture", _screen).gameObject.AddComponent<RawImage>();
            _picture.color = Color.white;
            _picture.raycastTarget = true;   // nothing under the map takes a click
            _pins = BuildUiKit.Fill("Pins", _screen);

            for (int i = 0; i < MaxLabels; i++)
            {
                _labels[i] = Words(_pins, "Room name", 26f, PixelKit.Cream, TextAlignmentOptions.Center);
                _labels[i].rectTransform.sizeDelta = new Vector2(320f, 36f);
                _labels[i].fontStyle = FontStyles.Bold;
                _labels[i].outlineWidth = 0.22f;
                _labels[i].outlineColor = new Color32(20, 13, 31, 255);
                _labels[i].gameObject.SetActive(false);
            }
            MapIconSet iconSet = MapIconSet.Load();
            var kinds = (MapIconKind[])System.Enum.GetValues(typeof(MapIconKind));
            _iconEntries = new MapIconSet.Entry[kinds.Length];
            foreach (MapIconKind kind in kinds) _iconEntries[(int)kind] = iconSet != null ? iconSet.For(kind) : MapIconSet.Default(kind);
            for (int i = 0; i < MaxIcons; i++) _icons[i] = MakeIcon(_pins, 24f);
            for (int i = 0; i < MaxPlates; i++) _plates[i] = MakePlate(i);
            for (int i = 0; i < MaxZonePlates; i++) _zonePlates[i] = MakeZonePlate();

            _you = BuildUiKit.Rect("You", _pins, Middle, Middle, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(132f, 30f));
            HudShapes.RoundedImage(_you, PixelKit.Cyan, 9f);
            _youWords = Stretch(Words(_you, "You words", 20f, (Color)DarkInk, TextAlignmentOptions.Center));
            _youWords.text = "YOU";

            // The legend, top right: what each icon is.
            const float Row = 28f;
            var legend = BuildUiKit.Rect("Legend", _screen, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -26f), new Vector2(196f, 18f + Row * (kinds.Length + 1)));
            HudShapes.RoundedImage(legend, Edge, 14f);
            HudShapes.RoundedImage(BuildUiKit.Fill("Legend face", legend, 2f, 2f, 2f, 2f), Ink, 12f);
            for (int i = 0; i <= kinds.Length; i++)
            {
                Icon chip = MakeIcon(legend, 20f);
                chip.Root.anchorMin = chip.Root.anchorMax = new Vector2(0f, 1f);
                chip.Root.anchoredPosition = new Vector2(26f, -23f - Row * i);
                if (i < kinds.Length) Dress(chip, kinds[i]); else { chip.Chip.color = ZonePink; chip.Letter.text = ""; }
                chip.Root.gameObject.SetActive(true);
                TextMeshProUGUI name = Words(legend, "Legend name", 18f, Quiet, TextAlignmentOptions.Left);
                name.rectTransform.anchorMin = name.rectTransform.anchorMax = new Vector2(0f, 1f);
                name.rectTransform.pivot = new Vector2(0f, 0.5f);
                name.rectTransform.anchoredPosition = new Vector2(46f, -23f - Row * i);
                name.rectTransform.sizeDelta = new Vector2(140f, Row);
                name.text = i < kinds.Length ? _iconEntries[i].label.ToUpperInvariant() : "FLAT ZONE";
            }

            // The heading, top left: the book's name, the storey.
            var head = BuildUiKit.Rect("Heading", _screen, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -26f), new Vector2(620f, 104f));
            HudShapes.RoundedImage(head, Edge, 16f);
            HudShapes.RoundedImage(BuildUiKit.Fill("Heading face", head, 2f, 2f, 2f, 2f), Ink, 14f);
            _title = Words(BuildUiKit.Fill("Kicker", head, 22f, 62f, 22f, 10f), "Kicker words", 19f, PixelKit.Pink, TextAlignmentOptions.Left);
            Stretch(_title).text = "S H I F T B O X   /   H O U S E   M A P";
            _storey = Words(BuildUiKit.Fill("Storey", head, 22f, 8f, 22f, 36f), "Storey words", 44f, PixelKit.Cream, TextAlignmentOptions.Left);
            Stretch(_storey);

            // The keys, along the bottom.
            var foot = BuildUiKit.Rect("Keys", _screen, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-68f, 40f));
            HudShapes.RoundedImage(foot, Ink, 10f);
            _hints = Words(foot, "Key words", 19f, Quiet, TextAlignmentOptions.Center);
            Stretch(_hints);
            _hints.enableAutoSizing = true; _hints.fontSizeMin = 12f; _hints.fontSizeMax = 19f;
            _keysGroup = foot.gameObject.AddComponent<CanvasGroup>();
            _keysGroup.blocksRaycasts = false; _keysGroup.interactable = false;

            // The travel bar, over the keys.
            _bar = BuildUiKit.Rect("Travel bar", _screen, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(640f, 48f));
            HudShapes.RoundedImage(_bar, PixelKit.Gold, 12f);
            _barButton = Click(HudShapes.RoundedImage(BuildUiKit.Fill("Bar face", _bar, 2f, 2f, 2f, 2f), Face, 10f), () => _travelAsked = true);
            _barWords = Words(_bar, "Destination", 25f, PixelKit.Cream, TextAlignmentOptions.Left);
            Stretch(_barWords).margin = new Vector4(20f, 0f, 150f, 0f);
            _barWords.enableAutoSizing = true; _barWords.fontSizeMin = 15f; _barWords.fontSizeMax = 25f;
            _barKey = Words(_bar, "Travel key", 19f, PixelKit.Gold, TextAlignmentOptions.Right);
            Stretch(_barKey).margin = new Vector4(0f, 0f, 20f, 0f);
            _bar.gameObject.SetActive(false);
        }

        /// <summary>Opens the map on the storey the player is on, looking at them. False when the scene has no map rooms.</summary>
        internal bool Open(bool hasPlayer, Vector3 playerAt, Vector3 playerFacing, bool usingPad, Transform playerBody = null,
            ShiftSize size = ShiftSize.Toy, FlatZone inZone = null, IReadOnlyList<MapRoom> rooms = null)
        {
            Initialize();
            _rooms.Clear();
            _rooms.AddRange(rooms ?? MapRoom.All);
            if (_rooms.Count == 0 || !_model.Build(_rooms)) return false;
            gameObject.SetActive(true);
            _hasPlayer = hasPlayer; _playerAt = playerAt; _playerFacing = playerFacing; _pad = usingPad; _size = size;
            _youWords.text = !hasPlayer ? "YOU" : size == ShiftSize.Toy ? "YOU (TOY)" : "YOU (KID)";
            _zone = -1;   // the model's Open looks at no zone
            foreach (Plate plate in _zonePlates) plate.Zone = -1;
            foreach (Plate plate in _plates) plate.Flag = null;
            FitPicture();
            WarpTravel.Raised(_flags);
            if (Application.isPlaying)
            {
                // The room the player stands in and every room with a raised flag are visited, whatever the slot says
                // (a save from before the map had rooms).
                if (hasPlayer) MapRoom.At(playerAt, _rooms)?.MarkVisited();
                foreach (WarpPoint flag in _flags) if (flag != null) MapRoom.At(flag.transform.position, _rooms)?.MarkVisited();
            }
            _model.Open(false, hasPlayer ? playerBody : null, hasPlayer ? inZone : null);
            _block = WarpTravel.CanLeave(out string why) ? null : why.ToUpperInvariant();
            _flag = -1;
            int storey = hasPlayer ? _model.FloorOf(playerAt) : 0;
            _model.ShowFloor(storey);
            Bounds box = _model.FloorBounds(storey);
            float span = Mathf.Max(box.size.x, box.size.z);
            _nearest = Nearest; _farthest = Mathf.Max(600f, span * 2.6f);
            _focus = _focusTo = hasPlayer ? new Vector3(Mathf.Clamp(playerAt.x, box.min.x, box.max.x), box.min.y, Mathf.Clamp(playerAt.z, box.min.z, box.max.z))
                : new Vector3(box.center.x, box.min.y, box.center.z);
            _yaw = _yawTo = StartYaw; _pitch = _pitchTo = StartPitch;
            // It starts far and comes in: a toy's map to its room, a kid's to the storey.
            _distance = _farthest; _distanceTo = Mathf.Clamp(hasPlayer && size == ShiftSize.Toy ? ToyOpenZoom : span * 1.25f, _nearest, _farthest);
            _under = null; _travelAsked = false;
            _keysShownAt = Time.unscaledTime; if (_keysGroup != null) _keysGroup.alpha = 1f;
            WriteStorey(); WriteKeys(); WriteBar();
            // Opened from inside a flat zone: the map looks at that zone, side-on.
            if (hasPlayer && inZone != null)
                for (int i = 0; i < _model.Zones.Count; i++)
                    if (_model.Zones[i].Zone == inZone) { FocusZone(i, false); break; }
            Place();
            return true;
        }

        internal void Close()
        {
            if (_model != null) _model.Close();
            gameObject.SetActive(false);
        }

        /// <summary>Reads the controls, moves the view, draws the model and places the pins. Call every frame while open.</summary>
        internal Ask Read(Keyboard keys, Mouse mouse, Gamepad pad)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            bool padUsed = false, keysUsed = false;

            // Turn and tilt.
            if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                Vector2 drag = mouse.delta.ReadValue();
                _yawTo += drag.x * DragTurn; _pitchTo -= drag.y * DragTilt;
            }
            if (keys != null)
            {
                float turn = (keys.eKey.isPressed ? 1f : 0f) - (keys.qKey.isPressed ? 1f : 0f);
                if (turn != 0f) { _yawTo += turn * KeyTurn * dt; keysUsed = true; }
            }
            if (pad != null)
            {
                Vector2 look = pad.rightStick.ReadValue();
                if (look.sqrMagnitude > 0.04f) { _yawTo += look.x * StickTurn * dt; _pitchTo -= look.y * StickTilt * dt; padUsed = true; }
            }
            _pitchTo = Mathf.Clamp(_pitchTo, MinPitch, MaxPitch);

            // Zoom.
            float notches = 0f;
            if (mouse != null) { float wheel = mouse.scroll.ReadValue().y; if (wheel != 0f) notches += Mathf.Sign(wheel); }
            if (keys != null) notches += ((keys.equalsKey.isPressed ? 1f : 0f) - (keys.minusKey.isPressed ? 1f : 0f)) * dt * 6f;
            if (notches != 0f) _distanceTo *= Mathf.Pow(ZoomStep, notches);
            if (pad != null)
            {
                float squeeze = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                if (Mathf.Abs(squeeze) > 0.05f) { _distanceTo *= 1f - squeeze * ZoomRate * dt; padUsed = true; }
            }
            _distanceTo = Mathf.Clamp(_distanceTo, _nearest, _farthest);

            // Slide, the way the view faces.
            Vector2 slide = Vector2.zero;
            if (keys != null)
                slide = new Vector2((keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f), (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f));
            if (slide != Vector2.zero) keysUsed = true;
            if (pad != null) { Vector2 stick = pad.leftStick.ReadValue(); if (stick.sqrMagnitude > 0.04f) { slide += stick; padUsed = true; } }
            bool slid = slide != Vector2.zero;
            if (slid)
            {
                Quaternion heading = Quaternion.Euler(0f, _yawTo, 0f);
                _focusTo += heading * new Vector3(slide.x, 0f, slide.y) * (_distanceTo * SlideShare * dt);
                Bounds box = _model.FloorBounds(_model.Floor);
                _focusTo.x = Mathf.Clamp(_focusTo.x, box.min.x, box.max.x);
                _focusTo.z = Mathf.Clamp(_focusTo.z, box.min.z, box.max.z);
            }

            // The storey, the flags, the player, travel.
            bool up = (keys != null && keys.upArrowKey.wasPressedThisFrame) || (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame));
            bool down = (keys != null && keys.downArrowKey.wasPressedThisFrame) || (pad != null && (pad.dpad.down.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame));
            bool left = (keys != null && keys.leftArrowKey.wasPressedThisFrame) || (pad != null && pad.dpad.left.wasPressedThisFrame);
            bool right = (keys != null && keys.rightArrowKey.wasPressedThisFrame) || (pad != null && pad.dpad.right.wasPressedThisFrame);
            bool home = (keys != null && keys.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool flat = (keys != null && keys.fKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            bool go = (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)) || (pad != null && pad.buttonWest.wasPressedThisFrame);
            if (pad != null && (pad.dpad.ReadValue() != Vector2.zero || pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame)) padUsed = true;
            if (keys != null && (up || down || left || right || home || go || flat) && !padUsed) keysUsed = true;
            if (padUsed != keysUsed && _pad != padUsed) { _pad = padUsed; WriteKeys(); WriteBar(); _keysShownAt = Time.unscaledTime; }
            FadeKeys(mouse);

            if (up != down && _model.FloorCount > 1) ToStorey(_model.Floor + (up ? -1 : 1), true);
            if (left != right && _flags.Count > 0) ChooseFlag(_flag < 0 ? 0 : (_flag + (right ? 1 : -1) + _flags.Count) % _flags.Count, true);
            else if (slid) PickNear(true);
            if (slid && _zone >= 0) SetZone(-1);   // sliding away from a flat zone: its cut-away pieces come back
            if (home && _hasPlayer) { ToStorey(_model.FloorOf(_playerAt), false); _focusTo = Flat(_playerAt, StoreyFloor()); UiAudio.Play(UiAudio.Kind.Select); }
            if (flat) NextZone();

            // Ease to where the controls point: a little weight, no slide on forever.
            float ease = 1f - Mathf.Exp(-Ease * dt);
            _yaw = Mathf.LerpAngle(_yaw, _yawTo, ease); _pitch = Mathf.Lerp(_pitch, _pitchTo, ease);
            _distance = Mathf.Lerp(_distance, _distanceTo, ease); _focus = Vector3.Lerp(_focus, _focusTo, ease);
            Place();

            if (go || _travelAsked)
            {
                _travelAsked = false;
                if (_flag < 0 || _flags.Count == 0) return Ask.Nothing;
                if (_block != null) { UiAudio.Play(UiAudio.Kind.Denied); return Ask.Nothing; }
                return Ask.Travel;
            }
            return Ask.Nothing;
        }

        private void Place()
        {
            FitPicture();
            _model.SetView(_focus, _yaw, _pitch, _distance);
            // The room under the middle of the view glows a little.
            HouseDollhouse.RoomModel under = _model.ModelAt(_focus + Vector3.up);
            if (under != _under)
            {
                if (_under != null) _model.SetTint(_under, 1f);
                _under = under;
                if (_under != null) _model.SetTint(_under, 1.16f);
            }
            _model.Detail = _distance < DetailZoom ? _under : null;   // close in: the small things of the room looked at
            _model.Draw(_flags, TravelTo, _hasPlayer, _playerAt, _playerFacing);
            if (_model.RevealStartedThisFrame) UiAudio.Play(UiAudio.Kind.Confirm);

            int label = 0;
            foreach (HouseDollhouse.RoomModel room in _model.Rooms)
            {
                if (room.Floor != _model.Floor || room.Room == null || room.Covered || label >= MaxLabels) continue;
                Bounds box = room.Room.Box;
                Vector3 over = new Vector3(box.center.x, room.Room.FloorY + (room.Reveal > 0.5f ? 8f : 54f), box.center.z);
                TextMeshProUGUI words = _labels[label];
                if (!Pin(words.rectTransform, over)) continue;
                string say = room.Reveal > 0.5f ? room.Room.Title.ToUpperInvariant() : "?";
                if (words.text != say) words.text = say;
                words.color = room == _under ? PixelKit.Gold : room.Reveal > 0.5f ? PixelKit.Cream : (Color)Quiet;
                words.gameObject.SetActive(true);
                label++;
            }
            for (int i = label; i < MaxLabels; i++) if (_labels[i].gameObject.activeSelf) _labels[i].gameObject.SetActive(false);

            int plate = 0;
            for (int i = 0; i < _flags.Count && plate < MaxPlates; i++)
            {
                WarpPoint flag = _flags[i];
                if (flag == null || _model.FloorOf(flag.transform.position) != _model.Floor) continue;
                Plate at = _plates[plate];
                if (!Pin(at.Root, flag.transform.position + Vector3.up * 58f)) continue;
                bool chosen = i == _flag;
                if (at.Flag != flag) { at.Flag = flag; at.Words.text = flag.Title.ToUpperInvariant() + (flag.ToyOnly ? " (TOY)" : ""); }
                at.Rim.color = chosen ? PixelKit.Gold : (Color)Edge;
                at.Words.color = chosen ? PixelKit.Gold : PixelKit.Cream;
                at.Root.localScale = Vector3.one * (chosen ? 1.18f + Mathf.Sin(Time.unscaledTime * 6f) * 0.04f : 1f);
                at.Root.gameObject.SetActive(true);
                plate++;
            }
            for (int i = plate; i < MaxPlates; i++) if (_plates[i].Root.gameObject.activeSelf) { _plates[i].Root.gameObject.SetActive(false); _plates[i].Flag = null; }

            // The icons: all of the storey's when the view is near enough to tell them apart, else the looked-at room's.
            int icon = 0;
            bool every = _distance < IconZoom;
            foreach (HouseDollhouse.Mark mark in _model.Marks)
            {
                if (icon >= MaxIcons) break;
                if (!mark.On || mark.Room.Floor != _model.Floor || mark.Room.Reveal < 1f || mark.Room.Covered || (!every && mark.Room != _under)) continue;
                Icon at = _icons[icon];
                if (!Pin(at.Root, mark.At + Vector3.up * 6f)) continue;
                Dress(at, mark.Kind);
                at.Group.alpha = (_size == ShiftSize.Toy ? mark.Toy : mark.Kid) ? 1f : FaintIcon;
                if (!at.Root.gameObject.activeSelf) at.Root.gameObject.SetActive(true);
                icon++;
            }
            for (int i = icon; i < MaxIcons; i++) if (_icons[i].Root.gameObject.activeSelf) _icons[i].Root.gameObject.SetActive(false);

            // The flat zones' plates: "?" until the slot has done the stretch, then its name; its letters either way.
            int zonePlate = 0;
            IReadOnlyList<HouseDollhouse.ZoneMark> zones = _model.Zones;
            for (int i = 0; i < zones.Count && zonePlate < MaxZonePlates; i++)
            {
                HouseDollhouse.ZoneMark zone = zones[i];
                if (zone.Room.Floor != _model.Floor || zone.Room.Reveal < 1f || zone.Room.Covered) continue;
                Plate at = _zonePlates[zonePlate];
                if (!Pin(at.Root, zone.Middle + Vector3.up * (zone.Top - zone.A.y + 5f))) continue;
                if (at.Zone != i) { at.Zone = i; at.Words.text = ZoneWords(zone); }
                at.Rim.color = i == _zone ? PixelKit.Gold : zone.Done ? (Color)ZonePink : (Color)Edge;
                at.Root.gameObject.SetActive(true);
                zonePlate++;
            }
            for (int i = zonePlate; i < MaxZonePlates; i++) if (_zonePlates[i].Root.gameObject.activeSelf) { _zonePlates[i].Root.gameObject.SetActive(false); _zonePlates[i].Zone = -1; }

            bool you = _hasPlayer && _model.FloorOf(_playerAt) == _model.Floor && Pin(_you, _playerAt + Vector3.up * (_model.PawnTall + 8f));
            if (_you.gameObject.activeSelf != you) _you.gameObject.SetActive(you);
            Declutter();
        }

        // D-0405 (his "labels overlap": FLAT ZONE ? over YOU (TOY) in the bedroom). After the pins are placed, a later
        // pin that overlaps an earlier one is lifted clear of it, in this order of importance: you, the chosen flag, the
        // other flags, the flat zones, the room names. Icons are small and stay put. A dozen or so rects: pairs are fine.
        private readonly List<RectTransform> _placed = new List<RectTransform>();
        private readonly List<Rect> _placedRects = new List<Rect>();
        private const float PinGap = 4f;

        private void Declutter()
        {
            _placed.Clear(); _placedRects.Clear();
            Settle(_you);
            if (_flag >= 0) foreach (Plate plate in _plates) if (plate.Root.gameObject.activeSelf && plate.Flag != null && plate.Flag == TravelTo) Settle(plate.Root);
            foreach (Plate plate in _plates) if (plate.Root.gameObject.activeSelf && !_placed.Contains(plate.Root)) Settle(plate.Root);
            foreach (Plate plate in _zonePlates) if (plate.Root.gameObject.activeSelf) Settle(plate.Root);
            foreach (TextMeshProUGUI label in _labels) if (label.gameObject.activeSelf) Settle(label.rectTransform);
        }

        /// <summary>Lifts <paramref name="pin"/> (an active pin) above every pin settled before it that it overlaps.</summary>
        private void Settle(RectTransform pin)
        {
            if (pin == null || !pin.gameObject.activeSelf) return;
            Rect box = Box(pin);
            for (int guard = 0; guard < 8; guard++)
            {
                float lift = 0f;
                foreach (Rect other in _placedRects)
                    if (box.Overlaps(other)) lift = Mathf.Max(lift, other.yMax + PinGap - box.yMin);
                if (lift <= 0f) break;
                pin.anchoredPosition += new Vector2(0f, lift);
                box.y += lift;
            }
            _placed.Add(pin); _placedRects.Add(box);
        }

        /// <summary>A pin's rect in the pins' space (its pivot, size and scale). A room name's box is 320 wide whatever it
        /// says: its words' own width counts, not the box's.</summary>
        private static Rect Box(RectTransform pin)
        {
            Vector2 size = Vector2.Scale(pin.sizeDelta, pin.localScale);
            if (pin.TryGetComponent(out TextMeshProUGUI words)) size.x = Mathf.Min(size.x, words.preferredWidth * pin.localScale.x);
            return new Rect(pin.anchoredPosition - Vector2.Scale(pin.pivot, size), size);
        }

        // D-0405: the keys line along the bottom is long; it shows in full for a while after the map opens (and when the
        // hands change between keys and pad), then fades back so it does not sit over the house. The mouse over the bottom
        // of the screen brings it back.
        private const float KeysFullSeconds = 6f, KeysRestAlpha = 0.3f, KeysFadeSpeed = 3f;

        private void FadeKeys(Mouse mouse)
        {
            if (_keysGroup == null) return;
            bool hover = mouse != null && Screen.height > 0 && mouse.position.ReadValue().y < Screen.height * 0.12f;
            float want = hover || Time.unscaledTime - _keysShownAt < KeysFullSeconds ? 1f : KeysRestAlpha;
            _keysGroup.alpha = Mathf.MoveTowards(_keysGroup.alpha, want, KeysFadeSpeed * Time.unscaledDeltaTime);
        }

        /// <summary>Puts a pin over a point of the house. False (and hidden by the caller) when it is behind the view or off the picture.</summary>
        private bool Pin(RectTransform pin, Vector3 housePoint)
        {
            if (!_model.Project(housePoint, out Vector2 at) || at.x < -0.05f || at.x > 1.05f || at.y < -0.05f || at.y > 1.05f) return false;
            pin.anchoredPosition = new Vector2((at.x - 0.5f) * _pictureSize.x, (at.y - 0.5f) * _pictureSize.y);
            return true;
        }

        private void ToStorey(int storey, bool sound)
        {
            storey = Mathf.Clamp(storey, 0, _model.FloorCount - 1);
            if (storey == _model.Floor) return;
            _model.ShowFloor(storey);
            Bounds box = _model.FloorBounds(storey);
            _focusTo = new Vector3(Mathf.Clamp(_focusTo.x, box.min.x, box.max.x), box.min.y, Mathf.Clamp(_focusTo.z, box.min.z, box.max.z));
            _focus = new Vector3(_focus.x, box.min.y, _focus.z);
            _distance = Mathf.Min(_farthest, _distance * 1.3f);   // a small pull back and in again: the storey changed
            SetZone(-1);
            if (_under != null) { _model.SetTint(_under, 1f); _under = null; }
            WriteStorey();
            if (sound) UiAudio.Play(UiAudio.Kind.Select);
        }

        private void ChooseFlag(int index, bool glide)
        {
            if (index == _flag && !glide) return;
            _flag = index;
            WarpPoint flag = TravelTo;
            if (flag != null && glide)
            {
                ToStorey(_model.FloorOf(flag.transform.position), false);
                _focusTo = Flat(flag.transform.position, StoreyFloor());
                UiAudio.Play(UiAudio.Kind.Select);
            }
            WriteBar();
        }

        private float StoreyFloor() => _model.FloorBounds(_model.Floor).min.y;

        // The next flat zone the map shows, on any storey: the view goes to it.
        private void NextZone()
        {
            IReadOnlyList<HouseDollhouse.ZoneMark> zones = _model.Zones;
            for (int step = 1; step <= zones.Count; step++)
            {
                int index = (Mathf.Max(_zone, -1) + step) % zones.Count;
                if (zones[index].Room.Visited && !zones[index].Room.Covered) { FocusZone(index); return; }
            }
            UiAudio.Play(UiAudio.Kind.Denied);
        }

        // The view swings side-on to a flat zone, low, from the side its own camera plays it from.
        private void FocusZone(int index, bool sound = true)
        {
            HouseDollhouse.ZoneMark zone = _model.Zones[index];
            ToStorey(zone.Room.Floor, false);
            SetZone(index);
            Vector3 middle = zone.Middle;
            _focusTo = new Vector3(middle.x, zone.A.y, middle.z);
            float side = Mathf.Atan2(-zone.Normal.x, -zone.Normal.z) * Mathf.Rad2Deg;
            _yawTo = _yaw + Mathf.DeltaAngle(_yaw, side);
            _pitchTo = MinPitch;
            _distanceTo = Mathf.Clamp(zone.Length * 1.7f, _nearest, _farthest);
            if (sound) UiAudio.Play(UiAudio.Kind.Select);
        }

        private void SetZone(int index)
        {
            _zone = index;
            _model.FocusOn(index >= 0 ? _model.Zones[index] : null);
        }

        private static string ZoneWords(HouseDollhouse.ZoneMark zone)
        {
            var words = new System.Text.StringBuilder(zone.Done && zone.Zone != null ? zone.Zone.Title.ToUpperInvariant() : "FLAT ZONE ?");
            if (zone.Present == 0) return words.ToString();
            words.Append("   ");
            for (int i = 0; i < FlatLetter.Word.Length; i++)
                if ((zone.Present & (1 << i)) != 0)
                    words.Append("<color=").Append((zone.Found & (1 << i)) != 0 ? FoundLetter : MissingLetter).Append('>').Append(FlatLetter.Word[i]).Append("</color>");
            return words.ToString();
        }

        // Sliding the view near a raised flag of this storey picks it.
        private void PickNear(bool sound)
        {
            int best = -1; float bestGap = PickRadius * PickRadius;
            for (int i = 0; i < _flags.Count; i++)
            {
                WarpPoint flag = _flags[i];
                if (flag == null || _model.FloorOf(flag.transform.position) != _model.Floor) continue;
                Vector3 gap = flag.transform.position - _focusTo; gap.y = 0f;
                if (gap.sqrMagnitude < bestGap) { bestGap = gap.sqrMagnitude; best = i; }
            }
            if (best < 0 || best == _flag) return;
            _flag = best;
            if (sound) UiAudio.Play(UiAudio.Kind.Move);
            WriteBar();
        }

        private void WriteStorey() => _storey.text = _model.FloorCount > 1
            ? $"{_model.FloorName(_model.Floor).ToUpperInvariant()}   {_model.Floor + 1} / {_model.FloorCount}" : _model.FloorName(_model.Floor).ToUpperInvariant();

        private void WriteKeys() => _hints.text = _pad
            ? "RIGHT STICK  turn      TRIGGERS  zoom      LEFT STICK  slide      D-PAD UP / DOWN  storey      D-PAD LEFT / RIGHT  flag      Y  flat zone      A  you      B  close"
            : "DRAG / Q E  turn      WHEEL  zoom      W A S D  slide      UP / DOWN  storey      LEFT / RIGHT  flag      F  flat zone      SPACE  you      M / ESC  close";

        private void WriteBar()
        {
            bool shown = _flags.Count > 0;
            if (_bar.gameObject.activeSelf != shown) _bar.gameObject.SetActive(shown);
            if (!shown) return;
            WarpPoint flag = TravelTo;
            bool open = _block == null && flag != null;
            _barWords.text = _block ?? (flag != null ? "TRAVEL TO " + flag.Title.ToUpperInvariant() + (flag.ToyOnly && _size == ShiftSize.Kid ? "   (YOU ARRIVE AS A TOY)" : "") : "PICK A FLAG   " + (_pad ? "D-PAD LEFT / RIGHT" : "LEFT / RIGHT"));
            _barWords.color = open ? PixelKit.Cream : (Color)Quiet;
            _barKey.text = open ? (_pad ? "X / SQUARE" : "ENTER") : "";
            _barButton.interactable = open;
        }

        private void FitPicture()
        {
            Vector2 size = _screen.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            _pictureSize = size;
            _model.FitTexture(Screen.width, Screen.height);
            if (_picture.texture != _model.Texture) _picture.texture = _model.Texture;
        }

        private Plate MakePlate(int index)
        {
            var plate = new Plate { Root = BuildUiKit.Rect("Flag plate", _pins, Middle, Middle, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(190f, 38f)) };
            plate.Rim = HudShapes.RoundedImage(plate.Root, Edge, 10f);
            var face = HudShapes.RoundedImage(BuildUiKit.Fill("Plate face", plate.Root, 2f, 2f, 2f, 2f), Ink, 8f);
            plate.Click = Click(face, () => PlateClicked(plate));
            plate.Words = Words(plate.Root, "Flag name", 22f, PixelKit.Cream, TextAlignmentOptions.Center);
            Stretch(plate.Words).margin = new Vector4(10f, 0f, 10f, 0f);
            plate.Words.enableAutoSizing = true; plate.Words.fontSizeMin = 13f; plate.Words.fontSizeMax = 22f;
            plate.Root.gameObject.SetActive(false);
            return plate;
        }

        private Plate MakeZonePlate()
        {
            var plate = new Plate { Root = BuildUiKit.Rect("Zone plate", _pins, Middle, Middle, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(300f, 36f)) };
            plate.Rim = HudShapes.RoundedImage(plate.Root, Edge, 10f);
            var face = HudShapes.RoundedImage(BuildUiKit.Fill("Plate face", plate.Root, 2f, 2f, 2f, 2f), Ink, 8f);
            plate.Click = Click(face, () => { if (plate.Zone >= 0 && plate.Zone < _model.Zones.Count) FocusZone(plate.Zone); });
            plate.Words = Words(plate.Root, "Zone name", 20f, PixelKit.Cream, TextAlignmentOptions.Center);
            Stretch(plate.Words).margin = new Vector4(10f, 0f, 10f, 0f);
            plate.Words.richText = true;
            plate.Words.enableAutoSizing = true; plate.Words.fontSizeMin = 12f; plate.Words.fontSizeMax = 20f;
            plate.Root.gameObject.SetActive(false);
            return plate;
        }

        private Icon MakeIcon(Transform parent, float size)
        {
            var icon = new Icon { Root = BuildUiKit.Rect("Icon", parent, Middle, Middle, Middle, Vector2.zero, new Vector2(size, size)) };
            icon.Chip = HudShapes.RoundedImage(icon.Root, Color.white, size * 0.5f);
            icon.Chip.raycastTarget = false;
            icon.Art = BuildUiKit.Fill("Art", icon.Root).gameObject.AddComponent<Image>();
            icon.Art.raycastTarget = false;
            icon.Art.preserveAspect = true;
            icon.Art.enabled = false;
            icon.Letter = Stretch(Words(icon.Root, "Letter", size * 0.62f, (Color)DarkInk, TextAlignmentOptions.Center));
            icon.Letter.fontStyle = FontStyles.Bold;
            icon.Group = icon.Root.gameObject.AddComponent<CanvasGroup>();
            icon.Group.blocksRaycasts = false;
            icon.Group.interactable = false;
            icon.Root.gameObject.SetActive(false);
            return icon;
        }

        // His sprite when the icon set has one for the kind, else the kind's letter on its coloured chip.
        private void Dress(Icon icon, MapIconKind kind)
        {
            if (icon.Kind == (int)kind) return;
            icon.Kind = (int)kind;
            MapIconSet.Entry entry = _iconEntries[(int)kind];
            bool art = entry.sprite != null;
            icon.Chip.enabled = !art;
            icon.Chip.color = entry.colour;
            icon.Art.enabled = art;
            icon.Art.sprite = entry.sprite;
            icon.Letter.text = art ? "" : entry.letter;
        }

        // A click on a flag's plate picks it and brings it to the middle; a click on the chosen one travels.
        private void PlateClicked(Plate plate)
        {
            int index = plate.Flag != null ? _flags.IndexOf(plate.Flag) : -1;
            if (index < 0) return;
            if (index == _flag) { _travelAsked = true; return; }
            ChooseFlag(index, true);
        }

        private static Vector3 Flat(Vector3 point, float y) => new Vector3(point.x, y, point.z);

        private TextMeshProUGUI Words(Transform parent, string name, float size, Color tint, TextAlignmentOptions alignment)
        {
            var words = BuildUiKit.Rect(name, parent, Middle, Middle, Middle, Vector2.zero, Vector2.zero).gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) words.font = _font;
            words.text = "";
            words.color = tint;
            words.fontSize = size;
            words.alignment = alignment;
            words.raycastTarget = false;
            words.richText = false;
            words.textWrappingMode = TextWrappingModes.NoWrap;
            words.overflowMode = TextOverflowModes.Overflow;
            return words;
        }

        private static TextMeshProUGUI Stretch(TextMeshProUGUI words)
        {
            RectTransform rect = words.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return words;
        }

        private static Button Click(Image hit, UnityEngine.Events.UnityAction callback)
        {
            hit.raycastTarget = true;
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colours = button.colors;
            colours.highlightedColor = new Color(1.32f, 1.32f, 1.32f);
            colours.pressedColor = new Color(0.77f, 0.77f, 0.77f);
            // D-0405: a switched-off button stays solid (Unity's default fades it to half alpha: the travel bar's face went
            // see-through, its gold rim showed through and "PICK A FLAG" read as gold on gold). The words say it is off.
            colours.disabledColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            button.colors = colours;
            button.onClick.AddListener(callback);
            return button;
        }
    }
}
