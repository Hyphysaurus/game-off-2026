using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A cannon against forts of loose blocks (D-0453), at either size: aim, fire, and tip every soldier over with the shots there
    /// are. Real physics, only while it is played. Numbers, words, sounds: Resources/SiegeSettings.
    /// Lander: Shift Jam > Mini Games > Land Cannon Forts (D-0453).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class SiegeGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Turns with the aim; fires along its z.")] private Transform barrel;
        [SerializeField] private Transform muzzle;
        [SerializeField, Tooltip("One for each shot.")] private Rigidbody[] balls = new Rigidbody[0];
        [SerializeField] private SiegeFort[] forts = new SiegeFort[0];
        [SerializeField] private Transform[] dots = new Transform[0];

        private SiegeSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked;
        private Quaternion _rest;
        private float _yaw, _up, _since, _between;
        private int _fort, _shots, _standing;
        private bool _flying, _over, _playing;

        private bool Playable => _s.on && forts.Length > 0 && balls.Length >= _s.balls && (!NetSession.InParty || _s.online);

        private void Awake() { _s = SiegeSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _rest = barrel.localRotation; Tidy(); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { _yaw = 0f; _up = 10f; Begin(0); }
            }
            if (!session.Active || !_playing) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_between > 0f) { if ((_between -= Time.deltaTime) <= 0f) Begin(_fort + 1); return; }
            if (_over) { if (k.Confirm) Begin(_fort); return; }
            _yaw = Mathf.Clamp(_yaw + k.Stick.x * _s.aimSpeed * Time.deltaTime, -_s.widest, _s.widest); _up = Mathf.Clamp(_up + k.Stick.y * _s.aimSpeed * Time.deltaTime, _s.up.x, _s.up.y);
            barrel.localRotation = _rest * Quaternion.Euler(-_up, _yaw, 0f);
            Dots(!_flying);
            if (!_flying) { if (k.Confirm) Fire(); return; }
            _since += Time.deltaTime; int standing = forts[_fort].Standing(_s);
            if (standing < _standing) { _standing = standing; _voice.Good(_s.down); Title(); }
            if (standing > 0 && (_since < 1f || (_since < _s.wait && !forts[_fort].Still()))) return;
            if (standing > 0 && _shots < _s.balls) { _flying = false; return; }
            if (standing == 0 && _since < 1.2f) return;
            Decide(standing);
        }

        private void Begin(int fort)
        {
            _playing = true; _fort = fort; _shots = 0; _flying = _over = false; _between = 0f;
            for (int i = 0; i < forts.Length; i++) { forts[i].gameObject.SetActive(i == fort); if (i == fort) forts[i].Build(true); }
            foreach (Rigidbody b in balls) b.gameObject.SetActive(false);
            _standing = forts[fort].Soldiers; Title();
        }
        private void Title() => _hud.Show(string.Format(_s.title, _fort + 1, forts.Length, _standing, _s.balls - _shots), _s.keys);

        private void Fire()
        {
            Rigidbody b = balls[_shots++]; b.gameObject.SetActive(true); b.transform.position = b.position = muzzle.position; b.isKinematic = false; b.mass = _s.weight;
            b.angularVelocity = Vector3.zero; b.linearVelocity = muzzle.forward * _s.speed; _flying = true; _since = 0f; _voice.At(barrel).Play(_s.fire); Title();
            Invoke(nameof(Knock), Vector3.Distance(muzzle.position, forts[_fort].transform.position) / _s.speed);
        }
        private void Knock() { if (_playing) _voice.Play(_s.knock); }

        private void Decide(int standing)
        {
            _flying = false; Dots(false); bool last = _fort == forts.Length - 1;
            if (standing == 0)
            {
                MiniGameScores.Keep("siege", _fort + 1); _voice.End(true, _s.win, _s.win); if (last) Objectives.AwardStar(_s.star); else _between = 1.8f;
                Tell(last ? _s.all : string.Format(_s.fell, _fort + 1));
            }
            else { _voice.End(false, _s.lose, _s.lose); Tell(string.Format(_s.failed, standing, forts.Length)); }
            PlayLog.Tell("cannon forts: fort " + (_fort + 1) + (standing == 0 ? " fell with " + _shots + " shots" : ", " + standing + " left standing"));
            if (_between > 0f) return;
            _over = true; if (standing == 0) _fort = 0;   // all done: again from the first
            _hud.Show(string.Format(_s.title, _fort + 1, forts.Length, standing, _s.balls - _shots), _s.againKeys);
        }
        private void Tell(string words) { if (session.User != null) Toasts.ShowFor(session.User, words); }

        private void Dots(bool on)
        {
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i].gameObject.activeSelf != on) dots[i].gameObject.SetActive(on); if (!on) continue;
                float t = _s.dotSeconds * (i + 1f) / dots.Length; dots[i].position = muzzle.position + muzzle.forward * (_s.speed * t) + Physics.gravity * (0.5f * t * t);
            }
        }

        private void Tidy()
        {
            foreach (Rigidbody b in balls) if (b != null) b.gameObject.SetActive(false);
            for (int i = 0; i < forts.Length; i++) if (forts[i] != null) { forts[i].Build(false); forts[i].gameObject.SetActive(i == 0); }
            foreach (Transform d in dots) if (d != null) d.gameObject.SetActive(false);
        }
        private void Stop() { CancelInvoke(); _hud.Hide(); if (_playing) Tidy(); _playing = false; _between = 0f; }
    }
}
