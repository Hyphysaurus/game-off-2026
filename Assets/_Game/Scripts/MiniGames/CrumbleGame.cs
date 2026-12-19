using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The crumbling floor (D-0494), for the toy, on foot: the tiles drop soon after they are stepped on; stay up. Nothing is taken
    /// over. The rules are <see cref="CrumbleRun"/>. Numbers, words, sounds: Resources/CrumbleSettings. Lander: Shift Jam > Mini Games
    /// > Land Crumbling Floor (D-0494).
    /// </summary>
    public sealed class CrumbleGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("Row by row, the near left one first. Each has its collider.")] private Transform[] tiles = new Transform[0];
        [SerializeField, Tooltip("The near left corner of the floor, at the height of the tiles' tops.")] private Transform corner;
        [SerializeField] private float wide = 2.6f;
        [SerializeField] private Material whole, cracked;

        private CrumbleSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private CrumbleRun _run;
        private Interactor _asked, _player;
        private Renderer[] _looks;
        private Collider[] _solid;
        private Vector3[] _home;
        private CrumbleRun.Tile[] _shown;

        private bool Playable => _s.on && tiles.Length == CrumbleRun.Side * CrumbleRun.Side && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = CrumbleSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); int n = tiles.Length; _looks = new Renderer[n]; _solid = new Collider[n]; _home = new Vector3[n]; _shown = new CrumbleRun.Tile[n];
            for (int i = 0; i < n; i++) { _looks[i] = tiles[i].GetComponent<Renderer>(); _solid[i] = tiles[i].GetComponent<Collider>(); _home[i] = tiles[i].localPosition; }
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
                    _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new CrumbleRun(_s, System.Environment.TickCount);
                    float middle = CrumbleRun.Side * wide * 0.5f; motor.Warp(corner.TransformPoint(new Vector3(middle, 0.15f, middle)), corner.rotation); _voice.Play(_s.start); _hud.Show(_s.title, string.Format(_s.keys, Mathf.RoundToInt(_s.starSeconds)));
                }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = corner.InverseTransformPoint(_player.transform.position); if (p.y < -1.2f || p.y > 25f) { Finish(); return; }
            int x = Mathf.FloorToInt(p.x / wide), z = Mathf.FloorToInt(p.z / wide); bool on = p.y < 0.35f && x >= 0 && z >= 0 && x < CrumbleRun.Side && z < CrumbleRun.Side;
            _run.Tick(Time.deltaTime, on ? z * CrumbleRun.Side + x : -1); if (_run.Dropped > 0) _voice.Play(_s.drop); Show(); _hud.Seconds(Mathf.FloorToInt(_run.Time), "{0}"); if (_run.Won) Finish();
        }

        private void Show()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                CrumbleRun.Tile t = _run[i]; if (t != _shown[i]) Set(i, t); if (t != CrumbleRun.Tile.Cracked) continue;
                float shake = 0.07f * Mathf.Clamp01(1.4f - _run.Left(i)); tiles[i].localPosition = _home[i] + new Vector3(Mathf.Sin(Time.time * 61f + i) * shake, 0f, Mathf.Cos(Time.time * 53f + i) * shake);
            }
        }
        private void Set(int i, CrumbleRun.Tile t) { _shown[i] = t; _looks[i].enabled = _solid[i].enabled = t != CrumbleRun.Tile.Gone; _looks[i].sharedMaterial = t == CrumbleRun.Tile.Cracked ? cracked : whole; tiles[i].localPosition = _home[i]; }

        private void Finish()
        {
            bool won = _run.Won; int time = Mathf.FloorToInt(_run.Time); _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("crumble", time);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, time) : string.Format(_s.lost, time, Mathf.RoundToInt(_s.starSeconds))); PlayLog.Tell("crumbling floor: " + time + " s"); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); if (_shown != null) for (int i = 0; i < tiles.Length; i++) if (_shown[i] != CrumbleRun.Tile.Whole && tiles[i] != null) Set(i, CrumbleRun.Tile.Whole); }
    }
}
