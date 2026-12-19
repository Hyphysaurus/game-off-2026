using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The night watch (D-0481), for the toy, on foot: fetch the marbles from between the swinging flashlights and bring them to the
    /// pad without being seen. Nothing is taken over. The rules are <see cref="SneakRun"/>. Numbers, words, sounds:
    /// Resources/SneakSettings. Lander: Shift Jam > Mini Games > Land Night Watch (D-0481).
    /// </summary>
    public sealed class SneakGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        private const int Rays = 14;
        [SerializeField, Tooltip("Its middle; x along the field, z towards the lamps.")] private Transform middle;
        [SerializeField] private SneakField field = new SneakField();
        [SerializeField, Tooltip("They point along their +z.")] private Transform[] lamps = new Transform[0];
        [SerializeField, Tooltip("Their light on the floor; the shapes are made here.")] private MeshFilter[] beams = new MeshFilter[0];
        [SerializeField] private Transform[] marbles = new Transform[0];
        [SerializeField] private float far = 30f;

        private SneakSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly Vector3[] _points = new Vector3[Rays + 2];
        private SneakRun _run;
        private Interactor _asked, _player;
        private Vector3[] _home;
        private Mesh[] _shapes;

        private bool Playable => _s.on && lamps.Length == field.lamps.Length && marbles.Length == field.marbles.Length && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = SneakSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = new Vector3[marbles.Length]; for (int i = 0; i < marbles.Length; i++) _home[i] = marbles[i].position; _shapes = new Mesh[beams.Length];
            var t = new int[Rays * 3]; for (int i = 0; i < Rays; i++) { t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = i + 2; }
            for (int i = 0; i < beams.Length; i++) { _shapes[i] = new Mesh { name = "Beam" }; _shapes[i].MarkDynamic(); _shapes[i].vertices = _points; _shapes[i].triangles = t; _shapes[i].bounds = new Bounds(Vector3.zero, Vector3.one * (_s.length * 4f)); beams[i].sharedMesh = _shapes[i]; } Beams(false);
        }
        private void OnDisable() => Close();
        private void OnDestroy() { _hud.Destroy(); if (_shapes != null) foreach (Mesh m in _shapes) if (m != null) Destroy(m); }

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new SneakRun(_s, field, Random.value * 40f); Beams(true); _voice.Play(_s.take); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > far) { Close(); return; }
            SneakRun.Event what = _run.Tick(Time.deltaTime, new Vector2(p.x, p.z)); Show();
            if (what == SneakRun.Event.Took) { _voice.Play(_s.take); Words(); } else if (what == SneakRun.Event.Seen) { _voice.Bad(_s.caught); Toasts.ShowFor(_player, _s.seen); Words(); } else if (what == SneakRun.Event.Won) Finish();
        }

        private void Show()
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                float aim = SneakRun.Aim(_s, i, _run.Time); Vector2 way = SneakRun.Way(aim); lamps[i].rotation = Quaternion.LookRotation(middle.TransformDirection(new Vector3(way.x, -0.18f, way.y))); Vector2 from = field.lamps[i]; _points[0] = new Vector3(from.x, 0f, from.y);
                for (int r = 0; r <= Rays; r++) { Vector2 w = SneakRun.Way(aim + Mathf.Lerp(_s.narrow, -_s.narrow, r / (float)Rays)); Vector2 to = from + w * SneakRun.Reach(_s, field, from, w); _points[r + 1] = new Vector3(to.x, 0f, to.y); } _shapes[i].vertices = _points;
            }
            // what the toy has taken hops along behind it
            int n = 0; for (int i = 0; i < marbles.Length; i++) { Vector3 to = _run.Held[i] ? _player.transform.position + Vector3.up * (2.6f + n++ * 0.9f) : _home[i]; marbles[i].position = Vector3.MoveTowards(marbles[i].position, to, 40f * Time.deltaTime); }
        }
        private void Beams(bool on) { foreach (MeshFilter b in beams) if (b != null) b.gameObject.SetActive(on); }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Count, marbles.Length), _run.Count == marbles.Length ? _s.back : _s.keys);

        private void Finish()
        {
            _voice.End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); MiniGameScores.Keep("nightwatch", Mathf.Max(1, 100 - _run.Seens)); Toasts.ShowFor(_player, _run.Seens == 0 ? _s.clean : string.Format(_s.won, _run.Seens)); PlayLog.Tell("night watch: done, seen " + _run.Seens + " times"); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); Beams(false); if (_home != null) for (int i = 0; i < marbles.Length; i++) if (marbles[i] != null) marbles[i].position = _home[i]; }
    }
}
