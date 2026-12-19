using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Musical chairs (D-0496), for the toy, on foot: wait behind the line, run to a free chair when the music stops. Nothing is taken
    /// over. The rules are <see cref="ChairsRun"/>. Numbers, words, sounds: Resources/ChairsSettings. Lander: Shift Jam > Mini Games
    /// > Land Musical Chairs (D-0496).
    /// </summary>
    public sealed class ChairsGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The ring's middle on the ground.")] private Transform middle;
        [SerializeField] private Transform[] chairs = new Transform[0], others = new Transform[0];
        [SerializeField, Tooltip("Under each chair, in its order.")] private Renderer[] marks = new Renderer[0];
        [SerializeField] private Material free, taken;
        [SerializeField, Tooltip("How high the others' feet are when they sit.")] private float seat = 0.75f;

        private ChairsSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private AudioSource _music;
        private ChairsRun _run;
        private Interactor _asked, _player;
        private ChairsRun.Phase _was;
        private Vector2[] _before;
        private bool _early;

        private bool Playable => _s.on && chairs.Length == ChairsRun.Others && others.Length == ChairsRun.Others && marks.Length == chairs.Length && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = ChairsSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _before = new Vector2[others.Length];
            _music = new GameObject("Chairs music").AddComponent<AudioSource>(); _music.transform.SetParent(transform, false); _music.playOnAwake = false; _music.loop = true; _music.spatialBlend = 0f; _music.clip = _s.music.clip; _music.volume = _s.music.volume; if (Playable) Rest();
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
                if (PromptFor(who).Length > 0 && who.TryGetComponent(out PlayerMotor motor))
                {
                    _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new ChairsRun(_s, System.Environment.TickCount); _was = ChairsRun.Phase.Rest; _early = false;
                    float a = Mathf.PI * 1.25f; motor.Warp(middle.TransformPoint(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * ChairsRun.Walk + Vector3.up * 0.15f), Quaternion.LookRotation(middle.TransformDirection(-Mathf.Sin(a), 0f, -Mathf.Cos(a))));
                }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > 22f || Mathf.Abs(p.y) > 20f) { Close(); return; }
            CourseAudio.Duck(_s.houseMusic, 0.5f); _run.Tick(Time.deltaTime, new Vector2(p.x, p.z)); if (_run.Sat) _voice.Play(_s.sit);
            bool early = _run.Now == ChairsRun.Phase.Music && new Vector2(p.x, p.z).magnitude < ChairsRun.Line, sat = _run.Now != ChairsRun.Phase.Music && _run.Mine >= 0;
            if (_run.Now != _was || early != _early || (_run.Sat && sat)) { if (_run.Now != _was) Changed(); _was = _run.Now; _early = early; if (_run.Over) { Finish(); return; } _hud.Show(string.Format(_s.title, _run.Round + 1, ChairsRun.Others), sat ? _s.seated : _run.Now == ChairsRun.Phase.Rush ? _s.run : early ? _s.early : _s.walk); }
            Show();
        }

        private void Changed() { if (_run.Now == ChairsRun.Phase.Music) { if (_music.clip == null) return; if (_music.time > 0f) _music.UnPause(); if (!_music.isPlaying) _music.Play(); } else _music.Pause(); }

        private void Show()
        {
            for (int c = 0; c < chairs.Length; c++)
            {
                bool here = c < _run.Chairs; if (chairs[c].gameObject.activeSelf != here) chairs[c].gameObject.SetActive(here); if (!here) continue; Vector2 at = ChairsRun.Chair(c, _run.Chairs); Set(chairs[c], at, 0f, at == Vector2.zero ? Vector2.down : at);
                Material m = _run.Now != ChairsRun.Phase.Music && _run.Taken(c) ? taken : free; if (marks[c].sharedMaterial != m) marks[c].sharedMaterial = m;
            }
            for (int i = 0; i < others.Length; i++)
            {
                if (others[i].gameObject.activeSelf != _run.In[i]) others[i].gameObject.SetActive(_run.In[i]); if (!_run.In[i]) continue;
                Vector2 at = _run.At[i], go = at - _before[i]; _before[i] = at; bool sits = _run.Sits[i] >= 0, moves = go.sqrMagnitude > 1e-6f; Vector2 look = sits ? (at.sqrMagnitude > 0.01f ? at : Vector2.down) : moves ? go : -at;
                Set(others[i], at, sits ? seat : moves ? Mathf.Abs(Mathf.Sin(Time.time * 11f + i)) * 0.16f : 0f, look);
            }
        }
        private static void Set(Transform t, Vector2 at, float up, Vector2 look) { t.localPosition = new Vector3(at.x, up, at.y); if (look.sqrMagnitude > 1e-6f) t.localRotation = Quaternion.LookRotation(new Vector3(look.x, 0f, look.y)); }

        /// <summary>As it stands while nobody plays: all chairs, the others round them.</summary>
        private void Rest() { for (int i = 0; i < others.Length; i++) { chairs[i].gameObject.SetActive(true); others[i].gameObject.SetActive(true); Vector2 c = ChairsRun.Chair(i, ChairsRun.Others); float a = i * 2f * Mathf.PI / ChairsRun.Others; var at = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * ChairsRun.Walk; Set(chairs[i], c, 0f, c); Set(others[i], at, 0f, -at); _before[i] = at; marks[i].sharedMaterial = free; } }

        private void Finish()
        {
            bool won = _run.Now == ChairsRun.Phase.Won; _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("chairs", _run.Round);
            Toasts.ShowFor(_player, won ? _s.won : _run.Early ? _s.tooEarly : string.Format(_s.lost, _run.Round, ChairsRun.Others)); PlayLog.Tell("musical chairs: " + _run.Round + " rounds" + (_run.Early ? ", over the line" : "")); Close();
        }
        private void Close() { bool was = _run != null; _run = null; _player = null; _hud.Hide(); if (_music != null) _music.Stop(); if (!was) return; CourseAudio.Duck(1f, 0f); foreach (Transform t in chairs) if (t == null) return; foreach (Transform t in others) if (t == null) return; Rest(); }
    }
}
