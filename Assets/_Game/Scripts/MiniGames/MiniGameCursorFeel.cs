using UnityEngine;

namespace ShiftJam
{
    /// <summary>Makes a board's cursor glide to where its game puts it, with a soft tick for each step (D-0547). The game goes on
    /// setting the place as before and need not know. It starts at its place each time it is shown.</summary>
    [DefaultExecutionOrder(200)]
    internal sealed class MiniGameCursorFeel : MonoBehaviour
    {
        private MiniGameVoice _voice;
        private Vector3 _to, _wrote;
        private bool _known;
        private float _ticked;

        internal static void On(Transform cursor, MiniGameVoice voice)
        {
            if (cursor == null) return; if (!cursor.TryGetComponent(out MiniGameCursorFeel feel)) feel = cursor.gameObject.AddComponent<MiniGameCursorFeel>(); feel._voice = voice;
        }

        /// <summary>Where the cursor is going, in the world: what is done now is done there.</summary>
        internal Vector3 Target { get { Vector3 to = _known && transform.localPosition == _wrote ? _to : transform.localPosition; return transform.parent != null ? transform.parent.TransformPoint(to) : to; } }

        private void OnEnable() => _known = false;
        private void OnDisable() { if (_known && transform.localPosition == _wrote) transform.localPosition = _to; _known = false; }

        private void LateUpdate() => Step(Time.deltaTime);
        internal void Step(float dt)
        {
            MiniGameJuiceSettings s = MiniGameJuiceSettings.Load(); Vector3 now = transform.localPosition;
            if (!s.on || s.cursorSpeed <= 0f) { _known = false; return; }
            if (!_known) { _to = _wrote = now; _known = true; return; }
            if (now != _wrote)
            {
                if ((now - _to).sqrMagnitude > 1e-6f && Time.unscaledTime - _ticked > 0.045f) { _ticked = Time.unscaledTime; _voice?.Play(s.step); }
                _to = now;
            }
            else if (now == _to) return;
            Vector3 at = Vector3.Lerp(_wrote, _to, 1f - Mathf.Exp(-s.cursorSpeed * dt)); if ((at - _to).sqrMagnitude < 1e-6f) at = _to;
            transform.localPosition = at; _wrote = transform.localPosition;
        }
    }
}
