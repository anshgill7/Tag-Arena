using System;
using TagGame.Visuals;
using UnityEngine;

namespace TagGame
{
    [Serializable]
    public struct MapEntry
    {
        public ArenaMap mapId;
        public string displayName;
        public GameObject mapRoot;
        public Transform runnerSpawn;
        public Transform chaserSpawn;
    }

    public class MapManager : MonoBehaviour
    {
        public static MapManager Instance { get; private set; }

        [SerializeField] private MapEntry[] maps;

        private ArenaMap currentMap = ArenaMap.NeonArena;

        public ArenaMap CurrentMap => currentMap;
        public Transform CurrentRunnerSpawn { get; private set; }
        public Transform CurrentChaserSpawn { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            UpgradeNeonBridgeStairsToRamps();
            SelectMap(currentMap);
        }

        /// <summary>
        /// Replaces legacy box-like Step_E1..E4 / Step_W1..W4 stairs on Neon Arena with smooth ramps
        /// immediately at runtime so existing saved scenes get the bridge ramps without rebuilding.
        /// </summary>
        private void UpgradeNeonBridgeStairsToRamps()
        {
            if (maps == null) return;
            Transform neonRoot = null;
            for (int i = 0; i < maps.Length; i++)
            {
                if (maps[i].mapId == ArenaMap.NeonArena && maps[i].mapRoot != null)
                {
                    neonRoot = maps[i].mapRoot.transform;
                    break;
                }
            }
            if (neonRoot == null) return;

            bool removedAny = false;
            string[] legacySteps = { "Step_E1", "Step_E2", "Step_E3", "Step_E4", "Step_W1", "Step_W2", "Step_W3", "Step_W4" };
            for (int i = 0; i < legacySteps.Length; i++)
            {
                Transform step = neonRoot.Find(legacySteps[i]);
                if (step != null)
                {
                    step.gameObject.SetActive(false);
                    Destroy(step.gameObject);
                    removedAny = true;
                }
            }

            if (!removedAny && neonRoot.Find("Ramp_BridgeE_N") != null) return;

            Material rampMat = null;
            Transform existingRamp = neonRoot.Find("Ramp_North");
            if (existingRamp != null && existingRamp.TryGetComponent(out Renderer r))
                rampMat = r.sharedMaterial;

            CreateRuntimeRamp(neonRoot, "Ramp_BridgeE_N", new Vector3(19f, 1.28f, 10.85f), new Vector3(3.0f, 0.28f, 8.2f), Quaternion.Euler(20f, 0f, 0f), rampMat);
            CreateRuntimeRamp(neonRoot, "Ramp_BridgeE_S", new Vector3(19f, 1.28f, -10.85f), new Vector3(3.0f, 0.28f, 8.2f), Quaternion.Euler(-20f, 0f, 0f), rampMat);
            CreateRuntimeRamp(neonRoot, "Ramp_BridgeW_N", new Vector3(-19f, 1.28f, 10.85f), new Vector3(3.0f, 0.28f, 8.2f), Quaternion.Euler(20f, 0f, 0f), rampMat);
            CreateRuntimeRamp(neonRoot, "Ramp_BridgeW_S", new Vector3(-19f, 1.28f, -10.85f), new Vector3(3.0f, 0.28f, 8.2f), Quaternion.Euler(-20f, 0f, 0f), rampMat);
            Physics.SyncTransforms();
        }

        private void CreateRuntimeRamp(Transform parent, string rampName, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            if (parent.Find(rampName) != null) return;
            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = rampName;
            ramp.transform.SetParent(parent, false);
            ramp.transform.position = pos;
            ramp.transform.localScale = scale;
            ramp.transform.rotation = rot;
            if (mat != null && ramp.TryGetComponent(out Renderer rend))
                rend.sharedMaterial = mat;
        }

        public void SelectMap(ArenaMap mapId)
        {
            currentMap = mapId;
            if (maps == null || maps.Length == 0) return;

            GameObject activeRoot = null;
            for (int i = 0; i < maps.Length; i++)
            {
                bool active = (maps[i].mapId == mapId);
                if (maps[i].mapRoot != null) maps[i].mapRoot.SetActive(active);
                if (active)
                {
                    activeRoot = maps[i].mapRoot;
                    CurrentRunnerSpawn = maps[i].runnerSpawn;
                    CurrentChaserSpawn = maps[i].chaserSpawn;
                }
            }

            Physics.SyncTransforms();
            ApplyMapAtmosphere(mapId);

            ArenaVisualDirector visuals = GetComponent<ArenaVisualDirector>();
            if (visuals == null) visuals = gameObject.AddComponent<ArenaVisualDirector>();
            visuals.ApplyMapVisuals(mapId, activeRoot);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnMapChanged(CurrentRunnerSpawn, CurrentChaserSpawn);
            }
        }

        private void ApplyMapAtmosphere(ArenaMap mapId)
        {
            Light sun = FindDirectionalLight();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            if (mapId == ArenaMap.CargoWarehouse)
            {
                // Golden-hour industrial sunset
                if (sun != null) { sun.color = new Color(1f, 0.78f, 0.55f); sun.intensity = 1.55f; sun.transform.rotation = Quaternion.Euler(26f, -48f, 0f); }
                RenderSettings.ambientSkyColor = new Color(0.45f, 0.34f, 0.28f);
                RenderSettings.ambientEquatorColor = new Color(0.28f, 0.22f, 0.19f);
                RenderSettings.ambientGroundColor = new Color(0.12f, 0.10f, 0.10f);
                RenderSettings.fogColor = new Color(0.20f, 0.15f, 0.13f);
                RenderSettings.fogDensity = 0.011f;
            }
            else if (mapId == ArenaMap.CyberAtrium)
            {
                // Twilight synthwave architectural gallery
                if (sun != null) { sun.color = new Color(0.88f, 0.82f, 1f); sun.intensity = 1.35f; sun.transform.rotation = Quaternion.Euler(46f, 35f, 0f); }
                RenderSettings.ambientSkyColor = new Color(0.32f, 0.24f, 0.48f);
                RenderSettings.ambientEquatorColor = new Color(0.18f, 0.16f, 0.28f);
                RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.14f);
                RenderSettings.fogColor = new Color(0.13f, 0.10f, 0.20f);
                RenderSettings.fogDensity = 0.010f;
            }
            else if (mapId == ArenaMap.MegaCompound)
            {
                // Crisp arctic overcast daylight
                if (sun != null) { sun.color = new Color(0.92f, 0.96f, 1f); sun.intensity = 1.45f; sun.transform.rotation = Quaternion.Euler(55f, -25f, 0f); }
                RenderSettings.ambientSkyColor = new Color(0.42f, 0.50f, 0.62f);
                RenderSettings.ambientEquatorColor = new Color(0.26f, 0.32f, 0.40f);
                RenderSettings.ambientGroundColor = new Color(0.12f, 0.14f, 0.18f);
                RenderSettings.fogColor = new Color(0.16f, 0.21f, 0.28f);
                RenderSettings.fogDensity = 0.0075f;
            }
            else
            {
                // Neon Arena — sleek midnight cyber lighting
                if (sun != null) { sun.color = new Color(0.88f, 0.94f, 1f); sun.intensity = 1.3f; sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f); }
                RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.48f);
                RenderSettings.ambientEquatorColor = new Color(0.14f, 0.18f, 0.26f);
                RenderSettings.ambientGroundColor = new Color(0.06f, 0.08f, 0.12f);
                RenderSettings.fogColor = new Color(0.08f, 0.11f, 0.17f);
                RenderSettings.fogDensity = 0.013f;
            }
        }

        private Light FindDirectionalLight()
        {
            Light[] lights = FindObjectsByType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) return lights[i];
            }
            return null;
        }
    }
}
