using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The crosshair kicks open as a gun fires and shuts on a hit (D-0607): four strokes round the dot that are there only while it is
    /// open; the side view's reticle swells instead. How far it is open is GunFeel's (Bloom); sizes in Resources/GunFeel.
    /// </summary>
    public sealed partial class WeaponHud
    {
        private RectTransform _bloom; private CanvasGroup _bloomGroup; private RectTransform[] _bloomArms; private GunFeel _feel;

        private void TickBloom(bool gun, bool side)
        {
            if (_feel == null) _feel = _holder.GetComponent<GunFeel>();
            GunFeelSettings s = GunFeelSettings.Load();
            float open = gun && _feel != null && s != null ? _feel.Bloom : 0f;
            _reticle.localScale = Vector3.one * (1f + (s != null ? s.bloomReticle : 0f) * open);
            bool show = open > 0.02f && !side && !_holder.DownTheSight;
            if (_bloom == null) { if (!show) return; BuildBloom(s); }
            _bloomGroup.alpha = show ? Mathf.Clamp01(open * 3f) : 0f;
            if (!show) return;
            float gap = Mathf.Lerp(s.bloomGap.x, s.bloomGap.y, open);
            for (int i = 0; i < _bloomArms.Length; i++) _bloomArms[i].anchoredPosition = Way(i) * gap;
        }

        private static Vector2 Way(int i) => new Vector2(Mathf.Cos(i * 90f * Mathf.Deg2Rad), Mathf.Sin(i * 90f * Mathf.Deg2Rad));

        private void BuildBloom(GunFeelSettings s)
        {
            var centre = new Vector2(0.5f, 0.5f); var inner = new Vector2(0f, 0.5f);
            _bloom = BuildUiKit.Rect("Bloom", _dot.transform.parent, centre, centre, centre, Vector2.zero, Vector2.zero);
            _bloomGroup = _bloom.gameObject.AddComponent<CanvasGroup>(); _bloomGroup.blocksRaycasts = false; _bloomGroup.interactable = false;
            _bloomArms = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                RectTransform dark = _bloomArms[i] = BuildUiKit.Rect("ArmDark", _bloom, centre, centre, inner, Vector2.zero, new Vector2(s.bloomStroke.x + 3f, s.bloomStroke.y + 3f));
                dark.localRotation = Quaternion.Euler(0f, 0f, 90f * i); BuildUiKit.Panel(dark, TickDark).raycastTarget = false;
                RectTransform arm = BuildUiKit.Rect("Arm", dark, centre, centre, centre, Vector2.zero, s.bloomStroke); BuildUiKit.Panel(arm, Color.white).raycastTarget = false;
            }
        }
    }
}
