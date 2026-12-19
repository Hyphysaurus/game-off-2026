using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The puck table (D-0435), at either size: E at the near end, first to five goals. The rules are <see cref="HockeyRun"/>;
    /// this shows them. Numbers, words, sounds: Resources/HockeySettings. Lander: Shift Jam > Mini Games > Land Hockey (D-0435).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class HockeyGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The table's middle on its top: x right, z away.")] private Transform table;
        [SerializeField] private Transform puck, mine, its;

        private HockeySettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private HockeyRun _run;
        private Interactor _asked;
        private bool _mouse, _finished;
        private Vector2 _to;
        private float _soundAt;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = HockeySettings.Load(); _voice = new MiniGameVoice(gameObject, 0.2f); _run = new HockeyRun(_s, 1); Show(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin();
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_finished) { if (k.Confirm) Begin(); return; }
            if (k.Stick.sqrMagnitude > 0.04f) _mouse = false;
            else if (k.HasPointer && k.PointerMoved) _mouse = true;
            if (_mouse && k.HasPointer)
            {
                Ray ray = session.View.ScreenPointToRay(k.Pointer);
                if (new Plane(table.up, table.position).Raycast(ray, out float far)) { Vector3 p = table.InverseTransformPoint(ray.GetPoint(far)); _to = new Vector2(p.x, p.z); }
            }
            _run.Tick(Time.deltaTime, k.Stick, _to, _mouse);
            Show();
            if (Time.time >= _soundAt && Mathf.Max(_run.Hit, _run.Wall) > 4f)
            {
                _soundAt = Time.time + 0.06f;
                if (_run.Hit >= _run.Wall) _voice.Play(_s.hit, Mathf.Clamp01(0.3f + _run.Hit / 60f)); else _voice.Play(_s.wall, Mathf.Clamp01(0.3f + _run.Wall / 60f));
            }
            if (_run.Goal != 0) { _voice.At(puck).Judge(_run.Goal > 0, _s.goal, _s.against); Title(); }
            if (_run.Over) Finish();
        }

        private void Begin() { _finished = false; _mouse = false; _run = new HockeyRun(_s, System.Environment.TickCount); Show(); Title(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.MyGoals, _run.ItsGoals), _s.keys);

        private void Show()
        {
            puck.localPosition = new Vector3(_run.Puck.x, puck.localPosition.y, _run.Puck.y);
            mine.localPosition = new Vector3(_run.Mine.x, mine.localPosition.y, _run.Mine.y);
            its.localPosition = new Vector3(_run.Its.x, its.localPosition.y, _run.Its.y);
        }

        private void Finish()
        {
            _finished = true; bool won = _run.MyGoals > _run.ItsGoals;
            _voice.End(won, _s.win, _s.lose);
            _hud.Show(string.Format(won ? _s.won : _s.lost, _run.MyGoals, _run.ItsGoals), _s.againKeys);
            if (won) Objectives.AwardStar(_s.star);
            PlayLog.Tell("puck table: " + _run.MyGoals + " to " + _run.ItsGoals);
        }

        private void Stop()
        {
            _hud.Hide(); _finished = false;
            if (puck == null || mine == null || its == null) return;
            _run = new HockeyRun(_s, 1); Show();
        }
    }
}
