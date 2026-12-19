using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A dance mat (D-0459), for the toy: E starts the track; be on the pad whose ring is full, on the beat. Nothing is taken
    /// over. The rules are <see cref="DanceRun"/>; the clock is the track itself. Numbers, words, sounds:
    /// Resources/DanceSettings. Lander: Shift Jam > Mini Games > Land Dance Mat (D-0459).
    /// </summary>
    public sealed class DanceGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("Grows on each pad, row by row; full size in the scene.")] private Transform[] rings = new Transform[0];
        [SerializeField, Tooltip("Lit on a pad that was stepped on in time.")] private GameObject[] lights = new GameObject[0];
        [SerializeField] private float side = 2.6f;

        private DanceSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private DanceRun _run;
        private AudioSource _music;
        private Vector3 _full;
        private float _time;
        private float[] _lit;

        private bool Playable => _s.on && _s.music.clip != null && rings.Length == DanceRun.Across * DanceRun.Across && lights.Length == rings.Length && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = DanceSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _lit = new float[lights.Length]; if (rings.Length > 0) _full = rings[0].localScale;
            _music = new GameObject("Dance music").AddComponent<AudioSource>(); _music.transform.SetParent(transform, false); _music.playOnAwake = false; _music.spatialBlend = 0f; _music.dopplerLevel = 0f; Show();
        }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new DanceRun(_s, System.Environment.TickCount); _time = 0f; _music.clip = _s.music.clip; _music.volume = _s.music.volume; _music.Play(); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = transform.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > side * 4f) { Close(); return; }
            // smooth between the track's own steps, and back to it whenever the two drift apart (a pause, a slow frame)
            _time += Time.deltaTime; if (_music.isPlaying && Mathf.Abs(_music.time - _time) > 0.05f) _time = _music.time;
            CourseAudio.Duck(_s.houseMusic, 0.5f);
            int got = _run.Tick(_time, p.y < 0.6f ? SinkGame.Cell(p.x, p.z, DanceRun.Across, side) : -1);
            if (got != 0) { if (got > 0) _lit[_run.Steps[_run.Done - 1].Pad] = 0.35f; _voice.Play(got > 0 ? _s.hit : _s.miss); Words(); }
            Show(); if (_run.Over) Finish();
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Hits, _run.Done), _s.keys);

        private void Show()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                float full = _run != null ? _run.Ring(i, _time) : 0f; if (rings[i].gameObject.activeSelf != full > 0f) rings[i].gameObject.SetActive(full > 0f); if (full > 0f) rings[i].localScale = new Vector3(_full.x * full, _full.y, _full.z * full);
                _lit[i] = _run != null ? Mathf.Max(0f, _lit[i] - Time.deltaTime) : 0f; if (lights[i].activeSelf != _lit[i] > 0f) lights[i].SetActive(_lit[i] > 0f);
            }
        }

        private void Finish()
        {
            int all = _run.Steps.Count; bool star = _run.Hits >= _run.Needed; MiniGameScores.Keep("dance", _run.Hits); _voice.Play(star ? _s.win : _s.miss); if (star) Objectives.AwardStar(_s.star);
            Toasts.ShowFor(_player, Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Hits, all, MiniGameScores.Best("dance")) : string.Format(_s.starHint, _run.Hits, all, _run.Needed));
            PlayLog.Tell("dance mat: " + _run.Hits + " of " + all); Close();
        }
        private void Close() { if (_run != null) CourseAudio.Duck(1f, 0f); _run = null; _player = null; _hud.Hide(); if (_music != null) _music.Stop(); if (_lit != null && rings.Length > 0 && rings[0] != null) Show(); }
    }
}
