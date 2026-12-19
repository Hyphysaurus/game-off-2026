using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Blocks that sink into the floor soon after they are stepped on (D-0456), for the toy: E, jump up, stay up. Nothing is taken
    /// over. A block never comes up under somebody. The rules are <see cref="SinkRun"/>. Numbers, words, sounds:
    /// Resources/SinkSettings. Lander: Shift Jam > Mini Games > Land Sinking Blocks (D-0456).
    /// </summary>
    public sealed class SinkGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("Row by row; each stands on its pivot and has its own collider.")] private Transform[] blocks = new Transform[0];
        [SerializeField] private int across = 8;
        [SerializeField] private float side = 2.6f, high = 1.3f;

        private SinkSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private SinkRun _run;
        private Vector3[] _home;
        private float[] _sunk;
        private Collider[] _solid;
        private bool _waiting;
        private float _waited;
        private int _told;

        private bool Playable => _s.on && blocks.Length == across * across && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = SinkSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = new Vector3[blocks.Length]; _sunk = new float[blocks.Length]; _solid = new Collider[blocks.Length];
            for (int i = 0; i < blocks.Length; i++) { _home[i] = blocks[i].localPosition; _solid[i] = blocks[i].GetComponent<Collider>(); }
        }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _player == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        /// <summary>The block at this place, or -1 beside them.</summary>
        public static int Cell(float x, float z, int across, float side)
        {
            int cx = Mathf.FloorToInt(x / side + across * 0.5f), cz = Mathf.FloorToInt(z / side + across * 0.5f);
            return cx < 0 || cz < 0 || cx >= across || cz >= across ? -1 : cz * across + cx;
        }

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = null; _waiting = true; _waited = 0f; _hud.Show(string.Format(_s.title, 0), _s.climb); }
            }
            if (_player != null && (_player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy)) Close();
            if (_player != null)
            {
                Vector3 at = transform.InverseTransformPoint(_player.transform.position); int cell = Cell(at.x, at.z, across, side); bool up = at.y > high - 0.25f, on = cell >= 0 && up && at.y < high + 0.3f;
                if (_waiting)
                {
                    if (on) { _waiting = false; _told = -1; _run = new SinkRun(_s, blocks.Length, System.Environment.TickCount); }
                    else if ((_waited += Time.deltaTime) > 15f) Close();
                }
                else if (at.y < high - 0.6f || (cell < 0 && !up)) Finish();
                else
                {
                    if (_run.Tick(Time.deltaTime, on ? cell : -1)) _voice.Play(_s.step); int now = Mathf.FloorToInt(_run.Time);
                    if (now != _told) { _told = now; _hud.Show(string.Format(_s.title, now), _s.keys); }
                    if (_run.Time >= _s.starSeconds && !Objectives.HasStar(_s.star)) { _voice.End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); }
                }
            }
            Move();
        }

        private void Move()
        {
            for (int i = 0; i < blocks.Length; i++)
            {
                bool down = _run != null && _run.Down(i), shaking = _run != null && _run.Shaking(i); if (!down && !shaking && _sunk[i] == 0f && blocks[i].localPosition == _home[i]) continue;
                // up again only when nobody stands in the hole
                if (!down && _sunk[i] > 0f && Taken(i)) continue;
                _sunk[i] = Mathf.MoveTowards(_sunk[i], down ? 1f : 0f, Time.deltaTime * (down ? 6f : 3f)); _solid[i].enabled = _sunk[i] < 0.15f;
                Vector3 shake = shaking ? new Vector3(Mathf.Sin(Time.time * 47f + i), 0f, Mathf.Cos(Time.time * 53f + i)) * 0.06f : Vector3.zero; blocks[i].localPosition = _home[i] + shake + Vector3.down * ((high + 0.1f) * _sunk[i]);
            }
        }

        private static readonly Collider[] Found = new Collider[8];
        private bool Taken(int i)
        {
            int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(_home[i] + Vector3.up * (high * 0.5f + 0.1f)), new Vector3(side * 0.5f, high * 0.5f, side * 0.5f), Found, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++) if (Found[k].GetComponentInParent<Interactor>() != null) return true;
            return false;
        }

        private void Finish()
        {
            int time = Mathf.FloorToInt(_run.Time); _voice.Bad(_s.fell); MiniGameScores.Keep("sinking", time);
            Toasts.ShowFor(_player, Objectives.HasStar(_s.star) ? string.Format(_s.over, time, MiniGameScores.Best("sinking")) : string.Format(_s.starHint, time, Mathf.RoundToInt(_s.starSeconds)));
            PlayLog.Tell("sinking blocks: " + time + " s"); Close();
        }
        private void Close() { _run = null; _player = null; _waiting = false; _hud.Hide(); }
    }
}
