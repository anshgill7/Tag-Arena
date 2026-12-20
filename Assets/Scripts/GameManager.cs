using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TagGame
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Match Settings")]
        [SerializeField] private float roundDurationSeconds = 120f;
        [SerializeField] private int pointsPerSecondSurvived = 10;
        [SerializeField] private int fullSurvivalBonus = 300;
        [SerializeField] private int chaserBaseCatchPoints = 500;
        [SerializeField] private int chaserPointsPerSecondLeft = 15;

        [Header("References")]
        [SerializeField] private TagParticipant playerParticipant;
        [SerializeField] private TagParticipant botParticipant;
        [SerializeField] private TagParticipant[] extraBots;
        [SerializeField] private TagBotAI botAI;
        [SerializeField] private FirstPersonController playerFps;
        [SerializeField] private Transform runnerSpawnPoint;
        [SerializeField] private Transform chaserSpawnPoint;
        [SerializeField] private UIManager uiManager;
        [SerializeField] private Material chaserMaterial;
        [SerializeField] private Material runnerMaterial;

        private GameState state = GameState.Home;
        private PlayerRole round1PlayerRole = PlayerRole.Runner;
        private int currentRound = 1;
        private float timeRemaining;
        private float countdownTimer;
        private int lastCountdownInt;
        private int currentRoundCoins;
        private float trapAlertTimer;
        private float playingGraceTimer;
        private bool onlineMenuOpen;
        private string statusBannerText = "";

        private DifficultyLevel selectedDifficulty = DifficultyLevel.Normal;
        private GameMode currentMode = GameMode.Classic1v1;
        private float customBotSpeed = 7.6f;
        private float customCatchDist = 1.8f;
        private int roundFreezes;
        private int roundRescues;

        private readonly List<TagParticipant> activeParticipants = new List<TagParticipant>();
        private readonly List<RoundResult> roundResults = new List<RoundResult>();
        private readonly Dictionary<ulong, TagParticipant> remoteAvatars = new Dictionary<ulong, TagParticipant>();
        private readonly List<TagParticipant> dynamicRemoteClones = new List<TagParticipant>();
        private float activeRoundDuration = 120f;
        private float elapsedRoundTime;

        public GameState State => state;
        public GameMode CurrentMode => currentMode;
        public bool HasTimeLimit => currentMode != GameMode.FreezeTag;
        public float ActiveRoundDuration => activeRoundDuration;
        public float ElapsedRoundTime => elapsedRoundTime;
        public bool IsOnlineMenuOpen => onlineMenuOpen;
        public int CurrentRound => currentRound;
        public float TimeRemaining => timeRemaining;
        public float CountdownRemaining => countdownTimer;
        public int CurrentRoundCoins => currentRoundCoins;
        public TagParticipant PlayerParticipant => playerParticipant;
        public TagParticipant BotParticipant => botParticipant;
        public TagParticipant ActiveChaser { get; private set; }
        public IReadOnlyList<TagParticipant> ActiveParticipants => activeParticipants;
        public FirstPersonController PlayerFps => playerFps;

        public int FrozenRunnerCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < activeParticipants.Count; i++)
                {
                    if (activeParticipants[i] != null && activeParticipants[i].CurrentRole == PlayerRole.Runner && activeParticipants[i].IsFrozen)
                        count++;
                }
                return count;
            }
        }

        public int TotalRunnerCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < activeParticipants.Count; i++)
                {
                    if (activeParticipants[i] != null && activeParticipants[i].CurrentRole == PlayerRole.Runner)
                        count++;
                }
                return count;
            }
        }
        public string StatusBannerText => trapAlertTimer > 0f ? statusBannerText : "";
        public DifficultyLevel SelectedDifficulty => selectedDifficulty;
        public float CustomBotSpeed => customBotSpeed;
        public float CustomCatchDistance => customCatchDist;

        public int BestScore => PlayerPrefs.GetInt("Tag_BestScore", 0);
        public int BestRunnerScore => PlayerPrefs.GetInt("Tag_BestRunnerScore", 0);
        public float FastestCatchTime => PlayerPrefs.GetFloat("Tag_FastestCatch", 0f);
        public int TotalWins => PlayerPrefs.GetInt("Tag_Wins", 0);
        public int TotalMatches => PlayerPrefs.GetInt("Tag_Matches", 0);

        public int TotalPlayerScore
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < roundResults.Count; i++) sum += roundResults[i].playerPointsEarned;
                return sum;
            }
        }

        public int TotalBotScore
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < roundResults.Count; i++) sum += roundResults[i].botPointsEarned;
                return sum;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (botAI == null && botParticipant != null) botAI = botParticipant.GetComponent<TagBotAI>();
            if (playerFps == null && playerParticipant != null) playerFps = playerParticipant.GetComponent<FirstPersonController>();
        }

        private void Start()
        {
            GoToHome();
        }

        public void SetDifficulty(DifficultyLevel level) { selectedDifficulty = level; }
        public void SetMode(GameMode mode) { currentMode = mode; }

        public void OnMapChanged(Transform newRunnerSpawn, Transform newChaserSpawn)
        {
            if (newRunnerSpawn != null) runnerSpawnPoint = newRunnerSpawn;
            if (newChaserSpawn != null) chaserSpawnPoint = newChaserSpawn;
            if (botAI != null) botAI.BuildGrid();
            if (extraBots != null)
            {
                for (int i = 0; i < extraBots.Length; i++)
                {
                    if (extraBots[i] != null && extraBots[i].gameObject.activeInHierarchy)
                    {
                        TagBotAI ai = extraBots[i].GetComponent<TagBotAI>();
                        if (ai != null) ai.BuildGrid();
                    }
                }
            }
        }

        public void SetCustomDifficultyValues(float speed, float catchDistance)
        {
            customBotSpeed = Mathf.Clamp(speed, 5.0f, 10.5f);
            customCatchDist = Mathf.Clamp(catchDistance, 1.2f, 4.0f);
        }

        public void GoToHome()
        {
            Time.timeScale = 1f;
            state = GameState.Home;
            roundResults.Clear();
            currentRound = 1;
            trapAlertTimer = 0f;
            onlineMenuOpen = false;
            if (playerFps != null) playerFps.SetControlsEnabled(false);
            if (TagAudio.Instance != null) TagAudio.Instance.UpdateHeartbeat(false, 0f);
            if (PokiBridge.Instance != null) PokiBridge.Instance.GameplayStop();
            if (NetworkMatchManager.Instance != null) NetworkMatchManager.Instance.Disconnect();
            CleanupTraps();
            if (uiManager != null) uiManager.ShowHomeScreen();
        }

        public void StartMatch(bool playerStartsAsRunner)
        {
            Time.timeScale = 1f;
            round1PlayerRole = playerStartsAsRunner ? PlayerRole.Runner : PlayerRole.Chaser;
            roundResults.Clear();
            currentRound = 1;
            StartRound(round1PlayerRole);
        }

        public void EnterOnlineReadyCheck(int roundNum, bool localIsRunner)
        {
            Time.timeScale = 1f;
            if (roundNum == 1)
            {
                roundResults.Clear();
                round1PlayerRole = localIsRunner ? PlayerRole.Runner : PlayerRole.Chaser;
            }
            currentRound = roundNum;
            state = GameState.ReadyCheck;

            PlayerRole localRole = localIsRunner ? PlayerRole.Runner : PlayerRole.Chaser;
            PlayerRole remoteRole = localIsRunner ? PlayerRole.Chaser : PlayerRole.Runner;
            Transform pSpawn = localRole == PlayerRole.Runner ? runnerSpawnPoint : chaserSpawnPoint;
            Transform bSpawn = remoteRole == PlayerRole.Runner ? runnerSpawnPoint : chaserSpawnPoint;
            if (playerParticipant != null && pSpawn != null) playerParticipant.ResetPosition(pSpawn.position, pSpawn.rotation);
            if (botParticipant != null && bSpawn != null) botParticipant.ResetPosition(bSpawn.position, bSpawn.rotation);

            if (playerFps != null) playerFps.SetControlsEnabled(false);
            if (uiManager != null) uiManager.ShowReadyPanel(localIsRunner);
        }

        public TagParticipant AcquireRemoteAvatar(ulong clientId)
        {
            if (remoteAvatars.TryGetValue(clientId, out TagParticipant existing) && existing != null)
            {
                existing.gameObject.SetActive(true);
                return existing;
            }

            // First try primary botParticipant if not already assigned
            if (botParticipant != null && !remoteAvatars.ContainsValue(botParticipant))
            {
                botParticipant.gameObject.SetActive(true);
                remoteAvatars[clientId] = botParticipant;
                return botParticipant;
            }

            // Next try extraBots pool
            if (extraBots != null)
            {
                for (int i = 0; i < extraBots.Length; i++)
                {
                    if (extraBots[i] != null && !remoteAvatars.ContainsValue(extraBots[i]))
                    {
                        extraBots[i].gameObject.SetActive(true);
                        remoteAvatars[clientId] = extraBots[i];
                        return extraBots[i];
                    }
                }
            }

            // For lobbies > 5 players (up to 12), clone botParticipant as a remote player avatar
            if (botParticipant != null)
            {
                GameObject cloneObj = Instantiate(botParticipant.gameObject);
                cloneObj.name = $"OnlineRemoteAvatar_{clientId}";
                TagBotAI cloneAi = cloneObj.GetComponent<TagBotAI>();
                if (cloneAi != null) cloneAi.enabled = false;
                TagParticipant clonePart = cloneObj.GetComponent<TagParticipant>();
                cloneObj.SetActive(true);
                dynamicRemoteClones.Add(clonePart);
                remoteAvatars[clientId] = clonePart;
                return clonePart;
            }

            return null;
        }

        public void ReleaseRemoteAvatar(ulong clientId)
        {
            if (!remoteAvatars.TryGetValue(clientId, out TagParticipant avatar)) return;
            remoteAvatars.Remove(clientId);

            if (avatar == null) return;
            if (dynamicRemoteClones.Contains(avatar))
            {
                dynamicRemoteClones.Remove(avatar);
                Destroy(avatar.gameObject);
                return;
            }

            TagBotAI ai = avatar.GetComponent<TagBotAI>();
            if (ai != null) ai.enabled = true;
            if (avatar != botParticipant) avatar.gameObject.SetActive(false);
        }

        public void StartOnlineLobbyRound(int roundNum, PlayerRole localRole, int timeLimitSeconds, Dictionary<ulong, PlayerRole> roleMap)
        {
            Time.timeScale = 1f;
            if (roundNum == 1)
            {
                roundResults.Clear();
                round1PlayerRole = localRole;
            }
            currentRound = roundNum;
            bool isFreeze = (currentMode == GameMode.FreezeTag);
            activeRoundDuration = isFreeze ? 0f : Mathf.Clamp(timeLimitSeconds, 60, 600);

            DifficultySettings diff = DifficultySettings.FromPreset(selectedDifficulty, customBotSpeed, customCatchDist);
            if (playerParticipant != null) playerParticipant.SetCatchRange(diff.catchDistance);

            state = GameState.Countdown;
            countdownTimer = 3.0f;
            lastCountdownInt = 4;
            timeRemaining = activeRoundDuration;
            elapsedRoundTime = 0f;
            currentRoundCoins = 0;
            roundFreezes = 0;
            roundRescues = 0;
            trapAlertTimer = 0f;
            CleanupTraps();

            PickupItem[] pickups = PickupItem.ActivePickups;
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null) pickups[i].ResetPickup();
            }

            // Hide all unused AI bots
            if (botParticipant != null && !remoteAvatars.ContainsValue(botParticipant))
                botParticipant.gameObject.SetActive(false);
            if (extraBots != null)
            {
                for (int i = 0; i < extraBots.Length; i++)
                {
                    if (extraBots[i] != null && !remoteAvatars.ContainsValue(extraBots[i]))
                        extraBots[i].gameObject.SetActive(false);
                }
            }

            activeParticipants.Clear();
            activeParticipants.Add(playerParticipant);

            Transform localSpawn = localRole == PlayerRole.Runner ? runnerSpawnPoint : chaserSpawnPoint;
            if (playerParticipant != null && localSpawn != null)
            {
                playerParticipant.ResetPosition(localSpawn.position, localSpawn.rotation);
                playerParticipant.SetRole(localRole);
            }
            ActiveChaser = localRole == PlayerRole.Chaser ? playerParticipant : null;

            int runnerIdx = 0;
            int chaserIdx = 0;
            foreach (var kv in remoteAvatars)
            {
                TagParticipant avatar = kv.Value;
                if (avatar == null) continue;
                avatar.gameObject.SetActive(true);
                avatar.SetCatchRange(diff.catchDistance);

                PlayerRole r = (roleMap != null && roleMap.TryGetValue(kv.Key, out PlayerRole assigned))
                    ? assigned
                    : (localRole == PlayerRole.Runner ? PlayerRole.Chaser : PlayerRole.Runner);

                Transform baseSpawn = r == PlayerRole.Runner ? runnerSpawnPoint : chaserSpawnPoint;
                int slot = r == PlayerRole.Runner ? ++runnerIdx : ++chaserIdx;
                float angle = (slot * 55f) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * 2.2f, 0f, Mathf.Sin(angle) * 2.2f);
                if (baseSpawn != null)
                {
                    avatar.ResetPosition(baseSpawn.position + offset, baseSpawn.rotation);
                }
                avatar.SetRole(r, r == PlayerRole.Chaser ? chaserMaterial : runnerMaterial);
                activeParticipants.Add(avatar);
                if (ActiveChaser == null && r == PlayerRole.Chaser) ActiveChaser = avatar;
            }

            if (playerFps != null) playerFps.SetControlsEnabled(false);
            if (uiManager != null)
            {
                uiManager.ShowHUD();
                uiManager.PlayOnlineRoleReveal(localRole);
            }
        }

        public void StartOnlineRound(int roundNum, bool localIsRunner)
        {
            Time.timeScale = 1f;
            if (roundNum == 1)
            {
                roundResults.Clear();
                round1PlayerRole = localIsRunner ? PlayerRole.Runner : PlayerRole.Chaser;
            }
            currentRound = roundNum;
            StartRound(localIsRunner ? PlayerRole.Runner : PlayerRole.Chaser);
        }

        public void RestartMatch()
        {
            Time.timeScale = 1f;
            if (uiManager != null) uiManager.ShowPauseMenu(false);

            bool onlineActive = NetworkMatchManager.Instance != null
                && NetworkMatchManager.Instance.IsOnlineMatch
                && Unity.Netcode.NetworkManager.Singleton != null
                && Unity.Netcode.NetworkManager.Singleton.IsListening;

            if (onlineActive)
            {
                if (NetworkPlayerSync.HostInstance != null)
                {
                    int mapIdx = MapManager.Instance != null ? (int)MapManager.Instance.CurrentMap : 0;
                    NetworkPlayerSync.HostInstance.StartOnlineMatchServerRpc(round1PlayerRole == PlayerRole.Runner, mapIdx);
                }
                return;
            }

            if (PokiBridge.Instance != null)
            {
                PokiBridge.Instance.ShowCommercialBreak(() => StartMatch(round1PlayerRole == PlayerRole.Runner));
                return;
            }
            StartMatch(round1PlayerRole == PlayerRole.Runner);
        }

        public void StartNextRound()
        {
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.IsOnlineMatch)
            {
                if (NetworkPlayerSync.HostInstance != null)
                    NetworkPlayerSync.HostInstance.RequestNextRoundServerRpc();
                return;
            }

            if (PokiBridge.Instance != null)
            {
                PokiBridge.Instance.ShowCommercialBreak(() => BeginRound2Local());
                return;
            }
            BeginRound2Local();
        }

        private void BeginRound2Local()
        {
            Time.timeScale = 1f;
            currentRound = 2;
            PlayerRole round2Role = round1PlayerRole == PlayerRole.Runner ? PlayerRole.Chaser : PlayerRole.Runner;
            StartRound(round2Role);
        }

        public void ScheduleOnlinePauseAfterRound()
        {
            // Online matches no longer pause between rounds.
        }

        public void OnOpponentForfeited()
        {
            Time.timeScale = 1f;
            onlineMenuOpen = false;
            if (playerFps != null) playerFps.SetControlsEnabled(false);
            if (TagAudio.Instance != null) TagAudio.Instance.UpdateHeartbeat(false, 0f);
            if (PokiBridge.Instance != null) { PokiBridge.Instance.GameplayStop(); PokiBridge.Instance.HappyTime(); }
            CleanupTraps();

            PlayerPrefs.SetInt("Tag_Matches", TotalMatches + 1);
            PlayerPrefs.SetInt("Tag_Wins", TotalWins + 1);
            PlayerPrefs.Save();

            state = GameState.GameOver;
            if (uiManager != null) uiManager.ShowForfeitWin(roundResults, TotalPlayerScore, TotalBotScore);
        }

        public void TogglePause()
        {
            bool isOnline = NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.IsOnlineMatch;

            if (state == GameState.Playing)
            {
                if (isOnline)
                {
                    // Stage 4: No pausing mid-round online. Overlay menu opens, but match keeps running.
                    if (!onlineMenuOpen)
                    {
                        onlineMenuOpen = true;
                        Time.timeScale = 1f;
                        if (playerFps != null) playerFps.SetControlsEnabled(false);
                        if (uiManager != null) uiManager.ShowPauseMenu(true);
                    }
                    else
                    {
                        onlineMenuOpen = false;
                        playingGraceTimer = 0.25f;
                        if (playerFps != null) playerFps.SetControlsEnabled(true);
                        if (uiManager != null) uiManager.ShowPauseMenu(false);
                    }
                    return;
                }

                state = GameState.Paused;
                Time.timeScale = 0f;
                if (playerFps != null) playerFps.SetControlsEnabled(false);
                if (TagAudio.Instance != null) TagAudio.Instance.UpdateHeartbeat(false, 0f);
                if (PokiBridge.Instance != null) PokiBridge.Instance.GameplayStop();
                if (uiManager != null) uiManager.ShowPauseMenu(true);
            }
            else if (state == GameState.Paused)
            {
                state = GameState.Playing;
                Time.timeScale = 1f;
                playingGraceTimer = 0.25f;
                if (playerFps != null) playerFps.SetControlsEnabled(true);
                if (PokiBridge.Instance != null) PokiBridge.Instance.GameplayStart();
                if (uiManager != null) uiManager.ShowPauseMenu(false);
            }
            else if (state == GameState.RoundOver)
            {
                if (uiManager != null) uiManager.ShowPauseMenu(false);
            }
        }

        private void StartRound(PlayerRole playerRole)
        {
            DifficultySettings diff = DifficultySettings.FromPreset(selectedDifficulty, customBotSpeed, customCatchDist);
            if (botAI != null) botAI.ApplyDifficulty(diff);
            if (playerParticipant != null) playerParticipant.SetCatchRange(diff.catchDistance);
            if (botParticipant != null) botParticipant.SetCatchRange(diff.catchDistance);

            bool isFreeze = (currentMode == GameMode.FreezeTag);
            state = GameState.Countdown;
            countdownTimer = 3.0f;
            lastCountdownInt = 4;
            activeRoundDuration = isFreeze ? 0f : roundDurationSeconds;
            timeRemaining = activeRoundDuration;
            elapsedRoundTime = 0f;
            currentRoundCoins = 0;
            roundFreezes = 0;
            roundRescues = 0;
            trapAlertTimer = 0f;
            CleanupTraps();

            PickupItem[] pickups = PickupItem.ActivePickups;
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null) pickups[i].ResetPickup();
            }

            activeParticipants.Clear();
            activeParticipants.Add(playerParticipant);
            activeParticipants.Add(botParticipant);

            PlayerRole botRole = playerRole == PlayerRole.Runner ? PlayerRole.Chaser : PlayerRole.Runner;
            Transform pSpawn = playerRole == PlayerRole.Runner ? runnerSpawnPoint : chaserSpawnPoint;
            Transform bSpawn = botRole == PlayerRole.Runner ? runnerSpawnPoint : chaserSpawnPoint;

            playerParticipant.ResetPosition(pSpawn.position, pSpawn.rotation);
            botParticipant.ResetPosition(bSpawn.position, bSpawn.rotation);
            playerParticipant.SetRole(playerRole);
            botParticipant.SetRole(botRole, botRole == PlayerRole.Chaser ? chaserMaterial : runnerMaterial);
            ActiveChaser = playerRole == PlayerRole.Chaser ? playerParticipant : botParticipant;

            // Activate & spread extra Runner bots in Freeze Tag (1v4), hide them in Classic 1v1
            Vector3[] offsets = { new Vector3(3f, 0f, 0f), new Vector3(-3f, 0f, 0f), new Vector3(0f, 0f, 3f) };
            if (extraBots != null)
            {
                for (int i = 0; i < extraBots.Length; i++)
                {
                    if (extraBots[i] == null) continue;
                    extraBots[i].gameObject.SetActive(isFreeze);
                    if (isFreeze)
                    {
                        activeParticipants.Add(extraBots[i]);
                        extraBots[i].SetCatchRange(diff.catchDistance);
                        TagBotAI extraAi = extraBots[i].GetComponent<TagBotAI>();
                        if (extraAi != null) { extraAi.ApplyDifficulty(diff); extraAi.BuildGrid(); }
                        Vector3 pos = runnerSpawnPoint.position + offsets[i % offsets.Length];
                        extraBots[i].ResetPosition(pos, runnerSpawnPoint.rotation);
                        extraBots[i].SetRole(PlayerRole.Runner, runnerMaterial);
                    }
                }
            }

            if (playerFps != null) playerFps.SetControlsEnabled(false);
            if (uiManager != null) uiManager.ShowHUD();
        }

        private void Update()
        {
            if (playingGraceTimer > 0f) playingGraceTimer -= Time.unscaledDeltaTime;

            Keyboard kb = Keyboard.current;
            bool pausePressed = (kb != null && kb.escapeKey.wasPressedThisFrame) || KeyBindings.WasPressedThisFrame(GameAction.Pause);
#if UNITY_EDITOR || UNITY_WEBGL
            if (!pausePressed && state == GameState.Playing && !onlineMenuOpen && playingGraceTimer <= 0f && Cursor.lockState != CursorLockMode.Locked)
                pausePressed = true;
#endif
            if (pausePressed && (state == GameState.Playing || state == GameState.Paused))
            {
                TogglePause();
                return;
            }

            if (trapAlertTimer > 0f) trapAlertTimer -= Time.deltaTime;

            if (state == GameState.Countdown)
            {
                countdownTimer -= Time.deltaTime;
                int num = Mathf.CeilToInt(countdownTimer);
                if (num != lastCountdownInt && num > 0)
                {
                    lastCountdownInt = num;
                    if (TagAudio.Instance != null) TagAudio.Instance.PlayTick();
                }
                if (countdownTimer <= 0f)
                {
                    state = GameState.Playing;
                    playingGraceTimer = 0.25f;
                    if (playerFps != null) playerFps.SetControlsEnabled(true);
                    if (TagAudio.Instance != null) TagAudio.Instance.PlayGo();
                    if (PokiBridge.Instance != null) PokiBridge.Instance.GameplayStart();
                }
                return;
            }

            if (state != GameState.Playing)
            {
                if (TagAudio.Instance != null) TagAudio.Instance.UpdateHeartbeat(false, 0f);
                return;
            }

            if (TagAudio.Instance != null && playerParticipant != null && playerParticipant.CurrentRole == PlayerRole.Runner)
            {
                float dist = playerParticipant.DistanceToOpponent;
                TagAudio.Instance.UpdateHeartbeat(dist < 9f, Mathf.Clamp01(1f - dist / 9f));
            }
            else if (TagAudio.Instance != null)
            {
                TagAudio.Instance.UpdateHeartbeat(false, 0f);
            }

            if (HasTimeLimit)
            {
                timeRemaining -= Time.deltaTime;
                if (timeRemaining <= 0f)
                {
                    timeRemaining = 0f;
                    EndRound(false);
                }
            }
            else
            {
                elapsedRoundTime += Time.deltaTime;
            }
        }

        public void OnCoinCollected(TagParticipant collector, int points)
        {
            if (state != GameState.Playing) return;
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.IsOnlineMatch)
            {
                if (collector.IsPlayer && NetworkPlayerSync.LocalInstance != null)
                    NetworkPlayerSync.LocalInstance.ReportCoinServerRpc();
                return;
            }
            currentRoundCoins++;
            if (collector.IsPlayer && TagAudio.Instance != null) TagAudio.Instance.PlayCoin();
        }

        public void OnOnlineCoinSynced()
        {
            if (state != GameState.Playing) return;
            currentRoundCoins++;
            if (playerParticipant != null && playerParticipant.CurrentRole == PlayerRole.Runner && TagAudio.Instance != null)
                TagAudio.Instance.PlayCoin();
        }

        public void OnRunnerFrozen(TagParticipant chaser, TagParticipant victim)
        {
            if (state != GameState.Playing || victim == null || victim.IsFrozen) return;
            victim.SetFrozen(true);
            roundFreezes++;
            int frozen = FrozenRunnerCount;
            int total = TotalRunnerCount;
            trapAlertTimer = 2.5f;
            statusBannerText = victim.IsPlayer
                ? $"YOU WERE FROZEN! ({frozen}/{total} frozen)"
                : $"RUNNER FROZEN! ({frozen}/{total} frozen)";

            if (total > 0 && frozen >= total)
            {
                EndRound(true);
            }
        }

        public void OnRunnerUnfrozen(TagParticipant thawed)
        {
            if (state != GameState.Playing) return;
            roundRescues++;
            trapAlertTimer = 2.2f;
            statusBannerText = thawed.IsPlayer ? "YOU WERE UNFROZEN! RUN!" : "A TEAMMATE WAS UNFROZEN!";
        }

        public void OnRunnerCaught(TagParticipant chaser)
        {
            if (state != GameState.Playing) return;
            if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.IsOnlineMatch)
            {
                if (chaser.IsPlayer && NetworkPlayerSync.LocalInstance != null)
                    NetworkPlayerSync.LocalInstance.RequestCatchServerRpc();
                return;
            }
            EndRound(true);
        }

        public void OnOnlineCatchConfirmed(float serverTimeLeft, int serverCoins)
        {
            if (state != GameState.Playing) return;
            timeRemaining = serverTimeLeft;
            currentRoundCoins = serverCoins;
            EndRound(true);
        }

        public void NotifyTrapTriggered(TagParticipant victim)
        {
            trapAlertTimer = 2.5f;
            statusBannerText = victim.IsPlayer ? "SNARED! You stepped on a trap!" : "RUNNER SNARED by your trap!";
            if (TagAudio.Instance != null) TagAudio.Instance.PlayTrap();
        }

        private void EndRound(bool wasCaught)
        {
            Time.timeScale = 1f;
            if (playerFps != null) playerFps.SetControlsEnabled(false);
            if (TagAudio.Instance != null) TagAudio.Instance.UpdateHeartbeat(false, 0f);
            if (PokiBridge.Instance != null) PokiBridge.Instance.GameplayStop();
            CleanupTraps();

            float elapsed = HasTimeLimit
                ? Mathf.Clamp((activeRoundDuration > 0f ? activeRoundDuration : roundDurationSeconds) - timeRemaining, 0f, activeRoundDuration > 0f ? activeRoundDuration : roundDurationSeconds)
                : elapsedRoundTime;
            int runnerScore = Mathf.RoundToInt(elapsed * pointsPerSecondSurvived) + (wasCaught ? 0 : fullSurvivalBonus) + currentRoundCoins * 100 + roundRescues * 200;
            int chaserScore = (wasCaught ? chaserBaseCatchPoints + Mathf.RoundToInt(timeRemaining * chaserPointsPerSecondLeft) : 0) + roundFreezes * 250;

            PlayerRole pRole = playerParticipant.CurrentRole;
            RoundResult result = new RoundResult
            {
                roundNumber = currentRound,
                playerRole = pRole,
                wasCaught = wasCaught,
                durationSeconds = elapsed,
                coinsCollected = currentRoundCoins,
                runnerScore = runnerScore,
                chaserScore = chaserScore,
                playerPointsEarned = pRole == PlayerRole.Runner ? runnerScore : chaserScore,
                botPointsEarned = pRole == PlayerRole.Runner ? chaserScore : runnerScore
            };
            roundResults.Add(result);

            if (pRole == PlayerRole.Runner && runnerScore > BestRunnerScore) PlayerPrefs.SetInt("Tag_BestRunnerScore", runnerScore);
            if (pRole == PlayerRole.Chaser && wasCaught && (FastestCatchTime <= 0f || elapsed < FastestCatchTime)) PlayerPrefs.SetFloat("Tag_FastestCatch", elapsed);

            if (currentRound == 1)
            {
                onlineMenuOpen = false;
                state = GameState.RoundOver;
                if (uiManager != null) uiManager.ShowRoundOver(result);
            }
            else
            {
                PlayerPrefs.SetInt("Tag_Matches", TotalMatches + 1);
                if (TotalPlayerScore > TotalBotScore) PlayerPrefs.SetInt("Tag_Wins", TotalWins + 1);
                if (TotalPlayerScore > BestScore) PlayerPrefs.SetInt("Tag_BestScore", TotalPlayerScore);
                if (MapManager.Instance != null) GameSettings.RecordMapScore(MapManager.Instance.CurrentMap, TotalPlayerScore);
                PlayerPrefs.Save();

                state = GameState.GameOver;
                if (uiManager != null) uiManager.ShowGameOver(roundResults, TotalPlayerScore, TotalBotScore);
            }
        }

        private void CleanupTraps()
        {
            FloorTrap[] traps = FindObjectsByType<FloorTrap>();
            for (int i = 0; i < traps.Length; i++)
            {
                if (traps[i] != null) Destroy(traps[i].gameObject);
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
