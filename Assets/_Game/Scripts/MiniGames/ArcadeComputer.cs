using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The game menu on the family computer (D-0424). Paddle Rally is always there (it stays its own station, FamilyComputer);
    /// the other games need their disc, found in the house (<see cref="DiscPickup"/>). Life size only, as the desk is. Each
    /// game has a target score: coins the first time, a star for enough of them. Best scores are kept in the save slot.
    /// Numbers, words, sounds: Resources/ArcadeSettings. Lander: Shift Jam > Mini Games > Land Arcade (D-0424).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ArcadeComputer : MonoBehaviour, IInteractable
    {
        private enum State { Menu, Playing, Over }
        private const int OverlayOrder = 43;

        [SerializeField] private MiniGameSession session;
        [SerializeField] private FamilyComputer computer;
        [SerializeField] private Transform view;
        [SerializeField] private float fieldOfView = 40f;

        private ArcadeSettings _s;
        private MiniGameVoice _voice;
        private ScreenGame[] _games;
        private readonly PixelScreen _screen = new PixelScreen();
        private PixelDisplay _display;
        private Interactor _asked;
        private State _state;
        private int _at;
        private float _notice;
        private string _noticeText = "";
        private bool _reached, _best;

        /// <summary>Every disc game there is, in menu order.</summary>
        public static ScreenGame[] MakeGames(int seed) => new ScreenGame[] { new BrickGame(seed), new WormGame(seed + 1), new BugGame(seed + 2), new RoadGame(seed + 3), new FallGame(seed + 4), new CrumbGame(seed + 5), new MoonGame(seed + 6), new MergeGame(seed + 7), new MoleGame(seed + 8), new SkyGame(seed + 9), new CaveGame(seed + 10) };

        private ScreenGame Game => _games[_at - 1];

        private void Awake()
        {
            _s = ArcadeSettings.Load();
            _voice = new MiniGameVoice(gameObject, 0f);
            _games = MakeGames(System.Environment.TickCount);
            foreach (ScreenGame g in _games) g.Heard += Sound;
        }

        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); if (computer != null) computer.Fronted = false; }
        private void OnDestroy() { _display?.Destroy(); }

        public string PromptFor(Interactor who) => _s.Available && computer != null && !session.Active && computer.CanUse(who) ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (computer != null) computer.Fronted = _s.Available;
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, fieldOfView, false)) TurnOn();
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read;
            _notice = Mathf.Max(0f, _notice - Time.deltaTime);
            switch (_state)
            {
                case State.Menu: Menu(k); if (!session.Active) return; break;
                case State.Playing: Play(k); break;
                case State.Over:
                    if (k.Back) ToMenu();
                    else if (k.Confirm) StartGame();
                    break;
            }
            Draw();
        }

        private void TurnOn()
        {
            if (_display == null) _display = new PixelDisplay(computer.Glass, transform, OverlayOrder);
            _display.Viewport(session.View.rect);
            _at = 0; _notice = 0f;
            _voice.Play(_s.boot);
            _state = State.Menu;
            Draw();
            _display.Show(true);
        }

        private void Menu(MiniGameInput k)
        {
            if (k.Back) { session.End(); return; }
            if (k.Step.y != 0) { _at = (_at - k.Step.y + _games.Length + 1) % (_games.Length + 1); _voice.Play(_s.move); }
            if (!k.Confirm) return;
            if (_at == 0)
            {
                Interactor who = session.User;
                _voice.Play(_s.pick);
                session.End(true);
                computer.Begin(who);
            }
            else if (ArcadeSettings.HasDisc(Game.Id)) StartGame();
            else { _voice.Play(_s.refuse); Notice("THAT DISC IS SOMEWHERE IN THE HOUSE"); }
        }

        private void StartGame() { Game.Start(); _state = State.Playing; _reached = _best = false; _notice = 0f; _voice.Play(_s.pick); }
        private void ToMenu() { if (_state == State.Playing) MiniGameScores.Keep(Game.Id, Game.Score); _state = State.Menu; _notice = 0f; _voice.Play(_s.move); }

        private void Play(MiniGameInput k)
        {
            if (k.Back) { ToMenu(); return; }
            Game.Tick(Time.deltaTime, new ScreenKeys { Move = k.Stick, Fire = k.ConfirmHeld, FireDown = k.Confirm });
            if (!_reached && Game.Score >= Game.Target) { _reached = true; Reached(); }
            if (!Game.Over) return;
            _best = MiniGameScores.Keep(Game.Id, Game.Score);
            _state = State.Over;
            PlayLog.Tell("arcade: " + Game.Id + " " + Game.Score);
        }

        private void Reached()
        {
            MiniGameScores.Keep(Game.Id, Game.Score);
            if (MiniGameRewards.CoinsOnce("disc-" + Game.Id, _s.targetCoins)) { _voice.End(true, _s.win, _s.win); Notice("TARGET REACHED: " + _s.targetCoins + " COINS"); }
            int reached = 0; foreach (ScreenGame g in _games) if (MiniGameScores.Best(g.Id) >= g.Target) reached++;
            if (reached >= _s.starTargets) Objectives.AwardStar(_s.star);
        }

        private void Notice(string text) { _noticeText = text; _notice = 2.2f; }

        private void Sound(Blip b)
        {
            switch (b)
            {
                case Blip.Hit: _voice.Play(_s.hit); break;
                case Blip.Bonk: _voice.Play(_s.hit, 0.7f, 0.75f); break;
                case Blip.Score: _voice.Good(_s.score); break;
                case Blip.Lose: _voice.End(false, _s.lose, _s.lose); break;
                case Blip.Win: _voice.End(true, _s.win, _s.win); break;
            }
        }

        private void Draw()
        {
            if (_state == State.Menu) DrawMenu(_screen, _games, _at, ArcadeSettings.HasDisc, MiniGameScores.Best);
            else
            {
                Game.Draw(_screen);
                if (_state == State.Over) DrawOver(_screen, Game, MiniGameScores.Best(Game.Id), _best);
            }
            if (_notice > 0f)
            {
                int w = PixelScreen.WideOf(_noticeText) + 8;
                _screen.Box((PixelScreen.Width - w) / 2, 95, w, 11, PixelScreen.Gold);
                _screen.Middle(_noticeText, 98, PixelScreen.Night);
            }
            _display.Draw(_screen);
        }

        public static void DrawMenu(PixelScreen s, ScreenGame[] games, int at, System.Func<string, bool> has, System.Func<string, int> best)
        {
            s.Clear(PixelScreen.Night);
            s.Middle("FAMILY PC", 8, PixelScreen.Mint, 2);
            s.Box(10, 22, PixelScreen.Width - 20, 1, PixelScreen.Dim);
            const int Shown = 10;   // the list moves when there are more
            int row = Mathf.Min(11, 70 / Mathf.Min(Shown, games.Length + 1)), first = Mathf.Clamp(at - Shown / 2, 0, Mathf.Max(0, games.Length + 1 - Shown)), end = Mathf.Min(games.Length, first + Shown - 1);
            if (first > 0) s.Text("-", 11, 26, PixelScreen.Dim); if (end < games.Length) s.Text("+", 11, 26 + (end - first) * row, PixelScreen.Dim);
            for (int i = first; i <= end; i++)
            {
                int y = 26 + (i - first) * row;
                bool open = i == 0 || has(games[i - 1].Id);
                if (i == at) { s.Box(8, y - (row < 9 ? 1 : 2), PixelScreen.Width - 16, Mathf.Min(9, row), new Color32(24, 62, 66, 255)); s.Text(">", 11, y, PixelScreen.Gold); }
                s.Text(i == 0 ? "PADDLE RALLY" : open ? games[i - 1].Title : "NO DISC", 19, y, open ? PixelScreen.Ink : PixelScreen.Dim);
                string right = i == 0 ? "VS COMPUTER" : open ? best(games[i - 1].Id) + "/" + games[i - 1].Target : "?";
                s.Text(right, PixelScreen.Width - 12 - PixelScreen.WideOf(right), y, !open ? PixelScreen.Dim : i > 0 && best(games[i - 1].Id) >= games[i - 1].Target ? PixelScreen.Gold : PixelScreen.Mint);
            }
            s.Middle(at == 0 ? "W/S CHOOSE" : has(games[at - 1].Id) ? games[at - 1].Hint : ArcadeSettings.Load().ClueFor(games[at - 1].Id), 98, PixelScreen.Amber);
            s.Middle("SPACE START   ESC LEAVE", 111, PixelScreen.Dim);
        }

        public static void DrawOver(PixelScreen s, ScreenGame g, int best, bool isBest)
        {
            s.Box(30, 38, 100, 46, new Color32(18, 41, 46, 255));
            s.Frame(30, 38, 100, 46, PixelScreen.Mint);
            s.Middle("GAME OVER", 43, PixelScreen.Ink, 2);
            s.Middle("SCORE " + g.Score, 57, PixelScreen.Gold);
            s.Middle(isBest ? "NEW BEST!" : "BEST " + best, 65, PixelScreen.Mint);
            s.Middle("SPACE AGAIN  ESC MENU", 75, PixelScreen.Amber);
        }

        private void Stop()
        {
            if (_state == State.Playing && _games != null && _at > 0) MiniGameScores.Keep(Game.Id, Game.Score);
            _state = State.Menu;
            _display?.Show(false);
        }
    }
}
