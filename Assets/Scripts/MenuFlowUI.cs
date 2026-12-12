using System.Collections.Generic;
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

        private GameObject mainMenuPanel;
        private Text recordsStripText;

        private GameObject playSelectPanel;
        private Text playSelectNoticeText;

        private GameObject settingsPanel;
        private Slider settingsSensitivitySlider;
        private Text settingsSensitivityValueText;
        private Text settingsStatusText;
        private readonly Dictionary<GameAction, Text> keybindButtonTexts = new Dictionary<GameAction, Text>();
        private readonly Dictionary<GameAction, Image> keybindButtonImages = new Dictionary<GameAction, Image>();
        private GameAction? waitingRebindAction;
        private bool rebindSkipFrame;
        private GameObject howToPlayPanel;
        private Text howToPlayBodyText;
        private GameObject quitConfirmOverlay;
        private GameObject roomClosedOverlay;
        private Text roomClosedBodyText;

        // Stage 2: Offline Tag Setup
        private GameObject offlineMapPanel;
        private GameObject offlineDifficultyPanel;
        private GameObject offlineRolePanel;
        private Image offlineNeonBtnBg, offlineWarehouseBtnBg, offlineAtriumBtnBg;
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

        private GameObject onlineLobbyPanel;
        private Text lobbyTitleText;
        private Text lobbyCodeText;
        private Text copyCodeBtnText;
        private Text lobbyConfigSummaryText;
        private Text lobbyPlayerCountText;
        private Text lobbyRosterText;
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

        public void HideMenu()
        {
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
                if (pressAnyKeyText != null)
                {
                    float pulse = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f));
                    Color c = pressAnyKeyText.color;
                    c.a = pulse;
                    pressAnyKeyText.color = c;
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
            PlayClickSfx();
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
            if (recordsStripText == null || GameManager.Instance == null) return;
            GameManager gm = GameManager.Instance;
            string fast = gm.FastestCatchTime > 0f ? $"{gm.FastestCatchTime:F1}s" : "--";
            recordsStripText.text = $"BEST: {gm.BestScore}   •   WINS: {gm.TotalWins}/{gm.TotalMatches}   •   FASTEST: {fast}";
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
            if (TagAudio.Instance != null) TagAudio.Instance.PlayTick();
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
            BuildSettingsPlaceholderScreen();
            BuildHowToPlayPlaceholderScreen();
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
            startScreenPanel = CreateFullScreenContainer("StartScreenPanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.42f));

            // Center-bottom hero card over live orbiting 3D arena
            GameObject card = CreateCard("StartTitleCard", startScreenPanel.transform,
                new Vector2(0.5f, 0.52f), new Vector2(820f, 320f),
                new Color(0.04f, 0.06f, 0.11f, 0.80f), new Color(0.15f, 0.88f, 1f, 0.55f));
            CreateAccentBar("TopGlow", card.transform, new Vector2(0.5f, 0.992f), new Vector2(820f, 6f), new Color(0.15f, 0.88f, 1f));

            Text title = CreateText("GameTitle", card.transform, "TAG ARENA", 74, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.68f), new Vector2(760f, 96f));
            Shadow shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.12f, 0.82f, 1f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -4f);

            CreateAccentBar("TitleDivider", card.transform, new Vector2(0.5f, 0.48f), new Vector2(260f, 3f), new Color(0.15f, 0.88f, 1f));

            CreateText("Subtitle", card.transform, "PARKOUR CHASE & FREEZE MULTIPLAYER", 20, FontStyle.Bold, new Color(0.62f, 0.88f, 1f),
                new Vector2(0.5f, 0.36f), new Vector2(700f, 34f));

            pressAnyKeyText = CreateText("PressAnyKeyText", startScreenPanel.transform, "PRESS ANY KEY TO START", 30, FontStyle.Bold,
                new Color(0.95f, 0.98f, 1f, 1f), new Vector2(0.5f, 0.20f), new Vector2(720f, 52f));
            CreateText("PressHintText", startScreenPanel.transform, "Press any key, click, or tap anywhere", 18, FontStyle.Normal,
                new Color(0.72f, 0.82f, 0.92f, 0.85f), new Vector2(0.5f, 0.145f), new Vector2(600f, 30f));
        }

        private void BuildMainMenuScreen()
        {
            mainMenuPanel = CreateFullScreenContainer("MainMenuPanel", rootPanel.transform, new Color(0f, 0f, 0f, 0f));
            mainMenuPanel.GetComponent<Image>().raycastTarget = false;

            CreateAccentBar("LeftEdgeGlow", mainMenuPanel.transform, new Vector2(0.003f, 0.5f), new Vector2(10f, 1080f), new Color(0.15f, 0.88f, 1f, 0.9f));

            GameObject sidebar = CreateCard("MainMenuCard", mainMenuPanel.transform,
                new Vector2(0.20f, 0.5f), new Vector2(560f, 840f),
                new Color(0.04f, 0.06f, 0.11f, 0.86f), new Color(0.18f, 0.85f, 1f, 0.42f));
            CreateAccentBar("TopBar", sidebar.transform, new Vector2(0.5f, 0.996f), new Vector2(560f, 6f), new Color(0.15f, 0.88f, 1f));

            Text title = CreateText("MenuTitle", sidebar.transform, "TAG ARENA", 48, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.90f), new Vector2(500f, 62f));
            Shadow shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.10f, 0.78f, 1f, 0.55f);
            shadow.effectDistance = new Vector2(0f, -3f);

            CreateText("MenuSub", sidebar.transform, "MAIN MENU", 16, FontStyle.Bold, new Color(0.55f, 0.86f, 1f),
                new Vector2(0.5f, 0.835f), new Vector2(460f, 26f));

            GameObject recordsCard = CreateCard("RecordsStrip", sidebar.transform,
                new Vector2(0.5f, 0.765f), new Vector2(480f, 44f),
                new Color(0.07f, 0.10f, 0.16f, 0.90f), new Color(0.95f, 0.78f, 0.22f, 0.55f));
            recordsStripText = CreateText("RecordsText", recordsCard.transform, "BEST: 0   •   WINS: 0/0   •   FASTEST: --",
                16, FontStyle.Bold, new Color(1f, 0.86f, 0.35f), new Vector2(0.5f, 0.5f), new Vector2(460f, 32f));

            Button playBtn = CreateButton("PlayBtn", sidebar.transform, "PLAY", 28,
                new Vector2(0.5f, 0.62f), new Vector2(460f, 76f), new Color(0.12f, 0.66f, 0.44f));
            playBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.PlaySelect, pushHistory: true); });

            Button settingsBtn = CreateButton("SettingsBtn", sidebar.transform, "SETTINGS", 22,
                new Vector2(0.5f, 0.495f), new Vector2(460f, 60f), new Color(0.16f, 0.22f, 0.33f));
            settingsBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.Settings, pushHistory: true); });

            Button howToPlayBtn = CreateButton("HowToPlayBtn", sidebar.transform, "HOW TO PLAY", 22,
                new Vector2(0.5f, 0.39f), new Vector2(460f, 60f), new Color(0.16f, 0.22f, 0.33f));
            howToPlayBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.HowToPlay, pushHistory: true); });

            Button quitBtn = CreateButton("QuitBtn", sidebar.transform, "QUIT", 22,
                new Vector2(0.5f, 0.265f), new Vector2(460f, 58f), new Color(0.58f, 0.18f, 0.22f));
            quitBtn.onClick.AddListener(OpenQuitConfirm);

            Button backBtn = CreateButton("BackToStartBtn", sidebar.transform, "← BACK TO TITLE", 18,
                new Vector2(0.5f, 0.11f), new Vector2(260f, 46f), new Color(0.14f, 0.17f, 0.24f));
            backBtn.onClick.AddListener(GoBack);
        }

        private void BuildPlaySelectScreen()
        {
            playSelectPanel = CreateFullScreenContainer("PlaySelectPanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.50f));

            GameObject card = CreateCard("PlaySelectCard", playSelectPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(880f, 560f),
                new Color(0.04f, 0.06f, 0.11f, 0.90f), new Color(0.18f, 0.85f, 1f, 0.45f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(880f, 6f), new Color(0.15f, 0.88f, 1f));

            CreateText("PlayHeader", card.transform, "SELECT PLAY MODE", 38, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.86f), new Vector2(760f, 52f));
            CreateText("PlaySub", card.transform, "Choose solo AI Tag or online multiplayer lobbies", 18, FontStyle.Normal,
                new Color(0.68f, 0.82f, 0.94f), new Vector2(0.5f, 0.775f), new Vector2(700f, 30f));

            // Offline Option Card Button
            Button offlineBtn = CreateButton("OfflineBtn", card.transform, "", 24,
                new Vector2(0.28f, 0.48f), new Vector2(360f, 220f), new Color(0.08f, 0.40f, 0.34f));
            CreateAccentBar("OfflineTop", offlineBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(360f, 6f), new Color(0.16f, 0.85f, 0.62f));
            Text offTitle = CreateText("OfflineTitle", offlineBtn.transform, "OFFLINE", 34, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.64f), new Vector2(320f, 46f));
            offTitle.raycastTarget = false;
            Text offDesc = CreateText("OfflineDesc", offlineBtn.transform, "Tag vs AI\n3 Tag Maps • Difficulty • Role", 18, FontStyle.Normal,
                new Color(0.75f, 0.96f, 0.88f), new Vector2(0.5f, 0.34f), new Vector2(320f, 66f));
            offDesc.raycastTarget = false;
            offlineBtn.onClick.AddListener(() =>
            {
                PlayClickSfx();
                if (selectedOfflineMap == ArenaMap.MegaCompound) selectedOfflineMap = ArenaMap.NeonArena;
                ShowScreen(MenuScreen.OfflineMapSelect, pushHistory: true);
            });

            // Online Option Card Button
            Button onlineBtn = CreateButton("OnlineBtn", card.transform, "", 24,
                new Vector2(0.72f, 0.48f), new Vector2(360f, 220f), new Color(0.24f, 0.22f, 0.56f));
            CreateAccentBar("OnlineTop", onlineBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(360f, 6f), new Color(0.58f, 0.50f, 1f));
            Text onTitle = CreateText("OnlineTitle", onlineBtn.transform, "ONLINE", 34, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.64f), new Vector2(320f, 46f));
            onTitle.raycastTarget = false;
            Text onDesc = CreateText("OnlineDesc", onlineBtn.transform, "Host or Join with Room Code\nTag (2P) & Tag Freeze (Up to 12P)", 18, FontStyle.Normal,
                new Color(0.84f, 0.82f, 1f), new Vector2(0.5f, 0.34f), new Vector2(320f, 66f));
            onDesc.raycastTarget = false;
            onlineBtn.onClick.AddListener(() =>
            {
                PlayClickSfx();
                BindNetworkEvents();
                ShowScreen(MenuScreen.OnlineModeSelect, pushHistory: true);
            });

            playSelectNoticeText = CreateText("PlayNotice", card.transform, "", 18, FontStyle.Bold,
                new Color(1f, 0.86f, 0.38f), new Vector2(0.5f, 0.21f), new Vector2(780f, 36f));

            Button backBtn = CreateButton("PlayBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.5f, 0.105f), new Vector2(220f, 50f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);
        }

        private void RefreshSettingsUI()
        {
            if (settingsSensitivitySlider != null)
            {
                float sens = KeyBindings.GetSavedSensitivity(0.14f);
                if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
                {
                    sens = GameManager.Instance.PlayerFps.MouseSensitivity;
                }
                settingsSensitivitySlider.SetValueWithoutNotify(sens);
                if (settingsSensitivityValueText != null)
                {
                    settingsSensitivityValueText.text = $"{sens:F2}";
                }
            }

            foreach (GameAction action in KeyBindings.AllActions)
            {
                bool isListening = waitingRebindAction.HasValue && waitingRebindAction.Value == action;
                if (keybindButtonTexts.TryGetValue(action, out Text txt) && txt != null)
                {
                    txt.text = isListening ? "PRESS KEY..." : KeyBindings.GetDisplayName(action);
                }
                if (keybindButtonImages.TryGetValue(action, out Image img) && img != null)
                {
                    img.color = isListening
                        ? new Color(0.86f, 0.52f, 0.12f, 1f)
                        : new Color(0.14f, 0.20f, 0.31f, 1f);
                }
            }
        }

        private void StartRebind(GameAction action)
        {
            PlayClickSfx();
            waitingRebindAction = action;
            rebindSkipFrame = true;
            RefreshSettingsUI();
            if (settingsStatusText != null)
            {
                settingsStatusText.text = $"Press any key or mouse button for '{KeyBindings.GetActionLabel(action)}' (ESC to cancel)";
            }
        }

        private void OnClickResetSettingsDefaults()
        {
            PlayClickSfx();
            waitingRebindAction = null;
            KeyBindings.ResetAllToDefaults();
            if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
            {
                GameManager.Instance.PlayerFps.MouseSensitivity = KeyBindings.GetSavedSensitivity(0.14f);
            }
            RefreshSettingsUI();
            if (settingsStatusText != null)
            {
                settingsStatusText.text = "Restored default sensitivity and key bindings.";
            }
        }

        private void OnSettingsSensitivityChanged(float val)
        {
            if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
            {
                GameManager.Instance.PlayerFps.MouseSensitivity = val;
            }
            else
            {
                KeyBindings.SaveSensitivity(val);
            }
            if (settingsSensitivityValueText != null)
            {
                settingsSensitivityValueText.text = $"{val:F2}";
            }
        }

        private void BuildSettingsPlaceholderScreen()
        {
            settingsPanel = CreateFullScreenContainer("SettingsPlaceholderPanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.55f));

            GameObject card = CreateCard("SettingsCard", settingsPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(960f, 740f),
                new Color(0.04f, 0.06f, 0.11f, 0.94f), new Color(0.18f, 0.85f, 1f, 0.45f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.995f), new Vector2(960f, 6f), new Color(0.15f, 0.88f, 1f));

            CreateText("SettingsTitle", card.transform, "SETTINGS", 38, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.925f), new Vector2(640f, 50f));

            // Mouse Sensitivity Section
            GameObject sensBox = CreateCard("SensitivityBox", card.transform,
                new Vector2(0.5f, 0.79f), new Vector2(860f, 102f),
                new Color(0.07f, 0.10f, 0.17f, 0.95f), new Color(0.18f, 0.85f, 1f, 0.28f));

            Text sensLabel = CreateText("SensLabel", sensBox.transform, "MOUSE SENSITIVITY", 20, FontStyle.Bold,
                new Color(0.68f, 0.90f, 1f), new Vector2(0.26f, 0.72f), new Vector2(380f, 30f));
            sensLabel.alignment = TextAnchor.MiddleLeft;

            settingsSensitivityValueText = CreateText("SensValue", sensBox.transform, "0.14", 20, FontStyle.Bold,
                Color.white, new Vector2(0.88f, 0.72f), new Vector2(120f, 30f));
            settingsSensitivityValueText.alignment = TextAnchor.MiddleRight;

            settingsSensitivitySlider = CreateSlider("SettingsSensitivitySlider", sensBox.transform,
                new Vector2(0.5f, 0.30f), new Vector2(800f, 24f), 0.03f, 0.50f, 0.14f);
            settingsSensitivitySlider.onValueChanged.AddListener(OnSettingsSensitivityChanged);

            // Key Bindings Section (2 columns, all editable)
            GameObject bindsBox = CreateCard("KeyBindingsBox", card.transform,
                new Vector2(0.5f, 0.445f), new Vector2(860f, 370f),
                new Color(0.07f, 0.10f, 0.17f, 0.95f), new Color(0.18f, 0.85f, 1f, 0.28f));

            CreateText("BindsHeader", bindsBox.transform, "KEY BINDINGS  (CLICK ANY KEY TO REBIND)", 19, FontStyle.Bold,
                new Color(0.68f, 0.90f, 1f), new Vector2(0.5f, 0.91f), new Vector2(800f, 28f));

            keybindButtonTexts.Clear();
            keybindButtonImages.Clear();

            GameAction[] actions = KeyBindings.AllActions;
            int leftCount = (actions.Length + 1) / 2; // 6 on left, 5 on right
            for (int i = 0; i < actions.Length; i++)
            {
                bool isLeft = i < leftCount;
                int row = isLeft ? i : (i - leftCount);
                float colAnchorX = isLeft ? 0.255f : 0.745f;
                float rowAnchorY = 0.775f - row * 0.132f;
                CreateEditableKeybindRow(bindsBox.transform, actions[i], colAnchorX, rowAnchorY);
            }

            settingsStatusText = CreateText("SettingsStatusText", card.transform, "Click a binding button, then press a new key or mouse button.",
                17, FontStyle.Bold, new Color(1f, 0.86f, 0.38f), new Vector2(0.5f, 0.155f), new Vector2(860f, 30f));

            Button resetBtn = CreateButton("ResetDefaultsBtn", card.transform, "RESET DEFAULTS", 19,
                new Vector2(0.32f, 0.075f), new Vector2(240f, 50f), new Color(0.28f, 0.22f, 0.36f));
            resetBtn.onClick.AddListener(OnClickResetSettingsDefaults);

            Button backBtn = CreateButton("SettingsBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.68f, 0.075f), new Vector2(240f, 50f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);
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

        private void RefreshHowToPlayUI()
        {
            if (howToPlayBodyText == null) return;
            string moveKeys = $"{KeyBindings.GetDisplayName(GameAction.MoveForward)}/{KeyBindings.GetDisplayName(GameAction.MoveLeft)}/{KeyBindings.GetDisplayName(GameAction.MoveBack)}/{KeyBindings.GetDisplayName(GameAction.MoveRight)}";
            string sprintKey = KeyBindings.GetDisplayName(GameAction.Sprint);
            string jumpKey = KeyBindings.GetDisplayName(GameAction.Jump);
            string tagKey = KeyBindings.GetDisplayName(GameAction.TagCatch);
            string abilityKey = KeyBindings.GetDisplayName(GameAction.AbilityInteract);
            string dashKey = KeyBindings.GetDisplayName(GameAction.FrostDash);
            string sonarKey = KeyBindings.GetDisplayName(GameAction.GlobalSonar);

            howToPlayBodyText.text =
                "• RUNNERS: Outrun the Chaser, collect coins, use jump pads & hiding pods, and survive the timer.\n" +
                "• CHASERS: Hunt down Runners and tag them before time runs out.\n\n" +
                $"• CONTROLS: [{moveKeys}] Move  •  [{sprintKey}] Sprint  •  [{jumpKey}] Jump / Vault\n" +
                $"• ACTIONS: [{tagKey}] Tag / Freeze  •  [{abilityKey}] Use Pickup Ability / Interact / Unfreeze\n\n" +
                "TAG FREEZE CHASER ABILITIES:\n" +
                $"• [{dashKey}] FROST DASH: Burst forward at high speed for 1.8s (7s cooldown).\n" +
                $"• [{sonarKey}] GLOBAL SONAR: Reveal all unfrozen Runners with tracker beacons for 4.5s (12s cooldown).";
        }

        private void BuildHowToPlayPlaceholderScreen()
        {
            howToPlayPanel = CreateFullScreenContainer("HowToPlayPlaceholderPanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.52f));

            GameObject card = CreateCard("HowToPlayCard", howToPlayPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(840f, 560f),
                new Color(0.04f, 0.06f, 0.11f, 0.92f), new Color(0.18f, 0.85f, 1f, 0.45f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(840f, 6f), new Color(0.15f, 0.88f, 1f));

            CreateText("HowToTitle", card.transform, "HOW TO PLAY", 38, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.88f), new Vector2(720f, 52f));
            howToPlayBodyText = CreateText("HowToBody", card.transform, "",
                19, FontStyle.Normal, new Color(0.78f, 0.87f, 0.96f),
                new Vector2(0.5f, 0.50f), new Vector2(760f, 320f));
            howToPlayBodyText.alignment = TextAnchor.MiddleLeft;
            RefreshHowToPlayUI();

            Button backBtn = CreateButton("HowToBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.5f, 0.11f), new Vector2(220f, 52f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);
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

            Color activeColor = new Color(0.10f, 0.56f, 0.44f, 1f);
            Color idleColor = new Color(0.13f, 0.17f, 0.25f, 1f);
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

        private void BuildOfflineMapScreen()
        {
            // Left translucent sidebar so the player sees the live 3D map preview orbiting on the right
            offlineMapPanel = CreateFullScreenContainer("OfflineMapPanel", rootPanel.transform, new Color(0f, 0f, 0f, 0f));
            offlineMapPanel.GetComponent<Image>().raycastTarget = false;

            GameObject card = CreateCard("OfflineMapCard", offlineMapPanel.transform,
                new Vector2(0.22f, 0.5f), new Vector2(620f, 760f),
                new Color(0.04f, 0.06f, 0.11f, 0.88f), new Color(0.16f, 0.85f, 0.62f, 0.55f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.995f), new Vector2(620f, 6f), new Color(0.16f, 0.85f, 0.62f));

            CreateText("StepLabel", card.transform, "OFFLINE TAG  •  STEP 1 OF 3", 16, FontStyle.Bold,
                new Color(0.45f, 0.95f, 0.78f), new Vector2(0.5f, 0.92f), new Vector2(540f, 26f));
            CreateText("MapTitle", card.transform, "SELECT MAP", 38, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.85f), new Vector2(540f, 52f));
            CreateText("MapHint", card.transform, "Choose one of the 3 Tag arenas (live 3D preview)", 17, FontStyle.Normal,
                new Color(0.72f, 0.85f, 0.92f), new Vector2(0.5f, 0.78f), new Vector2(540f, 28f));

            Button neonBtn = CreateChoiceCard("OfflineMap_Neon", card.transform,
                "1. NEON ARENA", "60×60 Midnight Cyber Arena • Fast vertical parkour",
                new Vector2(0.5f, 0.64f), new Vector2(520f, 108f));
            offlineNeonBtnBg = neonBtn.GetComponent<Image>();
            neonBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineMap(ArenaMap.NeonArena); });

            Button warehouseBtn = CreateChoiceCard("OfflineMap_Warehouse", card.transform,
                "2. CARGO WAREHOUSE", "80×80 Industrial Sunset Yard • Shipping containers & ramps",
                new Vector2(0.5f, 0.47f), new Vector2(520f, 108f));
            offlineWarehouseBtnBg = warehouseBtn.GetComponent<Image>();
            warehouseBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineMap(ArenaMap.CargoWarehouse); });

            Button atriumBtn = CreateChoiceCard("OfflineMap_Atrium", card.transform,
                "3. CYBER ATRIUM", "90×90 Two-Story Synthwave Mall • Multi-level sightlines",
                new Vector2(0.5f, 0.30f), new Vector2(520f, 108f));
            offlineAtriumBtnBg = atriumBtn.GetComponent<Image>();
            atriumBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineMap(ArenaMap.CyberAtrium); });

            Button backBtn = CreateButton("OfflineMapBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.28f, 0.11f), new Vector2(220f, 54f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);

            Button nextBtn = CreateButton("OfflineMapNextBtn", card.transform, "NEXT →", 22,
                new Vector2(0.72f, 0.11f), new Vector2(220f, 54f), new Color(0.12f, 0.66f, 0.44f));
            nextBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.OfflineDifficultySelect, pushHistory: true); });
        }

        private void BuildOfflineDifficultyScreen()
        {
            offlineDifficultyPanel = CreateFullScreenContainer("OfflineDifficultyPanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.50f));

            GameObject card = CreateCard("OfflineDiffCard", offlineDifficultyPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(780f, 640f),
                new Color(0.04f, 0.06f, 0.11f, 0.92f), new Color(0.16f, 0.85f, 0.62f, 0.55f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(780f, 6f), new Color(0.16f, 0.85f, 0.62f));

            CreateText("StepLabel", card.transform, "OFFLINE TAG  •  STEP 2 OF 3", 16, FontStyle.Bold,
                new Color(0.45f, 0.95f, 0.78f), new Vector2(0.5f, 0.915f), new Vector2(680f, 26f));
            CreateText("DiffTitle", card.transform, "SELECT DIFFICULTY", 38, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.84f), new Vector2(680f, 52f));
            offlineDiffSummaryText = CreateText("DiffSummary", card.transform, "", 16, FontStyle.Bold,
                new Color(0.72f, 0.88f, 0.96f), new Vector2(0.5f, 0.765f), new Vector2(680f, 28f));

            Button easyBtn = CreateChoiceCard("OfflineDiff_Easy", card.transform,
                "EASY", "Relaxed AI speed & reaction — great for warming up",
                new Vector2(0.5f, 0.62f), new Vector2(640f, 92f));
            offlineEasyBtnBg = easyBtn.GetComponent<Image>();
            easyBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineDifficulty(DifficultyLevel.Easy); });

            Button medBtn = CreateChoiceCard("OfflineDiff_Medium", card.transform,
                "MEDIUM", "Balanced AI chase speed & smart parkour evasion",
                new Vector2(0.5f, 0.455f), new Vector2(640f, 92f));
            offlineMediumBtnBg = medBtn.GetComponent<Image>();
            medBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineDifficulty(DifficultyLevel.Normal); });

            Button hardBtn = CreateChoiceCard("OfflineDiff_Hard", card.transform,
                "HARD", "Fast, relentless AI with razor-sharp reaction times",
                new Vector2(0.5f, 0.29f), new Vector2(640f, 92f));
            offlineHardBtnBg = hardBtn.GetComponent<Image>();
            hardBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineDifficulty(DifficultyLevel.Hard); });

            Button backBtn = CreateButton("OfflineDiffBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.30f, 0.11f), new Vector2(220f, 54f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);

            Button nextBtn = CreateButton("OfflineDiffNextBtn", card.transform, "NEXT →", 22,
                new Vector2(0.70f, 0.11f), new Vector2(220f, 54f), new Color(0.12f, 0.66f, 0.44f));
            nextBtn.onClick.AddListener(() => { PlayClickSfx(); ShowScreen(MenuScreen.OfflineRoleSelect, pushHistory: true); });
        }

        private void BuildOfflineRoleScreen()
        {
            offlineRolePanel = CreateFullScreenContainer("OfflineRolePanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.50f));

            GameObject card = CreateCard("OfflineRoleCard", offlineRolePanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(860f, 580f),
                new Color(0.04f, 0.06f, 0.11f, 0.92f), new Color(0.16f, 0.85f, 0.62f, 0.55f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.994f), new Vector2(860f, 6f), new Color(0.16f, 0.85f, 0.62f));

            CreateText("StepLabel", card.transform, "OFFLINE TAG  •  STEP 3 OF 3", 16, FontStyle.Bold,
                new Color(0.45f, 0.95f, 0.78f), new Vector2(0.5f, 0.91f), new Vector2(740f, 26f));
            CreateText("RoleTitle", card.transform, "SELECT YOUR ROLE", 38, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.83f), new Vector2(740f, 52f));
            offlineRoleSummaryText = CreateText("RoleSummary", card.transform, "", 16, FontStyle.Bold,
                new Color(0.72f, 0.88f, 0.96f), new Vector2(0.5f, 0.745f), new Vector2(740f, 28f));

            // Runner card
            Button runnerBtn = CreateButton("OfflineRole_Runner", card.transform, "", 24,
                new Vector2(0.28f, 0.46f), new Vector2(340f, 220f), new Color(0.10f, 0.52f, 0.78f));
            offlineRunnerBtnBg = runnerBtn.GetComponent<Image>();
            CreateAccentBar("RunnerTop", runnerBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(340f, 6f), new Color(0.20f, 0.88f, 1f));
            Text rTitle = CreateText("RunnerTitle", runnerBtn.transform, "RUNNER", 34, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.66f), new Vector2(300f, 46f));
            rTitle.raycastTarget = false;
            Text rDesc = CreateText("RunnerDesc", runnerBtn.transform, "Evade the AI Chaser,\ncollect coins & survive the round!", 18, FontStyle.Normal,
                new Color(0.84f, 0.95f, 1f), new Vector2(0.5f, 0.34f), new Vector2(300f, 70f));
            rDesc.raycastTarget = false;
            runnerBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineRole(PlayerRole.Runner); });

            // Chaser card
            Button chaserBtn = CreateButton("OfflineRole_Chaser", card.transform, "", 24,
                new Vector2(0.72f, 0.46f), new Vector2(340f, 220f), new Color(0.13f, 0.17f, 0.25f));
            offlineChaserBtnBg = chaserBtn.GetComponent<Image>();
            CreateAccentBar("ChaserTop", chaserBtn.transform, new Vector2(0.5f, 0.985f), new Vector2(340f, 6f), new Color(1f, 0.36f, 0.34f));
            Text cTitle = CreateText("ChaserTitle", chaserBtn.transform, "CHASER", 34, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.66f), new Vector2(300f, 46f));
            cTitle.raycastTarget = false;
            Text cDesc = CreateText("ChaserDesc", chaserBtn.transform, "Hunt down the AI Runner,\nuse pickups & tag them fast!", 18, FontStyle.Normal,
                new Color(1f, 0.86f, 0.86f), new Vector2(0.5f, 0.34f), new Vector2(300f, 70f));
            cDesc.raycastTarget = false;
            chaserBtn.onClick.AddListener(() => { PlayClickSfx(); SelectOfflineRole(PlayerRole.Chaser); });

            Button backBtn = CreateButton("OfflineRoleBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.28f, 0.12f), new Vector2(220f, 56f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);

            Button startBtn = CreateButton("OfflineStartMatchBtn", card.transform, "START MATCH", 24,
                new Vector2(0.72f, 0.12f), new Vector2(280f, 56f), new Color(0.12f, 0.68f, 0.44f));
            startBtn.onClick.AddListener(StartOfflineMatch);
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

        private void OnClickCopyRoomCode()
        {
            PlayClickSfx();
            string code = NetworkMatchManager.Instance != null ? NetworkMatchManager.Instance.CurrentJoinCode : "";
            if (string.IsNullOrEmpty(code) && NetworkPlayerSync.HostInstance != null)
                code = NetworkPlayerSync.HostInstance.SyncedJoinCode;

            if (!string.IsNullOrEmpty(code))
            {
                GUIUtility.systemCopyBuffer = code;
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

        private void RefreshOnlineLobbyUI()
        {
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
            if (lobbyCodeText != null) lobbyCodeText.text = string.IsNullOrEmpty(code) ? "SYNCING..." : code;

            if (lobbyConfigSummaryText != null)
            {
                if (mode == GameMode.FreezeTag)
                {
                    lobbyConfigSummaryText.text = $"MAP: {GetMapDisplayName(map).ToUpperInvariant()}  •  NO TIME LIMIT  •  {chasers} CHASER / {runners} RUNNER";
                }
                else
                {
                    lobbyConfigSummaryText.text = $"MAP: {GetMapDisplayName(map).ToUpperInvariant()}  •  TIME: {timeSec / 60} MIN  •  RANDOM ROLES";
                }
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

            if (lobbyRosterText != null)
            {
                string roster = "";
                for (int i = 0; i < NetworkPlayerSync.AllPlayers.Count; i++)
                {
                    NetworkPlayerSync p = NetworkPlayerSync.AllPlayers[i];
                    if (p == null) continue;
                    string youTag = p.IsOwner ? " (YOU)" : "";
                    string readyTag = mode == GameMode.Classic1v1
                        ? (p.IsReady ? "   [READY]" : "   [NOT READY]")
                        : "";
                    roster += $"•  {p.DisplayName}{youTag}{readyTag}\n";
                }
                if (string.IsNullOrEmpty(roster)) roster = "Connecting to lobby...";
                lobbyRosterText.text = roster.TrimEnd('\n');
            }

            if (lobbyPrimaryActionBtn != null && lobbyPrimaryActionBtnText != null && lobbyPrimaryActionBtnBg != null)
            {
                if (mode == GameMode.Classic1v1)
                {
                    lobbyPrimaryActionBtn.gameObject.SetActive(true);
                    bool canReady = joined == 2;
                    bool myReady = local != null && local.IsReady;
                    lobbyPrimaryActionBtn.interactable = canReady;
                    lobbyPrimaryActionBtnText.text = myReady ? "READY ✓  (CLICK TO UNREADY)" : "PRESS READY";
                    lobbyPrimaryActionBtnBg.color = !canReady
                        ? new Color(0.22f, 0.25f, 0.32f)
                        : (myReady ? new Color(0.14f, 0.52f, 0.36f) : new Color(0.12f, 0.68f, 0.44f));

                    if (lobbyActionStatusText != null)
                    {
                        lobbyActionStatusText.text = joined < 2
                            ? "Waiting for Player 2 to join..."
                            : "Both players must press Ready. Roles are assigned randomly!";
                    }
                }
                else
                {
                    if (isHost)
                    {
                        lobbyPrimaryActionBtn.gameObject.SetActive(true);
                        bool exactMatch = joined == targetTotal;
                        lobbyPrimaryActionBtn.interactable = exactMatch;
                        lobbyPrimaryActionBtnText.text = "START MATCH";
                        lobbyPrimaryActionBtnBg.color = exactMatch
                            ? new Color(0.42f, 0.28f, 0.82f)
                            : new Color(0.22f, 0.25f, 0.32f);

                        if (lobbyActionStatusText != null)
                        {
                            int needed = targetTotal - joined;
                            lobbyActionStatusText.text = exactMatch
                                ? $"All {targetTotal} players joined! Press Start to assign random roles."
                                : (needed > 0
                                    ? $"Waiting for {needed} more player(s) to match {chasers} Chaser + {runners} Runner."
                                    : $"Too many players ({joined}/{targetTotal}) — adjust counts or wait.");
                        }
                    }
                    else
                    {
                        lobbyPrimaryActionBtn.gameObject.SetActive(false);
                        if (lobbyActionStatusText != null)
                        {
                            lobbyActionStatusText.text = joined == targetTotal
                                ? "Room is ready! Waiting for Host to start the match..."
                                : $"Waiting for players ({joined}/{targetTotal}) and Host to start...";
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

            Button backBtn = CreateButton("OnlineModeBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.5f, 0.105f), new Vector2(220f, 52f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);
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

            Button backBtn = CreateButton("HostOrJoinBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.5f, 0.11f), new Vector2(220f, 52f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);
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

            Button hostLanBtn = CreateButton("CreateLanRoomBtn", card.transform, "HOST LOCAL (LAN TEST)", 16,
                new Vector2(0.71f, 0.08f), new Vector2(270f, 46f), new Color(0.22f, 0.26f, 0.38f));
            hostLanBtn.onClick.AddListener(() => OnClickCreateOnlineRoom(lanMode: true));

            Button backBtn = CreateButton("HostSetupBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.26f, 0.08f), new Vector2(220f, 46f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);
        }

        private void BuildOnlineJoinScreen()
        {
            onlineJoinPanel = CreateFullScreenContainer("OnlineJoinPanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.52f));

            GameObject card = CreateCard("JoinRoomCard", onlineJoinPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(700f, 460f),
                new Color(0.04f, 0.06f, 0.11f, 0.94f), new Color(0.22f, 0.68f, 1f, 0.55f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.993f), new Vector2(700f, 6f), new Color(0.22f, 0.68f, 1f));

            onlineJoinHeaderText = CreateText("JoinHeader", card.transform, "JOIN ROOM", 36, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.85f), new Vector2(620f, 48f));
            CreateText("JoinPrompt", card.transform, "Enter the host's Room Code (or LAN IP such as 127.0.0.1)", 17, FontStyle.Normal,
                new Color(0.74f, 0.84f, 0.95f), new Vector2(0.5f, 0.74f), new Vector2(620f, 28f));

            onlineJoinCodeInput = CreateInputField("JoinCodeInput", card.transform, "ENTER ROOM CODE",
                new Vector2(0.5f, 0.56f), new Vector2(480f, 60f));

            onlineJoinErrorText = CreateText("JoinErrorText", card.transform, "", 17, FontStyle.Bold,
                new Color(1f, 0.42f, 0.42f), new Vector2(0.5f, 0.40f), new Vector2(620f, 52f));

            Button backBtn = CreateButton("JoinBackBtn", card.transform, "← BACK", 20,
                new Vector2(0.30f, 0.16f), new Vector2(210f, 54f), new Color(0.18f, 0.22f, 0.30f));
            backBtn.onClick.AddListener(GoBack);

            onlineJoinSubmitBtn = CreateButton("JoinSubmitBtn", card.transform, "JOIN ROOM", 22,
                new Vector2(0.70f, 0.16f), new Vector2(240f, 54f), new Color(0.16f, 0.54f, 0.84f));
            onlineJoinSubmitBtn.onClick.AddListener(OnClickSubmitJoinRoom);
        }

        private void BuildOnlineLobbyScreen()
        {
            onlineLobbyPanel = CreateFullScreenContainer("OnlineLobbyPanel", rootPanel.transform, new Color(0.02f, 0.04f, 0.08f, 0.50f));

            GameObject card = CreateCard("OnlineLobbyCard", onlineLobbyPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(860f, 720f),
                new Color(0.04f, 0.06f, 0.11f, 0.93f), new Color(0.52f, 0.44f, 1f, 0.55f));
            CreateAccentBar("TopBar", card.transform, new Vector2(0.5f, 0.995f), new Vector2(860f, 6f), new Color(0.52f, 0.44f, 1f));

            lobbyTitleText = CreateText("LobbyTitle", card.transform, "ONLINE LOBBY", 34, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.925f), new Vector2(760f, 46f));

            // Room Code Banner + Copy/Share Button
            GameObject codeBox = CreateCard("RoomCodeBox", card.transform,
                new Vector2(0.5f, 0.81f), new Vector2(760f, 84f),
                new Color(0.07f, 0.11f, 0.18f, 0.98f), new Color(0.18f, 0.85f, 1f, 0.45f));

            Text codeLbl = CreateText("CodeLbl", codeBox.transform, "ROOM CODE:", 18, FontStyle.Bold,
                new Color(0.68f, 0.88f, 1f), new Vector2(0.16f, 0.5f), new Vector2(180f, 36f));
            codeLbl.alignment = TextAnchor.MiddleLeft;

            lobbyCodeText = CreateText("CodeVal", codeBox.transform, "------", 34, FontStyle.Bold,
                new Color(1f, 0.88f, 0.35f), new Vector2(0.46f, 0.5f), new Vector2(280f, 48f));

            Button copyBtn = CreateButton("CopyCodeBtn", codeBox.transform, "COPY / SHARE", 17,
                new Vector2(0.82f, 0.5f), new Vector2(200f, 48f), new Color(0.16f, 0.52f, 0.82f));
            copyCodeBtnText = copyBtn.GetComponentInChildren<Text>();
            copyBtn.onClick.AddListener(OnClickCopyRoomCode);

            // Config Summary + Host quick-tweak buttons
            lobbyConfigSummaryText = CreateText("LobbyConfigSummary", card.transform, "", 18, FontStyle.Bold,
                new Color(0.75f, 0.90f, 1f), new Vector2(0.5f, 0.71f), new Vector2(780f, 30f));

            lobbyHostControlsRow = new GameObject("LobbyHostControlsRow");
            lobbyHostControlsRow.transform.SetParent(card.transform, false);
            RectTransform rowRt = lobbyHostControlsRow.AddComponent<RectTransform>();
            rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.645f);
            rowRt.sizeDelta = new Vector2(540f, 42f);

            Button cycleMapBtn = CreateButton("LobbyCycleMapBtn", lobbyHostControlsRow.transform, "CHANGE MAP", 16,
                new Vector2(0.26f, 0.5f), new Vector2(220f, 38f), new Color(0.18f, 0.24f, 0.36f));
            lobbyCycleMapBtnRt = cycleMapBtn.GetComponent<RectTransform>();
            cycleMapBtn.onClick.AddListener(OnClickLobbyCycleMap);

            Button cycleTimeBtn = CreateButton("LobbyCycleTimeBtn", lobbyHostControlsRow.transform, "CHANGE TIME", 16,
                new Vector2(0.74f, 0.5f), new Vector2(220f, 38f), new Color(0.18f, 0.24f, 0.36f));
            lobbyCycleTimeBtnObj = cycleTimeBtn.gameObject;
            cycleTimeBtn.onClick.AddListener(OnClickLobbyCycleTime);

            // Player Roster Box
            GameObject rosterBox = CreateCard("RosterBox", card.transform,
                new Vector2(0.5f, 0.43f), new Vector2(760f, 235f),
                new Color(0.06f, 0.09f, 0.15f, 0.96f), new Color(0.35f, 0.75f, 1f, 0.30f));

            lobbyPlayerCountText = CreateText("LobbyPlayerCount", rosterBox.transform, "PLAYERS IN ROOM: 1 / 2", 18, FontStyle.Bold,
                new Color(0.45f, 0.95f, 0.78f), new Vector2(0.5f, 0.88f), new Vector2(700f, 28f));

            lobbyRosterText = CreateText("LobbyRosterText", rosterBox.transform, "", 19, FontStyle.Normal,
                Color.white, new Vector2(0.5f, 0.44f), new Vector2(700f, 165f));
            lobbyRosterText.alignment = TextAnchor.UpperLeft;

            lobbyActionStatusText = CreateText("LobbyActionStatus", card.transform, "", 17, FontStyle.Bold,
                new Color(1f, 0.86f, 0.38f), new Vector2(0.5f, 0.215f), new Vector2(780f, 32f));

            lobbyPrimaryActionBtn = CreateButton("LobbyPrimaryActionBtn", card.transform, "PRESS READY", 22,
                new Vector2(0.67f, 0.115f), new Vector2(360f, 58f), new Color(0.12f, 0.68f, 0.44f));
            lobbyPrimaryActionBtnText = lobbyPrimaryActionBtn.GetComponentInChildren<Text>();
            lobbyPrimaryActionBtnBg = lobbyPrimaryActionBtn.GetComponent<Image>();
            lobbyPrimaryActionBtn.onClick.AddListener(OnClickLobbyPrimaryAction);

            Button leaveBtn = CreateButton("LobbyLeaveBtn", card.transform, "← LEAVE LOBBY", 19,
                new Vector2(0.24f, 0.115f), new Vector2(240f, 58f), new Color(0.54f, 0.18f, 0.22f));
            leaveBtn.onClick.AddListener(LeaveOnlineLobby);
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
