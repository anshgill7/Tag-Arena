using UnityEngine;

namespace TagGame.Visuals
{
    /// <summary>
    /// Sleek cyber-neon holographic tracker visual that replaces the legacy tall cylinder beacon.
    /// Renders a compact floating lock-on diamond, two counter-rotating orbital scanner rings
    /// above the Runner's head, and a periodic ground radar ping ring.
    /// </summary>
    public class TrackerPulseVisual : MonoBehaviour
    {
        [SerializeField] private Color primaryColor = new Color(0.78f, 0.34f, 1.0f, 1f);
        [SerializeField] private Color accentColor = new Color(0.28f, 0.92f, 1.0f, 1f);
        [SerializeField] private float hoverHeight = 2.55f;
        [SerializeField] private float groundPulsePeriod = 1.15f;

        private bool built;
        private Transform diamondTr;
        private Transform ringATr;
        private Transform ringBTr;
        private LineRenderer groundRing;
        private Material diamondMat;
        private Material ringAMat;
        private Material ringBMat;
        private Material groundRingMat;
        private float pulseTimer;

        private const int RingSegments = 32;

        public void EnsureBuilt()
        {
            if (built) return;
            built = true;

            // Hide legacy tall cylinder mesh if this component was attached to the old TrackerBeacon primitive
            MeshRenderer legacyRenderer = GetComponent<MeshRenderer>();
            if (legacyRenderer != null) legacyRenderer.enabled = false;
            Collider legacyCollider = GetComponent<Collider>();
            if (legacyCollider != null) Destroy(legacyCollider);

            // Reset pivot to character root so child offsets are exact
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            // 1. Compact rotating holographic diamond above head
            GameObject diamondObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            diamondObj.name = "TrackerDiamond";
            Destroy(diamondObj.GetComponent<Collider>());
            diamondTr = diamondObj.transform;
            diamondTr.SetParent(transform, false);
            diamondTr.localPosition = new Vector3(0f, hoverHeight, 0f);
            diamondTr.localRotation = Quaternion.Euler(45f, 0f, 45f);
            diamondTr.localScale = new Vector3(0.24f, 0.24f, 0.24f);

            diamondMat = new Material(litShader);
            if (diamondMat.HasProperty("_BaseColor")) diamondMat.SetColor("_BaseColor", primaryColor);
            if (diamondMat.HasProperty("_EmissionColor"))
            {
                diamondMat.EnableKeyword("_EMISSION");
                diamondMat.SetColor("_EmissionColor", primaryColor * 1.45f);
            }
            Renderer dRend = diamondObj.GetComponent<Renderer>();
            dRend.sharedMaterial = diamondMat;
            dRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dRend.receiveShadows = false;

            // 2. Two tilted counter-rotating orbital scanner rings
            ringAMat = CreateLineMaterial(unlitShader, primaryColor);
            ringBMat = CreateLineMaterial(unlitShader, accentColor);
            ringATr = CreateOrbitRing("TrackerOrbitA", 0.48f, 0.035f, new Vector3(24f, 0f, 0f), ringAMat);
            ringBTr = CreateOrbitRing("TrackerOrbitB", 0.62f, 0.025f, new Vector3(-24f, 0f, 18f), ringBMat);

            // 3. Expanding ground radar ping ring (reused every cycle, zero allocations)
            groundRingMat = CreateLineMaterial(unlitShader, primaryColor);
            GameObject groundObj = new GameObject("TrackerGroundPing");
            groundObj.transform.SetParent(transform, false);
            groundObj.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            groundRing = groundObj.AddComponent<LineRenderer>();
            ConfigureRingLine(groundRing, 0.55f, 0.05f, groundRingMat);
        }

        private void OnEnable()
        {
            EnsureBuilt();
            pulseTimer = 0f;
        }

        private void Update()
        {
            if (!built) return;
            float t = Time.time;
            bool reduced = GameSettings.ReduceMotion;

            if (diamondTr != null)
            {
                float bob = reduced ? 0f : Mathf.Sin(t * 3.6f) * 0.09f;
                diamondTr.localPosition = new Vector3(0f, hoverHeight + bob, 0f);
                if (!reduced)
                {
                    diamondTr.Rotate(Vector3.up, 110f * Time.deltaTime, Space.World);
                }
            }

            if (ringATr != null)
            {
                ringATr.localPosition = new Vector3(0f, hoverHeight, 0f);
                if (!reduced) ringATr.Rotate(Vector3.up, 140f * Time.deltaTime, Space.Self);
            }

            if (ringBTr != null)
            {
                ringBTr.localPosition = new Vector3(0f, hoverHeight, 0f);
                if (!reduced) ringBTr.Rotate(Vector3.up, -95f * Time.deltaTime, Space.Self);
            }

            if (groundRing != null)
            {
                pulseTimer = (pulseTimer + Time.deltaTime) % Mathf.Max(0.3f, groundPulsePeriod);
                float p = reduced ? 0.35f : (pulseTimer / Mathf.Max(0.3f, groundPulsePeriod));
                float eased = 1f - Mathf.Pow(1f - p, 2f);
                float radius = Mathf.Lerp(0.55f, 2.25f, eased);
                float alpha = reduced ? 0.65f : (1f - p);

                groundRing.transform.localScale = new Vector3(radius / 0.55f, 1f, radius / 0.55f);
                Color c = new Color(primaryColor.r, primaryColor.g, primaryColor.b, alpha * 0.9f);
                groundRing.startColor = c;
                groundRing.endColor = c;
                if (groundRingMat != null && groundRingMat.HasProperty("_BaseColor"))
                {
                    groundRingMat.SetColor("_BaseColor", c);
                }
            }
        }

        private Transform CreateOrbitRing(string ringName, float radius, float width, Vector3 tiltEuler, Material mat)
        {
            GameObject go = new GameObject(ringName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, hoverHeight, 0f);
            go.transform.localRotation = Quaternion.Euler(tiltEuler);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            ConfigureRingLine(lr, radius, width, mat);
            return go.transform;
        }

        private void ConfigureRingLine(LineRenderer lr, float radius, float width, Material mat)
        {
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = RingSegments;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sharedMaterial = mat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCornerVertices = 2;

            for (int i = 0; i < RingSegments; i++)
            {
                float ang = (i / (float)RingSegments) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius));
            }
        }

        private Material CreateLineMaterial(Shader sh, Color color)
        {
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            return m;
        }

        private void OnDestroy()
        {
            if (diamondMat != null) Destroy(diamondMat);
            if (ringAMat != null) Destroy(ringAMat);
            if (ringBMat != null) Destroy(ringBMat);
            if (groundRingMat != null) Destroy(groundRingMat);
        }
    }
}
