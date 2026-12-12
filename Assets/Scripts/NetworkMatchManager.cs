using System;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace TagGame
{
    public class NetworkMatchManager : MonoBehaviour
    {
        public static NetworkMatchManager Instance { get; private set; }

        public bool IsOnlineMatch { get; private set; }
        public bool IsInLobby { get; private set; }
        public bool IsMatchInProgress { get; private set; }
        public bool IsConnecting { get; private set; }
        public string StatusMessage { get; private set; } = "";
        public string LastErrorMessage { get; private set; } = "";
        public string CurrentJoinCode { get; private set; } = "";

        // Host's configured room parameters (authoritative on server)
        public GameMode ConfiguredMode { get; private set; } = GameMode.Classic1v1;
        public ArenaMap ConfiguredMap { get; private set; } = ArenaMap.NeonArena;
        public int ConfiguredTimeLimitSeconds { get; private set; } = 120;
        public int ConfiguredChasers { get; private set; } = 1;
        public int ConfiguredRunners { get; private set; } = 1;

        public event Action OnLobbyEntered;
        public event Action<string> OnLobbyError;
        public event Action OnLobbyStateChanged;
        public event Action<string> OnRoomClosedByHost;

        private bool servicesReady;
        private bool callbacksBound;
        private bool localDisconnecting;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            EnsureCallbacks();
        }

        private void EnsureCallbacks()
        {
            if (callbacksBound || NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
            NetworkManager.Singleton.ConnectionApprovalCallback = ApprovalCheck;
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            callbacksBound = true;
        }

        private void OnDestroy()
        {
            if (callbacksBound && NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.ConnectionApprovalCallback = null;
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            }
        }

        public int GetAuthoritativeMaxPlayers()
        {
            if (NetworkPlayerSync.HostInstance != null)
            {
                return NetworkPlayerSync.HostInstance.LobbyMode == GameMode.Classic1v1
                    ? 2
                    : Mathf.Clamp(NetworkPlayerSync.HostInstance.TargetTotalPlayers, 3, 12);
            }
            return ConfiguredMode == GameMode.Classic1v1
                ? 2
                : Mathf.Clamp(ConfiguredChasers + ConfiguredRunners, 3, 12);
        }

        public void SetMatchInProgressServer(bool inProgress)
        {
            IsMatchInProgress = inProgress;
            if (inProgress) IsInLobby = false;
            NotifyLobbyStateChanged();
        }

        public void NotifyLobbyStateChanged()
        {
            if (!IsOnlineMatch) return;
            if (NetworkPlayerSync.HostInstance != null && !string.IsNullOrEmpty(NetworkPlayerSync.HostInstance.SyncedJoinCode))
            {
                CurrentJoinCode = NetworkPlayerSync.HostInstance.SyncedJoinCode;
            }
            OnLobbyStateChanged?.Invoke();
        }

        public void UpdateHostLobbyConfig(GameMode mode, ArenaMap map, int timeLimitSeconds, int chasers, int runners)
        {
            if (mode == GameMode.Classic1v1)
            {
                if (map == ArenaMap.MegaCompound) map = ArenaMap.NeonArena;
                chasers = 1;
                runners = 1;
            }
            else
            {
                chasers = Mathf.Clamp(chasers, 1, 10);
                runners = Mathf.Clamp(runners, 2, 12 - chasers);
            }

            ConfiguredMode = mode;
            ConfiguredMap = map;
            ConfiguredTimeLimitSeconds = mode == GameMode.FreezeTag ? 0 : Mathf.Clamp(timeLimitSeconds, 60, 600);
            ConfiguredChasers = chasers;
            ConfiguredRunners = runners;

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && NetworkPlayerSync.HostInstance != null)
            {
                NetworkPlayerSync.HostInstance.ServerUpdateLobbyConfig(mode, map, timeLimitSeconds, chasers, runners);
                NotifyLobbyStateChanged();
            }
        }

        // --- Stage 3 Lobby Host & Join API ---

        public async void HostLobby(GameMode mode, ArenaMap map, int timeLimitSeconds, int chasers, int runners)
        {
            Disconnect();
            EnsureCallbacks();
            UpdateHostLobbyConfig(mode, map, timeLimitSeconds, chasers, runners);

            IsConnecting = true;
            IsMatchInProgress = false;
            LastErrorMessage = "";
            StatusMessage = "Creating online room...";
            CurrentJoinCode = "";

            try
            {
                await EnsureServicesAsync();
                int maxConnections = (mode == GameMode.Classic1v1) ? 1 : 11;
                Allocation alloc = await RelayService.Instance.CreateAllocationAsync(maxConnections);
                CurrentJoinCode = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);

                UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                string proto = GetProtocol();
#if UNITY_WEBGL
                transport.UseWebSockets = true;
#endif
                RelayServerData relayData = BuildRelayData(
                    alloc.ServerEndpoints, alloc.AllocationIdBytes, alloc.ConnectionData, alloc.ConnectionData, alloc.Key, proto);
                transport.SetRelayServerData(relayData);

                NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
                IsOnlineMatch = true;
                IsInLobby = true;
                IsConnecting = false;

                if (!NetworkManager.Singleton.StartHost())
                {
                    FailLobby("Could not start host session. Please try again.");
                    return;
                }

                if (NetworkPlayerSync.HostInstance != null)
                {
                    NetworkPlayerSync.HostInstance.ServerSyncJoinCode(CurrentJoinCode);
                }

                StatusMessage = $"Room created! Code: {CurrentJoinCode}";
                OnLobbyEntered?.Invoke();
                NotifyLobbyStateChanged();
            }
            catch (Exception e)
            {
                FailLobby(FormatRelayError(e, isHost: true));
            }
        }

        public void HostLanLobby(GameMode mode, ArenaMap map, int timeLimitSeconds, int chasers, int runners)
        {
            Disconnect();
            EnsureCallbacks();
            UpdateHostLobbyConfig(mode, map, timeLimitSeconds, chasers, runners);

            IsConnecting = false;
            IsMatchInProgress = false;
            LastErrorMessage = "";
            CurrentJoinCode = "127.0.0.1";

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetConnectionData("0.0.0.0", 7777);
            NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;

            IsOnlineMatch = true;
            IsInLobby = true;
            if (!NetworkManager.Singleton.StartHost())
            {
                FailLobby("Could not start local LAN host on port 7777.");
                return;
            }

            if (NetworkPlayerSync.HostInstance != null)
            {
                NetworkPlayerSync.HostInstance.ServerSyncJoinCode(CurrentJoinCode);
            }

            StatusMessage = "LAN Room created (127.0.0.1:7777)";
            OnLobbyEntered?.Invoke();
            NotifyLobbyStateChanged();
        }

        public async void JoinLobby(string rawCode)
        {
            Disconnect();
            EnsureCallbacks();

            string code = string.IsNullOrWhiteSpace(rawCode) ? "" : rawCode.Trim();
            if (string.IsNullOrEmpty(code))
            {
                FailLobby("Invalid room code. Please enter a room code.");
                return;
            }

            // Allow direct local IP join for LAN testing (e.g. 127.0.0.1 or 192.168.x.x)
            if (IsLocalIpInput(code))
            {
                JoinLanLobby(code);
                return;
            }

            string upperCode = code.ToUpperInvariant();
            if (upperCode.Length < 4 || upperCode.Length > 12)
            {
                FailLobby("Invalid room code. Check the code and try again.");
                return;
            }

            IsConnecting = true;
            IsMatchInProgress = false;
            LastErrorMessage = "";
            StatusMessage = "Joining room...";
            CurrentJoinCode = upperCode;

            try
            {
                await EnsureServicesAsync();
                JoinAllocation joinAlloc = await RelayService.Instance.JoinAllocationAsync(upperCode);

                UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                string proto = GetProtocol();
#if UNITY_WEBGL
                transport.UseWebSockets = true;
#endif
                RelayServerData relayData = BuildRelayData(
                    joinAlloc.ServerEndpoints, joinAlloc.AllocationIdBytes, joinAlloc.ConnectionData, joinAlloc.HostConnectionData, joinAlloc.Key, proto);
                transport.SetRelayServerData(relayData);

                NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
                IsOnlineMatch = true;
                IsInLobby = true;

                if (!NetworkManager.Singleton.StartClient())
                {
                    FailLobby("Could not connect to room. Please try again.");
                    return;
                }
            }
            catch (Exception e)
            {
                FailLobby(FormatRelayError(e, isHost: false));
            }
        }

        public void JoinLanLobby(string ip)
        {
            string addr = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
            IsConnecting = true;
            IsMatchInProgress = false;
            LastErrorMessage = "";
            CurrentJoinCode = addr;
            StatusMessage = $"Connecting to {addr}:7777...";

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetConnectionData(addr, 7777);
            NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;

            IsOnlineMatch = true;
            IsInLobby = true;
            if (!NetworkManager.Singleton.StartClient())
            {
                FailLobby($"Could not connect to {addr}:7777.");
            }
        }

        // Legacy compatibility methods
        public void HostOnline(bool startAsRunner) => HostLobby(GameMode.Classic1v1, ConfiguredMap, 120, 1, 1);
        public void JoinOnline(string joinCode) => JoinLobby(joinCode);
        public void HostLan(bool startAsRunner) => HostLanLobby(GameMode.Classic1v1, ConfiguredMap, 120, 1, 1);
        public void JoinLan(string ip) => JoinLanLobby(ip);

        public void CloseLobbyAsHost()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && IsInLobby)
            {
                if (NetworkPlayerSync.HostInstance != null && NetworkPlayerSync.HostInstance.IsSpawned)
                {
                    NetworkPlayerSync.HostInstance.NotifyHostClosedLobbyClientRpc();
                }
            }
            Disconnect();
        }

        public void HandleHostClosedLobbyOnClient()
        {
            if (localDisconnecting) return;
            string notice = "The host has left the lobby and closed the room.";
            Disconnect();
            LastErrorMessage = notice;
            StatusMessage = notice;
            OnRoomClosedByHost?.Invoke(notice);
        }

        public void Disconnect()
        {
            localDisconnecting = true;
            IsOnlineMatch = false;
            IsInLobby = false;
            IsMatchInProgress = false;
            IsConnecting = false;
            CurrentJoinCode = "";
            StatusMessage = "";
            if (NetworkManager.Singleton != null && (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsServer))
            {
                NetworkManager.Singleton.Shutdown();
            }
            localDisconnecting = false;
        }

        private void FailLobby(string errorMessage)
        {
            Disconnect();
            LastErrorMessage = errorMessage;
            StatusMessage = errorMessage;
            OnLobbyError?.Invoke(errorMessage);
        }

        private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            // Host's own local client is always approved
            if (request.ClientNetworkId == NetworkManager.ServerClientId)
            {
                response.Approved = true;
                response.CreatePlayerObject = true;
                return;
            }

            if (IsMatchInProgress || (NetworkPlayerSync.HostInstance != null && NetworkPlayerSync.HostInstance.MatchInProgress))
            {
                response.Approved = false;
                response.CreatePlayerObject = false;
                response.Reason = "MATCH_IN_PROGRESS";
                return;
            }

            int maxPlayers = GetAuthoritativeMaxPlayers();
            int currentCount = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsIds.Count : 0;
            if (currentCount >= maxPlayers)
            {
                response.Approved = false;
                response.CreatePlayerObject = false;
                response.Reason = "ROOM_FULL";
                return;
            }

            response.Approved = true;
            response.CreatePlayerObject = true;
        }

        private void OnClientConnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null) return;

            if (NetworkManager.Singleton.IsServer)
            {
                // Host updates lobby state when a player joins
                NotifyLobbyStateChanged();
            }
            else if (clientId == NetworkManager.Singleton.LocalClientId)
            {
                // Local client successfully joined the lobby
                IsConnecting = false;
                IsInLobby = true;
                StatusMessage = "Connected to lobby!";
                OnLobbyEntered?.Invoke();
                NotifyLobbyStateChanged();
            }
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (localDisconnecting || !IsOnlineMatch) return;

            bool isServer = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
            string reason = NetworkManager.Singleton != null ? NetworkManager.Singleton.DisconnectReason : "";

            // Client was rejected or disconnected while connecting / in lobby
            if (!isServer && (IsConnecting || IsInLobby))
            {
                if (!IsConnecting && IsInLobby && string.IsNullOrEmpty(reason))
                {
                    HandleHostClosedLobbyOnClient();
                    return;
                }

                string err;
                if (reason == "ROOM_FULL")
                    err = "Cannot join: this room is full.";
                else if (reason == "MATCH_IN_PROGRESS")
                    err = "Cannot join: a match is already in progress.";
                else if (IsConnecting)
                    err = "Could not join room. Check the room code or host availability.";
                else
                    err = "Disconnected from lobby (host closed the room).";

                FailLobby(err);
                return;
            }

            // Host sees a client leave while in lobby: keep room open and refresh roster
            if (isServer && IsInLobby && !IsMatchInProgress)
            {
                NotifyLobbyStateChanged();
                return;
            }

            // Mid-match disconnect handling (Stage 4: 2-player match forfeit)
            if (GameManager.Instance != null)
            {
                GameState s = GameManager.Instance.State;
                if (s == GameState.Home || s == GameState.GameOver) return;

                if (GameManager.Instance.CurrentMode == GameMode.Classic1v1)
                {
                    StatusMessage = "Opponent forfeited!";
                    Disconnect();
                    GameManager.Instance.OnOpponentForfeited();
                }
            }
        }

        private bool IsLocalIpInput(string input)
        {
            if (input.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return true;
            return input.Contains(".");
        }

        private string FormatRelayError(Exception e, bool isHost)
        {
            string msg = e != null ? e.Message : "";
            string lower = msg.ToLowerInvariant();

            if (!isHost)
            {
                if (lower.Contains("not found") || lower.Contains("invalid") || lower.Contains("404") || lower.Contains("400") || lower.Contains("code"))
                    return "Invalid room code. Check the code and try again.";
                if (lower.Contains("full") || lower.Contains("max") || lower.Contains("capacity") || lower.Contains("409"))
                    return "Cannot join: this room is full.";
            }

            if (lower.Contains("project") || lower.Contains("auth") || lower.Contains("401") || lower.Contains("403"))
            {
                return "Unity Relay not configured (link Unity Project ID in Project Settings, or use Local LAN).";
            }

            return (isHost ? "Failed to create room: " : "Failed to join room: ") + msg;
        }

        private async System.Threading.Tasks.Task EnsureServicesAsync()
        {
            if (servicesReady) return;
            await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            servicesReady = true;
        }

        private RelayServerData BuildRelayData(List<RelayServerEndpoint> endpoints, byte[] allocId, byte[] connData, byte[] hostConnData, byte[] key, string proto)
        {
            RelayServerEndpoint chosen = endpoints[0];
            for (int i = 0; i < endpoints.Count; i++)
            {
                if (endpoints[i].ConnectionType == proto)
                {
                    chosen = endpoints[i];
                    break;
                }
            }
            return new RelayServerData(chosen.Host, (ushort)chosen.Port, allocId, connData, hostConnData, key, chosen.Secure, chosen.ConnectionType == "wss");
        }

        private string GetProtocol()
        {
#if UNITY_WEBGL
            return "wss";
#else
            return "dtls";
#endif
        }
    }
}
