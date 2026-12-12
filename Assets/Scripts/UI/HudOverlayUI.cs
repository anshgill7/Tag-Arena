using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TagGame.UI
{
    /// <summary>
    /// Stage 4 Redesigned In-Game HUD, Offline Pause Menu, and Round/Match Results Screens.
    /// Built cleanly from UITheme + UISpriteFactory; automatically hides legacy HUD panels.
    /// </summary>
    public class HudOverlayUI : MonoBehaviour
    {
        private static HudOverlayUI activeInstance;
        private FirstRunTutorialUI tutorialUI;
        private GameObject subtitleObj;
        private Text subtitleText;
        private float subtitleTimer;

        private Font uiFont;
        private GameObject hudRoot;
        private RectTransform leftCardRt;
        private RectTransform roleBadgeRt;

        // Top Center: Timer + Progress Bar + Role Badge
        private Text timerText;
        private Image timerProgressFill;
        private RectTransform timerCardRt;
        private Image roleBadgeBg;
        private Image roleBadgeIcon;
        private Text roleBadgeText;

        // Top Left: Round/Difficulty + Coins + "+100" Popup
        private Text roundDiffText;
        private Text coinsValueText;
        private Text coinPopupText;
        private float displayedCoins;
        private int lastKnownCoins;
        private float coinPopupTimer;

        // Top Right: Score
        private Text scoreValueText;
        private RectTransform scoreCardRt;
        private int lastPlayerScore;
        private float scorePunchTimer;

        // Bottom Center: Stamina + Ability Bar
        private Image staminaFill;
        private GameObject abilityBarRoot;
        private AbilitySlotUI dashSlot;
        private AbilitySlotUI sonarSlot;
        private AbilitySlotUI pickupSlot;

        // Contextual Hint Toast + Live Alert
        private GameObject hintToastObj;
        private CanvasGroup hintToastGroup;
        private Text hintToastText;
        private float hintToastTimer;
        private readonly HashSet<string> shownHints = new HashSet<string>();

        private GameObject alertBannerObj;
        private Text alertBannerText;

        // Tag Freeze Team Panel
        private GameObject freezeTeamPanel;
        private readonly List<Image> freezeTeamIcons = new List<Image>();
        private Text freezeTeamCountText;
        private GameObject rescueAlertObj;

        // Dynamic Crosshair + Danger Vignette + Countdown
        private RectTransform crosshairRt;
        private Image crosshairRing;
        private Image crosshairDot;
        private GameObject lockPromptObj;
        private Text lockPromptText;
        private Image dangerVignette;
        private Text countdownText;
        private int lastCountdownDisplay = -1;
        private float countdownPunch;

        // Off-screen indicator arrow + Through-wall Tracker Lock markers + Mini-Radar
        private RectTransform offscreenArrowRt;
        private Image offscreenArrowImg;
        private readonly List<RectTransform> trackerMarkerRoots = new List<RectTransform>();
        private readonly List<Text> trackerMarkerDistTexts = new List<Text>();
        private GameObject radarRoot;
        private RectTransform radarBlipOpponent;
        private bool radarEnabled = true;

        // Redesigned Offline Pause & Round/Game Results
        private GameObject pauseRoot;
        private Slider pauseSensSlider;
        private Text pauseSensValText;

        private GameObject resultsRoot;
        private Text resultsBannerText;
        private Text resultsSubText;
        private Text resultsStatTimeText;
        private Text resultsStatCoinsText;
        private Text resultsStatScoreText;
        private GameObject newRecordBadge;
        private Text resultsBreakdownText;
        private Button resultsPrimaryBtn;
        private Text resultsPrimaryBtnText;
        private Button resultsChangeMapBtn;
        private bool resultsIsRoundOver;

        private struct AbilitySlotUI
        {
            public GameObject root;
            public Image icon;
            public Image cooldownOverlay;
            public Image glowBorder;
            public Text keyText;
            public Text labelText;
            public bool wasOnCooldown;
            public float readyFlashTimer;
        }

        private void Awake()
        {
            activeInstance = this;
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildHUD();
            BuildOfflinePause();
            BuildResultsScreen();
            tutorialUI = gameObject.AddComponent<FirstRunTutorialUI>();
            HideAll();
        }

        public static void NotifyAudioCue(string caption)
        {
            if (activeInstance == null || !GameSettings.AudioSubtitles) return;
            activeInstance.ShowSubtitle(caption);
        }

        private void ShowSubtitle(string caption)
        {
            if (subtitleObj == null || subtitleText == null || hudRoot == null || !hudRoot.activeSelf) return;
            subtitleText.text = caption;
            subtitleTimer = 2.0f;
            subtitleObj.SetActive(true);
        }

        public void HideAll()
        {
            if (hudRoot != null) hudRoot.SetActive(false);
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (resultsRoot != null) resultsRoot.SetActive(false);
            if (tutorialUI != null) tutorialUI.Hide();
        }

        public void ShowHUD()
        {
            if (hudRoot != null) hudRoot.SetActive(true);
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (resultsRoot != null) resultsRoot.SetActive(false);
            lastKnownCoins = 0;
            displayedCoins = 0f;
            lastCountdownDisplay = -1;
            ApplyHudScale();
            ShowContextualHintIfNew();
            if (tutorialUI != null) tutorialUI.BeginIfNeeded();
        }

        private void ApplyHudScale()
        {
            float s = GameSettings.HudScale;
            Vector3 sc = new Vector3(s, s, 1f);
            if (leftCardRt != null) leftCardRt.localScale = sc;
            if (roleBadgeRt != null) roleBadgeRt.localScale = sc;
            if (abilityBarRoot != null) abilityBarRoot.transform.localScale = sc;
            if (radarRoot != null) radarRoot.transform.localScale = sc;
        }

        public void ShowOfflinePause(bool show)
        {
            if (pauseRoot != null) pauseRoot.SetActive(show);
            if (show && pauseSensSlider != null && GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
            {
                float s = GameManager.Instance.PlayerFps.MouseSensitivity;
                pauseSensSlider.SetValueWithoutNotify(s);
                if (pauseSensValText != null) pauseSensValText.text = $"Mouse Sensitivity: {s:F2}";
            }
        }

        public void ShowRoundOver(RoundResult result)
        {
            resultsIsRoundOver = true;
            if (hudRoot != null) hudRoot.SetActive(false);
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (resultsRoot != null) resultsRoot.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            UITheme theme = UITheme.Current;
            bool survived = !result.wasCaught;
            if (resultsBannerText != null)
            {
                resultsBannerText.text = result.wasCaught ? "ROUND 1 — CAUGHT!" : "ROUND 1 — TIME UP!";
                resultsBannerText.color = (result.playerRole == PlayerRole.Runner) == survived ? theme.success : theme.warning;
            }
            string nextRole = result.playerRole == PlayerRole.Runner ? "CHASER" : "RUNNER";
            if (resultsSubText != null)
                resultsSubText.text = $"You played as {result.playerRole.ToString().ToUpper()}  •  Next Round: {nextRole}";

            if (resultsStatTimeText != null) resultsStatTimeText.text = FormatTime(result.durationSeconds);
            if (resultsStatCoinsText != null) resultsStatCoinsText.text = $"{result.coinsCollected} (+{result.coinsCollected * 100})";
            if (resultsStatScoreText != null) resultsStatScoreText.text = $"{result.playerPointsEarned} pts";
            if (newRecordBadge != null) newRecordBadge.SetActive(false);

            if (resultsBreakdownText != null)
            {
                resultsBreakdownText.text =
                    $"YOUR ROUND SCORE: +{result.playerPointsEarned} pts   |   OPPONENT: +{result.botPointsEarned} pts\n" +
                    $"Get ready to swap sides for Round 2!";
            }

            if (resultsPrimaryBtnText != null) resultsPrimaryBtnText.text = "NEXT ROUND";
            if (resultsChangeMapBtn != null) resultsChangeMapBtn.gameObject.SetActive(false);
        }

        public void ShowGameOver(IReadOnlyList<RoundResult> results, int playerTotal, int botTotal)
        {
            resultsIsRoundOver = false;
            if (hudRoot != null) hudRoot.SetActive(false);
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (resultsRoot != null) resultsRoot.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            UITheme theme = UITheme.Current;
            if (resultsBannerText != null)
            {
                if (playerTotal > botTotal) { resultsBannerText.text = "YOU WIN!"; resultsBannerText.color = theme.success; if (TagAudio.Instance != null) TagAudio.Instance.PlayWinStinger(); }
                else if (botTotal > playerTotal) { resultsBannerText.text = "OPPONENT WINS"; resultsBannerText.color = theme.danger; if (TagAudio.Instance != null) TagAudio.Instance.PlayLoseStinger(); }
                else { resultsBannerText.text = "MATCH DRAW"; resultsBannerText.color = theme.warning; }
            }

            int totalCoins = 0;
            float totalTime = 0f;
            string details = "";
            if (results != null)
            {
                for (int i = 0; i < results.Count; i++)
                {
                    RoundResult r = results[i];
                    totalCoins += r.coinsCollected;
                    totalTime += r.durationSeconds;
                    string outcome = r.wasCaught ? $"Caught at {FormatTime(r.durationSeconds)}" : "Survived full round";
                    details += $"Round {r.roundNumber} ({r.playerRole}) — {outcome}  •  You +{r.playerPointsEarned} | Opp +{r.botPointsEarned}\n";
                }
            }

            if (resultsSubText != null) resultsSubText.text = $"FINAL SCORE — YOU: {playerTotal}   |   OPPONENT: {botTotal}";
            if (resultsStatTimeText != null) resultsStatTimeText.text = FormatTime(totalTime);
            if (resultsStatCoinsText != null) resultsStatCoinsText.text = totalCoins.ToString();
            if (resultsStatScoreText != null) resultsStatScoreText.text = playerTotal.ToString();

            bool isNewRecord = GameManager.Instance != null && playerTotal > 0 && playerTotal >= GameManager.Instance.BestScore;
            if (newRecordBadge != null) newRecordBadge.SetActive(isNewRecord);
            if (resultsBreakdownText != null) resultsBreakdownText.text = details.TrimEnd('\n');

            if (resultsPrimaryBtnText != null) resultsPrimaryBtnText.text = "REMATCH";
            bool isOffline = NetworkMatchManager.Instance == null || !NetworkMatchManager.Instance.IsOnlineMatch;
            if (resultsChangeMapBtn != null) resultsChangeMapBtn.gameObject.SetActive(isOffline);
        }

        private void Update()
        {
            if (hudRoot == null || !hudRoot.activeSelf || GameManager.Instance == null) return;
            GameManager gm = GameManager.Instance;
            if (gm.State != GameState.Playing && gm.State != GameState.Countdown) return;

            // Optional Radar toggle [M]
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
            {
                radarEnabled = !radarEnabled;
                if (radarRoot != null) radarRoot.SetActive(radarEnabled);
            }

            UpdateTopBar(gm);
            UpdateCountdown(gm);
            UpdateAbilityBar(gm);
            UpdateCrosshairAndDanger(gm);
            UpdateFreezeTeamPanel(gm);
            UpdateHintsAndAlerts(gm);
            UpdateOffscreenAndRadar(gm);
        }

        private void UpdateTopBar(GameManager gm)
        {
            UITheme theme = UITheme.Current;
            TagParticipant player = gm.PlayerParticipant;
            if (player == null) return;

            bool isChaser = player.CurrentRole == PlayerRole.Chaser;
            bool isFreeze = gm.CurrentMode == GameMode.FreezeTag;

            // Timer + progress bar + last-10s urgency pulse
            if (timerText != null)
            {
                if (gm.HasTimeLimit)
                {
                    timerText.text = FormatTime(gm.TimeRemaining);
                    bool urgent = gm.TimeRemaining <= 10f && gm.State == GameState.Playing;
                    timerText.color = urgent ? theme.danger : (gm.TimeRemaining <= 30f ? theme.warning : theme.textPrimary);
                    if (timerCardRt != null)
                    {
                        float sc = (urgent && !theme.reduceMotion) ? (1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f)) * 0.08f) : 1f;
                        timerCardRt.localScale = new Vector3(sc, sc, 1f);
                    }
                    if (timerProgressFill != null)
                    {
                        float maxDur = Mathf.Max(1f, gm.ActiveRoundDuration);
                        float frac = Mathf.Clamp01(gm.TimeRemaining / maxDur);
                        timerProgressFill.fillAmount = frac;
                        timerProgressFill.color = urgent ? theme.danger : (frac < 0.25f ? theme.warning : theme.primary);
                    }
                }
                else
                {
                    timerText.text = FormatTime(gm.ElapsedRoundTime);
                    timerText.color = theme.textPrimary;
                    if (timerProgressFill != null) { timerProgressFill.fillAmount = 1f; timerProgressFill.color = theme.freezeAccent; }
                    if (timerCardRt != null) timerCardRt.localScale = Vector3.one;
                }
            }

            // Role badge (uses Colorblind-safe palette when enabled)
            Color roleColor = isChaser ? GameSettings.GetChaserColor() : GameSettings.GetRunnerColor();
            if (roleBadgeText != null)
            {
                roleBadgeText.text = isFreeze
                    ? (isChaser ? "FROST CHASER" : "FREEZE RUNNER")
                    : (isChaser ? "CHASER" : "RUNNER");
                roleBadgeText.color = roleColor;
            }
            if (roleBadgeIcon != null)
            {
                roleBadgeIcon.sprite = UISpriteFactory.GetIcon(isChaser ? UIIconId.Chaser : UIIconId.Runner);
                roleBadgeIcon.color = roleColor;
            }
            if (roleBadgeBg != null) roleBadgeBg.color = new Color(roleColor.r, roleColor.g, roleColor.b, 0.22f);

            // Top Left: Round & Difficulty
            if (roundDiffText != null)
            {
                string diff = gm.SelectedDifficulty == DifficultyLevel.Normal ? "MEDIUM" : gm.SelectedDifficulty.ToString().ToUpper();
                roundDiffText.text = isFreeze ? "TAG FREEZE" : $"ROUND {gm.CurrentRound}/2  •  {diff}";
            }

            // Coins animated count-up + "+100" popup
            if (gm.CurrentRoundCoins > lastKnownCoins)
            {
                int diff = gm.CurrentRoundCoins - lastKnownCoins;
                lastKnownCoins = gm.CurrentRoundCoins;
                coinPopupTimer = 1.15f;
                if (coinPopupText != null)
                {
                    coinPopupText.text = $"+{diff * 100}";
                    coinPopupText.gameObject.SetActive(true);
                }
            }
            displayedCoins = Mathf.MoveTowards(displayedCoins, gm.CurrentRoundCoins, Time.deltaTime * 16f);
            if (coinsValueText != null) coinsValueText.text = Mathf.RoundToInt(displayedCoins).ToString();

            if (coinPopupText != null && coinPopupTimer > 0f)
            {
                coinPopupTimer -= Time.deltaTime;
                Color c = theme.warning;
                c.a = Mathf.Clamp01(coinPopupTimer / 0.45f);
                coinPopupText.color = c;
                if (coinPopupTimer <= 0f) coinPopupText.gameObject.SetActive(false);
            }

            // Top Right: Score + punch
            if (gm.TotalPlayerScore != lastPlayerScore)
            {
                lastPlayerScore = gm.TotalPlayerScore;
                scorePunchTimer = 0.25f;
            }
            if (scoreValueText != null) scoreValueText.text = $"{gm.TotalPlayerScore}  |  {gm.TotalBotScore}";
            if (scoreCardRt != null)
            {
                if (scorePunchTimer > 0f && !theme.reduceMotion)
                {
                    scorePunchTimer -= Time.deltaTime;
                    float s = 1f + (scorePunchTimer / 0.25f) * 0.10f;
                    scoreCardRt.localScale = new Vector3(s, s, 1f);
                }
                else scoreCardRt.localScale = Vector3.one;
            }
        }

        private void UpdateCountdown(GameManager gm)
        {
            if (countdownText == null) return;
            bool show = gm.State == GameState.Countdown;
            countdownText.gameObject.SetActive(show);
            if (!show) return;

            int n = Mathf.CeilToInt(gm.CountdownRemaining);
            if (n != lastCountdownDisplay)
            {
                lastCountdownDisplay = n;
                countdownPunch = 0.30f;
                countdownText.text = n > 0 ? n.ToString() : "GO!";
                countdownText.color = n > 0 ? UITheme.Current.primary : UITheme.Current.success;
            }
            if (countdownPunch > 0f && !UITheme.Current.reduceMotion)
            {
                countdownPunch -= Time.unscaledDeltaTime;
                float sc = 1f + (countdownPunch / 0.30f) * 0.45f;
                countdownText.transform.localScale = new Vector3(sc, sc, 1f);
            }
            else
            {
                countdownText.transform.localScale = Vector3.one;
            }
        }

        private void UpdateAbilityBar(GameManager gm)
        {
            TagParticipant player = gm.PlayerParticipant;
            if (player == null) return;

            if (staminaFill != null && gm.PlayerFps != null)
            {
                staminaFill.fillAmount = gm.PlayerFps.StaminaNormalized;
                staminaFill.color = gm.PlayerFps.StaminaNormalized < 0.25f ? UITheme.Current.warning : UITheme.Current.primary;
            }

            bool isChaser = player.CurrentRole == PlayerRole.Chaser;
            bool isFreeze = gm.CurrentMode == GameMode.FreezeTag;

            if (abilityBarRoot != null) abilityBarRoot.SetActive(isChaser);
            if (!isChaser) return;

            // Frost Dash [Q] (Tag Freeze)
            UpdateSlot(ref dashSlot, isFreeze, player.DashCooldown, 7f, KeyBindings.GetDisplayName(GameAction.FrostDash), "DASH", UIIconId.Dash, UITheme.Current.primary);
            // Global Sonar [F] (Tag Freeze)
            UpdateSlot(ref sonarSlot, isFreeze, player.SonarCooldown, 12f, KeyBindings.GetDisplayName(GameAction.GlobalSonar), "SONAR", UIIconId.Sonar, UITheme.Current.freezeAccent);
            // Pickup Ability [E]
            bool hasPickup = player.HeldAbility != AbilityType.None || player.IsSpeedSurging || player.IsTrackerActive;
            string pLabel = player.HeldAbility != AbilityType.None ? player.HeldAbility.ToString().ToUpper()
                : (player.IsSpeedSurging ? "SURGE" : (player.IsTrackerActive ? "TRACK" : "PICKUP"));
            UpdateSlot(ref pickupSlot, hasPickup, 0f, 1f, KeyBindings.GetDisplayName(GameAction.AbilityInteract), pLabel, UIIconId.Play, UITheme.Current.warning);
        }

        private void UpdateSlot(ref AbilitySlotUI slot, bool visible, float cooldown, float maxCooldown, string keyGlyph, string label, UIIconId iconId, Color accent)
        {
            if (slot.root == null) return;
            slot.root.SetActive(visible);
            if (!visible) return;

            bool onCd = cooldown > 0.05f;
            if (slot.wasOnCooldown && !onCd)
            {
                slot.readyFlashTimer = 0.45f;
                if (TagAudio.Instance != null) TagAudio.Instance.PlayCooldownReady();
            }
            slot.wasOnCooldown = onCd;

            if (slot.keyText != null) slot.keyText.text = keyGlyph;
            if (slot.labelText != null) slot.labelText.text = onCd ? $"{cooldown:F0}s" : label;
            if (slot.icon != null)
            {
                slot.icon.sprite = UISpriteFactory.GetIcon(iconId);
                slot.icon.color = onCd ? UITheme.Current.textMuted : accent;
            }
            if (slot.cooldownOverlay != null)
            {
                slot.cooldownOverlay.fillAmount = onCd ? Mathf.Clamp01(cooldown / Mathf.Max(0.1f, maxCooldown)) : 0f;
            }
            if (slot.glowBorder != null)
            {
                if (slot.readyFlashTimer > 0f)
                {
                    slot.readyFlashTimer -= Time.deltaTime;
                    slot.glowBorder.color = Color.white;
                }
                else
                {
                    Color c = onCd ? UITheme.Current.disabledTint : accent;
                    c.a = onCd ? 0.3f : 0.85f;
                    slot.glowBorder.color = c;
                }
            }
        }

        private void UpdateCrosshairAndDanger(GameManager gm)
        {
            UITheme theme = UITheme.Current;
            TagParticipant player = gm.PlayerParticipant;
            if (player == null) return;

            bool isChaser = player.CurrentRole == PlayerRole.Chaser;
            bool locked = isChaser && player.CanCatchOpponentNow;

            if (crosshairRing != null)
            {
                crosshairRing.color = locked ? theme.danger : new Color(1f, 1f, 1f, 0.78f);
            }
            if (crosshairDot != null)
            {
                crosshairDot.color = locked ? theme.danger : theme.primary;
            }
            if (crosshairRt != null)
            {
                float targetScale = locked ? 1.45f : 1f;
                crosshairRt.localScale = Vector3.Lerp(crosshairRt.localScale, new Vector3(targetScale, targetScale, 1f), Time.deltaTime * 16f);
            }
            if (lockPromptObj != null) lockPromptObj.SetActive(locked);
            if (lockPromptText != null && locked)
            {
                string tagKey = KeyBindings.GetDisplayName(GameAction.TagCatch);
                lockPromptText.text = gm.CurrentMode == GameMode.FreezeTag ? $"[{tagKey}] FREEZE TARGET" : $"[{tagKey}] TAG TARGET";
            }

            // Proximity danger vignette + subtle pulse for Runner
            if (dangerVignette != null)
            {
                float alpha = 0f;
                if (!isChaser && gm.State == GameState.Playing && player.DistanceToOpponent < 10f)
                {
                    float prox = Mathf.Clamp01(1f - player.DistanceToOpponent / 10f);
                    float pulse = theme.reduceMotion ? 1f : (0.85f + 0.15f * Mathf.Sin(Time.time * (5f + prox * 10f)));
                    alpha = prox * 0.30f * pulse;
                }
                dangerVignette.color = new Color(0.92f, 0.08f, 0.12f, alpha);
            }
        }

        private void UpdateFreezeTeamPanel(GameManager gm)
        {
            bool isFreeze = gm.CurrentMode == GameMode.FreezeTag;
            if (freezeTeamPanel != null) freezeTeamPanel.SetActive(isFreeze);
            if (!isFreeze) return;

            int frozen = gm.FrozenRunnerCount;
            int total = gm.TotalRunnerCount;
            if (freezeTeamCountText != null) freezeTeamCountText.text = $"FROZEN: {frozen} / {total}";

            int runnerSlot = 0;
            var all = gm.ActiveParticipants;
            for (int i = 0; i < all.Count && runnerSlot < freezeTeamIcons.Count; i++)
            {
                TagParticipant p = all[i];
                if (p == null || p.CurrentRole != PlayerRole.Runner) continue;
                Image ic = freezeTeamIcons[runnerSlot++];
                ic.gameObject.SetActive(true);
                ic.sprite = UISpriteFactory.GetIcon(p.IsFrozen ? UIIconId.Snowflake : UIIconId.Runner);
                ic.color = p.IsFrozen ? UITheme.Current.primary : UITheme.Current.success;
            }
            for (int i = runnerSlot; i < freezeTeamIcons.Count; i++)
            {
                freezeTeamIcons[i].gameObject.SetActive(false);
            }

            bool allyNeedsHelp = gm.PlayerParticipant != null && gm.PlayerParticipant.CurrentRole == PlayerRole.Runner && frozen > 0;
            if (rescueAlertObj != null) rescueAlertObj.SetActive(allyNeedsHelp);
        }

        private void ShowContextualHintIfNew()
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerParticipant == null) return;
            bool isChaser = GameManager.Instance.PlayerParticipant.CurrentRole == PlayerRole.Chaser;
            bool isFreeze = GameManager.Instance.CurrentMode == GameMode.FreezeTag;
            string key = (isFreeze ? "F_" : "T_") + (isChaser ? "C" : "R");
            if (shownHints.Contains(key)) return;
            shownHints.Add(key);

            string tagKey = KeyBindings.GetDisplayName(GameAction.TagCatch);
            string actKey = KeyBindings.GetDisplayName(GameAction.AbilityInteract);
            string msg = isChaser
                ? (isFreeze ? $"Freeze all Runners with [{tagKey}] — use [{KeyBindings.GetDisplayName(GameAction.FrostDash)}] Dash & [{KeyBindings.GetDisplayName(GameAction.GlobalSonar)}] Sonar!"
                            : $"Hunt the Runner! Press [{tagKey}] when your reticle locks red. Press [M] to toggle Radar.")
                : (isFreeze ? $"Outrun the Chaser, hide in Pods [{actKey}], & thaw frozen allies [Hold {actKey}]!"
                            : "Collect gold coins, chain ramps & jump pads, and survive! Press [M] to toggle Radar.");

            if (hintToastText != null) hintToastText.text = msg;
            hintToastTimer = 5.0f;
            if (hintToastObj != null) hintToastObj.SetActive(true);
        }

        private void UpdateHintsAndAlerts(GameManager gm)
        {
            if (hintToastObj != null && hintToastTimer > 0f)
            {
                hintToastTimer -= Time.deltaTime;
                if (hintToastGroup != null) hintToastGroup.alpha = Mathf.Clamp01(hintToastTimer / 0.6f);
                if (hintToastTimer <= 0f) hintToastObj.SetActive(false);
            }

            TagParticipant player = gm.PlayerParticipant;
            string alert = "";
            if (player != null)
            {
                if (player.IsFrozen) alert = $"YOU ARE FROZEN ({Mathf.RoundToInt(player.UnfreezeProgress * 100f)}%) — Wait for a teammate!";
                else if (player.RescueTarget != null) alert = $"HOLD [{KeyBindings.GetDisplayName(GameAction.AbilityInteract)}] TO UNFREEZE ({Mathf.RoundToInt(player.RescueTarget.UnfreezeProgress * 100f)}%)";
                else if (player.IsSlowed) alert = $"SNARED! Slowed for {player.SlowRemaining:F1}s";
                else if (!string.IsNullOrEmpty(gm.StatusBannerText)) alert = gm.StatusBannerText;
                else if (!string.IsNullOrEmpty(HidingPod.ActivePromptText)) alert = HidingPod.ActivePromptText;
            }

            if (alertBannerObj != null) alertBannerObj.SetActive(!string.IsNullOrEmpty(alert));
            if (alertBannerText != null && !string.IsNullOrEmpty(alert)) alertBannerText.text = alert;

            if (subtitleObj != null && subtitleTimer > 0f)
            {
                subtitleTimer -= Time.unscaledDeltaTime;
                if (subtitleTimer <= 0f) subtitleObj.SetActive(false);
            }
        }

        private void UpdateOffscreenAndRadar(GameManager gm)
        {
            TagParticipant player = gm.PlayerParticipant;
            Camera cam = Camera.main;
            if (player == null || cam == null)
            {
                if (offscreenArrowRt != null) offscreenArrowRt.gameObject.SetActive(false);
                for (int i = 0; i < trackerMarkerRoots.Count; i++)
                {
                    if (trackerMarkerRoots[i] != null) trackerMarkerRoots[i].gameObject.SetActive(false);
                }
                return;
            }

            bool isChaser = player.CurrentRole == PlayerRole.Chaser;

            // Find priority tracked target for off-screen indicator (nearby Chaser for Runner, frozen ally, or tracked Runner for Chaser)
            TagParticipant focusTarget = null;
            Color focusColor = UITheme.Current.danger;

            if (!isChaser)
            {
                // Frozen ally priority in Tag Freeze
                if (gm.CurrentMode == GameMode.FreezeTag)
                {
                    var all = gm.ActiveParticipants;
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i] != null && all[i] != player && all[i].CurrentRole == PlayerRole.Runner && all[i].IsFrozen)
                        {
                            focusTarget = all[i];
                            focusColor = UITheme.Current.primary;
                            break;
                        }
                    }
                }
                // Nearby chaser threat (< 18m)
                TagParticipant chaser = gm.ActiveChaser != null ? gm.ActiveChaser : gm.BotParticipant;
                if (chaser != null && chaser != player && Vector3.Distance(player.transform.position, chaser.transform.position) < 18f)
                {
                    focusTarget = chaser;
                    focusColor = UITheme.Current.danger;
                }
            }
            else if (player.IsTrackerActive)
            {
                if (gm.CurrentMode == GameMode.FreezeTag && gm.ActiveParticipants != null)
                {
                    float bestD = float.MaxValue;
                    var all = gm.ActiveParticipants;
                    for (int i = 0; i < all.Count; i++)
                    {
                        TagParticipant t = all[i];
                        if (t == null || t == player || t.CurrentRole != PlayerRole.Runner || t.IsFrozen) continue;
                        float d = Vector3.Distance(player.transform.position, t.transform.position);
                        if (d < bestD) { bestD = d; focusTarget = t; }
                    }
                }
                else
                {
                    focusTarget = gm.BotParticipant;
                }
                focusColor = new Color(0.78f, 0.36f, 1.0f);
            }

            UpdateTrackerMarkers(gm, player, cam, isChaser);

            if (offscreenArrowRt != null)
            {
                if (focusTarget != null)
                {
                    Vector3 vp = cam.WorldToViewportPoint(focusTarget.transform.position + Vector3.up * 1.2f);
                    bool onScreen = vp.z > 0f && vp.x > 0.08f && vp.x < 0.92f && vp.y > 0.08f && vp.y < 0.92f;
                    offscreenArrowRt.gameObject.SetActive(!onScreen);
                    if (!onScreen)
                    {
                        Vector3 dir = focusTarget.transform.position - player.transform.position;
                        Vector3 localDir = player.transform.InverseTransformDirection(dir);
                        float ang = Mathf.Atan2(localDir.z, localDir.x);
                        float radius = 210f;
                        offscreenArrowRt.anchoredPosition = new Vector2(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius);
                        offscreenArrowRt.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 90f);
                        if (offscreenArrowImg != null) offscreenArrowImg.color = focusColor;
                    }
                }
                else
                {
                    offscreenArrowRt.gameObject.SetActive(false);
                }
            }

            // Mini-Radar update (bottom-right, toggled with [M])
            if (radarRoot != null && radarRoot.activeSelf && radarBlipOpponent != null)
            {
                TagParticipant opp = !isChaser ? (gm.ActiveChaser != null ? gm.ActiveChaser : gm.BotParticipant) : gm.BotParticipant;
                bool showOpp = opp != null && opp != player && (Vector3.Distance(player.transform.position, opp.transform.position) < 22f || player.IsTrackerActive);
                radarBlipOpponent.gameObject.SetActive(showOpp);
                if (showOpp)
                {
                    Vector3 rel = player.transform.InverseTransformDirection(opp.transform.position - player.transform.position);
                    Vector2 blipPos = new Vector2(rel.x, rel.z) * (54f / 22f);
                    if (blipPos.magnitude > 54f) blipPos = blipPos.normalized * 54f;
                    radarBlipOpponent.anchoredPosition = blipPos;
                    Image blipImg = radarBlipOpponent.GetComponent<Image>();
                    if (blipImg != null) blipImg.color = opp.CurrentRole == PlayerRole.Chaser ? GameSettings.GetChaserColor() : GameSettings.GetRunnerColor();
                }
            }
        }

        private void UpdateTrackerMarkers(GameManager gm, TagParticipant player, Camera cam, bool isChaser)
        {
            int used = 0;
            if (isChaser && player.IsTrackerActive && cam != null)
            {
                if (gm.CurrentMode == GameMode.FreezeTag && gm.ActiveParticipants != null)
                {
                    var all = gm.ActiveParticipants;
                    for (int i = 0; i < all.Count; i++)
                    {
                        TagParticipant t = all[i];
                        if (t != null && t != player && t.CurrentRole == PlayerRole.Runner && !t.IsFrozen)
                        {
                            PositionTrackerMarker(used++, t, player, cam);
                        }
                    }
                }
                else if (gm.BotParticipant != null && gm.BotParticipant != player)
                {
                    PositionTrackerMarker(used++, gm.BotParticipant, player, cam);
                }
            }

            for (int i = used; i < trackerMarkerRoots.Count; i++)
            {
                if (trackerMarkerRoots[i] != null) trackerMarkerRoots[i].gameObject.SetActive(false);
            }
        }

        private void PositionTrackerMarker(int index, TagParticipant target, TagParticipant player, Camera cam)
        {
            while (trackerMarkerRoots.Count <= index)
            {
                CreateTrackerMarkerPoolItem();
            }

            RectTransform rt = trackerMarkerRoots[index];
            Text distText = trackerMarkerDistTexts[index];
            Vector3 worldPos = target.transform.position + Vector3.up * 2.15f;
            Vector3 vp = cam.WorldToViewportPoint(worldPos);
            bool inFront = vp.z > 0.1f && vp.x >= 0.03f && vp.x <= 0.97f && vp.y >= 0.03f && vp.y <= 0.97f;

            rt.gameObject.SetActive(inFront);
            if (!inFront) return;

            rt.anchorMin = rt.anchorMax = new Vector2(vp.x, vp.y);
            rt.anchoredPosition = Vector2.zero;

            float dist = Vector3.Distance(player.transform.position, target.transform.position);
            if (distText != null) distText.text = $"{Mathf.RoundToInt(dist)}m";

            if (!GameSettings.ReduceMotion)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.08f;
                rt.localScale = new Vector3(pulse, pulse, 1f);
            }
            else
            {
                rt.localScale = Vector3.one;
            }
        }

        private void CreateTrackerMarkerPoolItem()
        {
            Color trackerPurple = new Color(0.82f, 0.42f, 1.0f, 0.95f);
            GameObject root = new GameObject($"TrackerLock_{trackerMarkerRoots.Count}");
            root.transform.SetParent(hudRoot.transform, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(44f, 44f);

            // Outer diamond ring (rotated square)
            GameObject diamond = new GameObject("Diamond");
            diamond.transform.SetParent(root.transform, false);
            Image dImg = diamond.AddComponent<Image>();
            dImg.sprite = UISpriteFactory.ChamferedBorder;
            dImg.type = Image.Type.Sliced;
            dImg.color = trackerPurple;
            dImg.raycastTarget = false;
            RectTransform dRt = diamond.GetComponent<RectTransform>();
            dRt.anchorMin = dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.sizeDelta = new Vector2(26f, 26f);
            dRt.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // Center dot
            GameObject dot = new GameObject("Dot");
            dot.transform.SetParent(root.transform, false);
            Image dotImg = dot.AddComponent<Image>();
            dotImg.color = new Color(0.35f, 0.95f, 1.0f, 1f);
            dotImg.raycastTarget = false;
            RectTransform dotRt = dot.GetComponent<RectTransform>();
            dotRt.anchorMin = dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.sizeDelta = new Vector2(6f, 6f);
            dotRt.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // Distance readout below diamond
            Text distText = MakeText(root.transform, "12m", 13, trackerPurple, new Vector2(0.5f, 0.5f), new Vector2(72f, 20f));
            distText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -26f);

            root.SetActive(false);
            trackerMarkerRoots.Add(rt);
            trackerMarkerDistTexts.Add(distText);
        }

        private string FormatTime(float seconds)
        {
            int sec = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return $"{sec / 60:00}:{sec % 60:00}";
        }

        // --- UI Builders ---

        private void BuildHUD()
        {
            UITheme theme = UITheme.Current;
            hudRoot = new GameObject("RedesignedHUDRoot");
            hudRoot.transform.SetParent(transform, false);
            UIKit.StretchFull(hudRoot.AddComponent<RectTransform>());

            // Proximity danger vignette (full-screen, non-blocking)
            GameObject vigObj = new GameObject("DangerVignette");
            vigObj.transform.SetParent(hudRoot.transform, false);
            dangerVignette = vigObj.AddComponent<Image>();
            dangerVignette.color = new Color(0.92f, 0.08f, 0.12f, 0f);
            dangerVignette.raycastTarget = false;
            UIKit.StretchFull(vigObj.GetComponent<RectTransform>());

            // TOP CENTER: Timer + Progress Bar + Role Badge
            GameObject timerCard = UIKit.CreatePanel("HudTimerCard", hudRoot.transform,
                new Vector2(0.5f, 0.935f), new Vector2(260f, 88f), theme.surface, theme.primary, withShadow: true, withTopAccent: false);
            timerCardRt = timerCard.GetComponent<RectTransform>();
            timerText = MakeText(timerCard.transform, "02:00", 40, theme.textPrimary, new Vector2(0.5f, 0.62f), new Vector2(230f, 48f));

            // Progress bar inside timer card
            GameObject barBg = new GameObject("TimerBarBg");
            barBg.transform.SetParent(timerCard.transform, false);
            Image barBgImg = barBg.AddComponent<Image>();
            barBgImg.sprite = UISpriteFactory.Pill;
            barBgImg.type = Image.Type.Sliced;
            barBgImg.color = theme.surfaceRaised;
            barBgImg.raycastTarget = false;
            RectTransform barBgRt = barBg.GetComponent<RectTransform>();
            barBgRt.anchorMin = barBgRt.anchorMax = new Vector2(0.5f, 0.16f);
            barBgRt.sizeDelta = new Vector2(216f, 8f);

            GameObject barFill = new GameObject("TimerBarFill");
            barFill.transform.SetParent(barBg.transform, false);
            timerProgressFill = barFill.AddComponent<Image>();
            timerProgressFill.sprite = UISpriteFactory.Pill;
            timerProgressFill.type = Image.Type.Filled;
            timerProgressFill.fillMethod = Image.FillMethod.Horizontal;
            timerProgressFill.color = theme.primary;
            timerProgressFill.raycastTarget = false;
            UIKit.StretchFull(barFill.GetComponent<RectTransform>());

            // Role Badge directly below timer
            GameObject rolePill = UIKit.CreatePanel("HudRoleBadge", hudRoot.transform,
                new Vector2(0.5f, 0.855f), new Vector2(210f, 34f), theme.surfaceRaised, theme.runner, withShadow: false, withTopAccent: false);
            roleBadgeRt = rolePill.GetComponent<RectTransform>();
            roleBadgeBg = rolePill.GetComponent<Image>();
            roleBadgeIcon = UIKit.CreateIcon("RoleIcon", rolePill.transform, UIIconId.Runner, new Vector2(0.14f, 0.5f), new Vector2(20f, 20f), theme.runner);
            roleBadgeText = MakeText(rolePill.transform, "RUNNER", 15, theme.runner, new Vector2(0.58f, 0.5f), new Vector2(150f, 26f));

            // TOP LEFT: Round/Difficulty + Coins
            GameObject leftCard = UIKit.CreatePanel("HudLeftCard", hudRoot.transform,
                new Vector2(0.115f, 0.935f), new Vector2(310f, 88f), theme.surface, theme.borderGlow, withShadow: true, withTopAccent: false);
            leftCardRt = leftCard.GetComponent<RectTransform>();
            roundDiffText = MakeText(leftCard.transform, "ROUND 1/2  •  MEDIUM", 14, theme.textMuted, new Vector2(0.5f, 0.74f), new Vector2(280f, 22f));
            UIKit.CreateIcon("CoinIcon", leftCard.transform, UIIconId.Coin, new Vector2(0.16f, 0.34f), new Vector2(26f, 26f), theme.warning);
            MakeText(leftCard.transform, "COINS", 14, theme.textMuted, new Vector2(0.35f, 0.34f), new Vector2(80f, 24f));
            coinsValueText = MakeText(leftCard.transform, "0", 28, theme.warning, new Vector2(0.62f, 0.34f), new Vector2(90f, 34f));
            coinPopupText = MakeText(leftCard.transform, "+100", 18, theme.warning, new Vector2(0.84f, 0.34f), new Vector2(76f, 28f));
            coinPopupText.gameObject.SetActive(false);

            // TOP RIGHT: Score
            GameObject rightCard = UIKit.CreatePanel("HudScoreCard", hudRoot.transform,
                new Vector2(0.885f, 0.935f), new Vector2(290f, 88f), theme.surface, theme.borderGlow, withShadow: true, withTopAccent: false);
            scoreCardRt = rightCard.GetComponent<RectTransform>();
            MakeText(rightCard.transform, "SCORE   YOU  |  OPP", 13, theme.textMuted, new Vector2(0.5f, 0.74f), new Vector2(260f, 22f));
            scoreValueText = MakeText(rightCard.transform, "0  |  0", 28, theme.textPrimary, new Vector2(0.5f, 0.34f), new Vector2(260f, 36f));

            // LEFT MIDDLE: Tag Freeze Team Panel
            freezeTeamPanel = UIKit.CreatePanel("FreezeTeamPanel", hudRoot.transform,
                new Vector2(0.09f, 0.74f), new Vector2(220f, 120f), theme.surface, theme.freezeAccent, withShadow: false, withTopAccent: true);
            freezeTeamCountText = MakeText(freezeTeamPanel.transform, "FROZEN: 0 / 4", 15, theme.primary, new Vector2(0.5f, 0.80f), new Vector2(200f, 24f));
            freezeTeamIcons.Clear();
            for (int i = 0; i < 6; i++)
            {
                float x = 0.14f + i * 0.144f;
                Image ic = UIKit.CreateIcon("TeamIcon_" + i, freezeTeamPanel.transform, UIIconId.Runner, new Vector2(x, 0.45f), new Vector2(22f, 22f), theme.success);
                ic.gameObject.SetActive(false);
                freezeTeamIcons.Add(ic);
            }
            rescueAlertObj = new GameObject("RescueAlert");
            rescueAlertObj.transform.SetParent(freezeTeamPanel.transform, false);
            RectTransform resRt = rescueAlertObj.AddComponent<RectTransform>();
            resRt.anchorMin = resRt.anchorMax = new Vector2(0.5f, 0.16f);
            resRt.sizeDelta = new Vector2(200f, 22f);
            MakeText(rescueAlertObj.transform, "ALLY NEEDS RESCUE!", 13, theme.warning, new Vector2(0.5f, 0.5f), new Vector2(200f, 22f));
            rescueAlertObj.SetActive(false);
            freezeTeamPanel.SetActive(false);

            // CENTER: Dynamic Crosshair + Lock Prompt + Off-screen Arrow + Countdown
            GameObject chObj = new GameObject("DynamicCrosshair");
            chObj.transform.SetParent(hudRoot.transform, false);
            crosshairRt = chObj.AddComponent<RectTransform>();
            crosshairRt.anchorMin = crosshairRt.anchorMax = new Vector2(0.5f, 0.5f);
            crosshairRt.sizeDelta = new Vector2(28f, 28f);
            crosshairRing = UIKit.CreateIcon("Ring", chObj.transform, UIIconId.Chaser, new Vector2(0.5f, 0.5f), new Vector2(26f, 26f), Color.white);
            GameObject dotObj = new GameObject("Dot");
            dotObj.transform.SetParent(chObj.transform, false);
            crosshairDot = dotObj.AddComponent<Image>();
            crosshairDot.sprite = UISpriteFactory.Circle;
            crosshairDot.color = theme.primary;
            crosshairDot.raycastTarget = false;
            RectTransform dotRt = dotObj.GetComponent<RectTransform>();
            dotRt.anchorMin = dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.sizeDelta = new Vector2(5f, 5f);

            lockPromptObj = UIKit.CreatePanel("LockPrompt", hudRoot.transform, new Vector2(0.5f, 0.42f), new Vector2(240f, 36f),
                new Color(0.65f, 0.12f, 0.16f, 0.90f), theme.danger, withShadow: false, withTopAccent: false);
            lockPromptText = MakeText(lockPromptObj.transform, "[RMB] TAG TARGET", 15, Color.white, new Vector2(0.5f, 0.5f), new Vector2(220f, 28f));
            lockPromptObj.SetActive(false);

            // Off-screen directional pointer
            GameObject arrowObj = new GameObject("OffscreenArrow");
            arrowObj.transform.SetParent(hudRoot.transform, false);
            offscreenArrowImg = arrowObj.AddComponent<Image>();
            offscreenArrowImg.sprite = UISpriteFactory.GetIcon(UIIconId.Play);
            offscreenArrowImg.color = theme.danger;
            offscreenArrowImg.raycastTarget = false;
            offscreenArrowRt = arrowObj.GetComponent<RectTransform>();
            offscreenArrowRt.anchorMin = offscreenArrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            offscreenArrowRt.sizeDelta = new Vector2(24f, 24f);
            arrowObj.SetActive(false);

            // Bold Countdown
            countdownText = MakeText(hudRoot.transform, "3", 110, theme.primary, new Vector2(0.5f, 0.58f), new Vector2(360f, 140f));
            countdownText.gameObject.SetActive(false);

            // Live Alert Banner (snared / hiding pod / unfreeze)
            alertBannerObj = UIKit.CreatePanel("HudAlertBanner", hudRoot.transform, new Vector2(0.5f, 0.25f), new Vector2(520f, 44f),
                theme.surface, theme.warning, withShadow: false, withTopAccent: false);
            alertBannerText = MakeText(alertBannerObj.transform, "", 17, theme.warning, new Vector2(0.5f, 0.5f), new Vector2(490f, 32f));
            alertBannerObj.SetActive(false);

            // Contextual Hint Toast (shows once, fades out)
            hintToastObj = UIKit.CreatePanel("HudHintToast", hudRoot.transform, new Vector2(0.5f, 0.175f), new Vector2(680f, 44f),
                theme.surfaceRaised, theme.primary, withShadow: false, withTopAccent: false);
            hintToastGroup = hintToastObj.AddComponent<CanvasGroup>();
            hintToastGroup.blocksRaycasts = false;
            hintToastText = MakeText(hintToastObj.transform, "", 15, theme.textPrimary, new Vector2(0.5f, 0.5f), new Vector2(640f, 32f));
            hintToastObj.SetActive(false);

            // BOTTOM CENTER: Stamina Bar + Ability Cooldown Slots
            GameObject stamBg = new GameObject("StaminaBg");
            stamBg.transform.SetParent(hudRoot.transform, false);
            Image stamBgImg = stamBg.AddComponent<Image>();
            stamBgImg.sprite = UISpriteFactory.Pill;
            stamBgImg.type = Image.Type.Sliced;
            stamBgImg.color = theme.surface;
            stamBgImg.raycastTarget = false;
            RectTransform stamRt = stamBg.GetComponent<RectTransform>();
            stamRt.anchorMin = stamRt.anchorMax = new Vector2(0.5f, 0.042f);
            stamRt.sizeDelta = new Vector2(320f, 12f);

            GameObject stamFillObj = new GameObject("StaminaFill");
            stamFillObj.transform.SetParent(stamBg.transform, false);
            staminaFill = stamFillObj.AddComponent<Image>();
            staminaFill.sprite = UISpriteFactory.Pill;
            staminaFill.type = Image.Type.Filled;
            staminaFill.fillMethod = Image.FillMethod.Horizontal;
            staminaFill.color = theme.primary;
            staminaFill.raycastTarget = false;
            UIKit.StretchFull(stamFillObj.GetComponent<RectTransform>());

            abilityBarRoot = new GameObject("AbilityBar");
            abilityBarRoot.transform.SetParent(hudRoot.transform, false);
            RectTransform abRt = abilityBarRoot.AddComponent<RectTransform>();
            abRt.anchorMin = abRt.anchorMax = new Vector2(0.5f, 0.105f);
            abRt.sizeDelta = new Vector2(280f, 76f);

            dashSlot = CreateAbilitySlot("DashSlot", abilityBarRoot.transform, new Vector2(0.18f, 0.5f));
            sonarSlot = CreateAbilitySlot("SonarSlot", abilityBarRoot.transform, new Vector2(0.50f, 0.5f));
            pickupSlot = CreateAbilitySlot("PickupSlot", abilityBarRoot.transform, new Vector2(0.82f, 0.5f));

            // BOTTOM RIGHT: Compact Mini-Radar (toggled with [M])
            radarRoot = UIKit.CreatePanel("MiniRadar", hudRoot.transform, new Vector2(0.92f, 0.145f), new Vector2(132f, 132f),
                theme.surface, theme.borderGlow, withShadow: true, withTopAccent: false);
            GameObject pDot = new GameObject("PlayerDot");
            pDot.transform.SetParent(radarRoot.transform, false);
            Image pDotImg = pDot.AddComponent<Image>();
            pDotImg.sprite = UISpriteFactory.Circle;
            pDotImg.color = Color.white;
            pDotImg.raycastTarget = false;
            RectTransform pDotRt = pDot.GetComponent<RectTransform>();
            pDotRt.anchorMin = pDotRt.anchorMax = new Vector2(0.5f, 0.5f);
            pDotRt.sizeDelta = new Vector2(9f, 9f);

            GameObject oppDot = new GameObject("OppDot");
            oppDot.transform.SetParent(radarRoot.transform, false);
            Image oppDotImg = oppDot.AddComponent<Image>();
            oppDotImg.sprite = UISpriteFactory.Circle;
            oppDotImg.color = theme.danger;
            oppDotImg.raycastTarget = false;
            radarBlipOpponent = oppDot.GetComponent<RectTransform>();
            radarBlipOpponent.anchorMin = radarBlipOpponent.anchorMax = new Vector2(0.5f, 0.5f);
            radarBlipOpponent.sizeDelta = new Vector2(10f, 10f);
            oppDot.SetActive(false);

            MakeText(radarRoot.transform, "RADAR [M]", 10, theme.textMuted, new Vector2(0.5f, 0.08f), new Vector2(110f, 16f));

            // Audio Cue Subtitles Pill (visible only when Audio Subtitles accessibility option is ON)
            subtitleObj = UIKit.CreatePanel("AudioSubtitleBar", hudRoot.transform, new Vector2(0.5f, 0.21f), new Vector2(360f, 32f),
                new Color(0.03f, 0.05f, 0.10f, 0.86f), theme.textMuted, withShadow: false, withTopAccent: false);
            subtitleText = MakeText(subtitleObj.transform, "", 13, theme.textPrimary, new Vector2(0.5f, 0.5f), new Vector2(340f, 24f));
            subtitleObj.SetActive(false);
        }

        private AbilitySlotUI CreateAbilitySlot(string name, Transform parent, Vector2 anchor)
        {
            UITheme theme = UITheme.Current;
            GameObject box = UIKit.CreatePanel(name, parent, anchor, new Vector2(74f, 74f), theme.surface, theme.primary, withShadow: false, withTopAccent: false);
            Image border = box.transform.Find("GlowBorder")?.GetComponent<Image>();
            Image icon = UIKit.CreateIcon("Icon", box.transform, UIIconId.Dash, new Vector2(0.5f, 0.58f), new Vector2(30f, 30f), theme.primary);

            GameObject cdObj = new GameObject("CooldownOverlay");
            cdObj.transform.SetParent(box.transform, false);
            Image cdImg = cdObj.AddComponent<Image>();
            cdImg.color = new Color(0.02f, 0.04f, 0.08f, 0.72f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Vertical;
            cdImg.fillOrigin = 0;
            cdImg.fillAmount = 0f;
            cdImg.raycastTarget = false;
            UIKit.StretchFull(cdObj.GetComponent<RectTransform>());

            Text keyTxt = MakeText(box.transform, "Q", 12, theme.warning, new Vector2(0.80f, 0.84f), new Vector2(28f, 18f));
            Text lblTxt = MakeText(box.transform, "DASH", 11, theme.textPrimary, new Vector2(0.5f, 0.16f), new Vector2(68f, 18f));

            box.SetActive(false);
            return new AbilitySlotUI { root = box, icon = icon, cooldownOverlay = cdImg, glowBorder = border, keyText = keyTxt, labelText = lblTxt };
        }

        private void BuildOfflinePause()
        {
            UITheme theme = UITheme.Current;
            pauseRoot = UIKit.CreateBackdrop("RedesignedOfflinePause", transform, new Color(0.02f, 0.04f, 0.09f, 0.74f));

            GameObject card = UIKit.CreatePanel("PauseCard", pauseRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(580f, 480f), theme.surface, theme.primary, withShadow: true, withTopAccent: true);

            MakeText(card.transform, "PAUSED", 38, theme.textPrimary, new Vector2(0.5f, 0.86f), new Vector2(460f, 48f));

            pauseSensValText = MakeText(card.transform, "Mouse Sensitivity: 0.14", 17, theme.primary, new Vector2(0.5f, 0.70f), new Vector2(440f, 26f));
            UISlider uiS = UIKit.CreateSlider("PauseSensSlider", card.transform, 0.03f, 0.50f, KeyBindings.GetSavedSensitivity(0.14f), new Vector2(0.5f, 0.61f), new Vector2(420f, 24f));
            pauseSensSlider = uiS.Slider;
            pauseSensSlider.onValueChanged.AddListener(v =>
            {
                if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
                    GameManager.Instance.PlayerFps.MouseSensitivity = v;
                if (pauseSensValText != null) pauseSensValText.text = $"Mouse Sensitivity: {v:F2}";
            });

            UIButton resumeBtn = UIKit.CreateButton("PauseResumeBtn", card.transform, "RESUME", UIButtonVariant.Success, new Vector2(0.5f, 0.44f), new Vector2(380f, 54f), UIIconId.Play);
            resumeBtn.Button.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.TogglePause(); });

            UIButton restartBtn = UIKit.CreateButton("PauseRestartBtn", card.transform, "RESTART MATCH", UIButtonVariant.Primary, new Vector2(0.5f, 0.29f), new Vector2(380f, 50f), UIIconId.Dash);
            restartBtn.Button.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.RestartMatch(); });

            UIButton menuBtn = UIKit.CreateButton("PauseMenuBtn", card.transform, "MAIN MENU", UIButtonVariant.Danger, new Vector2(0.5f, 0.14f), new Vector2(380f, 50f), UIIconId.Back);
            menuBtn.Button.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.GoToHome(); });

            pauseRoot.SetActive(false);
        }

        private void BuildResultsScreen()
        {
            UITheme theme = UITheme.Current;
            resultsRoot = UIKit.CreateBackdrop("RedesignedResults", transform, new Color(0.02f, 0.04f, 0.09f, 0.84f));

            GameObject card = UIKit.CreatePanel("ResultsCard", resultsRoot.transform,
                new Vector2(0.5f, 0.5f), new Vector2(880f, 600f), theme.surface, theme.primary, withShadow: true, withTopAccent: true);

            resultsBannerText = MakeText(card.transform, "YOU WIN!", 46, theme.success, new Vector2(0.5f, 0.86f), new Vector2(760f, 58f));
            resultsSubText = MakeText(card.transform, "", 18, theme.textMuted, new Vector2(0.5f, 0.755f), new Vector2(760f, 30f));

            newRecordBadge = UIKit.CreatePanel("NewRecordBadge", card.transform, new Vector2(0.84f, 0.87f), new Vector2(180f, 34f),
                new Color(0.55f, 0.38f, 0.05f, 0.96f), theme.warning, withShadow: false, withTopAccent: false);
            MakeText(newRecordBadge.transform, "NEW RECORD!", 14, theme.warning, new Vector2(0.5f, 0.5f), new Vector2(168f, 24f));
            newRecordBadge.SetActive(false);

            // 3 Stat Chips (Time, Coins, Score)
            resultsStatTimeText = CreateResultChip(card.transform, "TIME", "00:00", theme.primary, new Vector2(0.22f, 0.59f));
            resultsStatCoinsText = CreateResultChip(card.transform, "COINS", "0", theme.warning, new Vector2(0.50f, 0.59f));
            resultsStatScoreText = CreateResultChip(card.transform, "SCORE", "0", theme.success, new Vector2(0.78f, 0.59f));

            GameObject breakBox = UIKit.CreatePanel("BreakdownBox", card.transform, new Vector2(0.5f, 0.36f), new Vector2(760f, 130f),
                theme.surfaceRaised, theme.borderGlow, withShadow: false, withTopAccent: false);
            resultsBreakdownText = MakeText(breakBox.transform, "", 17, theme.textPrimary, new Vector2(0.5f, 0.5f), new Vector2(720f, 110f));

            UIButton primaryBtn = UIKit.CreateButton("ResultsPrimaryBtn", card.transform, "REMATCH", UIButtonVariant.Success,
                new Vector2(0.20f, 0.12f), new Vector2(220f, 54f), UIIconId.Play, fontSizeOverride: 19f);
            resultsPrimaryBtn = primaryBtn.Button;
            resultsPrimaryBtnText = MakeButtonOverlayLabel(primaryBtn);
            primaryBtn.Button.onClick.AddListener(() =>
            {
                if (GameManager.Instance == null) return;
                if (resultsIsRoundOver) GameManager.Instance.StartNextRound();
                else GameManager.Instance.RestartMatch();
            });

            UIButton changeMapBtn = UIKit.CreateButton("ResultsChangeMapBtn", card.transform, "CHANGE MAP", UIButtonVariant.Primary,
                new Vector2(0.50f, 0.12f), new Vector2(236f, 54f), UIIconId.Map, fontSizeOverride: 18f);
            resultsChangeMapBtn = changeMapBtn.Button;
            changeMapBtn.Button.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null) GameManager.Instance.GoToHome();
                MenuFlowUI flow = FindAnyObjectByType<MenuFlowUI>();
                if (flow != null) flow.OpenOfflineMapSelect();
            });

            UIButton mainMenuBtn = UIKit.CreateButton("ResultsMainMenuBtn", card.transform, "MAIN MENU", UIButtonVariant.Secondary,
                new Vector2(0.80f, 0.12f), new Vector2(220f, 54f), UIIconId.Back, fontSizeOverride: 19f);
            mainMenuBtn.Button.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.GoToHome(); });

            resultsRoot.SetActive(false);
        }

        private Text MakeButtonOverlayLabel(UIButton btn)
        {
            if (btn == null || btn.Label == null) return null;
            // Wrap TMP text updates cleanly via a proxy helper if needed; instead we directly update btn.Label.text in a small adapter below
            GameObject proxy = new GameObject("LegacyLabelProxy");
            proxy.transform.SetParent(btn.transform, false);
            Text t = proxy.AddComponent<Text>();
            t.enabled = false;
            return t;
        }

        private void LateUpdate()
        {
            if (resultsPrimaryBtn != null && resultsPrimaryBtnText != null)
            {
                UIButton uiBtn = resultsPrimaryBtn.GetComponent<UIButton>();
                if (uiBtn != null && uiBtn.Label != null && !string.IsNullOrEmpty(resultsPrimaryBtnText.text))
                {
                    uiBtn.Label.text = resultsPrimaryBtnText.text;
                }
            }
        }

        private Text CreateResultChip(Transform parent, string label, string val, Color accent, Vector2 anchor)
        {
            UITheme theme = UITheme.Current;
            GameObject chip = UIKit.CreatePanel("ResChip_" + label, parent, anchor, new Vector2(220f, 92f), theme.surfaceRaised, accent, withShadow: false, withTopAccent: true);
            MakeText(chip.transform, label, 13, theme.textMuted, new Vector2(0.5f, 0.72f), new Vector2(200f, 22f));
            return MakeText(chip.transform, val, 28, accent, new Vector2(0.5f, 0.34f), new Vector2(200f, 36f));
        }

        private Text MakeText(Transform parent, string content, int size, Color color, Vector2 anchor, Vector2 dims)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = uiFont;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = dims;
            return t;
        }
    }
}
