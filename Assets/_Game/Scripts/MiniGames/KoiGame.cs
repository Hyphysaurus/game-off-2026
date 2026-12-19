using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Fishing in the garden's pond (D-0450), at either size: lay the float near a koi, strike when it goes under, and pull it in
    /// without breaking the line; it goes back in the water. The koi swim there all the time. The rules are
    /// <see cref="KoiRun"/>. Numbers, words, sounds: Resources/KoiSettings. Lander: Shift Jam > Mini Games > Land Koi Pond (D-0450).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class KoiGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the fished water, on its surface; z points away from the shore.")] private Transform middle;
        [SerializeField, Tooltip("Their noses are at their +z.")] private Transform[] koi = new Transform[0];
        [SerializeField] private Transform bob;
        [SerializeField, Tooltip("Over the float while a koi bites.")] private Transform mark;
        [SerializeField, Tooltip("The end of the rod.")] private Transform tip;
        [SerializeField, Tooltip("The line, one unit long along its z.")] private Transform line;
        [SerializeField, Tooltip("The strain on the line: its height at full is its size in the scene.")] private Transform strain;
        [SerializeField, Tooltip("The strain's post, shown while a koi is on the line.")] private GameObject gauge;
        [SerializeField, Tooltip("How deep they swim.")] private float deep = 0.7f;

        private KoiSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private KoiRun _run;
        private Interactor _asked;
        private KoiRun.Phase _was;
        private bool _pulled, _playing;
        private float _tall;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = KoiSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _tall = strain.localScale.y; _run = new KoiRun(_s, koi.Length, 1); Gear(false); }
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
            // nobody fishing: they only swim (the float is kept moving, so none comes to it)
            if (!session.Active || !_playing) { _run.Tick(Time.deltaTime, Vector2.right * 0.2f, false, false); Swim(); return; }
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_run.Now == KoiRun.Phase.Over) { if (k.Confirm) Begin(); return; }
            float nibble = _run.SinceNibble; KoiRun.Word last = _run.Last; KoiRun.Phase before = _run.Now;
            _run.Tick(Time.deltaTime, k.Stick, k.Confirm, k.ConfirmHeld);
            if (_run.SinceNibble < nibble) _voice.Play(_s.dip);
            if (before == KoiRun.Phase.Nibble && _run.Now == KoiRun.Phase.Float) { _voice.Play(_s.dip); Tell(_s.scared); }
            if (_run.Now != _was || _run.Pulling != _pulled) Changed();
            Swim(); Show();
        }

        private void Begin() { _run = new KoiRun(_s, koi.Length, System.Environment.TickCount); _playing = true; _was = KoiRun.Phase.Over; Gear(true); Changed(); Show(); }
        private void Tell(string words) { if (session.User != null) Toasts.ShowFor(session.User, words); }

        private void Changed()
        {
            KoiRun.Phase from = _was; _was = _run.Now; _pulled = _run.Pulling;
            if (_was == KoiRun.Phase.Over) { Finish(); return; }
            if (_was == KoiRun.Phase.Bite) _voice.Wet(bob).Play(_s.under);
            if (_was == KoiRun.Phase.Shown && from != _was)
            {
                bool got = _run.Last == KoiRun.Word.Landed; _voice.Judge(got, _s.land, _s.lose); if (got) _voice.Wet(bob).Play(_s.under);
                if (_run.Landed >= _s.starKoi) Objectives.AwardStar(_s.star);   // at once: whoever leaves now keeps it
                Tell(got ? _s.landed : _run.Last == KoiRun.Word.Missed ? _s.missed : _run.Last == KoiRun.Word.Broke ? _s.broke : _s.off);
            }
            string keys = _was == KoiRun.Phase.Nibble ? _s.nibble : _was == KoiRun.Phase.Bite ? _s.bite : _was == KoiRun.Phase.Reel ? (_pulled ? _s.letGo : _s.hold) : _s.wait;
            _hud.Show(string.Format(_s.title, _run.Landed, _run.Lost, _s.lost), keys);
        }

        private Vector3 On(Vector2 p, float up) => middle.TransformPoint(new Vector3(p.x, up, p.y));

        private void Swim()
        {
            for (int i = 0; i < koi.Length; i++)
            {
                KoiRun.Koi f = _run.Fish[i]; bool hooked = i == _run.On && _run.Now == KoiRun.Phase.Reel, shown = i == _run.On && _run.Now == KoiRun.Phase.Shown && _run.Last == KoiRun.Word.Landed;
                float wag = Mathf.Sin(Time.time * (hooked ? 22f : 6f) + i * 2f) * (hooked && _run.Pulling ? 30f : 8f);
                koi[i].SetPositionAndRotation(On(f.At, shown ? 2.6f : hooked ? -0.2f : -deep), middle.rotation * (shown ? Quaternion.Euler(-75f, wag, 0f) : Quaternion.Euler(0f, (hooked ? 180f : f.Way) + wag, 0f)));
            }
        }

        private void Show()
        {
            bool bite = _run.Now == KoiRun.Phase.Bite, reel = _run.Now == KoiRun.Phase.Reel, shown = _run.Now == KoiRun.Phase.Shown;
            float dip = bite ? -0.9f : _run.SinceNibble < 0.25f ? -0.35f * Mathf.Sin(_run.SinceNibble / 0.25f * Mathf.PI) : Mathf.Sin(Time.time * 2f) * 0.06f;
            bob.position = On(_run.Float, shown && _run.Last == KoiRun.Word.Landed ? 3.8f : dip);
            mark.gameObject.SetActive(bite); if (bite) mark.position = On(_run.Float, 2.6f + Mathf.PingPong(Time.time * 4f, 0.6f));
            gauge.SetActive(reel); Vector3 size = strain.localScale; size.y = Mathf.Max(0.02f, _tall * Mathf.Clamp01(_run.Strain)); strain.localScale = size;
            Vector3 way = bob.position - tip.position; line.SetPositionAndRotation(tip.position, Quaternion.LookRotation(way)); line.localScale = new Vector3(1f, 1f, way.magnitude);
        }

        private void Finish()
        {
            _voice.Good(_s.done); MiniGameScores.Keep("koi", _run.Landed); Gear(false);
            Tell(Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Landed, MiniGameScores.Best("koi")) : string.Format(_s.starHint, _run.Landed, _s.starKoi));
            _hud.Show(string.Format(_s.title, _run.Landed, _run.Lost, _s.lost), _s.againKeys);
            PlayLog.Tell("koi pond: " + _run.Landed + " landed");
        }

        private void Gear(bool on) { if (bob != null) bob.gameObject.SetActive(on); if (line != null) line.gameObject.SetActive(on); if (!on) { if (mark != null) mark.gameObject.SetActive(false); if (gauge != null) gauge.SetActive(false); } }
        private void Stop()
        {
            if (_playing && _run != null) { if (_run.Landed > 0) MiniGameScores.Keep("koi", _run.Landed); _run = new KoiRun(_s, koi.Length, System.Environment.TickCount); }
            _playing = false; _hud.Hide(); Gear(false);
        }
    }
}
