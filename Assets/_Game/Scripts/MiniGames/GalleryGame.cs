using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The shooting gallery by the armory (D-0427): E at the stand starts a timed round; toy soldiers stand up behind the
    /// sandbags and on the walls, one after another and quicker and quicker, and fall when hit with whatever the player has in
    /// hand. The player keeps moving and shooting as always: nothing is taken over. Numbers, words, sounds:
    /// Resources/GallerySettings. Lander: Shift Jam > Mini Games > Land Gallery (D-0427).
    /// </summary>
    public sealed class GalleryGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField] private GalleryTarget[] targets = new GalleryTarget[0];

        private GallerySettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private float _left, _next;
        private int _hits, _last = -1;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);
        private bool Running => _player != null;

        private void Awake()
        {
            _s = GallerySettings.Load();
            _voice = new MiniGameVoice(gameObject, 0.3f);
            foreach (GalleryTarget t in targets) t.Fell += OnFell;
        }

        private void OnDisable() { if (_player != null) Close(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && !Running && who != null && who.Shifter != null && !who.Shifter.Shifting ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) Begin(who);
            }
            if (!Running) return;
            if (_player.Shifter == null || (_player.transform.position - transform.position).sqrMagnitude > _s.leaveDistance * _s.leaveDistance) { Close(); return; }
            _left -= Time.deltaTime;
            _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_left)), "{0}");
            if (_left <= 0f) { Finish(); return; }
            if (Time.time < _next) return;
            float share = 1f - _left / _s.seconds;
            _next = Time.time + _s.Gap(share);
            int at = Pick();
            if (at < 0) return;
            _last = at;
            targets[at].Stand(_s.Up(share));
            _voice.Play(_s.rise);
        }

        private void Begin(Interactor who)
        {
            WeaponHolder gun = who.GetComponentInChildren<WeaponHolder>();
            if (gun == null || gun.Current == null) { Toasts.ShowFor(who, _s.noGun, ToastKind.Refused); return; }
            _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _hits = 0; _left = _s.seconds; _next = Time.time + 1f;
            foreach (GalleryTarget t in targets) t.Lie(false);
            _voice.Play(_s.start);
            _hud.Show(string.Format(_s.title, 0), _s.keys);
        }

        /// <summary>A soldier that lies down, never the one that stood up last.</summary>
        private int Pick()
        {
            int free = 0;
            for (int i = 0; i < targets.Length; i++) if (!targets[i].Up && i != _last) free++;
            if (free == 0) return -1;
            int pick = Random.Range(0, free);
            for (int i = 0; i < targets.Length; i++) if (!targets[i].Up && i != _last && pick-- == 0) return i;
            return -1;
        }

        private void OnFell(GalleryTarget t)
        {
            if (!Running) return;
            _hits++;
            _voice.Play(_s.hit);
            _hud.Show(string.Format(_s.title, _hits), _s.keys);
            if (_hits == _s.starHits) Objectives.AwardStar(_s.star);
        }

        private void Finish()
        {
            MiniGameScores.Keep("gallery", _hits);
            Toasts.ShowFor(_player, Objectives.HasStar(_s.star) ? string.Format(_s.over, _hits, MiniGameScores.Best("gallery")) : string.Format(_s.starHint, _hits, _s.starHits));
            _voice.Play(_s.done);
            PlayLog.Tell("gallery: " + _hits + " hits");
            Close();
        }

        private void Close()
        {
            _player = null;
            _hud.Hide();
            foreach (GalleryTarget t in targets) if (t != null) t.Lie(false);
        }
    }
}
