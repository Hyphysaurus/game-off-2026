using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Keyboard run (D-0480), for the toy, on foot: words are typed by jumping onto the keys of a real keyboard, or with E on them.
    /// Nothing is taken over. The rules are <see cref="TypeRun"/>. Numbers, words, sounds: Resources/TypeSettings. Lander:
    /// Shift Jam > Mini Games > Land Keyboard Run (D-0480).
    /// </summary>
    public sealed class TypeGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("A to Z.")] private Renderer[] letters = new Renderer[0];
        [SerializeField, Tooltip("Lies on the key looked for.")] private Transform light_;

        private TypeSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TypeRun _run;
        private Interactor _asked, _player;
        private Bounds[] _box;
        private Vector3[] _home;
        private float[] _down;
        private float _air, _far;

        private bool Playable => _s.on && letters.Length == 26 && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = TypeSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); int n = letters.Length; _box = new Bounds[n]; _home = new Vector3[n]; _down = new float[n];
            for (int i = 0; i < n; i++) { _box[i] = letters[i].bounds; _home[i] = letters[i].transform.position; _far = Mathf.Max(_far, (_box[i].center - transform.position).magnitude + 16f); } light_.gameObject.SetActive(false);
        }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who)
        {
            if (!Playable || who == null || who.Shifter == null || who.Shifter.Shifting || who.Shifter.Size != ShiftSize.Toy) return "";
            return _run == null ? _s.prompt : who == _player && Under(who.transform.position, out float up) >= 0 && up < 0.4f ? _s.press : "";
        }
        public void Interact(Interactor who) => _asked = who;

        /// <summary>The letter key a place is over, or -1, and how high over it.</summary>
        private int Under(Vector3 p, out float up)
        {
            for (int i = 0; i < _box.Length; i++) { Bounds b = _box[i]; if (Mathf.Abs(p.x - b.center.x) > b.extents.x + 0.06f || Mathf.Abs(p.z - b.center.z) > b.extents.z + 0.06f) continue; up = p.y - b.max.y; return up > -0.6f ? i : -1; }
            up = 0f; return -1;
        }

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0)
                {
                    if (_run == null) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new TypeRun(_s, System.Environment.TickCount); _air = 0f; Words(); }
                    else { int key = Under(who.transform.position, out _); if (key >= 0) Press(key); }
                }
            }
            for (int i = 0; i < _down.Length; i++) if (_down[i] > 0f) { _down[i] = Mathf.Max(0f, _down[i] - Time.deltaTime * 4f); letters[i].transform.position = _home[i] + Vector3.down * (_s.sinks * Mathf.Sin(_down[i] * Mathf.PI)); }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy || (_player.transform.position - transform.position).magnitude > _far) { Close(); return; }
            _run.Tick(Time.deltaTime); _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_run.Left)), "{0}"); if (_run.Over) { Finish(); return; }
            int on = Under(_player.transform.position, out float high); if (on < 0) { if (_player.transform.position.y > _box[0].max.y + _s.jump) _air = _s.jump; } else if (high > _s.jump) _air = high; else if (high < 0.2f) { bool landed = _air >= _s.jump; _air = 0f; if (landed) Press(on); }
            if (_run == null) return; bool help = _run.Since > _s.helpAfter; if (light_.gameObject.activeSelf != help) light_.gameObject.SetActive(help); if (help) { Bounds b = _box[_run.Next - 'A']; light_.position = new Vector3(b.center.x, b.max.y + 0.03f, b.center.z); }
        }

        private void Press(int key)
        {
            _down[key] = 1f; _voice.Play(_s.key); TypeRun.Event what = _run.Press((char)('A' + key)); light_.gameObject.SetActive(false);
            if (what == TypeRun.Event.Wrong) _voice.Play(_s.wrong); else if (what == TypeRun.Event.Word) _voice.Play(_s.word); if (what == TypeRun.Event.Done) Finish(); else if (what != TypeRun.Event.Wrong) Words();
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Words[_run.Word], _run.Next), string.Format(_s.keys, _run.Word + 1, _run.Words.Length));

        private void Finish()
        {
            bool won = _run.Done; int left = Mathf.Max(0, Mathf.FloorToInt(_run.Left)); _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("keyboard", _run.Word * 100 + left);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Words.Length, left) : string.Format(_s.late, _run.Word, _run.Words.Length, Mathf.RoundToInt(_s.seconds))); PlayLog.Tell("keyboard run: " + _run.Word + " words, " + left + " s left"); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); if (light_ != null) light_.gameObject.SetActive(false); }
    }
}
