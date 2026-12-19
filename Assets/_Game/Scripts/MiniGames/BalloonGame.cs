using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Balloon landing (D-0489), at either size: rise and sink into the wind that blows the right way, and land on the pads. The rules
    /// are <see cref="BalloonRun"/>. Numbers, words, sounds: Resources/BalloonSettings. Lander: Shift Jam > Mini Games > Land Balloon
    /// Landing (D-0489).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class BalloonGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField, Tooltip("The middle of the field on the ground; x along it.")] private Transform middle;
        [SerializeField] private Transform view, balloon, pad, flame;
        [SerializeField, Tooltip("The arrows that drift with the wind, the same number for every layer, the lowest first.")] private Transform[] arrows = new Transform[0];

        private BalloonSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private BalloonRun _run;
        private Interactor _asked;
        private float _burnt;
        private bool _told, _ready;

        private bool Playable => _s.on && arrows.Length >= BalloonRun.Layers && (!NetSession.InParty || _s.online);

        private void Awake() { _s = BalloonSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _run = new BalloonRun(_s, 1); Show(); Aids(false); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { Begin(); Aids(true); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); }
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (!k.ConfirmHeld) _ready = true; if (_told) { if (k.Confirm) Begin(); return; }
            int will = k.Stick.y > 0.4f || (k.ConfirmHeld && _ready) ? 1 : k.Stick.y < -0.4f ? -1 : 0; BalloonRun.Event what = _run.Tick(Time.deltaTime, will);
            if (flame.gameObject.activeSelf != will > 0) flame.gameObject.SetActive(will > 0); if (will > 0) { flame.localScale = Vector3.one * (0.85f + 0.3f * Mathf.PingPong(Time.time * 9f, 1f)); if (Time.time > _burnt) { _voice.Play(_s.fire); _burnt = Time.time + 0.32f; } }
            _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_run.Left)), "{0}"); Show(); Drift();
            if (what == BalloonRun.Event.Landed) { _voice.At(balloon).Good(_s.land); Title(); } else if (what == BalloonRun.Event.Bumped) { _voice.At(balloon).Bad(_s.bump); if (session.User != null) Toasts.ShowFor(session.User, _s.hard); } else if (_run.Over) Finish();
        }

        private void Begin() { _run = new BalloonRun(_s, System.Environment.TickCount); _told = false; _ready = false; Show(); Title(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Landings, _s.landings), _s.keys);
        private void Show() { balloon.position = middle.TransformPoint(new Vector3(_run.At.x, _run.At.y, 0f)); balloon.localRotation = Quaternion.Euler(0f, 0f, -_run.Wind(_run.At.y) * 1.5f); Vector3 p = pad.localPosition; p.x = _run.Pad; pad.localPosition = p; }
        /// <summary>They go as fast as the wind does, round and round.</summary>
        private void Drift()
        {
            int each = arrows.Length / BalloonRun.Layers; for (int i = 0; i < arrows.Length; i++)
            {
                int layer = i / each; float wind = _run.Winds[layer]; Vector3 p = arrows[i].localPosition; p.x = Mathf.Repeat(p.x + wind * Time.deltaTime + BalloonRun.Half, BalloonRun.Half * 2f) - BalloonRun.Half; arrows[i].localPosition = p; arrows[i].localRotation = Quaternion.Euler(0f, wind > 0f ? 0f : 180f, 0f); arrows[i].localScale = new Vector3(0.5f + Mathf.Abs(wind) * 0.35f, 1f, 1f);
            }
        }
        private void Aids(bool on) { foreach (Transform a in arrows) if (a != null) a.gameObject.SetActive(on); if (flame != null) flame.gameObject.SetActive(false); }

        private void Finish()
        {
            _told = true; flame.gameObject.SetActive(false); bool won = _run.Won; int left = Mathf.Max(0, Mathf.FloorToInt(_run.Left)); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("balloon", _run.Landings * 100 + left);
            _hud.Show(won ? string.Format(_s.won, _run.Landings, left) : string.Format(_s.late, _run.Landings, _s.landings), _s.againKeys); PlayLog.Tell("balloon: " + _run.Landings + " landings, " + left + " s left");
        }
        private void Stop() { _hud.Hide(); Aids(false); _told = false; }
    }
}
