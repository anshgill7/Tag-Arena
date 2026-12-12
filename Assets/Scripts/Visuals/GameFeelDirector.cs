using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TagGame.Visuals
{
    /// <summary>
    /// Stage 6: Centralized Game Feel ("juice") director.
    /// Handles 3D burst particles (dust, coin sparkle, tag/freeze/shatter), expanding rings (jump pads & Global Sonar),
    /// brief screen flashes, frozen frost overlay, hit-stop (offline only), and coin combo pitch tracking.
    /// All effects respect GameSettings.ReduceMotion and GameSettings.CameraShakeIntensity.
    /// </summary>
    public class GameFeelDirector : MonoBehaviour
    {
        private static GameFeelDirector instance;
        public static GameFeelDirector Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindAnyObjectByType<GameFeelDirector>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("GameFeelDirector");
                        instance = go.AddComponent<GameFeelDirector>();
                    }
                }
                return instance;
            }
        }

        [Header("Juice Tuning")]
        [SerializeField, Range(0f, 0.12f)] private float hitStopDuration = 0.05f;
        [SerializeField, Range(0f, 0.6f)] private float flashIntensity = 0.28f;
        [SerializeField] private float coinComboWindow = 4.5f;

        private ParticleSystem burstSystem;
        private ParticleSystem.MainModule burstMain;
        private ParticleSystem.EmitParams emitParams;

        // Screen overlays (flash + frozen ice edge)
        private Image flashImage;
        private float flashTimer;
        private float flashMaxDuration;
        private Color flashBaseColor;
        private Image frostEdgeImage;

        // Hit-stop / slow-mo (offline only)
        private float hitStopRemaining;

        // Coin combo tracking
        private int coinComboCount;
        private float coinComboTimer;

        // Active expanding rings (Jump Pad launch & Global Sonar)
        private struct ExpandingRing
        {
            public Transform tr;
            public Material mat;
            public Color color;
            public float elapsed;
            public float duration;
            public float startRadius;
            public float endRadius;
        }
        private readonly List<ExpandingRing> activeRings = new List<ExpandingRing>();

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            SetupBurstSystem();
            SetupScreenOverlays();
        }

        private void SetupBurstSystem()
        {
            GameObject go = new GameObject("JuiceBurstEmitter");
            go.transform.SetParent(transform, false);
            burstSystem = go.AddComponent<ParticleSystem>();
            burstMain = burstSystem.main;
            burstMain.loop = false;
            burstMain.playOnAwake = false;
            burstMain.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            burstMain.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
            burstMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
            burstMain.gravityModifier = 0.45f;
            burstMain.maxParticles = 160;
            burstMain.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = burstSystem.emission;
            emission.enabled = false;

            var shape = burstSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sizeOverLife = burstSystem.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
            if (sh != null)
            {
                Material m = new Material(sh);
                m.color = Color.white;
                pr.sharedMaterial = m;
            }
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
        }

        private void SetupScreenOverlays()
        {
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            GameObject flashObj = new GameObject("JuiceFlashOverlay");
            flashObj.transform.SetParent(canvas.transform, false);
            flashImage = flashObj.AddComponent<Image>();
            flashImage.color = new Color(1f, 1f, 1f, 0f);
            flashImage.raycastTarget = false;
            RectTransform frt = flashObj.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = frt.offsetMax = Vector2.zero;

            GameObject frostObj = new GameObject("JuiceFrostOverlay");
            frostObj.transform.SetParent(canvas.transform, false);
            frostEdgeImage = frostObj.AddComponent<Image>();
            frostEdgeImage.color = new Color(0.35f, 0.85f, 1f, 0f);
            frostEdgeImage.raycastTarget = false;
            RectTransform frt2 = frostObj.GetComponent<RectTransform>();
            frt2.anchorMin = Vector2.zero;
            frt2.anchorMax = Vector2.one;
            frt2.offsetMin = frt2.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            float unscaledDt = Time.unscaledDeltaTime;

            if (coinComboTimer > 0f)
            {
                coinComboTimer -= unscaledDt;
                if (coinComboTimer <= 0f) coinComboCount = 0;
            }

            if (hitStopRemaining > 0f)
            {
                hitStopRemaining -= unscaledDt;
                if (hitStopRemaining <= 0f)
                {
                    if (GameManager.Instance == null || GameManager.Instance.State != GameState.Paused)
                    {
                        Time.timeScale = 1f;
                    }
                }
            }

            if (flashImage != null && flashTimer > 0f)
            {
                flashTimer -= unscaledDt;
                float t = Mathf.Clamp01(flashTimer / Mathf.Max(0.01f, flashMaxDuration));
                Color c = flashBaseColor;
                c.a = flashBaseColor.a * t;
                flashImage.color = c;
            }

            // Frozen screen frost edge for local player
            if (frostEdgeImage != null && GameManager.Instance != null && GameManager.Instance.PlayerParticipant != null)
            {
                bool frozen = GameManager.Instance.State == GameState.Playing && GameManager.Instance.PlayerParticipant.IsFrozen;
                float targetA = frozen ? 0.24f : 0f;
                Color c = frostEdgeImage.color;
                c.a = Mathf.MoveTowards(c.a, targetA, unscaledDt * 2.5f);
                frostEdgeImage.color = c;
            }

            // Update expanding 3D rings
            for (int i = activeRings.Count - 1; i >= 0; i--)
            {
                ExpandingRing ring = activeRings[i];
                ring.elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(ring.elapsed / Mathf.Max(0.05f, ring.duration));
                if (ring.tr != null)
                {
                    float r = Mathf.Lerp(ring.startRadius, ring.endRadius, 1f - Mathf.Pow(1f - t, 2f));
                    ring.tr.localScale = new Vector3(r * 2f, 0.08f, r * 2f);
                }
                if (ring.mat != null)
                {
                    Color c = ring.color * (1f - t);
                    if (ring.mat.HasProperty("_BaseColor")) ring.mat.SetColor("_BaseColor", c);
                    if (ring.mat.HasProperty("_EmissionColor")) ring.mat.SetColor("_EmissionColor", c * 1.8f);
                }
                if (t >= 1f)
                {
                    if (ring.tr != null) Destroy(ring.tr.gameObject);
                    if (ring.mat != null) Destroy(ring.mat);
                    activeRings.RemoveAt(i);
                }
                else
                {
                    activeRings[i] = ring;
                }
            }
        }

        // --- Public Juice Triggers ---

        public void SpawnBurst(Vector3 pos, Color color, int count = 16)
        {
            if (burstSystem == null || GameSettings.ReduceMotion) return;
            burstSystem.transform.position = pos;
            emitParams.startColor = color;
            burstSystem.Emit(emitParams, count);
        }

        public void TriggerScreenFlash(Color color, float alpha = -1f, float duration = 0.24f)
        {
            if (flashImage == null || GameSettings.ReduceMotion || GameSettings.ReduceFlashing) return;
            flashBaseColor = color;
            flashBaseColor.a = alpha >= 0f ? alpha : flashIntensity;
            flashMaxDuration = Mathf.Max(0.05f, duration);
            flashTimer = flashMaxDuration;
            flashImage.color = flashBaseColor;
        }

        public void SpawnExpandingRing(Vector3 worldPos, float startRadius, float endRadius, float duration, Color color)
        {
            if (GameSettings.ReduceMotion) return;
            GameObject ringObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ringObj.name = "JuiceRing";
            Destroy(ringObj.GetComponent<Collider>());
            ringObj.transform.position = worldPos + Vector3.up * 0.12f;
            ringObj.transform.localScale = new Vector3(startRadius * 2f, 0.08f, startRadius * 2f);

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * 1.8f); }

            Renderer r = ringObj.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            activeRings.Add(new ExpandingRing
            {
                tr = ringObj.transform,
                mat = m,
                color = color,
                elapsed = 0f,
                duration = duration,
                startRadius = startRadius,
                endRadius = endRadius
            });
        }

        public void OnLanding(Vector3 footPos, float fallSpeed)
        {
            int count = fallSpeed > 9f ? 18 : 9;
            SpawnBurst(footPos + Vector3.up * 0.08f, new Color(0.65f, 0.85f, 0.95f, 0.85f), count);
            if (fallSpeed > 9.5f && GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
            {
                GameManager.Instance.PlayerFps.AddCameraShake(0.18f, 0.18f);
            }
        }

        public void OnCoinPickedUp(Vector3 pos, bool isLocalPlayer)
        {
            SpawnBurst(pos, new Color(1.0f, 0.86f, 0.22f), 18);
            if (isLocalPlayer)
            {
                coinComboCount = Mathf.Min(coinComboCount + 1, 8);
                coinComboTimer = coinComboWindow;
                if (TagAudio.Instance != null) TagAudio.Instance.PlayCoinCombo(coinComboCount);
            }
        }

        public void OnJumpPadLaunched(Vector3 padPos, bool isLocalPlayer)
        {
            SpawnExpandingRing(padPos, 1.0f, 4.2f, 0.42f, new Color(0.14f, 0.94f, 1.0f));
            SpawnBurst(padPos + Vector3.up * 0.25f, new Color(0.20f, 0.95f, 1.0f), 16);
            if (isLocalPlayer && GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
            {
                GameManager.Instance.PlayerFps.AddCameraShake(0.16f, 0.16f);
            }
        }

        public void OnTagOrFreezeImpact(Vector3 pos, bool isFreeze)
        {
            Color c = isFreeze ? new Color(0.35f, 0.90f, 1.0f) : new Color(1.0f, 0.30f, 0.22f);
            SpawnBurst(pos + Vector3.up * 1.0f, c, 28);
            TriggerScreenFlash(c, 0.30f, 0.28f);

            if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
            {
                GameManager.Instance.PlayerFps.AddCameraShake(0.32f, 0.26f);
            }

            // Brief 0.05s hit-stop (offline only — never alter Time.timeScale online)
            bool isOnline = NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.IsOnlineMatch;
            if (!isOnline && !GameSettings.ReduceMotion && hitStopDuration > 0f)
            {
                Time.timeScale = 0.08f;
                hitStopRemaining = hitStopDuration;
            }
        }

        public void OnRunnerUnfrozen(Vector3 pos)
        {
            SpawnBurst(pos + Vector3.up * 1.0f, new Color(0.55f, 0.96f, 1.0f), 26);
            TriggerScreenFlash(new Color(0.35f, 0.92f, 1.0f), 0.18f, 0.22f);
        }

        public void OnFrostDash(Vector3 pos)
        {
            SpawnBurst(pos + Vector3.up * 0.8f, new Color(0.22f, 0.92f, 1.0f), 20);
            TriggerScreenFlash(new Color(0.20f, 0.88f, 1.0f), 0.14f, 0.18f);
            if (GameManager.Instance != null && GameManager.Instance.PlayerFps != null)
            {
                GameManager.Instance.PlayerFps.AddCameraShake(0.14f, 0.16f);
            }
        }

        public void OnGlobalSonar(Vector3 pos)
        {
            SpawnExpandingRing(pos, 1.2f, 36f, 1.1f, new Color(0.68f, 0.38f, 1.0f));
            TriggerScreenFlash(new Color(0.62f, 0.35f, 1.0f), 0.14f, 0.22f);
        }
    }
}
