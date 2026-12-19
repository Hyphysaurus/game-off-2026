using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Hot potato (D-0522), for the toy, on foot, against three others: touch someone to pass the bomb on before the fuse ends. The rules
    /// are <see cref="FuseRun"/>. Numbers, words, sounds: Resources/FuseSettings. Lander: Shift Jam > Mini Games > Land Hot Potato
    /// (D-0522).
    /// </summary>
    public sealed class FuseGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The middle of the floor, on it.")] private Transform middle;
        [SerializeField, Tooltip("The three others, pivots under their feet, looking along +z.")] private Transform[] others = new Transform[0];
        [SerializeField, Tooltip("Hangs over whoever has it.")] private Transform bomb;
        [SerializeField, Tooltip("Lies under whoever has it.")] private Transform ring;
        [SerializeField] private MeshRenderer spark;
        [SerializeField] private Material sparkOn, sparkOff;
        [SerializeField] private float over = 2.6f;

        private FuseSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private FuseRun _run;
        private Interactor _asked, _player;
        private Vector3[] _home;
        private Quaternion[] _homeTurn;
        private Vector3 _bombAt;

        private bool Playable => _s.on && others.Length == FuseRun.All - 1 && _s.chase.Length > 0 && _s.flee.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = FuseSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = new Vector3[others.Length]; _homeTurn = new Quaternion[others.Length]; for (int i = 0; i < others.Length; i++) { _home[i] = others[i].localPosition; _homeTurn[i] = others[i].localRotation; } _bombAt = bomb.localPosition; ring.gameObject.SetActive(false); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); if (who.TryGetComponent(out PlayerMotor motor)) motor.Warp(middle.TransformPoint(new Vector3(0f, 0.15f, -5f)), middle.rotation); _run = new FuseRun(_s, System.Environment.TickCount); _voice.Play(_s.start); Title(); } }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > 26f || Mathf.Abs(p.y) > 15f) { Close(); return; }
            FuseRun.Event what = _run.Tick(Time.deltaTime, new Vector2(p.x, p.z)); Show(p);
            switch (what)
            {
                case FuseRun.Event.Mine: _voice.At(bomb).Play(_s.mine); Title(); break;
                case FuseRun.Event.Passed: _voice.At(bomb).Play(_s.passed); Title(); break;
                case FuseRun.Event.Tick: _voice.At(bomb).Play(_s.tick); break;
                case FuseRun.Event.Out: _voice.At(others[_run.LastOut - 1]).Good(_s.bang); Toasts.ShowFor(_player, string.Format(_s.pop, others[_run.LastOut - 1].name)); Title(); break;
                case FuseRun.Event.Won: case FuseRun.Event.Lost: Finish(); break;
            }
        }

        private void Show(Vector3 toy)
        {
            for (int i = 0; i < others.Length; i++)
            {
                bool on = _run.In[i + 1]; if (others[i].gameObject.activeSelf != on) others[i].gameObject.SetActive(on); if (!on) continue; Vector2 at = _run.At[i + 1], go = _run.Looks(i + 1); others[i].localPosition = new Vector3(at.x, go.magnitude > 1f ? Mathf.Abs(Mathf.Sin(Time.time * 13f + i)) * 0.22f : 0f, at.y); if (go.sqrMagnitude > 1f) others[i].localRotation = Quaternion.Slerp(others[i].localRotation, Quaternion.LookRotation(new Vector3(go.x, 0f, go.y)), 1f - Mathf.Exp(-12f * Time.deltaTime));
            }
            bool lit = _run.Has >= 0; if (bomb.gameObject.activeSelf != lit) bomb.gameObject.SetActive(lit); if (ring.gameObject.activeSelf != lit) ring.gameObject.SetActive(lit); if (!lit) return;
            Vector3 to = _run.Has == 0 ? toy : others[_run.Has - 1].localPosition; ring.localPosition = new Vector3(to.x, ring.localPosition.y, to.z); bomb.localPosition = Vector3.MoveTowards(bomb.localPosition, to + Vector3.up * over, 40f * Time.deltaTime); spark.sharedMaterial = Mathf.Repeat(Time.time * (_run.Short ? 8f : 2f), 1f) < 0.5f ? sparkOn : sparkOff;
        }
        private void Title() => _hud.Show(_run.Has == 0 ? _s.yours : string.Format(_s.title, _run.Many), _s.keys);

        private void Finish()
        {
            bool won = _run.Won; _voice.Play(_s.bang); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("hotpotato", FuseRun.All - _run.Many); Toasts.ShowFor(_player, won ? _s.won : string.Format(_s.lost, _run.Many + 1, FuseRun.All)); PlayLog.Tell("hot potato: " + (won ? "won" : "place " + (_run.Many + 1))); Close();
        }
        private void Close()
        {
            bool was = _run != null; _run = null; _player = null; _hud.Hide(); if (ring != null) ring.gameObject.SetActive(false); if (!was || bomb == null) return; bomb.gameObject.SetActive(true); bomb.localPosition = _bombAt; spark.sharedMaterial = sparkOff; for (int i = 0; i < others.Length; i++) if (others[i] != null) { others[i].gameObject.SetActive(true); others[i].localPosition = _home[i]; others[i].localRotation = _homeTurn[i]; }
        }
    }
}
