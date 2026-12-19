using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The claw hunts the toy inside the claw machine (D-0432): E on the gold ring on the case's floor. The player walks as
    /// always; the machine's own claw is lent by <see cref="ClawGame"/> and moved by <see cref="ClawHuntRun"/>. Caught, the toy
    /// comes out of the chute. Numbers, words, sounds: Resources/ClawHuntSettings.
    /// Lander: Shift Jam > Mini Games > Land Claw Hunt (D-0432).
    /// </summary>
    public sealed class ClawHunt : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField] private ClawGame game;
        [SerializeField] private ClawCaseDoor door;
        [SerializeField, Tooltip("Open places on the case's floor, the machine's own x and z.")] private Vector2[] spots = new Vector2[0];
        [SerializeField, Tooltip("The case's floor, the machine's own x and z (min x, max x, min z, max z).")] private Vector4 floor;

        private ClawHuntSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private ClawHuntRun _run;
        private Interactor _asked, _player;
        private Transform _coin;
        private ClawHuntRun.Phase _was;
        private int _coins;
        private float _outAt = -1f;
        private bool _open;
        private float _deep;

        private bool Playable => _s.on && spots.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = ClawHuntSettings.Load(); _voice = new MiniGameVoice(gameObject, 0.2f); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) =>
            Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy && game.CanLend ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && game.Lend()) Begin(who);
            }
            if (_run == null) return;
            if (_player == null || !game.Lent || !Inside(out Vector2 toy)) { Close(); return; }
            if (_outAt >= 0f)
            {
                if (Time.time < _outAt) return;
                Interactor who = _player;
                Close();
                door.PutOut(who);
                return;
            }

            if (_run.Now != ClawHuntRun.Phase.Drop) _deep = game.LentFloor(out _open);
            _run.Tick(Time.deltaTime, toy, _deep, _open);
            game.LentTo(_run.Claw, _run.Depth, _run.Now == ClawHuntRun.Phase.Hold || (_run.Now == ClawHuntRun.Phase.Rise && _run.Depth > 0.1f));
            game.LentMark(_run.Now == ClawHuntRun.Phase.Follow ? _s.followColour : _s.warnColour, _s.catchReach, _run.Now <= ClawHuntRun.Phase.Drop);
            if (_run.Now != _was) { _was = _run.Now; if (_was == ClawHuntRun.Phase.Warn) _voice.Play(_s.warning); }
            if (_run.Coins != _coins) Picked();
            if (_coin != null) _coin.Rotate(0f, 200f * Time.deltaTime, 0f, Space.World);
            if (_run.Caught) Got();
        }

        private void Begin(Interactor who)
        {
            _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); });
            if (!Inside(out Vector2 toy)) { game.TakeBack(); _player = null; return; }
            _run = new ClawHuntRun(_s, game.SteerArea, spots, game.LentAt, toy, System.Environment.TickCount);
            _coins = 0; _was = _run.Now; _outAt = -1f;
            PutCoin();
            _voice.Play(_s.start);
            _hud.Show(string.Format(_s.title, 0), _s.keys);
        }

        private void Picked()
        {
            _coins = _run.Coins;
            if (_coin != null) Collectible.PopLoose(_coin.position, _s.coinSize);
            _voice.Play(_s.coin, 1f, 1f + 0.03f * Mathf.Min(_coins, 12));
            PutCoin();
            _hud.Show(string.Format(_s.title, _coins), _s.keys);
            if (_coins == _s.starCoins) Objectives.AwardStar(_s.star);
        }

        private void PutCoin()
        {
            if (_coin == null)
            {
                _coin = new GameObject("Hunt coin").transform;
                _coin.SetParent(transform, true);
                _coin.gameObject.layer = 2;
                Collectible.BuildLoose(_coin, _s.coinSize, 2);
            }
            _coin.position = game.CasePoint(_run.Coin) + Vector3.up * (_s.coinSize * 0.75f);
        }

        private void Got()
        {
            MiniGameScores.Keep("clawhunt", _coins);
            _voice.Play(_s.caught);
            Toasts.ShowFor(_player, Objectives.HasStar(_s.star) ? string.Format(_s.over, _coins, MiniGameScores.Best("clawhunt")) : string.Format(_s.starHint, _coins, _s.starCoins));
            PlayLog.Tell("claw hunt: caught with " + _coins + " coins");
            game.LentTo(_run.Claw, _run.Depth, true);
            _outAt = Time.time + 0.45f;   // the fingers close on the toy first
        }

        private bool Inside(out Vector2 at)
        {
            Vector3 p = game.InCase(_player.transform.position);
            at = new Vector2(p.x, p.z);
            return _player.Shifter != null && _player.Shifter.Size == ShiftSize.Toy && at.x > floor.x - 0.05f && at.x < floor.y + 0.05f && at.y > floor.z - 0.05f && at.y < floor.w + 0.05f && p.y > 1f && p.y < 2.4f;
        }

        private void Close()
        {
            if (_coin != null) Destroy(_coin.gameObject);
            _coin = null;
            _hud.Hide();
            if (_run != null && game != null) game.TakeBack();
            _run = null; _player = null; _outAt = -1f;
        }
    }
}
