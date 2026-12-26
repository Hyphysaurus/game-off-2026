using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Moves a mini game's panel: a spring when something goes well, a rattle when it does not, a beat of its clock in the
    /// last seconds (D-0541). Runs on real time, so it goes on under the star's slow moment.</summary>
    internal sealed class MiniGamePanelFeel : MonoBehaviour
    {
        private const float Springs = 0.32f, Beats = 0.28f;
        private RectTransform _panel, _clock;
        private TextMeshProUGUI _title, _time;
        private Vector2 _home;
        private Color _titleWas, _timeWas, _to;
        private float _grow, _rattle, _left, _beat, _beatLeft, _in, _inSeconds;

        public void Begin(RectTransform panel, TextMeshProUGUI title, TextMeshProUGUI time) { _panel = panel; _title = title; _time = time; _clock = time.rectTransform; _home = panel.anchoredPosition; _titleWas = title.color; _timeWas = time.color; }
        public void Feel(float grow, float rattle, Color to) { _grow = grow; _rattle = rattle; _to = to; _left = 1f; }
        /// <summary>The panel springs in from the side (D-0592).</summary>
        public void Open(float seconds) { if (seconds <= 0f) return; _in = 1f; _inSeconds = seconds; Slide(); }
        private void Slide() { float x = -_in, e = 1f + 2.6f * x * x * x + 1.6f * x * x; _panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, e); _panel.anchoredPosition = _home + Vector2.right * Mathf.Round(260f * (1f - e)); }
        public void Beat(float grow, Color to) { _beat = grow; _beatLeft = 1f; _time.color = to; }

        private void LateUpdate()
        {
            if (_in > 0f) { _in = Mathf.Max(0f, _in - Mathf.Min(0.05f, Time.unscaledDeltaTime) / _inSeconds); Slide(); }
            else if (_left > 0f)
            {
                _left = Mathf.Max(0f, _left - Time.unscaledDeltaTime / Springs); float k = _left * _left;
                _panel.localScale = Vector3.one * (1f + _grow * k * Mathf.Cos((1f - _left) * 9f)); _panel.anchoredPosition = _home + Vector2.right * (Mathf.Round(_rattle * k * Mathf.Sin((1f - _left) * 32f))); _title.color = Color.Lerp(_titleWas, _to, k);
            }
            if (_beatLeft > 0f) { _beatLeft = Mathf.Max(0f, _beatLeft - Time.unscaledDeltaTime / Beats); _clock.localScale = Vector3.one * (1f + _beat * _beatLeft * _beatLeft); if (_beatLeft <= 0f) _time.color = _timeWas; }
        }
        private void OnDisable() { if (_panel == null) return; _left = _beatLeft = _in = 0f; _panel.localScale = _clock.localScale = Vector3.one; _panel.anchoredPosition = _home; _title.color = _titleWas; _time.color = _timeWas; }
    }
}
