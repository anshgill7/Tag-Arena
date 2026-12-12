using TagGame.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TagGame
{
    public class TagParticipant : MonoBehaviour
    {
        [SerializeField] private bool isPlayer = true;
        [SerializeField] private float catchRange = 1.8f;
        [SerializeField] private GameObject placedTrapPrefab;
        [SerializeField] private GameObject trackerBeacon;
        [SerializeField] private GameObject iceBlockVisual;
        [SerializeField] private TagParticipant opponent;

        private FirstPersonController fpsController;
        private TagBotAI botAI;
        private Renderer[] bodyRenderers;
        private Renderer roleHaloRenderer;
        private Material roleHaloMat;

        public bool IsPlayer => isPlayer;
        public PlayerRole CurrentRole { get; private set; }
        public AbilityType HeldAbility { get; private set; }
        public bool IsFrozen { get; private set; }
        public bool IsSlowed => SlowRemaining > 0f;
        public bool IsSpeedSurging => SpeedSurgeRemaining > 0f;
        public bool IsTrackerActive => TrackerRemaining > 0f;
        public float SpeedSurgeRemaining { get; private set; }
        public float TrackerRemaining { get; private set; }
        public float SlowRemaining { get; private set; }
        public float DashCooldown { get; private set; }
        public float SonarCooldown { get; private set; }
        public float UnfreezeProgress { get; private set; }
        public bool CanCatchOpponentNow { get; private set; }
        public TagParticipant CatchTarget { get; private set; }
        public TagParticipant RescueTarget { get; private set; }
        public float DistanceToOpponent { get; private set; }

        private float slowMultiplier = 1f;
        private float dashTimer;

        private void Awake()
        {
            fpsController = GetComponent<FirstPersonController>();
            botAI = GetComponent<TagBotAI>();
            bodyRenderers = GetComponentsInChildren<Renderer>(true);
        }

        public void SetCatchRange(float range)
        {
            catchRange = Mathf.Clamp(range, 1.0f, 5.0f);
        }

        public void SetTrackerBeaconVisible(bool visible)
        {
            if (trackerBeacon == null && visible)
            {
                trackerBeacon = new GameObject("TrackerBeacon");
                trackerBeacon.transform.SetParent(transform, false);
            }
            if (trackerBeacon != null)
            {
                if (visible)
                {
                    TrackerPulseVisual visual = trackerBeacon.GetComponent<TrackerPulseVisual>();
                    if (visual == null) visual = trackerBeacon.AddComponent<TrackerPulseVisual>();
                    visual.EnsureBuilt();
                }
                trackerBeacon.SetActive(visible);
            }
        }

        public void SetRole(PlayerRole role, Material roleMaterial = null)
        {
            CurrentRole = role;
            HeldAbility = AbilityType.None;
            IsFrozen = false;
            UnfreezeProgress = 0f;
            SpeedSurgeRemaining = 0f;
            SlowRemaining = 0f;
            TrackerRemaining = 0f;
            DashCooldown = 0f;
            SonarCooldown = 0f;
            dashTimer = 0f;
            slowMultiplier = 1f;
            CanCatchOpponentNow = false;
            CatchTarget = null;
            RescueTarget = null;
            if (iceBlockVisual != null) iceBlockVisual.SetActive(false);
            ApplySpeedMultiplier();

            if (!isPlayer && roleMaterial != null && bodyRenderers != null)
            {
                for (int i = 0; i < bodyRenderers.Length; i++)
                {
                    Renderer r = bodyRenderers[i];
                    if (r == null || r.gameObject == iceBlockVisual || r == roleHaloRenderer) continue;
                    if (trackerBeacon != null && r.transform.IsChildOf(trackerBeacon.transform)) continue;
                    r.sharedMaterial = roleMaterial;
                }
            }
            if (!isPlayer) UpdateRoleOverheadMarker(role);
            SetTrackerBeaconVisible(false);
            if (botAI != null) botAI.OnRoleAssigned(role);
        }

        private void UpdateRoleOverheadMarker(PlayerRole role)
        {
            if (roleHaloRenderer == null)
            {
                GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = "RoleOverheadMarker";
                Destroy(marker.GetComponent<Collider>());
                marker.transform.SetParent(transform, false);
                marker.transform.localPosition = new Vector3(0f, 2.25f, 0f);
                marker.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
                marker.transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
                roleHaloRenderer = marker.GetComponent<Renderer>();
                roleHaloRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                roleHaloRenderer.receiveShadows = false;

                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                roleHaloMat = new Material(sh);
                roleHaloRenderer.sharedMaterial = roleHaloMat;
            }

            if (roleHaloMat != null)
            {
                Color c = role == PlayerRole.Chaser
                    ? GameSettings.GetChaserColor()
                    : GameSettings.GetRunnerColor();
                if (roleHaloMat.HasProperty("_BaseColor")) roleHaloMat.SetColor("_BaseColor", c);
                if (roleHaloMat.HasProperty("_EmissionColor"))
                {
                    roleHaloMat.EnableKeyword("_EMISSION");
                    roleHaloMat.SetColor("_EmissionColor", c * 0.85f);
                }
            }
        }

        public void SetFrozen(bool frozen)
        {
            IsFrozen = frozen;
            UnfreezeProgress = 0f;
            if (iceBlockVisual != null) iceBlockVisual.SetActive(frozen);
            if (frozen) SetTrackerBeaconVisible(false);
            ApplySpeedMultiplier();
        }

        public void AddUnfreezeProgress(float amount)
        {
            if (!IsFrozen) return;
            UnfreezeProgress += amount;
            if (UnfreezeProgress >= 1f)
            {
                SetFrozen(false);
                if (TagAudio.Instance != null) TagAudio.Instance.PlayAbility();
                GameFeelDirector.Instance.OnRunnerUnfrozen(transform.position);
                if (GameManager.Instance != null) GameManager.Instance.OnRunnerUnfrozen(this);
            }
        }

        public void ResetPosition(Vector3 pos, Quaternion rot)
        {
            if (fpsController != null) fpsController.ResetState(pos, rot);
            else if (botAI != null) botAI.ResetState(pos, rot);
            else transform.SetPositionAndRotation(pos, rot);
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                CanCatchOpponentNow = false;
                return;
            }

            UpdateTimers();
            UpdateCatchCheck();

            if (IsFrozen)
            {
                UpdateAntiCampThaw();
                return;
            }

            if (isPlayer)
            {
                if (CurrentRole == PlayerRole.Chaser) HandlePlayerChaserInput();
                else HandlePlayerRunnerRescue();
            }
        }

        private void UpdateAntiCampThaw()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentMode != GameMode.FreezeTag) return;
            TagParticipant chaser = GameManager.Instance.ActiveChaser;
            if (chaser != null && Vector3.Distance(transform.position, chaser.transform.position) < 6f)
            {
                AddUnfreezeProgress(0.14f * Time.deltaTime);
            }
        }

        private void HandlePlayerRunnerRescue()
        {
            RescueTarget = null;
            if (GameManager.Instance == null || GameManager.Instance.CurrentMode != GameMode.FreezeTag) return;

            var all = GameManager.Instance.ActiveParticipants;
            float bestDist = 2.8f;
            for (int i = 0; i < all.Count; i++)
            {
                TagParticipant p = all[i];
                if (p == null || p == this || !p.IsFrozen || p.CurrentRole != PlayerRole.Runner) continue;
                float d = Vector3.Distance(transform.position, p.transform.position);
                if (d < bestDist) { bestDist = d; RescueTarget = p; }
            }

            if (RescueTarget != null && KeyBindings.IsPressed(GameAction.AbilityInteract))
            {
                RescueTarget.AddUnfreezeProgress(Time.deltaTime / 1.2f);
            }
        }

        private void UpdateTimers()
        {
            bool changed = false;
            if (SpeedSurgeRemaining > 0f)
            {
                SpeedSurgeRemaining = Mathf.Max(0f, SpeedSurgeRemaining - Time.deltaTime);
                changed = true;
            }
            if (dashTimer > 0f)
            {
                dashTimer = Mathf.Max(0f, dashTimer - Time.deltaTime);
                changed = true;
            }
            if (DashCooldown > 0f) DashCooldown = Mathf.Max(0f, DashCooldown - Time.deltaTime);
            if (SonarCooldown > 0f) SonarCooldown = Mathf.Max(0f, SonarCooldown - Time.deltaTime);

            if (SlowRemaining > 0f)
            {
                SlowRemaining = Mathf.Max(0f, SlowRemaining - Time.deltaTime);
                if (SlowRemaining <= 0f) slowMultiplier = 1f;
                changed = true;
            }
            if (TrackerRemaining > 0f)
            {
                TrackerRemaining = Mathf.Max(0f, TrackerRemaining - Time.deltaTime);
                if (TrackerRemaining <= 0f) SetAllRunnersBeacons(false);
            }
            if (changed) ApplySpeedMultiplier();
        }

        private void SetAllRunnersBeacons(bool visible)
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameMode.FreezeTag)
            {
                var all = GameManager.Instance.ActiveParticipants;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null && all[i].CurrentRole == PlayerRole.Runner)
                    {
                        bool show = visible && !all[i].IsFrozen;
                        all[i].SetTrackerBeaconVisible(show);
                    }
                }
            }
            else if (opponent != null)
            {
                opponent.SetTrackerBeaconVisible(visible);
            }
        }

        private void ApplySpeedMultiplier()
        {
            float mult = IsFrozen ? 0.01f : 1f;
            if (!IsFrozen)
            {
                if (SpeedSurgeRemaining > 0f) mult *= 1.45f;
                if (dashTimer > 0f) mult *= 1.70f;
                if (SlowRemaining > 0f) mult *= slowMultiplier;
            }

            if (fpsController != null) fpsController.SetSpeedMultiplier(mult);
            if (botAI != null) botAI.SetSpeedMultiplier(mult);
        }

        private void UpdateCatchCheck()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameMode.FreezeTag)
            {
                UpdateFreezeCatchCheck();
                return;
            }

            if (opponent == null && GameManager.Instance != null)
            {
                opponent = isPlayer ? GameManager.Instance.BotParticipant : GameManager.Instance.PlayerParticipant;
            }
            if (opponent == null) { CanCatchOpponentNow = false; CatchTarget = null; DistanceToOpponent = 999f; return; }

            CatchTarget = opponent;
            DistanceToOpponent = Vector3.Distance(transform.position, opponent.transform.position);
            CanCatchOpponentNow = (CurrentRole == PlayerRole.Chaser) && IsTargetInCatchSight(opponent);
        }

        private void UpdateFreezeCatchCheck()
        {
            var all = GameManager.Instance.ActiveParticipants;
            if (CurrentRole == PlayerRole.Runner)
            {
                TagParticipant chaser = GameManager.Instance.ActiveChaser;
                DistanceToOpponent = chaser != null ? Vector3.Distance(transform.position, chaser.transform.position) : 999f;
                CanCatchOpponentNow = false;
                CatchTarget = null;
                return;
            }

            TagParticipant closest = null;
            float bestDist = 999f;
            for (int i = 0; i < all.Count; i++)
            {
                TagParticipant p = all[i];
                if (p == null || p == this || p.CurrentRole != PlayerRole.Runner || p.IsFrozen) continue;
                float d = Vector3.Distance(transform.position, p.transform.position);
                if (d < bestDist) { bestDist = d; closest = p; }
            }

            CatchTarget = closest;
            DistanceToOpponent = bestDist;
            CanCatchOpponentNow = closest != null && IsTargetInCatchSight(closest);
        }

        private bool IsTargetInCatchSight(TagParticipant targetP)
        {
            Vector3 eye = transform.position + Vector3.up * 1.1f;
            Vector3 target = targetP.transform.position + Vector3.up * 1.0f;
            Vector3 toTarget = target - eye;
            float dist = toTarget.magnitude;

            Vector2 flat = new Vector2(toTarget.x, toTarget.z);
            float verticalGap = Mathf.Abs(toTarget.y);
            if (flat.magnitude > catchRange || verticalGap > catchRange + 0.8f) return false;
            if (dist < 0.6f) return true;

            Vector3 dir = toTarget / dist;
            Vector3 rayStart = eye + dir * 0.45f;
            float rayLen = Mathf.Max(0.1f, dist - 0.35f);
            if (Physics.Raycast(rayStart, dir, out RaycastHit hit, rayLen, ~0, QueryTriggerInteraction.Ignore))
            {
                TagParticipant hitP = hit.collider.GetComponentInParent<TagParticipant>();
                return (hitP == targetP || hitP == this);
            }
            return true;
        }

        private void HandlePlayerChaserInput()
        {
            Mouse mouse = Mouse.current;

            if (KeyBindings.WasPressedThisFrame(GameAction.TagCatch) && CanCatchOpponentNow)
            {
                AttemptCatch();
                return;
            }

            bool useAbility = KeyBindings.WasPressedThisFrame(GameAction.AbilityInteract) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (useAbility && HeldAbility != AbilityType.None)
            {
                ActivateHeldAbility();
            }

            // Freeze Tag built-in Chaser cooldown abilities
            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameMode.FreezeTag)
            {
                if (KeyBindings.WasPressedThisFrame(GameAction.FrostDash) && DashCooldown <= 0f) UseFrostDash();
                if (KeyBindings.WasPressedThisFrame(GameAction.GlobalSonar) && SonarCooldown <= 0f) UseGlobalSonar();
            }
        }

        public void UseFrostDash()
        {
            if (CurrentRole != PlayerRole.Chaser || DashCooldown > 0f) return;
            dashTimer = 1.8f;
            DashCooldown = 7f;
            ApplySpeedMultiplier();
            if (isPlayer && TagAudio.Instance != null) TagAudio.Instance.PlayAbility();
            GameFeelDirector.Instance.OnFrostDash(transform.position);
        }

        public void UseGlobalSonar()
        {
            if (CurrentRole != PlayerRole.Chaser || SonarCooldown > 0f) return;
            TrackerRemaining = 4.5f;
            SonarCooldown = 12f;
            SetAllRunnersBeacons(true);
            if (isPlayer && TagAudio.Instance != null) TagAudio.Instance.PlayAbility();
            GameFeelDirector.Instance.OnGlobalSonar(transform.position);
        }

        public void AttemptCatch()
        {
            if (CurrentRole != PlayerRole.Chaser || !CanCatchOpponentNow) return;
            if (TagAudio.Instance != null) TagAudio.Instance.PlayCatch();

            Vector3 impactPos = CatchTarget != null ? CatchTarget.transform.position : transform.position;
            bool isFreeze = GameManager.Instance.CurrentMode == GameMode.FreezeTag && CatchTarget != null;
            GameFeelDirector.Instance.OnTagOrFreezeImpact(impactPos, isFreeze);

            if (isFreeze)
            {
                GameManager.Instance.OnRunnerFrozen(this, CatchTarget);
                return;
            }
            GameManager.Instance.OnRunnerCaught(this);
        }

        public bool TryGrantAbility(AbilityType ability)
        {
            if (CurrentRole != PlayerRole.Chaser || ability == AbilityType.None) return false;
            HeldAbility = ability;
            if (isPlayer && TagAudio.Instance != null) TagAudio.Instance.PlayAbility();
            return true;
        }

        public void ActivateHeldAbility()
        {
            if (CurrentRole != PlayerRole.Chaser || HeldAbility == AbilityType.None) return;

            if (HeldAbility == AbilityType.SpeedSurge)
            {
                SpeedSurgeRemaining = 5f;
                ApplySpeedMultiplier();
            }
            else if (HeldAbility == AbilityType.SnareTrap && placedTrapPrefab != null)
            {
                Vector3 dropPos = transform.position + transform.forward * 0.8f;
                dropPos.y = 0.05f;
                if (NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.IsOnlineMatch && NetworkPlayerSync.LocalInstance != null)
                {
                    bool isHost = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;
                    NetworkPlayerSync.LocalInstance.PlaceTrapServerRpc(dropPos, isHost);
                }
                else
                {
                    SpawnTrapAt(dropPos);
                }
            }
            else if (HeldAbility == AbilityType.TrackerPulse)
            {
                TrackerRemaining = 6f;
                SetAllRunnersBeacons(true);
                GameFeelDirector.Instance.OnGlobalSonar(transform.position);
            }

            if (isPlayer && TagAudio.Instance != null) TagAudio.Instance.PlayAbility();
            HeldAbility = AbilityType.None;
        }

        public void SpawnTrapAt(Vector3 dropPos)
        {
            if (placedTrapPrefab == null) return;
            GameObject trapObj = Instantiate(placedTrapPrefab, dropPos, Quaternion.identity);
            FloorTrap trap = trapObj.GetComponent<FloorTrap>();
            if (trap != null) trap.Initialize(this);
        }

        public void ApplySlow(float multiplier, float duration)
        {
            slowMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
            SlowRemaining = Mathf.Max(SlowRemaining, duration);
            ApplySpeedMultiplier();
        }
    }
}
