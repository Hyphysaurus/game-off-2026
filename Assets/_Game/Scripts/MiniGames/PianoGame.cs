using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A piano on the floor (D-0451): every key sounds when a toy or a life-size foot comes down on it, whether a game is on or
    /// not. E on it starts the tunes: the next key lights up, and once a tune is through, the piano plays it back. Nothing
    /// is taken over. Tunes, numbers, words, sounds: Resources/PianoSettings. Lander: Shift Jam > Mini Games > Land Floor
    /// Piano (D-0451).
    /// </summary>
    public sealed class PianoGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The white keys from the low C up, then the black ones. Each one's pivot is the middle of its top.")] private Transform[] keys = new Transform[0];
        [SerializeField, Tooltip("How many of them are white.")] private int whites = 8;
        [SerializeField, Tooltip("The light over each key.")] private GameObject[] lights = new GameObject[0];
        [SerializeField, Tooltip("Half a white key, then half a black one (x across, y along).")] private Vector2 half = new Vector2(3f, 11f), halfBlack = new Vector2(1.6f, 6.5f);

        private static readonly int[] White = { 0, 2, 4, 5, 7, 9, 11, 12 }, Black = { 1, 3, 6, 8, 10 };
        private PianoSettings _s;
        private MiniGameVoice[] _voices;   // one a key: a new note must not bend the ones still ringing
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _near, _player, _asked;
        private (int Key, int Beats)[] _tune;
        private int _tunes, _at, _on = -1, _lit = -1;
        private float _until, _next;
        private bool _listening;
        private float[] _press;
        private Vector3[] _home;

        private bool Playable => _s.on && _s.tunes.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = PianoSettings.Load(); _voice = new MiniGameVoice(gameObject, 0.3f); _voices = new MiniGameVoice[keys.Length]; _press = new float[keys.Length]; _home = new Vector3[keys.Length];
            for (int i = 0; i < keys.Length; i++) { _voices[i] = new MiniGameVoice(keys[i].gameObject, 0.4f); _home[i] = keys[i].localPosition; }
            foreach (GameObject l in lights) l.SetActive(false);
        }
        private void OnDisable() { Close(); _near = null; }
        private void OnDestroy() => _hud.Destroy();
        private void OnTriggerEnter(Collider other) { Interactor who = other.GetComponentInParent<Interactor>(); if (who != null && _player == null) { _near = who; _on = Under(who); } }
        private void OnTriggerExit(Collider other) { Interactor who = other.GetComponentInParent<Interactor>(); if (who != null && who == _near) { _near = null; _on = -1; } }

        public string PromptFor(Interactor who) => Playable && _player == null && who != null && who.Shifter != null && !who.Shifter.Shifting ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = _near = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _tunes = 0; Tune(); }
            }
            Interactor feet = _player != null ? _player : _near;
            if (feet != null && (feet.Shifter == null || !feet.isActiveAndEnabled)) { if (feet == _player) Close(); _near = null; feet = null; }
            if (feet != null && _s.on)
            {
                int now = Under(feet); bool stepped = now >= 0 && now != _on; _on = now;
                if (stepped) { Sound(now); if (_player != null && !_listening && now == _tune[_at].Key) Right(); }
            }
            if (_player != null)
            {
                if (Vector3.Distance(_player.transform.position, transform.position) > half.x * whites * 1.6f + 12f * _player.Shifter.Scale * 0.35f) Close();
                else if (_listening) Listen();
                else if (Time.time > _until) { _voice.Play(_s.lost); End(_s.late); }
                else _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_until - Time.time)), "{0}");
            }
            for (int i = 0; i < keys.Length; i++)
            {
                _press[i] = Mathf.MoveTowards(_press[i], i == _on ? 1f : 0f, Time.deltaTime * 7f);
                keys[i].localPosition = _home[i] + Vector3.down * (_s.sink * _press[i]);
            }
        }

        private void Sound(int key) { int tone = key < whites ? White[key] : Black[key - whites]; _voices[key].Play(_s.note, 1f, Mathf.Pow(2f, tone / 12f)); _press[key] = 1f; }

        private void Tune()
        {
            _tune = PianoSettings.Read(_s.tunes[_tunes].notes); _at = 0; _listening = false; _until = Time.time + _s.tunes[_tunes].seconds;
            _on = -1; Light(_tune[0].Key); Words(string.Format(_s.next, _s.tunes[_tunes].name));
        }
        private void Words(string toast = null)
        {
            _hud.Show(string.Format(_s.title, _s.tunes[_tunes].name, Mathf.Min(_at + 1, _tune.Length), _tune.Length, _tunes + 1, _s.tunes.Length), _s.keys);
            if (toast != null) Toasts.ShowFor(_player, toast);
        }

        private void Right()
        {
            if (++_at < _tune.Length) { Light(_tune[_at].Key); Words(); return; }
            Light(-1); _listening = true; _at = -1; _next = Time.time + 0.9f; _hud.Show(string.Format(_s.listen, _s.tunes[_tunes].name), "");
            MiniGameScores.Keep("piano", _tunes + 1); if (_tunes + 1 >= _s.tunes.Length) Objectives.AwardStar(_s.star);   // at once: whoever leaves now keeps it
        }

        /// <summary>The piano plays the tune that was just walked.</summary>
        private void Listen()
        {
            if (Time.time < _next) return;
            if (++_at < _tune.Length) { Sound(_tune[_at].Key); Light(_tune[_at].Key); _next = Time.time + _tune[_at].Beats * 60f / _s.tempo; return; }
            Light(-1); if (++_tunes < _s.tunes.Length) { Tune(); return; }
            _voice.Play(_s.done); End(string.Format(_s.all, _s.tunes.Length));
        }

        private void End(string words)
        {
            if (!Objectives.HasStar(_s.star)) words += "\n" + string.Format(_s.starHint, _tunes, _s.tunes.Length);
            Toasts.ShowFor(_player, words); PlayLog.Tell("floor piano: " + _tunes + " tunes"); Close();
        }

        private void Light(int key) { _lit = key; for (int i = 0; i < lights.Length; i++) if (lights[i].activeSelf != (i == _lit)) lights[i].SetActive(i == _lit); }

        /// <summary>The key under the feet, or -1 (in the air does not count). The black ones lie over the white.</summary>
        private int Under(Interactor who)
        {
            float high = _s.air * who.Shifter.Scale + 0.6f;
            for (int n = 0; n < keys.Length; n++)
            {
                int i = n < keys.Length - whites ? whites + n : n - (keys.Length - whites); Vector3 p = keys[i].parent.TransformPoint(_home[i]), d = keys[i].InverseTransformDirection(who.transform.position - p); Vector2 h = i < whites ? half : halfBlack;
                if (Mathf.Abs(d.x) < h.x && Mathf.Abs(d.z) < h.y && d.y < high && d.y > -1.5f) return i;
            }
            return -1;
        }

        private void Close() { _player = null; _listening = false; _hud.Hide(); if (lights != null) Light(-1); }
    }
}
