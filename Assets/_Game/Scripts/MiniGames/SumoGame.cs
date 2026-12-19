using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The sumo ring (D-0508), for the toy, on foot: run into the others until they are off the ring, and stay on it. Nothing is taken
    /// over; being hit is the same shove as any hit. The rules are <see cref="SumoRun"/>. Numbers, words, sounds: Resources/SumoSettings.
    /// Lander: Shift Jam > Mini Games > Land Sumo Ring (D-0508).
    /// </summary>
    public sealed class SumoGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("In the middle, on top of the ring.")] private Transform middle;
        [SerializeField, Tooltip("Their pivots under their feet; they look along +z.")] private Transform[] foes = new Transform[0];
        [SerializeField, Tooltip("How far the floor is below the ring.")] private float high = 1f;

        private SumoSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private SumoRun _run;
        private Interactor _asked, _player;
        private PlayerMotor _motor;
        private Vector3[] _home;
        private float[] _fall;

        private bool Playable { get { if (!_s.on || _s.rounds.Length == 0 || (NetSession.InParty && !_s.online)) return false; foreach (int n in _s.rounds) if (n > foes.Length) return false; return true; } }

        private void Awake() { _s = SumoSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _fall = new float[foes.Length]; _home = new Vector3[foes.Length]; for (int i = 0; i < foes.Length; i++) _home[i] = foes[i].localPosition; }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && who.TryGetComponent(out PlayerMotor motor)) { _player = who; _motor = motor; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new SumoRun(_s, System.Environment.TickCount); Put(); Fresh(); _voice.Play(_s.start); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _motor == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > SumoRun.Ring + 14f || Mathf.Abs(p.y) > 20f) { Close(); return; }
            SumoRun.Event what = _run.Tick(Time.deltaTime, new Vector2(p.x, p.z), out Vector2 knock); if (knock != Vector2.zero) _motor.Knock(middle.TransformDirection(new Vector3(knock.x, 0f, knock.y))); Show();
            if (what == SumoRun.Event.None) return; if ((what & SumoRun.Event.Bump) != 0) _voice.Play(_s.bump); if ((what & SumoRun.Event.Gone) != 0) _voice.Play(_s.gone);
            if (_run.Over) { Finish(); return; }
            if ((what & SumoRun.Event.Off) != 0) { _voice.Play(_s.fall); Toasts.ShowFor(_player, _s.off); Put(); Fresh(); Words(); }
            else if ((what & SumoRun.Event.Round) != 0) { Toasts.ShowFor(_player, string.Format(_s.round, _run.Round + 1)); Put(); Fresh(); Words(); }
        }

        private void Put() => _motor.Warp(middle.TransformPoint(new Vector3(SumoRun.Start.x, 0.15f, SumoRun.Start.y)), middle.rotation);
        private void Fresh() { System.Array.Clear(_fall, 0, _fall.Length); for (int i = 0; i < foes.Length; i++) foes[i].gameObject.SetActive(i < _run.Foes.Length && _run.Foes[i].Now != SumoRun.Mood.Out); Show(); }

        private void Show()
        {
            for (int i = 0; i < foes.Length && i < _run.Foes.Length; i++)
            {
                SumoRun.Foe f = _run.Foes[i]; if (!foes[i].gameObject.activeSelf) continue;
                if (f.Now == SumoRun.Mood.Out) { _fall[i] += Time.deltaTime; float down = 12f * _fall[i] * _fall[i]; foes[i].localPosition = new Vector3(f.At.x, -Mathf.Min(down, high), f.At.y) + new Vector3(f.At.x, 0f, f.At.y).normalized * Mathf.Min(1.5f, _fall[i] * 5f); foes[i].Rotate(Time.deltaTime * 300f, 0f, 0f, Space.Self); if (_fall[i] > 0.9f) foes[i].gameObject.SetActive(false); continue; }
                float speed = f.Go.magnitude, lean = f.Now == SumoRun.Mood.Leans ? -20f : f.Now == SumoRun.Mood.Charges ? 25f : 0f; foes[i].localPosition = new Vector3(f.At.x, Mathf.Abs(Mathf.Sin(Time.time * 9f + i)) * Mathf.Min(0.25f, speed * 0.05f), f.At.y);
                foes[i].localRotation = Quaternion.Slerp(foes[i].localRotation, Quaternion.LookRotation(new Vector3(f.Way.x, 0f, f.Way.y)) * Quaternion.Euler(lean, 0f, f.Now == SumoRun.Mood.Rests ? Mathf.Sin(Time.time * 10f) * 10f : 0f), 1f - Mathf.Exp(-14f * Time.deltaTime));
            }
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Round + 1, _s.rounds.Length, _run.Lives), _s.keys);

        private void Finish()
        {
            bool won = _run.Won; _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("sumo", _run.Round * 10 + _run.Lives);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Round, _run.Lives) : string.Format(_s.lost, _run.Round, _s.rounds.Length)); PlayLog.Tell("sumo ring: " + _run.Round + " rounds, " + _run.Lives + " lives left"); Close();
        }
        private void Close() { bool was = _run != null; _run = null; _player = null; _motor = null; _hud.Hide(); if (was) for (int i = 0; i < foes.Length; i++) if (foes[i] != null) { foes[i].gameObject.SetActive(true); foes[i].localPosition = _home[i]; foes[i].localRotation = Quaternion.Euler(0f, 180f, 0f); } }
    }
}
