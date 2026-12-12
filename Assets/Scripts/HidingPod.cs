using UnityEngine;
using UnityEngine.InputSystem;

namespace TagGame
{
    /// <summary>
    /// Visible temporary hiding booth. A Runner can press E nearby to hide inside for up to 8s
    /// (with a 12s cooldown afterward). A Chaser can press RMB near an occupied pod to catch them!
    /// </summary>
    public class HidingPod : MonoBehaviour
    {
        public static string ActivePromptText { get; private set; } = "";
        private static HidingPod promptOwner;

        [SerializeField] private float interactRange = 2.8f;
        [SerializeField] private float maxHideSeconds = 8f;
        [SerializeField] private float cooldownSeconds = 12f;
        [SerializeField] private Renderer shellRenderer;
        [SerializeField] private Material openMat;
        [SerializeField] private Material occupiedMat;
        [SerializeField] private Material warningMat;

        private TagParticipant occupant;
        private Vector3 exitPosition;
        private float hideTimer;
        private float cooldownTimer;

        public bool IsOccupied => occupant != null;

        private void OnDisable()
        {
            if (occupant != null) EjectOccupant();
            ActivePromptText = "";
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                if (occupant != null) EjectOccupant();
                ActivePromptText = "";
                return;
            }

            if (cooldownTimer > 0f) cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);

            // Handle occupant inside the pod
            if (occupant != null)
            {
                hideTimer += Time.deltaTime;
                float left = Mathf.Max(0f, maxHideSeconds - hideTimer);

                if (shellRenderer != null)
                {
                    bool warning = left <= 2.5f && Mathf.Sin(Time.time * 16f) > 0f;
                    shellRenderer.sharedMaterial = warning && warningMat != null ? warningMat : occupiedMat;
                }

                if (occupant.IsPlayer)
                {
                    promptOwner = this;
                    ActivePromptText = $"HIDING ({left:F1}s left) — Press [{KeyBindings.GetDisplayName(GameAction.AbilityInteract)}] to Exit";
                    if (KeyBindings.WasPressedThisFrame(GameAction.AbilityInteract))
                    {
                        EjectOccupant();
                        return;
                    }
                }

                if (hideTimer >= maxHideSeconds)
                {
                    EjectOccupant();
                    return;
                }
            }
            else if (shellRenderer != null && openMat != null)
            {
                shellRenderer.sharedMaterial = openMat;
            }

            // Check local player interaction when outside
            TagParticipant player = GameManager.Instance.PlayerParticipant;
            if (player == null || player == occupant) return;

            float dist = Vector3.Distance(player.transform.position, transform.position);
            if (dist > interactRange)
            {
                if (promptOwner == this)
                {
                    promptOwner = null;
                    ActivePromptText = "";
                }
                return;
            }

            promptOwner = this;

            if (player.CurrentRole == PlayerRole.Runner)
            {
                if (cooldownTimer > 0f)
                {
                    ActivePromptText = $"HIDING POD RECHARGING ({cooldownTimer:F0}s)";
                }
                else if (!IsOccupied)
                {
                    ActivePromptText = $"Press [{KeyBindings.GetDisplayName(GameAction.AbilityInteract)}] to Enter HIDING POD (8s max)";
                    if (KeyBindings.WasPressedThisFrame(GameAction.AbilityInteract))
                    {
                        EnterPod(player);
                    }
                }
            }
            else if (player.CurrentRole == PlayerRole.Chaser && IsOccupied)
            {
                ActivePromptText = $"POD OCCUPIED! Press [{KeyBindings.GetDisplayName(GameAction.TagCatch)}] to CHECK POD & CATCH!";
                if (KeyBindings.WasPressedThisFrame(GameAction.TagCatch))
                {
                    TagParticipant caught = occupant;
                    EjectOccupant();
                    if (TagAudio.Instance != null) TagAudio.Instance.PlayCatch();
                    if (GameManager.Instance.CurrentMode == GameMode.FreezeTag && caught != null)
                        GameManager.Instance.OnRunnerFrozen(player, caught);
                    else
                        GameManager.Instance.OnRunnerCaught(player);
                }
            }
        }

        private void EnterPod(TagParticipant runner)
        {
            occupant = runner;
            exitPosition = runner.transform.position;
            hideTimer = 0f;

            FirstPersonController fps = runner.GetComponent<FirstPersonController>();
            if (fps != null)
            {
                fps.ResetState(transform.position + Vector3.up * 0.1f, transform.rotation);
                fps.SetSpeedMultiplier(0.01f);
            }
            if (TagAudio.Instance != null) TagAudio.Instance.PlayAbility();
        }

        private void EjectOccupant()
        {
            if (occupant == null) return;
            FirstPersonController fps = occupant.GetComponent<FirstPersonController>();
            if (fps != null)
            {
                fps.SetSpeedMultiplier(1f);
                fps.ResetState(exitPosition, occupant.transform.rotation);
            }
            occupant = null;
            hideTimer = 0f;
            cooldownTimer = cooldownSeconds;
            ActivePromptText = "";
            if (shellRenderer != null && openMat != null) shellRenderer.sharedMaterial = openMat;
        }
    }
}
