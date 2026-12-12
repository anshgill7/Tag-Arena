using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TagGame
{
    public class NetworkPlayerSync : NetworkBehaviour
    {
        public static NetworkPlayerSync LocalInstance { get; private set; }
        public static NetworkPlayerSync RemoteInstance { get; private set; }
        public static NetworkPlayerSync HostInstance { get; private set; }

        public static readonly List<NetworkPlayerSync> AllPlayers = new List<NetworkPlayerSync>();

        // Per-player transform & animation sync (Owner writes)
        private readonly NetworkVariable<Vector3> netPos = new NetworkVariable<Vector3>(
            Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<float> netYaw = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<float> netSpeed = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<bool> netGrounded = new NetworkVariable<bool>(
            true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Per-player server-authoritative lobby & match state (Server writes)
        private readonly NetworkVariable<bool> netIsReady = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netAssignedRole = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<FixedString32Bytes> netDisplayName = new NetworkVariable<FixedString32Bytes>(
            new FixedString32Bytes("Player"), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Host-authoritative room configuration (used on HostInstance, Server writes)
        private readonly NetworkVariable<int> netLobbyMode = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netLobbyMap = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netLobbyTimeLimit = new NetworkVariable<int>(
            120, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netTargetChasers = new NetworkVariable<int>(
            1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netTargetRunners = new NetworkVariable<int>(
            1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<bool> netMatchInProgress = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<FixedString32Bytes> netJoinCode = new NetworkVariable<FixedString32Bytes>(
            new FixedString32Bytes(""), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Legacy compatibility properties for existing UIManager references
        public bool HostReady => HostInstance != null && HostInstance.IsReady;
        public bool ClientReady => RemoteInstance != null && RemoteInstance.IsReady;
        public float ReadyTimeRemaining => 0f;

        // Public read-only accessors
        public bool IsReady => netIsReady.Value;
        public PlayerRole AssignedRole => (PlayerRole)netAssignedRole.Value;
        public string DisplayName => netDisplayName.Value.ToString();
        public GameMode LobbyMode => (GameMode)netLobbyMode.Value;
        public ArenaMap LobbyMap => (ArenaMap)netLobbyMap.Value;
        public int LobbyTimeLimitSeconds => netLobbyTimeLimit.Value;
        public int TargetChasers => netTargetChasers.Value;
        public int TargetRunners => netTargetRunners.Value;
        public int TargetTotalPlayers => Mathf.Max(2, netTargetChasers.Value + netTargetRunners.Value);
        public bool MatchInProgress => netMatchInProgress.Value;
        public string SyncedJoinCode => netJoinCode.Value.ToString();
        public TagParticipant BoundAvatar { get; private set; }

        private Transform localPlayerTransform;
        private CharacterController localCc;
        private Transform remoteAvatarTransform;
        private Animator remoteAnimator;
        private Vector3 lastSentPos;

        private int serverCurrentRound = 1;
        private bool serverRound1HostIsRunner = true;

        public override void OnNetworkSpawn()
        {
            if (!AllPlayers.Contains(this)) AllPlayers.Add(this);

            if (OwnerClientId == NetworkManager.ServerClientId)
            {
                HostInstance = this;
            }

            if (IsServer)
            {
                int slotIndex = AllPlayers.Count;
                string label = OwnerClientId == NetworkManager.ServerClientId ? "Host (P1)" : $"Player {slotIndex}";
                netDisplayName.Value = new FixedString32Bytes(label);
                netIsReady.Value = false;

                if (OwnerClientId == NetworkManager.ServerClientId && NetworkMatchManager.Instance != null)
                {
                    NetworkMatchManager nm = NetworkMatchManager.Instance;
                    netLobbyMode.Value = (int)nm.ConfiguredMode;
                    netLobbyMap.Value = (int)nm.ConfiguredMap;
                    netLobbyTimeLimit.Value = nm.ConfiguredTimeLimitSeconds;
                    netTargetChasers.Value = nm.ConfiguredChasers;
                    netTargetRunners.Value = nm.ConfiguredRunners;
                    netMatchInProgress.Value = false;
                    netJoinCode.Value = new FixedString32Bytes(nm.CurrentJoinCode ?? "");
                }
            }

            if (IsOwner)
            {
                LocalInstance = this;
                if (GameManager.Instance != null && GameManager.Instance.PlayerParticipant != null)
                {
                    localPlayerTransform = GameManager.Instance.PlayerParticipant.transform;
                    localCc = localPlayerTransform.GetComponent<CharacterController>();
                    BoundAvatar = GameManager.Instance.PlayerParticipant;
                }
            }
            else
            {
                if (RemoteInstance == null) RemoteInstance = this;
                if (GameManager.Instance != null)
                {
                    BoundAvatar = GameManager.Instance.AcquireRemoteAvatar(OwnerClientId);
                    if (BoundAvatar != null)
                    {
                        remoteAvatarTransform = BoundAvatar.transform;
                        TagBotAI ai = remoteAvatarTransform.GetComponent<TagBotAI>();
                        if (ai != null) ai.enabled = false;
                        remoteAnimator = remoteAvatarTransform.GetComponentInChildren<Animator>();
                        if (remoteAnimator != null) remoteAnimator.applyRootMotion = false;
                    }
                }
            }

            if (NetworkMatchManager.Instance != null)
            {
                NetworkMatchManager.Instance.NotifyLobbyStateChanged();
            }
        }

        public override void OnNetworkDespawn()
        {
            AllPlayers.Remove(this);
            if (IsOwner && LocalInstance == this) LocalInstance = null;
            if (!IsOwner && RemoteInstance == this)
            {
                RemoteInstance = null;
                for (int i = 0; i < AllPlayers.Count; i++)
                {
                    if (!AllPlayers[i].IsOwner) { RemoteInstance = AllPlayers[i]; break; }
                }
            }
            if (HostInstance == this) HostInstance = null;

            if (!IsOwner && GameManager.Instance != null)
            {
                GameManager.Instance.ReleaseRemoteAvatar(OwnerClientId);
            }
            BoundAvatar = null;

            if (NetworkMatchManager.Instance != null)
            {
                NetworkMatchManager.Instance.NotifyLobbyStateChanged();
            }
        }

        private void Update()
        {
            if (!IsSpawned) return;

            if (IsOwner && localPlayerTransform != null)
            {
                netPos.Value = localPlayerTransform.position;
                netYaw.Value = localPlayerTransform.eulerAngles.y;
                float spd = Vector3.Distance(localPlayerTransform.position, lastSentPos) / Mathf.Max(0.001f, Time.deltaTime);
                lastSentPos = localPlayerTransform.position;
                netSpeed.Value = spd;
                netGrounded.Value = localCc == null || localCc.isGrounded;
            }
            else if (!IsOwner && remoteAvatarTransform != null)
            {
                if (Vector3.Distance(remoteAvatarTransform.position, netPos.Value) > 6f)
                    remoteAvatarTransform.position = netPos.Value;
                else
                    remoteAvatarTransform.position = Vector3.Lerp(remoteAvatarTransform.position, netPos.Value, 18f * Time.deltaTime);

                remoteAvatarTransform.rotation = Quaternion.Slerp(remoteAvatarTransform.rotation, Quaternion.Euler(0f, netYaw.Value, 0f), 18f * Time.deltaTime);
                if (remoteAnimator != null)
                {
                    remoteAnimator.SetFloat("Speed", netSpeed.Value);
                    remoteAnimator.SetBool("IsGrounded", netGrounded.Value);
                }
            }
        }

        // --- Server-Authoritative Lobby Controls ---

        public void ServerSyncJoinCode(string code)
        {
            if (!IsServer) return;
            netJoinCode.Value = new FixedString32Bytes(code ?? "");
        }

        public void ServerUpdateLobbyConfig(GameMode mode, ArenaMap map, int timeLimitSeconds, int chasers, int runners)
        {
            if (!IsServer || netMatchInProgress.Value) return;

            if (mode == GameMode.Classic1v1)
            {
                if (map == ArenaMap.MegaCompound) map = ArenaMap.NeonArena;
                chasers = 1;
                runners = 1;
            }
            else
            {
                int joined = AllPlayers.Count;
                chasers = Mathf.Clamp(chasers, 1, 10);
                runners = Mathf.Clamp(runners, 2, 12 - chasers);
                while (chasers + runners < joined && chasers + runners < 12)
                {
                    runners++;
                }
            }

            netLobbyMode.Value = (int)mode;
            netLobbyMap.Value = (int)map;
            netLobbyTimeLimit.Value = mode == GameMode.FreezeTag ? 0 : Mathf.Clamp(timeLimitSeconds, 60, 600);
            netTargetChasers.Value = chasers;
            netTargetRunners.Value = runners;

            // Reset ready states whenever settings change
            for (int i = 0; i < AllPlayers.Count; i++)
            {
                AllPlayers[i].netIsReady.Value = false;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void ToggleMyReadyServerRpc(RpcParams rpcParams = default)
        {
            if (HostInstance == null || HostInstance.netMatchInProgress.Value) return;
            if (HostInstance.LobbyMode != GameMode.Classic1v1) return;
            if (AllPlayers.Count < 2) return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            for (int i = 0; i < AllPlayers.Count; i++)
            {
                if (AllPlayers[i].OwnerClientId == senderId)
                {
                    AllPlayers[i].netIsReady.Value = !AllPlayers[i].netIsReady.Value;
                    break;
                }
            }

            // Server checks if both players are ready
            if (AllPlayers.Count == 2 && AllPlayers[0].netIsReady.Value && AllPlayers[1].netIsReady.Value)
            {
                HostInstance.ServerAssignRolesAndStartMatch();
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void SetReadyServerRpc(bool isHost)
        {
            // Legacy entry point routed through authoritative ready logic
            if (HostInstance == null || HostInstance.netMatchInProgress.Value) return;
            for (int i = 0; i < AllPlayers.Count; i++)
            {
                bool playerIsHost = AllPlayers[i].OwnerClientId == NetworkManager.ServerClientId;
                if (playerIsHost == isHost)
                {
                    AllPlayers[i].netIsReady.Value = true;
                    break;
                }
            }
            if (HostInstance.LobbyMode == GameMode.Classic1v1 && AllPlayers.Count == 2
                && AllPlayers[0].netIsReady.Value && AllPlayers[1].netIsReady.Value)
            {
                HostInstance.ServerAssignRolesAndStartMatch();
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestHostStartFreezeMatchServerRpc(RpcParams rpcParams = default)
        {
            if (HostInstance == null || HostInstance.netMatchInProgress.Value) return;
            // Only the host may start a Tag Freeze match
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId) return;
            if (HostInstance.LobbyMode != GameMode.FreezeTag) return;

            int required = HostInstance.TargetTotalPlayers;
            if (AllPlayers.Count != required) return;

            HostInstance.ServerAssignRolesAndStartMatch();
        }

        public void ServerAssignRolesAndStartMatch()
        {
            if (!IsServer || netMatchInProgress.Value) return;

            GameMode mode = LobbyMode;
            int total = AllPlayers.Count;
            int chaserCount = mode == GameMode.Classic1v1 ? 1 : TargetChasers;
            int runnerCount = mode == GameMode.Classic1v1 ? 1 : TargetRunners;

            if (mode == GameMode.Classic1v1 && total != 2) return;
            if (mode == GameMode.FreezeTag && total != (chaserCount + runnerCount)) return;

            // Build server-authoritative role pool and Fisher-Yates shuffle
            List<PlayerRole> rolePool = new List<PlayerRole>(total);
            for (int i = 0; i < chaserCount; i++) rolePool.Add(PlayerRole.Chaser);
            for (int i = 0; i < runnerCount; i++) rolePool.Add(PlayerRole.Runner);

            for (int i = rolePool.Count - 1; i > 0; i--)
            {
                int swapIdx = Random.Range(0, i + 1);
                PlayerRole tmp = rolePool[i];
                rolePool[i] = rolePool[swapIdx];
                rolePool[swapIdx] = tmp;
            }

            ulong[] clientIds = new ulong[total];
            int[] assignedRoles = new int[total];
            for (int i = 0; i < total; i++)
            {
                AllPlayers[i].netAssignedRole.Value = (int)rolePool[i];
                AllPlayers[i].netIsReady.Value = false;
                clientIds[i] = AllPlayers[i].OwnerClientId;
                assignedRoles[i] = (int)rolePool[i];

                if (AllPlayers[i].OwnerClientId == NetworkManager.ServerClientId)
                {
                    serverRound1HostIsRunner = (rolePool[i] == PlayerRole.Runner);
                }
            }

            serverCurrentRound = 1;
            netMatchInProgress.Value = true;
            if (NetworkMatchManager.Instance != null)
            {
                NetworkMatchManager.Instance.SetMatchInProgressServer(true);
            }

            StartOnlineLobbyMatchClientRpc(
                (int)mode,
                netLobbyMap.Value,
                netLobbyTimeLimit.Value,
                1,
                clientIds,
                assignedRoles);
        }

        [ClientRpc]
        private void StartOnlineLobbyMatchClientRpc(int modeInt, int mapIndex, int timeLimitSeconds, int roundNum, ulong[] clientIds, int[] roles)
        {
            if (MapManager.Instance != null) MapManager.Instance.SelectMap((ArenaMap)mapIndex);
            if (GameManager.Instance == null) return;

            GameMode mode = (GameMode)modeInt;
            GameManager.Instance.SetMode(mode);

            ulong localClientId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;
            PlayerRole localRole = PlayerRole.Runner;
            Dictionary<ulong, PlayerRole> roleMap = new Dictionary<ulong, PlayerRole>();
            for (int i = 0; i < clientIds.Length && i < roles.Length; i++)
            {
                PlayerRole r = (PlayerRole)roles[i];
                roleMap[clientIds[i]] = r;
                if (clientIds[i] == localClientId) localRole = r;
            }

            GameManager.Instance.StartOnlineLobbyRound(roundNum, localRole, timeLimitSeconds, roleMap);
        }

        // --- Legacy / Match-Play RPCs ---

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void StartOnlineMatchServerRpc(bool hostStartsAsRunner, int mapIndex)
        {
            if (HostInstance == null) return;
            HostInstance.netLobbyMap.Value = mapIndex;
            HostInstance.netMatchInProgress.Value = false;
            HostInstance.ServerAssignRolesAndStartMatch();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestNextRoundServerRpc()
        {
            if (serverCurrentRound != 1 || HostInstance == null) return;
            serverCurrentRound = 2;

            int total = AllPlayers.Count;
            ulong[] clientIds = new ulong[total];
            int[] roles = new int[total];
            for (int i = 0; i < total; i++)
            {
                PlayerRole swapped = AllPlayers[i].AssignedRole == PlayerRole.Runner ? PlayerRole.Chaser : PlayerRole.Runner;
                AllPlayers[i].netAssignedRole.Value = (int)swapped;
                clientIds[i] = AllPlayers[i].OwnerClientId;
                roles[i] = (int)swapped;
            }

            StartOnlineLobbyMatchClientRpc(
                HostInstance.netLobbyMode.Value,
                HostInstance.netLobbyMap.Value,
                HostInstance.netLobbyTimeLimit.Value,
                2,
                clientIds,
                roles);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCatchServerRpc()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;
            if (LocalInstance != null && RemoteInstance != null)
            {
                float dist = Vector3.Distance(LocalInstance.netPos.Value, RemoteInstance.netPos.Value);
                if (dist > GameManager.Instance.CustomCatchDistance + 1.5f) return;
            }
            ConfirmCatchClientRpc(GameManager.Instance.TimeRemaining, GameManager.Instance.CurrentRoundCoins);
        }

        [ClientRpc]
        private void ConfirmCatchClientRpc(float serverTimeLeft, int serverCoins)
        {
            if (GameManager.Instance != null) GameManager.Instance.OnOnlineCatchConfirmed(serverTimeLeft, serverCoins);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void ReportCoinServerRpc()
        {
            SyncCoinClientRpc();
        }

        [ClientRpc]
        private void SyncCoinClientRpc()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnOnlineCoinSynced();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void PlaceTrapServerRpc(Vector3 dropPos, bool placerIsHost)
        {
            SpawnTrapClientRpc(dropPos, placerIsHost);
        }

        [ClientRpc]
        private void SpawnTrapClientRpc(Vector3 dropPos, bool placerIsHost)
        {
            if (GameManager.Instance == null) return;
            bool iAmHost = NetworkManager.Singleton.IsServer;
            TagParticipant owner = (iAmHost == placerIsHost) ? GameManager.Instance.PlayerParticipant : GameManager.Instance.BotParticipant;
            if (owner != null) owner.SpawnTrapAt(dropPos);
        }

        [ClientRpc]
        public void NotifyHostClosedLobbyClientRpc()
        {
            if (IsServer) return;
            if (NetworkMatchManager.Instance != null)
            {
                NetworkMatchManager.Instance.HandleHostClosedLobbyOnClient();
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestPauseAfterRoundServerRpc()
        {
            // Online matches never pause mid-round or after rounds.
        }
    }
}
