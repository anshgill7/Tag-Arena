using System.Collections.Generic;
using TagGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TagGame
{
    public class UIManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject homePanel;
        [SerializeField] private GameObject readyPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject roundOverPanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Ready Check")]
        [SerializeField] private Text readyRoleText;
        [SerializeField] private Text readyTimerText;
        [SerializeField] private Text readyStatusText;
        [SerializeField] private Button readyButton;

        [Header("Home & Difficulty")]
        [SerializeField] private Text highScoreBannerText;
        [SerializeField] private Text startRoleBtnText;
        [SerializeField] private Image startRoleBtnBg;
        [SerializeField] private GameObject settingsDrawerPanel;
        [SerializeField] private Text drawerBtnText;
        [SerializeField] private Image easyBtnBg, normalBtnBg, hardBtnBg, customBtnBg;
        [SerializeField] private Image neonMapBtnBg, warehouseMapBtnBg, atriumMapBtnBg, megaMapBtnBg;
        [SerializeField] private Image classicModeBtnBg, freezeModeBtnBg;
        [SerializeField] private GameObject customDifficultyPanel;
        [SerializeField] private Slider customSpeedSlider, customCatchSlider;
        [SerializeField] private Text customSpeedValueText, customCatchValueText;

        private bool startAsRunner = true;
        private MenuFlowUI menuFlowUI;
        private OnlineRoleRevealUI roleRevealUI;
        private GameObject onlineOverlayPanel;
        private Slider onlineSensSlider;
        private Text onlineSensValueText;
        private GameObject forfeitPanel;
        private Text forfeitDetailsText;

        [Header("Online Multiplayer")]
        [SerializeField] private InputField onlineCodeInput;
        [SerializeField] private Text onlineStatusText;

        [Header("HUD")]
        [SerializeField] private Text roleText, timerText, roundText, coinsText, scoreText, abilityText, statusAlertText, trackerText, countdownText;
        [SerializeField] private Slider staminaSlider;
        [SerializeField] private Image crosshairImage, dangerVignette;
        [SerializeField] private GameObject catchPromptObject;
        [SerializeField] private Text catchPromptText;

        [Header("Pause & End Screens")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Text sensitivityValueText;
        [SerializeField] private Text roundSummaryText, winnerTitleText, gameOverBreakdownText;

        private void Update()
        {
            if (GameManager.Instance == null) return;
            GameState s = GameManager.Instance.State;
            if (s == GameState.Home && onlineStatusText != null && NetworkMatchManager.Instance != null)
            {
                onlineStatusText.text = NetworkMatchManager.Instance.StatusMessage;
            }
            if (s == GameState.ReadyCheck) UpdateReadyUI();
            if (s == GameState.Playing || s == GameState.Countdown) UpdateHUD();
        }

        public void ShowReadyPanel(bool localIsRunner)
        {
            if (readyPanel == null)
            {
                BuildRuntimeReadyPanel();
            }
            SetPanels(false, true, false, false, false, false);
            if (readyRoleText != null)
            {
                readyRoleText.text = localIsRunner
                    ? "YOUR ROUND 1 ROLE: RUNNER (Collect Coins & Survive!)"
                    : "YOUR ROUND 1 ROLE: CHASER (Hunt & Catch!)";
                readyRoleText.color = localIsRunner ? Color.cyan : new Color(1f, 0.42f, 0.35f);
            }
            if (readyButton != null) readyButton.interactable = true;
            UpdateReadyUI();
        }

        private void BuildRuntimeReadyPanel()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            readyPanel = new GameObject("ReadyPanel");
            readyPanel.transform.SetParent(transform, false);
            Image bg = readyPanel.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.05f, 0.08f, 0.92f);
            RectTransform bgRt = readyPanel.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            GameObject card = new GameObject("ReadyCard");
            card.transform.SetParent(readyPanel.transform, false);
            Image cardImg = card.AddComponent<Image>();
            cardImg.color = new Color(0.08f, 0.11f, 0.17f, 0.98f);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(760f, 440f);

            MakeRuntimeText(card.transform, font, "MATCH FOUND — READY CHECK", 36, Color.white, new Vector2(0.5f, 0.84f), new Vector2(680f, 55f));
            readyRoleText = MakeRuntimeText(card.transform, font, "YOUR ROLE: RUNNER", 24, Color.cyan, new Vector2(0.5f, 0.68f), new Vector2(680f, 42f));
            readyTimerText = MakeRuntimeText(card.transform, font, "AUTO-START IN 10s", 32, new Color(1f, 0.85f, 0.3f), new Vector2(0.5f, 0.53f), new Vector2(460f, 46f));
            readyStatusText = MakeRuntimeText(card.transform, font, "YOU: NOT READY   |   OPPONENT: NOT READY", 22, Color.white, new Vector2(0.5f, 0.39f), new Vector2(680f, 40f));

            GameObject btnObj = new GameObject("ReadyBtn");
            btnObj.transform.SetParent(card.transform, false);
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.18f, 0.68f, 0.42f);
            readyButton = btnObj.AddComponent<Button>();
            RectTransform btnRt = btnObj.GetComponent<RectTransform>();
            btnRt.anchorMin = btnRt.anchorMax = new Vector2(0.5f, 0.18f);
            btnRt.sizeDelta = new Vector2(320f, 68f);
            Text btnLabel = MakeRuntimeText(btnObj.transform, font, "I'M READY!", 24, Color.white, new Vector2(0.5f, 0.5f), new Vector2(320f, 68f));
            btnLabel.raycastTarget = false;
            readyButton.onClick.AddListener(OnClickReady);
        }

        private Text MakeRuntimeText(Transform parent, Font font, string content, int size, Color color, Vector2 anchor, Vector2 dims)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = dims;
            return t;
        }

        private void UpdateReadyUI()
        {
            NetworkPlayerSync host = NetworkPlayerSync.HostInstance;
            if (host == null) return;

            bool iAmHost = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;
            bool myReady = iAmHost ? host.HostReady : host.ClientReady;
            bool oppReady = iAmHost ? host.ClientReady : host.HostReady;

            if (readyTimerText != null)
            {
                int sec = Mathf.CeilToInt(Mathf.Max(0f, host.ReadyTimeRemaining));
                readyTimerText.text = $"AUTO-START IN {sec}s";
            }
            if (readyStatusText != null)
            {
                string me = myReady ? "READY" : "NOT READY";
                string opp = oppReady ? "READY" : "NOT READY";
                readyStatusText.text = $"YOU: {me}   |   OPPONENT: {opp}";
            }
            if (readyButton != null && myReady) readyButton.interactable = false;
        }

        private MenuFlowUI EnsureMenuFlowUI()
        {
            if (menuFlowUI == null)
            {
                menuFlowUI = GetComponent<MenuFlowUI>();
                if (menuFlowUI == null) menuFlowUI = gameObject.AddComponent<MenuFlowUI>();
            }
            return menuFlowUI;
        }

        public void PlayOnlineRoleReveal(PlayerRole localRole)
        {
            if (roleRevealUI == null)
            {
                roleRevealUI = GetComponent<OnlineRoleRevealUI>();
                if (roleRevealUI == null) roleRevealUI = gameObject.AddComponent<OnlineRoleRevealUI>();
            }
            roleRevealUI.PlayReveal(localRole);
        }

        public void ShowHomeScreen()
        {
            SetPanels(true, false, false, false, false, false);
            if (settingsDrawerPanel != null) settingsDrawerPanel.SetActive(false);
            RefreshStartRoleUI();
            RefreshDrawerButtonUI();
            RefreshDifficultyUI();
            if (highScoreBannerText != null && GameManager.Instance != null)
            {
                GameManager gm = GameManager.Instance;
                string fast = gm.FastestCatchTime > 0f ? $"{gm.FastestCatchTime:F1}s" : "--";
                highScoreBannerText.text = $"BEST: {gm.BestScore}   •   WINS: {gm.TotalWins}/{gm.TotalMatches}   •   FASTEST: {fast}";
            }
        }

        public void ShowHUD() { SetPanels(false, false, true, false, false, false); }

        public void ShowPauseMenu(bool show)
        {
            bool isOnline = NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.IsOnlineMatch;
            if (isOnline)
            {
                if (pausePanel != null) pausePanel.SetActive(false);
                if (show && onlineOverlayPanel == null) BuildOnlineOverlayMenu();
                if (onlineOverlayPanel != null) onlineOverlayPanel.SetActive(show);
                if (show && onlineSensSlider != null && GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
                {
                    float sens = GameManager.Instance.PlayerFps.MouseSensitivity;
                    onlineSensSlider.SetValueWithoutNotify(sens);
                    if (onlineSensValueText != null) onlineSensValueText.text = $"Mouse Sensitivity: {sens:F2}";
                }
                return;
            }

            if (onlineOverlayPanel != null) onlineOverlayPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(show);
            if (show && sensitivitySlider != null && GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
            {
                float sens = GameManager.Instance.PlayerFps.MouseSensitivity;
                sensitivitySlider.SetValueWithoutNotify(sens);
                if (sensitivityValueText != null) sensitivityValueText.text = $"Mouse Sensitivity: {sens:F2}";
            }
        }

        public void ShowRoundOver(RoundResult result)
        {
            SetPanels(false, false, false, false, true, false);
            if (roundSummaryText == null) return;
            string outcome = result.wasCaught ? $"Caught at {FormatTime(result.durationSeconds)}!" : "Runner survived the full 2:00!";
            string nextRole = result.playerRole == PlayerRole.Runner ? "CHASER" : "RUNNER";
            roundSummaryText.text =
                $"ROUND 1 COMPLETE\n\nYour Role: {result.playerRole.ToString().ToUpper()}\nOutcome: {outcome}\n" +
                $"Coins Collected: {result.coinsCollected} (+{result.coinsCollected * 100} pts)\n\n" +
                $"Your Points: {result.playerPointsEarned}   |   Opponent Points: {result.botPointsEarned}\n\nNext Round: You will play as {nextRole}!";
        }

        public void ShowGameOver(IReadOnlyList<RoundResult> results, int playerTotal, int botTotal)
        {
            SetPanels(false, false, false, false, false, true);
            if (winnerTitleText != null)
            {
                if (playerTotal > botTotal)
                {
                    winnerTitleText.text = "YOU WIN!";
                    winnerTitleText.color = new Color(0.25f, 0.95f, 0.45f);
                    if (PokiBridge.Instance != null) PokiBridge.Instance.HappyTime();
                }
                else if (botTotal > playerTotal) { winnerTitleText.text = "OPPONENT WINS!"; winnerTitleText.color = new Color(1f, 0.35f, 0.35f); }
                else { winnerTitleText.text = "IT'S A DRAW!"; winnerTitleText.color = new Color(1f, 0.85f, 0.25f); }
            }

            if (gameOverBreakdownText == null) return;
            string details = "";
            for (int i = 0; i < results.Count; i++)
            {
                RoundResult r = results[i];
                string catchInfo = r.wasCaught ? $"Caught in {r.durationSeconds:F1}s" : "Survived 2:00";
                details += $"Round {r.roundNumber} (You: {r.playerRole}) — {catchInfo} | Coins: {r.coinsCollected}\n" +
                           $"   You: +{r.playerPointsEarned} pts   |   Bot: +{r.botPointsEarned} pts\n\n";
            }
            details += $"FINAL SCORE — YOU: {playerTotal}  |  OPPONENT: {botTotal}";
            gameOverBreakdownText.text = details;
        }

        public void ShowForfeitWin(IReadOnlyList<RoundResult> results, int playerTotal, int botTotal)
        {
            SetPanels(false, false, false, false, false, false);
            if (forfeitPanel == null) BuildForfeitPanel();
            if (forfeitPanel != null) forfeitPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (forfeitDetailsText != null)
            {
                string msg = "Your opponent exited or disconnected from the match.\nYou win by forfeit!";
                if (results != null && results.Count > 0)
                {
                    msg += $"\n\nCompleted Rounds Score — YOU: {playerTotal}  |  OPPONENT: {botTotal}";
                }
                forfeitDetailsText.text = msg;
            }
        }

        private void BuildOnlineOverlayMenu()
        {
            UITheme theme = UITheme.Current;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            onlineOverlayPanel = UIKit.CreateBackdrop("OnlineOverlayMenu", transform, theme.backdrop);

            GameObject card = UIKit.CreatePanel("OnlineOverlayCard", onlineOverlayPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(640f, 440f),
                theme.surface, theme.freezeAccent, withShadow: true, withTopAccent: true);

            MakeRuntimeText(card.transform, font, "ONLINE MENU", 34, theme.textPrimary, new Vector2(0.5f, 0.86f), new Vector2(540f, 46f));
            MakeRuntimeText(card.transform, font, "MATCH IS STILL RUNNING (NO PAUSING ONLINE)", 16,
                theme.warning, new Vector2(0.5f, 0.75f), new Vector2(580f, 30f));

            onlineSensValueText = MakeRuntimeText(card.transform, font, "Mouse Sensitivity: 0.14", 18,
                theme.primary, new Vector2(0.5f, 0.61f), new Vector2(460f, 28f));

            // Sensitivity slider (themed pill track + circle handle)
            GameObject sliderObj = new GameObject("OnlineSensSlider");
            sliderObj.transform.SetParent(card.transform, false);
            RectTransform srt = sliderObj.AddComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.51f);
            srt.sizeDelta = new Vector2(460f, 24f);

            GameObject sBg = new GameObject("Bg");
            sBg.transform.SetParent(sliderObj.transform, false);
            Image sBgImg = sBg.AddComponent<Image>();
            sBgImg.sprite = UISpriteFactory.Pill;
            sBgImg.type = Image.Type.Sliced;
            sBgImg.color = theme.surfaceRaised;
            RectTransform sBgRt = sBg.GetComponent<RectTransform>();
            sBgRt.anchorMin = new Vector2(0f, 0.25f);
            sBgRt.anchorMax = new Vector2(1f, 0.75f);
            sBgRt.offsetMin = sBgRt.offsetMax = Vector2.zero;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(5f, 0f);
            faRt.offsetMax = new Vector2(-5f, 0f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = UISpriteFactory.Pill;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = theme.primary;
            RectTransform fRt = fill.GetComponent<RectTransform>();
            fRt.sizeDelta = new Vector2(10f, 0f);

            GameObject handleArea = new GameObject("HandleArea");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(10f, 0f);
            haRt.offsetMax = new Vector2(-10f, 0f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            Image hImg = handle.AddComponent<Image>();
            hImg.sprite = UISpriteFactory.Circle;
            hImg.color = theme.textPrimary;
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(22f, 22f);

            onlineSensSlider = sliderObj.AddComponent<Slider>();
            onlineSensSlider.fillRect = fRt;
            onlineSensSlider.handleRect = hRt;
            onlineSensSlider.targetGraphic = hImg;
            onlineSensSlider.minValue = 0.03f;
            onlineSensSlider.maxValue = 0.50f;
            onlineSensSlider.value = KeyBindings.GetSavedSensitivity(0.14f);
            onlineSensSlider.onValueChanged.AddListener(val =>
            {
                OnSensitivityChanged(val);
                if (onlineSensValueText != null) onlineSensValueText.text = $"Mouse Sensitivity: {val:F2}";
            });

            Button resumeBtn = MakeRuntimeButton(card.transform, font, "RETURN TO MATCH", 21,
                new Vector2(0.5f, 0.31f), new Vector2(420f, 56f), theme.GetButtonFill(UIButtonVariant.Success));
            resumeBtn.onClick.AddListener(OnClickResume);

            Button leaveBtn = MakeRuntimeButton(card.transform, font, "LEAVE MATCH (MAIN MENU)", 19,
                new Vector2(0.5f, 0.14f), new Vector2(420f, 52f), theme.GetButtonFill(UIButtonVariant.Danger));
            leaveBtn.onClick.AddListener(OnClickMainMenu);
        }

        private void BuildForfeitPanel()
        {
            UITheme theme = UITheme.Current;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            forfeitPanel = UIKit.CreateBackdrop("OpponentForfeitedPanel", transform, new Color(0.02f, 0.04f, 0.08f, 0.86f));

            GameObject card = UIKit.CreatePanel("ForfeitCard", forfeitPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(740f, 430f),
                theme.surface, theme.success, withShadow: true, withTopAccent: true);

            UIKit.CreateIcon("ForfeitIcon", card.transform, UIIconId.Crown,
                new Vector2(0.5f, 0.84f), new Vector2(54f, 54f), theme.warning);
            MakeRuntimeText(card.transform, font, "OPPONENT FORFEITED", 40,
                theme.success, new Vector2(0.5f, 0.67f), new Vector2(660f, 52f));
            forfeitDetailsText = MakeRuntimeText(card.transform, font, "", 21,
                theme.textPrimary, new Vector2(0.5f, 0.43f), new Vector2(640f, 130f));

            Button menuBtn = MakeRuntimeButton(card.transform, font, "MAIN MENU", 22,
                new Vector2(0.5f, 0.16f), new Vector2(300f, 58f), theme.GetButtonFill(UIButtonVariant.Primary));
            menuBtn.onClick.AddListener(OnClickMainMenu);
        }

        private Button MakeRuntimeButton(Transform parent, Font font, string label, int fontSize, Vector2 anchor, Vector2 size, Color bgColor)
        {
            UITheme theme = UITheme.Current;
            GameObject btnObj = new GameObject("Btn_" + label);
            btnObj.transform.SetParent(parent, false);
            Image img = btnObj.AddComponent<Image>();
            img.sprite = UISpriteFactory.ChamferedPanel;
            img.type = Image.Type.Sliced;
            img.color = bgColor;
            Button btn = btnObj.AddComponent<Button>();

            GameObject borderObj = new GameObject("GlowBorder");
            borderObj.transform.SetParent(btnObj.transform, false);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.sprite = UISpriteFactory.ChamferedBorder;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = new Color(theme.primary.r, theme.primary.g, theme.primary.b, 0.36f);
            borderImg.raycastTarget = false;
            UIKit.StretchFull(borderObj.GetComponent<RectTransform>());

            UIButtonMotion motion = btnObj.AddComponent<UIButtonMotion>();
            motion.Configure(btn, borderImg, theme.primary);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            Text t = MakeRuntimeText(btnObj.transform, font, label, fontSize, theme.textPrimary, new Vector2(0.5f, 0.5f), size);
            t.raycastTarget = false;
            return btn;
        }

        private void SetPanels(bool home, bool ready, bool hud, bool pause, bool roundOver, bool gameOver)
        {
            MenuFlowUI flow = EnsureMenuFlowUI();
            if (homePanel != null) homePanel.SetActive(false);
            if (flow != null)
            {
                if (home) flow.ShowInitialOrMainMenu();
                else flow.HideMenu();
            }
            if (home && roleRevealUI != null) roleRevealUI.HideImmediate();
            if (readyPanel != null) readyPanel.SetActive(ready);
            if (hudPanel != null) hudPanel.SetActive(hud);
            if (pausePanel != null) pausePanel.SetActive(pause);
            if (onlineOverlayPanel != null) onlineOverlayPanel.SetActive(false);
            if (forfeitPanel != null) forfeitPanel.SetActive(false);
            if (roundOverPanel != null) roundOverPanel.SetActive(roundOver);
            if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
        }

        private void RefreshDifficultyUI()
        {
            if (GameManager.Instance == null) return;
            DifficultyLevel d = GameManager.Instance.SelectedDifficulty;
            Color on = new Color(0.22f, 0.65f, 0.42f);
            Color off = new Color(0.22f, 0.25f, 0.31f);

            if (easyBtnBg != null) easyBtnBg.color = d == DifficultyLevel.Easy ? on : off;
            if (normalBtnBg != null) normalBtnBg.color = d == DifficultyLevel.Normal ? on : off;
            if (hardBtnBg != null) hardBtnBg.color = d == DifficultyLevel.Hard ? on : off;
            if (customBtnBg != null) customBtnBg.color = d == DifficultyLevel.Custom ? on : off;

            if (MapManager.Instance != null)
            {
                ArenaMap m = MapManager.Instance.CurrentMap;
                Color mapOn = new Color(0.16f, 0.58f, 0.88f);
                if (neonMapBtnBg != null) neonMapBtnBg.color = m == ArenaMap.NeonArena ? mapOn : off;
                if (warehouseMapBtnBg != null) warehouseMapBtnBg.color = m == ArenaMap.CargoWarehouse ? mapOn : off;
                if (atriumMapBtnBg != null) atriumMapBtnBg.color = m == ArenaMap.CyberAtrium ? mapOn : off;
                if (megaMapBtnBg != null) megaMapBtnBg.color = m == ArenaMap.MegaCompound ? mapOn : off;
            }

            Color modeOn = new Color(0.62f, 0.28f, 0.85f);
            if (classicModeBtnBg != null) classicModeBtnBg.color = GameManager.Instance.CurrentMode == GameMode.Classic1v1 ? modeOn : off;
            if (freezeModeBtnBg != null) freezeModeBtnBg.color = GameManager.Instance.CurrentMode == GameMode.FreezeTag ? modeOn : off;
            if (customDifficultyPanel != null) customDifficultyPanel.SetActive(d == DifficultyLevel.Custom);

            if (customSpeedSlider != null) customSpeedSlider.SetValueWithoutNotify(GameManager.Instance.CustomBotSpeed);
            if (customCatchSlider != null) customCatchSlider.SetValueWithoutNotify(GameManager.Instance.CustomCatchDistance);
            if (customSpeedValueText != null) customSpeedValueText.text = $"{GameManager.Instance.CustomBotSpeed:F1} m/s";
            if (customCatchValueText != null) customCatchValueText.text = $"{GameManager.Instance.CustomCatchDistance:F1} m";
        }

        private void UpdateHUD()
        {
            GameManager gm = GameManager.Instance;
            TagParticipant player = gm.PlayerParticipant;
            if (player == null) return;

            if (countdownText != null)
            {
                countdownText.gameObject.SetActive(gm.State == GameState.Countdown);
                if (gm.State == GameState.Countdown)
                {
                    int n = Mathf.CeilToInt(gm.CountdownRemaining);
                    countdownText.text = n > 0 ? n.ToString() : "GO!";
                }
            }

            bool isChaser = player.CurrentRole == PlayerRole.Chaser;
            bool isFreeze = gm.CurrentMode == GameMode.FreezeTag;
            string diffLabel = gm.SelectedDifficulty == DifficultyLevel.Normal ? "MEDIUM" : gm.SelectedDifficulty.ToString().ToUpper();
            if (roundText != null) roundText.text = $"ROUND {gm.CurrentRound} / 2  [{(isFreeze ? "FREEZE" : diffLabel)}]";
            if (timerText != null)
            {
                if (gm.HasTimeLimit)
                {
                    timerText.text = FormatTime(gm.TimeRemaining);
                    timerText.color = gm.TimeRemaining <= 15f ? Color.red : Color.white;
                }
                else
                {
                    timerText.text = FormatTime(gm.ElapsedRoundTime);
                    timerText.color = Color.white;
                }
            }
            if (roleText != null)
            {
                if (isFreeze)
                    roleText.text = isChaser ? "FROST CHASER (Freeze All 4 Runners!)" : "FREEZE RUNNER (Survive & Rescue!)";
                else
                    roleText.text = isChaser ? "ROLE: CHASER (Hunt & Catch!)" : "ROLE: RUNNER (Collect Coins & Survive!)";
                roleText.color = isChaser ? new Color(1f, 0.42f, 0.35f) : Color.cyan;
            }
            if (coinsText != null)
            {
                coinsText.text = isFreeze
                    ? $"FROZEN: {gm.FrozenRunnerCount}/{gm.TotalRunnerCount}  |  COINS: {gm.CurrentRoundCoins}"
                    : $"COINS: {gm.CurrentRoundCoins} (+{gm.CurrentRoundCoins * 100})";
            }
            if (scoreText != null) scoreText.text = $"SCORE  YOU: {gm.TotalPlayerScore}  |  BOT: {gm.TotalBotScore}";
            if (staminaSlider != null && gm.PlayerFps != null) staminaSlider.value = gm.PlayerFps.StaminaNormalized;

            if (dangerVignette != null)
            {
                float alpha = (!isChaser && gm.State == GameState.Playing && player.DistanceToOpponent < 9f)
                    ? Mathf.Clamp01(1f - player.DistanceToOpponent / 9f) * 0.25f : 0f;
                dangerVignette.color = new Color(0.9f, 0.05f, 0.05f, alpha);
            }

            if (abilityText != null)
            {
                if (player.IsFrozen)
                {
                    int pct = Mathf.RoundToInt(player.UnfreezeProgress * 100f);
                    abilityText.text = $"YOU ARE FROZEN! ({pct}% thawed) — Wait for a teammate!";
                }
                else if (!isChaser)
                {
                    abilityText.text = isFreeze
                        ? "COLLECT COINS, HIDE IN PODS [E], & RESCUE FROZEN TEAMMATES [Hold E]!"
                        : "COLLECT GOLD COINS! Use Jump Pads & avoid the Chaser.";
                }
                else if (isFreeze)
                {
                    string qTxt = player.DashCooldown <= 0f ? "READY" : $"{player.DashCooldown:F0}s";
                    string fTxt = player.SonarCooldown <= 0f ? "READY" : $"{player.SonarCooldown:F0}s";
                    string held = player.HeldAbility != AbilityType.None ? $" | [E] {player.HeldAbility}" : "";
                    abilityText.text = $"[Q] DASH: {qTxt}   |   [F] SONAR: {fTxt}{held}";
                }
                else if (player.HeldAbility != AbilityType.None) abilityText.text = $"ABILITY READY: {player.HeldAbility}  [Press E or LMB]";
                else if (player.IsSpeedSurging) abilityText.text = $"SPEED SURGE ACTIVE ({player.SpeedSurgeRemaining:F1}s)";
                else abilityText.text = "ABILITY: None (Grab glowing pickups!)";
            }

            if (trackerText != null)
            {
                bool showTracker = isChaser && player.IsTrackerActive && gm.BotParticipant != null;
                trackerText.gameObject.SetActive(showTracker);
                if (showTracker) trackerText.text = $"TRACKER PING: Runner is {player.DistanceToOpponent:F1}m away";
            }

            if (statusAlertText != null)
            {
                string alert = "";
                if (player.RescueTarget != null)
                {
                    int pct = Mathf.RoundToInt(player.RescueTarget.UnfreezeProgress * 100f);
                    alert = $"HOLD [E] TO UNFREEZE TEAMMATE! ({pct}%)";
                }
                else if (player.IsSlowed)
                {
                    alert = $"SNARED! Movement slowed ({player.SlowRemaining:F1}s)";
                }
                else if (!string.IsNullOrEmpty(gm.StatusBannerText))
                {
                    alert = gm.StatusBannerText;
                }
                else if (!string.IsNullOrEmpty(HidingPod.ActivePromptText))
                {
                    alert = HidingPod.ActivePromptText;
                }
                statusAlertText.gameObject.SetActive(!string.IsNullOrEmpty(alert));
                statusAlertText.text = alert;
            }

            bool showCatch = isChaser && player.CanCatchOpponentNow;
            if (catchPromptObject != null) catchPromptObject.SetActive(showCatch);
            if (catchPromptText != null && showCatch)
            {
                catchPromptText.text = isFreeze ? "[RMB] CLICK TO FREEZE!" : "[RMB] CLICK TO CATCH!";
            }
            if (crosshairImage != null)
            {
                crosshairImage.color = showCatch ? Color.red : Color.white;
                crosshairImage.transform.localScale = showCatch ? Vector3.one * 1.6f : Vector3.one;
            }
        }

        private string FormatTime(float seconds)
        {
            int sec = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return $"{sec / 60:00}:{sec % 60:00}";
        }

        public void OnClickModeClassic() { if (GameManager.Instance != null) GameManager.Instance.SetMode(GameMode.Classic1v1); RefreshDifficultyUI(); }
        public void OnClickModeFreeze()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetMode(GameMode.FreezeTag);
            if (MapManager.Instance != null) MapManager.Instance.SelectMap(ArenaMap.MegaCompound);
            RefreshDifficultyUI();
        }

        public void OnClickMapNeon() { if (MapManager.Instance != null) MapManager.Instance.SelectMap(ArenaMap.NeonArena); RefreshDifficultyUI(); }
        public void OnClickMapWarehouse() { if (MapManager.Instance != null) MapManager.Instance.SelectMap(ArenaMap.CargoWarehouse); RefreshDifficultyUI(); }
        public void OnClickMapAtrium() { if (MapManager.Instance != null) MapManager.Instance.SelectMap(ArenaMap.CyberAtrium); RefreshDifficultyUI(); }
        public void OnClickMapMega() { if (MapManager.Instance != null) MapManager.Instance.SelectMap(ArenaMap.MegaCompound); RefreshDifficultyUI(); }

        public void OnClickDifficultyEasy() { GameManager.Instance.SetDifficulty(DifficultyLevel.Easy); RefreshDifficultyUI(); }
        public void OnClickDifficultyNormal() { GameManager.Instance.SetDifficulty(DifficultyLevel.Normal); RefreshDifficultyUI(); }
        public void OnClickDifficultyHard() { GameManager.Instance.SetDifficulty(DifficultyLevel.Hard); RefreshDifficultyUI(); }
        public void OnClickDifficultyCustom() { GameManager.Instance.SetDifficulty(DifficultyLevel.Custom); RefreshDifficultyUI(); }

        public void OnCustomSlidersChanged(float _)
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.SetCustomDifficultyValues(customSpeedSlider.value, customCatchSlider.value);
            if (customSpeedValueText != null) customSpeedValueText.text = $"{customSpeedSlider.value:F1} m/s";
            if (customCatchValueText != null) customCatchValueText.text = $"{customCatchSlider.value:F1} m";
        }

        public void OnSensitivityChanged(float val)
        {
            if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null) GameManager.Instance.PlayerFps.MouseSensitivity = val;
            if (sensitivityValueText != null) sensitivityValueText.text = $"Mouse Sensitivity: {val:F2}";
        }

        public void OnClickReady()
        {
            if (NetworkPlayerSync.HostInstance == null) return;
            bool iAmHost = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;
            NetworkPlayerSync.HostInstance.SetReadyServerRpc(iAmHost);
        }

        public void OnClickHostOnline() { if (NetworkMatchManager.Instance != null) NetworkMatchManager.Instance.HostOnline(true); }
        public void OnClickJoinOnline() { if (NetworkMatchManager.Instance != null) NetworkMatchManager.Instance.JoinOnline(onlineCodeInput != null ? onlineCodeInput.text : ""); }
        public void OnClickHostLan() { if (NetworkMatchManager.Instance != null) NetworkMatchManager.Instance.HostLan(true); }
        public void OnClickJoinLan() { if (NetworkMatchManager.Instance != null) NetworkMatchManager.Instance.JoinLan(onlineCodeInput != null ? onlineCodeInput.text : "127.0.0.1"); }

        private void RefreshStartRoleUI()
        {
            if (startRoleBtnText != null)
            {
                startRoleBtnText.text = startAsRunner ? "START ROLE:  RUNNER  (Click to Swap)" : "START ROLE:  CHASER  (Click to Swap)";
            }
            if (startRoleBtnBg != null)
            {
                startRoleBtnBg.color = startAsRunner ? new Color(0.12f, 0.52f, 0.80f) : new Color(0.80f, 0.24f, 0.26f);
            }
        }

        private void RefreshDrawerButtonUI()
        {
            if (drawerBtnText == null) return;
            bool open = settingsDrawerPanel != null && settingsDrawerPanel.activeSelf;
            drawerBtnText.text = open ? "CLOSE SETTINGS & ONLINE  ✕" : "DIFFICULTY, ONLINE & CONTROLS  ▸";
        }

        public void OnClickPlayNow() { if (GameManager.Instance != null) GameManager.Instance.StartMatch(startAsRunner); }
        public void OnClickToggleStartRole() { startAsRunner = !startAsRunner; RefreshStartRoleUI(); }
        public void OnClickToggleDrawer()
        {
            if (settingsDrawerPanel != null) settingsDrawerPanel.SetActive(!settingsDrawerPanel.activeSelf);
            RefreshDrawerButtonUI();
        }

        public void OnClickPlayAsRunner() { GameManager.Instance.StartMatch(true); }
        public void OnClickPlayAsChaser() { GameManager.Instance.StartMatch(false); }
        public void OnClickNextRound() { GameManager.Instance.StartNextRound(); }
        public void OnClickPlayAgain() { GameManager.Instance.RestartMatch(); }
        public void OnClickResume() { GameManager.Instance.TogglePause(); }
        public void OnClickRestart()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartMatch();
        }
        public void OnClickMainMenu() { GameManager.Instance.GoToHome(); }
        public void OnClickQuit() { GameManager.Instance.QuitGame(); }
    }
}
