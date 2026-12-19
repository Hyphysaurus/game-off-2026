using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Darts (D-0462), at either size: the hand sways, holding steadies it for a moment, letting go throws. The rules are
    /// <see cref="DartsRun"/>. Numbers, words, sounds: Resources/DartsSettings.
    /// Lander: Shift Jam > Mini Games > Land Darts (D-0462).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class DartsGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The board's middle; darts fly along its +z.")] private Transform board;
        [SerializeField, Tooltip("One for each throw, point forwards.")] private Transform[] darts = new Transform[0];
        [SerializeField, Tooltip("Where a dart would go.")] private Transform mark;
        [SerializeField] private float radius = 5f;

        private DartsSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked;
        private DartsRun _run;
        private Vector3 _markSize;

        private bool Playable => _s.on && darts.Length >= _s.darts && (!NetSession.InParty || _s.online);

        private void Awake() { _s = DartsSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _markSize = mark.localScale; Tidy(); }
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
            if (_run.Over) { if (k.Confirm) Begin(); return; }
            int what = _run.Tick(Time.deltaTime, k.Stick, k.ConfirmHeld);
            if (what == 1) { _voice.Play(_s.thrown); Title(); } else if (what == 2) Landed();
            Show();
        }
        private void Begin() { Tidy(); _run = new DartsRun(_s, System.Environment.TickCount); Title(); Show(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Points, _s.darts - _run.Thrown), _run.Over ? _s.againKeys : _s.keys);
        private Vector3 On(Vector2 p) => board.TransformPoint(new Vector3(p.x, p.y, 0f) * radius);

        private void Landed()
        {
            if (_run.Worth >= _s.rings[0].points) _voice.At(mark).Good(_s.bull); else _voice.At(mark).Play(_s.stuck); Title(); if (_run.Points >= _s.starPoints) Objectives.AwardStar(_s.star);   // at once: whoever leaves now keeps it
            string words = _run.Worth > 0 ? string.Format(_s.hit, _run.Worth) : _s.missed;
            if (_run.Over) { _voice.Good(_s.done); MiniGameScores.Keep("darts", _run.Points); words = Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Points, MiniGameScores.Best("darts")) : string.Format(_s.starHint, _run.Points, _s.starPoints); PlayLog.Tell("darts: " + _run.Points + " points"); }
            if (session.User != null) Toasts.ShowFor(session.User, words);
        }

        private void Show()
        {
            bool aiming = !_run.Flying && !_run.Over; if (mark.gameObject.activeSelf != aiming) mark.gameObject.SetActive(aiming); if (aiming) { mark.position = On(_run.Hand) - board.forward * 0.5f; mark.localScale = _markSize * (_run.Held > 0f ? 0.7f : 1f); }
            if (_run.Thrown == 0) return;
            Transform d = darts[_run.Thrown - 1]; if (!d.gameObject.activeSelf) d.gameObject.SetActive(true); float way = _run.Way;
            Vector3 from = view.position + view.forward * 4f - view.up * 1.6f, to = On(_run.Target); if (_run.Worth == 0) to += board.forward * 5f;
            d.position = Vector3.Lerp(from, to, way) + Vector3.up * (Mathf.Sin(way * Mathf.PI) * 0.8f); d.rotation = Quaternion.LookRotation(way < 1f ? (to - from).normalized : board.forward);
            if (way >= 1f && _run.Worth == 0) d.gameObject.SetActive(false);
        }

        private void Tidy() { foreach (Transform d in darts) if (d != null) d.gameObject.SetActive(false); if (mark != null) mark.gameObject.SetActive(false); }
        private void Stop() { if (_run != null && _run.Points > 0) MiniGameScores.Keep("darts", _run.Points); _hud.Hide(); _run = null; Tidy(); }
    }
}
