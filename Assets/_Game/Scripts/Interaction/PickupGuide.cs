using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>One quiet label attached to the nearest visible tool. No toast, offscreen arrow, or through-wall marker.</summary>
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
                Opening.Playing || GunSnatch.CameraBusy || StarGot.Playing || GameFlow.ShowingCard || ToastHud.Reading ||
                TitleMenu.IsOpen || PauseMenu.IsOpen || KeyHelp.IsOpen || StickerChart.IsOpen || DebugConsole.IsOpen ||
                Time.timeScale <= 0f || (GameMode.Current != GameMode.Mode.Play && GameMode.Current != GameMode.Mode.FirstPerson))
            { Hide(); return; }
            if (_camera == null) _camera = PlayerSlot.ViewFor(this);
            if (_camera == null || !_camera.isActiveAndEnabled) { Hide(); return; }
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
            if (caption != _caption) { _caption = caption; _label.text = caption; }
            var root = (RectTransform)_canvas.transform;
            Vector2 point = new Vector2((screen.x - 0.5f) * root.rect.width, (screen.y - 0.5f) * root.rect.height + 90f);
            point.x = Mathf.Clamp(point.x, -root.rect.width * 0.5f + 180f, root.rect.width * 0.5f - 180f);
            point.y = Mathf.Clamp(point.y, -root.rect.height * 0.5f + 220f, root.rect.height * 0.5f - 85f);
            _panel.anchoredPosition = point;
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

        private void Build()
        {
            var go = new GameObject("Nearby pickup", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>(); _canvas.renderMode = RenderMode.ScreenSpaceOverlay; _canvas.sortingOrder = 35;
            var scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = BuildUiKit.HudMatch;
            var middle = new Vector2(0.5f, 0.5f);
            _panel = BuildUiKit.Rect("Pickup label", go.transform, middle, middle, middle, Vector2.zero, new Vector2(330, 78));
            BuildUiKit.Panel(_panel, new Color(0.10f, 0.055f, 0.16f, 0.94f)).raycastTarget = false;
            _label = BuildUiKit.Label(_panel, "", 26);
            _label.color = new Color(1f, 0.88f, 0.55f); _label.alignment = TextAlignmentOptions.Center; _label.richText = false;
            _label.raycastTarget = false;
        }

        private void Hide() { VisibleTarget = null; if (_canvas != null) _canvas.gameObject.SetActive(false); }
        private void OnDisable() => Hide();
        private void OnDestroy() { if (_canvas != null) Destroy(_canvas.gameObject); }
    }
}
