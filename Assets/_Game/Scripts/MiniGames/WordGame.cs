using Playtest;
using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Guess the word (D-0499), at either size: letters on blocks, every wrong one takes a block off the tower. The rules are
    /// <see cref="WordRun"/>. Words, numbers, sounds: Resources/WordSettings. Lander: Shift Jam > Mini Games > Land Guess The Word
    /// (D-0499).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class WordGame : MonoBehaviour, IInteractable
    {
        public const int Across = 13;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The word's blocks, left to right, each with its letter.")] private TextMeshPro[] word = new TextMeshPro[0];
        [SerializeField, Tooltip("A to Z, thirteen in a row.")] private TextMeshPro[] letters = new TextMeshPro[0];
        [SerializeField, Tooltip("From the top down: each wrong letter takes one.")] private GameObject[] tower = new GameObject[0];
        [SerializeField] private Transform pointer;
        [SerializeField] private float wide = 1.35f;
        [SerializeField] private Color fresh = Color.white, hit = new Color(0.45f, 0.95f, 0.5f), miss = new Color(1f, 1f, 1f, 0.18f);

        private WordSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private WordRun _run;
        private Interactor _asked;
        private int _at;
        private bool _told;

        private bool Playable => _s.on && word.Length == WordRun.Longest && letters.Length == WordRun.Letters && (!NetSession.InParty || _s.online);

        private void Awake() { _s = WordSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(pointer); pointer.gameObject.SetActive(false); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin(); }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            if (_run.Tick(Time.deltaTime)) { if (_run.Over) { Finish(); return; } Show(); Title(); } if (_run.Now != WordRun.Phase.Guess) return;
            int x = _at % Across, y = _at / Across; if (k.Step.x != 0) x = (x + k.Step.x + Across) % Across; if (k.Step.y != 0) y = k.Step.y > 0 ? 0 : 1; _at = y * Across + x; pointer.position = letters[_at].transform.position; if (!k.Confirm) return;
            int what = _run.Try(_at); if (what == 0) return; { MiniGameVoice v = _voice.At(letters[_at].transform); if (what < 0) v.Bad(_s.bad); else v.Good(_run.Now == WordRun.Phase.Tell ? _s.done : _s.good); } Show(); if (_run.Over) Finish(); else Title();
        }

        private void Begin() { _run = new WordRun(_s, System.Environment.TickCount); _told = false; _at = 0; pointer.gameObject.SetActive(true); Show(); Title(); }
        private void Title() => _hud.Show(_run.Now == WordRun.Phase.Tell ? _s.right : string.Format(_s.title, _run.Done + 1, _s.inARow, _run.Left), _s.keys);

        private void Show()
        {
            string w = _run.Word; for (int i = 0; i < word.Length; i++)
            {
                GameObject block = word[i].transform.parent.gameObject; bool here = i < w.Length; if (block.activeSelf != here) block.SetActive(here); if (!here) continue; Vector3 p = block.transform.localPosition; p.x = (i - (w.Length - 1) * 0.5f) * wide; block.transform.localPosition = p;
                bool shown = _run.Shown(i); word[i].text = shown || _run.Now == WordRun.Phase.Lost ? w[i].ToString() : "";
            }
            for (int i = 0; i < letters.Length; i++) letters[i].color = !_run.Used[i] ? fresh : w.IndexOf((char)('A' + i)) >= 0 ? hit : miss;
            int gone = _s.wrongs - _run.Left; for (int i = 0; i < tower.Length; i++) { bool stands = i >= gone && i < _s.wrongs; if (tower[i].activeSelf != stands) tower[i].SetActive(stands); }
        }

        private void Finish()
        {
            _told = true; pointer.gameObject.SetActive(false); bool won = _run.Now == WordRun.Phase.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("word", _run.Done);
            _hud.Show(won ? string.Format(_s.won, _run.Done) : string.Format(_s.lost, _run.Word, _run.Done), _s.againKeys); PlayLog.Tell("guess the word: " + _run.Done + " words");
        }
        private void Stop() { _hud.Hide(); if (pointer != null) pointer.gameObject.SetActive(false); _told = false; }
    }
}
