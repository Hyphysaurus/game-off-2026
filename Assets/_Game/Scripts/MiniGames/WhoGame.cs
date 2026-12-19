using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Who is it? (D-0487), at either size: ask about hats, glasses, moustaches and colours, then name the person. The rules are
    /// <see cref="WhoRun"/>. Numbers, words, sounds: Resources/WhoSettings. Lander: Shift Jam > Mini Games > Land Who Is It (D-0487).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class WhoGame : MonoBehaviour, IInteractable
    {
        public const int Wide = 6;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view, cursor;
        [SerializeField, Tooltip("The front row first. Each holds its six looks as children, in WhoRun's order: the three colours, hat, glasses, moustache.")] private Transform[] people = new Transform[0];
        [SerializeField, Tooltip("What can be asked about, in the same order.")] private Transform[] things = new Transform[0];

        private WhoSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private WhoRun _run;
        private Interactor _asked;
        private int _x, _row;   // row 0 the things, 1 and 2 the people
        private float _pause;
        private bool _told;
        private string _said = "";

        private bool Playable => _s.on && people.Length == WhoRun.People && things.Length == WhoRun.Things && (!NetSession.InParty || _s.online);

        private void Awake() { _s = WhoSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); _run = new WhoRun(_s, 1); if (people.Length == WhoRun.People) { Dress(); Fall(1f); } }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private Transform Under => _row == 0 ? things[_x] : people[(_row - 1) * Wide + _x];

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { Begin(); cursor.gameObject.SetActive(true); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); }
            }
            if (!session.Active) return; Fall(1f - Mathf.Exp(-9f * Time.deltaTime));
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            if (_pause > 0f) { if ((_pause -= Time.deltaTime) > 0f) return; Dress(); _said = ""; Title(); }
            int x = Mathf.Clamp(_x + k.Step.x, 0, Wide - 1), row = Mathf.Clamp(_row + k.Step.y, 0, 2); bool on = false; if (k.HasPointer && (k.PointerMoved || k.Click)) on = Pointed(k.Pointer, ref x, ref row);
            if (x != _x || row != _row) { _x = x; _row = row; _said = ""; Title(); } cursor.position = Under.position; if (!k.Confirm && !(k.Click && on)) return;
            if (_row == 0) { _voice.Play(_s.ask); _said = string.Format(_run.Ask(_x) ? _s.yes : _s.no, _s.questions[_x]); if (_run.Over) Finish(); else Title(); return; }
            int person = (_row - 1) * Wide + _x; if (!_run.In[person]) { _voice.At(cursor).Bad(_s.wrong); return; }
            if (_run.Name(person)) { _voice.Play(_s.hit); _said = _s.found; if (_run.Over) { Finish(); return; } _pause = 0.9f; Title(); } else { _voice.At(cursor).Bad(_s.wrong); _said = _s.notIt; if (_run.Over) Finish(); else Title(); }
        }

        /// <summary>The thing or person nearest to the pointer on the screen.</summary>
        private bool Pointed(Vector2 pixels, ref int x, ref int row)
        {
            float best = 0.004f; bool hit = false; Camera c = session.View; float high = c.pixelHeight;
            for (int r = 0; r < 3; r++) for (int i = 0; i < Wide; i++) { Vector3 p = c.WorldToScreenPoint((r == 0 ? things[i] : people[(r - 1) * Wide + i]).position + Vector3.up * (r == 0 ? 0.5f : 1.4f)); float d = (new Vector2(p.x, p.y) - pixels).sqrMagnitude / (high * high); if (d < best) { best = d; x = i; row = r; hit = true; } }
            return hit;
        }

        private void Begin() { _run = new WhoRun(_s, System.Environment.TickCount); _told = false; _said = ""; _pause = 0f; _x = 0; _row = 0; Dress(); Title(); }
        private void Dress() { for (int i = 0; i < people.Length; i++) for (int t = 0; t < WhoRun.Things; t++) { GameObject g = people[i].GetChild(t).gameObject; bool has = (_run.Has[i] >> t & 1) == 1; if (g.activeSelf != has) g.SetActive(has); } }
        /// <summary>Those it cannot be lie down.</summary>
        private void Fall(float go) { for (int i = 0; i < people.Length; i++) people[i].localRotation = Quaternion.Slerp(people[i].localRotation, Quaternion.Euler(_pause > 0f || _run.In[i] ? 0f : 86f, 180f, 0f), go); }
        private void Title() => _hud.Show(string.Format(_s.title, _said.Length > 0 ? _said : _row == 0 ? _s.questions[_x] : _s.person) + string.Format(_s.count, Mathf.Min(_run.Found + 1, _s.people), _s.people, _run.Turns), _s.keys);

        private void Finish()
        {
            _told = true; bool won = _run.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("who", _run.Found * 10 + (won ? _run.Turns : 0));
            _hud.Show(won ? string.Format(_s.won, _run.Found, _run.Turns) : string.Format(_s.lost, _run.Found, _s.people), _s.againKeys); PlayLog.Tell("who is it: " + _run.Found + " found, " + _run.Turns + " turns left");
        }
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); _told = false; }
    }
}
