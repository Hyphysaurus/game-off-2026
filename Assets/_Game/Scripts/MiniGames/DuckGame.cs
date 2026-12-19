using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The chick line (D-0512), for the toy, on foot: chicks that are reached follow the toy's way, each behind the last; running through
    /// the line sends off all behind that place. Jumping over it is allowed. The rules are <see cref="DuckRun"/>. Numbers, words, sounds:
    /// Resources/DuckSettings. Lander: Shift Jam > Mini Games > Land Chick Line (D-0512).
    /// </summary>
    public sealed class DuckGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The yard's middle on the ground.")] private Transform middle;
        [SerializeField, Tooltip("As many as the goal, and one that waits. Their pivots under their feet; they look along +z.")] private Transform[] chicks = new Transform[0];
        [SerializeField, Tooltip("Lies under the one that waits.")] private Transform mark;
        [SerializeField] private float jumpOver = 0.8f;

        private DuckSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private DuckRun _run;
        private Interactor _asked, _player;
        private Vector3[] _home;
        private Quaternion[] _homeTurn;

        private bool Playable => _s.on && chicks.Length > _s.goal && (!NetSession.InParty || _s.online);

        private void Awake() { _s = DuckSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = new Vector3[chicks.Length]; _homeTurn = new Quaternion[chicks.Length]; for (int i = 0; i < chicks.Length; i++) { _home[i] = chicks[i].localPosition; _homeTurn[i] = chicks[i].localRotation; } mark.gameObject.SetActive(false); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); if (who.TryGetComponent(out PlayerMotor motor)) motor.Warp(middle.TransformPoint(Vector3.up * 0.15f), middle.rotation); _run = new DuckRun(_s, System.Environment.TickCount, Vector2.zero); mark.gameObject.SetActive(true); Show(true); _voice.Play(_s.start); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > 26f || Mathf.Abs(p.y) > 20f) { Close(); return; }
            DuckRun.Event what = _run.Tick(Time.deltaTime, new Vector2(p.x, p.z), p.y > jumpOver); Show(false); _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Left)), "{0}");
            switch (what)
            {
                case DuckRun.Event.Join: _voice.Play(_s.join); Words(); break;
                case DuckRun.Event.Broke: _voice.Play(_s.broken); Toasts.ShowFor(_player, string.Format(_s.broke, _run.Ran)); Words(); break;
                case DuckRun.Event.Won: case DuckRun.Event.Lost: Finish(); break;
            }
        }

        /// <summary>The first ones are the line, the next one waits, the rest are out of sight.</summary>
        private void Show(bool atOnce)
        {
            int n = _run.Line.Count; float turn = atOnce ? 1f : 1f - Mathf.Exp(-12f * Time.deltaTime);
            for (int i = 0; i < chicks.Length; i++)
            {
                bool shown = i < n || (i == n && !_run.Won); if (chicks[i].gameObject.activeSelf != shown) chicks[i].gameObject.SetActive(shown); if (!shown) continue; Vector2 at = i < n ? _run.Line[i] : _run.Waits, look = i < n ? _run.Looks[i] : Vector2.zero; Vector3 to = new Vector3(at.x, 0f, at.y), was = chicks[i].localPosition; was.y = 0f; float moved = (to - was).magnitude;
                Vector3 now = i == n || moved > 4f ? to : Vector3.MoveTowards(was, to, 26f * Time.deltaTime); now.y = i == n ? Mathf.Abs(Mathf.Sin(Time.time * 5f)) * 0.35f : moved > 0.01f ? Mathf.Abs(Mathf.Sin(Time.time * 14f + i)) * 0.2f : 0f; chicks[i].localPosition = now;
                if (look.sqrMagnitude > 1e-6f) chicks[i].localRotation = Quaternion.Slerp(chicks[i].localRotation, Quaternion.LookRotation(new Vector3(look.x, 0f, look.y)), turn);
            }
            mark.localPosition = new Vector3(_run.Waits.x, mark.localPosition.y, _run.Waits.y);
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Line.Count, _s.goal), _s.keys);

        private void Finish()
        {
            bool won = _run.Won; _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("chickline", _run.Best * 100 + Mathf.CeilToInt(Mathf.Max(0f, _run.Left)));
            Toasts.ShowFor(_player, won ? string.Format(_s.won, _s.goal, Mathf.CeilToInt(_run.Left)) : string.Format(_s.lost, _run.Best, _s.goal)); PlayLog.Tell("chick line: " + _run.Best + " in line"); Close();
        }
        private void Close() { bool was = _run != null; _run = null; _player = null; _hud.Hide(); if (mark != null) mark.gameObject.SetActive(false); if (was) for (int i = 0; i < chicks.Length; i++) if (chicks[i] != null) { chicks[i].gameObject.SetActive(true); chicks[i].localPosition = _home[i]; chicks[i].localRotation = _homeTurn[i]; } }
    }
}
