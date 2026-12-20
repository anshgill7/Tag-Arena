using System.Collections.Generic;
using System.Runtime.InteropServices;
using TagGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace TagGame
{
    public class MenuFlowUI : MonoBehaviour
    {
        public enum MenuScreen
        {
            None,
            StartScreen,
            MainMenu,
            PlaySelect,
            Settings,
            HowToPlay,
            OfflineMapSelect,
            OfflineDifficultySelect,
            OfflineRoleSelect,
            OnlineModeSelect,
            OnlineHostOrJoin,
            OnlineHostSetup,
            OnlineJoinRoom,
            OnlineLobby
        }

        private Font uiFont;
        private GameObject rootPanel;
        private UIToast globalToast;
        private UITooltip globalTooltip;

        private GameObject startScreenPanel;
        private Text pressAnyKeyText;
        private Shadow titleGlowShadow;

        private GameObject mainMenuPanel;
        private Text recordsStripText;
        private Text statBestValText, statWinsValText, statFastValText;

        private GameObject playSelectPanel;
        private Text playSelectNoticeText;

        private GameObject settingsPanel;
        private int activeSettingsTab;
        private readonly Image[] settingsTabBgs = new Image[4];
        private readonly GameObject[] settingsTabPanels = new GameObject[4];
        private Slider settingsSensitivitySlider;
        private Text settingsSensitivityValueText;
        private UIToggle settingsInvertYToggle;
        private Slider settingsMasterSlider, settingsMusicSlider, settingsSfxSlider;
        private Text settingsMasterValText, settingsMusicValText, settingsSfxValText;
        private Text settingsResValText;
        private UIToggle settingsFullscreenToggle;
        private Slider settingsFovSlider, settingsShakeSlider, settingsHudScaleSlider;
        private Text settingsFovValText, settingsShakeValText, settingsHudScaleValText, settingsColorblindValText;
        private UIToggle settingsReduceMotionToggle, settingsReduceFlashingToggle, settingsSubtitlesToggle;
        private Text settingsStatusText;
        private readonly Dictionary<GameAction, Text> keybindButtonTexts = new Dictionary<GameAction, Text>();
        private readonly Dictionary<GameAction, Image> keybindButtonImages = new Dictionary<GameAction, Image>();
        private GameAction? waitingRebindAction;
        private bool rebindSkipFrame;
        private GameObject howToPlayPanel;
        private int activeHowToTab;
        private readonly Image[] howToTabBgs = new Image[4];
        private Text howToCardTitleText;
        private Text howToCardBodyText;
        private Image howToCardIcon;
        private Text howToKeyBadgesText;
        private GameObject quitConfirmOverlay;
        private GameObject roomClosedOverlay;
        private Text roomClosedBodyText;

        // Stage 2: Offline Tag Setup
        private GameObject offlineMapPanel;
        private GameObject offlineDifficultyPanel;
        private GameObject offlineRolePanel;
        private Image offlineNeonBtnBg, offlineWarehouseBtnBg, offlineAtriumBtnBg;
        private Text offlineNeonBestText, offlineWarehouseBestText, offlineAtriumBestText;
        private Image offlineEasyBtnBg, offlineMediumBtnBg, offlineHardBtnBg;
        private Image offlineRunnerBtnBg, offlineChaserBtnBg;
        private Text offlineDiffSummaryText;
        private Text offlineRoleSummaryText;

        private ArenaMap selectedOfflineMap = ArenaMap.NeonArena;
        private DifficultyLevel selectedOfflineDifficulty = DifficultyLevel.Normal;
        private PlayerRole selectedOfflineRole = PlayerRole.Runner;

        // Stage 3: Online Lobbies
        private GameObject onlineModePanel;
        private GameObject onlineHostOrJoinPanel;
        private Text onlineHostOrJoinHeaderText;
        private Text onlineHostOrJoinSubText;

        private GameObject onlineHostSetupPanel;
        private Text onlineHostSetupHeaderText;
        private Image hostMapNeonBg, hostMapWarehouseBg, hostMapAtriumBg, hostMapMegaBg;
        private GameObject hostMapMegaBtnObj;
        private GameObject hostTimeLimitSection;
        private Image hostTime2Bg, hostTime3Bg, hostTime5Bg;
        private GameObject hostFreezeCountsBox;
        private Text hostChaserCountText, hostRunnerCountText, hostTotalCountText;
        private Text hostSetupStatusText;
        private Button hostCreateRoomBtn;

        private GameObject onlineJoinPanel;
        private Text onlineJoinHeaderText;
        private InputField onlineJoinCodeInput;
        private Text onlineJoinErrorText;
        private Button onlineJoinSubmitBtn;
        private RectTransform onlineJoinSpinnerRt;
        private GameObject onlineJoinSpinnerObj;

        private struct LobbyPlayerSlot
        {
            public GameObject root;
            public Image avatarCircle;
            public Text nameText;
            public Image crownIcon;
            public Image readyIcon;
            public Text pingText;
            public float popTimer;
            public bool wasActive;
        }

        private GameObject onlineLobbyPanel;
        private Text lobbyTitleText;
        private Text lobbyCodeText;
        private Text copyCodeBtnText;
        private Text lobbyConfigSummaryText;
        private Text lobbyPlayerCountText;
        private readonly LobbyPlayerSlot[] lobbyPlayerSlots = new LobbyPlayerSlot[12];
        private Text lobbyActionStatusText;
        private Button lobbyPrimaryActionBtn;
        private Text lobbyPrimaryActionBtnText;
        private Image lobbyPrimaryActionBtnBg;
        private GameObject lobbyHostControlsRow;
        private GameObject lobbyCycleTimeBtnObj;
        private RectTransform lobbyCycleMapBtnRt;

        private GameMode selectedOnlineMode = GameMode.Classic1v1;
        private ArenaMap selectedOnlineMap = ArenaMap.NeonArena;
        private int selectedOnlineTimeLimit = 120;
        private int selectedFreezeChasers = 1;
        private int selectedFreezeRunners = 2;
        private float copyFeedbackTimer;
        private bool networkEventsBound;

        private readonly Stack<MenuScreen> screenHistory = new Stack<MenuScreen>();
        private MenuScreen currentScreen = MenuScreen.None;
        private bool hasPassedStartScreen;
        private float startScreenInputGuard;

        public MenuScreen CurrentScreen => currentScreen;
        public bool IsVisible => rootPanel != null && rootPanel.activeSelf;

        private void Awake()
        {
            BuildUI();
            BindNetworkEvents();
        }

        private void OnDestroy()
        {
            if (networkEventsBound && NetworkMatchManager.Instance != null)
            {
                NetworkMatchManager.Instance.OnLobbyEntered -= HandleLobbyEntered;
                NetworkMatchManager.Instance.OnLobbyError -= HandleLobbyError;
                NetworkMatchManager.Instance.OnLobbyStateChanged -= HandleLobbyStateChanged;
                NetworkMatchManager.Instance.OnRoomClosedByHost -= HandleRoomClosedByHost;
            }
        }

        private void BindNetworkEvents()
        {
            if (networkEventsBound || NetworkMatchManager.Instance == null) return;
            NetworkMatchManager.Instance.OnLobbyEntered += HandleLobbyEntered;
            NetworkMatchManager.Instance.OnLobbyError += HandleLobbyError;
            NetworkMatchManager.Instance.OnLobbyStateChanged += HandleLobbyStateChanged;
            NetworkMatchManager.Instance.OnRoomClosedByHost += HandleRoomClosedByHost;
            networkEventsBound = true;
        }

        public void ShowInitialOrMainMenu()
        {
            if (rootPanel == null) BuildUI();
            BindNetworkEvents();

            rootPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (quitConfirmOverlay != null) quitConfirmOverlay.SetActive(false);
            if (roomClosedOverlay != null) roomClosedOverlay.SetActive(false);
            screenHistory.Clear();

            if (!hasPassedStartScreen)
            {
                ShowScreen(MenuScreen.StartScreen, pushHistory: false);
            }
            else
            {
                ShowScreen(MenuScreen.MainMenu, pushHistory: false);
            }
        }

        public void OpenOfflineMapSelect()
        {
            if (rootPanel == null) BuildUI();
            rootPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            screenHistory.Clear();
            screenHistory.Push(MenuScreen.MainMenu);
            screenHistory.Push(MenuScreen.PlaySelect);
            if (selectedOfflineMap == ArenaMap.MegaCompound) selectedOfflineMap = ArenaMap.NeonArena;
            ShowScreen(MenuScreen.OfflineMapSelect, pushHistory: false);
        }

        public void HideMenu()
        {
            if (globalTooltip != null) globalTooltip.Hide();
            if (quitConfirmOverlay != null) quitConfirmOverlay.SetActive(false);
            if (roomClosedOverlay != null) roomClosedOverlay.SetActive(false);
            if (rootPanel != null) rootPanel.SetActive(false);
            currentScreen = MenuScreen.None;
        }

        private void Update()
        {
            if (!IsVisible) return;

            if (currentScreen == MenuScreen.StartScreen)
            {
                bool reduce = UITheme.Current != null && UITheme.Current.reduceMotion;
                if (pressAnyKeyText != null)
                {
                    float pulse = reduce ? 1f : (0.42f + 0.58f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f)));
                    Color c = pressAnyKeyText.color;
                    c.a = pulse;
                    pressAnyKeyText.color = c;
                }
                if (titleGlowShadow != null && !reduce)
                {
                    float g = 0.45f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.2f));
                    Color sc = UITheme.Current.primary;
                    sc.a = g;
                    titleGlowShadow.effectColor = sc;
                }

                if (startScreenInputGuard > 0f)
                {
                    startScreenInputGuard -= Time.unscaledDeltaTime;
                    return;
                }

                if (WasAnyStartInputPressed())
                {
                    hasPassedStartScreen = true;
                    PlayClickSfx();
                    ShowScreen(MenuScreen.MainMenu, pushHistory: false);
                }
                return;
            }

            if (waitingRebindAction.HasValue)
            {
                if (rebindSkipFrame)
                {
                    rebindSkipFrame = false;
                    return;
                }

                if (KeyBindings.TryCaptureNextInput(out string code, out bool cancelled))
                {
                    GameAction action = waitingRebindAction.Value;
                    KeyBindings.SetBinding(action, code);
                    waitingRebindAction = null;
                    PlayClickSfx();
                    RefreshSettingsUI();
                    if (settingsStatusText != null)
                        settingsStatusText.text = $"{KeyBindings.GetActionLabel(action)} bound to [{KeyBindings.GetDisplayName(action)}]";
                }
                else if (cancelled)
                {
                    waitingRebindAction = null;
                    PlayClickSfx();
                    RefreshSettingsUI();
                    if (settingsStatusText != null)
                        settingsStatusText.text = "Rebind cancelled.";
                }
                return;
            }

            if (currentScreen == MenuScreen.OnlineJoinRoom && onlineJoinSpinnerObj != null)
            {
                bool connecting = NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.IsConnecting;
                onlineJoinSpinnerObj.SetActive(connecting);
                if (connecting && onlineJoinSpinnerRt != null && !UITheme.Current.reduceMotion)
                {
                    onlineJoinSpinnerRt.Rotate(0f, 0f, -240f * Time.unscaledDeltaTime);
                }
            }

            if (currentScreen == MenuScreen.OnlineLobby)
            {
                if (copyFeedbackTimer > 0f)
                {
                    copyFeedbackTimer -= Time.unscaledDeltaTime;
                    if (copyFeedbackTimer <= 0f && copyCodeBtnText != null)
                        copyCodeBtnText.text = "COPY / SHARE";
                }
                RefreshOnlineLobbyUI();
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (roomClosedOverlay != null && roomClosedOverlay.activeSelf)
                {
                    CloseRoomClosedModal();
                }
                else if (quitConfirmOverlay != null && quitConfirmOverlay.activeSelf)
                {
                    CloseQuitConfirm();
                }
                else if (currentScreen == MenuScreen.OnlineLobby)
                {
                    LeaveOnlineLobby();
                }
                else if (currentScreen != MenuScreen.MainMenu)
                {
                    GoBack();
                }
            }
        }

        private bool WasAnyStartInputPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame
                || mouse.rightButton.wasPressedThisFrame
                || mouse.middleButton.wasPressedThisFrame))
            {
                return true;
            }

            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) return true;

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                var controls = pad.allControls;
                for (int i = 0; i < controls.Count; i++)
                {
                    if (controls[i] is ButtonControl btn && btn.wasPressedThisFrame) return true;
                }
            }

            return false;
        }

        private void ShowScreen(MenuScreen target, bool pushHistory)
        {
            if (pushHistory && currentScreen != MenuScreen.None && currentScreen != target)
            {
                screenHistory.Push(currentScreen);
            }

            currentScreen = target;
            waitingRebindAction = null;
            if (globalTooltip != null) globalTooltip.Hide();
            if (quitConfirmOverlay != null) quitConfirmOverlay.SetActive(false);

            if (startScreenPanel != null) startScreenPanel.SetActive(target == MenuScreen.StartScreen);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(target == MenuScreen.MainMenu);
            if (playSelectPanel != null) playSelectPanel.SetActive(target == MenuScreen.PlaySelect);
            if (settingsPanel != null) settingsPanel.SetActive(target == MenuScreen.Settings);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(target == MenuScreen.HowToPlay);
            if (offlineMapPanel != null) offlineMapPanel.SetActive(target == MenuScreen.OfflineMapSelect);
            if (offlineDifficultyPanel != null) offlineDifficultyPanel.SetActive(target == MenuScreen.OfflineDifficultySelect);
            if (offlineRolePanel != null) offlineRolePanel.SetActive(target == MenuScreen.OfflineRoleSelect);
            if (onlineModePanel != null) onlineModePanel.SetActive(target == MenuScreen.OnlineModeSelect);
            if (onlineHostOrJoinPanel != null) onlineHostOrJoinPanel.SetActive(target == MenuScreen.OnlineHostOrJoin);
            if (onlineHostSetupPanel != null) onlineHostSetupPanel.SetActive(target == MenuScreen.OnlineHostSetup);
            if (onlineJoinPanel != null) onlineJoinPanel.SetActive(target == MenuScreen.OnlineJoinRoom);
            if (onlineLobbyPanel != null) onlineLobbyPanel.SetActive(target == MenuScreen.OnlineLobby);

            if (target == MenuScreen.StartScreen)
            {
                startScreenInputGuard = 0.2f;
            }
            else if (target == MenuScreen.MainMenu)
            {
                RefreshRecordsStrip();
            }
            else if (target == MenuScreen.PlaySelect)
            {
                if (playSelectNoticeText != null) playSelectNoticeText.text = "";
            }
            else if (target == MenuScreen.Settings)
            {
                RefreshSettingsUI();
            }
            else if (target == MenuScreen.HowToPlay)
            {
                RefreshHowToPlayUI();
            }
            else if (target == MenuScreen.OfflineMapSelect)
            {
                SelectOfflineMap(selectedOfflineMap);
            }
            else if (target == MenuScreen.OfflineDifficultySelect)
            {
                RefreshOfflineDifficultyUI();
            }
            else if (target == MenuScreen.OfflineRoleSelect)
            {
                RefreshOfflineRoleUI();
            }
            else if (target == MenuScreen.OnlineHostOrJoin)
            {
                RefreshOnlineHostOrJoinUI();
            }
            else if (target == MenuScreen.OnlineHostSetup)
            {
                RefreshOnlineHostSetupUI();
            }
            else if (target == MenuScreen.OnlineJoinRoom)
            {
                RefreshOnlineJoinUI();
            }
            else if (target == MenuScreen.OnlineLobby)
            {
                RefreshOnlineLobbyUI();
            }
        }

        private void GoBack()
        {
            if (TagAudio.Instance != null) TagAudio.Instance.PlayUiBack();
            if (screenHistory.Count > 0)
            {
                MenuScreen prev = screenHistory.Pop();
                ShowScreen(prev, pushHistory: false);
            }
            else if (currentScreen == MenuScreen.MainMenu)
            {
                ShowScreen(MenuScreen.StartScreen, pushHistory: false);
            }
            else
            {
                ShowScreen(MenuScreen.MainMenu, pushHistory: false);
            }
        }

        private void RefreshRecordsStrip()
        {
            if (GameManager.Instance == null) return;
            GameManager gm = GameManager.Instance;
            string fast = gm.FastestCatchTime > 0f ? $"{gm.FastestCatchTime:F1}s" : "--";
            if (recordsStripText != null)
                recordsStripText.text = $"BEST: {gm.BestScore}   •   WINS: {gm.TotalWins}/{gm.TotalMatches}   •   FASTEST: {fast}";
            if (statBestValText != null) statBestValText.text = gm.BestScore.ToString();
            if (statWinsValText != null) statWinsValText.text = $"{gm.TotalWins}/{gm.TotalMatches}";
            if (statFastValText != null) statFastValText.text = fast;
        }

        private void OpenQuitConfirm()
        {
            PlayClickSfx();
            if (quitConfirmOverlay != null) quitConfirmOverlay.SetActive(true);
        }

        private void CloseQuitConfirm()
        {
            PlayClickSfx();
            if (quitConfirmOverlay != null) quitConfirmOverlay.SetActive(false);
        }

        private void ConfirmQuit()
        {
            PlayClickSfx();
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        }

        private void PlayClickSfx()
        {
            if (TagAudio.Instance != null) TagAudio.Instance.PlayUiClick();
        }

        private void BuildUI()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            rootPanel = new GameObject("MenuFlowRoot");
            rootPanel.transform.SetParent(transform, false);
            RectTransform rootRt = rootPanel.AddComponent<RectTransform>();
            StretchFull(rootRt);

            BuildStartScreen();
            BuildMainMenuScreen();
            BuildPlaySelectScreen();
            BuildSettingsScreen();
            BuildHowToPlayScreen();
            BuildOfflineMapScreen();
            BuildOfflineDifficultyScreen();
            BuildOfflineRoleScreen();
            BuildOnlineModeSelectScreen();
            BuildOnlineHostOrJoinScreen();
            BuildOnlineHostSetupScreen();
            BuildOnlineJoinScreen();
            BuildOnlineLobbyScreen();
            BuildQuitConfirmModal();
            BuildRoomClosedModal();
            globalToast = UIKit.CreateToast(rootPanel.transform);
            globalTooltip = UIKit.CreateTooltip(rootPanel.transform);
        }

        private void BuildStartScreen()
        {
            UITheme theme = UITheme.Current;
            startScreenPanel = CreateFullScreenContainer("StartScreenPanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.42f));

            GameObject card = CreateCard("StartTitleCard", startScreenPanel.transform,
                new Vector2(0.5f, 0.54f), new Vector2(860f, 330f),
                theme.surface, theme.primary);
            CreateAccentBar("TopGlow", card.transform, new Vector2(0.5f, 0.992f), new Vector2(820f, 5f), theme.primary);

            Text title = CreateText("GameTitle", card.transform, "TAG ARENA", 76, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.67f), new Vector2(780f, 96f));
            titleGlowShadow = title.gameObject.AddComponent<Shadow>();
            titleGlowShadow.effectColor = new Color(theme.primary.r, theme.primary.g, theme.primary.b, 0.72f);
            titleGlowShadow.effectDistance = new Vector2(0f, -4f);

            CreateAccentBar("TitleDivider", card.transform, new Vector2(0.5f, 0.46f), new Vector2(280f, 3f), theme.primary);
            CreateText("Subtitle", card.transform, "CYBER PARKOUR CHASE & FREEZE ARENA", 19, FontStyle.Bold, theme.primary,
                new Vector2(0.5f, 0.34f), new Vector2(720f, 34f));

            pressAnyKeyText = CreateText("PressAnyKeyText", startScreenPanel.transform, "PRESS ANY KEY TO START", 30, FontStyle.Bold,
                theme.textPrimary, new Vector2(0.5f, 0.21f), new Vector2(720f, 52f));
            CreateText("PressHintText", startScreenPanel.transform, "Press any key, click, or tap anywhere", 17, FontStyle.Normal,
                theme.textMuted, new Vector2(0.5f, 0.15f), new Vector2(600f, 30f));

            MenuScreenAnimator anim = startScreenPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>());
        }

        private void BuildMainMenuScreen()
        {
            UITheme theme = UITheme.Current;
            mainMenuPanel = CreateFullScreenContainer("MainMenuPanel", rootPanel.transform, new Color(0f, 0f, 0f, 0f));
            mainMenuPanel.GetComponent<Image>().raycastTarget = false;

            CreateAccentBar("LeftEdgeGlow", mainMenuPanel.transform, new Vector2(0.003f, 0.5f), new Vector2(8f, 1080f), theme.primary);

            GameObject sidebar = CreateCard("MainMenuCard", mainMenuPanel.transform,
                new Vector2(0.205f, 0.5f), new Vector2(580f, 880f),
                theme.surface, theme.borderGlow);
            CreateAccentBar("TopBar", sidebar.transform, new Vector2(0.5f, 0.996f), new Vector2(540f, 5f), theme.primary);

            Text title = CreateText("MenuTitle", sidebar.transform, "TAG ARENA", 48, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.91f), new Vector2(500f, 60f));
            Shadow shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(theme.primary.r, theme.primary.g, theme.primary.b, 0.55f);
            shadow.effectDistance = new Vector2(0f, -3f);

            CreateText("MenuSub", sidebar.transform, "MAIN MENU", 15, FontStyle.Bold, theme.primary,
                new Vector2(0.5f, 0.85f), new Vector2(460f, 24f));

            // 3 Stat Chips (Best / Wins / Fastest)
            statBestValText = CreateStatChip(sidebar.transform, "BEST SCORE", "0", theme.warning, new Vector2(0.205f, 0.765f));
            statWinsValText = CreateStatChip(sidebar.transform, "WINS", "0/0", theme.success, new Vector2(0.50f, 0.765f));
            statFastValText = CreateStatChip(sidebar.transform, "FASTEST", "--", theme.primary, new Vector2(0.795f, 0.765f));

            Button playBtn = CreateButtonWithIcon("PlayBtn", sidebar.transform, "PLAY", 26, UIIconId.Play,
                new Vector2(0.5f, 0.615f), new Vector2(480f, 74f), theme.GetButtonFill(UIButtonVariant.Success),
                "Start an Offline Tag match vs AI or join an Online lobby");
            playBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.PlaySelect, pushHistory: true); });

            Button settingsBtn = CreateButtonWithIcon("SettingsBtn", sidebar.transform, "SETTINGS", 21, UIIconId.Settings,
                new Vector2(0.5f, 0.49f), new Vector2(480f, 60f), theme.surfaceRaised,
                "Configure Controls, Audio, Video & Gameplay preferences");
            settingsBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.Settings, pushHistory: true); });

            Button howToPlayBtn = CreateButtonWithIcon("HowToPlayBtn", sidebar.transform, "HOW TO PLAY", 21, UIIconId.Help,
                new Vector2(0.5f, 0.385f), new Vector2(480f, 60f), theme.surfaceRaised,
                "Learn Runner, Chaser, Tag Freeze rules & your custom controls");
            howToPlayBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.HowToPlay, pushHistory: true); });

            Button quitBtn = CreateButtonWithIcon("QuitBtn", sidebar.transform, "QUIT", 21, UIIconId.Quit,
                new Vector2(0.5f, 0.265f), new Vector2(480f, 56f), theme.GetButtonFill(UIButtonVariant.Danger),
                "Exit Tag Arena");
            quitBtn.onClick.AddListener(OpenQuitConfirm);

            Button backBtn = CreateButtonWithIcon("BackToStartBtn", sidebar.transform, "BACK TO TITLE", 17, UIIconId.Back,
                new Vector2(0.5f, 0.115f), new Vector2(280f, 46f), theme.GetButtonFill(UIButtonVariant.Ghost));
            backBtn.onClick.AddListener(GoBack);

            // Version badge in bottom-right corner
            string ver = string.IsNullOrEmpty(Application.version) ? "1.0.0" : Application.version;
            Text verTxt = CreateText("VersionText", mainMenuPanel.transform, $"v{ver}  •  TAG ARENA", 15, FontStyle.Bold,
                theme.textMuted, new Vector2(0.91f, 0.032f), new Vector2(300f, 28f));
            verTxt.alignment = TextAnchor.MiddleRight;

            MenuScreenAnimator anim = mainMenuPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(sidebar.GetComponent<RectTransform>(), playBtn.gameObject);
            anim.RegisterStaggerItem(playBtn.GetComponent<RectTransform>());
            anim.RegisterStaggerItem(settingsBtn.GetComponent<RectTransform>());
            anim.RegisterStaggerItem(howToPlayBtn.GetComponent<RectTransform>());
            anim.RegisterStaggerItem(quitBtn.GetComponent<RectTransform>());
            anim.RegisterStaggerItem(backBtn.GetComponent<RectTransform>());
        }

        private Text CreateStatChip(Transform parent, string label, string value, Color accent, Vector2 anchor)
        {
            UITheme theme = UITheme.Current;
            GameObject chip = CreateCard("Chip_" + label, parent, anchor, new Vector2(154f, 68f), theme.surfaceRaised, accent);
            CreateAccentBar("ChipTop", chip.transform, new Vector2(0.5f, 0.96f), new Vector2(124f, 3f), accent);
            CreateText("ChipLbl", chip.transform, label, 12, FontStyle.Bold, theme.textMuted, new Vector2(0.5f, 0.72f), new Vector2(142f, 20f));
            return CreateText("ChipVal", chip.transform, value, 21, FontStyle.Bold, accent, new Vector2(0.5f, 0.32f), new Vector2(142f, 30f));
        }

        private Button CreateButtonWithIcon(string objName, Transform parent, string label, int fontSize, UIIconId iconId, Vector2 anchor, Vector2 size, Color bgColor, string tooltip = null)
        {
            Button btn = CreateButton(objName, parent, label, fontSize, anchor, size, bgColor);
            if (iconId != UIIconId.None)
            {
                float dim = Mathf.Clamp(size.y * 0.46f, 20f, 30f);
                Image ic = UIKit.CreateIcon("BtnIcon", btn.transform, iconId, new Vector2(0f, 0.5f), new Vector2(dim, dim), UITheme.Current.textPrimary);
                ic.GetComponent<RectTransform>().anchoredPosition = new Vector2(34f, 0f);
                Text lbl = btn.GetComponentInChildren<Text>();
                if (lbl != null) lbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(12f, 0f);
            }
            if (!string.IsNullOrEmpty(tooltip))
            {
                UITooltipTrigger tt = btn.gameObject.AddComponent<UITooltipTrigger>();
                tt.tooltipText = tooltip;
            }
            return btn;
        }

        private void BuildPlaySelectScreen()
        {
            UITheme theme = UITheme.Current;
            playSelectPanel = CreateFullScreenContainer("PlaySelectPanel", rootPanel.transform, theme.backdrop);

            GameObject card = CreateCard("PlaySelectCard", playSelectPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(920f, 590f),
                theme.surface, theme.borderGlow);
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(880f, 5f), theme.primary);

            CreateText("PlayHeader", card.transform, "SELECT PLAY MODE", 38, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.87f), new Vector2(760f, 52f));
            CreateText("PlaySub", card.transform, "Choose solo AI Tag or online multiplayer lobbies", 18, FontStyle.Normal,
                theme.textMuted, new Vector2(0.5f, 0.785f), new Vector2(700f, 30f));

            // Offline Option Card Button
            Button offlineBtn = CreateButton("OfflineBtn", card.transform, "", 24,
                new Vector2(0.28f, 0.47f), new Vector2(380f, 265f), new Color(0.06f, 0.32f, 0.28f, 0.96f));
            CreateAccentBar("OfflineTop", offlineBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(340f, 5f), theme.success);
            UIKit.CreateIcon("OfflineIcon", offlineBtn.transform, UIIconId.Runner, new Vector2(0.5f, 0.76f), new Vector2(58f, 58f), theme.success);
            Text offTitle = CreateText("OfflineTitle", offlineBtn.transform, "OFFLINE", 34, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.48f), new Vector2(340f, 44f));
            offTitle.raycastTarget = false;
            Text offDesc = CreateText("OfflineDesc", offlineBtn.transform, "Solo Tag vs Smart AI\n3 Arenas • 3 Difficulties • Pick Role", 17, FontStyle.Normal,
                new Color(0.78f, 0.96f, 0.88f), new Vector2(0.5f, 0.22f), new Vector2(340f, 64f));
            offDesc.raycastTarget = false;
            offlineBtn.gameObject.AddComponent<UITooltipTrigger>().tooltipText = "Practice solo against AI Chaser or Runner (pausing allowed)";
            offlineBtn.onClick.AddListener(() =>
            {
                PlayClickSfx();
                if (selectedOfflineMap == ArenaMap.MegaCompound) selectedOfflineMap = ArenaMap.NeonArena;
                ShowScreen(MenuScreen.OfflineMapSelect, pushHistory: true);
            });

            // Online Option Card Button
            Button onlineBtn = CreateButton("OnlineBtn", card.transform, "", 24,
                new Vector2(0.72f, 0.47f), new Vector2(380f, 265f), new Color(0.18f, 0.16f, 0.46f, 0.96f));
            CreateAccentBar("OnlineTop", onlineBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(340f, 5f), theme.freezeAccent);
            UIKit.CreateIcon("OnlineIcon", onlineBtn.transform, UIIconId.Sonar, new Vector2(0.5f, 0.76f), new Vector2(58f, 58f), theme.freezeAccent);
            Text onTitle = CreateText("OnlineTitle", onlineBtn.transform, "ONLINE", 34, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.48f), new Vector2(340f, 44f));
            onTitle.raycastTarget = false;
            Text onDesc = CreateText("OnlineDesc", onlineBtn.transform, "Host or Join with Room Code\nTag (2P) & Tag Freeze (Up to 12P)", 17, FontStyle.Normal,
                new Color(0.86f, 0.84f, 1f), new Vector2(0.5f, 0.22f), new Vector2(340f, 64f));
            onDesc.raycastTarget = false;
            onlineBtn.gameObject.AddComponent<UITooltipTrigger>().tooltipText = "Create a private room code or join friends online";
            onlineBtn.onClick.AddListener(() =>
            {
                PlayClickSfx();
                BindNetworkEvents();
                ShowScreen(MenuScreen.OnlineModeSelect, pushHistory: true);
            });

            playSelectNoticeText = CreateText("PlayNotice", card.transform, "", 17, FontStyle.Bold,
                theme.warning, new Vector2(0.5f, 0.20f), new Vector2(780f, 34f));

            Button backBtn = CreateButtonWithIcon("PlayBackBtn", card.transform, "BACK", 20, UIIconId.Back,
                new Vector2(0.5f, 0.10f), new Vector2(220f, 50f), theme.surfaceRaised);
            backBtn.onClick.AddListener(GoBack);

            MenuScreenAnimator anim = playSelectPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), offlineBtn.gameObject);
        }

        private void SelectSettingsTab(int tabIdx)
        {
            activeSettingsTab = Mathf.Clamp(tabIdx, 0, 3);
            waitingRebindAction = null;
            UITheme theme = UITheme.Current;
            for (int i = 0; i < 4; i++)
            {
                if (settingsTabPanels[i] != null) settingsTabPanels[i].SetActive(i == activeSettingsTab);
                if (settingsTabBgs[i] != null)
                    settingsTabBgs[i].color = i == activeSettingsTab ? theme.GetButtonFill(UIButtonVariant.Primary) : theme.surfaceRaised;
            }
            RefreshSettingsUI();
        }

        private void RefreshSettingsUI()
        {
            if (settingsSensitivitySlider != null)
            {
                float sens = KeyBindings.GetSavedSensitivity(0.14f);
                if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
                    sens = GameManager.Instance.PlayerFps.MouseSensitivity;
                settingsSensitivitySlider.SetValueWithoutNotify(sens);
                if (settingsSensitivityValueText != null) settingsSensitivityValueText.text = $"{sens:F2}";
            }
            if (settingsInvertYToggle != null) settingsInvertYToggle.SetValueWithoutNotify(GameSettings.InvertY);

            if (settingsMasterSlider != null) settingsMasterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            if (settingsMasterValText != null) settingsMasterValText.text = $"{Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%";
            if (settingsMusicSlider != null) settingsMusicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            if (settingsMusicValText != null) settingsMusicValText.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100f)}%";
            if (settingsSfxSlider != null) settingsSfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            if (settingsSfxValText != null) settingsSfxValText.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100f)}%";

            if (settingsResValText != null)
                settingsResValText.text = $"{Screen.width} × {Screen.height}";
            if (settingsFullscreenToggle != null) settingsFullscreenToggle.SetValueWithoutNotify(Screen.fullScreen);

            if (settingsFovSlider != null) settingsFovSlider.SetValueWithoutNotify(GameSettings.FieldOfView);
            if (settingsFovValText != null) settingsFovValText.text = $"{Mathf.RoundToInt(GameSettings.FieldOfView)}°";
            if (settingsShakeSlider != null) settingsShakeSlider.SetValueWithoutNotify(GameSettings.CameraShakeIntensity);
            if (settingsShakeValText != null) settingsShakeValText.text = $"{Mathf.RoundToInt(GameSettings.CameraShakeIntensity * 100f)}%";
            if (settingsHudScaleSlider != null) settingsHudScaleSlider.SetValueWithoutNotify(GameSettings.HudScale);
            if (settingsHudScaleValText != null) settingsHudScaleValText.text = $"{Mathf.RoundToInt(GameSettings.HudScale * 100f)}%";
            if (settingsColorblindValText != null) settingsColorblindValText.text = GameSettings.Colorblind.ToString().ToUpperInvariant();
            if (settingsReduceMotionToggle != null) settingsReduceMotionToggle.SetValueWithoutNotify(GameSettings.ReduceMotion);
            if (settingsReduceFlashingToggle != null) settingsReduceFlashingToggle.SetValueWithoutNotify(GameSettings.ReduceFlashing);
            if (settingsSubtitlesToggle != null) settingsSubtitlesToggle.SetValueWithoutNotify(GameSettings.AudioSubtitles);

            foreach (GameAction action in KeyBindings.AllActions)
            {
                bool isListening = waitingRebindAction.HasValue && waitingRebindAction.Value == action;
                if (keybindButtonTexts.TryGetValue(action, out Text txt) && txt != null)
                    txt.text = isListening ? "PRESS KEY..." : KeyBindings.GetDisplayName(action);
                if (keybindButtonImages.TryGetValue(action, out Image img) && img != null)
                    img.color = isListening ? UITheme.Current.warning : UITheme.Current.surfaceRaised;
            }
        }

        private void StartRebind(GameAction action)
        {
            PlayClickSfx();
            waitingRebindAction = action;
            rebindSkipFrame = true;
            RefreshSettingsUI();
            if (settingsStatusText != null)
                settingsStatusText.text = $"Press any key or mouse button for '{KeyBindings.GetActionLabel(action)}' (ESC to cancel)";
        }

        private void OnClickResetSettingsDefaults()
        {
            PlayClickSfx();
            waitingRebindAction = null;
            GameSettings.ResetAllToDefaults();
            if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
                GameManager.Instance.PlayerFps.MouseSensitivity = KeyBindings.GetSavedSensitivity(0.14f);
            RefreshSettingsUI();
            if (settingsStatusText != null) settingsStatusText.text = "Restored all default settings & key bindings.";
            if (globalToast != null) globalToast.Show("Settings restored to defaults", UIIconId.ReadyCheck, UITheme.Current.success);
        }

        private void OnSettingsSensitivityChanged(float val)
        {
            if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
                GameManager.Instance.PlayerFps.MouseSensitivity = val;
            else
                KeyBindings.SaveSensitivity(val);
            if (settingsSensitivityValueText != null) settingsSensitivityValueText.text = $"{val:F2}";
        }

        private void CycleResolution()
        {
            PlayClickSfx();
            Resolution[] res = Screen.resolutions;
            if (res == null || res.Length == 0) return;
            int curIdx = 0;
            for (int i = 0; i < res.Length; i++)
            {
                if (res[i].width == Screen.width && res[i].height == Screen.height) { curIdx = i; break; }
            }
            Resolution next = res[(curIdx + 1) % res.Length];
            Screen.SetResolution(next.width, next.height, Screen.fullScreen);
            if (settingsResValText != null) settingsResValText.text = $"{next.width} × {next.height}";
        }

        private void CycleColorblindMode()
        {
            PlayClickSfx();
            int next = ((int)GameSettings.Colorblind + 1) % 4;
            GameSettings.Colorblind = (ColorblindMode)next;
            RefreshSettingsUI();
        }

        private void BuildSettingsScreen()
        {
            UITheme theme = UITheme.Current;
            settingsPanel = CreateFullScreenContainer("SettingsPanel", rootPanel.transform, theme.backdrop);

            GameObject card = CreateCard("SettingsCard", settingsPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(1020f, 790f),
                theme.surface, theme.borderGlow);
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.995f), new Vector2(980f, 5f), theme.primary);

            CreateText("SettingsTitle", card.transform, "SETTINGS", 36, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.935f), new Vector2(640f, 46f));

            // 4 Tab Buttons (Controls, Audio, Video, Gameplay)
            string[] tabLabels = { "CONTROLS", "AUDIO", "VIDEO", "GAMEPLAY" };
            Button firstTabBtn = null;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float x = 0.17f + i * 0.22f;
                Button tb = CreateButton("SettingsTab_" + tabLabels[i], card.transform, tabLabels[i], 17,
                    new Vector2(x, 0.855f), new Vector2(204f, 44f), theme.surfaceRaised);
                settingsTabBgs[i] = tb.GetComponent<Image>();
                tb.onClick.AddListener(() => { PlayClickSfx(); SelectSettingsTab(idx); });
                if (i == 0) firstTabBtn = tb;
            }

            // Tab Content Container
            GameObject tabRoot = new GameObject("SettingsTabRoot");
            tabRoot.transform.SetParent(card.transform, false);
            RectTransform trt = tabRoot.AddComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.485f);
            trt.sizeDelta = new Vector2(920f, 500f);

            // --- TAB 0: CONTROLS ---
            GameObject controlsTab = CreateCard("Tab_Controls", tabRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(920f, 495f), theme.surfaceRaised, theme.borderGlow);
            settingsTabPanels[0] = controlsTab;

            Text sensLabel = CreateText("SensLabel", controlsTab.transform, "MOUSE SENSITIVITY", 17, FontStyle.Bold,
                theme.primary, new Vector2(0.18f, 0.90f), new Vector2(260f, 28f));
            sensLabel.alignment = TextAnchor.MiddleLeft;
            settingsSensitivityValueText = CreateText("SensValue", controlsTab.transform, "0.14", 17, FontStyle.Bold,
                theme.textPrimary, new Vector2(0.55f, 0.90f), new Vector2(90f, 28f));
            settingsSensitivityValueText.alignment = TextAnchor.MiddleRight;
            settingsSensitivitySlider = CreateSlider("SettingsSensitivitySlider", controlsTab.transform,
                new Vector2(0.32f, 0.82f), new Vector2(520f, 22f), 0.03f, 0.50f, 0.14f);
            settingsSensitivitySlider.onValueChanged.AddListener(OnSettingsSensitivityChanged);

            CreateText("InvertYLbl", controlsTab.transform, "INVERT Y", 16, FontStyle.Bold,
                theme.primary, new Vector2(0.76f, 0.86f), new Vector2(140f, 28f));
            settingsInvertYToggle = UIKit.CreateToggle("InvertYToggle", controlsTab.transform, GameSettings.InvertY, new Vector2(0.90f, 0.86f));
            settingsInvertYToggle.OnValueChanged += v => { PlayClickSfx(); GameSettings.InvertY = v; };

            CreateText("BindsHeader", controlsTab.transform, "KEY BINDINGS  (CLICK ANY KEY TO REBIND)", 16, FontStyle.Bold,
                theme.textMuted, new Vector2(0.5f, 0.72f), new Vector2(840f, 24f));

            keybindButtonTexts.Clear();
            keybindButtonImages.Clear();
            GameAction[] actions = KeyBindings.AllActions;
            int leftCount = (actions.Length + 1) / 2;
            for (int i = 0; i < actions.Length; i++)
            {
                bool isLeft = i < leftCount;
                int row = isLeft ? i : (i - leftCount);
                float colAnchorX = isLeft ? 0.255f : 0.745f;
                float rowAnchorY = 0.61f - row * 0.108f;
                CreateEditableKeybindRow(controlsTab.transform, actions[i], colAnchorX, rowAnchorY);
            }

            // --- TAB 1: AUDIO (Master, Music & SFX live-wired to TagAudio buses) ---
            GameObject audioTab = CreateCard("Tab_Audio", tabRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(920f, 495f), theme.surfaceRaised, theme.borderGlow);
            settingsTabPanels[1] = audioTab;
            CreateText("AudioHdr", audioTab.transform, "AUDIO VOLUME", 22, FontStyle.Bold, theme.primary, new Vector2(0.5f, 0.88f), new Vector2(600f, 34f));

            CreateSettingsSliderRow(audioTab.transform, "MASTER VOLUME", 0.68f, 0f, 1f, GameSettings.MasterVolume,
                out settingsMasterSlider, out settingsMasterValText, v => { GameSettings.MasterVolume = v; settingsMasterValText.text = $"{Mathf.RoundToInt(v * 100f)}%"; });
            CreateSettingsSliderRow(audioTab.transform, "MUSIC VOLUME", 0.46f, 0f, 1f, GameSettings.MusicVolume,
                out settingsMusicSlider, out settingsMusicValText, v => { GameSettings.MusicVolume = v; settingsMusicValText.text = $"{Mathf.RoundToInt(v * 100f)}%"; });
            CreateSettingsSliderRow(audioTab.transform, "SFX & UI VOLUME", 0.24f, 0f, 1f, GameSettings.SfxVolume,
                out settingsSfxSlider, out settingsSfxValText, v => { GameSettings.SfxVolume = v; settingsSfxValText.text = $"{Mathf.RoundToInt(v * 100f)}%"; });

            // --- TAB 2: VIDEO ---
            GameObject videoTab = CreateCard("Tab_Video", tabRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(920f, 495f), theme.surfaceRaised, theme.borderGlow);
            settingsTabPanels[2] = videoTab;
            CreateText("VideoHdr", videoTab.transform, "DISPLAY", 22, FontStyle.Bold, theme.primary, new Vector2(0.5f, 0.85f), new Vector2(600f, 34f));

            CreateSettingsCycleRow(videoTab.transform, "RESOLUTION", 0.58f, out settingsResValText, CycleResolution);

            Text fsLbl = CreateText("FullscreenLbl", videoTab.transform, "FULLSCREEN", 19, FontStyle.Bold, theme.textPrimary, new Vector2(0.28f, 0.34f), new Vector2(360f, 34f));
            fsLbl.alignment = TextAnchor.MiddleLeft;
            settingsFullscreenToggle = UIKit.CreateToggle("FullscreenToggle", videoTab.transform, Screen.fullScreen, new Vector2(0.76f, 0.34f));
            settingsFullscreenToggle.OnValueChanged += v => { PlayClickSfx(); Screen.fullScreen = v; };

            // --- TAB 3: GAMEPLAY & ACCESSIBILITY (all live-wired) ---
            GameObject gameplayTab = CreateCard("Tab_Gameplay", tabRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(920f, 495f), theme.surfaceRaised, theme.borderGlow);
            settingsTabPanels[3] = gameplayTab;
            CreateText("GameplayHdr", gameplayTab.transform, "CAMERA & ACCESSIBILITY", 20, FontStyle.Bold, theme.primary, new Vector2(0.5f, 0.91f), new Vector2(600f, 30f));

            CreateSettingsSliderRow(gameplayTab.transform, "FIELD OF VIEW (FOV)", 0.78f, 60f, 105f, GameSettings.FieldOfView,
                out settingsFovSlider, out settingsFovValText, v => { GameSettings.FieldOfView = v; settingsFovValText.text = $"{Mathf.RoundToInt(v)}°"; });

            CreateSettingsSliderRow(gameplayTab.transform, "CAMERA SHAKE", 0.61f, 0f, 1f, GameSettings.CameraShakeIntensity,
                out settingsShakeSlider, out settingsShakeValText, v => { GameSettings.CameraShakeIntensity = v; settingsShakeValText.text = $"{Mathf.RoundToInt(v * 100f)}%"; });

            CreateSettingsSliderRow(gameplayTab.transform, "HUD SCALE", 0.44f, 0.80f, 1.25f, GameSettings.HudScale,
                out settingsHudScaleSlider, out settingsHudScaleValText, v => { GameSettings.HudScale = v; settingsHudScaleValText.text = $"{Mathf.RoundToInt(v * 100f)}%"; });

            CreateSettingsCycleRow(gameplayTab.transform, "COLORBLIND COLORS", 0.27f, out settingsColorblindValText, CycleColorblindMode);

            // Bottom row: 3 compact accessibility toggles (Reduce Motion, Reduce Flashing, Audio Subtitles)
            CreateText("RmLbl", gameplayTab.transform, "REDUCE MOTION", 14, FontStyle.Bold, theme.textPrimary, new Vector2(0.14f, 0.14f), new Vector2(180f, 24f));
            settingsReduceMotionToggle = UIKit.CreateToggle("ReduceMotionToggle", gameplayTab.transform, GameSettings.ReduceMotion, new Vector2(0.14f, 0.065f));
            settingsReduceMotionToggle.OnValueChanged += v => { PlayClickSfx(); GameSettings.ReduceMotion = v; };

            CreateText("RfLbl", gameplayTab.transform, "REDUCE FLASHING", 14, FontStyle.Bold, theme.textPrimary, new Vector2(0.50f, 0.14f), new Vector2(190f, 24f));
            settingsReduceFlashingToggle = UIKit.CreateToggle("ReduceFlashingToggle", gameplayTab.transform, GameSettings.ReduceFlashing, new Vector2(0.50f, 0.065f));
            settingsReduceFlashingToggle.OnValueChanged += v => { PlayClickSfx(); GameSettings.ReduceFlashing = v; };

            CreateText("SubLbl", gameplayTab.transform, "AUDIO SUBTITLES", 14, FontStyle.Bold, theme.textPrimary, new Vector2(0.86f, 0.14f), new Vector2(190f, 24f));
            settingsSubtitlesToggle = UIKit.CreateToggle("SubtitlesToggle", gameplayTab.transform, GameSettings.AudioSubtitles, new Vector2(0.86f, 0.065f));
            settingsSubtitlesToggle.OnValueChanged += v => { PlayClickSfx(); GameSettings.AudioSubtitles = v; };

            settingsStatusText = CreateText("SettingsStatusText", card.transform, "All changes save automatically.",
                16, FontStyle.Bold, theme.warning, new Vector2(0.5f, 0.14f), new Vector2(860f, 28f));

            Button resetBtn = CreateButton("ResetDefaultsBtn", card.transform, "RESET DEFAULTS", 18,
                new Vector2(0.32f, 0.068f), new Vector2(250f, 48f), new Color(0.28f, 0.20f, 0.38f));
            resetBtn.onClick.AddListener(OnClickResetSettingsDefaults);

            Button backBtn = CreateButtonWithIcon("SettingsBackBtn", card.transform, "BACK", 19, UIIconId.Back,
                new Vector2(0.68f, 0.068f), new Vector2(250f, 48f), theme.surfaceRaised);
            backBtn.onClick.AddListener(GoBack);

            SelectSettingsTab(0);
            MenuScreenAnimator anim = settingsPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), firstTabBtn != null ? firstTabBtn.gameObject : backBtn.gameObject);
        }

        private void CreateSettingsSliderRow(Transform parent, string label, float anchorY, float min, float max, float initial, out Slider slider, out Text valText, UnityEngine.Events.UnityAction<float> onChanged)
        {
            UITheme theme = UITheme.Current;
            Text lbl = CreateText("Lbl_" + label, parent, label, 18, FontStyle.Bold, theme.textPrimary, new Vector2(0.28f, anchorY + 0.055f), new Vector2(400f, 28f));
            lbl.alignment = TextAnchor.MiddleLeft;
            valText = CreateText("Val_" + label, parent, "", 18, FontStyle.Bold, theme.primary, new Vector2(0.84f, anchorY + 0.055f), new Vector2(140f, 28f));
            valText.alignment = TextAnchor.MiddleRight;
            slider = CreateSlider("Slider_" + label, parent, new Vector2(0.50f, anchorY - 0.03f), new Vector2(780f, 24f), min, max, initial);
            slider.onValueChanged.AddListener(onChanged);
        }

        private void CreateSettingsCycleRow(Transform parent, string label, float anchorY, out Text valText, UnityEngine.Events.UnityAction onCycle)
        {
            UITheme theme = UITheme.Current;
            Text lbl = CreateText("Lbl_" + label, parent, label, 19, FontStyle.Bold, theme.textPrimary, new Vector2(0.28f, anchorY), new Vector2(360f, 34f));
            lbl.alignment = TextAnchor.MiddleLeft;
            Button btn = CreateButton("Cycle_" + label, parent, "DEFAULT", 17, new Vector2(0.75f, anchorY), new Vector2(260f, 44f), theme.GetButtonFill(UIButtonVariant.Primary));
            valText = btn.GetComponentInChildren<Text>();
            btn.onClick.AddListener(onCycle);
        }

        private void CreateEditableKeybindRow(Transform parent, GameAction action, float centerAnchorX, float anchorY)
        {
            Text actionTxt = CreateText("Action_" + action, parent, KeyBindings.GetActionLabel(action), 17, FontStyle.Normal,
                new Color(0.86f, 0.91f, 0.97f), new Vector2(centerAnchorX - 0.105f, anchorY), new Vector2(210f, 32f));
            actionTxt.alignment = TextAnchor.MiddleLeft;

            Button bindBtn = CreateButton("BindBtn_" + action, parent, KeyBindings.GetDisplayName(action), 15,
                new Vector2(centerAnchorX + 0.115f, anchorY), new Vector2(165f, 34f), new Color(0.14f, 0.20f, 0.31f));
            GameAction captured = action;
            bindBtn.onClick.AddListener(() => StartRebind(captured));

            keybindButtonTexts[action] = bindBtn.GetComponentInChildren<Text>();
            keybindButtonImages[action] = bindBtn.GetComponent<Image>();
        }

        private Slider CreateSlider(string objName, Transform parent, Vector2 anchor, Vector2 size, float minVal, float maxVal, float defaultVal)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(go.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.16f, 0.21f, 0.30f, 1f);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRt.offsetMin = new Vector2(5f, 0f);
            fillAreaRt.offsetMax = new Vector2(-5f, 0f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillArea.transform, false);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.color = new Color(0.15f, 0.85f, 1f, 1f);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.sizeDelta = new Vector2(10f, 0f);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(10f, 0f);
            handleAreaRt.offsetMax = new Vector2(-10f, 0f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleArea.transform, false);
            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.color = Color.white;
            RectTransform handleRt = handleObj.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(20f, 24f);

            Slider slider = go.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.value = defaultVal;
            return slider;
        }

        private void SelectHowToTab(int tabIdx)
        {
            activeHowToTab = Mathf.Clamp(tabIdx, 0, 3);
            UITheme theme = UITheme.Current;
            for (int i = 0; i < 4; i++)
            {
                if (howToTabBgs[i] != null)
                    howToTabBgs[i].color = i == activeHowToTab ? theme.GetButtonFill(UIButtonVariant.Primary) : theme.surfaceRaised;
            }
            RefreshHowToPlayUI();
        }

        private void RefreshHowToPlayUI()
        {
            if (howToCardTitleText == null || howToCardBodyText == null) return;
            UITheme theme = UITheme.Current;

            string moveKeys = $"{KeyBindings.GetDisplayName(GameAction.MoveForward)}/{KeyBindings.GetDisplayName(GameAction.MoveLeft)}/{KeyBindings.GetDisplayName(GameAction.MoveBack)}/{KeyBindings.GetDisplayName(GameAction.MoveRight)}";
            string sprintKey = KeyBindings.GetDisplayName(GameAction.Sprint);
            string jumpKey = KeyBindings.GetDisplayName(GameAction.Jump);
            string tagKey = KeyBindings.GetDisplayName(GameAction.TagCatch);
            string abilityKey = KeyBindings.GetDisplayName(GameAction.AbilityInteract);
            string dashKey = KeyBindings.GetDisplayName(GameAction.FrostDash);
            string sonarKey = KeyBindings.GetDisplayName(GameAction.GlobalSonar);
            string pauseKey = KeyBindings.GetDisplayName(GameAction.Pause);

            if (activeHowToTab == 0)
            {
                howToCardTitleText.text = "RUNNER — SURVIVE & SCORE";
                howToCardTitleText.color = theme.runner;
                if (howToCardIcon != null) { howToCardIcon.sprite = UISpriteFactory.GetIcon(UIIconId.Runner); howToCardIcon.color = theme.runner; }
                howToCardBodyText.text =
                    "• Outrun the Chaser until the round timer hits 00:00.\n" +
                    "• Collect gold coins (+100 pts each) while looping around pillars & ramps.\n" +
                    "• Use blue Jump Pads for rapid high-ground escapes.\n" +
                    "• Break line of sight and avoid getting trapped in dead-end corners.";
                if (howToKeyBadgesText != null)
                    howToKeyBadgesText.text = $"[{moveKeys}] MOVE    •    [{sprintKey}] SPRINT    •    [{jumpKey}] JUMP / VAULT";
            }
            else if (activeHowToTab == 1)
            {
                howToCardTitleText.text = "CHASER — HUNT & TAG";
                howToCardTitleText.color = theme.chaser;
                if (howToCardIcon != null) { howToCardIcon.sprite = UISpriteFactory.GetIcon(UIIconId.Chaser); howToCardIcon.color = theme.chaser; }
                howToCardBodyText.text =
                    "• Close the distance and tag the Runner when your crosshair turns red.\n" +
                    "• Cut off escape routes instead of chasing straight behind.\n" +
                    "• Grab glowing ability pickups: Speed Surge, Snare Trap, and Tracker Pulse.\n" +
                    "• Faster catches earn huge time-bonus points!";
                if (howToKeyBadgesText != null)
                    howToKeyBadgesText.text = $"[{tagKey}] TAG RUNNER    •    [{abilityKey}] USE PICKUP ABILITY";
            }
            else if (activeHowToTab == 2)
            {
                howToCardTitleText.text = "TAG FREEZE — TEAM SURVIVAL (UP TO 12P)";
                howToCardTitleText.color = theme.freezeAccent;
                if (howToCardIcon != null) { howToCardIcon.sprite = UISpriteFactory.GetIcon(UIIconId.Snowflake); howToCardIcon.color = theme.freezeAccent; }
                howToCardBodyText.text =
                    "• No time limit — Chasers win once every Runner is frozen.\n" +
                    "• Runners: Hold interact near frozen teammates to thaw them & use Hiding Pods!\n" +
                    $"• Chasers: [{dashKey}] Frost Dash bursts forward (1.8s, 7s CD).\n" +
                    $"• Chasers: [{sonarKey}] Global Sonar reveals all unfrozen Runners (4.5s, 12s CD).";
                if (howToKeyBadgesText != null)
                    howToKeyBadgesText.text = $"[{abilityKey}] UNFREEZE / POD    •    [{dashKey}] FROST DASH    •    [{sonarKey}] GLOBAL SONAR";
            }
            else
            {
                howToCardTitleText.text = "YOUR ACTIVE KEY BINDINGS";
                howToCardTitleText.color = theme.primary;
                if (howToCardIcon != null) { howToCardIcon.sprite = UISpriteFactory.GetIcon(UIIconId.Settings); howToCardIcon.color = theme.primary; }
                howToCardBodyText.text =
                    $"• Movement: [{moveKeys}]   |   Sprint: [{sprintKey}]   |   Jump / Vault: [{jumpKey}]\n" +
                    $"• Tag / Freeze: [{tagKey}]   |   Ability / Interact / Unfreeze: [{abilityKey}]\n" +
                    $"• Frost Dash: [{dashKey}]   |   Global Sonar: [{sonarKey}]   |   Pause: [ESC] / [{pauseKey}]\n" +
                    "• Customize any binding anytime in Settings → Controls.";
                if (howToKeyBadgesText != null)
                    howToKeyBadgesText.text = "LIVE SYNCED WITH YOUR SETTINGS";
            }
        }

        private void BuildHowToPlayScreen()
        {
            UITheme theme = UITheme.Current;
            howToPlayPanel = CreateFullScreenContainer("HowToPlayPanel", rootPanel.transform, theme.backdrop);

            GameObject card = CreateCard("HowToPlayCard", howToPlayPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(920f, 640f),
                theme.surface, theme.borderGlow);
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(880f, 5f), theme.primary);

            CreateText("HowToTitle", card.transform, "HOW TO PLAY", 36, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.91f), new Vector2(720f, 48f));

            string[] tabs = { "RUNNER", "CHASER", "TAG FREEZE", "CONTROLS" };
            Button firstTab = null;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float x = 0.175f + i * 0.216f;
                Button tb = CreateButton("HowToTab_" + tabs[i], card.transform, tabs[i], 16,
                    new Vector2(x, 0.805f), new Vector2(186f, 44f), theme.surfaceRaised);
                howToTabBgs[i] = tb.GetComponent<Image>();
                tb.onClick.AddListener(() => { PlayClickSfx(); SelectHowToTab(idx); });
                if (i == 0) firstTab = tb;
            }

            GameObject contentBox = CreateCard("HowToContentBox", card.transform,
                new Vector2(0.5f, 0.48f), new Vector2(820f, 340f),
                theme.surfaceRaised, theme.borderGlow);

            howToCardIcon = UIKit.CreateIcon("HowToIcon", contentBox.transform, UIIconId.Runner,
                new Vector2(0.10f, 0.80f), new Vector2(46f, 46f), theme.runner);
            howToCardTitleText = CreateText("HowToCardTitle", contentBox.transform, "", 24, FontStyle.Bold, theme.runner,
                new Vector2(0.55f, 0.80f), new Vector2(650f, 36f));
            howToCardTitleText.alignment = TextAnchor.MiddleLeft;

            howToCardBodyText = CreateText("HowToBody", contentBox.transform, "", 19, FontStyle.Normal, theme.textPrimary,
                new Vector2(0.5f, 0.45f), new Vector2(740f, 175f));
            howToCardBodyText.alignment = TextAnchor.MiddleLeft;

            GameObject keyStrip = CreateCard("HowToKeyStrip", contentBox.transform,
                new Vector2(0.5f, 0.12f), new Vector2(760f, 42f),
                theme.surface, theme.primary);
            howToKeyBadgesText = CreateText("HowToKeyBadges", keyStrip.transform, "", 15, FontStyle.Bold,
                theme.warning, new Vector2(0.5f, 0.5f), new Vector2(730f, 30f));

            Button backBtn = CreateButtonWithIcon("HowToBackBtn", card.transform, "BACK", 20, UIIconId.Back,
                new Vector2(0.5f, 0.095f), new Vector2(220f, 50f), theme.surfaceRaised);
            backBtn.onClick.AddListener(GoBack);

            SelectHowToTab(0);
            MenuScreenAnimator anim = howToPlayPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), firstTab != null ? firstTab.gameObject : backBtn.gameObject);
        }

        // --- Stage 2: Offline Tag Setup Screens ---

        private string GetMapDisplayName(ArenaMap map)
        {
            switch (map)
            {
                case ArenaMap.NeonArena: return "Neon Arena";
                case ArenaMap.CargoWarehouse: return "Cargo Warehouse";
                case ArenaMap.CyberAtrium: return "Cyber Atrium";
                case ArenaMap.MegaCompound: return "Mega Compound";
                default: return map.ToString();
            }
        }

        private string GetDifficultyDisplayName(DifficultyLevel diff)
        {
            switch (diff)
            {
                case DifficultyLevel.Easy: return "Easy";
                case DifficultyLevel.Normal: return "Medium";
                case DifficultyLevel.Hard: return "Hard";
                default: return diff.ToString();
            }
        }

        private void SelectOfflineMap(ArenaMap map)
        {
            if (map == ArenaMap.MegaCompound) map = ArenaMap.NeonArena;
            selectedOfflineMap = map;
            if (MapManager.Instance != null) MapManager.Instance.SelectMap(map);

            if (offlineNeonBestText != null) offlineNeonBestText.text = $"BEST: {GameSettings.GetMapBestScore(ArenaMap.NeonArena)}";
            if (offlineWarehouseBestText != null) offlineWarehouseBestText.text = $"BEST: {GameSettings.GetMapBestScore(ArenaMap.CargoWarehouse)}";
            if (offlineAtriumBestText != null) offlineAtriumBestText.text = $"BEST: {GameSettings.GetMapBestScore(ArenaMap.CyberAtrium)}";

            Color activeColor = new Color(0.08f, 0.46f, 0.38f, 1f);
            Color idleColor = UITheme.Current.surfaceRaised;
            if (offlineNeonBtnBg != null) offlineNeonBtnBg.color = map == ArenaMap.NeonArena ? activeColor : idleColor;
            if (offlineWarehouseBtnBg != null) offlineWarehouseBtnBg.color = map == ArenaMap.CargoWarehouse ? activeColor : idleColor;
            if (offlineAtriumBtnBg != null) offlineAtriumBtnBg.color = map == ArenaMap.CyberAtrium ? activeColor : idleColor;
        }

        private void SelectOfflineDifficulty(DifficultyLevel diff)
        {
            selectedOfflineDifficulty = diff;
            RefreshOfflineDifficultyUI();
        }

        private void RefreshOfflineDifficultyUI()
        {
            if (offlineDiffSummaryText != null)
            {
                offlineDiffSummaryText.text = $"MODE: TAG (OFFLINE)   •   MAP: {GetMapDisplayName(selectedOfflineMap).ToUpperInvariant()}";
            }

            Color activeColor = new Color(0.10f, 0.56f, 0.44f, 1f);
            Color idleColor = new Color(0.13f, 0.17f, 0.25f, 1f);
            if (offlineEasyBtnBg != null) offlineEasyBtnBg.color = selectedOfflineDifficulty == DifficultyLevel.Easy ? activeColor : idleColor;
            if (offlineMediumBtnBg != null) offlineMediumBtnBg.color = selectedOfflineDifficulty == DifficultyLevel.Normal ? activeColor : idleColor;
            if (offlineHardBtnBg != null) offlineHardBtnBg.color = selectedOfflineDifficulty == DifficultyLevel.Hard ? activeColor : idleColor;
        }

        private void SelectOfflineRole(PlayerRole role)
        {
            selectedOfflineRole = role;
            RefreshOfflineRoleUI();
        }

        private void RefreshOfflineRoleUI()
        {
            if (offlineRoleSummaryText != null)
            {
                offlineRoleSummaryText.text =
                    $"MAP: {GetMapDisplayName(selectedOfflineMap).ToUpperInvariant()}   •   DIFFICULTY: {GetDifficultyDisplayName(selectedOfflineDifficulty).ToUpperInvariant()}";
            }

            Color runnerOn = new Color(0.10f, 0.52f, 0.78f, 1f);
            Color chaserOn = new Color(0.76f, 0.24f, 0.26f, 1f);
            Color idleColor = new Color(0.13f, 0.17f, 0.25f, 1f);
            if (offlineRunnerBtnBg != null) offlineRunnerBtnBg.color = selectedOfflineRole == PlayerRole.Runner ? runnerOn : idleColor;
            if (offlineChaserBtnBg != null) offlineChaserBtnBg.color = selectedOfflineRole == PlayerRole.Chaser ? chaserOn : idleColor;
        }

        private void StartOfflineMatch()
        {
            PlayClickSfx();
            if (NetworkMatchManager.Instance != null) NetworkMatchManager.Instance.Disconnect();
            if (MapManager.Instance != null) MapManager.Instance.SelectMap(selectedOfflineMap);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetMode(GameMode.Classic1v1);
                GameManager.Instance.SetDifficulty(selectedOfflineDifficulty);
                GameManager.Instance.StartMatch(selectedOfflineRole == PlayerRole.Runner);
            }
        }

        private void CreateOfflineStepIndicator(Transform parent, int activeStep, float anchorY)
        {
            UITheme theme = UITheme.Current;
            string[] labels = { "1  MAP", "2  DIFFICULTY", "3  ROLE" };
            for (int i = 0; i < 3; i++)
            {
                bool active = (i + 1) == activeStep;
                bool done = (i + 1) < activeStep;
                Color c = active ? theme.primary : (done ? theme.success : theme.textMuted);
                float x = 0.22f + i * 0.28f;
                GameObject pill = CreateCard("StepPill_" + i, parent, new Vector2(x, anchorY), new Vector2(150f, 30f),
                    active ? theme.GetButtonFill(UIButtonVariant.Primary) : theme.surfaceRaised, c);
                CreateText("StepTxt", pill.transform, labels[i], 13, FontStyle.Bold,
                    active ? theme.textPrimary : c, new Vector2(0.5f, 0.5f), new Vector2(140f, 24f));
            }
        }

        private Button CreateOfflineMapCard(Transform parent, string objName, string mapTitle, string sizeTag, string vibeTag, Color thumbColor, Vector2 anchor, out Text bestScoreText)
        {
            UITheme theme = UITheme.Current;
            Button btn = CreateButton(objName, parent, "", 18, anchor, new Vector2(540f, 114f), theme.surfaceRaised);

            // Stylized cyber thumbnail preview block on left
            GameObject thumb = CreateCard("Thumb", btn.transform, new Vector2(0.115f, 0.5f), new Vector2(92f, 84f),
                new Color(thumbColor.r * 0.35f, thumbColor.g * 0.35f, thumbColor.b * 0.35f, 1f), thumbColor);
            UIKit.CreateIcon("MapIcon", thumb.transform, UIIconId.Map, new Vector2(0.5f, 0.56f), new Vector2(36f, 36f), thumbColor);
            CreateText("SizeTag", thumb.transform, sizeTag, 12, FontStyle.Bold, theme.textPrimary, new Vector2(0.5f, 0.18f), new Vector2(84f, 18f));

            Text title = CreateText("Title", btn.transform, mapTitle, 22, FontStyle.Bold, theme.textPrimary, new Vector2(0.56f, 0.70f), new Vector2(340f, 30f));
            title.alignment = TextAnchor.MiddleLeft;
            title.raycastTarget = false;

            Text vibe = CreateText("Vibe", btn.transform, vibeTag, 14, FontStyle.Bold, thumbColor, new Vector2(0.45f, 0.32f), new Vector2(220f, 24f));
            vibe.alignment = TextAnchor.MiddleLeft;
            vibe.raycastTarget = false;

            bestScoreText = CreateText("BestScore", btn.transform, "BEST: 0", 14, FontStyle.Bold, theme.warning, new Vector2(0.84f, 0.32f), new Vector2(130f, 24f));
            bestScoreText.alignment = TextAnchor.MiddleRight;
            bestScoreText.raycastTarget = false;

            return btn;
        }

        private void AddDifficultyBars(Transform parent, int level, Color litColor)
        {
            Color dim = new Color(0.25f, 0.30f, 0.40f, 0.7f);
            for (int i = 0; i < 3; i++)
            {
                float h = 14f + i * 10f;
                GameObject bar = new GameObject("Bar_" + i);
                bar.transform.SetParent(parent, false);
                Image img = bar.AddComponent<Image>();
                img.color = i < level ? litColor : dim;
                img.raycastTarget = false;
                RectTransform rt = bar.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.08f + i * 0.025f, 0.5f);
                rt.sizeDelta = new Vector2(10f, h);
            }
        }

        private void BuildOfflineMapScreen()
        {
            UITheme theme = UITheme.Current;
            offlineMapPanel = CreateFullScreenContainer("OfflineMapPanel", rootPanel.transform, new Color(0f, 0f, 0f, 0f));
            offlineMapPanel.GetComponent<Image>().raycastTarget = false;

            GameObject card = CreateCard("OfflineMapCard", offlineMapPanel.transform,
                new Vector2(0.225f, 0.5f), new Vector2(640f, 790f),
                theme.surface, theme.success);
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.995f), new Vector2(600f, 5f), theme.success);

            CreateOfflineStepIndicator(card.transform, 1, 0.925f);
            CreateText("MapTitle", card.transform, "SELECT ARENA", 34, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.845f), new Vector2(540f, 46f));
            CreateText("MapHint", card.transform, "Live 3D arena preview • First 3 Tag maps", 16, FontStyle.Normal,
                theme.textMuted, new Vector2(0.5f, 0.78f), new Vector2(540f, 26f));

            Button neonBtn = CreateOfflineMapCard(card.transform, "OfflineMap_Neon",
                "NEON ARENA", "60×60", "FAST PARKOUR • CYBER", theme.primary,
                new Vector2(0.5f, 0.635f), out offlineNeonBestText);
            offlineNeonBtnBg = neonBtn.GetComponent<Image>();
            neonBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineMap(ArenaMap.NeonArena); });

            Button warehouseBtn = CreateOfflineMapCard(card.transform, "OfflineMap_Warehouse",
                "CARGO WAREHOUSE", "80×80", "VERTICAL COVER • SUNSET", theme.warning,
                new Vector2(0.5f, 0.465f), out offlineWarehouseBestText);
            offlineWarehouseBtnBg = warehouseBtn.GetComponent<Image>();
            warehouseBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineMap(ArenaMap.CargoWarehouse); });

            Button atriumBtn = CreateOfflineMapCard(card.transform, "OfflineMap_Atrium",
                "CYBER ATRIUM", "90×90", "MULTI-LEVEL • SYNTHWAVE", theme.freezeAccent,
                new Vector2(0.5f, 0.295f), out offlineAtriumBestText);
            offlineAtriumBtnBg = atriumBtn.GetComponent<Image>();
            atriumBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineMap(ArenaMap.CyberAtrium); });

            Button backBtn = CreateButtonWithIcon("OfflineMapBackBtn", card.transform, "BACK", 19, UIIconId.Back,
                new Vector2(0.28f, 0.105f), new Vector2(220f, 52f), theme.surfaceRaised);
            backBtn.onClick.AddListener(GoBack);

            Button nextBtn = CreateButton("OfflineMapNextBtn", card.transform, "NEXT →", 21,
                new Vector2(0.72f, 0.105f), new Vector2(220f, 52f), theme.GetButtonFill(UIButtonVariant.Success));
            nextBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.OfflineDifficultySelect, pushHistory: true); });

            MenuScreenAnimator anim = offlineMapPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), neonBtn.gameObject);
        }

        private void BuildOfflineDifficultyScreen()
        {
            UITheme theme = UITheme.Current;
            offlineDifficultyPanel = CreateFullScreenContainer("OfflineDifficultyPanel", rootPanel.transform, theme.backdrop);

            GameObject card = CreateCard("OfflineDiffCard", offlineDifficultyPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(820f, 670f),
                theme.surface, theme.success);
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(780f, 5f), theme.success);

            CreateOfflineStepIndicator(card.transform, 2, 0.92f);
            CreateText("DiffTitle", card.transform, "SELECT DIFFICULTY", 36, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.835f), new Vector2(680f, 48f));
            offlineDiffSummaryText = CreateText("DiffSummary", card.transform, "", 15, FontStyle.Bold,
                theme.primary, new Vector2(0.5f, 0.76f), new Vector2(680f, 26f));

            Button easyBtn = CreateChoiceCard("OfflineDiff_Easy", card.transform,
                "EASY", "Relaxed AI reaction & routes — great for learning maps",
                new Vector2(0.5f, 0.615f), new Vector2(660f, 94f));
            AddDifficultyBars(easyBtn.transform, 1, theme.success);
            offlineEasyBtnBg = easyBtn.GetComponent<Image>();
            easyBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineDifficulty(DifficultyLevel.Easy); });

            Button medBtn = CreateChoiceCard("OfflineDiff_Medium", card.transform,
                "MEDIUM", "Balanced chase pressure & smart ramp navigation",
                new Vector2(0.5f, 0.45f), new Vector2(660f, 94f));
            AddDifficultyBars(medBtn.transform, 2, theme.warning);
            offlineMediumBtnBg = medBtn.GetComponent<Image>();
            medBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineDifficulty(DifficultyLevel.Normal); });

            Button hardBtn = CreateChoiceCard("OfflineDiff_Hard", card.transform,
                "HARD", "Relentless pursuit with sharp reactions & pathing",
                new Vector2(0.5f, 0.285f), new Vector2(660f, 94f));
            AddDifficultyBars(hardBtn.transform, 3, theme.danger);
            offlineHardBtnBg = hardBtn.GetComponent<Image>();
            hardBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineDifficulty(DifficultyLevel.Hard); });

            Button backBtn = CreateButtonWithIcon("OfflineDiffBackBtn", card.transform, "BACK", 19, UIIconId.Back,
                new Vector2(0.30f, 0.105f), new Vector2(220f, 52f), theme.surfaceRaised);
            backBtn.onClick.AddListener(GoBack);

            Button nextBtn = CreateButton("OfflineDiffNextBtn", card.transform, "NEXT →", 21,
                new Vector2(0.70f, 0.105f), new Vector2(220f, 52f), theme.GetButtonFill(UIButtonVariant.Success));
            nextBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.OfflineRoleSelect, pushHistory: true); });

            MenuScreenAnimator anim = offlineDifficultyPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), medBtn.gameObject);
        }

        private void BuildOfflineRoleScreen()
        {
            UITheme theme = UITheme.Current;
            offlineRolePanel = CreateFullScreenContainer("OfflineRolePanel", rootPanel.transform, theme.backdrop);

            GameObject card = CreateCard("OfflineRoleCard", offlineRolePanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(880f, 620f),
                theme.surface, theme.success);
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(840f, 5f), theme.success);

            CreateOfflineStepIndicator(card.transform, 3, 0.915f);
            CreateText("RoleTitle", card.transform, "SELECT YOUR ROLE", 36, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.825f), new Vector2(740f, 48f));
            offlineRoleSummaryText = CreateText("RoleSummary", card.transform, "", 15, FontStyle.Bold,
                theme.primary, new Vector2(0.5f, 0.745f), new Vector2(740f, 26f));

            // Runner card with silhouette icon & playstyle tip
            Button runnerBtn = CreateButton("OfflineRole_Runner", card.transform, "", 24,
                new Vector2(0.28f, 0.455f), new Vector2(360f, 250f), theme.GetButtonFill(UIButtonVariant.Runner));
            offlineRunnerBtnBg = runnerBtn.GetComponent<Image>();
            CreateAccentBar("RunnerTop", runnerBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(320f, 5f), theme.runner);
            UIKit.CreateIcon("RunnerSilhouette", runnerBtn.transform, UIIconId.Runner, new Vector2(0.5f, 0.76f), new Vector2(60f, 60f), theme.runner);
            Text rTitle = CreateText("RunnerTitle", runnerBtn.transform, "RUNNER", 32, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.48f), new Vector2(320f, 42f));
            rTitle.raycastTarget = false;
            Text rDesc = CreateText("RunnerDesc", runnerBtn.transform, "Tip: Chain ramps & jump pads\nto keep momentum and grab coins.", 16, FontStyle.Normal,
                new Color(0.84f, 0.95f, 1f), new Vector2(0.5f, 0.22f), new Vector2(320f, 60f));
            rDesc.raycastTarget = false;
            runnerBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineRole(PlayerRole.Runner); });

            // Chaser card with silhouette icon & playstyle tip
            Button chaserBtn = CreateButton("OfflineRole_Chaser", card.transform, "", 24,
                new Vector2(0.72f, 0.455f), new Vector2(360f, 250f), theme.surfaceRaised);
            offlineChaserBtnBg = chaserBtn.GetComponent<Image>();
            CreateAccentBar("ChaserTop", chaserBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(320f, 5f), theme.chaser);
            UIKit.CreateIcon("ChaserSilhouette", chaserBtn.transform, UIIconId.Chaser, new Vector2(0.5f, 0.76f), new Vector2(60f, 60f), theme.chaser);
            Text cTitle = CreateText("ChaserTitle", chaserBtn.transform, "CHASER", 32, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.48f), new Vector2(320f, 42f));
            cTitle.raycastTarget = false;
            Text cDesc = CreateText("ChaserDesc", chaserBtn.transform, "Tip: Cut corners & use pickups\nto close distance before tagging.", 16, FontStyle.Normal,
                new Color(1f, 0.86f, 0.86f), new Vector2(0.5f, 0.22f), new Vector2(320f, 60f));
            cDesc.raycastTarget = false;
            chaserBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineRole(PlayerRole.Chaser); });

            Button backBtn = CreateButtonWithIcon("OfflineRoleBackBtn", card.transform, "BACK", 19, UIIconId.Back,
                new Vector2(0.28f, 0.11f), new Vector2(220f, 54f), theme.surfaceRaised);
            backBtn.onClick.AddListener(GoBack);

            Button startBtn = CreateButtonWithIcon("OfflineStartMatchBtn", card.transform, "START MATCH", 22, UIIconId.Play,
                new Vector2(0.72f, 0.11f), new Vector2(300f, 54f), theme.GetButtonFill(UIButtonVariant.Success));
            startBtn.onClick.AddListener(StartOfflineMatch);

            MenuScreenAnimator anim = offlineRolePanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), startBtn.gameObject);
        }

        private Button CreateChoiceCard(string objName, Transform parent, string title, string subtitle, Vector2 anchor, Vector2 size)
        {
            Button btn = CreateButton(objName, parent, "", 20, anchor, size, new Color(0.13f, 0.17f, 0.25f, 1f));
            Text t = CreateText("Title", btn.transform, title, 24, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.66f), new Vector2(size.x - 36f, 34f));
            t.raycastTarget = false;
            Text s = CreateText("Sub", btn.transform, subtitle, 16, FontStyle.Normal, new Color(0.80f, 0.88f, 0.95f),
                new Vector2(0.5f, 0.28f), new Vector2(size.x - 36f, 28f));
            s.raycastTarget = false;
            return btn;
        }

        // --- Stage 3: Online Lobbies ---

        private void HandleLobbyEntered()
        {
            if (hostCreateRoomBtn != null) hostCreateRoomBtn.interactable = true;
            if (onlineJoinSubmitBtn != null) onlineJoinSubmitBtn.interactable = true;
            ShowScreen(MenuScreen.OnlineLobby, pushHistory: false);
        }

        private void HandleLobbyError(string errorMessage)
        {
            if (TagAudio.Instance != null) TagAudio.Instance.PlayUiError();
            if (hostCreateRoomBtn != null) hostCreateRoomBtn.interactable = true;
            if (onlineJoinSubmitBtn != null) onlineJoinSubmitBtn.interactable = true;

            if (currentScreen == MenuScreen.OnlineHostSetup && hostSetupStatusText != null)
            {
                hostSetupStatusText.text = errorMessage;
                hostSetupStatusText.color = new Color(1f, 0.42f, 0.42f);
            }
            else if (currentScreen == MenuScreen.OnlineJoinRoom && onlineJoinErrorText != null)
            {
                onlineJoinErrorText.text = errorMessage;
                onlineJoinErrorText.color = new Color(1f, 0.42f, 0.42f);
            }
            else if (currentScreen == MenuScreen.OnlineLobby)
            {
                ShowScreen(MenuScreen.OnlineJoinRoom, pushHistory: false);
                if (onlineJoinErrorText != null)
                {
                    onlineJoinErrorText.text = errorMessage;
                    onlineJoinErrorText.color = new Color(1f, 0.42f, 0.42f);
                }
            }
        }

        private void HandleLobbyStateChanged()
        {
            if (currentScreen == MenuScreen.OnlineLobby)
            {
                RefreshOnlineLobbyUI();
            }
        }

        private void SelectOnlineMode(GameMode mode)
        {
            selectedOnlineMode = mode;
            if (mode == GameMode.Classic1v1)
            {
                if (selectedOnlineMap == ArenaMap.MegaCompound) selectedOnlineMap = ArenaMap.NeonArena;
            }
            else
            {
                selectedOnlineMap = ArenaMap.MegaCompound;
                selectedFreezeChasers = Mathf.Clamp(selectedFreezeChasers, 1, 10);
                selectedFreezeRunners = Mathf.Clamp(selectedFreezeRunners, 2, 12 - selectedFreezeChasers);
            }
            ShowScreen(MenuScreen.OnlineHostOrJoin, pushHistory: true);
        }

        private void RefreshOnlineHostOrJoinUI()
        {
            bool isFreeze = selectedOnlineMode == GameMode.FreezeTag;
            if (onlineHostOrJoinHeaderText != null)
                onlineHostOrJoinHeaderText.text = isFreeze ? "ONLINE  •  TAG FREEZE" : "ONLINE  •  TAG";
            if (onlineHostOrJoinSubText != null)
                onlineHostOrJoinSubText.text = isFreeze
                    ? "Up to 12 players • Host sets Chaser & Runner counts"
                    : "Exactly 2 players • Both players ready up to start";
        }

        private void SelectOnlineHostMap(ArenaMap map)
        {
            if (selectedOnlineMode == GameMode.Classic1v1 && map == ArenaMap.MegaCompound) map = ArenaMap.NeonArena;
            selectedOnlineMap = map;
            if (MapManager.Instance != null) MapManager.Instance.SelectMap(map);
            RefreshOnlineHostSetupUI();
        }

        private void SelectOnlineTimeLimit(int seconds)
        {
            selectedOnlineTimeLimit = seconds;
            RefreshOnlineHostSetupUI();
        }

        private void AdjustFreezeChasers(int delta)
        {
            int next = Mathf.Clamp(selectedFreezeChasers + delta, 1, 12 - selectedFreezeRunners);
            selectedFreezeChasers = next;
            RefreshOnlineHostSetupUI();
        }

        private void AdjustFreezeRunners(int delta)
        {
            int next = Mathf.Clamp(selectedFreezeRunners + delta, 2, 12 - selectedFreezeChasers);
            selectedFreezeRunners = next;
            RefreshOnlineHostSetupUI();
        }

        private void RefreshOnlineHostSetupUI()
        {
            bool isFreeze = selectedOnlineMode == GameMode.FreezeTag;
            if (onlineHostSetupHeaderText != null)
                onlineHostSetupHeaderText.text = isFreeze ? "HOST TAG FREEZE ROOM" : "HOST TAG ROOM (2 PLAYERS)";

            if (hostMapMegaBtnObj != null) hostMapMegaBtnObj.SetActive(isFreeze);
            if (hostTimeLimitSection != null) hostTimeLimitSection.SetActive(!isFreeze);
            if (hostFreezeCountsBox != null)
            {
                hostFreezeCountsBox.SetActive(isFreeze);
                RectTransform freezeRt = hostFreezeCountsBox.GetComponent<RectTransform>();
                if (freezeRt != null)
                {
                    freezeRt.anchorMin = freezeRt.anchorMax = new Vector2(0.5f, isFreeze ? 0.50f : 0.415f);
                }
            }

            Color mapOn = isFreeze ? new Color(0.42f, 0.28f, 0.78f, 1f) : new Color(0.10f, 0.56f, 0.44f, 1f);
            Color idle = new Color(0.14f, 0.18f, 0.27f, 1f);
            if (hostMapNeonBg != null) hostMapNeonBg.color = selectedOnlineMap == ArenaMap.NeonArena ? mapOn : idle;
            if (hostMapWarehouseBg != null) hostMapWarehouseBg.color = selectedOnlineMap == ArenaMap.CargoWarehouse ? mapOn : idle;
            if (hostMapAtriumBg != null) hostMapAtriumBg.color = selectedOnlineMap == ArenaMap.CyberAtrium ? mapOn : idle;
            if (hostMapMegaBg != null) hostMapMegaBg.color = selectedOnlineMap == ArenaMap.MegaCompound ? mapOn : idle;

            Color timeOn = new Color(0.14f, 0.54f, 0.84f, 1f);
            if (hostTime2Bg != null) hostTime2Bg.color = selectedOnlineTimeLimit == 120 ? timeOn : idle;
            if (hostTime3Bg != null) hostTime3Bg.color = selectedOnlineTimeLimit == 180 ? timeOn : idle;
            if (hostTime5Bg != null) hostTime5Bg.color = selectedOnlineTimeLimit == 300 ? timeOn : idle;

            if (hostChaserCountText != null) hostChaserCountText.text = selectedFreezeChasers.ToString();
            if (hostRunnerCountText != null) hostRunnerCountText.text = selectedFreezeRunners.ToString();
            if (hostTotalCountText != null)
                hostTotalCountText.text = $"REQUIRED PLAYERS: {selectedFreezeChasers + selectedFreezeRunners} / 12";

            if (hostSetupStatusText != null && (NetworkMatchManager.Instance == null || !NetworkMatchManager.Instance.IsConnecting))
            {
                hostSetupStatusText.text = "";
            }
            if (hostCreateRoomBtn != null) hostCreateRoomBtn.interactable = true;
            if (MapManager.Instance != null) MapManager.Instance.SelectMap(selectedOnlineMap);
        }

        private void OnClickCreateOnlineRoom(bool lanMode)
        {
            PlayClickSfx();
            BindNetworkEvents();
            if (NetworkMatchManager.Instance == null) return;

            int chasers = selectedOnlineMode == GameMode.Classic1v1 ? 1 : selectedFreezeChasers;
            int runners = selectedOnlineMode == GameMode.Classic1v1 ? 1 : selectedFreezeRunners;

            if (hostSetupStatusText != null)
            {
                hostSetupStatusText.color = new Color(0.55f, 0.92f, 1f);
                hostSetupStatusText.text = lanMode ? "Starting local LAN room..." : "Generating room code via Unity Relay...";
            }
            if (hostCreateRoomBtn != null) hostCreateRoomBtn.interactable = false;

            if (lanMode)
                NetworkMatchManager.Instance.HostLanLobby(selectedOnlineMode, selectedOnlineMap, selectedOnlineTimeLimit, chasers, runners);
            else
                NetworkMatchManager.Instance.HostLobby(selectedOnlineMode, selectedOnlineMap, selectedOnlineTimeLimit, chasers, runners);
        }

        private void RefreshOnlineJoinUI()
        {
            bool isFreeze = selectedOnlineMode == GameMode.FreezeTag;
            if (onlineJoinHeaderText != null)
                onlineJoinHeaderText.text = isFreeze ? "JOIN TAG FREEZE ROOM" : "JOIN TAG ROOM";
            if (onlineJoinErrorText != null)
            {
                onlineJoinErrorText.text = "";
                onlineJoinErrorText.color = new Color(1f, 0.42f, 0.42f);
            }
            if (onlineJoinSubmitBtn != null) onlineJoinSubmitBtn.interactable = true;
        }

        private void OnClickSubmitJoinRoom()
        {
            PlayClickSfx();
            BindNetworkEvents();
            if (NetworkMatchManager.Instance == null) return;

            string code = onlineJoinCodeInput != null ? onlineJoinCodeInput.text : "";
            if (onlineJoinErrorText != null)
            {
                onlineJoinErrorText.color = new Color(0.55f, 0.92f, 1f);
                onlineJoinErrorText.text = "Connecting to room...";
            }
            if (onlineJoinSubmitBtn != null) onlineJoinSubmitBtn.interactable = false;
            NetworkMatchManager.Instance.JoinLobby(code);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void CopyTextToClipboard(string text);
#endif

        private static void CopyToSystemClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            GUIUtility.systemCopyBuffer = text;
#if UNITY_WEBGL && !UNITY_EDITOR
            CopyTextToClipboard(text);
#endif
        }

        private void OnClickCopyRoomCode()
        {
            PlayClickSfx();
            string code = NetworkMatchManager.Instance != null ? NetworkMatchManager.Instance.CurrentJoinCode : "";
            if (string.IsNullOrEmpty(code) && NetworkPlayerSync.HostInstance != null)
                code = NetworkPlayerSync.HostInstance.SyncedJoinCode;
            if (string.IsNullOrEmpty(code) && lobbyCodeText != null)
            {
                string raw = lobbyCodeText.text.Replace(" ", "").Replace("-", "").Trim();
                if (!string.IsNullOrEmpty(raw)) code = raw;
            }

            if (!string.IsNullOrEmpty(code))
            {
                CopyToSystemClipboard(code);
                if (copyCodeBtnText != null) copyCodeBtnText.text = "COPIED!";
                if (globalToast != null) globalToast.Show($"Room code {code} copied!", UIIconId.Copy, UITheme.Current.success);
                copyFeedbackTimer = 2.0f;
            }
        }

        private void OnClickLobbyPrimaryAction()
        {
            PlayClickSfx();
            NetworkPlayerSync host = NetworkPlayerSync.HostInstance;
            NetworkPlayerSync local = NetworkPlayerSync.LocalInstance;
            if (host == null || local == null) return;

            if (host.LobbyMode == GameMode.Classic1v1)
            {
                local.ToggleMyReadyServerRpc();
            }
            else if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer)
            {
                host.RequestHostStartFreezeMatchServerRpc();
            }
        }

        private void OnClickLobbyCycleMap()
        {
            PlayClickSfx();
            NetworkPlayerSync host = NetworkPlayerSync.HostInstance;
            if (host == null || !host.IsServer || NetworkMatchManager.Instance == null) return;

            int mapCount = host.LobbyMode == GameMode.Classic1v1 ? 3 : 4;
            ArenaMap nextMap = (ArenaMap)(((int)host.LobbyMap + 1) % mapCount);
            if (MapManager.Instance != null) MapManager.Instance.SelectMap(nextMap);
            NetworkMatchManager.Instance.UpdateHostLobbyConfig(
                host.LobbyMode, nextMap, host.LobbyTimeLimitSeconds, host.TargetChasers, host.TargetRunners);
        }

        private void OnClickLobbyCycleTime()
        {
            PlayClickSfx();
            NetworkPlayerSync host = NetworkPlayerSync.HostInstance;
            if (host == null || !host.IsServer || NetworkMatchManager.Instance == null) return;

            int nextTime = host.LobbyTimeLimitSeconds == 120 ? 180 : (host.LobbyTimeLimitSeconds == 180 ? 300 : 120);
            NetworkMatchManager.Instance.UpdateHostLobbyConfig(
                host.LobbyMode, host.LobbyMap, nextTime, host.TargetChasers, host.TargetRunners);
        }

        private void HandleRoomClosedByHost(string message)
        {
            if (hostCreateRoomBtn != null) hostCreateRoomBtn.interactable = true;
            if (onlineJoinSubmitBtn != null) onlineJoinSubmitBtn.interactable = true;

            screenHistory.Clear();
            ShowScreen(MenuScreen.OnlineModeSelect, pushHistory: false);
            if (roomClosedBodyText != null)
            {
                roomClosedBodyText.text = string.IsNullOrEmpty(message)
                    ? "The host has left the lobby and closed the room."
                    : message;
            }
            if (roomClosedOverlay != null) roomClosedOverlay.SetActive(true);
        }

        private void CloseRoomClosedModal()
        {
            PlayClickSfx();
            if (roomClosedOverlay != null) roomClosedOverlay.SetActive(false);
        }

        private void LeaveOnlineLobby()
        {
            PlayClickSfx();
            if (NetworkMatchManager.Instance != null)
            {
                bool isHost = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;
                if (isHost) NetworkMatchManager.Instance.CloseLobbyAsHost();
                else NetworkMatchManager.Instance.Disconnect();
            }
            screenHistory.Clear();
            ShowScreen(MenuScreen.OnlineModeSelect, pushHistory: false);
        }

        private static readonly Color[] LobbyAvatarPalette =
        {
            new Color(0.14f, 0.88f, 1.00f),
            new Color(0.20f, 0.86f, 0.54f),
            new Color(0.62f, 0.48f, 1.00f),
            new Color(1.00f, 0.72f, 0.22f),
            new Color(1.00f, 0.36f, 0.34f),
            new Color(0.24f, 0.68f, 1.00f),
            new Color(0.98f, 0.42f, 0.82f),
            new Color(0.22f, 0.92f, 0.84f),
            new Color(0.95f, 0.86f, 0.30f),
            new Color(0.55f, 0.90f, 0.32f),
            new Color(1.00f, 0.54f, 0.26f),
            new Color(0.76f, 0.62f, 1.00f)
        };

        private static string FormatSpacedRoomCode(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "S Y N C I N G";
            if (raw.Contains(".")) return raw; // Keep IP addresses compact
            System.Text.StringBuilder sb = new System.Text.StringBuilder(raw.Length * 2);
            for (int i = 0; i < raw.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(raw[i]);
            }
            return sb.ToString();
        }

        private string GetAnimatedDots()
        {
            int count = ((int)(Time.unscaledTime * 2.4f) % 3) + 1;
            return new string('.', count);
        }

        private string GetPlayerPingLabel(NetworkPlayerSync player)
        {
            if (player == null || Unity.Netcode.NetworkManager.Singleton == null) return "";
            if (player.OwnerClientId == Unity.Netcode.NetworkManager.ServerClientId) return "HOST";
            var transport = Unity.Netcode.NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
            if (transport != null && Unity.Netcode.NetworkManager.Singleton.IsServer)
            {
                ulong rtt = transport.GetCurrentRtt(player.OwnerClientId);
                return rtt > 0 ? $"{rtt} ms" : "<1 ms";
            }
            if (transport != null && player.IsOwner)
            {
                ulong rtt = transport.GetCurrentRtt(Unity.Netcode.NetworkManager.ServerClientId);
                return rtt > 0 ? $"{rtt} ms" : "<1 ms";
            }
            return "ONLINE";
        }

        private void RefreshOnlineLobbyUI()
        {
            UITheme theme = UITheme.Current;
            NetworkPlayerSync host = NetworkPlayerSync.HostInstance;
            NetworkPlayerSync local = NetworkPlayerSync.LocalInstance;
            bool isHost = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;

            GameMode mode = host != null ? host.LobbyMode : selectedOnlineMode;
            ArenaMap map = host != null ? host.LobbyMap : selectedOnlineMap;
            int timeSec = host != null ? host.LobbyTimeLimitSeconds : selectedOnlineTimeLimit;
            int chasers = host != null ? host.TargetChasers : (mode == GameMode.Classic1v1 ? 1 : selectedFreezeChasers);
            int runners = host != null ? host.TargetRunners : (mode == GameMode.Classic1v1 ? 1 : selectedFreezeRunners);
            int targetTotal = mode == GameMode.Classic1v1 ? 2 : Mathf.Clamp(chasers + runners, 3, 12);
            int joined = NetworkPlayerSync.AllPlayers.Count;

            if (MapManager.Instance != null && MapManager.Instance.CurrentMap != map)
            {
                MapManager.Instance.SelectMap(map);
            }

            if (lobbyTitleText != null)
                lobbyTitleText.text = mode == GameMode.FreezeTag ? "TAG FREEZE LOBBY" : "TAG LOBBY (2 PLAYERS)";

            string code = NetworkMatchManager.Instance != null ? NetworkMatchManager.Instance.CurrentJoinCode : "";
            if (string.IsNullOrEmpty(code) && host != null) code = host.SyncedJoinCode;
            if (lobbyCodeText != null) lobbyCodeText.text = FormatSpacedRoomCode(code);

            if (lobbyConfigSummaryText != null)
            {
                if (mode == GameMode.FreezeTag)
                    lobbyConfigSummaryText.text = $"MAP: {GetMapDisplayName(map).ToUpperInvariant()}  •  NO TIME LIMIT  •  {chasers} CHASER / {runners} RUNNER";
                else
                    lobbyConfigSummaryText.text = $"MAP: {GetMapDisplayName(map).ToUpperInvariant()}  •  TIME: {timeSec / 60} MIN  •  RANDOM ROLES";
            }

            if (lobbyPlayerCountText != null)
                lobbyPlayerCountText.text = $"PLAYERS IN ROOM:  {joined} / {targetTotal}";

            if (lobbyHostControlsRow != null)
                lobbyHostControlsRow.SetActive(isHost);
            if (lobbyCycleTimeBtnObj != null)
                lobbyCycleTimeBtnObj.SetActive(mode != GameMode.FreezeTag);
            if (lobbyCycleMapBtnRt != null)
            {
                float x = mode == GameMode.FreezeTag ? 0.5f : 0.26f;
                lobbyCycleMapBtnRt.anchorMin = lobbyCycleMapBtnRt.anchorMax = new Vector2(x, 0.5f);
            }

            // Update 12 animated player cards
            for (int i = 0; i < lobbyPlayerSlots.Length; i++)
            {
                LobbyPlayerSlot slot = lobbyPlayerSlots[i];
                if (slot.root == null) continue;

                bool occupied = i < joined && NetworkPlayerSync.AllPlayers[i] != null;
                slot.root.SetActive(occupied);

                if (occupied)
                {
                    NetworkPlayerSync p = NetworkPlayerSync.AllPlayers[i];
                    if (!slot.wasActive)
                    {
                        slot.popTimer = 0.22f;
                        slot.wasActive = true;
                    }
                    if (slot.popTimer > 0f && !theme.reduceMotion)
                    {
                        slot.popTimer = Mathf.Max(0f, slot.popTimer - Time.unscaledDeltaTime);
                        float t = 1f - (slot.popTimer / 0.22f);
                        float sc = Mathf.Lerp(0.86f, 1f, 1f - Mathf.Pow(1f - t, 3f));
                        slot.root.transform.localScale = new Vector3(sc, sc, 1f);
                    }
                    else
                    {
                        slot.root.transform.localScale = Vector3.one;
                    }

                    bool pIsHost = p.OwnerClientId == Unity.Netcode.NetworkManager.ServerClientId;
                    if (slot.avatarCircle != null)
                        slot.avatarCircle.color = LobbyAvatarPalette[i % LobbyAvatarPalette.Length];
                    if (slot.nameText != null)
                        slot.nameText.text = p.IsOwner ? $"{p.DisplayName} (YOU)" : p.DisplayName;
                    if (slot.crownIcon != null)
                        slot.crownIcon.gameObject.SetActive(pIsHost);
                    if (slot.readyIcon != null)
                    {
                        bool showReady = mode == GameMode.Classic1v1;
                        slot.readyIcon.gameObject.SetActive(showReady);
                        if (showReady)
                            slot.readyIcon.color = p.IsReady ? theme.success : new Color(0.35f, 0.40f, 0.50f, 0.45f);
                    }
                    if (slot.pingText != null)
                        slot.pingText.text = GetPlayerPingLabel(p);
                }
                else
                {
                    slot.wasActive = false;
                }
                lobbyPlayerSlots[i] = slot;
            }

            string dots = GetAnimatedDots();

            if (lobbyPrimaryActionBtn != null && lobbyPrimaryActionBtnText != null && lobbyPrimaryActionBtnBg != null)
            {
                if (mode == GameMode.Classic1v1)
                {
                    lobbyPrimaryActionBtn.gameObject.SetActive(true);
                    bool canReady = joined == 2;
                    bool myReady = local != null && local.IsReady;
                    lobbyPrimaryActionBtn.interactable = canReady;
                    lobbyPrimaryActionBtnText.text = !canReady
                        ? "WAITING FOR PLAYER 2"
                        : (myReady ? "READY ✓  (CLICK TO UNREADY)" : "PRESS READY");
                    lobbyPrimaryActionBtnBg.color = !canReady
                        ? theme.disabledTint
                        : (myReady ? new Color(0.10f, 0.46f, 0.34f) : theme.GetButtonFill(UIButtonVariant.Success));

                    if (lobbyActionStatusText != null)
                    {
                        lobbyActionStatusText.text = joined < 2
                            ? $"Waiting for Player 2 to join{dots}"
                            : "Both players must press Ready — roles are assigned randomly!";
                    }
                }
                else
                {
                    if (isHost)
                    {
                        lobbyPrimaryActionBtn.gameObject.SetActive(true);
                        bool exactMatch = joined == targetTotal;
                        int needed = targetTotal - joined;
                        lobbyPrimaryActionBtn.interactable = exactMatch;
                        lobbyPrimaryActionBtnText.text = exactMatch
                            ? "START MATCH"
                            : (needed > 0 ? $"NEED {needed} MORE PLAYER{(needed == 1 ? "" : "S")}" : "TOO MANY PLAYERS");
                        lobbyPrimaryActionBtnBg.color = exactMatch
                            ? theme.GetButtonFill(UIButtonVariant.Freeze)
                            : theme.disabledTint;

                        if (lobbyActionStatusText != null)
                        {
                            lobbyActionStatusText.text = exactMatch
                                ? $"All {targetTotal} players joined! Press Start Match to reveal roles."
                                : (needed > 0
                                    ? $"Waiting for {needed} more player{(needed == 1 ? "" : "s")}{dots}"
                                    : $"Room has {joined}/{targetTotal} players — wait for someone to leave.");
                        }
                    }
                    else
                    {
                        lobbyPrimaryActionBtn.gameObject.SetActive(false);
                        if (lobbyActionStatusText != null)
                        {
                            lobbyActionStatusText.text = joined == targetTotal
                                ? $"Room ready! Waiting for Host to start{dots}"
                                : $"Waiting for players ({joined}/{targetTotal}){dots}";
                        }
                    }
                }
            }
        }

        private void BuildOnlineModeSelectScreen()
        {
            onlineModePanel = CreateFullScreenContainer("OnlineModePanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.50f));

            GameObject card = CreateCard("OnlineModeCard", onlineModePanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(880f, 560f),
                new Color(0.04f, 0.06f, 0.11f, 0.92f), new Color(0.52f, 0.44f, 1f, 0.55f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(880f, 6f), new Color(0.52f, 0.44f, 1f));

            CreateText("OnlineModeTitle", card.transform, "ONLINE: CHOOSE MODE", 38, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.86f), new Vector2(760f, 52f));
            CreateText("OnlineModeSub", card.transform, "Host a private room or join with a room code", 18, FontStyle.Normal,
                new Color(0.75f, 0.82f, 0.96f), new Vector2(0.5f, 0.775f), new Vector2(720f, 30f));

            // Tag (2 players)
            Button tagBtn = CreateButton("OnlineMode_Tag", card.transform, "", 24,
                new Vector2(0.28f, 0.47f), new Vector2(360f, 230f), new Color(0.08f, 0.40f, 0.34f));
            CreateAccentBar("TagTop", tagBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(360f, 6f), new Color(0.16f, 0.85f, 0.62f));
            Text tTitle = CreateText("TagTitle", tagBtn.transform, "TAG", 34, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.68f), new Vector2(320f, 46f));
            tTitle.raycastTarget = false;
            Text tDesc = CreateText("TagDesc", tagBtn.transform, "Exactly 2 Players\n3 Tag Maps • Ready Check\nRandom Chaser & Runner", 17, FontStyle.Normal,
                new Color(0.78f, 0.96f, 0.88f), new Vector2(0.5f, 0.34f), new Vector2(320f, 84f));
            tDesc.raycastTarget = false;
            tagBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOnlineMode(GameMode.Classic1v1); });

            // Tag Freeze (up to 12 players)
            Button freezeBtn = CreateButton("OnlineMode_Freeze", card.transform, "", 24,
                new Vector2(0.72f, 0.47f), new Vector2(360f, 230f), new Color(0.24f, 0.22f, 0.56f));
            CreateAccentBar("FreezeTop", freezeBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(360f, 6f), new Color(0.58f, 0.50f, 1f));
            Text fTitle = CreateText("FreezeTitle", freezeBtn.transform, "TAG FREEZE", 34, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.68f), new Vector2(320f, 46f));
            fTitle.raycastTarget = false;
            Text fDesc = CreateText("FreezeDesc", freezeBtn.transform, "Up to 12 Players\nCustom Chaser & Runner Counts\nFreeze & Rescue Teammates", 17, FontStyle.Normal,
                new Color(0.86f, 0.84f, 1f), new Vector2(0.5f, 0.34f), new Vector2(320f, 84f));
            fDesc.raycastTarget = false;
            freezeBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOnlineMode(GameMode.FreezeTag); });

            Button backBtn = CreateButtonWithIcon("OnlineModeBackBtn", card.transform, "BACK", 19, UIIconId.Back,
                new Vector2(0.5f, 0.105f), new Vector2(220f, 52f), UITheme.Current.surfaceRaised);
            backBtn.onClick.AddListener(GoBack);

            MenuScreenAnimator anim = onlineModePanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), tagBtn.gameObject);
        }

        private void BuildOnlineHostOrJoinScreen()
        {
            onlineHostOrJoinPanel = CreateFullScreenContainer("OnlineHostOrJoinPanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.50f));

            GameObject card = CreateCard("HostOrJoinCard", onlineHostOrJoinPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(840f, 520f),
                new Color(0.04f, 0.06f, 0.11f, 0.92f), new Color(0.52f, 0.44f, 1f, 0.55f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(840f, 6f), new Color(0.52f, 0.44f, 1f));

            onlineHostOrJoinHeaderText = CreateText("HJHeader", card.transform, "ONLINE  •  TAG", 36, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.85f), new Vector2(740f, 48f));
            onlineHostOrJoinSubText = CreateText("HJSub", card.transform, "", 18, FontStyle.Normal,
                new Color(0.75f, 0.84f, 0.96f), new Vector2(0.5f, 0.76f), new Vector2(740f, 30f));

            Button hostBtn = CreateButton("ChooseHostBtn", card.transform, "", 24,
                new Vector2(0.28f, 0.46f), new Vector2(340f, 200f), new Color(0.11f, 0.50f, 0.42f));
            Text hTitle = CreateText("HostTitle", hostBtn.transform, "HOST ROOM", 30, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.64f), new Vector2(300f, 44f));
            hTitle.raycastTarget = false;
            Text hDesc = CreateText("HostDesc", hostBtn.transform, "Configure match settings\nand generate a shareable code", 17, FontStyle.Normal,
                new Color(0.82f, 0.96f, 0.90f), new Vector2(0.5f, 0.32f), new Vector2(300f, 64f));
            hDesc.raycastTarget = false;
            hostBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.OnlineHostSetup, pushHistory: true); });

            Button joinBtn = CreateButton("ChooseJoinBtn", card.transform, "", 24,
                new Vector2(0.72f, 0.46f), new Vector2(340f, 200f), new Color(0.18f, 0.38f, 0.68f));
            Text jTitle = CreateText("JoinTitle", joinBtn.transform, "JOIN ROOM", 30, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.64f), new Vector2(300f, 44f));
            jTitle.raycastTarget = false;
            Text jDesc = CreateText("JoinDesc", joinBtn.transform, "Enter a room code\nto join an existing lobby", 17, FontStyle.Normal,
                new Color(0.84f, 0.92f, 1f), new Vector2(0.5f, 0.32f), new Vector2(300f, 64f));
            jDesc.raycastTarget = false;
            joinBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.OnlineJoinRoom, pushHistory: true); });

            Button backBtn = CreateButtonWithIcon("HostOrJoinBackBtn", card.transform, "BACK", 19, UIIconId.Back,
                new Vector2(0.5f, 0.11f), new Vector2(220f, 52f), UITheme.Current.surfaceRaised);
            backBtn.onClick.AddListener(GoBack);

            MenuScreenAnimator anim = onlineHostOrJoinPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), hostBtn.gameObject);
        }

        private void BuildOnlineHostSetupScreen()
        {
            // Left sidebar so live 3D map preview stays visible on the right
            onlineHostSetupPanel = CreateFullScreenContainer("OnlineHostSetupPanel", rootPanel.transform, new Color(0f, 0f, 0f, 0f));
            onlineHostSetupPanel.GetComponent<Image>().raycastTarget = false;

            GameObject card = CreateCard("HostSetupCard", onlineHostSetupPanel.transform,
                new Vector2(0.24f, 0.5f), new Vector2(680f, 860f),
                new Color(0.04f, 0.06f, 0.11f, 0.90f), new Color(0.52f, 0.44f, 1f, 0.55f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.996f), new Vector2(680f, 6f), new Color(0.52f, 0.44f, 1f));

            onlineHostSetupHeaderText = CreateText("HostSetupTitle", card.transform, "HOST TAG ROOM", 32, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.93f), new Vector2(620f, 46f));

            // Map Selection
            CreateText("HostMapLabel", card.transform, "SELECT MAP (LIVE 3D PREVIEW)", 16, FontStyle.Bold,
                new Color(0.68f, 0.88f, 1f), new Vector2(0.5f, 0.865f), new Vector2(600f, 24f));

            Button mNeon = CreateButton("HostMap_Neon", card.transform, "NEON ARENA", 17,
                new Vector2(0.27f, 0.80f), new Vector2(280f, 48f), new Color(0.14f, 0.18f, 0.27f));
            hostMapNeonBg = mNeon.GetComponent<Image>();
            mNeon.onClick.AddListener(() => { PlayClickSfx(); SelectOnlineHostMap(ArenaMap.NeonArena); });

            Button mWh = CreateButton("HostMap_Warehouse", card.transform, "CARGO WAREHOUSE", 16,
                new Vector2(0.73f, 0.80f), new Vector2(280f, 48f), new Color(0.14f, 0.18f, 0.27f));
            hostMapWarehouseBg = mWh.GetComponent<Image>();
            mWh.onClick.AddListener(() => { PlayClickSfx(); SelectOnlineHostMap(ArenaMap.CargoWarehouse); });

            Button mAtrium = CreateButton("HostMap_Atrium", card.transform, "CYBER ATRIUM", 17,
                new Vector2(0.27f, 0.725f), new Vector2(280f, 48f), new Color(0.14f, 0.18f, 0.27f));
            hostMapAtriumBg = mAtrium.GetComponent<Image>();
            mAtrium.onClick.AddListener(() => { PlayClickSfx(); SelectOnlineHostMap(ArenaMap.CyberAtrium); });

            Button mMega = CreateButton("HostMap_Mega", card.transform, "MEGA COMPOUND", 16,
                new Vector2(0.73f, 0.725f), new Vector2(280f, 48f), new Color(0.14f, 0.18f, 0.27f));
            hostMapMegaBg = mMega.GetComponent<Image>();
            hostMapMegaBtnObj = mMega.gameObject;
            mMega.onClick.AddListener(() => { PlayClickSfx(); SelectOnlineHostMap(ArenaMap.MegaCompound); });

            // Time Limit Selection (Tag mode only; hidden in Tag Freeze)
            hostTimeLimitSection = new GameObject("HostTimeLimitSection");
            hostTimeLimitSection.transform.SetParent(card.transform, false);
            RectTransform timeSecRt = hostTimeLimitSection.AddComponent<RectTransform>();
            StretchFull(timeSecRt);

            CreateText("HostTimeLabel", hostTimeLimitSection.transform, "ROUND TIME LIMIT", 16, FontStyle.Bold,
                new Color(0.68f, 0.88f, 1f), new Vector2(0.5f, 0.645f), new Vector2(600f, 24f));

            Button t2 = CreateButton("HostTime_2m", hostTimeLimitSection.transform, "2 MIN", 18,
                new Vector2(0.21f, 0.585f), new Vector2(175f, 48f), new Color(0.14f, 0.18f, 0.27f));
            hostTime2Bg = t2.GetComponent<Image>();
            t2.onClick.AddListener(() => { PlayClickSfx(); SelectOnlineTimeLimit(120); });

            Button t3 = CreateButton("HostTime_3m", hostTimeLimitSection.transform, "3 MIN", 18,
                new Vector2(0.50f, 0.585f), new Vector2(175f, 48f), new Color(0.14f, 0.18f, 0.27f));
            hostTime3Bg = t3.GetComponent<Image>();
            t3.onClick.AddListener(() => { PlayClickSfx(); SelectOnlineTimeLimit(180); });

            Button t5 = CreateButton("HostTime_5m", hostTimeLimitSection.transform, "5 MIN", 18,
                new Vector2(0.79f, 0.585f), new Vector2(175f, 48f), new Color(0.14f, 0.18f, 0.27f));
            hostTime5Bg = t5.GetComponent<Image>();
            t5.onClick.AddListener(() => { PlayClickSfx(); SelectOnlineTimeLimit(300); });

            // Freeze Tag Role Counts Box (only visible in Tag Freeze)
            hostFreezeCountsBox = CreateCard("HostFreezeCountsBox", card.transform,
                new Vector2(0.5f, 0.415f), new Vector2(580f, 195f),
                new Color(0.08f, 0.10f, 0.18f, 0.96f), new Color(0.55f, 0.46f, 1f, 0.45f));

            CreateText("CountsHeader", hostFreezeCountsBox.transform, "ROLE COUNTS  (MAX 12 TOTAL)", 16, FontStyle.Bold,
                new Color(0.84f, 0.78f, 1f), new Vector2(0.5f, 0.86f), new Vector2(520f, 26f));

            // Chasers row
            Text chaserLbl = CreateText("ChasersLbl", hostFreezeCountsBox.transform, "CHASERS (min 1)", 18, FontStyle.Bold,
                new Color(1f, 0.55f, 0.50f), new Vector2(0.28f, 0.62f), new Vector2(240f, 32f));
            chaserLbl.alignment = TextAnchor.MiddleLeft;
            Button cMinus = CreateButton("ChasersMinus", hostFreezeCountsBox.transform, "−", 26,
                new Vector2(0.62f, 0.62f), new Vector2(50f, 42f), new Color(0.22f, 0.25f, 0.35f));
            cMinus.onClick.AddListener(() => { PlayClickSfx(); AdjustFreezeChasers(-1); });
            hostChaserCountText = CreateText("ChasersVal", hostFreezeCountsBox.transform, "1", 24, FontStyle.Bold,
                Color.white, new Vector2(0.74f, 0.62f), new Vector2(64f, 36f));
            Button cPlus = CreateButton("ChasersPlus", hostFreezeCountsBox.transform, "+", 26,
                new Vector2(0.86f, 0.62f), new Vector2(50f, 42f), new Color(0.22f, 0.25f, 0.35f));
            cPlus.onClick.AddListener(() => { PlayClickSfx(); AdjustFreezeChasers(1); });

            // Runners row
            Text runnerLbl = CreateText("RunnersLbl", hostFreezeCountsBox.transform, "RUNNERS (min 2)", 18, FontStyle.Bold,
                new Color(0.35f, 0.88f, 1f), new Vector2(0.28f, 0.35f), new Vector2(240f, 32f));
            runnerLbl.alignment = TextAnchor.MiddleLeft;
            Button rMinus = CreateButton("RunnersMinus", hostFreezeCountsBox.transform, "−", 26,
                new Vector2(0.62f, 0.35f), new Vector2(50f, 42f), new Color(0.22f, 0.25f, 0.35f));
            rMinus.onClick.AddListener(() => { PlayClickSfx(); AdjustFreezeRunners(-1); });
            hostRunnerCountText = CreateText("RunnersVal", hostFreezeCountsBox.transform, "2", 24, FontStyle.Bold,
                Color.white, new Vector2(0.74f, 0.35f), new Vector2(64f, 36f));
            Button rPlus = CreateButton("RunnersPlus", hostFreezeCountsBox.transform, "+", 26,
                new Vector2(0.86f, 0.35f), new Vector2(50f, 42f), new Color(0.22f, 0.25f, 0.35f));
            rPlus.onClick.AddListener(() => { PlayClickSfx(); AdjustFreezeRunners(1); });

            hostTotalCountText = CreateText("TotalCountVal", hostFreezeCountsBox.transform, "REQUIRED PLAYERS: 3 / 12", 16, FontStyle.Bold,
                new Color(1f, 0.86f, 0.38f), new Vector2(0.5f, 0.11f), new Vector2(520f, 26f));

            hostSetupStatusText = CreateText("HostSetupStatus", card.transform, "", 16, FontStyle.Bold,
                new Color(1f, 0.42f, 0.42f), new Vector2(0.5f, 0.255f), new Vector2(600f, 44f));

            hostCreateRoomBtn = CreateButton("CreateRoomBtn", card.transform, "CREATE ROOM", 24,
                new Vector2(0.5f, 0.175f), new Vector2(560f, 58f), new Color(0.12f, 0.68f, 0.44f));
            hostCreateRoomBtn.onClick.AddListener(() => OnClickCreateOnlineRoom(lanMode: false));

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Button hostLanBtn = CreateButton("CreateLanRoomBtn", card.transform, "HOST LOCAL (LAN TEST)", 16,
                new Vector2(0.71f, 0.08f), new Vector2(270f, 46f), new Color(0.22f, 0.26f, 0.38f));
            hostLanBtn.onClick.AddListener(() => OnClickCreateOnlineRoom(lanMode: true));
            Button backBtn = CreateButtonWithIcon("HostSetupBackBtn", card.transform, "BACK", 19, UIIconId.Back,
                new Vector2(0.26f, 0.08f), new Vector2(220f, 46f), UITheme.Current.surfaceRaised);
#else
            Button backBtn = CreateButtonWithIcon("HostSetupBackBtn", card.transform, "BACK", 19, UIIconId.Back,
                new Vector2(0.50f, 0.08f), new Vector2(240f, 46f), UITheme.Current.surfaceRaised);
#endif
            backBtn.onClick.AddListener(GoBack);

            MenuScreenAnimator anim = onlineHostSetupPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), hostCreateRoomBtn.gameObject);
        }

        private void BuildOnlineJoinScreen()
        {
            UITheme theme = UITheme.Current;
            onlineJoinPanel = CreateFullScreenContainer("OnlineJoinPanel", rootPanel.transform, theme.backdrop);

            GameObject card = CreateCard("JoinRoomCard", onlineJoinPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(720f, 480f),
                theme.surface, theme.primary);
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.993f), new Vector2(680f, 5f), theme.primary);

            onlineJoinHeaderText = CreateText("JoinHeader", card.transform, "JOIN ROOM", 36, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.86f), new Vector2(620f, 48f));
            CreateText("JoinPrompt", card.transform, "Enter the host's Room Code to join the lobby", 17, FontStyle.Normal,
                theme.textMuted, new Vector2(0.5f, 0.75f), new Vector2(620f, 28f));

            onlineJoinCodeInput = CreateInputField("JoinCodeInput", card.transform, "ENTER ROOM CODE",
                new Vector2(0.5f, 0.57f), new Vector2(480f, 62f));

            // Rotating cyber loading spinner shown while connecting
            onlineJoinSpinnerObj = new GameObject("JoinSpinner");
            onlineJoinSpinnerObj.transform.SetParent(card.transform, false);
            Image spinImg = UIKit.CreateIcon("SpinnerIcon", onlineJoinSpinnerObj.transform, UIIconId.Sonar,
                new Vector2(0.5f, 0.5f), new Vector2(30f, 30f), theme.primary);
            onlineJoinSpinnerRt = spinImg.GetComponent<RectTransform>();
            RectTransform spContainerRt = onlineJoinSpinnerObj.AddComponent<RectTransform>();
            spContainerRt.anchorMin = spContainerRt.anchorMax = new Vector2(0.89f, 0.57f);
            spContainerRt.sizeDelta = new Vector2(36f, 36f);
            onlineJoinSpinnerObj.SetActive(false);

            onlineJoinErrorText = CreateText("JoinErrorText", card.transform, "", 17, FontStyle.Bold,
                theme.danger, new Vector2(0.5f, 0.40f), new Vector2(620f, 52f));

            Button backBtn = CreateButtonWithIcon("JoinBackBtn", card.transform, "BACK", 19, UIIconId.Back,
                new Vector2(0.30f, 0.16f), new Vector2(210f, 54f), theme.surfaceRaised);
            backBtn.onClick.AddListener(GoBack);

            onlineJoinSubmitBtn = CreateButtonWithIcon("JoinSubmitBtn", card.transform, "JOIN ROOM", 21, UIIconId.Play,
                new Vector2(0.70f, 0.16f), new Vector2(250f, 54f), theme.GetButtonFill(UIButtonVariant.Primary));
            onlineJoinSubmitBtn.onClick.AddListener(OnClickSubmitJoinRoom);

            MenuScreenAnimator anim = onlineJoinPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), onlineJoinCodeInput.gameObject);
        }

        private void BuildOnlineLobbyScreen()
        {
            UITheme theme = UITheme.Current;
            onlineLobbyPanel = CreateFullScreenContainer("OnlineLobbyPanel", rootPanel.transform, theme.backdrop);

            GameObject card = CreateCard("OnlineLobbyCard", onlineLobbyPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(920f, 770f),
                theme.surface, theme.freezeAccent);
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.995f), new Vector2(880f, 5f), theme.freezeAccent);

            lobbyTitleText = CreateText("LobbyTitle", card.transform, "ONLINE LOBBY", 34, FontStyle.Bold, theme.textPrimary,
                new Vector2(0.5f, 0.93f), new Vector2(760f, 44f));

            // Room Code Banner with large spaced characters + Copy/Share icon button
            GameObject codeBox = CreateCard("RoomCodeBox", card.transform,
                new Vector2(0.5f, 0.825f), new Vector2(820f, 84f),
                theme.surfaceRaised, theme.primary);

            Text codeLbl = CreateText("CodeLbl", codeBox.transform, "ROOM CODE", 16, FontStyle.Bold,
                theme.textMuted, new Vector2(0.13f, 0.5f), new Vector2(150f, 36f));
            codeLbl.alignment = TextAnchor.MiddleLeft;

            lobbyCodeText = CreateText("CodeVal", codeBox.transform, "- - - - - -", 34, FontStyle.Bold,
                theme.warning, new Vector2(0.46f, 0.5f), new Vector2(360f, 48f));

            Button copyBtn = CreateButtonWithIcon("CopyCodeBtn", codeBox.transform, "COPY / SHARE", 16, UIIconId.Copy,
                new Vector2(0.835f, 0.5f), new Vector2(224f, 48f), theme.GetButtonFill(UIButtonVariant.Primary));
            copyCodeBtnText = copyBtn.GetComponentInChildren<Text>();
            copyBtn.onClick.AddListener(OnClickCopyRoomCode);

            // Config Summary + Host quick-tweak buttons
            lobbyConfigSummaryText = CreateText("LobbyConfigSummary", card.transform, "", 17, FontStyle.Bold,
                theme.primary, new Vector2(0.5f, 0.725f), new Vector2(820f, 28f));

            lobbyHostControlsRow = new GameObject("LobbyHostControlsRow");
            lobbyHostControlsRow.transform.SetParent(card.transform, false);
            RectTransform rowRt = lobbyHostControlsRow.AddComponent<RectTransform>();
            rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.665f);
            rowRt.sizeDelta = new Vector2(540f, 42f);

            Button cycleMapBtn = CreateButtonWithIcon("LobbyCycleMapBtn", lobbyHostControlsRow.transform, "CHANGE MAP", 15, UIIconId.Map,
                new Vector2(0.26f, 0.5f), new Vector2(230f, 38f), theme.surfaceRaised);
            lobbyCycleMapBtnRt = cycleMapBtn.GetComponent<RectTransform>();
            cycleMapBtn.onClick.AddListener(OnClickLobbyCycleMap);

            Button cycleTimeBtn = CreateButtonWithIcon("LobbyCycleTimeBtn", lobbyHostControlsRow.transform, "CHANGE TIME", 15, UIIconId.Clock,
                new Vector2(0.74f, 0.5f), new Vector2(230f, 38f), theme.surfaceRaised);
            lobbyCycleTimeBtnObj = cycleTimeBtn.gameObject;
            cycleTimeBtn.onClick.AddListener(OnClickLobbyCycleTime);

            // Player Cards Grid (2 columns × 6 rows = up to 12 players)
            GameObject rosterBox = CreateCard("RosterBox", card.transform,
                new Vector2(0.5f, 0.43f), new Vector2(820f, 285f),
                new Color(0.05f, 0.08f, 0.14f, 0.96f), theme.borderGlow);

            lobbyPlayerCountText = CreateText("LobbyPlayerCount", rosterBox.transform, "PLAYERS IN ROOM: 1 / 2", 16, FontStyle.Bold,
                theme.success, new Vector2(0.5f, 0.91f), new Vector2(760f, 26f));

            for (int i = 0; i < 12; i++)
            {
                bool leftCol = i < 6;
                int row = leftCol ? i : (i - 6);
                float colX = leftCol ? 0.26f : 0.74f;
                float rowY = 0.775f - row * 0.135f;

                GameObject slotCard = CreateCard("PlayerSlot_" + i, rosterBox.transform,
                    new Vector2(colX, rowY), new Vector2(368f, 34f),
                    theme.surfaceRaised, new Color(1f, 1f, 1f, 0.14f));

                GameObject avObj = new GameObject("Avatar");
                avObj.transform.SetParent(slotCard.transform, false);
                Image avImg = avObj.AddComponent<Image>();
                avImg.sprite = UISpriteFactory.Circle;
                avImg.color = LobbyAvatarPalette[i % LobbyAvatarPalette.Length];
                avImg.raycastTarget = false;
                RectTransform avRt = avObj.GetComponent<RectTransform>();
                avRt.anchorMin = avRt.anchorMax = new Vector2(0.075f, 0.5f);
                avRt.sizeDelta = new Vector2(20f, 20f);

                Text nameTxt = CreateText("Name", slotCard.transform, "Player", 15, FontStyle.Bold,
                    theme.textPrimary, new Vector2(0.43f, 0.5f), new Vector2(190f, 26f));
                nameTxt.alignment = TextAnchor.MiddleLeft;

                Image crown = UIKit.CreateIcon("Crown", slotCard.transform, UIIconId.Crown,
                    new Vector2(0.69f, 0.5f), new Vector2(18f, 18f), theme.warning);
                crown.gameObject.SetActive(false);

                Image ready = UIKit.CreateIcon("Ready", slotCard.transform, UIIconId.ReadyCheck,
                    new Vector2(0.77f, 0.5f), new Vector2(18f, 18f), theme.success);
                ready.gameObject.SetActive(false);

                Text pingTxt = CreateText("Ping", slotCard.transform, "", 12, FontStyle.Bold,
                    theme.textMuted, new Vector2(0.90f, 0.5f), new Vector2(64f, 22f));
                pingTxt.alignment = TextAnchor.MiddleRight;

                slotCard.SetActive(false);
                lobbyPlayerSlots[i] = new LobbyPlayerSlot
                {
                    root = slotCard,
                    avatarCircle = avImg,
                    nameText = nameTxt,
                    crownIcon = crown,
                    readyIcon = ready,
                    pingText = pingTxt
                };
            }

            lobbyActionStatusText = CreateText("LobbyActionStatus", card.transform, "", 17, FontStyle.Bold,
                theme.warning, new Vector2(0.5f, 0.195f), new Vector2(820f, 30f));

            lobbyPrimaryActionBtn = CreateButton("LobbyPrimaryActionBtn", card.transform, "PRESS READY", 20,
                new Vector2(0.67f, 0.10f), new Vector2(390f, 56f), theme.GetButtonFill(UIButtonVariant.Success));
            lobbyPrimaryActionBtnText = lobbyPrimaryActionBtn.GetComponentInChildren<Text>();
            lobbyPrimaryActionBtnBg = lobbyPrimaryActionBtn.GetComponent<Image>();
            lobbyPrimaryActionBtn.onClick.AddListener(OnClickLobbyPrimaryAction);

            Button leaveBtn = CreateButtonWithIcon("LobbyLeaveBtn", card.transform, "LEAVE LOBBY", 18, UIIconId.Back,
                new Vector2(0.23f, 0.10f), new Vector2(240f, 56f), theme.GetButtonFill(UIButtonVariant.Danger));
            leaveBtn.onClick.AddListener(LeaveOnlineLobby);

            MenuScreenAnimator anim = onlineLobbyPanel.AddComponent<MenuScreenAnimator>();
            anim.Configure(card.GetComponent<RectTransform>(), copyBtn.gameObject);
        }

        private InputField CreateInputField(string objName, Transform parent, string placeholderStr, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.14f, 0.22f, 1f);
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.28f, 0.76f, 1f, 0.55f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            Text textComp = CreateText("Text", go.transform, "", 24, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(size.x - 28f, size.y - 12f));
            textComp.supportRichText = false;

            Text placeholderComp = CreateText("Placeholder", go.transform, placeholderStr, 20, FontStyle.Italic,
                new Color(0.55f, 0.65f, 0.78f, 0.75f), new Vector2(0.5f, 0.5f), new Vector2(size.x - 28f, size.y - 12f));

            InputField input = go.AddComponent<InputField>();
            input.textComponent = textComp;
            input.placeholder = placeholderComp;
            input.characterLimit = 24;
            return input;
        }

        private void BuildQuitConfirmModal()
        {
            quitConfirmOverlay = CreateFullScreenContainer("QuitConfirmOverlay", rootPanel.transform, new Color(0f, 0f, 0f, 0.72f));

            GameObject modal = CreateCard("QuitConfirmCard", quitConfirmOverlay.transform,
                new Vector2(0.5f, 0.5f), new Vector2(560f, 290f),
                new Color(0.06f, 0.08f, 0.14f, 0.98f), new Color(0.95f, 0.32f, 0.36f, 0.65f));
            CreateAccentBar("QuitTopBar", modal.transform, new Vector2(0.5f, 0.99f), new Vector2(560f, 6f), new Color(0.95f, 0.30f, 0.34f));

            CreateText("QuitTitle", modal.transform, "QUIT TAG ARENA?", 32, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.76f), new Vector2(500f, 44f));
            CreateText("QuitBody", modal.transform, "Are you sure you want to exit the game?", 20, FontStyle.Normal,
                new Color(0.78f, 0.84f, 0.92f), new Vector2(0.5f, 0.52f), new Vector2(500f, 40f));

            Button cancelBtn = CreateButton("QuitCancelBtn", modal.transform, "CANCEL", 20,
                new Vector2(0.28f, 0.22f), new Vector2(200f, 54f), new Color(0.20f, 0.25f, 0.34f));
            cancelBtn.onClick.AddListener(CloseQuitConfirm);

            Button confirmBtn = CreateButton("QuitConfirmBtn", modal.transform, "QUIT", 20,
                new Vector2(0.72f, 0.22f), new Vector2(200f, 54f), new Color(0.76f, 0.20f, 0.24f));
            confirmBtn.onClick.AddListener(ConfirmQuit);

            quitConfirmOverlay.SetActive(false);
        }

        private void BuildRoomClosedModal()
        {
            roomClosedOverlay = CreateFullScreenContainer("RoomClosedOverlay", rootPanel.transform, new Color(0f, 0f, 0f, 0.74f));

            GameObject modal = CreateCard("RoomClosedCard", roomClosedOverlay.transform,
                new Vector2(0.5f, 0.5f), new Vector2(600f, 300f),
                new Color(0.06f, 0.08f, 0.14f, 0.98f), new Color(1f, 0.65f, 0.25f, 0.75f));
            CreateAccentBar("RoomClosedTopBar", modal.transform, new Vector2(0.5f, 0.99f), new Vector2(600f, 6f), new Color(1f, 0.65f, 0.25f));

            CreateText("RoomClosedTitle", modal.transform, "ROOM CLOSED", 34, FontStyle.Bold,
                new Color(1f, 0.76f, 0.30f), new Vector2(0.5f, 0.77f), new Vector2(540f, 46f));
            roomClosedBodyText = CreateText("RoomClosedBody", modal.transform,
                "The host has left the lobby and closed the room.", 20, FontStyle.Normal,
                new Color(0.84f, 0.89f, 0.96f), new Vector2(0.5f, 0.50f), new Vector2(540f, 68f));

            Button okBtn = CreateButton("RoomClosedOkBtn", modal.transform, "OK", 22,
                new Vector2(0.5f, 0.20f), new Vector2(220f, 54f), new Color(0.16f, 0.54f, 0.84f));
            okBtn.onClick.AddListener(CloseRoomClosedModal);

            roomClosedOverlay.SetActive(false);
        }

        // --- UI Factory Helpers ---

        private void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private GameObject CreateFullScreenContainer(string objName, Transform parent, Color bgColor)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            StretchFull(go.GetComponent<RectTransform>());
            return go;
        }

        private GameObject CreateCard(string objName, Transform parent, Vector2 anchor, Vector2 size, Color bgColor, Color borderColor)
        {
            UITheme theme = UITheme.Current;
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            // Soft drop shadow behind chamfered panel
            if (size.x >= 260f && size.y >= 100f)
            {
                GameObject sh = new GameObject("SoftShadow");
                sh.transform.SetParent(go.transform, false);
                Image shImg = sh.AddComponent<Image>();
                shImg.sprite = UISpriteFactory.SoftShadow;
                shImg.type = Image.Type.Sliced;
                shImg.color = theme.shadowColor;
                shImg.raycastTarget = false;
                RectTransform shRt = sh.GetComponent<RectTransform>();
                shRt.anchorMin = Vector2.zero;
                shRt.anchorMax = Vector2.one;
                shRt.offsetMin = new Vector2(-16f, -20f);
                shRt.offsetMax = new Vector2(16f, 12f);
            }

            Image img = go.AddComponent<Image>();
            img.sprite = UISpriteFactory.ChamferedPanel;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            GameObject borderObj = new GameObject("GlowBorder");
            borderObj.transform.SetParent(go.transform, false);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.sprite = UISpriteFactory.ChamferedBorder;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;
            StretchFull(borderObj.GetComponent<RectTransform>());

            return go;
        }

        private void CreateAccentBar(string objName, Transform parent, Vector2 anchor, Vector2 size, Color color)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
        }

        private Text CreateText(string objName, Transform parent, string content, int fontSize, FontStyle style, Color color, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            return txt;
        }

        private Button CreateButton(string objName, Transform parent, string label, int fontSize, Vector2 anchor, Vector2 size, Color bgColor)
        {
            UITheme theme = UITheme.Current;
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = UISpriteFactory.ChamferedPanel;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.14f, 1.14f, 1.14f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.selectedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
            colors.disabledColor = theme.disabledTint;
            colors.fadeDuration = theme.buttonTransitionSeconds;
            btn.colors = colors;

            GameObject borderObj = new GameObject("GlowBorder");
            borderObj.transform.SetParent(go.transform, false);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.sprite = UISpriteFactory.ChamferedBorder;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = new Color(theme.primary.r, theme.primary.g, theme.primary.b, 0.32f);
            borderImg.raycastTarget = false;
            StretchFull(borderObj.GetComponent<RectTransform>());

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            // Attach subtle hover-scale / press-squash motion driven by UITheme
            UIButtonMotion motion = go.AddComponent<UIButtonMotion>();
            motion.Configure(btn, borderImg, theme.primary);

            if (!string.IsNullOrEmpty(label))
            {
                Text txt = CreateText("Label", go.transform, label, fontSize, FontStyle.Bold, theme.textPrimary, new Vector2(0.5f, 0.5f), size);
                txt.raycastTarget = false;
            }

            return btn;
        }
    }
}
