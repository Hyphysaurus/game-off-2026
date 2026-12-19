using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The hurdle race (D-0514), for the toy, on foot: three heats against three others, each quicker; a hurdle that is hit falls and
    /// costs the run-up. The rules are <see cref="HurdleRun"/>. Numbers, words, sounds: Resources/HurdleSettings. Lander: Shift Jam >
    /// Mini Games > Land Hurdle Race (D-0514).
    /// </summary>
    public sealed class HurdleGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The start of the toy's lane, z along it.")] private Transform start;
        [SerializeField, Tooltip("The other three, pivots under their feet.")] private Transform[] others = new Transform[0];
        [SerializeField, Tooltip("The hurdles of the toy's lane, pivots on the ground.")] private Transform[] hurdles = new Transform[0];
        [SerializeField, Tooltip("Red until the start.")] private MeshRenderer lamp;
        [SerializeField] private Material stop, go;

        private HurdleSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private HurdleRun _run;
        private Interactor _asked, _player;
        private PlayerMotor _motor;
        private float[] _lane;

        private bool Playable => _s.on && _s.paces.Length > 0 && others.Length == HurdleRun.Others && hurdles.Length == HurdleRun.Hurdles && (!NetSession.InParty || _s.online);

        private void Awake() { _s = HurdleSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _lane = new float[others.Length]; for (int i = 0; i < others.Length; i++) _lane[i] = others[i].localPosition.x; lamp.sharedMaterial = stop; }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && who.TryGetComponent(out PlayerMotor motor)) { _player = who; _motor = motor; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new HurdleRun(_s, System.Environment.TickCount); Line(); } }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = start.InverseTransformPoint(_player.transform.position); if (Mathf.Abs(p.x) > 30f || p.z < -25f || p.z > HurdleRun.Length + 30f || Mathf.Abs(p.y) > 20f) { Close(); return; }
            if (_run.Again(Time.deltaTime)) { Line(); return; }
            HurdleRun.Event what = _run.Tick(Time.deltaTime, p); Show(false);
            switch (what)
            {
                case HurdleRun.Event.Early: _voice.Play(_s.tooEarly); Toasts.ShowFor(_player, _s.early); ToLine(0f); break;
                case HurdleRun.Event.Go: _voice.Play(_s.go); lamp.sharedMaterial = go; Title(); break;
                case HurdleRun.Event.Hit: _voice.Play(_s.hit); _motor.Knock(-start.forward * _s.shove); break;
                case HurdleRun.Event.Around: ToLine(HurdleRun.Hurdle(_run.Passed) - 3f); break;
                case HurdleRun.Event.Heat: _voice.Play(_s.first); Toasts.ShowFor(_player, string.Format(_s.heat, _run.Heat + 1)); break;
                case HurdleRun.Event.Won: case HurdleRun.Event.Lost: Finish(what == HurdleRun.Event.Won); break;
            }
        }

        private void ToLine(float z) => _motor.Warp(start.TransformPoint(new Vector3(0f, 0.1f, z)), start.rotation);
        private void Line() { ToLine(0f); lamp.sharedMaterial = stop; _voice.Play(_s.ready); Show(true); Title(); }
        private void Title() => _hud.Show(_run.Wait > 0f ? _s.wait : string.Format(_s.title, _run.Heat + 1, _s.paces.Length), _s.keys);

        private void Show(bool atOnce)
        {
            for (int i = 0; i < others.Length; i++) { float z = _run != null ? _run.At[i] : 0f; others[i].localPosition = new Vector3(_lane[i], _run != null ? _run.High(i) : 0f, z); others[i].localRotation = Quaternion.Euler(_run != null && _run.Down(i) ? 35f : 0f, 0f, _run == null || z <= 0f || z >= HurdleRun.Length + 5f ? 0f : Mathf.Sin(Time.time * 16f + i) * 7f); }
            for (int i = 0; i < hurdles.Length; i++) { Quaternion to = Quaternion.Euler(_run != null && _run.Fallen[i] ? 84f : 0f, 0f, 0f); hurdles[i].localRotation = atOnce ? to : Quaternion.RotateTowards(hurdles[i].localRotation, to, 420f * Time.deltaTime); }
        }

        private void Finish(bool won)
        {
            int heats = won ? _s.paces.Length : _run.Heat; _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("hurdles", heats);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, heats) : string.Format(_s.lost, _run.Place, _run.Heat + 1, _s.paces.Length)); PlayLog.Tell("hurdle race: " + heats + " heats won"); Close();
        }
        private void Close() { bool was = _run != null; _run = null; _player = null; _motor = null; _hud.Hide(); if (!was || lamp == null) return; lamp.sharedMaterial = stop; foreach (Transform t in others) if (t == null) return; foreach (Transform t in hurdles) if (t == null) return; Show(true); }
    }
}
