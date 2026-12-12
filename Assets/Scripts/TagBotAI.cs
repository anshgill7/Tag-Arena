using System.Collections.Generic;
using TagGame.AI;
using UnityEngine;

namespace TagGame
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(TagParticipant))]
    public class TagBotAI : MonoBehaviour
    {
        [Header("Base Speeds & Catch")]
        [SerializeField] private float chaserBaseSpeed = 7.6f;
        [SerializeField] private float runnerBaseSpeed = 7.2f;
        [SerializeField] private float catchReactionDelay = 0.06f;
        [SerializeField] private Transform targetOpponent;

        [Header("Stage 1: A* Pathfinding & Smooth Steering")]
        [SerializeField] private float navCellSize = 2.0f;
        [SerializeField] private float repathInterval = 0.25f;
        [SerializeField] private float waypointArrivalRadius = 1.25f;
        [SerializeField] private BotSteering steering = new BotSteering();

        [Header("Determinism")]
        [SerializeField] private bool useFixedSeed = false;
        [SerializeField] private int randomSeed = 12345;

        private CharacterController controller;
        private TagParticipant participant;
        private Animator animator;

        private readonly ArenaNavGrid navGrid = new ArenaNavGrid();
        private readonly List<Vector3> currentPath = new List<Vector3>(64);
        private int pathIndex;
        private float repathTimer;

        private float speedMultiplier = 1f;
        private float verticalVelocity;
        private float catchHoldTimer;
        private System.Random rng;

        // Gentle stuck detection (forces immediate A* repath)
        private Vector3 lastProgressPos;
        private float progressTimer;
        private float strafeSign = 1f;

        // Read-only state exposed for upcoming stages & F1 debug visualizer
        public ArenaNavGrid NavGrid => navGrid;
        public IReadOnlyList<Vector3> CurrentPath => currentPath;
        public int CurrentPathIndex => pathIndex;
        public float RepathInterval { get => repathInterval; set => repathInterval = Mathf.Max(0.05f, value); }
        public Vector3 CurrentVelocity => steering != null ? steering.CurrentVelocity : Vector3.zero;
        public System.Random Rng => rng;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            participant = GetComponent<TagParticipant>();
            animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
            InitRng();
        }

        private void Start()
        {
            BuildGrid();
        }

        public void InitRng()
        {
            int seed = useFixedSeed ? randomSeed : (System.Environment.TickCount ^ GetHashCode());
            rng = new System.Random(seed);
        }

        public void SetSeed(int seed, bool enableFixedSeed = true)
        {
            randomSeed = seed;
            useFixedSeed = enableFixedSeed;
            InitRng();
        }

        public void SetSpeedMultiplier(float mult) { speedMultiplier = Mathf.Max(0.1f, mult); }
        public void Launch(float velocity) { verticalVelocity = velocity; }

        public void ApplyDifficulty(DifficultySettings settings)
        {
            chaserBaseSpeed = settings.botChaserSpeed;
            runnerBaseSpeed = settings.botRunnerSpeed;
            catchReactionDelay = settings.botReactionDelay;
        }

        public void OnRoleAssigned(PlayerRole role)
        {
            catchHoldTimer = 0f;
            progressTimer = 0f;
            repathTimer = 0f;
            currentPath.Clear();
            pathIndex = 0;
            strafeSign = (rng != null ? rng.NextDouble() : Random.value) > 0.5 ? 1f : -1f;
            if (steering != null) steering.Reset(transform.forward);
        }

        public void ResetState(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            verticalVelocity = 0f;
            catchHoldTimer = 0f;
            progressTimer = 0f;
            repathTimer = 0f;
            currentPath.Clear();
            pathIndex = 0;
            lastProgressPos = position;
            if (steering != null) steering.Reset(rotation * Vector3.forward);
        }

        public void BuildGrid()
        {
            navGrid.Build(navCellSize);
            currentPath.Clear();
            pathIndex = 0;
            repathTimer = 0f;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            if (participant.IsFrozen)
            {
                if (animator != null) animator.SetFloat("Speed", 0f);
                return;
            }

            // Pick active target
            if (GameManager.Instance.CurrentMode == GameMode.FreezeTag)
            {
                if (participant.CurrentRole == PlayerRole.Chaser && participant.CatchTarget != null)
                    targetOpponent = participant.CatchTarget.transform;
                else if (participant.CurrentRole == PlayerRole.Runner && GameManager.Instance.ActiveChaser != null)
                    targetOpponent = GameManager.Instance.ActiveChaser.transform;
            }
            else if (targetOpponent == null && GameManager.Instance.PlayerParticipant != null)
            {
                targetOpponent = GameManager.Instance.PlayerParticipant.transform;
            }
            if (targetOpponent == null) return;

            // Recalculate A* path on timer (never every frame)
            Vector3 goal = GetGoalPosition();
            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f || currentPath.Count == 0)
            {
                repathTimer = Mathf.Max(0.05f, repathInterval);
                navGrid.FindPath(transform.position, goal, currentPath, smoothPath: true);
                pathIndex = 0;
            }

            UpdateStuckCheck();

            Vector3 desiredDir = FollowCurrentPath(goal, out bool onElevationSlope);
            MoveWithSteering(desiredDir, enableWallAvoidance: !onElevationSlope && controller.isGrounded);

            if (participant.CurrentRole == PlayerRole.Chaser) UpdateChaserActions();
            else UpdateRunnerRescueBot();
        }

        private Vector3 FollowCurrentPath(Vector3 fallbackGoal, out bool onElevationSlope)
        {
            onElevationSlope = false;

            // Advance through reached waypoints (checking both horizontal distance and elevation)
            while (pathIndex < currentPath.Count - 1)
            {
                Vector3 wp = currentPath[pathIndex];
                float flatDist = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(wp.x, wp.z));
                float dy = Mathf.Abs(wp.y - transform.position.y);

                if (flatDist <= waypointArrivalRadius && dy < 1.6f)
                {
                    pathIndex++;
                }
                else
                {
                    break;
                }
            }

            Vector3 targetWp = pathIndex < currentPath.Count ? currentPath[pathIndex] : fallbackGoal;

            // Detect if we are currently traversing a ramp / elevation change so wall whiskers don't push us off
            if (Mathf.Abs(targetWp.y - transform.position.y) > 0.35f)
            {
                onElevationSlope = true;
            }
            else if (pathIndex + 1 < currentPath.Count && Mathf.Abs(currentPath[pathIndex + 1].y - targetWp.y) > 0.35f)
            {
                onElevationSlope = true;
            }

            Vector3 toWp = targetWp - transform.position;
            toWp.y = 0f;

            // Soft lookahead blend toward next waypoint on the same elevation for smooth cornering
            if (!onElevationSlope && pathIndex + 1 < currentPath.Count)
            {
                float distToCurrent = toWp.magnitude;
                if (distToCurrent < waypointArrivalRadius * 1.85f && distToCurrent > 0.05f)
                {
                    Vector3 nextWp = currentPath[pathIndex + 1];
                    Vector3 toNext = nextWp - transform.position;
                    toNext.y = 0f;
                    if (toNext.sqrMagnitude > 0.01f && navGrid.IsSegmentClear(transform.position, nextWp, 0.36f))
                    {
                        float blend = 1f - Mathf.Clamp01(distToCurrent / (waypointArrivalRadius * 1.85f));
                        Vector3 blended = Vector3.Lerp(toWp.normalized, toNext.normalized, blend * 0.6f);
                        if (blended.sqrMagnitude > 0.001f) return blended.normalized;
                    }
                }
            }

            return toWp.sqrMagnitude > 0.001f ? toWp.normalized : transform.forward;
        }

        private void MoveWithSteering(Vector3 desiredDir, bool enableWallAvoidance)
        {
            float baseSpeed = participant.CurrentRole == PlayerRole.Chaser ? chaserBaseSpeed : runnerBaseSpeed;
            float targetSpeed = baseSpeed * speedMultiplier;

            Vector3 horizontal = steering.ComputeHorizontalVelocity(
                transform,
                desiredDir,
                targetSpeed,
                enableWallAvoidance,
                Time.deltaTime);

            if (steering.CurrentHeading.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(steering.CurrentHeading, Vector3.up);
            }

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity -= 22f * Time.deltaTime;

            controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

            if (animator != null)
            {
                animator.SetFloat("Speed", horizontal.magnitude);
                animator.SetBool("IsGrounded", controller.isGrounded);
            }
        }

        private void UpdateStuckCheck()
        {
            bool nearTarget = participant.CurrentRole == PlayerRole.Chaser && participant.DistanceToOpponent < 2.2f;
            progressTimer += Time.deltaTime;
            if (progressTimer >= 0.85f)
            {
                float moved = Vector3.Distance(transform.position, lastProgressPos);
                lastProgressPos = transform.position;
                progressTimer = 0f;

                if (!nearTarget && moved < 0.35f)
                {
                    // Force an immediate A* repath on the next frame
                    repathTimer = 0f;
                    strafeSign *= -1f;
                }
            }
        }

        // Placeholder goal selection for Stage 1 (replaced by ChaserBrain in Stage 2, Perception in Stage 3, RunnerBrain in Stage 4)
        private Vector3 GetGoalPosition()
        {
            if (participant.CurrentRole == PlayerRole.Chaser)
            {
                return targetOpponent.position;
            }

            Vector3 away = transform.position - targetOpponent.position;
            away.y = 0f;
            if (away.magnitude < 11f)
            {
                Vector3 flee = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
                Vector3 side = Vector3.Cross(Vector3.up, flee) * strafeSign;
                Vector3 spot = transform.position + (flee + side * 0.5f).normalized * 12f;
                float limit = Mathf.Max(10f, navGrid.ArenaHalfExtent - 1.5f);
                spot.x = Mathf.Clamp(spot.x, -limit, limit);
                spot.z = Mathf.Clamp(spot.z, -limit, limit);
                return spot;
            }

            PickupItem coin = FindNearestPickup(PickupKind.Coin, 55f, 99f);
            return coin != null ? coin.transform.position : transform.position + away.normalized * 10f;
        }

        private void UpdateRunnerRescueBot()
        {
            if (GameManager.Instance.CurrentMode != GameMode.FreezeTag) return;
            var all = GameManager.Instance.ActiveParticipants;
            for (int i = 0; i < all.Count; i++)
            {
                TagParticipant p = all[i];
                if (p == null || p == participant || !p.IsFrozen || p.CurrentRole != PlayerRole.Runner) continue;
                if (Vector3.Distance(transform.position, p.transform.position) < 2.8f)
                {
                    p.AddUnfreezeProgress(Time.deltaTime / 1.2f);
                    return;
                }
            }
        }

        private void UpdateChaserActions()
        {
            if (participant.HeldAbility == AbilityType.SpeedSurge && participant.DistanceToOpponent > 4.5f) participant.ActivateHeldAbility();
            else if (participant.HeldAbility == AbilityType.TrackerPulse) participant.ActivateHeldAbility();
            else if (participant.HeldAbility == AbilityType.SnareTrap && participant.DistanceToOpponent < 10f) participant.ActivateHeldAbility();

            if (GameManager.Instance.CurrentMode == GameMode.FreezeTag)
            {
                if (participant.DashCooldown <= 0f && participant.DistanceToOpponent > 5.5f && participant.DistanceToOpponent < 20f)
                    participant.UseFrostDash();
                if (participant.SonarCooldown <= 0f && participant.DistanceToOpponent > 14f)
                    participant.UseGlobalSonar();
            }

            if (participant.CanCatchOpponentNow)
            {
                catchHoldTimer += Time.deltaTime;
                if (catchHoldTimer >= catchReactionDelay || catchReactionDelay <= 0.08f)
                {
                    participant.AttemptCatch();
                }
            }
            else catchHoldTimer = 0f;
        }

        private PickupItem FindNearestPickup(PickupKind kind, float maxRange, float maxY)
        {
            PickupItem best = null;
            float bestSq = maxRange * maxRange;
            PickupItem[] all = PickupItem.ActivePickups;
            for (int i = 0; i < all.Length; i++)
            {
                PickupItem p = all[i];
                if (p == null || !p.IsAvailable || p.Kind != kind || p.transform.position.y > maxY) continue;
                float sq = (p.transform.position - transform.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = p; }
            }
            return best;
        }
    }
}
