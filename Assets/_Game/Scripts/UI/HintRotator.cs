using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0405 (his: the title's hint line was too long to read, "the dart LMG only plays: hold to spray darts · T for paint
    /// balls · G for the gun that chooses · Shift for 3D"). On a hint line made of parts joined by " · ", the first part
    /// (what the hands do now) stays and the others take turns beside it, one every <see cref="Seconds"/>. A line of one or
    /// two parts (a party's status, a short hint) shows as it is. Whoever writes the hint keeps writing the whole line to
    /// the text: a line that differs from what this last showed is taken as the new line, and the turns start again.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(TMP_Text))]
    public sealed class HintRotator : MonoBehaviour
    {
        public const string Join = " · ";
        public const float Seconds = 3f;

        private TMP_Text _text;
        private string _shown;
        private string[] _parts;
        private float _since;

        /// <summary>Adds one to <paramref name="text"/> (once) and returns it.</summary>
        public static HintRotator On(TMP_Text text)
        {
            if (text == null) return null;
            return text.TryGetComponent(out HintRotator rotator) ? rotator : text.gameObject.AddComponent<HintRotator>();
        }

        private void Awake() => _text = GetComponent<TMP_Text>();

        private void LateUpdate()
        {
            string now = _text.text;
            if (now != _shown)
            {
                _parts = string.IsNullOrEmpty(now) ? null : now.Split(new[] { Join }, System.StringSplitOptions.None);
                _since = Time.unscaledTime;
            }
            string want = _parts == null || _parts.Length <= 2 ? now
                : _parts[0] + Join + _parts[1 + (int)((Time.unscaledTime - _since) / Seconds) % (_parts.Length - 1)];
            if (want != now) _text.text = want;
            _shown = want;
        }
    }
}
