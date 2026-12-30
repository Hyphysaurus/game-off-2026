using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>One quiet label attached to the nearest visible tool. No toast, offscreen arrow, or through-wall marker.
    /// With the pixel look on (PixelKit, D-0243) it is the HUD's tip card: the cyan frame, the thing's name in bold cream
    /// capitals over its hint in lilac, sized to its words, a cyan notch under it pointing down at the thing (his 30 Nov
    /// "need to fix the card appearance": it was a plain box of one pale yellow size). The plain box is kept for the look off.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(1050)]
    public sealed class PickupGuide : MonoBehaviour
    {
        private Interactor _interactor;
        private PlayerInput _input;
        private ShiftCharge _charge;
        private Glider _glider;
        private Camera _camera;
        private Canvas _canvas;
        private RectTransform _panel;
        private TMP_Text _label;
        private TMP_Text _title, _hint;   // the pixel card's two lines
        private bool _pixel;              // the card was built in the pixel look
        private const int Sorting = 35;
        private const float PadX = 18f, PadY = 12f, LineGap = 6f, MinWide = 140f, NotchGap = 10f, NotchHigh = 8f;
        private float _scanAt;
        private string _caption;
        private readonly RaycastHit[] _hits = new RaycastHit[32];
        public PickupCue VisibleTarget { get; private set; }

        private void Start()
        {
            _interactor = GetComponent<Interactor>(); _input = GetComponent<PlayerInput>();
            _charge = GetComponent<ShiftCharge>(); _glider = GetComponent<Glider>();
        }

        private void LateUpdate()
        {
            if (_charge == null || !_charge.HasHud || _input == null || !_input.isActiveAndEnabled ||
                _interactor == null || _interactor.Shifter == null || _interactor.Shifter.Shifting ||
                Opening.Playing || GunSnatch.CameraBusy || StarGot.TakesScreen || GameFlow.ShowingCard || ToastHud.Reading ||
                TitleMenu.IsOpen || PauseMenu.IsOpen || KeyHelp.IsOpen || StickerChart.IsOpen || DebugConsole.IsOpen ||
                Time.timeScale <= 0f || (GameMode.Current != GameMode.Mode.Play && GameMode.Current != GameMode.Mode.FirstPerson))
            { Hide(); return; }
            var grab = _interactor.Grab;
            if (GameMode.Current == GameMode.Mode.Play && grab != null && (grab.Holding || grab.TargetTransform != null))
            { Hide(); _scanAt = 0f; return; }
            if (_camera == null) _camera = PlayerSlot.ViewFor(this);
            if (_camera == null || !_camera.isActiveAndEnabled) { Hide(); return; }
            if (_canvas != null && _pixel != PixelKit.On) { Destroy(_canvas.gameObject); _canvas = null; _caption = null; }   // the look was switched: built again
            if (Time.unscaledTime >= _scanAt)
            {
                _scanAt = Time.unscaledTime + 0.2f;
                VisibleTarget = Find();
            }
            if (VisibleTarget == null || !VisibleTarget.Available(_interactor, _glider)) { Hide(); return; }
            Bounds bounds = VisibleTarget.Bounds;
            Vector3 screen = _camera.WorldToViewportPoint(bounds.center);
            if (screen.z <= 0 || screen.x < 0.04f || screen.x > 0.96f || screen.y < 0.06f || screen.y > 0.94f) { Hide(); return; }
            if (_canvas == null) Build();
            string caption = VisibleTarget.Caption(_interactor);
            if (caption != _caption) { _caption = caption; Show(caption); }
            var root = (RectTransform)_canvas.transform;
            if (_pixel)
            {
                // The card's bottom (its notch's tip) just over the thing's top.
                Vector3 top = _camera.WorldToViewportPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
                float halfWide = _panel.sizeDelta.x * 0.5f, high = _panel.sizeDelta.y;
                Vector2 at = new Vector2((top.x - 0.5f) * root.rect.width, (top.y - 0.5f) * root.rect.height + NotchGap + NotchHigh);
                at.x = Mathf.Clamp(at.x, -root.rect.width * 0.5f + halfWide + PixelKit.Edge, root.rect.width * 0.5f - halfWide - PixelKit.Edge);
                at.y = Mathf.Clamp(at.y, -root.rect.height * 0.5f + 220f, root.rect.height * 0.5f - high - PixelKit.Edge);
                _panel.anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
            }
            else
            {
                Vector2 point = new Vector2((screen.x - 0.5f) * root.rect.width, (screen.y - 0.5f) * root.rect.height + 90f);
                point.x = Mathf.Clamp(point.x, -root.rect.width * 0.5f + 180f, root.rect.width * 0.5f - 180f);
                point.y = Mathf.Clamp(point.y, -root.rect.height * 0.5f + 220f, root.rect.height * 0.5f - 85f);
                _panel.anchoredPosition = point;
            }
            _canvas.gameObject.SetActive(true);
        }

        private PickupCue Find()
        {
            // The interactor already checked reach and visibility against the usable surface. A second ray to
            // the mesh centre can hit the turntable or another piece of the same prop and contradict its E prompt.
            var selected = _interactor.Target as Component;
            var selectedCue = selected != null ? selected.GetComponentInParent<PickupCue>() : null;
            PickupCue best = null;
            float score = float.MaxValue;
            float range = Mathf.Clamp(_interactor.Shifter.Scale * 10f, 10f, 140f);
            foreach (var cue in PickupCue.All)
            {
                if (cue == null || !cue.Available(_interactor, _glider)) continue;
                Bounds bounds = cue.Bounds;
                float distance = Vector3.Distance(transform.position, bounds.ClosestPoint(transform.position));
                if (distance > range) continue;
                Vector3 view = _camera.WorldToViewportPoint(bounds.center);
                if (view.z <= 0f || view.x < 0.04f || view.x > 0.96f || view.y < 0.06f || view.y > 0.94f) continue;
                if (cue == selectedCue && _interactor.Shifter.Size == ShiftSize.Kid) return cue;
                if (!ClearSight(cue, bounds.center)) continue;
                float candidate = distance * (cue == VisibleTarget ? 0.8f : 1f);
                if (candidate >= score) continue;
                best = cue; score = candidate;
            }
            return best;
        }

        private bool ClearSight(PickupCue cue, Vector3 target)
        {
            Vector3 from = _camera.transform.position, delta = target - from;
            int count = Physics.RaycastNonAlloc(from, delta.normalized, _hits, delta.magnitude, Layers.Seen(Physics.DefaultRaycastLayers), QueryTriggerInteraction.Ignore);
            if (count == _hits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i];
                Transform t = hit.transform;
                if (t == null || t.IsChildOf(transform) || t.IsChildOf(cue.transform)) continue;
                if (hit.distance < delta.magnitude - 0.08f) return false;
            }
            return true;
        }

        /// <summary>The caption ("NAME\nhint") into the card: the plain box takes it whole; the pixel card splits it into its
        /// two lines and fits its frame to the wider.</summary>
        private void Show(string caption)
        {
            if (!_pixel) { _label.text = caption; return; }
            int cut = caption.IndexOf('\n');
            string name = cut >= 0 ? caption.Substring(0, cut) : caption, hint = cut >= 0 ? caption.Substring(cut + 1) : "";
            _title.text = name;
            _hint.text = hint;
            _hint.gameObject.SetActive(hint.Length > 0);
            float wide = Mathf.Max(PixelKit.Wide(_title, name), PixelKit.Wide(_hint, hint)) + PadX * 2f;
            float high = PadY * 2f + PixelKit.Big + (hint.Length > 0 ? LineGap + PixelKit.Body : 0f);
            _panel.sizeDelta = new Vector2(Mathf.Ceil(Mathf.Max(MinWide, wide) / 2f) * 2f, high);
        }

        private void Build()
        {
            var go = new GameObject("Nearby pickup", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            _pixel = PixelKit.On;
            if (_pixel) { BuildPixel(go); return; }
            _canvas = go.AddComponent<Canvas>(); _canvas.renderMode = RenderMode.ScreenSpaceOverlay; _canvas.sortingOrder = Sorting;
            var scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = BuildUiKit.HudMatch;
            var middle = new Vector2(0.5f, 0.5f);
            _panel = BuildUiKit.Rect("Pickup label", go.transform, middle, middle, middle, Vector2.zero, new Vector2(330, 78));
            BuildUiKit.Panel(_panel, new Color(0.10f, 0.055f, 0.16f, 0.94f)).raycastTarget = false;
            _label = BuildUiKit.Label(_panel, "", 26);
            _label.color = new Color(1f, 0.88f, 0.55f); _label.alignment = TextAlignmentOptions.Center; _label.richText = false;
            _label.raycastTarget = false;
        }

        /// <summary>The pixel card: the tip frame, the name line at its top, the hint line at its bottom, the notch under it.</summary>
        private void BuildPixel(GameObject go)
        {
            PixelKit.MakeCanvas(go, Sorting);
            _canvas = go.GetComponent<Canvas>();
            var middle = new Vector2(0.5f, 0.5f);
            _panel = BuildUiKit.Rect("Pickup label", go.transform, middle, middle, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(MinWide, 80f));
            PixelKit.Panel(_panel, PixelKit.Frame.Selected);
            var name = BuildUiKit.Rect("Name", _panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -PadY), new Vector2(0f, PixelKit.Big));
            _title = PixelKit.Text(name, PixelKit.Big, PixelKit.Cream, true, TextAlignmentOptions.Center, true);
            var hint = BuildUiKit.Rect("Hint", _panel, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, PadY), new Vector2(0f, PixelKit.Body));
            _hint = PixelKit.Text(hint, PixelKit.Body, PixelKit.Lilac, false, TextAlignmentOptions.Center);
            // The notch: two cyan steps under the frame's middle, the lower narrower, pointing down at the thing.
            var notch = BuildUiKit.Rect("Notch", _panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(16f, NotchHigh * 0.5f));
            PixelKit.Block(notch, PixelKit.Cyan);
            var tip = BuildUiKit.Rect("Tip", notch, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(8f, NotchHigh * 0.5f));
            PixelKit.Block(tip, PixelKit.Cyan);
        }

        private void Hide() { VisibleTarget = null; if (_canvas != null) _canvas.gameObject.SetActive(false); }
        private void OnDisable() => Hide();
        private void OnDestroy() { if (_canvas != null) Destroy(_canvas.gameObject); }
    }
}
