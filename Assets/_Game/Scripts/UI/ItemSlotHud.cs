using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The item slot on the screen (D-0610): a square like the weapons' ones, right of them: what is in it, its key, and the key that swaps
    /// when there is something to swap with. Cyan while it is in use. While a paper plane is carried (D-0611) a second square stands beside
    /// it, with a gold pip for each flight left. Faint at life size: both are the toy's. Added by ItemSlot; looks only.
    /// </summary>
    public sealed class ItemSlotHud : MonoBehaviour
    {
        private const int Sorting = 34, MostPips = 6;
        private const float Apart = 22f, Picture = 52f, Pip = 8f, PipGap = 4f, Faint = 0.45f;

        private sealed class Square
        {
            public RectTransform Root; public CanvasGroup Group; public Image Panel; public PixelKit.Frame Look = PixelKit.Frame.SlotFilled;
            public RawImage Icon; public TextMeshProUGUI Key, Note; public float At; public float PopAt = -9f, ShakeAt = -9f;
        }

        private ItemSlot _slot; private Glider _glider; private Grapple _hook; private ShiftCharge _charge; private Shifter _shifter; private PlayerMotor _motor;
        private GameObject _canvas;
        private Square _item, _plane;
        private readonly Image[] _pips = new Image[MostPips];
        private int _flights = -1;

        private void Awake()
        {
            TryGetComponent(out _slot); TryGetComponent(out _glider); TryGetComponent(out _hook); TryGetComponent(out _shifter); TryGetComponent(out _motor);
        }

        private void OnEnable() { if (_slot != null) _slot.Happened += OnSlot; }
        private void OnDisable() { if (_slot != null) _slot.Happened -= OnSlot; Hide(); }

        private void OnSlot(bool changed) { if (_item == null) return; if (changed) _item.PopAt = Time.unscaledTime; else _item.ShakeAt = Time.unscaledTime; }

        private void Hide()
        {
            if (_canvas == null || !_canvas.activeSelf) return;
            _canvas.SetActive(false);
            PixelKit.ItemsRight = PixelKit.ItemsTop = 0f;
        }

        private void LateUpdate()
        {
            if (_charge == null) TryGetComponent(out _charge);
            bool play = PixelKit.On && _slot != null && _glider != null && _charge != null && _charge.HasHud && _motor != null && _motor.isActiveAndEnabled && GameMode.OnFoot && MiniGameSession.Sitting == null
                && !PauseMenu.IsOpen && !TitleMenu.IsOpen && !KeyHelp.IsOpen && !DebugConsole.IsOpen && !Opening.Playing && !StarGot.TakesScreen;
            bool item = play && _slot.Settings.mustEquip && _glider.HasParachute, plane = play && _glider.Owned && _glider.Pack == null;   // the jetpack takes the plane's place (D-0627)
            if (!item && !plane) { Hide(); return; }
            if (_canvas == null) Build();
            if (!_canvas.activeSelf) _canvas.SetActive(true);

            ItemSlotSettings s = _slot.Settings;
            bool pad = DrivingHud.UsingPad(), toy = _shifter == null || _shifter.Size == ShiftSize.Toy;
            float x = PixelKit.HotbarRight > 0f ? PixelKit.HotbarRight + Apart : PixelKit.Edge;
            Show(_item, item, ref x);
            if (item)
            {
                bool hook = _slot.Worn == ItemSlot.Item.Hook;
                Fill(_item, hook ? s.hook : s.parachute, hook ? Grapple.KeyName : pad ? "B" : "X", hook ? _hook.Out : _glider.Chuting, toy);
                Say(_item.Note, _slot.CanSwap ? pad ? s.swapNotePad : string.Format(s.swapNote, ItemSlot.KeyName) : "");
            }
            Show(_plane, plane, ref x);
            if (plane)
            {
                Fill(_plane, s.plane, pad ? "A" : "SPACE", _glider.Gliding && !_glider.Chuting, toy);
                int left = _glider.FlightsLeft;
                if (left != _flights) { if (_flights >= 0) _plane.PopAt = Time.unscaledTime; _flights = left; Pips(left, _glider.Flights); }
            }
            else _flights = -1;
            Move(_item, s); Move(_plane, s);
            PixelKit.ItemsRight = x - PixelKit.SlotGap; PixelKit.ItemsTop = PixelKit.Edge + PixelKit.Slot;
        }

        private static void Show(Square q, bool on, ref float x)
        {
            if (q.Root.gameObject.activeSelf != on) q.Root.gameObject.SetActive(on);
            if (!on) return;
            q.At = x; x += PixelKit.Slot + PixelKit.SlotGap;
        }

        private static void Fill(Square q, Texture2D icon, string key, bool used, bool toy)
        {
            PixelKit.Frame look = used ? PixelKit.Frame.SlotHeld : PixelKit.Frame.SlotFilled;
            if (q.Look != look) { q.Look = look; PixelKit.Restyle(q.Panel, look); }
            if (q.Icon.texture != icon) { q.Icon.texture = icon; q.Icon.enabled = icon != null; }
            Say(q.Key, key); q.Key.color = used ? PixelKit.Cyan : PixelKit.Lilac;
            q.Group.alpha = toy ? 1f : Faint;
        }

        private static void Say(TextMeshProUGUI on, string words) { if (on.text != words) on.text = words; }

        private void Pips(int left, int all)
        {
            int n = Mathf.Min(all, MostPips); float from = (PixelKit.Slot - n * Pip - (n - 1) * PipGap) * 0.5f;
            for (int i = 0; i < MostPips; i++)
            {
                _pips[i].enabled = i < n;
                _pips[i].rectTransform.anchoredPosition = new Vector2(Mathf.Round(from + i * (Pip + PipGap)), 9f);
                _pips[i].color = i < left ? PixelKit.Gold : PixelKit.OffCell;
            }
        }

        private static void Move(Square q, ItemSlotSettings s)
        {
            float now = Time.unscaledTime, pop = 1f - Mathf.Clamp01((now - q.PopAt) / s.popSeconds), shake = 1f - Mathf.Clamp01((now - q.ShakeAt) / s.shakeSeconds);
            float half = PixelKit.Slot * 0.5f;
            q.Root.anchoredPosition = new Vector2(Mathf.Round(q.At + half + Mathf.Sin(now * 70f) * s.shakePixels * shake), PixelKit.Edge + half);
            q.Root.localScale = Vector3.one * (1f + s.popSwell * pop);
        }

        private void Build()
        {
            _canvas = new GameObject("Item slot (D-0610)", typeof(RectTransform));
            _canvas.transform.SetParent(transform, false);
            PixelKit.MakeCanvas(_canvas, Sorting);
            _item = Make("Item"); _plane = Make("Paper plane");
            for (int i = 0; i < MostPips; i++)
            {
                _pips[i] = BuildUiKit.Rect("Flight " + (i + 1), _plane.Root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(Pip, Pip)).gameObject.AddComponent<Image>();
                _pips[i].raycastTarget = false;
            }
        }

        private Square Make(string name)
        {
            Vector2 mid = new Vector2(0.5f, 0.5f), topLeft = new Vector2(0f, 1f), low = new Vector2(0.5f, 0f);
            var q = new Square { Root = BuildUiKit.Rect(name, _canvas.transform, Vector2.zero, Vector2.zero, mid, Vector2.zero, new Vector2(PixelKit.Slot, PixelKit.Slot)) };
            q.Group = q.Root.gameObject.AddComponent<CanvasGroup>();
            q.Panel = PixelKit.Panel(q.Root, PixelKit.Frame.SlotFilled);
            q.Icon = BuildUiKit.Rect("Picture", q.Root, mid, mid, mid, new Vector2(4f, 1f), new Vector2(Picture, Picture)).gameObject.AddComponent<RawImage>();
            q.Icon.raycastTarget = false; q.Icon.enabled = false;
            q.Key = PixelKit.Text(BuildUiKit.Rect("Key", q.Root, topLeft, topLeft, topLeft, new Vector2(8f, -6f), new Vector2(76f, 18f)), PixelKit.Body, PixelKit.Lilac, false, TextAlignmentOptions.TopLeft);
            q.Note = PixelKit.Text(BuildUiKit.Rect("Note", q.Root, low, low, low, new Vector2(0f, 8f), new Vector2(PixelKit.Slot - 8f, 10f)), PixelKit.Tiny, PixelKit.Gold, false, TextAlignmentOptions.Center);
            q.Root.gameObject.SetActive(false);
            return q;
        }
    }
}
