using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Colour call (D-0520), for the toy, on foot: get onto the called colour before the other tiles drop. The rules are
    /// <see cref="CallRun"/>. Numbers, words, sounds: Resources/CallSettings. Lander: Shift Jam > Mini Games > Land Colour Call (D-0520).
    /// </summary>
    public sealed class CallGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The middle of the floor, on it.")] private Transform middle;
        [SerializeField, Tooltip("Row by row from the near left one.")] private MeshRenderer[] tiles = new MeshRenderer[0];
        [SerializeField, Tooltip("They show the called colour.")] private MeshRenderer[] signs = new MeshRenderer[0];
        [SerializeField] private Material[] colours = new Material[0];
        [SerializeField] private Material blank;

        private CallSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private CallRun _run;
        private Interactor _asked, _player;
        private Vector3 _size;

        private bool Playable => _s.on && _s.rounds > 0 && tiles.Length == CallRun.Tiles && colours.Length == CallRun.Colours && (!NetSession.InParty || _s.online);

        private void Awake() { _s = CallSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); if (tiles.Length > 0) _size = tiles[0].transform.localScale; Sign(-1); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); if (who.TryGetComponent(out PlayerMotor motor)) motor.Warp(middle.TransformPoint(Vector3.up * 0.15f), middle.rotation); _run = new CallRun(_s, System.Environment.TickCount); Title(); } }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > 22f || Mathf.Abs(p.y) > 15f) { Close(); return; }
            CallRun.Event what = _run.Tick(Time.deltaTime, new Vector2(p.x, p.z)); Show(); if (!_run.Gone) _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Left)), "{0}");
            switch (what)
            {
                case CallRun.Event.Call: _voice.Play(_s.call); for (int i = 0; i < tiles.Length; i++) tiles[i].sharedMaterial = colours[_run.Is[i]]; Sign(_run.Called); Title(); break;
                case CallRun.Event.Safe: _voice.Play(_s.drop); _voice.Play(_s.safe); break;
                case CallRun.Event.Wrong: _voice.Play(_s.drop); _voice.Play(_s.wrong); Title(); break;
                case CallRun.Event.Won: case CallRun.Event.Lost: Finish(); break;
            }
        }

        /// <summary>The wrong tiles shrink away and come back with the next call.</summary>
        private void Show() { for (int i = 0; i < tiles.Length; i++) { bool away = _run.Gone && _run.Called >= 0 && _run.Is[i] != _run.Called; Transform t = tiles[i].transform; Vector3 to = away ? new Vector3(0f, _size.y, 0f) : _size; if (t.localScale != to) t.localScale = Vector3.MoveTowards(t.localScale, to, 14f * Time.deltaTime); } }
        private void Sign(int colour) { foreach (MeshRenderer r in signs) if (r != null) r.sharedMaterial = colour < 0 ? blank : colours[colour]; }
        private void Title() => _hud.Show(string.Format(_run.Called >= 0 && !_run.Gone && _run.Called < _s.names.Length ? _s.called : _s.title, Mathf.Min(_run.Round + 1, _s.rounds), _s.rounds, _run.Lives, _run.Called >= 0 && _run.Called < _s.names.Length ? _s.names[_run.Called] : ""), _s.keys);

        private void Finish()
        {
            bool won = _run.Won; _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("colourcall", _run.Round); Toasts.ShowFor(_player, string.Format(won ? _s.won : _s.lost, _run.Round, _s.rounds)); PlayLog.Tell("colour call: round " + _run.Round + ", lives " + _run.Lives); Close();
        }
        private void Close() { bool was = _run != null; _run = null; _player = null; _hud.Hide(); if (!was) return; Sign(-1); foreach (MeshRenderer r in tiles) if (r != null) r.transform.localScale = _size; }
    }
}
