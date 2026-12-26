using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0612: the toy box is what pausing shows (PauseMenu.ToyBox); the slabs told of below are what it was, kept behind
    /// ToyBoxSettings > Lid Is Pause, and what shows should the box not open.
    /// Esc or the pad's Start pauses (D-0044): Resume, Options, Back to Title, Quit. Time stops, sounds pause, the player's
    /// input and the camera switch off and the mouse is freed; Resume puts each back as it was. It only opens on foot or
    /// driving in Play mode: Esc keeps its other jobs first (leaving Build Mode or first person, closing the H sheet, the
    /// console, the garage), which is why it runs before every other script each frame and checks their state as it was
    /// before this frame's Esc. Made by code at start, lives across scenes, like KeyHelp.
    /// On the menu model (D-0204): with the title menu's model prefab there, the pause menu is that model's slabs over
    /// the paused game (its own copy of the prefab, made at the first pause of a scene and kept until the scene goes,
    /// stacked on the game camera: switching the ShoulderCamera component off leaves its Camera drawing), page "Pause"
    /// (Made Controls on the prefab): the guns, the paint and Shift for 3D work as on the title; the title's letters do
    /// not show (only the title stands them). Options is its page "Options" on the same model (MenuOptions), Back
    /// returns to the pause page. Esc, Start and the pad's B are still read here, first in the frame, so its driver is
    /// told they are not its own. Without the model (no prefab, or a slab missing) it is the old menu, as before.
    /// THE STICKER CHART (D-0224): a "Sticker Chart" slab above Resume (a copy of the model's own wide slab made here,
    /// ObjectiveSet > Chart Slab Up; on the old menu a button above Resume) opens the chart as a page over the paused game
    /// (StickerChart.OpenPage); Esc, Start and the pad's East button come back to the pause page with the slab
    /// selected. Its second line is the stars held of all. Left off the menu where the chart cannot open (online, a team
    /// match, ObjectiveSet > Chart On unticked). Resume stays the one selected when the menu opens.
    /// ICONS AND THE FOOTER (D-0226, his pixel menu mockup): every slab (and every button of the old menu) carries its
    /// icon of Resources/IconSet left of its words: Sticker Chart, Resume, Options, Back to Title (a house; Leave Party a
    /// door while online), Quit. A footer of button prompts (PromptBar, on a canvas of its own over the chart's) says
    /// Move, Select and Back under the model's hint line (on the old menu, at the screen's bottom), and Back alone over
    /// the Sticker Chart page, in the glyphs of the hands used last. Off: IconSet > Icons On, Footer On.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed partial class PauseMenu : MonoBehaviour
    {
        private const string CourseScene = "Greybox";
        private const string Page = "Pause";
        private const string Resume_ = "Pause_Resume", Options_ = "Pause_Options", Title_ = "Pause_Title", Quit_ = "Pause_Quit";
        private const string Chart_ = "Pause_Chart", ChartLike = "Btn_NewGame";   // D-0224: the chart's slab, a copy of the plain wide one
        private const string Recover_ = "Pause_Recover";
        private Button _recoverButton;

        public static bool IsOpen { get; private set; }

        private GameObject _root;
        private Button _resume, _optionsButton, _chartButton, _backButton, _quitButton;
        private PromptBar _prompts;          // the button-prompt footer (D-0226); null = none
        private const int PromptsSorting = 58;   // over the chart's page (57), under the key sheet and the toasts (60)
        // D-0224: the chart is the page now, and whether it was opened from the model (else from the old menu); whether
        // this scene's model has the chart's slab.
        private bool _chartPage, _chartFromModel, _chartOnModel;
        private OptionsPanel _options;

        private PlayerInput _input; private ShoulderCamera _camera;
        private bool _inputWasOn, _cameraWasOn;
        private float _timeScale = 1f;

        // ---- on the menu model (D-0204)
        private MenuModel _model;           // this scene's copy of the menu model; null = the old menu
        private MenuDriver _driver;
        private MenuOptions _modelOptions;  // Options on the model; null = the old panel over it
        private bool _onModel;              // this pause is on the model
        private bool _modelFailed;          // the model could not be had in this scene: not tried again until the next
        private GameObject _modelCanvas;    // the few flat words over the model: its heading and its hint
        private TMPro.TextMeshProUGUI _heading, _hint;
        private Vector2 _hintAnchor;        // the model's Anchor_Hint: the footer sits under it (D-0226)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            IsOpen = false;
            ResetFoldoutFocus();
            if (FindFirstObjectByType<PauseMenu>() != null) return;
            var go = new GameObject("PauseMenu");
            DontDestroyOnLoad(go);
            go.AddComponent<PauseMenu>();
        }

        private void Awake()
        {
            Build();
            _options = OptionsPanel.Create(transform, 56);
            _prompts = PromptBar.Make(transform, "PausePrompts", PromptsSorting);
        }

        private void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_boxOpen && _boxView != null) { _boxView.Close(); _boxOpen = false; RestorePlayState(); IsOpen = false; }
            if (_foldoutOpen) { HideFoldout(); RestorePlayState(); IsOpen = false; }
        }

        /// <summary>A new scene starts unpaused (Back to Title and Restart load one). The model went with the old scene.</summary>
        private void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (_leaving) { CloseBox(); _leaving = false; }   // back to the title: it starts with a clock and a mouse of its own
            bool interruptedFoldout = _foldoutOpen || _boxOpen;
            if (_boxOpen) { if (_boxView != null) _boxView.Close(); _boxOpen = false; RestorePlayState(); }
            if (_foldoutOpen) { HideFoldout(); RestorePlayState(); }
            _mapFromBox = false;
            if (_options.IsOpen) _options.Close();
            _root.SetActive(false);
            HideModel();
            StickerChart.ClosePage(); _chartPage = false;
            if (_prompts != null) _prompts.Hide();
            if (_model != null) Destroy(_model.gameObject);
            _model = null; _modelOptions = null; _modelFailed = false; _chartOnModel = false;
            IsOpen = false;
            if (!interruptedFoldout) AudioListener.pause = false;
            _input = null; _camera = null;
        }

        private void Update()
        {
            if (CreditsRoll.Blocking) return;   // the credits take Esc / B themselves (from Options)
            if (AdBreaks.Showing) return;       // D-0400: Back to Title's ad break is under way; the menu waits with it
            var k = Keyboard.current; var pad = Gamepad.current;
            bool press = (k != null && k.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            if (_foldoutOpen) { ReadFoldout(k, pad, press); return; }
            if (_boxOpen) { ReadBox(k, pad); return; }   // D-0576
            if (ReadBoxKeys(k, pad)) return;
            bool readMap = k != null && k.mKey.wasPressedThisFrame;
            if (!IsOpen && readMap && HouseMapState.ActiveGameplay && CanReadFoldout() && CanPause(true))
            {
                Open(true);
                return;
            }
            if (IsOpen)
            {
                if (readMap && !_chartPage && !_options.IsOpen && (!_onModel || _model.Page == Page) && CanReadFoldout())
                {
                    OpenFoldout(false);
                    return;
                }
                // The Sticker Chart's page (D-0224): Esc, Start or B come back to the pause page. (Not Backspace: the model's
                // driver, on again in this same frame, would read it as its own Back and resume the game.)
                if (_chartPage)
                {
                    if (!StickerChart.OnPage) { BackFromChart(); return; }   // it closed itself (a party began)
                    if (press || (pad != null && pad.buttonEast.wasPressedThisFrame))
                    {
                        UiAudio.Play(UiAudio.Kind.Back);
                        StickerChart.ClosePage();
                        BackFromChart();
                    }
                    return;
                }
                // Options handles its own way back; B steps back from the pause menu too.
                if (_options.IsOpen) return;
                if (press || (pad != null && pad.buttonEast.wasPressedThisFrame))
                {
                    if (_onModel && _model != null && _model.Page != Page) { UiAudio.Play(UiAudio.Kind.Back); ToPause(Options_); }   // from Options on the model: back to the pause page
                    else Resume();
                }
                return;
            }
            if (press && CanPause()) { if (LidIsPause) OpenAt(ToyBoxView.Side.Paused); else Open(); }
        }

        private static bool CanPause(bool forFoldout = false)
        {
            if ((GameMode.Current != GameMode.Mode.Play && !(forFoldout && GameMode.Current == GameMode.Mode.FirstPerson)) || TitleMenu.IsOpen || Opening.Playing || KeyHelp.IsOpen || DebugConsole.IsOpen) return false;
            var player = GameObject.Find("Player");
            if (Time.timeScale <= 0f || player == null) return false;
            var cam = PlayerSlot.RigFor(player.transform);   // that player's own rig (D-0276)
            return cam == null || !cam.MenuHeld;   // the garage menu keeps Start for driving out
        }

        private void Open(bool directFoldout = false)
        {
            IsOpen = true;
            _cursorBeforePause = Cursor.lockState;
            _cursorWasVisible = Cursor.visible;
            _audioWasPaused = AudioListener.pause;
            var player = GameObject.Find("Player");
            _boxPlayer = player;
            _input = player != null ? player.GetComponent<PlayerInput>() : null;
            _camera = PlayerSlot.RigFor(player != null ? player.transform : null);   // that player's own rig (D-0276)
            _inputWasOn = _input != null && _input.enabled;
            _cameraWasOn = _camera != null && _camera.enabled;
            if (_input != null) _input.enabled = false;
            if (_camera != null) _camera.enabled = false;   // its OnDisable frees the mouse (its Camera keeps drawing: the model is stacked on it)
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            _timeScale = Time.timeScale;
            if (!NetSession.Online) { Time.timeScale = 0f; AudioListener.pause = true; }   // online the game goes on for the others (D-0111)
            MenuKit.EnsureEventSystem();
            if (_wantsBox.HasValue)
            {
                bool pause = _wantsBox.Value == ToyBoxView.Side.Paused;
                if (OpenBox(_wantsBox.Value, !pause)) return;
                if (!pause) { Resume(); return; }   // the pause itself must open: the slabs, then
            }
            else if (directFoldout) { OpenFoldout(true); return; }
            _onModel = HaveModel();
            UiAudio.Play(UiAudio.Kind.Open);
            UiAudio.Hush();
            if (_onModel) { ShowModel(); return; }
            if (_backLabel != null) _backLabel.text = NetSession.Online ? "Leave Party" : "Back to Title";
            ChartButton();
            ShowOld();
            EventSystem.current?.SetSelectedGameObject(_resume.gameObject);
        }

        /// <summary>The old menu on the screen: its buttons' icons for their words as they are now (D-0226), its footer.</summary>
        private void ShowOld()
        {
            _root.SetActive(true);
            _recoverButton.gameObject.SetActive(!NetSession.Online);
            _recoverButton.interactable = CanRecover();
            if (_mapButton != null) _mapButton.gameObject.SetActive(CanReadFoldout());
            MenuIcons.OnButton(_chartButton, IconSet.StickerChart);
            MenuIcons.OnButton(_resume, IconSet.Resume);
            MenuIcons.OnButton(_optionsButton, IconSet.Options);
            MenuIcons.OnButton(_backButton, NetSession.Online ? IconSet.LeaveParty : IconSet.Title);
            MenuIcons.OnButton(_quitButton, IconSet.Quit);
            if (_prompts != null) { _prompts.AtBottom(); _prompts.Show(PromptBar.Prompts.All); }
        }

        private void Resume()
        {
            if (AdBreaks.Showing) return;   // D-0400
            if (_chartPage) { StickerChart.ClosePage(); _chartPage = false; }
            _root.SetActive(false);
            HideModel();
            if (_prompts != null) _prompts.Hide();
            IsOpen = false;
            UiAudio.Play(UiAudio.Kind.Back);
            RestorePlayState();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private bool CanRecover() => !NetSession.Online && Driving.Vehicle == null && _input != null
            && _input.TryGetComponent(out Respawn spawn) && !spawn.Busy
            && !Opening.Playing && !StarGot.TakesScreen && !HouseCarry.Arriving;

        private void ReturnToCheckpoint()
        {
            if (!CanRecover()) return;
            var spawn = _input.GetComponent<Respawn>();
            Resume();
            spawn.Reset();
        }

        private void RestorePlayState()
        {
            Time.timeScale = _timeScale;
            AudioListener.pause = _audioWasPaused;
            if (_input != null && _inputWasOn) _input.enabled = true;
            if (_camera != null && _cameraWasOn) _camera.enabled = true;
            Cursor.lockState = _cursorBeforePause;
            Cursor.visible = _cursorWasVisible;
        }

        private void OpenOptions()
        {
            _root.SetActive(false);
            if (_prompts != null) _prompts.Hide();     // the old Options panel has its own hint line
            _options.Open(() =>
            {
                ShowOld();
                EventSystem.current?.SetSelectedGameObject(_optionsButton.gameObject);
            });
        }

        /// <summary>The course reloads to its title; the Workshop has none, so it goes to the course's.</summary>
        private TMPro.TMP_Text _backLabel;   // "Leave Party" while online (D-0121)

        private void BackToTitle()
        {
            if (NetSession.Online) { IsOpen = false; _root.SetActive(false); HideModel(); if (_prompts != null) _prompts.Hide(); NetSession.Leave(); return; }   // leave the party, then the title (D-0111)
            if (AdBreaks.Showing) return;   // D-0400: the ad break first (the game stays paused under the menu), then the title
            var active = SceneManager.GetActiveScene();
            int index = active.buildIndex; bool here = active.name == CourseScene;
            AdBreaks.Between(() =>
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                GameMode.ResetQuietly();
                if (here) SceneManager.LoadScene(index); else SceneManager.LoadScene(CourseScene);
            });
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ on the menu model (D-0204)

        /// <summary>This scene's model, made at the first pause on the game camera and dressed with the pause page (and
        /// Options). False when there is none to have: the old menu shows.</summary>
        private bool HaveModel()
        {
            Camera game = _camera != null ? _camera.View : PlayerSlot.ViewFor(_input);   // no rig: the view that player sees (D-0276)
            if (_model != null && _model.Under != game) { Destroy(_model.gameObject); _model = null; _modelOptions = null; }   // the game camera changed (a party's): a new one on it
            if (_model != null) return game != null && game.rect.width >= 0.999f && game.rect.height >= 0.999f;
            if (_modelFailed || game == null || !game.isActiveAndEnabled) return false;
            Rect view = game.rect;      // a party sharing the screen (D-0110): the model would only draw in the first player's part of it
            if (view.width < 0.999f || view.height < 0.999f) return false;
            _model = MenuModel.Spawn(game, null);
            string missing = null;
            if (_model != null && !_model.MakePage(Page, out missing)) { Debug.LogWarning("PauseMenu: the old pause menu shows (" + missing + ").", _model); Destroy(_model.gameObject); _model = null; }
            if (_model == null) { _modelFailed = true; return false; }
            // The Sticker Chart's slab (D-0224), above Resume: made here, so the prefab's Made Controls need no new row.
            _chartOnModel = _model.AddSlab(Chart_, ChartLike, Page, new Vector2(0f, Objectives.Set.chartSlabUp)) != null;
            if (!_chartOnModel && Objectives.Set.chartOn) Debug.LogWarning("PauseMenu: no Sticker Chart slab (the model has no " + ChartLike + " to copy); the chart still opens with Tab.", _model);
            _mapOnModel = _model.AddSlab(FoldoutSlab, ChartLike, Page, new Vector2(0f, FoldoutSlabY)) != null;
            _model.AddSlab(Recover_, ChartLike, Page, new Vector2(0f, -0.56f));
            _modelOptions = MenuOptions.Make(_model);      // null: Options opens the old panel over the paused game
            _model.Show(false);
            if (_driver == null)
            {
                _driver = gameObject.AddComponent<MenuDriver>();
                _driver.OwnerTakesEsc = true;       // Esc, Start and B are read here, first in the frame
                _driver.Chosen += OnChosen; _driver.Back += OnBack; _driver.Moved += OnMoved;
                _driver.Stepped += (control, way) => { if (_modelOptions != null) _modelOptions.Step(control, way); };
            }
            _driver.enabled = false;
            _driver.Bind(_model);
            if (_driver.Darts != null)
            {
                _driver.Darts.Swapped += () => { UiAudio.Play(UiAudio.Kind.Select); ShowHint(); };
                _driver.Darts.Reloaded += () => { UiAudio.Play(UiAudio.Kind.Select); ShowHint(); };   // the hint names the ammo loaded (D-0201)
            }
            BuildModelCanvas();
            return true;
        }

        /// <summary>The model on the screen with the pause page, its words as they are now, <paramref name="select"/>
        /// selected (null: Resume).</summary>
        private void ShowModel(string select = null)
        {
            if (_chartOnModel)
            {
                ObjectiveSet set = Objectives.Set;
                string stars = Objectives.Format(set.endCardFormat, Objectives.StarCount, Objectives.StarTotal);
                _model.SetWords(Chart_, set.chartSlabWords, string.IsNullOrEmpty(stars) ? null : stars);
                _model.SetHidden(Chart_, !StickerChart.CanOpen(true));
            }
            if (_mapOnModel)
            {
                _model.SetWords(FoldoutSlab, FoldoutTitle);
                _model.SetHidden(FoldoutSlab, !CanReadFoldout());
            }
            _model.SetWords(Resume_, "Resume");
            _model.SetWords(Recover_, "Return to checkpoint", Driving.Vehicle != null ? "Exit the vehicle first" : "Keep your collected progress");
            _model.SetHidden(Recover_, NetSession.Online);
            _model.SetUsable(Recover_, CanRecover());
            _model.SetWords(Options_, "Options");
            _model.SetWords(Title_, NetSession.Online ? "Leave Party" : "Back to Title", NetSession.Online ? null : "progress keeps from the last save point");
            _model.SetWords(Quit_, "Quit");
            _model.SetHidden(Quit_, TitleMenu.InBrowser);   // D-0399: no Quit in a browser (GamePix's rules)
            _model.Show(true);
            _modelCanvas.SetActive(true);
            _driver.enabled = true;
            ToPause(select);
        }

        private void HideModel()
        {
            if (_model != null) _model.Show(false);
            if (_driver != null) _driver.enabled = false;
            if (_modelCanvas != null) _modelCanvas.SetActive(false);
            if (_prompts != null && _onModel) _prompts.Hide();
        }

        /// <summary>The pause page, with <paramref name="select"/> selected (null: Resume; the Sticker Chart's slab is above
        /// it, D-0224, so the page's own first pick is no longer Resume).</summary>
        private void ToPause(string select)
        {
            _model.ShowPage(Page);
            if (select == null) select = Resume_;
            if (_model.TryGet(select, out MenuModel.Control c) && c.Shown) _model.Selected = c;
            _heading.text = "<b>PAUSED</b>";
            ShowHint();
            // D-0226: the slabs' icons (their words are set and their page is up), and the footer under the hint.
            MenuIcons.OnSlab(_model, Chart_, IconSet.StickerChart);
            MenuIcons.OnSlab(_model, Resume_, IconSet.Resume);
            MenuIcons.OnSlab(_model, Options_, IconSet.Options);
            MenuIcons.OnSlab(_model, Title_, NetSession.Online ? IconSet.LeaveParty : IconSet.Title);
            MenuIcons.OnSlab(_model, Quit_, IconSet.Quit);
            ShowPrompts(PromptBar.Prompts.All);
        }

        /// <summary>The footer under the model's hint line (D-0226).</summary>
        private void ShowPrompts(PromptBar.Prompts which)
        {
            if (_prompts == null) return;
            _prompts.UnderHint(_hintAnchor);
            _prompts.Show(which);
        }

        private void ShowHint()
        {
            if (_hint == null || _driver == null || _model == null) return;
            _hint.text = _model.Page == MenuOptions.Page ? _driver.HintLine("Esc / B goes back", MenuOptions.HintMore) : _driver.HintLine("Esc / Start resumes");
        }

        /// <summary>Options on the model: its page, the options as they are now.</summary>
        private void ToOptions()
        {
            _modelOptions.Open();
            _model.ShowPage(MenuOptions.Page);
            _heading.text = "<b>OPTIONS</b>";
            ShowHint();
            ShowPrompts(PromptBar.Prompts.All);
        }

        private static void OnMoved() => UiAudio.Play(UiAudio.Kind.Select);

        /// <summary>The model's driver says a control was chosen.</summary>
        private void OnChosen(string control)
        {
            switch (control)
            {
                case Resume_: Resume(); break;      // Resume plays Back itself (Esc too)
                case Recover_: ReturnToCheckpoint(); break;
                case FoldoutSlab: if (CanReadFoldout()) OpenFoldout(false); break;
                case Chart_: OpenChart(true); break;
                case Options_:
                    UiAudio.Play(UiAudio.Kind.Click);
                    if (_modelOptions != null) { ToOptions(); break; }
                    // Without its slabs, the old Options panel over the paused game: the model hides while it is up and comes back with Options selected.
                    HideModel();
                    _options.Open(() => { if (!IsOpen || _model == null) return; _model.Show(true); _modelCanvas.SetActive(true); _driver.enabled = true; ToPause(Options_); UiAudio.Hush(); });
                    break;
                case Title_: UiAudio.Play(UiAudio.Kind.Confirm); BackToTitle(); break;
                case Quit_: UiAudio.Play(UiAudio.Kind.Click); Quit(); break;
                case MenuOptions.Back: UiAudio.Play(UiAudio.Kind.Back); ToPause(Options_); break;
                default:
                    if (_modelOptions != null && MenuOptions.Owns(control)) { UiAudio.Play(UiAudio.Kind.Click); _modelOptions.Choose(control); }
                    break;
            }
        }

        /// <summary>Backspace (Esc, Start and B are read in Update).</summary>
        private void OnBack()
        {
            if (_model != null && _model.Page != Page) { UiAudio.Play(UiAudio.Kind.Back); ToPause(Options_); }
            else Resume();
        }

        // ------------------------------------------------------------------ the Sticker Chart's page (D-0224)

        /// <summary>The Sticker Chart as the page over the paused game: the menu (the model, or the old canvas) goes while
        /// it is up. Nothing when the chart cannot open now.</summary>
        private void OpenChart(bool fromModel)
        {
            if (!StickerChart.OpenPage()) return;
            UiAudio.Play(UiAudio.Kind.Click);
            if (fromModel) HideModel();
            else _root.SetActive(false);
            _chartPage = true;
            _chartFromModel = fromModel;
            // The footer over the chart (D-0226): Back only, at the screen's bottom (the chart's card keeps clear of it).
            if (_prompts != null) { _prompts.AtBottom(); _prompts.Show(PromptBar.Prompts.Back); }
        }

        /// <summary>Back from the chart: the pause page again, the chart's slab (or button) selected.</summary>
        private void BackFromChart()
        {
            _chartPage = false;
            if (_chartFromModel && _model != null) { ShowModel(Chart_); return; }
            ChartButton();
            ShowOld();
            EventSystem.current?.SetSelectedGameObject(_chartButton != null && _chartButton.gameObject.activeSelf ? _chartButton.gameObject : _resume.gameObject);
        }

        /// <summary>The old menu's chart button: there only while the chart can open, its words the asset's.</summary>
        private void ChartButton()
        {
            if (_chartButton == null) return;
            _chartButton.gameObject.SetActive(StickerChart.CanOpen(true));
            var label = _chartButton.GetComponentInChildren<TMPro.TMP_Text>();
            if (label != null) label.text = Objectives.Set.chartSlabWords;
        }

        /// <summary>The heading and the hint over the model, at its Anchor_Title and Anchor_Hint (canvas pixels from the
        /// middle of a 1080-high screen, as the model is drawn). Made once; the model's places are the same every scene.</summary>
        private void BuildModelCanvas()
        {
            if (_modelCanvas == null)
            {
                _modelCanvas = new GameObject("PauseModelCanvas", typeof(RectTransform));
                _modelCanvas.transform.SetParent(transform, false);
                var canvas = _modelCanvas.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 55;
                var scaler = _modelCanvas.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1f;
                _heading = MenuKit.Text("Heading", _modelCanvas.transform, "<b>PAUSED</b>", 72, new Vector2(0.5f, 0.5f), new Vector2(900, 100));
                _hint = MenuKit.Text("Hint", _modelCanvas.transform, "", 20, new Vector2(0.5f, 0.5f), new Vector2(1500, 30)); HintRotator.On(_hint);   // D-0405: one tip at a time
                _hint.alpha = 0.6f;
                _modelCanvas.SetActive(false);
            }
            ((RectTransform)_heading.transform).anchoredPosition = _model.Point("Anchor_Title", out Vector2 top) ? top : new Vector2(0f, 400f);
            _hintAnchor = _model.Point("Anchor_Hint", out Vector2 bottom) ? bottom : new Vector2(0f, -500f);
            // D-0226: the footer goes under the hint place; the hint moves up a little to make room.
            ((RectTransform)_hint.transform).anchoredPosition = _hintAnchor + new Vector2(0f, _prompts != null ? _prompts.HintLift : 0f);
        }

        // ------------------------------------------------------------------ building the canvas
        private void Build()
        {
            _root = new GameObject("PauseCanvas", typeof(RectTransform));
            _root.transform.SetParent(transform, false);
            var canvas = _root.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 55;
            var scaler = _root.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            _root.AddComponent<GraphicRaycaster>();
            MenuKit.Rect("Dim", _root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>().color = new Color(0.03f, 0.03f, 0.06f, 0.72f);
            MenuKit.Text("Title", _root.transform, "<b>PAUSED</b>", 72, new Vector2(0.5f, 0.7f), new Vector2(900, 100));

            float y = 0.55f;
            // The Sticker Chart (D-0224) above Resume; the rest a row lower than before.
            _chartButton = MenuKit.Button(_root.transform, "Sticker Chart", new Vector2(0.5f, y), 0f, 380f, 40f, () => OpenChart(false)); y -= 0.065f;
            UiSound.On(_chartButton).Press = UiAudio.Kind.None;   // OpenChart plays Click itself
            _resume = MenuKit.Button(_root.transform, "Resume", new Vector2(0.5f, y), 0f, 380f, 40f, Resume); y -= 0.065f;
            UiSound.On(_resume).Press = UiAudio.Kind.None;   // Resume plays Back itself (Esc too)
            _recoverButton = MenuKit.Button(_root.transform, "Return to checkpoint", new Vector2(0.5f, y), 0f, 480f, 40f, ReturnToCheckpoint); y -= 0.065f;
            _optionsButton = MenuKit.Button(_root.transform, "Options", new Vector2(0.5f, y), 0f, 380f, 40f, OpenOptions); y -= 0.065f;
            _backButton = MenuKit.Button(_root.transform, "Back to Title", new Vector2(0.5f, y), 0f, 380f, 40f, BackToTitle);
            UiSound.On(_backButton).Press = UiAudio.Kind.Confirm; y -= 0.065f;
            _backLabel = _backButton.GetComponentInChildren<TMPro.TMP_Text>();
            _quitButton = MenuKit.Button(_root.transform, "Quit", new Vector2(0.5f, y), 0f, 380f, 40f, Quit);
            if (TitleMenu.InBrowser) { _quitButton.gameObject.SetActive(false); y += 0.065f; }   // D-0399: no Quit in a browser; the map takes its place
            _mapButton = MenuKit.Button(_root.transform, FoldoutTitle, new Vector2(0.5f, y - 0.065f), 0f, 380f, 40f, () => { if (CanReadFoldout()) OpenFoldout(false); });
            UiSound.On(_mapButton).Press = UiAudio.Kind.None;
            MenuKit.Text("Hint", _root.transform, "Esc / Start to resume · progress keeps from the last save point", 22, new Vector2(0.5f, 0.05f), new Vector2(1000, 40)).alpha = 0.6f;
            _root.SetActive(false);
        }
    }
}
