using TagGame.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TagGame
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 6.5f;
        [SerializeField] private float sprintSpeed = 9.5f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float maxStamina = 100f;

        [Header("Look & Effects")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float mouseSensitivity = 0.14f;
        [SerializeField] private Volume postProcessVolume;

        private CharacterController controller;
        private Camera playerCamera;
        private Vignette vignette;
        private MotionBlur motionBlur;
        private ChromaticAberration chromaticAberration;

        private float verticalVelocity;
        private float pitch;
        private float currentRoll;
        private float currentStamina;
        private float speedMultiplier = 1f;
        private bool controlsEnabled;
        private bool isSprinting;
        private float currentSpeed;
        private float strafeInput;

        private Vector3 baseCamPos = new Vector3(0f, 1.55f, 0f);
        private float bobTimer;
        private bool isVaulting;
        private float vaultTimer;
        private Vector3 vaultStart;
        private Vector3 vaultEnd;

        private bool wasGrounded = true;
        private float peakFallSpeed;
        private bool isRolling;
        private float rollTimer;
        private Vector3 rollDir;
        private float heavyLandTimer;

        // Stage 6: Coyote time, jump buffer, landing squash & camera shake
        [Header("Game Feel")]
        [SerializeField] private float coyoteTime = 0.11f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float landingSquashOffset;
        private float shakeTimer;
        private float shakeDuration;
        private float shakeIntensity;

        public float StaminaNormalized => currentStamina / maxStamina;
        public float MouseSensitivity
        {
            get { return mouseSensitivity; }
            set
            {
                mouseSensitivity = Mathf.Clamp(value, 0.03f, 0.5f);
                KeyBindings.SaveSensitivity(mouseSensitivity);
            }
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            mouseSensitivity = KeyBindings.GetSavedSensitivity(mouseSensitivity);
            currentStamina = maxStamina;
            if (cameraTransform != null)
            {
                playerCamera = cameraTransform.GetComponent<Camera>();
                baseCamPos = cameraTransform.localPosition;
            }
        }

        private void Start()
        {
            GameSettings.ApplyAllOnStartup();
            if (playerCamera != null) playerCamera.fieldOfView = GameSettings.FieldOfView;
            if (postProcessVolume == null) postProcessVolume = FindAnyObjectByType<Volume>();
            if (postProcessVolume == null) return;

            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            postProcessVolume.profile = profile;

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.65f);

            ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.28f);
            colorAdj.contrast.Override(8f);
            colorAdj.saturation.Override(12f);
            bloom.intensity.Override(0.65f);
            bloom.scatter.Override(0.65f);

            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(14f);
            color.saturation.Override(16f);

            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.14f);
            vignette.smoothness.Override(0.45f);
            motionBlur = profile.Add<MotionBlur>(true);
            motionBlur.intensity.Override(0f);
            chromaticAberration = profile.Add<ChromaticAberration>(true);
            chromaticAberration.intensity.Override(0.02f);

            FilmGrain grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.08f);
            grain.response.Override(0.8f);
        }

        public void Launch(float velocity)
        {
            isVaulting = false;
            verticalVelocity = velocity;
        }

        public void SetControlsEnabled(bool enabled)
        {
            controlsEnabled = enabled;
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
            if (!enabled)
            {
                isSprinting = false;
                currentSpeed = 0f;
            }
        }

        public void SetSpeedMultiplier(float multiplier)
        {
            speedMultiplier = Mathf.Max(0.1f, multiplier);
        }

        public void AddCameraShake(float intensity, float duration)
        {
            if (GameSettings.ReduceMotion) return;
            float scaled = intensity * GameSettings.CameraShakeIntensity;
            if (scaled <= 0.001f) return;
            shakeIntensity = Mathf.Max(shakeIntensity, scaled);
            shakeDuration = Mathf.Max(shakeDuration, duration);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        public void ResetState(Vector3 position, Quaternion rotation)
        {
            isVaulting = false;
            isRolling = false;
            wasGrounded = true;
            peakFallSpeed = 0f;
            heavyLandTimer = 0f;
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            verticalVelocity = 0f;
            pitch = 0f;
            currentRoll = 0f;
            bobTimer = 0f;
            currentStamina = maxStamina;
            speedMultiplier = 1f;
            isSprinting = false;
            currentSpeed = 0f;
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = baseCamPos;
                cameraTransform.localRotation = Quaternion.identity;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null)
            {
                bool shouldControl = (GameManager.Instance.State == GameState.Playing && !GameManager.Instance.IsOnlineMenuOpen);
                if (controlsEnabled != shouldControl) SetControlsEnabled(shouldControl);
            }

            bool canLook = controlsEnabled || (GameManager.Instance != null && GameManager.Instance.State == GameState.Countdown);
            if (canLook)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                HandleLook();
            }

            if (controlsEnabled)
            {
                if (isVaulting) HandleVault();
                else if (isRolling) HandleRoll();
                else HandleMovement();
            }

            UpdateVisualEffects();
        }

        private void HandleLook()
        {
            if (Mouse.current == null || cameraTransform == null) return;
            Vector2 delta = Mouse.current.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(Vector3.up * delta.x);
            float ySign = GameSettings.InvertY ? 1f : -1f;
            pitch = Mathf.Clamp(pitch + delta.y * ySign, -85f, 85f);
        }

        private void HandleMovement()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            float x = (KeyBindings.IsPressed(GameAction.MoveRight) ? 1f : 0f) - (KeyBindings.IsPressed(GameAction.MoveLeft) ? 1f : 0f);
            float z = (KeyBindings.IsPressed(GameAction.MoveForward) ? 1f : 0f) - (KeyBindings.IsPressed(GameAction.MoveBack) ? 1f : 0f);
            strafeInput = x;

            if (heavyLandTimer > 0f) heavyLandTimer -= Time.deltaTime;
            if (!controller.isGrounded && verticalVelocity < 0f)
            {
                peakFallSpeed = Mathf.Max(peakFallSpeed, -verticalVelocity);
            }

            Vector3 dir = (transform.right * x + transform.forward * z).normalized;
            isSprinting = KeyBindings.IsPressed(GameAction.Sprint) && dir.sqrMagnitude > 0.01f && currentStamina > 1f;

            // Check landing from a high fall: roll to keep momentum, otherwise brief landing squash + dust puff
            if (!wasGrounded && controller.isGrounded)
            {
                float landedSpeed = peakFallSpeed;
                if (landedSpeed > 3.2f)
                {
                    landingSquashOffset = Mathf.Clamp(landedSpeed * 0.022f, 0.06f, 0.24f);
                    GameFeelDirector.Instance.OnLanding(transform.position, landedSpeed);
                    if (TagAudio.Instance != null) TagAudio.Instance.PlayLand(landedSpeed);
                }

                bool wantsRoll = kb.cKey.isPressed || kb.leftCtrlKey.isPressed || KeyBindings.IsPressed(GameAction.Sprint);
                if (landedSpeed > 9.0f && wantsRoll && z > 0.1f)
                {
                    StartRoll(dir.sqrMagnitude > 0.01f ? dir : transform.forward);
                    peakFallSpeed = 0f;
                    wasGrounded = true;
                    return;
                }
                else if (landedSpeed > 11.5f)
                {
                    heavyLandTimer = 0.35f;
                }
                peakFallSpeed = 0f;
            }
            wasGrounded = controller.isGrounded;

            if (controller.isGrounded) coyoteTimer = coyoteTime;
            else coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.deltaTime);

            if (KeyBindings.WasPressedThisFrame(GameAction.Jump)) jumpBufferTimer = jumpBufferTime;
            else jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);

            if (isSprinting) currentStamina = Mathf.Max(0f, currentStamina - 28f * Time.deltaTime);
            else currentStamina = Mathf.Min(maxStamina, currentStamina + 20f * Time.deltaTime);

            float landMult = heavyLandTimer > 0f ? 0.55f : 1f;
            float targetSpeed = (isSprinting ? sprintSpeed : walkSpeed) * speedMultiplier * landMult;
            Vector3 move = dir * targetSpeed;
            currentSpeed = move.magnitude;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;

            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                if (z > 0.1f && TryStartVault()) return;
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (TagAudio.Instance != null) TagAudio.Instance.PlayJump();
            }

            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((move + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        private bool TryStartVault()
        {
            Vector3 shin = transform.position + Vector3.up * 0.5f;
            Vector3 chest = transform.position + Vector3.up * 1.45f;

            if (!Physics.Raycast(shin, transform.forward, out RaycastHit hit, 1.4f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider.GetComponentInParent<TagParticipant>() != null) return false;
            if (Physics.Raycast(chest, transform.forward, 2.0f, ~0, QueryTriggerInteraction.Ignore)) return false;

            isVaulting = true;
            vaultTimer = 0f;
            vaultStart = transform.position;
            vaultEnd = transform.position + transform.forward * 1.85f;
            verticalVelocity = 0f;
            if (TagAudio.Instance != null) TagAudio.Instance.PlayVault();
            return true;
        }

        private void HandleVault()
        {
            vaultTimer += Time.deltaTime;
            float t = Mathf.Clamp01(vaultTimer / 0.28f);
            Vector3 targetPos = Vector3.Lerp(vaultStart, vaultEnd, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.35f);
            controller.Move(targetPos - transform.position);

            if (t >= 1f)
            {
                isVaulting = false;
                verticalVelocity = -1.5f;
            }
        }

        private void StartRoll(Vector3 dir)
        {
            isRolling = true;
            rollTimer = 0f;
            rollDir = dir.normalized;
            verticalVelocity = -2f;
            if (TagAudio.Instance != null) TagAudio.Instance.PlayVault();
        }

        private void HandleRoll()
        {
            rollTimer += Time.deltaTime;
            float rollSpeed = sprintSpeed * 1.15f * speedMultiplier;
            currentSpeed = rollSpeed;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((rollDir * rollSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);

            if (rollTimer >= 0.42f)
            {
                isRolling = false;
            }
        }

        private void UpdateVisualEffects()
        {
            bool surging = speedMultiplier > 1.15f;

            if (playerCamera != null)
            {
                float baseFov = GameSettings.FieldOfView;
                float targetFov = baseFov;
                if (!GameSettings.ReduceMotion)
                {
                    if (surging) targetFov = baseFov + 14f;
                    else if (speedMultiplier < 0.8f) targetFov = baseFov - 8f;
                    else if (isSprinting && controlsEnabled) targetFov = baseFov + 8f;
                }
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, 8f * Time.deltaTime);
            }

            if (cameraTransform != null)
            {
                landingSquashOffset = Mathf.MoveTowards(landingSquashOffset, 0f, Time.deltaTime * 1.35f);
                Vector3 shakeOffset = Vector3.zero;
                if (shakeTimer > 0f && !GameSettings.ReduceMotion)
                {
                    shakeTimer -= Time.unscaledDeltaTime;
                    float falloff = Mathf.Clamp01(shakeTimer / Mathf.Max(0.01f, shakeDuration));
                    shakeOffset = Random.insideUnitSphere * (shakeIntensity * falloff);
                    if (shakeTimer <= 0f) shakeIntensity = 0f;
                }

                Vector3 camBase = baseCamPos - Vector3.up * (GameSettings.ReduceMotion ? 0f : landingSquashOffset) + shakeOffset;
                if (isRolling)
                {
                    float t = Mathf.Clamp01(rollTimer / 0.42f);
                    float dip = Mathf.Sin(t * Mathf.PI) * 0.72f;
                    cameraTransform.localPosition = camBase - Vector3.up * dip;
                }
                else if (!GameSettings.ReduceMotion && controlsEnabled && !isVaulting && controller.isGrounded && currentSpeed > 0.5f)
                {
                    bobTimer += Time.deltaTime * (isSprinting ? 13.5f : 10f);
                    float amp = isSprinting ? 0.08f : 0.045f;
                    Vector3 bobOffset = new Vector3(Mathf.Cos(bobTimer) * amp * 0.6f, Mathf.Sin(bobTimer * 2f) * amp, 0f);
                    cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, camBase + bobOffset, 14f * Time.deltaTime);
                }
                else
                {
                    bobTimer = 0f;
                    cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, camBase, 10f * Time.deltaTime);
                }

                float rollPitch = isRolling ? (Mathf.Clamp01(rollTimer / 0.42f) * 360f) : 0f;
                float targetRoll = isVaulting ? -7.5f : (-strafeInput * 1.8f);
                currentRoll = Mathf.Lerp(currentRoll, targetRoll, 12f * Time.deltaTime);
                cameraTransform.localRotation = Quaternion.Euler(pitch + rollPitch, 0f, currentRoll);
            }

            float runFactor = controlsEnabled ? Mathf.Clamp01(currentSpeed / sprintSpeed) : 0f;
            if (vignette != null && vignette.intensity != null)
            {
                float targetVig = 0.14f + (isSprinting ? 0.20f : runFactor * 0.08f) + (surging ? 0.10f : 0f);
                vignette.intensity.value = Mathf.Lerp(vignette.intensity.value, targetVig, 7f * Time.deltaTime);
            }
            if (motionBlur != null && motionBlur.intensity != null)
            {
                float targetBlur = surging ? 0.58f : (isSprinting ? 0.42f : runFactor * 0.15f);
                motionBlur.intensity.value = Mathf.Lerp(motionBlur.intensity.value, targetBlur, 8f * Time.deltaTime);
            }
            if (chromaticAberration != null && chromaticAberration.intensity != null)
            {
                float targetCA = surging ? 0.34f : (isSprinting ? 0.16f : 0.02f);
                chromaticAberration.intensity.value = Mathf.Lerp(chromaticAberration.intensity.value, targetCA, 8f * Time.deltaTime);
            }
        }
    }
}
