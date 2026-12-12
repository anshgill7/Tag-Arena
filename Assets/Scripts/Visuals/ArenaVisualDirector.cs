using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TagGame.Visuals
{
    /// <summary>
    /// Stage 5: Upgrades 3D arena visuals at runtime without altering gameplay geometry or colliders.
    /// Brightens dark slate materials, adds emissive neon edge strips on platforms/ramps,
    /// builds a per-map procedural skybox + distant cyber skyline + soft floating light motes,
    /// and enhances Runner/Chaser character readability.
    /// </summary>
    public class ArenaVisualDirector : MonoBehaviour
    {
        public static ArenaVisualDirector Instance { get; private set; }

        [Header("Global Visual Tuning")]
        [SerializeField, Range(0.5f, 2.0f)] private float wallBrightnessBoost = 1.45f;
        [SerializeField, Range(0.2f, 2.0f)] private float neonTrimEmission = 1.45f;
        [SerializeField, Range(0.0f, 1.0f)] private float floorGridGlow = 0.22f;
        [SerializeField] private bool enableDistantSkyline = true;
        [SerializeField] private bool enableAmbientDust = true;

        private readonly HashSet<GameObject> decoratedMaps = new HashSet<GameObject>();
        private Material sharedSkylineMat;
        private Material sharedSkylineGlowMat;
        private Material skyboxMat;
        private GameObject skylineRoot;
        private ParticleSystem dustParticles;
        private ParticleSystem.MainModule dustMain;
        private bool materialsUpgraded;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        public void ApplyMapVisuals(ArenaMap mapId, GameObject mapRoot)
        {
            if (!materialsUpgraded)
            {
                UpgradeSharedArenaMaterials();
                materialsUpgraded = true;
            }

            GetMapPalette(mapId, out Color primaryNeon, out Color secondaryNeon, out Color skyTop, out Color skyHorizon, out Color fogColor, out float fogDensity, out Color sunColor, out float sunIntensity, out Vector3 sunEuler);

            ApplyLightingAndSkybox(skyTop, skyHorizon, fogColor, fogDensity, sunColor, sunIntensity, sunEuler);

            if (mapRoot != null && !decoratedMaps.Contains(mapRoot))
            {
                DecorateMapGeometry(mapRoot.transform, primaryNeon, secondaryNeon);
                decoratedMaps.Add(mapRoot);
            }

            if (enableDistantSkyline)
            {
                EnsureDistantSkyline(mapId, primaryNeon, secondaryNeon);
            }

            if (enableAmbientDust)
            {
                EnsureAmbientDust(primaryNeon);
            }
        }

        private void GetMapPalette(
            ArenaMap mapId,
            out Color primaryNeon,
            out Color secondaryNeon,
            out Color skyTop,
            out Color skyHorizon,
            out Color fogColor,
            out float fogDensity,
            out Color sunColor,
            out float sunIntensity,
            out Vector3 sunEuler)
        {
            switch (mapId)
            {
                case ArenaMap.CargoWarehouse:
                    // Orange sunset industrial palette
                    primaryNeon = new Color(1.00f, 0.56f, 0.14f);
                    secondaryNeon = new Color(0.18f, 0.86f, 0.96f);
                    skyTop = new Color(0.18f, 0.14f, 0.24f);
                    skyHorizon = new Color(0.58f, 0.34f, 0.20f);
                    fogColor = new Color(0.28f, 0.20f, 0.17f);
                    fogDensity = 0.0075f;
                    sunColor = new Color(1.00f, 0.82f, 0.60f);
                    sunIntensity = 1.95f;
                    sunEuler = new Vector3(32f, -45f, 0f);
                    break;

                case ArenaMap.CyberAtrium:
                    // Purple & teal synthwave gallery palette
                    primaryNeon = new Color(0.76f, 0.32f, 1.00f);
                    secondaryNeon = new Color(0.14f, 0.94f, 0.88f);
                    skyTop = new Color(0.12f, 0.08f, 0.24f);
                    skyHorizon = new Color(0.32f, 0.18f, 0.44f);
                    fogColor = new Color(0.18f, 0.14f, 0.28f);
                    fogDensity = 0.0070f;
                    sunColor = new Color(0.92f, 0.88f, 1.00f);
                    sunIntensity = 1.85f;
                    sunEuler = new Vector3(48f, 35f, 0f);
                    break;

                case ArenaMap.MegaCompound:
                    // Crisp arctic cyan & amber facility palette
                    primaryNeon = new Color(0.22f, 0.88f, 1.00f);
                    secondaryNeon = new Color(1.00f, 0.72f, 0.22f);
                    skyTop = new Color(0.18f, 0.28f, 0.42f);
                    skyHorizon = new Color(0.42f, 0.54f, 0.66f);
                    fogColor = new Color(0.24f, 0.32f, 0.40f);
                    fogDensity = 0.0055f;
                    sunColor = new Color(0.96f, 0.98f, 1.00f);
                    sunIntensity = 2.00f;
                    sunEuler = new Vector3(54f, -25f, 0f);
                    break;

                default: // NeonArena
                    // Cyan & magenta cyber arena palette
                    primaryNeon = new Color(0.14f, 0.92f, 1.00f);
                    secondaryNeon = new Color(0.96f, 0.26f, 0.84f);
                    skyTop = new Color(0.07f, 0.11f, 0.22f);
                    skyHorizon = new Color(0.16f, 0.28f, 0.44f);
                    fogColor = new Color(0.11f, 0.17f, 0.27f);
                    fogDensity = 0.0085f;
                    sunColor = new Color(0.90f, 0.96f, 1.00f);
                    sunIntensity = 1.85f;
                    sunEuler = new Vector3(52f, -35f, 0f);
                    break;
            }
        }

        private void ApplyLightingAndSkybox(Color skyTop, Color skyHorizon, Color fogColor, float fogDensity, Color sunColor, float sunIntensity, Vector3 sunEuler)
        {
            // Brighter, readable directional key light
            Light[] lights = FindObjectsByType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    lights[i].color = sunColor;
                    lights[i].intensity = sunIntensity;
                    lights[i].transform.rotation = Quaternion.Euler(sunEuler);
                    break;
                }
            }

            // Richer trilight ambient so shaded wall faces are slate blue/grey instead of pure black
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(skyHorizon, Color.white, 0.22f) * 1.15f;
            RenderSettings.ambientEquatorColor = Color.Lerp(fogColor, new Color(0.32f, 0.40f, 0.52f), 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.18f, 0.25f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;

            // Clean procedural skybox (eliminates harsh default grey horizon band)
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                if (skyboxMat == null) skyboxMat = new Material(skyShader);
                skyboxMat.SetColor("_SkyTint", skyTop * 2.2f);
                skyboxMat.SetColor("_GroundColor", fogColor * 1.15f);
                skyboxMat.SetFloat("_Exposure", 1.15f);
                skyboxMat.SetFloat("_AtmosphereThickness", 0.55f);
                skyboxMat.SetFloat("_SunSize", 0.02f);
                RenderSettings.skybox = skyboxMat;
            }
            else
            {
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    mainCam.clearFlags = CameraClearFlags.SolidColor;
                    mainCam.backgroundColor = skyTop;
                }
            }
        }

        private void UpgradeSharedArenaMaterials()
        {
            Renderer[] allRenderers = FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            HashSet<Material> processed = new HashSet<Material>();

            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer rend = allRenderers[i];
                if (rend == null) continue;
                Material mat = rend.sharedMaterial;
                if (mat == null || processed.Contains(mat)) continue;
                processed.Add(mat);

                mat.enableInstancing = true;
                string mName = mat.name;

                if (mName.Contains("WallMat") || mName.Contains("AtriumWallMat"))
                {
                    // Lift dark black-slab walls to readable cyber slate
                    SetBaseColor(mat, new Color(0.30f, 0.36f, 0.46f) * Mathf.Clamp(wallBrightnessBoost, 0.8f, 1.8f));
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.38f);
                }
                else if (mName.Contains("FloorMat"))
                {
                    // Subtle self-lit floor grid so paths & lines read clearly
                    SetBaseColor(mat, new Color(0.85f, 0.94f, 1.00f));
                    SetEmission(mat, new Color(0.10f, 0.26f, 0.36f) * floorGridGlow);
                }
                else if (mName.Contains("ObstacleMat") || mName.Contains("PillarMat"))
                {
                    SetBaseColor(mat, new Color(0.44f, 0.52f, 0.64f));
                }
                else if (mName.Contains("PlatformMat"))
                {
                    SetBaseColor(mat, new Color(0.46f, 0.58f, 0.72f));
                    SetEmission(mat, new Color(0.04f, 0.10f, 0.16f));
                }
                else if (mName.Contains("RampMat"))
                {
                    // Distinct teal-slate ramps with clear visual readability
                    SetBaseColor(mat, new Color(0.26f, 0.56f, 0.70f));
                    SetEmission(mat, new Color(0.08f, 0.24f, 0.34f));
                }
                else if (mName.Contains("ChaserMat"))
                {
                    // Menacing deep crimson-red threat without harsh bloom
                    SetBaseColor(mat, new Color(0.72f, 0.08f, 0.08f));
                    SetEmission(mat, new Color(0.52f, 0.04f, 0.04f));
                }
                else if (mName.Contains("RunnerMat"))
                {
                    // Toned-down crisp tactical blue-cyan Runner
                    SetBaseColor(mat, new Color(0.12f, 0.44f, 0.68f));
                    SetEmission(mat, new Color(0.06f, 0.24f, 0.38f));
                }
                else if (mName.Contains("JumpPadMat"))
                {
                    SetEmission(mat, new Color(0.24f, 1.90f, 2.20f));
                }
                else if (mName.Contains("CoinMat"))
                {
                    SetEmission(mat, new Color(2.00f, 1.45f, 0.18f));
                }
            }
        }

        private void DecorateMapGeometry(Transform mapRoot, Color primaryNeon, Color secondaryNeon)
        {
            Material primaryTrimMat = CreateEmissiveMat("RuntimeTrim_Primary", primaryNeon, neonTrimEmission);
            Material secondaryTrimMat = CreateEmissiveMat("RuntimeTrim_Secondary", secondaryNeon, neonTrimEmission * 0.9f);

            // Add crisp emissive neon side strips to ramps and elevated bridges/platforms (zero colliders, instanced)
            List<Transform> targets = new List<Transform>();
            for (int i = 0; i < mapRoot.childCount; i++)
            {
                targets.Add(mapRoot.GetChild(i));
            }

            for (int i = 0; i < targets.Count; i++)
            {
                Transform t = targets[i];
                if (t == null) continue;
                string n = t.name;

                if (n.StartsWith("Ramp_"))
                {
                    AddRampEdgeTrims(t, primaryTrimMat);
                }
                else if (n == "CenterPlatform" || n.StartsWith("Bridge_") || n.StartsWith("Catwalk_"))
                {
                    AddPlatformTopBorder(t, secondaryTrimMat);
                }
                else if (n.StartsWith("Wall_"))
                {
                    AddWallUpperNeonBand(t, primaryTrimMat);
                }
            }
        }

        private void AddRampEdgeTrims(Transform ramp, Material mat)
        {
            Vector3 s = ramp.localScale;
            bool longAlongZ = s.z >= s.x;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "NeonEdge_" + (side > 0 ? "R" : "L");
                Destroy(strip.GetComponent<Collider>());
                strip.transform.SetParent(ramp, false);

                if (longAlongZ)
                {
                    strip.transform.localPosition = new Vector3(side * 0.49f, 0.56f, 0f);
                    strip.transform.localScale = new Vector3(0.03f, 0.25f, 1.0f);
                }
                else
                {
                    strip.transform.localPosition = new Vector3(0f, 0.56f, side * 0.49f);
                    strip.transform.localScale = new Vector3(1.0f, 0.25f, 0.03f);
                }

                Renderer r = strip.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private void AddPlatformTopBorder(Transform plat, Material mat)
        {
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "NeonTopRim";
            Destroy(strip.GetComponent<Collider>());
            strip.transform.SetParent(plat, false);
            strip.transform.localPosition = new Vector3(0f, 0.505f, 0f);
            strip.transform.localScale = new Vector3(1.015f, 0.08f, 1.015f);
            Renderer r = strip.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void AddWallUpperNeonBand(Transform wall, Material mat)
        {
            GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            band.name = "WallNeonBand";
            Destroy(band.GetComponent<Collider>());
            band.transform.SetParent(wall, false);
            band.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            band.transform.localScale = new Vector3(1.005f, 0.025f, 1.005f);
            Renderer r = band.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void EnsureDistantSkyline(ArenaMap mapId, Color primaryNeon, Color secondaryNeon)
        {
            if (skylineRoot == null)
            {
                skylineRoot = new GameObject("CyberDistantSkyline");
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit == null) lit = Shader.Find("Standard");

                sharedSkylineMat = new Material(lit) { enableInstancing = true };
                SetBaseColor(sharedSkylineMat, new Color(0.08f, 0.11f, 0.18f));
                sharedSkylineGlowMat = CreateEmissiveMat("SkylineGlowMat", primaryNeon, 1.3f);

                System.Random rng = new System.Random(4242);
                int towerCount = 20;
                for (int i = 0; i < towerCount; i++)
                {
                    float angle = (i / (float)towerCount) * Mathf.PI * 2f;
                    float radius = 88f + (float)rng.NextDouble() * 34f;
                    float h = 24f + (float)rng.NextDouble() * 44f;
                    float w = 8f + (float)rng.NextDouble() * 11f;

                    GameObject tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tower.name = "SkylineTower_" + i;
                    Destroy(tower.GetComponent<Collider>());
                    tower.transform.SetParent(skylineRoot.transform, false);
                    tower.transform.position = new Vector3(Mathf.Cos(angle) * radius, h * 0.5f - 4f, Mathf.Sin(angle) * radius);
                    tower.transform.localScale = new Vector3(w, h, w);
                    Renderer tr = tower.GetComponent<Renderer>();
                    tr.sharedMaterial = sharedSkylineMat;
                    tr.shadowCastingMode = ShadowCastingMode.Off;
                    tr.receiveShadows = false;

                    // Glowing rooftop neon crown
                    GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    crown.name = "Crown";
                    Destroy(crown.GetComponent<Collider>());
                    crown.transform.SetParent(tower.transform, false);
                    crown.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                    crown.transform.localScale = new Vector3(1.03f, 0.03f, 1.03f);
                    Renderer cr = crown.GetComponent<Renderer>();
                    cr.sharedMaterial = sharedSkylineGlowMat;
                    cr.shadowCastingMode = ShadowCastingMode.Off;
                    cr.receiveShadows = false;
                }
            }

            if (sharedSkylineGlowMat != null)
            {
                SetBaseColor(sharedSkylineGlowMat, primaryNeon);
                SetEmission(sharedSkylineGlowMat, primaryNeon * 1.35f);
            }
            float scale = mapId == ArenaMap.MegaCompound ? 1.45f : (mapId == ArenaMap.CyberAtrium ? 1.15f : 1.0f);
            skylineRoot.transform.localScale = Vector3.one * scale;
        }

        private void EnsureAmbientDust(Color primaryNeon)
        {
            if (dustParticles == null)
            {
                GameObject dustObj = new GameObject("ArenaAmbientDust");
                dustObj.transform.position = new Vector3(0f, 5f, 0f);
                dustParticles = dustObj.AddComponent<ParticleSystem>();

                dustMain = dustParticles.main;
                dustMain.loop = true;
                dustMain.startLifetime = 6.5f;
                dustMain.startSpeed = 0.35f;
                dustMain.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
                dustMain.maxParticles = 55;
                dustMain.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = dustParticles.emission;
                emission.rateOverTime = 9f;

                var shape = dustParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(56f, 9f, 56f);

                ParticleSystemRenderer pr = dustObj.GetComponent<ParticleSystemRenderer>();
                Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (pShader == null) pShader = Shader.Find("Particles/Standard Unlit");
                if (pShader != null)
                {
                    Material pm = new Material(pShader);
                    pm.color = Color.white;
                    pr.sharedMaterial = pm;
                }
                pr.shadowCastingMode = ShadowCastingMode.Off;
                pr.receiveShadows = false;
            }

            bool show = !GameSettings.ReduceMotion;
            dustParticles.gameObject.SetActive(show);
            if (show)
            {
                Color mote = Color.Lerp(primaryNeon, Color.white, 0.45f);
                mote.a = 0.45f;
                dustMain.startColor = mote;
            }
        }

        private Material CreateEmissiveMat(string name, Color color, float intensity)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material m = new Material(shader) { name = name, enableInstancing = true };
            SetBaseColor(m, color);
            SetEmission(m, color * intensity);
            return m;
        }

        private static void SetBaseColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        private static void SetEmission(Material m, Color c)
        {
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c);
            }
        }
    }
}
