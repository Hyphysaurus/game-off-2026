using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The penalty shootout (D-0448), at either size: aim, hold for strength, shoot past a keeper who walks his line and dives
    /// after the ball; he gets quicker with every goal. The rules are <see cref="KickRun"/>. Numbers, words, sounds:
    /// Resources/KickSettings. Lander: Shift Jam > Mini Games > Land Penalty Kicks (D-0448).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class KickGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the goal's line on the ground; z points out of the field.")] private Transform goal;
        [SerializeField] private Transform ball;
        [SerializeField, Tooltip("His feet are at his pivot.")] private Transform keeper;
        [SerializeField, Tooltip("Where the shot is aimed, on the goal's plane.")] private Transform mark;
        [SerializeField, Tooltip("The strength: its height at full is its size in the scene.")] private Transform strength;

        private KickSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private KickRun _run;
        private Interactor _asked;
        private Vector3 _spot;
        private Quaternion _ballTurn;
        private float _tall;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = KickSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _spot = ball.position; _ballTurn = ball.rotation; _tall = strength.localScale.y; Tidy();
        }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin();
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_run.Now == KickRun.Phase.Over) { if (k.Confirm) Begin(); return; }
            KickRun.Phase was = _run.Now;
            if (!k.ConfirmHeld) _ready = true;   // the press that began the game does not kick
            if (_run.Tick(Time.deltaTime, k.Stick, k.ConfirmHeld && _ready)) Decided();
            if (was == KickRun.Phase.Aim && _run.Now == KickRun.Phase.Flight) _voice.At(ball).Play(_s.kick, 0.5f + 0.5f * _run.Strength);
            if (was == KickRun.Phase.After && _run.Now == KickRun.Phase.Over) { Finish(); return; }
            Show();
        }

        private bool _ready;
        private void Begin() { _ready = false; _run = new KickRun(_s, System.Environment.TickCount); Title(); Show(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Goals, _run.Missed, _s.misses), _s.keys);

        private void Decided()
        {
            _voice.At(ball).Judge(_run.Last == KickRun.End.Goal, _s.goalSound, _s.miss);
            if (_run.Goals >= _s.starGoals) Objectives.AwardStar(_s.star);   // at once: whoever leaves now keeps it
            if (session.User != null) Toasts.ShowFor(session.User, _run.Last == KickRun.End.Goal ? _s.scored : _run.Last == KickRun.End.Saved ? _s.saved : _s.wide);
            Title();
        }

        private Vector3 OnGoal(Vector2 p) => goal.TransformPoint(new Vector3(p.x, p.y, 0f));

        private void Show()
        {
            bool aiming = _run.Now == KickRun.Phase.Aim;
            mark.gameObject.SetActive(aiming); strength.gameObject.SetActive(aiming && _run.Pulling);
            if (aiming) { mark.position = OnGoal(_run.Aim) - goal.forward * 0.4f; Vector3 size = strength.localScale; size.y = Mathf.Max(0.02f, _tall * _run.Strength); strength.localScale = size; }
            keeper.position = goal.TransformPoint(new Vector3(_run.Keeper, Mathf.Abs(_run.Stretch) * 0.8f, -1f)); keeper.rotation = goal.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(0f, 0f, _run.Stretch * 62f);
            if (aiming) { ball.SetPositionAndRotation(_spot, _ballTurn); return; }
            Vector3 to = OnGoal(_run.Target); float way = _run.Way, past = Mathf.Max(0f, way - 1f);
            Vector3 at = Vector3.LerpUnclamped(_spot, to, Mathf.Min(way, 1f));
            if (_run.Last == KickRun.End.Saved) at = OnGoal(new Vector2(_run.Target.x, Mathf.Max(_s.ball, _run.Target.y))) - goal.forward * 2.2f;
            else if (past > 0f)
            {
                // in the net it drops, beside the goal it flies on
                float deep = _run.Last == KickRun.End.Goal ? Mathf.Min(3.4f, past * 30f) : past * 34f, fall = past * past * 14f;
                at = to + goal.forward * deep; at.y = Mathf.Max(goal.position.y + _s.ball, at.y - fall);
            }
            ball.position = at; if (_run.Now == KickRun.Phase.Flight) ball.Rotate(goal.right, 720f * Time.deltaTime, Space.World);
        }

        private void Finish()
        {
            _voice.Good(_s.done); MiniGameScores.Keep("kicks", _run.Goals); mark.gameObject.SetActive(false); strength.gameObject.SetActive(false);
            string words = Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Goals, MiniGameScores.Best("kicks")) : string.Format(_s.starHint, _run.Goals, _s.starGoals);
            if (session.User != null) Toasts.ShowFor(session.User, words);
            _hud.Show(string.Format(_s.title, _run.Goals, _run.Missed, _s.misses), _s.againKeys);
            PlayLog.Tell("penalty kicks: " + _run.Goals + " goals");
        }

        private void Tidy()
        {
            if (mark != null) mark.gameObject.SetActive(false); if (strength != null) strength.gameObject.SetActive(false);
            if (ball != null) ball.SetPositionAndRotation(_spot, _ballTurn);
            if (keeper != null && goal != null) keeper.SetPositionAndRotation(goal.TransformPoint(Vector3.back), goal.rotation * Quaternion.Euler(0f, 180f, 0f));
        }
        private void Stop() { if (_run != null && _run.Goals > 0) MiniGameScores.Keep("kicks", _run.Goals); _hud.Hide(); _run = null; if (_s != null) Tidy(); }
    }
}
