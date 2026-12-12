using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TagGame;

namespace TagGame.Editor
{
    public static class TagGameBuilder
    {
        private const string ScenePath = "Assets/Scenes/TagArena.unity";
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string AnimationsDir = "Assets/Animations";
        private const string HumanPrefabPath = "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Basic Motions/Prefabs/Human_BasicMotionsDummy_M.prefab";
        private const string IdleAnimPath = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle01.fbx";
        private const string RunAnimPath = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_Forward.fbx";
        private const string SprintAnimPath = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Sprint/HumanM@Sprint01_Forward.fbx";
        private const string JumpAnimPath = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Jump/HumanM@Jump01.fbx";
        private const string VaultAnimPath = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Jump/HumanM@Jump01 - Begin.fbx";

        [InitializeOnLoadMethod]
        private static void AutoBuildOnFirstOpen()
        {
            if (File.Exists(ScenePath)) return;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    BuildGame();
                }
            };
        }

        [MenuItem("Tools/Tag Game/Build Complete Tag Arena")]
        public static void BuildGame()
        {
            EnsureDirectories();

            // Procedural Arena Textures
            Texture2D floorTex = CreateGridTexture("FloorGridTex", new Color(0.11f, 0.14f, 0.19f), new Color(0.18f, 0.34f, 0.44f));
            Texture2D wallTex = CreatePanelTexture("WallPanelTex", new Color(0.20f, 0.24f, 0.31f), new Color(0.12f, 0.15f, 0.20f));
            Texture2D crateTex = CreateCrateTexture("CrateTex", new Color(0.75f, 0.48f, 0.22f), new Color(0.42f, 0.24f, 0.10f));

            // Create Materials
            Material floorMat = CreateUrpMaterial("FloorMat", Color.white, 0.45f, null, floorTex, new Vector2(18f, 18f));
            Material wallMat = CreateUrpMaterial("WallMat", Color.white, 0.25f, null, wallTex, new Vector2(12f, 2f));
            Material obstacleMat = CreateUrpMaterial("ObstacleMat", new Color(0.75f, 0.82f, 0.92f), 0.35f, null, wallTex, new Vector2(2f, 2f));
            Material platformMat = CreateUrpMaterial("PlatformMat", new Color(0.65f, 0.78f, 0.92f), 0.45f, null, floorTex, new Vector2(3f, 3f));
            Material rampMat = CreateUrpMaterial("RampMat", new Color(0.26f, 0.44f, 0.56f), 0.45f, null, floorTex, new Vector2(2f, 2f));
            Material crateMat = CreateUrpMaterial("CrateMat", Color.white, 0.3f, null, crateTex, Vector2.one);
            Material pillarMat = CreateUrpMaterial("PillarMat", new Color(0.40f, 0.46f, 0.54f), 0.4f);
            Material barrierMat = CreateUrpMaterial("BarrierMat", new Color(0.72f, 0.24f, 0.22f), 0.35f, new Color(0.35f, 0.05f, 0.05f));
            Material chaserMat = CreateUrpMaterial("ChaserMat", new Color(1f, 0.18f, 0.18f), 0.55f, new Color(1.4f, 0.15f, 0.15f));
            Material runnerMat = CreateUrpMaterial("RunnerMat", new Color(0.15f, 0.85f, 1f), 0.55f, new Color(0.15f, 0.95f, 1.4f));
            Material coinMat = CreateUrpMaterial("CoinMat", new Color(1f, 0.85f, 0.15f), 0.85f, new Color(1.8f, 1.3f, 0.15f));
            Material speedMat = CreateUrpMaterial("SpeedPickupMat", new Color(0.15f, 1f, 0.6f), 0.75f, new Color(0.2f, 1.5f, 0.7f));
            Material trapPickupMat = CreateUrpMaterial("TrapPickupMat", new Color(1f, 0.45f, 0.1f), 0.75f, new Color(1.5f, 0.5f, 0.05f));
            Material trackerMat = CreateUrpMaterial("TrackerPickupMat", new Color(0.8f, 0.35f, 1f), 0.75f, new Color(1.1f, 0.3f, 1.6f));
            Material placedTrapMat = CreateUrpMaterial("PlacedTrapMat", new Color(1f, 0.2f, 0.1f), 0.6f, new Color(1.8f, 0.2f, 0.05f));
            Material jumpPadMat = CreateUrpMaterial("JumpPadMat", new Color(0.1f, 0.98f, 1f), 0.85f, new Color(0.2f, 1.6f, 1.8f));
            Material trackerBeaconMat = CreateUrpMaterial("TrackerBeaconMat", new Color(0.85f, 0.25f, 1f), 0.5f, new Color(1.4f, 0.3f, 1.9f));
            Material neonCyanMat = CreateUrpMaterial("NeonCyanMat", new Color(0.1f, 0.95f, 1f), 0.8f, new Color(0.3f, 1.7f, 2.0f));
            Material neonOrangeMat = CreateUrpMaterial("NeonOrangeMat", new Color(1f, 0.5f, 0.1f), 0.8f, new Color(1.8f, 0.7f, 0.1f));
            Material containerRedMat = CreateUrpMaterial("ContainerRedMat", new Color(0.68f, 0.20f, 0.22f), 0.3f, null, wallTex, new Vector2(3f, 1f));
            Material containerBlueMat = CreateUrpMaterial("ContainerBlueMat", new Color(0.18f, 0.36f, 0.62f), 0.3f, null, wallTex, new Vector2(3f, 1f));
            Material containerTealMat = CreateUrpMaterial("ContainerTealMat", new Color(0.14f, 0.48f, 0.46f), 0.3f, null, wallTex, new Vector2(3f, 1f));
            Material neonMagentaMat = CreateUrpMaterial("NeonMagentaMat", new Color(0.95f, 0.20f, 0.85f), 0.8f, new Color(1.7f, 0.25f, 1.5f));
            Material atriumWallMat = CreateUrpMaterial("AtriumWallMat", new Color(0.24f, 0.22f, 0.34f), 0.35f, null, wallTex, new Vector2(3f, 2f));
            Material podOpenMat = CreateUrpMaterial("PodOpenMat", new Color(0.18f, 0.72f, 0.85f), 0.75f, new Color(0.1f, 0.45f, 0.55f));
            Material podOccupiedMat = CreateUrpMaterial("PodOccupiedMat", new Color(0.16f, 0.24f, 0.36f), 0.6f, new Color(0.05f, 0.12f, 0.25f));
            Material podWarnMat = CreateUrpMaterial("PodWarnMat", new Color(1f, 0.15f, 0.15f), 0.7f, new Color(1.8f, 0.15f, 0.1f));
            Material iceBlockMat = CreateUrpMaterial("IceBlockMat", new Color(0.45f, 0.92f, 1f), 0.9f, new Color(0.25f, 0.85f, 1.2f));

            // Create Floor Trap Prefab
            GameObject trapPrefab = CreatePlacedTrapPrefab(placedTrapMat);

            // Create New Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting
            CreateLighting();

            // MAP 1: NEON ARENA (60x60)
            GameObject neonMapRoot = new GameObject("Map_NeonArena");
            BuildArena(neonMapRoot.transform, floorMat, wallMat, obstacleMat, platformMat, rampMat, crateMat, pillarMat, barrierMat);
            CreateNeonTrims(neonMapRoot.transform, neonCyanMat, neonOrangeMat);
            CreateJumpPads(neonMapRoot.transform, jumpPadMat);
            Transform neonRunnerSpawn = CreateEmpty("RunnerSpawn", neonMapRoot.transform, new Vector3(-23f, 0.1f, -23f), Quaternion.Euler(0f, 45f, 0f));
            Transform neonChaserSpawn = CreateEmpty("ChaserSpawn", neonMapRoot.transform, new Vector3(23f, 0.1f, 23f), Quaternion.Euler(0f, -135f, 0f));
            GameObject neonPickups = new GameObject("Pickups");
            neonPickups.transform.SetParent(neonMapRoot.transform);
            CreatePickups(neonPickups.transform, coinMat, speedMat, trapPickupMat, trackerMat);

            // MAP 2: CARGO WAREHOUSE (80x80)
            GameObject warehouseRoot = new GameObject("Map_CargoWarehouse");
            BuildCargoWarehouse(warehouseRoot.transform, floorMat, wallMat, platformMat, rampMat, crateMat, barrierMat,
                containerRedMat, containerBlueMat, containerTealMat, neonOrangeMat, jumpPadMat,
                coinMat, speedMat, trapPickupMat, trackerMat,
                out Transform whRunnerSpawn, out Transform whChaserSpawn);
            warehouseRoot.SetActive(false);

            // MAP 3: CYBER ATRIUM (90x90 Two-Story Mall)
            GameObject atriumRoot = new GameObject("Map_CyberAtrium");
            BuildCyberAtrium(atriumRoot.transform, floorMat, atriumWallMat, platformMat, rampMat, pillarMat, barrierMat,
                neonMagentaMat, neonCyanMat, jumpPadMat, coinMat, speedMat, trapPickupMat, trackerMat,
                out Transform atRunnerSpawn, out Transform atChaserSpawn);
            atriumRoot.SetActive(false);

            // MAP 4: MEGA COMPOUND (120x120 4-Sector Map with Temporary Hiding Pods)
            GameObject megaRoot = new GameObject("Map_MegaCompound");
            BuildMegaCompound(megaRoot.transform, floorMat, wallMat, atriumWallMat, platformMat, rampMat, crateMat, pillarMat, barrierMat,
                containerRedMat, containerBlueMat, containerTealMat, neonCyanMat, neonOrangeMat, neonMagentaMat,
                jumpPadMat, podOpenMat, podOccupiedMat, podWarnMat, coinMat, speedMat, trapPickupMat, trackerMat,
                out Transform megaRunnerSpawn, out Transform megaChaserSpawn);
            megaRoot.SetActive(false);

            Transform runnerSpawn = neonRunnerSpawn;
            Transform chaserSpawn = neonChaserSpawn;

            // Player & Live 3D Menu Orbit Camera
            Volume ppVolume = CreatePostProcessVolume();
            GameObject playerObj = CreatePlayer(runnerSpawn.position, ppVolume);
            TagParticipant playerParticipant = playerObj.GetComponent<TagParticipant>();
            FirstPersonController playerFps = playerObj.GetComponent<FirstPersonController>();
            CreateMenuCamera(playerObj.GetComponentInChildren<Camera>());

            // Build shared Bot Animator Controller ONCE so all bots keep a valid reference
            AnimatorController botAnimController = BuildBotAnimatorController();

            // AI Bot (Primary Opponent)
            GameObject botObj = CreateBot("BotOpponent", chaserSpawn.position, chaserMat, trackerBeaconMat, iceBlockMat, botAnimController, out GameObject trackerBeacon, out GameObject iceBlock);
            TagParticipant botParticipant = botObj.GetComponent<TagParticipant>();
            TagBotAI botAI = botObj.GetComponent<TagBotAI>();

            // 3 Extra Bots for Freeze Tag Mode (1v4)
            TagParticipant[] extraBotParticipants = new TagParticipant[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject eb = CreateBot($"ExtraBot_{i + 1}", runnerSpawn.position + new Vector3(3f * (i + 1), 0f, 0f), runnerMat, trackerBeaconMat, iceBlockMat, botAnimController, out GameObject ebBeacon, out GameObject ebIce);
                TagParticipant ep = eb.GetComponent<TagParticipant>();
                TagBotAI eai = eb.GetComponent<TagBotAI>();
                SetSerializedField(ep, "isPlayer", false);
                SetSerializedField(ep, "opponent", playerParticipant);
                SetSerializedField(ep, "placedTrapPrefab", trapPrefab);
                SetSerializedField(ep, "trackerBeacon", ebBeacon);
                SetSerializedField(ep, "iceBlockVisual", ebIce);
                SetSerializedField(ep, "catchRange", 1.8f);
                SetSerializedField(eai, "targetOpponent", botObj.transform);
                eb.SetActive(false);
                extraBotParticipants[i] = ep;
            }

            // Wire participants together
            SetSerializedField(playerParticipant, "isPlayer", true);
            SetSerializedField(playerParticipant, "opponent", botParticipant);
            SetSerializedField(playerParticipant, "placedTrapPrefab", trapPrefab);
            SetSerializedField(playerParticipant, "catchRange", 1.8f);

            SetSerializedField(botParticipant, "isPlayer", false);
            SetSerializedField(botParticipant, "opponent", playerParticipant);
            SetSerializedField(botParticipant, "placedTrapPrefab", trapPrefab);
            SetSerializedField(botParticipant, "trackerBeacon", trackerBeacon);
            SetSerializedField(botParticipant, "iceBlockVisual", iceBlock);
            SetSerializedField(botParticipant, "catchRange", 1.8f);
            SetSerializedField(botAI, "targetOpponent", playerObj.transform);

            // UI, Audio, Networking, Poki & EventSystem
            GameObject netPlayerPrefab = CreateNetworkPlayerPrefab();
            GameObject netObj = new GameObject("NetworkManager");
            NetworkManager netMgr = netObj.AddComponent<NetworkManager>();
            UnityTransport transport = netObj.AddComponent<UnityTransport>();
            netMgr.NetworkConfig = new NetworkConfig();
            netMgr.NetworkConfig.NetworkTransport = transport;
            netMgr.NetworkConfig.PlayerPrefab = netPlayerPrefab;
            netObj.AddComponent<NetworkMatchManager>();

            GameObject gmObj = new GameObject("GameManager");
            GameManager gm = gmObj.AddComponent<GameManager>();
            MapManager mapMgr = gmObj.AddComponent<MapManager>();
            WireMapManager(mapMgr,
                neonMapRoot, neonRunnerSpawn, neonChaserSpawn,
                warehouseRoot, whRunnerSpawn, whChaserSpawn,
                atriumRoot, atRunnerSpawn, atChaserSpawn,
                megaRoot, megaRunnerSpawn, megaChaserSpawn);
            gmObj.AddComponent<AudioSource>();
            gmObj.AddComponent<TagAudio>();
            gmObj.AddComponent<PokiBridge>();
            UIManager uiManager = CreateUI(gm);

            // Configure Poki WebGL Settings
            PlayerSettings.WebGL.template = "PROJECT:Poki";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;

            // Wire GameManager
            SetSerializedField(gm, "playerParticipant", playerParticipant);
            SetSerializedField(gm, "botParticipant", botParticipant);
            WireExtraBots(gm, extraBotParticipants);
            SetSerializedField(gm, "botAI", botAI);
            SetSerializedField(gm, "playerFps", playerFps);
            SetSerializedField(gm, "runnerSpawnPoint", runnerSpawn);
            SetSerializedField(gm, "chaserSpawnPoint", chaserSpawn);
            SetSerializedField(gm, "uiManager", uiManager);
            SetSerializedField(gm, "chaserMaterial", chaserMat);
            SetSerializedField(gm, "runnerMaterial", runnerMat);

            // Save Scene & Add to Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[TagGameBuilder] Successfully built TagArena scene and prefabs!");
        }

        private static void EnsureDirectories()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder(MaterialsDir)) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(PrefabsDir)) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(AnimationsDir)) AssetDatabase.CreateFolder("Assets", "Animations");
        }

        private static Material CreateUrpMaterial(string name, Color baseColor, float smoothness, Color? emission = null, Texture2D baseMap = null, Vector2? tiling = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            if (baseMap != null)
            {
                mat.SetTexture("_BaseMap", baseMap);
                mat.SetTexture("_MainTex", baseMap);
                if (tiling.HasValue) mat.SetTextureScale("_BaseMap", tiling.Value);
            }

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static float GrainHash(int x, int y)
        {
            int n = (x * 374761393 + y * 668265263) ^ (x * y * 1274126177);
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xFF) / 255f - 0.5f;
        }

        private static Color AddGrain(Color c, float amount)
        {
            return new Color(
                Mathf.Clamp01(c.r + amount),
                Mathf.Clamp01(c.g + amount),
                Mathf.Clamp01(c.b + amount),
                1f);
        }

        private static Texture2D CreateGridTexture(string name, Color fill, Color line)
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color ao = fill * 0.55f;
            Color highlight = Color.Lerp(fill, Color.white, 0.14f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool border = x < 3 || y < 3 || x > size - 4 || y > size - 4;
                    bool seamAo = x == 3 || y == 3 || x == size - 4 || y == size - 4;
                    bool bevel = x == 4 || y == size - 5;
                    bool sub = (x % 64 < 2) || (y % 64 < 2);

                    Color c = fill;
                    if (border) c = line;
                    else if (seamAo) c = ao;
                    else if (bevel) c = highlight;
                    else if (sub) c = Color.Lerp(fill, line, 0.28f);

                    float g = GrainHash(x, y) * 0.045f + GrainHash(x / 3, y / 3) * 0.03f;
                    tex.SetPixel(x, y, AddGrain(c, g));
                }
            }
            tex.Apply();
            return SaveTextureAsset(tex, name);
        }

        private static Texture2D CreatePanelTexture(string name, Color fill, Color seam)
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bevelHi = Color.Lerp(fill, Color.white, 0.12f);
            Color rivet = seam * 0.8f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool border = x < 5 || y < 5 || x > size - 6 || y > size - 6 || (y > 125 && y < 131);
                    bool hiEdge = (!border) && (x == 5 || y == size - 6 || y == 125);
                    bool isRivet = ((x > 12 && x < 18) || (x > size - 19 && x < size - 13))
                        && ((y > 12 && y < 18) || (y > 114 && y < 120) || (y > 136 && y < 142) || (y > size - 19 && y < size - 13));

                    Color c = border ? seam : (isRivet ? rivet : (hiEdge ? bevelHi : fill));
                    float g = GrainHash(x, y) * 0.04f + GrainHash(x / 4, y / 4) * 0.035f;
                    tex.SetPixel(x, y, AddGrain(c, g));
                }
            }
            tex.Apply();
            return SaveTextureAsset(tex, name);
        }

        private static Texture2D CreateCrateTexture(string name, Color fill, Color frame)
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color shadow = frame * 0.65f;
            Color hi = Color.Lerp(frame, Color.white, 0.14f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool border = x < 22 || y < 22 || x > size - 23 || y > size - 23;
                    bool innerShadow = !border && (x < 26 || y < 26 || x > size - 27 || y > size - 27);
                    bool diag = Mathf.Abs(x - y) < 11 || Mathf.Abs((size - 1 - x) - y) < 11;
                    bool plankGap = !border && !diag && (y % 42 < 2);
                    bool outerHi = border && (x == 1 || y == size - 2);

                    Color c = outerHi ? hi : ((border || diag) ? frame : (innerShadow || plankGap ? shadow : fill));
                    float woodStreak = GrainHash(x / 8, y) * 0.055f + GrainHash(x, y) * 0.025f;
                    tex.SetPixel(x, y, AddGrain(c, woodStreak));
                }
            }
            tex.Apply();
            return SaveTextureAsset(tex, name);
        }

        private static Texture2D SaveTextureAsset(Texture2D tex, string name)
        {
            string path = $"{MaterialsDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static GameObject CreateNetworkPlayerPrefab()
        {
            string path = $"{PrefabsDir}/NetworkPlayer.prefab";
            GameObject temp = new GameObject("NetworkPlayer");
            temp.AddComponent<NetworkObject>();
            temp.AddComponent<NetworkPlayerSync>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static GameObject CreatePlacedTrapPrefab(Material mat)
        {
            string path = $"{PrefabsDir}/PlacedTrap.prefab";
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            temp.name = "PlacedTrap";
            temp.transform.localScale = new Vector3(1.8f, 0.06f, 1.8f);
            temp.GetComponent<Renderer>().sharedMaterial = mat;
            Collider col = temp.GetComponent<Collider>();
            col.isTrigger = true;
            temp.AddComponent<FloorTrap>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static void CreateLighting()
        {
            GameObject lightObj = new GameObject("Directional Light");
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.color = new Color(1f, 0.96f, 0.92f);
            light.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.30f, 0.45f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.17f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.10f, 0.14f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.07f, 0.10f, 0.16f);
            RenderSettings.fogDensity = 0.012f;

            // Accent Arena Point Lights for depth & highlights
            CreatePointLight("CenterLight", new Vector3(0f, 7f, 0f), new Color(0.55f, 0.85f, 1f), 22f, 26f);
            CreatePointLight("EastBridgeLight", new Vector3(19f, 6f, 0f), new Color(1f, 0.65f, 0.35f), 16f, 20f);
            CreatePointLight("WestBridgeLight", new Vector3(-19f, 6f, 0f), new Color(0.35f, 0.85f, 1f), 16f, 20f);
        }

        private static void CreatePointLight(string name, Vector3 pos, Color color, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.position = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
        }

        private static void CreateNeonTrims(Transform parent, Material cyanMat, Material orangeMat)
        {
            // Perimeter wall base neon strips
            CreateTrim("Trim_N", parent, new Vector3(0f, 0.12f, 29.95f), new Vector3(59.8f, 0.16f, 0.12f), cyanMat);
            CreateTrim("Trim_S", parent, new Vector3(0f, 0.12f, -29.95f), new Vector3(59.8f, 0.16f, 0.12f), cyanMat);
            CreateTrim("Trim_E", parent, new Vector3(29.95f, 0.12f, 0f), new Vector3(0.12f, 0.16f, 59.8f), cyanMat);
            CreateTrim("Trim_W", parent, new Vector3(-29.95f, 0.12f, 0f), new Vector3(0.12f, 0.16f, 59.8f), cyanMat);

            // Central platform & bridge edge trims (flush with top edge so only outer rim glows)
            CreateTrim("Trim_Center", parent, new Vector3(0f, 1.15f, 0f), new Vector3(8.08f, 0.08f, 8.08f), cyanMat);
            CreateTrim("Trim_BridgeE", parent, new Vector3(19f, 2.75f, 0f), new Vector3(3.56f, 0.08f, 14.06f), orangeMat);
            CreateTrim("Trim_BridgeW", parent, new Vector3(-19f, 2.75f, 0f), new Vector3(3.56f, 0.08f, 14.06f), orangeMat);
        }

        private static void CreateTrim(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            obj.transform.localScale = scale;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            obj.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void BuildArena(
            Transform parent,
            Material floorMat,
            Material wallMat,
            Material obstacleMat,
            Material platformMat,
            Material rampMat,
            Material crateMat,
            Material pillarMat,
            Material barrierMat)
        {
            // 60x60 Floor
            CreateBox("Floor", parent, new Vector3(0f, -0.25f, 0f), new Vector3(60f, 0.5f, 60f), floorMat);

            // 4 Perimeter Walls (60x60)
            CreateBox("Wall_North", parent, new Vector3(0f, 3.5f, 30.25f), new Vector3(61f, 7f, 0.5f), wallMat);
            CreateBox("Wall_South", parent, new Vector3(0f, 3.5f, -30.25f), new Vector3(61f, 7f, 0.5f), wallMat);
            CreateBox("Wall_East", parent, new Vector3(30.25f, 3.5f, 0f), new Vector3(0.5f, 7f, 60f), wallMat);
            CreateBox("Wall_West", parent, new Vector3(-30.25f, 3.5f, 0f), new Vector3(0.5f, 7f, 60f), wallMat);

            // Central Citadel Platform (8x8) with 4 Ramps & Corner Arch Pillars
            CreateBox("CenterPlatform", parent, new Vector3(0f, 0.6f, 0f), new Vector3(8f, 1.2f, 8f), platformMat);
            CreateBox("Ramp_North", parent, new Vector3(0f, 0.55f, 6.2f), new Vector3(3.4f, 0.25f, 4.8f), rampMat, Quaternion.Euler(15f, 0f, 0f));
            CreateBox("Ramp_South", parent, new Vector3(0f, 0.55f, -6.2f), new Vector3(3.4f, 0.25f, 4.8f), rampMat, Quaternion.Euler(-15f, 0f, 0f));
            CreateBox("Ramp_East", parent, new Vector3(6.2f, 0.55f, 0f), new Vector3(4.8f, 0.25f, 3.4f), rampMat, Quaternion.Euler(0f, 0f, -15f));
            CreateBox("Ramp_West", parent, new Vector3(-6.2f, 0.55f, 0f), new Vector3(4.8f, 0.25f, 3.4f), rampMat, Quaternion.Euler(0f, 0f, 15f));

            CreateCylinder("CenterPillar_NE", parent, new Vector3(3.2f, 2.4f, 3.2f), new Vector3(0.8f, 1.2f, 0.8f), pillarMat);
            CreateCylinder("CenterPillar_NW", parent, new Vector3(-3.2f, 2.4f, 3.2f), new Vector3(0.8f, 1.2f, 0.8f), pillarMat);
            CreateCylinder("CenterPillar_SE", parent, new Vector3(3.2f, 2.4f, -3.2f), new Vector3(0.8f, 1.2f, 0.8f), pillarMat);
            CreateCylinder("CenterPillar_SW", parent, new Vector3(-3.2f, 2.4f, -3.2f), new Vector3(0.8f, 1.2f, 0.8f), pillarMat);

            // 2 Elevated Side Walkways / Bridges (East & West, 2.4m headroom underneath) with Smooth Ramps
            CreateBox("Bridge_East", parent, new Vector3(19f, 2.6f, 0f), new Vector3(3.5f, 0.4f, 14f), platformMat);
            CreateBox("Bridge_West", parent, new Vector3(-19f, 2.6f, 0f), new Vector3(3.5f, 0.4f, 14f), platformMat);
            // Smooth Ramps up to East Bridge
            CreateBox("Ramp_BridgeE_N", parent, new Vector3(19f, 1.28f, 10.85f), new Vector3(3.0f, 0.28f, 8.2f), rampMat, Quaternion.Euler(20f, 0f, 0f));
            CreateBox("Ramp_BridgeE_S", parent, new Vector3(19f, 1.28f, -10.85f), new Vector3(3.0f, 0.28f, 8.2f), rampMat, Quaternion.Euler(-20f, 0f, 0f));
            // Smooth Ramps up to West Bridge
            CreateBox("Ramp_BridgeW_N", parent, new Vector3(-19f, 1.28f, 10.85f), new Vector3(3.0f, 0.28f, 8.2f), rampMat, Quaternion.Euler(20f, 0f, 0f));
            CreateBox("Ramp_BridgeW_S", parent, new Vector3(-19f, 1.28f, -10.85f), new Vector3(3.0f, 0.28f, 8.2f), rampMat, Quaternion.Euler(-20f, 0f, 0f));

            // 4 Cylindrical Mid-Ring Pillars
            CreateCylinder("RingPillar_NE", parent, new Vector3(12.5f, 2.5f, 12.5f), new Vector3(2.4f, 2.5f, 2.4f), pillarMat);
            CreateCylinder("RingPillar_NW", parent, new Vector3(-12.5f, 2.5f, 12.5f), new Vector3(2.4f, 2.5f, 2.4f), pillarMat);
            CreateCylinder("RingPillar_SE", parent, new Vector3(12.5f, 2.5f, -12.5f), new Vector3(2.4f, 2.5f, 2.4f), pillarMat);
            CreateCylinder("RingPillar_SW", parent, new Vector3(-12.5f, 2.5f, -12.5f), new Vector3(2.4f, 2.5f, 2.4f), pillarMat);

            // 4 L-Shaped Corner Bunkers (great for breaking line-of-sight & corner jukes)
            CreateBox("Bunker_NE_A", parent, new Vector3(21f, 1.75f, 18f), new Vector3(7f, 3.5f, 1.1f), obstacleMat);
            CreateBox("Bunker_NE_B", parent, new Vector3(18f, 1.75f, 21f), new Vector3(1.1f, 3.5f, 7f), obstacleMat);
            CreateBox("Bunker_NW_A", parent, new Vector3(-21f, 1.75f, 18f), new Vector3(7f, 3.5f, 1.1f), obstacleMat);
            CreateBox("Bunker_NW_B", parent, new Vector3(-18f, 1.75f, 21f), new Vector3(1.1f, 3.5f, 7f), obstacleMat);
            CreateBox("Bunker_SE_A", parent, new Vector3(21f, 1.75f, -18f), new Vector3(7f, 3.5f, 1.1f), obstacleMat);
            CreateBox("Bunker_SE_B", parent, new Vector3(18f, 1.75f, -21f), new Vector3(1.1f, 3.5f, 7f), obstacleMat);
            CreateBox("Bunker_SW_A", parent, new Vector3(-21f, 1.75f, -18f), new Vector3(7f, 3.5f, 1.1f), obstacleMat);
            CreateBox("Bunker_SW_B", parent, new Vector3(-18f, 1.75f, -21f), new Vector3(1.1f, 3.5f, 7f), obstacleMat);

            // North & South Cover Walls + Low Vaultable Barriers
            CreateBox("Cover_North", parent, new Vector3(0f, 1.6f, 18f), new Vector3(10f, 3.2f, 1.2f), obstacleMat);
            CreateBox("Cover_South", parent, new Vector3(0f, 1.6f, -18f), new Vector3(10f, 3.2f, 1.2f), obstacleMat);
            CreateBox("Barrier_N1", parent, new Vector3(-9f, 0.5f, 14f), new Vector3(4.5f, 1.0f, 0.8f), barrierMat);
            CreateBox("Barrier_N2", parent, new Vector3(9f, 0.5f, 14f), new Vector3(4.5f, 1.0f, 0.8f), barrierMat);
            CreateBox("Barrier_S1", parent, new Vector3(-9f, 0.5f, -14f), new Vector3(4.5f, 1.0f, 0.8f), barrierMat);
            CreateBox("Barrier_S2", parent, new Vector3(9f, 0.5f, -14f), new Vector3(4.5f, 1.0f, 0.8f), barrierMat);

            // Scattered Crates for Juking & Cover
            CreateBox("Crate_1", parent, new Vector3(11f, 0.9f, 5f), new Vector3(2.0f, 1.8f, 2.0f), crateMat);
            CreateBox("Crate_2", parent, new Vector3(-11f, 0.9f, -5f), new Vector3(2.0f, 1.8f, 2.0f), crateMat);
            CreateBox("Crate_3", parent, new Vector3(-11f, 0.7f, 5f), new Vector3(1.8f, 1.4f, 1.8f), crateMat);
            CreateBox("Crate_4", parent, new Vector3(11f, 0.7f, -5f), new Vector3(1.8f, 1.4f, 1.8f), crateMat);
            CreateBox("Crate_5", parent, new Vector3(0f, 0.85f, 24.5f), new Vector3(2.4f, 1.7f, 2.4f), crateMat);
            CreateBox("Crate_6", parent, new Vector3(0f, 0.85f, -24.5f), new Vector3(2.4f, 1.7f, 2.4f), crateMat);
        }

        private static void BuildCargoWarehouse(
            Transform parent,
            Material floorMat,
            Material wallMat,
            Material platformMat,
            Material rampMat,
            Material crateMat,
            Material barrierMat,
            Material redContainer,
            Material blueContainer,
            Material tealContainer,
            Material neonOrange,
            Material jumpPadMat,
            Material coinMat,
            Material speedMat,
            Material trapMat,
            Material trackerMat,
            out Transform runnerSpawn,
            out Transform chaserSpawn)
        {
            // 80x80 Industrial Warehouse Floor & 9m Perimeter Walls
            CreateBox("Floor", parent, new Vector3(0f, -0.25f, 0f), new Vector3(80f, 0.5f, 80f), floorMat);
            CreateBox("Wall_North", parent, new Vector3(0f, 4.5f, 40.25f), new Vector3(81f, 9f, 0.5f), wallMat);
            CreateBox("Wall_South", parent, new Vector3(0f, 4.5f, -40.25f), new Vector3(81f, 9f, 0.5f), wallMat);
            CreateBox("Wall_East", parent, new Vector3(40.25f, 4.5f, 0f), new Vector3(0.5f, 9f, 80f), wallMat);
            CreateBox("Wall_West", parent, new Vector3(-40.25f, 4.5f, 0f), new Vector3(0.5f, 9f, 80f), wallMat);

            CreateTrim("Trim_WH_N", parent, new Vector3(0f, 0.14f, 39.95f), new Vector3(79.6f, 0.18f, 0.12f), neonOrange);
            CreateTrim("Trim_WH_S", parent, new Vector3(0f, 0.14f, -39.95f), new Vector3(79.6f, 0.18f, 0.12f), neonOrange);
            CreateTrim("Trim_WH_E", parent, new Vector3(39.95f, 0.14f, 0f), new Vector3(0.12f, 0.18f, 79.6f), neonOrange);
            CreateTrim("Trim_WH_W", parent, new Vector3(-39.95f, 0.14f, 0f), new Vector3(0.12f, 0.18f, 79.6f), neonOrange);

            // Shipping Container Rows (leaving clean alleys for chases & traps)
            CreateBox("Container_C1", parent, new Vector3(-8f, 1.4f, 0f), new Vector3(3.4f, 2.8f, 12f), redContainer);
            CreateBox("Container_C2", parent, new Vector3(8f, 1.4f, 0f), new Vector3(3.4f, 2.8f, 12f), blueContainer);
            CreateBox("Container_N1", parent, new Vector3(-18f, 1.4f, 18f), new Vector3(12f, 2.8f, 3.4f), tealContainer);
            CreateBox("Container_N2", parent, new Vector3(18f, 1.4f, 18f), new Vector3(12f, 2.8f, 3.4f), redContainer);
            CreateBox("Container_S1", parent, new Vector3(-18f, 1.4f, -18f), new Vector3(12f, 2.8f, 3.4f), blueContainer);
            CreateBox("Container_S2", parent, new Vector3(18f, 1.4f, -18f), new Vector3(12f, 2.8f, 3.4f), tealContainer);
            // Outer flank double-stacked containers
            CreateBox("Container_W1", parent, new Vector3(-28f, 1.4f, 0f), new Vector3(3.6f, 2.8f, 14f), redContainer);
            CreateBox("Container_W2", parent, new Vector3(-28f, 4.2f, 0f), new Vector3(3.6f, 2.8f, 10f), blueContainer);
            CreateBox("Container_E1", parent, new Vector3(28f, 1.4f, 0f), new Vector3(3.6f, 2.8f, 14f), tealContainer);
            CreateBox("Container_E2", parent, new Vector3(28f, 4.2f, 0f), new Vector3(3.6f, 2.8f, 10f), redContainer);

            // High Overhead Catwalk Cross (y = 3.8m — drop off to trigger Parkour Landing Roll!)
            CreateBox("Catwalk_Center", parent, new Vector3(0f, 3.8f, 0f), new Vector3(20f, 0.35f, 3.6f), platformMat);
            CreateBox("Catwalk_North", parent, new Vector3(0f, 3.8f, 13f), new Vector3(3.6f, 0.35f, 24f), platformMat);
            CreateBox("Catwalk_South", parent, new Vector3(0f, 3.8f, -13f), new Vector3(3.6f, 0.35f, 24f), platformMat);
            CreateTrim("Trim_Catwalk", parent, new Vector3(0f, 3.98f, 0f), new Vector3(20.1f, 0.06f, 3.68f), neonOrange);

            // 2 Long Ramps up to North & South Catwalk ends
            CreateBox("Ramp_WH_N", parent, new Vector3(0f, 1.85f, 30.5f), new Vector3(3.4f, 0.3f, 12.5f), rampMat, Quaternion.Euler(18f, 0f, 0f));
            CreateBox("Ramp_WH_S", parent, new Vector3(0f, 1.85f, -30.5f), new Vector3(3.4f, 0.3f, 12.5f), rampMat, Quaternion.Euler(-18f, 0f, 0f));

            // Parkour Crates & Vaultable Barriers
            CreateBox("Crate_WH1", parent, new Vector3(-16f, 0.9f, 0f), new Vector3(2.2f, 1.8f, 2.2f), crateMat);
            CreateBox("Crate_WH2", parent, new Vector3(16f, 0.9f, 0f), new Vector3(2.2f, 1.8f, 2.2f), crateMat);
            CreateBox("Crate_WH3", parent, new Vector3(0f, 0.8f, 9f), new Vector3(2.0f, 1.6f, 2.0f), crateMat);
            CreateBox("Crate_WH4", parent, new Vector3(0f, 0.8f, -9f), new Vector3(2.0f, 1.6f, 2.0f), crateMat);
            CreateBox("Barrier_WH1", parent, new Vector3(-12f, 0.5f, 10f), new Vector3(5f, 1.0f, 0.8f), barrierMat);
            CreateBox("Barrier_WH2", parent, new Vector3(12f, 0.5f, -10f), new Vector3(5f, 1.0f, 0.8f), barrierMat);
            CreateBox("Barrier_WH3", parent, new Vector3(12f, 0.5f, 10f), new Vector3(5f, 1.0f, 0.8f), barrierMat);
            CreateBox("Barrier_WH4", parent, new Vector3(-12f, 0.5f, -10f), new Vector3(5f, 1.0f, 0.8f), barrierMat);

            // 6 Jump Pads to launch onto containers & catwalks
            Vector3[] pads =
            {
                new Vector3(-13f, 0.08f, 0f),
                new Vector3(13f, 0.08f, 0f),
                new Vector3(-24f, 0.08f, 24f),
                new Vector3(24f, 0.08f, 24f),
                new Vector3(-24f, 0.08f, -24f),
                new Vector3(24f, 0.08f, -24f)
            };
            for (int i = 0; i < pads.Length; i++)
            {
                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = $"JumpPad_WH_{i + 1}";
                pad.transform.SetParent(parent);
                pad.transform.position = pads[i];
                pad.transform.localScale = new Vector3(2.2f, 0.08f, 2.2f);
                pad.GetComponent<Renderer>().sharedMaterial = jumpPadMat;
                pad.GetComponent<Collider>().isTrigger = true;
                pad.AddComponent<JumpPad>();
            }

            runnerSpawn = CreateEmpty("RunnerSpawn", parent, new Vector3(-32f, 0.1f, -32f), Quaternion.Euler(0f, 45f, 0f));
            chaserSpawn = CreateEmpty("ChaserSpawn", parent, new Vector3(32f, 0.1f, 32f), Quaternion.Euler(0f, -135f, 0f));

            // Pickups (16 Coins + 8 Chaser Abilities)
            GameObject pickups = new GameObject("Pickups");
            pickups.transform.SetParent(parent);
            Vector3[] coins =
            {
                new Vector3(0f, 4.7f, 0f),
                new Vector3(0f, 4.7f, 15f),
                new Vector3(0f, 4.7f, -15f),
                new Vector3(-8f, 3.6f, 0f),
                new Vector3(8f, 3.6f, 0f),
                new Vector3(0f, 0.9f, 0f),
                new Vector3(-18f, 0.9f, 10f),
                new Vector3(18f, 0.9f, 10f),
                new Vector3(-18f, 0.9f, -10f),
                new Vector3(18f, 0.9f, -10f),
                new Vector3(-34f, 0.9f, 0f),
                new Vector3(34f, 0.9f, 0f),
                new Vector3(0f, 0.9f, 24f),
                new Vector3(0f, 0.9f, -24f),
                new Vector3(-30f, 0.9f, 28f),
                new Vector3(30f, 0.9f, -28f)
            };
            for (int i = 0; i < coins.Length; i++)
            {
                GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                c.name = $"Coin_WH_{i + 1}";
                c.transform.SetParent(pickups.transform);
                c.transform.position = coins[i];
                c.transform.localScale = new Vector3(0.75f, 0.1f, 0.75f);
                c.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                c.GetComponent<Renderer>().sharedMaterial = coinMat;
                c.GetComponent<Collider>().isTrigger = true;
                c.AddComponent<PickupItem>().Configure(PickupKind.Coin, AbilityType.None, 100, 4.5f);
            }

            (Vector3 pos, AbilityType type, Material mat, string label)[] abs =
            {
                (new Vector3(-18f, 1.0f, 25f), AbilityType.SpeedSurge, speedMat, "WH_Speed_1"),
                (new Vector3(18f, 1.0f, -25f), AbilityType.SpeedSurge, speedMat, "WH_Speed_2"),
                (new Vector3(0f, 1.0f, 16f), AbilityType.SnareTrap, trapMat, "WH_Trap_1"),
                (new Vector3(0f, 1.0f, -16f), AbilityType.SnareTrap, trapMat, "WH_Trap_2"),
                (new Vector3(-22f, 1.0f, 0f), AbilityType.SnareTrap, trapMat, "WH_Trap_3"),
                (new Vector3(22f, 1.0f, 0f), AbilityType.SpeedSurge, speedMat, "WH_Speed_3"),
                (new Vector3(28f, 1.0f, 14f), AbilityType.TrackerPulse, trackerMat, "WH_Tracker_1"),
                (new Vector3(-28f, 1.0f, -14f), AbilityType.TrackerPulse, trackerMat, "WH_Tracker_2")
            };
            for (int i = 0; i < abs.Length; i++)
            {
                GameObject ab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ab.name = abs[i].label;
                ab.transform.SetParent(pickups.transform);
                ab.transform.position = abs[i].pos;
                ab.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
                ab.transform.rotation = Quaternion.Euler(25f, 45f, 25f);
                ab.GetComponent<Renderer>().sharedMaterial = abs[i].mat;
                ab.GetComponent<Collider>().isTrigger = true;
                ab.AddComponent<PickupItem>().Configure(PickupKind.ChaserAbility, abs[i].type, 0, 8f);
            }
        }

        private static void BuildCyberAtrium(
            Transform parent,
            Material floorMat,
            Material atriumWallMat,
            Material platformMat,
            Material rampMat,
            Material pillarMat,
            Material barrierMat,
            Material neonMagenta,
            Material neonCyan,
            Material jumpPadMat,
            Material coinMat,
            Material speedMat,
            Material trapMat,
            Material trackerMat,
            out Transform runnerSpawn,
            out Transform chaserSpawn)
        {
            // 90x90 Two-Story Atrium Floor & 10m Perimeter Walls
            CreateBox("Floor", parent, new Vector3(0f, -0.25f, 0f), new Vector3(90f, 0.5f, 90f), floorMat);
            CreateBox("Wall_North", parent, new Vector3(0f, 5f, 45.25f), new Vector3(91f, 10f, 0.5f), atriumWallMat);
            CreateBox("Wall_South", parent, new Vector3(0f, 5f, -45.25f), new Vector3(91f, 10f, 0.5f), atriumWallMat);
            CreateBox("Wall_East", parent, new Vector3(45.25f, 5f, 0f), new Vector3(0.5f, 10f, 90f), atriumWallMat);
            CreateBox("Wall_West", parent, new Vector3(-45.25f, 5f, 0f), new Vector3(0.5f, 10f, 90f), atriumWallMat);

            CreateTrim("Trim_AT_N", parent, new Vector3(0f, 0.14f, 44.95f), new Vector3(89.6f, 0.18f, 0.12f), neonMagenta);
            CreateTrim("Trim_AT_S", parent, new Vector3(0f, 0.14f, -44.95f), new Vector3(89.6f, 0.18f, 0.12f), neonMagenta);
            CreateTrim("Trim_AT_E", parent, new Vector3(44.95f, 0.14f, 0f), new Vector3(0.12f, 0.18f, 89.6f), neonCyan);
            CreateTrim("Trim_AT_W", parent, new Vector3(-44.95f, 0.14f, 0f), new Vector3(0.12f, 0.18f, 89.6f), neonCyan);

            // Central Atrium Monument & 4 Vaultable Planter Benches
            CreateBox("CenterMonumentBase", parent, new Vector3(0f, 0.5f, 0f), new Vector3(9f, 1.0f, 9f), platformMat);
            CreateCylinder("CenterMonumentSpire", parent, new Vector3(0f, 3.6f, 0f), new Vector3(2.2f, 3.0f, 2.2f), neonMagenta);
            CreateBox("Bench_N", parent, new Vector3(0f, 0.45f, 11f), new Vector3(6f, 0.9f, 1.0f), barrierMat);
            CreateBox("Bench_S", parent, new Vector3(0f, 0.45f, -11f), new Vector3(6f, 0.9f, 1.0f), barrierMat);
            CreateBox("Bench_E", parent, new Vector3(11f, 0.45f, 0f), new Vector3(1.0f, 0.9f, 6f), barrierMat);
            CreateBox("Bench_W", parent, new Vector3(-11f, 0.45f, 0f), new Vector3(1.0f, 0.9f, 6f), barrierMat);

            // Upper Balcony Ring (y = 4.2m — drop off to trigger Parkour Landing Roll!)
            CreateBox("Balcony_North", parent, new Vector3(0f, 4.2f, 26f), new Vector3(58f, 0.4f, 6f), platformMat);
            CreateBox("Balcony_South", parent, new Vector3(0f, 4.2f, -26f), new Vector3(58f, 0.4f, 6f), platformMat);
            CreateBox("Balcony_East", parent, new Vector3(26f, 4.2f, 0f), new Vector3(6f, 0.4f, 46f), platformMat);
            CreateBox("Balcony_West", parent, new Vector3(-26f, 4.2f, 0f), new Vector3(6f, 0.4f, 46f), platformMat);
            // 2 Cross-Atrium Skybridges at Balcony level
            CreateBox("Balcony_BridgeN", parent, new Vector3(0f, 4.2f, 12f), new Vector3(46f, 0.35f, 3.4f), platformMat);
            CreateBox("Balcony_BridgeS", parent, new Vector3(0f, 4.2f, -12f), new Vector3(46f, 0.35f, 3.4f), platformMat);

            CreateTrim("Trim_BalN", parent, new Vector3(0f, 4.41f, 23.02f), new Vector3(52f, 0.08f, 0.12f), neonCyan);
            CreateTrim("Trim_BalS", parent, new Vector3(0f, 4.41f, -23.02f), new Vector3(52f, 0.08f, 0.12f), neonCyan);
            CreateTrim("Trim_BalE", parent, new Vector3(23.02f, 4.41f, 0f), new Vector3(0.12f, 0.08f, 46f), neonMagenta);
            CreateTrim("Trim_BalW", parent, new Vector3(-23.02f, 4.41f, 0f), new Vector3(0.12f, 0.08f, 46f), neonMagenta);

            // 4 Escalator Ramps connecting Ground Floor <-> Upper Balcony Ring
            CreateBox("Ramp_AT_N", parent, new Vector3(0f, 2.05f, 35.2f), new Vector3(3.6f, 0.3f, 13.8f), rampMat, Quaternion.Euler(18f, 0f, 0f));
            CreateBox("Ramp_AT_S", parent, new Vector3(0f, 2.05f, -35.2f), new Vector3(3.6f, 0.3f, 13.8f), rampMat, Quaternion.Euler(-18f, 0f, 0f));
            CreateBox("Ramp_AT_E", parent, new Vector3(35.2f, 2.05f, 0f), new Vector3(13.8f, 0.3f, 3.6f), rampMat, Quaternion.Euler(0f, 0f, -18f));
            CreateBox("Ramp_AT_W", parent, new Vector3(-35.2f, 2.05f, 0f), new Vector3(13.8f, 0.3f, 3.6f), rampMat, Quaternion.Euler(0f, 0f, 18f));

            // 8 Support Columns
            Vector3[] cols =
            {
                new Vector3(23f, 2.1f, 23f), new Vector3(-23f, 2.1f, 23f),
                new Vector3(23f, 2.1f, -23f), new Vector3(-23f, 2.1f, -23f),
                new Vector3(23f, 2.1f, 10f), new Vector3(-23f, 2.1f, 10f),
                new Vector3(23f, 2.1f, -10f), new Vector3(-23f, 2.1f, -10f)
            };
            for (int i = 0; i < cols.Length; i++)
            {
                CreateCylinder($"Column_AT_{i + 1}", parent, cols[i], new Vector3(1.6f, 2.1f, 1.6f), pillarMat);
            }

            // 4 Dual-Exit Side Lounges (no dead ends!)
            CreateBox("Lounge_NE_1", parent, new Vector3(34f, 1.8f, 22f), new Vector3(10f, 3.6f, 1.0f), atriumWallMat);
            CreateBox("Lounge_NE_2", parent, new Vector3(22f, 1.8f, 34f), new Vector3(1.0f, 3.6f, 10f), atriumWallMat);
            CreateBox("Lounge_NW_1", parent, new Vector3(-34f, 1.8f, 22f), new Vector3(10f, 3.6f, 1.0f), atriumWallMat);
            CreateBox("Lounge_NW_2", parent, new Vector3(-22f, 1.8f, 34f), new Vector3(1.0f, 3.6f, 10f), atriumWallMat);
            CreateBox("Lounge_SE_1", parent, new Vector3(34f, 1.8f, -22f), new Vector3(10f, 3.6f, 1.0f), atriumWallMat);
            CreateBox("Lounge_SE_2", parent, new Vector3(22f, 1.8f, -34f), new Vector3(1.0f, 3.6f, 10f), atriumWallMat);
            CreateBox("Lounge_SW_1", parent, new Vector3(-34f, 1.8f, -22f), new Vector3(10f, 3.6f, 1.0f), atriumWallMat);
            CreateBox("Lounge_SW_2", parent, new Vector3(-22f, 1.8f, -34f), new Vector3(1.0f, 3.6f, 10f), atriumWallMat);

            // 4 Ground-to-Balcony Jump Pads
            Vector3[] pads =
            {
                new Vector3(17f, 0.08f, 17f),
                new Vector3(-17f, 0.08f, 17f),
                new Vector3(17f, 0.08f, -17f),
                new Vector3(-17f, 0.08f, -17f)
            };
            for (int i = 0; i < pads.Length; i++)
            {
                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = $"JumpPad_AT_{i + 1}";
                pad.transform.SetParent(parent);
                pad.transform.position = pads[i];
                pad.transform.localScale = new Vector3(2.2f, 0.08f, 2.2f);
                pad.GetComponent<Renderer>().sharedMaterial = jumpPadMat;
                pad.GetComponent<Collider>().isTrigger = true;
                pad.AddComponent<JumpPad>();
            }

            runnerSpawn = CreateEmpty("RunnerSpawn", parent, new Vector3(-36f, 0.1f, -36f), Quaternion.Euler(0f, 45f, 0f));
            chaserSpawn = CreateEmpty("ChaserSpawn", parent, new Vector3(36f, 0.1f, 36f), Quaternion.Euler(0f, -135f, 0f));

            // 18 Gold Coins (Ground Atrium, Side Lounges, Balcony Ring & Skybridges)
            GameObject pickups = new GameObject("Pickups");
            pickups.transform.SetParent(parent);
            Vector3[] coins =
            {
                new Vector3(0f, 5.1f, 12f),
                new Vector3(0f, 5.1f, -12f),
                new Vector3(0f, 5.1f, 26f),
                new Vector3(0f, 5.1f, -26f),
                new Vector3(26f, 5.1f, 0f),
                new Vector3(-26f, 5.1f, 0f),
                new Vector3(26f, 5.1f, 26f),
                new Vector3(-26f, 5.1f, -26f),
                new Vector3(0f, 0.9f, 18f),
                new Vector3(0f, 0.9f, -18f),
                new Vector3(18f, 0.9f, 0f),
                new Vector3(-18f, 0.9f, 0f),
                new Vector3(36f, 0.9f, -36f),
                new Vector3(-36f, 0.9f, 36f),
                new Vector3(38f, 0.9f, 12f),
                new Vector3(-38f, 0.9f, -12f),
                new Vector3(12f, 0.9f, 38f),
                new Vector3(-12f, 0.9f, -38f)
            };
            for (int i = 0; i < coins.Length; i++)
            {
                GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                c.name = $"Coin_AT_{i + 1}";
                c.transform.SetParent(pickups.transform);
                c.transform.position = coins[i];
                c.transform.localScale = new Vector3(0.75f, 0.1f, 0.75f);
                c.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                c.GetComponent<Renderer>().sharedMaterial = coinMat;
                c.GetComponent<Collider>().isTrigger = true;
                c.AddComponent<PickupItem>().Configure(PickupKind.Coin, AbilityType.None, 100, 4.5f);
            }

            // 8 Chaser Abilities/Traps
            (Vector3 pos, AbilityType type, Material mat, string label)[] abs =
            {
                (new Vector3(15f, 1.0f, 28f), AbilityType.SpeedSurge, speedMat, "AT_Speed_1"),
                (new Vector3(-15f, 1.0f, -28f), AbilityType.SpeedSurge, speedMat, "AT_Speed_2"),
                (new Vector3(26f, 5.1f, -12f), AbilityType.SpeedSurge, speedMat, "AT_Speed_3"),
                (new Vector3(0f, 1.0f, 26f), AbilityType.SnareTrap, trapMat, "AT_Trap_1"),
                (new Vector3(0f, 1.0f, -26f), AbilityType.SnareTrap, trapMat, "AT_Trap_2"),
                (new Vector3(-26f, 5.1f, 12f), AbilityType.SnareTrap, trapMat, "AT_Trap_3"),
                (new Vector3(32f, 1.0f, -15f), AbilityType.TrackerPulse, trackerMat, "AT_Tracker_1"),
                (new Vector3(-32f, 1.0f, 15f), AbilityType.TrackerPulse, trackerMat, "AT_Tracker_2")
            };
            for (int i = 0; i < abs.Length; i++)
            {
                GameObject ab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ab.name = abs[i].label;
                ab.transform.SetParent(pickups.transform);
                ab.transform.position = abs[i].pos;
                ab.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
                ab.transform.rotation = Quaternion.Euler(25f, 45f, 25f);
                ab.GetComponent<Renderer>().sharedMaterial = abs[i].mat;
                ab.GetComponent<Collider>().isTrigger = true;
                ab.AddComponent<PickupItem>().Configure(PickupKind.ChaserAbility, abs[i].type, 0, 8f);
            }
        }

        private static void BuildMegaCompound(
            Transform parent,
            Material floorMat, Material wallMat, Material atriumWallMat, Material platformMat,
            Material rampMat, Material crateMat, Material pillarMat, Material barrierMat,
            Material redContainer, Material blueContainer, Material tealContainer,
            Material neonCyan, Material neonOrange, Material neonMagenta,
            Material jumpPadMat, Material podOpenMat, Material podOccupiedMat, Material podWarnMat,
            Material coinMat, Material speedMat, Material trapMat, Material trackerMat,
            out Transform runnerSpawn, out Transform chaserSpawn)
        {
            // 120x120 Mega Compound Floor & 11m Perimeter Walls
            CreateBox("Floor", parent, new Vector3(0f, -0.25f, 0f), new Vector3(120f, 0.5f, 120f), floorMat);
            CreateBox("Wall_North", parent, new Vector3(0f, 5.5f, 60.25f), new Vector3(121f, 11f, 0.5f), wallMat);
            CreateBox("Wall_South", parent, new Vector3(0f, 5.5f, -60.25f), new Vector3(121f, 11f, 0.5f), wallMat);
            CreateBox("Wall_East", parent, new Vector3(60.25f, 5.5f, 0f), new Vector3(0.5f, 11f, 120f), wallMat);
            CreateBox("Wall_West", parent, new Vector3(-60.25f, 5.5f, 0f), new Vector3(0.5f, 11f, 120f), wallMat);

            CreateTrim("Trim_MC_N", parent, new Vector3(0f, 0.16f, 59.95f), new Vector3(119.6f, 0.2f, 0.14f), neonCyan);
            CreateTrim("Trim_MC_S", parent, new Vector3(0f, 0.16f, -59.95f), new Vector3(119.6f, 0.2f, 0.14f), neonOrange);
            CreateTrim("Trim_MC_E", parent, new Vector3(59.95f, 0.16f, 0f), new Vector3(0.14f, 0.2f, 119.6f), neonMagenta);
            CreateTrim("Trim_MC_W", parent, new Vector3(-59.95f, 0.16f, 0f), new Vector3(0.14f, 0.2f, 119.6f), neonCyan);

            // CENTRAL CORE PLAZA (14x14 elevated deck + 4 ramps + cyan spire)
            CreateBox("CenterPlatform", parent, new Vector3(0f, 0.8f, 0f), new Vector3(14f, 1.6f, 14f), platformMat);
            CreateCylinder("CoreSpire", parent, new Vector3(0f, 4.5f, 0f), new Vector3(1.8f, 3.6f, 1.8f), neonCyan);
            CreateBox("Ramp_MC_N", parent, new Vector3(0f, 0.75f, 10.2f), new Vector3(4.2f, 0.3f, 6.8f), rampMat, Quaternion.Euler(14f, 0f, 0f));
            CreateBox("Ramp_MC_S", parent, new Vector3(0f, 0.75f, -10.2f), new Vector3(4.2f, 0.3f, 6.8f), rampMat, Quaternion.Euler(-14f, 0f, 0f));
            CreateBox("Ramp_MC_E", parent, new Vector3(10.2f, 0.75f, 0f), new Vector3(6.8f, 0.3f, 4.2f), rampMat, Quaternion.Euler(0f, 0f, -14f));
            CreateBox("Ramp_MC_W", parent, new Vector3(-10.2f, 0.75f, 0f), new Vector3(6.8f, 0.3f, 4.2f), rampMat, Quaternion.Euler(0f, 0f, 14f));

            // SECTOR 1 (NW): STORAGE YARD (Containers + Crates)
            CreateBox("MC_Cont1", parent, new Vector3(-28f, 1.5f, 24f), new Vector3(3.6f, 3.0f, 14f), redContainer);
            CreateBox("MC_Cont2", parent, new Vector3(-42f, 1.5f, 32f), new Vector3(14f, 3.0f, 3.6f), blueContainer);
            CreateBox("MC_Cont3", parent, new Vector3(-26f, 1.5f, 44f), new Vector3(14f, 3.0f, 3.6f), tealContainer);
            CreateBox("MC_Cont4", parent, new Vector3(-44f, 1.5f, 16f), new Vector3(3.6f, 3.0f, 12f), redContainer);
            CreateBox("MC_Crate1", parent, new Vector3(-35f, 0.9f, 24f), new Vector3(2.4f, 1.8f, 2.4f), crateMat);
            CreateBox("MC_Crate2", parent, new Vector3(-18f, 0.9f, 34f), new Vector3(2.4f, 1.8f, 2.4f), crateMat);

            // SECTOR 2 (NE): SKYWALK DECK (y = 4.2m Catwalks + Ramps)
            CreateBox("Catwalk_MC_1", parent, new Vector3(32f, 4.2f, 32f), new Vector3(26f, 0.4f, 5f), platformMat);
            CreateBox("Catwalk_MC_2", parent, new Vector3(32f, 4.2f, 22f), new Vector3(5f, 0.4f, 24f), platformMat);
            CreateBox("Ramp_MC_NE1", parent, new Vector3(14.5f, 2.05f, 32f), new Vector3(11.5f, 0.3f, 3.8f), rampMat, Quaternion.Euler(0f, 0f, 20f));
            CreateBox("Ramp_MC_NE2", parent, new Vector3(32f, 2.05f, 5.5f), new Vector3(3.8f, 0.3f, 11.5f), rampMat, Quaternion.Euler(-20f, 0f, 0f));
            CreateBox("MC_NE_Wall", parent, new Vector3(44f, 2.0f, 20f), new Vector3(1.2f, 4.0f, 14f), wallMat);

            // SECTOR 3 (SW): BUNKER MAZE (Dual-Exit Cover + Vaultable Barriers)
            CreateBox("MC_Bunk1", parent, new Vector3(-26f, 2.0f, -24f), new Vector3(12f, 4.0f, 1.2f), wallMat);
            CreateBox("MC_Bunk2", parent, new Vector3(-24f, 2.0f, -38f), new Vector3(1.2f, 4.0f, 14f), wallMat);
            CreateBox("MC_Bunk3", parent, new Vector3(-42f, 2.0f, -28f), new Vector3(14f, 4.0f, 1.2f), wallMat);
            CreateBox("MC_Bunk4", parent, new Vector3(-38f, 2.0f, -44f), new Vector3(12f, 4.0f, 1.2f), wallMat);
            CreateBox("MC_Bar1", parent, new Vector3(-16f, 0.5f, -32f), new Vector3(6f, 1.0f, 0.8f), barrierMat);
            CreateBox("MC_Bar2", parent, new Vector3(-34f, 0.5f, -16f), new Vector3(6f, 1.0f, 0.8f), barrierMat);

            // SECTOR 4 (SE): PILLAR COURTYARD (9 Columns + Magenta Monument)
            for (int gx = 0; gx < 3; gx++)
            {
                for (int gz = 0; gz < 3; gz++)
                {
                    Vector3 pPos = new Vector3(22f + gx * 13f, 2.8f, -22f - gz * 13f);
                    CreateCylinder($"MC_Col_{gx}_{gz}", parent, pPos, new Vector3(2.2f, 2.8f, 2.2f), (gx == 1 && gz == 1) ? neonMagenta : pillarMat);
                }
            }
            CreateBox("MC_SE_Bar1", parent, new Vector3(28f, 0.5f, -14f), new Vector3(7f, 1.0f, 0.8f), barrierMat);
            CreateBox("MC_SE_Bar2", parent, new Vector3(14f, 0.5f, -28f), new Vector3(0.8f, 1.0f, 7f), barrierMat);

            // 8 JUMP PADS
            Vector3[] pads =
            {
                new Vector3(24f, 0.08f, 24f), new Vector3(44f, 0.08f, 42f),
                new Vector3(-20f, 0.08f, 20f), new Vector3(-46f, 0.08f, 44f),
                new Vector3(-20f, 0.08f, -20f), new Vector3(-46f, 0.08f, -46f),
                new Vector3(20f, 0.08f, -20f), new Vector3(46f, 0.08f, -46f)
            };
            for (int i = 0; i < pads.Length; i++)
            {
                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = $"JumpPad_MC_{i + 1}";
                pad.transform.SetParent(parent);
                pad.transform.position = pads[i];
                pad.transform.localScale = new Vector3(2.4f, 0.08f, 2.4f);
                pad.GetComponent<Renderer>().sharedMaterial = jumpPadMat;
                pad.GetComponent<Collider>().isTrigger = true;
                pad.AddComponent<JumpPad>();
            }

            // 6 VISIBLE TEMPORARY HIDING PODS
            Vector3[] podPositions =
            {
                new Vector3(-36f, 0f, 36f),
                new Vector3(42f, 0f, 36f),
                new Vector3(-36f, 0f, -34f),
                new Vector3(36f, 0f, -36f),
                new Vector3(0f, 0f, 48f),
                new Vector3(0f, 0f, -48f)
            };
            for (int i = 0; i < podPositions.Length; i++)
            {
                GameObject podObj = new GameObject($"HidingPod_{i + 1}");
                podObj.transform.SetParent(parent);
                podObj.transform.position = podPositions[i];

                GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shell.name = "PodShell";
                shell.transform.SetParent(podObj.transform);
                shell.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                shell.transform.localScale = new Vector3(1.7f, 1.35f, 1.7f);
                shell.GetComponent<Collider>().isTrigger = true;
                Renderer shellRend = shell.GetComponent<Renderer>();
                shellRend.sharedMaterial = podOpenMat;

                HidingPod pod = podObj.AddComponent<HidingPod>();
                SetSerializedField(pod, "shellRenderer", shellRend);
                SetSerializedField(pod, "openMat", podOpenMat);
                SetSerializedField(pod, "occupiedMat", podOccupiedMat);
                SetSerializedField(pod, "warningMat", podWarnMat);
            }

            runnerSpawn = CreateEmpty("RunnerSpawn", parent, new Vector3(-50f, 0.1f, -50f), Quaternion.Euler(0f, 45f, 0f));
            chaserSpawn = CreateEmpty("ChaserSpawn", parent, new Vector3(50f, 0.1f, 50f), Quaternion.Euler(0f, -135f, 0f));

            // 22 GOLD COINS
            GameObject pickups = new GameObject("Pickups");
            pickups.transform.SetParent(parent);
            Vector3[] coins =
            {
                new Vector3(0f, 2.5f, 4.5f), new Vector3(0f, 2.5f, -4.5f),
                new Vector3(32f, 5.1f, 32f), new Vector3(32f, 5.1f, 18f), new Vector3(40f, 5.1f, 32f),
                new Vector3(-32f, 0.9f, 18f), new Vector3(-36f, 0.9f, 44f), new Vector3(-18f, 0.9f, 42f),
                new Vector3(22f, 0.9f, 44f), new Vector3(48f, 0.9f, 18f), new Vector3(38f, 0.9f, 14f),
                new Vector3(-18f, 0.9f, -16f), new Vector3(-32f, 0.9f, -32f), new Vector3(-48f, 0.9f, -20f),
                new Vector3(-18f, 0.9f, -48f), new Vector3(28f, 0.9f, -28f), new Vector3(44f, 0.9f, -22f),
                new Vector3(22f, 0.9f, -44f), new Vector3(0f, 0.9f, 30f), new Vector3(0f, 0.9f, -30f),
                new Vector3(30f, 0.9f, 0f), new Vector3(-30f, 0.9f, 0f)
            };
            for (int i = 0; i < coins.Length; i++)
            {
                GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                c.name = $"Coin_MC_{i + 1}";
                c.transform.SetParent(pickups.transform);
                c.transform.position = coins[i];
                c.transform.localScale = new Vector3(0.75f, 0.1f, 0.75f);
                c.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                c.GetComponent<Renderer>().sharedMaterial = coinMat;
                c.GetComponent<Collider>().isTrigger = true;
                c.AddComponent<PickupItem>().Configure(PickupKind.Coin, AbilityType.None, 100, 4.5f);
            }

            // 10 CHASER ABILITIES/TRAPS
            (Vector3 pos, AbilityType type, Material mat, string label)[] abs =
            {
                (new Vector3(0f, 1.0f, 22f), AbilityType.SpeedSurge, speedMat, "MC_Speed_1"),
                (new Vector3(0f, 1.0f, -22f), AbilityType.SpeedSurge, speedMat, "MC_Speed_2"),
                (new Vector3(22f, 1.0f, 0f), AbilityType.SpeedSurge, speedMat, "MC_Speed_3"),
                (new Vector3(-22f, 1.0f, 0f), AbilityType.SpeedSurge, speedMat, "MC_Speed_4"),
                (new Vector3(-28f, 1.0f, 34f), AbilityType.SnareTrap, trapMat, "MC_Trap_1"),
                (new Vector3(36f, 1.0f, 26f), AbilityType.SnareTrap, trapMat, "MC_Trap_2"),
                (new Vector3(-30f, 1.0f, -28f), AbilityType.SnareTrap, trapMat, "MC_Trap_3"),
                (new Vector3(32f, 1.0f, -32f), AbilityType.SnareTrap, trapMat, "MC_Trap_4"),
                (new Vector3(48f, 1.0f, 0f), AbilityType.TrackerPulse, trackerMat, "MC_Tracker_1"),
                (new Vector3(-48f, 1.0f, 0f), AbilityType.TrackerPulse, trackerMat, "MC_Tracker_2")
            };
            for (int i = 0; i < abs.Length; i++)
            {
                GameObject ab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ab.name = abs[i].label;
                ab.transform.SetParent(pickups.transform);
                ab.transform.position = abs[i].pos;
                ab.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
                ab.transform.rotation = Quaternion.Euler(25f, 45f, 25f);
                ab.GetComponent<Renderer>().sharedMaterial = abs[i].mat;
                ab.GetComponent<Collider>().isTrigger = true;
                ab.AddComponent<PickupItem>().Configure(PickupKind.ChaserAbility, abs[i].type, 0, 8f);
            }
        }

        private static void WireMapManager(
            MapManager mgr,
            GameObject neonRoot, Transform neonRunner, Transform neonChaser,
            GameObject whRoot, Transform whRunner, Transform whChaser,
            GameObject atRoot, Transform atRunner, Transform atChaser,
            GameObject megaRoot, Transform megaRunner, Transform megaChaser)
        {
            SerializedObject so = new SerializedObject(mgr);
            SerializedProperty list = so.FindProperty("maps");
            list.arraySize = 4;

            SerializedProperty m0 = list.GetArrayElementAtIndex(0);
            m0.FindPropertyRelative("mapId").enumValueIndex = (int)ArenaMap.NeonArena;
            m0.FindPropertyRelative("displayName").stringValue = "Neon Arena";
            m0.FindPropertyRelative("mapRoot").objectReferenceValue = neonRoot;
            m0.FindPropertyRelative("runnerSpawn").objectReferenceValue = neonRunner;
            m0.FindPropertyRelative("chaserSpawn").objectReferenceValue = neonChaser;

            SerializedProperty m1 = list.GetArrayElementAtIndex(1);
            m1.FindPropertyRelative("mapId").enumValueIndex = (int)ArenaMap.CargoWarehouse;
            m1.FindPropertyRelative("displayName").stringValue = "Cargo Warehouse";
            m1.FindPropertyRelative("mapRoot").objectReferenceValue = whRoot;
            m1.FindPropertyRelative("runnerSpawn").objectReferenceValue = whRunner;
            m1.FindPropertyRelative("chaserSpawn").objectReferenceValue = whChaser;

            SerializedProperty m2 = list.GetArrayElementAtIndex(2);
            m2.FindPropertyRelative("mapId").enumValueIndex = (int)ArenaMap.CyberAtrium;
            m2.FindPropertyRelative("displayName").stringValue = "Cyber Atrium";
            m2.FindPropertyRelative("mapRoot").objectReferenceValue = atRoot;
            m2.FindPropertyRelative("runnerSpawn").objectReferenceValue = atRunner;
            m2.FindPropertyRelative("chaserSpawn").objectReferenceValue = atChaser;

            SerializedProperty m3 = list.GetArrayElementAtIndex(3);
            m3.FindPropertyRelative("mapId").enumValueIndex = (int)ArenaMap.MegaCompound;
            m3.FindPropertyRelative("displayName").stringValue = "Mega Compound";
            m3.FindPropertyRelative("mapRoot").objectReferenceValue = megaRoot;
            m3.FindPropertyRelative("runnerSpawn").objectReferenceValue = megaRunner;
            m3.FindPropertyRelative("chaserSpawn").objectReferenceValue = megaChaser;

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            obj.transform.localScale = scale;
            if (rot.HasValue) obj.transform.rotation = rot.Value;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Transform CreateEmpty(string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(pos, rot);
            return go.transform;
        }

        private static void CreatePickups(Transform parent, Material coinMat, Material speedMat, Material trapMat, Material trackerMat)
        {
            Vector3[] coinPositions =
            {
                new Vector3(0f, 2.0f, 0f),       // Center platform top
                new Vector3(19f, 3.6f, 0f),      // East bridge top
                new Vector3(-19f, 3.6f, 0f),     // West bridge top
                new Vector3(0f, 0.9f, 13f),
                new Vector3(0f, 0.9f, -13f),
                new Vector3(13f, 0.9f, 0f),
                new Vector3(-13f, 0.9f, 0f),
                new Vector3(24f, 0.9f, -24f),
                new Vector3(-24f, 0.9f, 24f),
                new Vector3(24f, 0.9f, 0f),
                new Vector3(-24f, 0.9f, 0f),
                new Vector3(8f, 0.9f, 23f),
                new Vector3(-8f, 0.9f, -23f),
                new Vector3(0f, 0.9f, 21.5f)
            };

            for (int i = 0; i < coinPositions.Length; i++)
            {
                GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                coin.name = $"Coin_{i + 1}";
                coin.transform.SetParent(parent);
                coin.transform.position = coinPositions[i];
                coin.transform.localScale = new Vector3(0.75f, 0.1f, 0.75f);
                coin.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                coin.GetComponent<Renderer>().sharedMaterial = coinMat;
                coin.GetComponent<Collider>().isTrigger = true;
                PickupItem item = coin.AddComponent<PickupItem>();
                item.Configure(PickupKind.Coin, AbilityType.None, 100, 4.5f);
            }

            (Vector3 pos, AbilityType type, Material mat, string label)[] abilities =
            {
                (new Vector3(15f, 1.0f, 15f), AbilityType.SpeedSurge, speedMat, "Ability_Speed_1"),
                (new Vector3(-15f, 1.0f, -15f), AbilityType.SpeedSurge, speedMat, "Ability_Speed_2"),
                (new Vector3(19f, 3.6f, 5f), AbilityType.SpeedSurge, speedMat, "Ability_Speed_3"),
                (new Vector3(0f, 1.0f, 21.5f), AbilityType.SnareTrap, trapMat, "Ability_Trap_1"),
                (new Vector3(0f, 1.0f, -21.5f), AbilityType.SnareTrap, trapMat, "Ability_Trap_2"),
                (new Vector3(-19f, 3.6f, -5f), AbilityType.SnareTrap, trapMat, "Ability_Trap_3"),
                (new Vector3(22f, 1.0f, -12f), AbilityType.TrackerPulse, trackerMat, "Ability_Tracker_1"),
                (new Vector3(-22f, 1.0f, 12f), AbilityType.TrackerPulse, trackerMat, "Ability_Tracker_2")
            };

            for (int i = 0; i < abilities.Length; i++)
            {
                GameObject ab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ab.name = abilities[i].label;
                ab.transform.SetParent(parent);
                ab.transform.position = abilities[i].pos;
                ab.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
                ab.transform.rotation = Quaternion.Euler(25f, 45f, 25f);
                ab.GetComponent<Renderer>().sharedMaterial = abilities[i].mat;
                ab.GetComponent<Collider>().isTrigger = true;
                PickupItem item = ab.AddComponent<PickupItem>();
                item.Configure(PickupKind.ChaserAbility, abilities[i].type, 0, 8f);
            }
        }

        private static Volume CreatePostProcessVolume()
        {
            string profilePath = "Assets/Settings/TagPostProcessProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.Override(0.14f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(Color.black);

            if (!profile.TryGet(out MotionBlur mb)) mb = profile.Add<MotionBlur>(true);
            mb.active = true;
            mb.quality.Override(MotionBlurQuality.Medium);
            mb.intensity.Override(0f);

            if (!profile.TryGet(out ChromaticAberration ca)) ca = profile.Add<ChromaticAberration>(true);
            ca.active = true;
            ca.intensity.Override(0.02f);

            EditorUtility.SetDirty(profile);

            GameObject volObj = new GameObject("PostProcessVolume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
            return vol;
        }

        private static GameObject CreatePlayer(Vector3 spawnPos, Volume ppVolume)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = spawnPos;

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(player.transform);
            camObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.fieldOfView = 72f;
            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camObj.AddComponent<AudioListener>();

            FirstPersonController fps = player.AddComponent<FirstPersonController>();
            SetSerializedField(fps, "cameraTransform", camObj.transform);
            SetSerializedField(fps, "postProcessVolume", ppVolume);
            player.AddComponent<TagParticipant>();

            return player;
        }

        private static void CreateMenuCamera(Camera playerCam)
        {
            GameObject menuCamObj = new GameObject("MenuCamera");
            menuCamObj.transform.position = new Vector3(28f, 14f, 0f);
            menuCamObj.transform.LookAt(new Vector3(0f, 2.2f, 0f));

            Camera cam = menuCamObj.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 260f;
            cam.clearFlags = CameraClearFlags.Skybox;

            UniversalAdditionalCameraData camData = menuCamObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            MenuCameraOrbit orbit = menuCamObj.AddComponent<MenuCameraOrbit>();
            SetSerializedField(orbit, "menuCamera", cam);
            SetSerializedField(orbit, "playerCamera", playerCam);
        }

        private static GameObject CreateBot(string botName, Vector3 spawnPos, Material initialMat, Material beaconMat, Material iceMat, AnimatorController animController, out GameObject trackerBeacon, out GameObject iceBlock)
        {
            GameObject bot = new GameObject(botName);
            bot.transform.position = spawnPos;

            CharacterController cc = bot.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            GameObject humanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HumanPrefabPath);
            if (humanPrefab != null)
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(humanPrefab, bot.transform);
                model.name = "HumanModel";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                foreach (Collider col in model.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(col);
                }
                foreach (Renderer rend in model.GetComponentsInChildren<Renderer>(true))
                {
                    rend.sharedMaterial = initialMat;
                }

                Animator anim = model.GetComponent<Animator>();
                if (anim == null) anim = model.AddComponent<Animator>();
                anim.applyRootMotion = false;
                if (animController != null) anim.runtimeAnimatorController = animController;
            }
            else
            {
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                body.transform.SetParent(bot.transform);
                body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                body.transform.localScale = new Vector3(0.8f, 0.95f, 0.8f);
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.GetComponent<Renderer>().sharedMaterial = initialMat;

                GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visor.name = "Visor";
                visor.transform.SetParent(bot.transform);
                visor.transform.localPosition = new Vector3(0f, 1.45f, 0.35f);
                visor.transform.localScale = new Vector3(0.5f, 0.22f, 0.2f);
                Object.DestroyImmediate(visor.GetComponent<Collider>());
            }

            // Tall glowing beacon visible when TrackerPulse / Global Sonar is active
            trackerBeacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trackerBeacon.name = "TrackerBeacon";
            trackerBeacon.transform.SetParent(bot.transform);
            trackerBeacon.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            trackerBeacon.transform.localScale = new Vector3(0.35f, 4.5f, 0.35f);
            Object.DestroyImmediate(trackerBeacon.GetComponent<Collider>());
            trackerBeacon.GetComponent<Renderer>().sharedMaterial = beaconMat;
            trackerBeacon.SetActive(false);

            // Glowing Ice Block shown when frozen in Freeze Tag Mode
            iceBlock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            iceBlock.name = "IceBlock";
            iceBlock.transform.SetParent(bot.transform);
            iceBlock.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            iceBlock.transform.localScale = new Vector3(1.25f, 1.95f, 1.25f);
            Object.DestroyImmediate(iceBlock.GetComponent<Collider>());
            iceBlock.GetComponent<Renderer>().sharedMaterial = iceMat;
            iceBlock.SetActive(false);

            bot.AddComponent<TagParticipant>();
            bot.AddComponent<TagBotAI>();

            return bot;
        }

        private static void WireExtraBots(GameManager gm, TagParticipant[] bots)
        {
            SerializedObject so = new SerializedObject(gm);
            SerializedProperty prop = so.FindProperty("extraBots");
            prop.arraySize = bots.Length;
            for (int i = 0; i < bots.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = bots[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AnimatorController BuildBotAnimatorController()
        {
            string controllerPath = $"{AnimationsDir}/BotTagController.controller";
            if (File.Exists(controllerPath))
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimationClip idleClip = LoadFirstClip(IdleAnimPath);
            AnimationClip runClip = LoadFirstClip(RunAnimPath);
            AnimationClip sprintClip = LoadFirstClip(SprintAnimPath);
            AnimationClip jumpClip = LoadFirstClip(JumpAnimPath);
            AnimationClip vaultClip = LoadFirstClip(VaultAnimPath);

            if (idleClip == null || runClip == null) return null;

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Vault", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState runState = sm.AddState("Run");
            runState.motion = runClip;

            AnimatorState sprintState = sm.AddState("Sprint");
            sprintState.motion = sprintClip != null ? sprintClip : runClip;

            AnimatorStateTransition toRun = idleState.AddTransition(runState);
            toRun.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");
            toRun.hasExitTime = false;
            toRun.duration = 0.12f;

            AnimatorStateTransition toIdle = runState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.15f;

            AnimatorStateTransition toSprint = runState.AddTransition(sprintState);
            toSprint.AddCondition(AnimatorConditionMode.Greater, 7.8f, "Speed");
            toSprint.hasExitTime = false;
            toSprint.duration = 0.12f;

            AnimatorStateTransition fromSprint = sprintState.AddTransition(runState);
            fromSprint.AddCondition(AnimatorConditionMode.Less, 7.5f, "Speed");
            fromSprint.hasExitTime = false;
            fromSprint.duration = 0.12f;

            if (jumpClip != null)
            {
                AnimatorState jumpState = sm.AddState("Jump");
                jumpState.motion = jumpClip;

                AnimatorStateTransition anyToJump = sm.AddAnyStateTransition(jumpState);
                anyToJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
                anyToJump.hasExitTime = false;
                anyToJump.canTransitionToSelf = false;
                anyToJump.duration = 0.08f;

                AnimatorStateTransition jumpToIdle = jumpState.AddTransition(idleState);
                jumpToIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
                jumpToIdle.hasExitTime = false;
                jumpToIdle.duration = 0.12f;
            }

            if (vaultClip != null || jumpClip != null)
            {
                AnimatorState vaultState = sm.AddState("Vault");
                vaultState.motion = vaultClip != null ? vaultClip : jumpClip;
                vaultState.speed = 1.35f;

                AnimatorStateTransition anyToVault = sm.AddAnyStateTransition(vaultState);
                anyToVault.AddCondition(AnimatorConditionMode.If, 0f, "Vault");
                anyToVault.hasExitTime = false;
                anyToVault.canTransitionToSelf = false;
                anyToVault.duration = 0.05f;

                AnimatorStateTransition vaultToRun = vaultState.AddTransition(runState);
                vaultToRun.hasExitTime = true;
                vaultToRun.exitTime = 0.85f;
                vaultToRun.duration = 0.1f;
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip LoadFirstClip(string fbxPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }

        private static void CreateJumpPads(Transform parent, Material mat)
        {
            Vector3[] positions =
            {
                new Vector3(15.5f, 0.08f, 15.5f),
                new Vector3(-15.5f, 0.08f, 15.5f),
                new Vector3(15.5f, 0.08f, -15.5f),
                new Vector3(-15.5f, 0.08f, -15.5f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = $"JumpPad_{i + 1}";
                pad.transform.SetParent(parent);
                pad.transform.position = positions[i];
                pad.transform.localScale = new Vector3(2.2f, 0.08f, 2.2f);
                pad.GetComponent<Renderer>().sharedMaterial = mat;
                pad.GetComponent<Collider>().isTrigger = true;
                pad.AddComponent<JumpPad>();
            }
        }

        private static UIManager CreateUI(GameManager gm)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // EventSystem
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            // Canvas
            GameObject canvasObj = new GameObject("GameCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasObj.AddComponent<GraphicRaycaster>();

            UIManager ui = canvasObj.AddComponent<UIManager>();

            // 1. HOME SCREEN (AAA Translucent Glass Sidebar over Live 3D Orbiting Arena)
            GameObject homePanel = CreatePanel("HomePanel", canvasObj.transform, new Color(0f, 0f, 0f, 0f));
            homePanel.GetComponent<Image>().raycastTarget = false;
            CreateAccentBar("LeftEdgeGlow", homePanel.transform, new Vector2(0.003f, 0.5f), new Vector2(10f, 1080f), new Color(0.15f, 0.88f, 1f, 0.9f));

            // Left Translucent Glass Sidebar (leaves ~67% of viewport open to showcase the live 3D arena)
            GameObject sidebar = CreateCard("SidebarCard", homePanel.transform, new Vector2(0.175f, 0.5f), new Vector2(590f, 980f),
                new Color(0.04f, 0.06f, 0.10f, 0.80f), new Color(0.18f, 0.85f, 1f, 0.36f));
            CreateAccentBar("SidebarTopBar", sidebar.transform, new Vector2(0.5f, 0.997f), new Vector2(590f, 6f), new Color(0.15f, 0.88f, 1f));

            Text titleTxt = CreateText("Title", sidebar.transform, font, "FIRST-PERSON TAG", 42, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.935f), new Vector2(540f, 56f));
            Shadow titleShadow = titleTxt.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0.1f, 0.78f, 1f, 0.55f);
            titleShadow.effectDistance = new Vector2(0f, -3f);

            CreateAccentBar("TitleUnderline", sidebar.transform, new Vector2(0.5f, 0.892f), new Vector2(180f, 3f), new Color(0.15f, 0.88f, 1f));
            CreateText("Tagline", sidebar.transform, font, "PARKOUR CHASE & FREEZE ARENA", 15, FontStyle.Bold, new Color(0.55f, 0.86f, 1f),
                new Vector2(0.5f, 0.862f), new Vector2(520f, 24f));

            // Compact Records Strip
            GameObject recordsCard = CreateCard("RecordsCard", sidebar.transform, new Vector2(0.5f, 0.805f), new Vector2(530f, 42f),
                new Color(0.07f, 0.10f, 0.16f, 0.88f), new Color(0.95f, 0.78f, 0.22f, 0.55f));
            Text highScoreBannerText = CreateText("HighScoreBanner", recordsCard.transform, font,
                "BEST: 0   •   WINS: 0/0   •   FASTEST: --", 16, FontStyle.Bold, new Color(1f, 0.86f, 0.35f),
                new Vector2(0.5f, 0.5f), new Vector2(510f, 34f));

            // Primary Hero CTA: PLAY NOW + Start Role Toggle
            Button playNowBtn = CreateButton("PlayNowBtn", sidebar.transform, font, "PLAY NOW",
                new Vector2(0.5f, 0.700f), new Vector2(530f, 76f), new Color(0.14f, 0.72f, 0.44f));
            playNowBtn.GetComponentInChildren<Text>().fontSize = 30;
            UnityEventTools.AddPersistentListener(playNowBtn.onClick, ui.OnClickPlayNow);

            Button startRoleBtn = CreateButton("StartRoleBtn", sidebar.transform, font, "START ROLE:  RUNNER  (Click to Swap)",
                new Vector2(0.5f, 0.614f), new Vector2(530f, 46f), new Color(0.12f, 0.52f, 0.80f));
            Text startRoleBtnText = startRoleBtn.GetComponentInChildren<Text>();
            startRoleBtnText.fontSize = 18;
            UnityEventTools.AddPersistentListener(startRoleBtn.onClick, ui.OnClickToggleStartRole);

            // Game Mode Selector Pills
            CreateText("ModeLabel", sidebar.transform, font, "GAME MODE", 15, FontStyle.Bold, new Color(0.84f, 0.68f, 1f),
                new Vector2(0.5f, 0.546f), new Vector2(520f, 24f));
            Button classicModeBtn = CreateButton("ClassicModeBtn", sidebar.transform, font, "CLASSIC 1v1",
                new Vector2(0.275f, 0.492f), new Vector2(256f, 48f), new Color(0.62f, 0.28f, 0.85f));
            Button freezeModeBtn = CreateButton("FreezeModeBtn", sidebar.transform, font, "FREEZE TAG (1v4)",
                new Vector2(0.725f, 0.492f), new Vector2(256f, 48f), new Color(0.18f, 0.22f, 0.29f));
            classicModeBtn.GetComponentInChildren<Text>().fontSize = 18;
            freezeModeBtn.GetComponentInChildren<Text>().fontSize = 18;
            UnityEventTools.AddPersistentListener(classicModeBtn.onClick, ui.OnClickModeClassic);
            UnityEventTools.AddPersistentListener(freezeModeBtn.onClick, ui.OnClickModeFreeze);

            // Arena Map 2x2 Live Preview Selector
            CreateText("MapLabel", sidebar.transform, font, "ARENA MAP  (LIVE 3D PREVIEW)", 15, FontStyle.Bold, new Color(0.68f, 0.86f, 1f),
                new Vector2(0.5f, 0.422f), new Vector2(520f, 24f));
            Button neonMapBtn = CreateButton("NeonMapBtn", sidebar.transform, font, "1. NEON ARENA",
                new Vector2(0.275f, 0.366f), new Vector2(256f, 48f), new Color(0.16f, 0.58f, 0.88f));
            Button whMapBtn = CreateButton("WarehouseMapBtn", sidebar.transform, font, "2. CARGO WAREHOUSE",
                new Vector2(0.725f, 0.366f), new Vector2(256f, 48f), new Color(0.18f, 0.22f, 0.29f));
            Button atMapBtn = CreateButton("AtriumMapBtn", sidebar.transform, font, "3. CYBER ATRIUM",
                new Vector2(0.275f, 0.304f), new Vector2(256f, 48f), new Color(0.18f, 0.22f, 0.29f));
            Button megaMapBtn = CreateButton("MegaMapBtn", sidebar.transform, font, "4. MEGA COMPOUND",
                new Vector2(0.725f, 0.304f), new Vector2(256f, 48f), new Color(0.18f, 0.22f, 0.29f));
            neonMapBtn.GetComponentInChildren<Text>().fontSize = 17;
            whMapBtn.GetComponentInChildren<Text>().fontSize = 16;
            atMapBtn.GetComponentInChildren<Text>().fontSize = 17;
            megaMapBtn.GetComponentInChildren<Text>().fontSize = 16;
            UnityEventTools.AddPersistentListener(neonMapBtn.onClick, ui.OnClickMapNeon);
            UnityEventTools.AddPersistentListener(whMapBtn.onClick, ui.OnClickMapWarehouse);
            UnityEventTools.AddPersistentListener(atMapBtn.onClick, ui.OnClickMapAtrium);
            UnityEventTools.AddPersistentListener(megaMapBtn.onClick, ui.OnClickMapMega);

            // Expandable Drawer Toggle Button
            Button drawerBtn = CreateButton("DrawerToggleBtn", sidebar.transform, font, "DIFFICULTY, ONLINE & CONTROLS  ▸",
                new Vector2(0.5f, 0.212f), new Vector2(530f, 52f), new Color(0.15f, 0.21f, 0.31f));
            Text drawerBtnText = drawerBtn.GetComponentInChildren<Text>();
            drawerBtnText.fontSize = 18;
            UnityEventTools.AddPersistentListener(drawerBtn.onClick, ui.OnClickToggleDrawer);

            Text onlineStatusText = CreateText("OnlineStatusText", sidebar.transform, font, "", 16, FontStyle.Bold, new Color(0.45f, 0.95f, 0.7f),
                new Vector2(0.5f, 0.135f), new Vector2(530f, 36f));

            Button quitBtn = CreateButton("QuitBtn", sidebar.transform, font, "QUIT GAME",
                new Vector2(0.5f, 0.062f), new Vector2(240f, 44f), new Color(0.22f, 0.25f, 0.31f));
            quitBtn.GetComponentInChildren<Text>().fontSize = 18;
            UnityEventTools.AddPersistentListener(quitBtn.onClick, ui.OnClickQuit);

            // Right Expandable Glass Drawer (AI Difficulty, Custom Sliders, Online/LAN, Controls)
            GameObject settingsDrawerPanel = CreateCard("SettingsDrawerPanel", homePanel.transform, new Vector2(0.665f, 0.5f), new Vector2(820f, 820f),
                new Color(0.045f, 0.065f, 0.11f, 0.88f), new Color(0.35f, 0.78f, 1f, 0.42f));
            CreateAccentBar("DrawerTopBar", settingsDrawerPanel.transform, new Vector2(0.5f, 0.996f), new Vector2(820f, 6f), new Color(0.62f, 0.35f, 0.95f));

            CreateText("DrawerTitle", settingsDrawerPanel.transform, font, "MATCH SETTINGS, ONLINE & CONTROLS", 24, FontStyle.Bold, new Color(0.45f, 0.90f, 1f),
                new Vector2(0.5f, 0.94f), new Vector2(760f, 38f));

            CreateText("DiffLabel", settingsDrawerPanel.transform, font, "AI DIFFICULTY (SOLO MODE)", 16, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.875f), new Vector2(400f, 26f));

            Button easyBtn = CreateButton("EasyBtn", settingsDrawerPanel.transform, font, "EASY", new Vector2(0.16f, 0.815f), new Vector2(175f, 44f), new Color(0.18f, 0.22f, 0.29f));
            Button normalBtn = CreateButton("NormalBtn", settingsDrawerPanel.transform, font, "NORMAL", new Vector2(0.387f, 0.815f), new Vector2(175f, 44f), new Color(0.22f, 0.65f, 0.42f));
            Button hardBtn = CreateButton("HardBtn", settingsDrawerPanel.transform, font, "HARD", new Vector2(0.613f, 0.815f), new Vector2(175f, 44f), new Color(0.18f, 0.22f, 0.29f));
            Button customBtn = CreateButton("CustomBtn", settingsDrawerPanel.transform, font, "CUSTOM", new Vector2(0.84f, 0.815f), new Vector2(175f, 44f), new Color(0.18f, 0.22f, 0.29f));
            easyBtn.GetComponentInChildren<Text>().fontSize = 18;
            normalBtn.GetComponentInChildren<Text>().fontSize = 18;
            hardBtn.GetComponentInChildren<Text>().fontSize = 18;
            customBtn.GetComponentInChildren<Text>().fontSize = 18;

            UnityEventTools.AddPersistentListener(easyBtn.onClick, ui.OnClickDifficultyEasy);
            UnityEventTools.AddPersistentListener(normalBtn.onClick, ui.OnClickDifficultyNormal);
            UnityEventTools.AddPersistentListener(hardBtn.onClick, ui.OnClickDifficultyHard);
            UnityEventTools.AddPersistentListener(customBtn.onClick, ui.OnClickDifficultyCustom);

            // Custom Difficulty Panel (shown when CUSTOM selected)
            GameObject customDiffPanel = CreateCard("CustomDifficultyPanel", settingsDrawerPanel.transform, new Vector2(0.5f, 0.665f), new Vector2(750f, 145f),
                new Color(0.09f, 0.13f, 0.20f, 0.96f), new Color(0.35f, 0.8f, 1f, 0.35f));

            CreateText("CustomSpeedTitle", customDiffPanel.transform, font, "BOT SPEED (5.0 - 10.5 m/s)", 17, FontStyle.Bold, Color.white,
                new Vector2(0.26f, 0.82f), new Vector2(330f, 28f));
            Slider customSpeedSlider = CreateInteractiveSlider("CustomSpeedSlider", customDiffPanel.transform, new Vector2(0.26f, 0.60f), new Vector2(300f, 22f), 5.0f, 10.5f, 7.6f);
            Text customSpeedValueText = CreateText("CustomSpeedVal", customDiffPanel.transform, font, "7.6 m/s", 17, FontStyle.Bold, new Color(0.35f, 0.9f, 1f),
                new Vector2(0.26f, 0.40f), new Vector2(180f, 26f));
            CreateText("CustomSpeedDesc", customDiffPanel.transform, font, "How fast CPU moves chasing/running.", 15, FontStyle.Italic, new Color(0.74f, 0.8f, 0.88f),
                new Vector2(0.26f, 0.19f), new Vector2(330f, 34f));

            CreateText("CustomCatchTitle", customDiffPanel.transform, font, "CATCH DISTANCE (1.2 - 4.0 m)", 17, FontStyle.Bold, Color.white,
                new Vector2(0.74f, 0.82f), new Vector2(330f, 28f));
            Slider customCatchSlider = CreateInteractiveSlider("CustomCatchSlider", customDiffPanel.transform, new Vector2(0.74f, 0.60f), new Vector2(300f, 22f), 1.2f, 4.0f, 1.8f);
            Text customCatchValueText = CreateText("CustomCatchVal", customDiffPanel.transform, font, "1.8 m", 17, FontStyle.Bold, new Color(1f, 0.55f, 0.4f),
                new Vector2(0.74f, 0.40f), new Vector2(180f, 26f));
            CreateText("CustomCatchDesc", customDiffPanel.transform, font, "Max meters for [RMB] Catch.", 15, FontStyle.Italic, new Color(0.74f, 0.8f, 0.88f),
                new Vector2(0.74f, 0.19f), new Vector2(330f, 34f));

            UnityEventTools.AddPersistentListener(customSpeedSlider.onValueChanged, ui.OnCustomSlidersChanged);
            UnityEventTools.AddPersistentListener(customCatchSlider.onValueChanged, ui.OnCustomSlidersChanged);
            customDiffPanel.SetActive(false);

            // Divider 1
            CreateAccentBar("DrawerDiv1", settingsDrawerPanel.transform, new Vector2(0.5f, 0.535f), new Vector2(740f, 2f), new Color(1f, 1f, 1f, 0.14f));

            // Online & LAN Multiplayer Section
            CreateText("NetHeader", settingsDrawerPanel.transform, font, "1v1 ONLINE / LAN MULTIPLAYER", 17, FontStyle.Bold, new Color(0.7f, 0.85f, 1f),
                new Vector2(0.5f, 0.485f), new Vector2(520f, 28f));

            InputField codeInput = CreateInputField("OnlineCodeInput", settingsDrawerPanel.transform, font, "Enter Room Code or LAN IP",
                new Vector2(0.30f, 0.410f), new Vector2(360f, 48f));
            Button hostOnlineBtn = CreateButton("HostOnlineBtn", settingsDrawerPanel.transform, font, "HOST ONLINE",
                new Vector2(0.65f, 0.410f), new Vector2(180f, 48f), new Color(0.18f, 0.62f, 0.42f));
            Button joinOnlineBtn = CreateButton("JoinOnlineBtn", settingsDrawerPanel.transform, font, "JOIN CODE",
                new Vector2(0.86f, 0.410f), new Vector2(150f, 48f), new Color(0.22f, 0.52f, 0.80f));
            Button hostLanBtn = CreateButton("HostLanBtn", settingsDrawerPanel.transform, font, "HOST LAN (LOCAL)",
                new Vector2(0.33f, 0.330f), new Vector2(240f, 44f), new Color(0.24f, 0.30f, 0.40f));
            Button joinLanBtn = CreateButton("JoinLanBtn", settingsDrawerPanel.transform, font, "JOIN LAN (IP)",
                new Vector2(0.67f, 0.330f), new Vector2(240f, 44f), new Color(0.24f, 0.30f, 0.40f));
            hostOnlineBtn.GetComponentInChildren<Text>().fontSize = 18;
            joinOnlineBtn.GetComponentInChildren<Text>().fontSize = 18;
            hostLanBtn.GetComponentInChildren<Text>().fontSize = 17;
            joinLanBtn.GetComponentInChildren<Text>().fontSize = 17;

            UnityEventTools.AddPersistentListener(hostOnlineBtn.onClick, ui.OnClickHostOnline);
            UnityEventTools.AddPersistentListener(joinOnlineBtn.onClick, ui.OnClickJoinOnline);
            UnityEventTools.AddPersistentListener(hostLanBtn.onClick, ui.OnClickHostLan);
            UnityEventTools.AddPersistentListener(joinLanBtn.onClick, ui.OnClickJoinLan);

            // Divider 2
            CreateAccentBar("DrawerDiv2", settingsDrawerPanel.transform, new Vector2(0.5f, 0.268f), new Vector2(740f, 2f), new Color(1f, 1f, 1f, 0.14f));

            // Compact Controls Legend
            CreateText("ControlsHeader", settingsDrawerPanel.transform, font, "CONTROLS & PARKOUR", 16, FontStyle.Bold, new Color(0.85f, 0.68f, 1f),
                new Vector2(0.5f, 0.222f), new Vector2(460f, 26f));
            Text controlsLegend = CreateText("ControlsLegend", settingsDrawerPanel.transform, font,
                "[WASD] Move   •   [Shift] Sprint   •   [Space] Jump / Vault   •   [Shift / C] High-Drop Roll\n" +
                "[RMB] Catch / Freeze   •   [E] Ability / Hiding Pod / Hold to Rescue   •   [Esc] Pause\n" +
                "Freeze Tag Chaser:   [Q] Frost Dash   •   [F] Global Sonar",
                16, FontStyle.Normal, new Color(0.84f, 0.90f, 0.97f),
                new Vector2(0.5f, 0.115f), new Vector2(760f, 125f));
            controlsLegend.lineSpacing = 1.25f;

            settingsDrawerPanel.SetActive(false);

            // 2. IN-GAME HUD
            GameObject hudPanel = CreatePanel("HUDPanel", canvasObj.transform, new Color(0f, 0f, 0f, 0f));
            hudPanel.GetComponent<Image>().raycastTarget = false;

            GameObject vignetteObj = CreatePanel("DangerVignette", hudPanel.transform, new Color(0.9f, 0.05f, 0.05f, 0f));
            Image dangerVignette = vignetteObj.GetComponent<Image>();
            dangerVignette.raycastTarget = false;

            GameObject topLeftPill = CreateCard("TopLeftPill", hudPanel.transform, new Vector2(0.14f, 0.92f), new Vector2(380f, 92f),
                new Color(0.05f, 0.07f, 0.11f, 0.72f), new Color(0.25f, 0.75f, 1f, 0.25f));
            topLeftPill.GetComponent<Image>().raycastTarget = false;
            Text roundText = CreateText("RoundText", topLeftPill.transform, font, "ROUND 1 / 2", 22, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.68f), new Vector2(360f, 34f));
            Text coinsText = CreateText("CoinsText", topLeftPill.transform, font, "COINS: 0 (+0)", 22, FontStyle.Bold, new Color(1f, 0.85f, 0.2f),
                new Vector2(0.5f, 0.28f), new Vector2(340f, 34f));

            GameObject timerPill = CreateCard("TimerPill", hudPanel.transform, new Vector2(0.5f, 0.92f), new Vector2(460f, 96f),
                new Color(0.05f, 0.07f, 0.11f, 0.78f), new Color(1f, 1f, 1f, 0.2f));
            timerPill.GetComponent<Image>().raycastTarget = false;
            Text timerText = CreateText("TimerText", timerPill.transform, font, "02:00", 44, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.66f), new Vector2(260f, 54f));
            Text roleText = CreateText("RoleText", timerPill.transform, font, "ROLE: RUNNER", 20, FontStyle.Bold, Color.cyan,
                new Vector2(0.5f, 0.22f), new Vector2(440f, 30f));

            GameObject scorePill = CreateCard("ScorePill", hudPanel.transform, new Vector2(0.86f, 0.92f), new Vector2(380f, 58f),
                new Color(0.05f, 0.07f, 0.11f, 0.72f), new Color(0.25f, 0.75f, 1f, 0.25f));
            scorePill.GetComponent<Image>().raycastTarget = false;
            Text scoreText = CreateText("ScoreText", scorePill.transform, font, "SCORE YOU: 0 | BOT: 0", 22, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(360f, 40f));

            GameObject bottomPill = CreateCard("BottomPill", hudPanel.transform, new Vector2(0.5f, 0.065f), new Vector2(760f, 82f),
                new Color(0.05f, 0.07f, 0.11f, 0.72f), new Color(1f, 1f, 1f, 0.18f));
            bottomPill.GetComponent<Image>().raycastTarget = false;
            Text abilityText = CreateText("AbilityText", bottomPill.transform, font, "ABILITY: None", 22, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.68f), new Vector2(740f, 34f));
            Slider staminaSlider = CreateSlider("StaminaSlider", bottomPill.transform, new Vector2(0.5f, 0.26f), new Vector2(380f, 16f));

            Text trackerText = CreateText("TrackerText", hudPanel.transform, font, "", 24, FontStyle.Bold, new Color(0.85f, 0.55f, 1f),
                new Vector2(0.5f, 0.15f), new Vector2(700f, 40f));
            Text statusAlertText = CreateText("StatusAlertText", hudPanel.transform, font, "", 32, FontStyle.Bold, new Color(1f, 0.4f, 0.2f),
                new Vector2(0.5f, 0.74f), new Vector2(800f, 50f));
            Text countdownText = CreateText("CountdownText", hudPanel.transform, font, "3", 120, FontStyle.Bold, new Color(1f, 0.88f, 0.25f),
                new Vector2(0.5f, 0.56f), new Vector2(400f, 180f));
            countdownText.gameObject.SetActive(false);

            // Crosshair
            GameObject crosshairObj = new GameObject("Crosshair");
            crosshairObj.transform.SetParent(hudPanel.transform, false);
            Image crosshairImg = crosshairObj.AddComponent<Image>();
            crosshairImg.color = new Color(1f, 1f, 1f, 0.9f);
            crosshairImg.raycastTarget = false;
            RectTransform chRect = crosshairObj.GetComponent<RectTransform>();
            chRect.anchorMin = chRect.anchorMax = new Vector2(0.5f, 0.5f);
            chRect.sizeDelta = new Vector2(10f, 10f);

            // RMB Catch Prompt
            GameObject catchPromptObj = CreateCard("CatchPrompt", hudPanel.transform, new Vector2(0.5f, 0.37f), new Vector2(430f, 68f),
                new Color(0.85f, 0.12f, 0.15f, 0.92f), new Color(1f, 0.85f, 0.3f, 0.9f));
            Text catchPromptText = CreateText("CatchPromptText", catchPromptObj.transform, font, "[RMB] CLICK TO CATCH!", 30, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(410f, 60f));
            catchPromptObj.SetActive(false);

            // 2.5 PAUSE PANEL (Card)
            GameObject pausePanel = CreatePanel("PausePanel", canvasObj.transform, new Color(0.03f, 0.05f, 0.08f, 0.86f));
            GameObject pauseCard = CreateCard("PauseCard", pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(540f, 560f),
                new Color(0.08f, 0.11f, 0.17f, 0.98f), new Color(0.15f, 0.85f, 1f, 0.45f));
            CreateAccentBar("PauseAccent", pauseCard.transform, new Vector2(0.5f, 0.992f), new Vector2(540f, 6f), new Color(0.15f, 0.85f, 1f));
            CreateText("PauseTitle", pauseCard.transform, font, "GAME PAUSED", 44, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.86f), new Vector2(460f, 65f));

            Text sensValText = CreateText("SensitivityValText", pauseCard.transform, font, "Mouse Sensitivity: 0.14", 22, FontStyle.Bold, new Color(0.8f, 0.88f, 0.98f),
                new Vector2(0.5f, 0.70f), new Vector2(440f, 36f));
            Slider sensSlider = CreateInteractiveSlider("SensitivitySlider", pauseCard.transform, new Vector2(0.5f, 0.62f), new Vector2(380f, 24f), 0.03f, 0.40f, 0.14f);
            UnityEventTools.AddPersistentListener(sensSlider.onValueChanged, ui.OnSensitivityChanged);

            Button resumeBtn = CreateButton("ResumeBtn", pauseCard.transform, font, "RESUME", new Vector2(0.5f, 0.44f), new Vector2(340f, 62f), new Color(0.18f, 0.64f, 0.42f));
            Button restartBtn = CreateButton("RestartBtn", pauseCard.transform, font, "RESTART MATCH", new Vector2(0.5f, 0.29f), new Vector2(340f, 62f), new Color(0.16f, 0.56f, 0.84f));
            Button pauseMenuBtn = CreateButton("PauseMenuBtn", pauseCard.transform, font, "MAIN MENU", new Vector2(0.5f, 0.14f), new Vector2(340f, 62f), new Color(0.28f, 0.32f, 0.40f));

            UnityEventTools.AddPersistentListener(resumeBtn.onClick, ui.OnClickResume);
            UnityEventTools.AddPersistentListener(restartBtn.onClick, ui.OnClickRestart);
            UnityEventTools.AddPersistentListener(pauseMenuBtn.onClick, ui.OnClickMainMenu);
            pausePanel.SetActive(false);

            // 3. ROUND OVER PANEL (Card)
            GameObject roundOverPanel = CreatePanel("RoundOverPanel", canvasObj.transform, new Color(0.03f, 0.05f, 0.08f, 0.90f));
            GameObject roundCard = CreateCard("RoundCard", roundOverPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(920f, 560f),
                new Color(0.08f, 0.11f, 0.17f, 0.98f), new Color(0.22f, 0.72f, 0.48f, 0.5f));
            CreateAccentBar("RoundAccent", roundCard.transform, new Vector2(0.5f, 0.992f), new Vector2(920f, 6f), new Color(0.22f, 0.72f, 0.48f));
            Text roundSummaryText = CreateText("RoundSummaryText", roundCard.transform, font, "ROUND 1 COMPLETE", 28, FontStyle.Normal, Color.white,
                new Vector2(0.5f, 0.60f), new Vector2(840f, 360f));
            Button nextRoundBtn = CreateButton("NextRoundBtn", roundCard.transform, font, "START ROUND 2 (SWAP ROLES)",
                new Vector2(0.5f, 0.16f), new Vector2(440f, 68f), new Color(0.18f, 0.65f, 0.40f));
            UnityEventTools.AddPersistentListener(nextRoundBtn.onClick, ui.OnClickNextRound);

            // 4. GAME OVER PANEL (Card)
            GameObject gameOverPanel = CreatePanel("GameOverPanel", canvasObj.transform, new Color(0.03f, 0.05f, 0.08f, 0.92f));
            GameObject gameOverCard = CreateCard("GameOverCard", gameOverPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(1020f, 640f),
                new Color(0.08f, 0.11f, 0.17f, 0.98f), new Color(1f, 0.8f, 0.25f, 0.5f));
            CreateAccentBar("GameOverAccent", gameOverCard.transform, new Vector2(0.5f, 0.992f), new Vector2(1020f, 6f), new Color(1f, 0.8f, 0.25f));
            Text winnerTitleText = CreateText("WinnerTitleText", gameOverCard.transform, font, "GAME OVER", 56, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.86f), new Vector2(900f, 80f));
            Text gameOverBreakdownText = CreateText("GameOverBreakdownText", gameOverCard.transform, font, "", 25, FontStyle.Normal, Color.white,
                new Vector2(0.5f, 0.52f), new Vector2(940f, 340f));

            Button playAgainBtn = CreateButton("PlayAgainBtn", gameOverCard.transform, font, "PLAY AGAIN",
                new Vector2(0.32f, 0.14f), new Vector2(310f, 66f), new Color(0.16f, 0.58f, 0.86f));
            UnityEventTools.AddPersistentListener(playAgainBtn.onClick, ui.OnClickPlayAgain);

            Button menuBtn = CreateButton("MainMenuBtn", gameOverCard.transform, font, "MAIN MENU",
                new Vector2(0.68f, 0.14f), new Vector2(310f, 66f), new Color(0.28f, 0.32f, 0.40f));
            UnityEventTools.AddPersistentListener(menuBtn.onClick, ui.OnClickMainMenu);

            // 5. ONLINE READY CHECK PANEL (Card)
            GameObject readyPanel = CreatePanel("ReadyPanel", canvasObj.transform, new Color(0.03f, 0.05f, 0.08f, 0.92f));
            GameObject readyCard = CreateCard("ReadyCard", readyPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(760f, 440f),
                new Color(0.08f, 0.11f, 0.17f, 0.98f), new Color(0.15f, 0.85f, 1f, 0.55f));
            CreateAccentBar("ReadyAccent", readyCard.transform, new Vector2(0.5f, 0.992f), new Vector2(760f, 6f), new Color(0.15f, 0.85f, 1f));
            CreateText("ReadyTitle", readyCard.transform, font, "MATCH FOUND — READY CHECK", 36, FontStyle.Bold, Color.white,
                new Vector2(0.5f, 0.84f), new Vector2(680f, 55f));
            Text readyRoleText = CreateText("ReadyRoleText", readyCard.transform, font, "YOUR ROLE: RUNNER", 24, FontStyle.Bold, Color.cyan,
                new Vector2(0.5f, 0.68f), new Vector2(680f, 42f));
            Text readyTimerText = CreateText("ReadyTimerText", readyCard.transform, font, "AUTO-START IN 10s", 32, FontStyle.Bold, new Color(1f, 0.85f, 0.3f),
                new Vector2(0.5f, 0.53f), new Vector2(460f, 46f));
            Text readyStatusText = CreateText("ReadyStatusText", readyCard.transform, font, "YOU: NOT READY   |   OPPONENT: NOT READY", 22, FontStyle.Bold, new Color(0.84f, 0.90f, 0.98f),
                new Vector2(0.5f, 0.39f), new Vector2(680f, 40f));
            Button readyBtn = CreateButton("ReadyBtn", readyCard.transform, font, "I'M READY!",
                new Vector2(0.5f, 0.18f), new Vector2(320f, 68f), new Color(0.18f, 0.68f, 0.42f));
            UnityEventTools.AddPersistentListener(readyBtn.onClick, ui.OnClickReady);
            readyPanel.SetActive(false);

            // Wire UIManager fields
            SetSerializedField(ui, "homePanel", homePanel);
            SetSerializedField(ui, "readyPanel", readyPanel);
            SetSerializedField(ui, "readyRoleText", readyRoleText);
            SetSerializedField(ui, "readyTimerText", readyTimerText);
            SetSerializedField(ui, "readyStatusText", readyStatusText);
            SetSerializedField(ui, "readyButton", readyBtn);
            SetSerializedField(ui, "hudPanel", hudPanel);
            SetSerializedField(ui, "pausePanel", pausePanel);
            SetSerializedField(ui, "roundOverPanel", roundOverPanel);
            SetSerializedField(ui, "gameOverPanel", gameOverPanel);

            SetSerializedField(ui, "highScoreBannerText", highScoreBannerText);
            SetSerializedField(ui, "startRoleBtnText", startRoleBtnText);
            SetSerializedField(ui, "startRoleBtnBg", startRoleBtn.GetComponent<Image>());
            SetSerializedField(ui, "settingsDrawerPanel", settingsDrawerPanel);
            SetSerializedField(ui, "drawerBtnText", drawerBtnText);
            SetSerializedField(ui, "easyBtnBg", easyBtn.GetComponent<Image>());
            SetSerializedField(ui, "normalBtnBg", normalBtn.GetComponent<Image>());
            SetSerializedField(ui, "hardBtnBg", hardBtn.GetComponent<Image>());
            SetSerializedField(ui, "customBtnBg", customBtn.GetComponent<Image>());
            SetSerializedField(ui, "neonMapBtnBg", neonMapBtn.GetComponent<Image>());
            SetSerializedField(ui, "warehouseMapBtnBg", whMapBtn.GetComponent<Image>());
            SetSerializedField(ui, "atriumMapBtnBg", atMapBtn.GetComponent<Image>());
            SetSerializedField(ui, "megaMapBtnBg", megaMapBtn.GetComponent<Image>());
            SetSerializedField(ui, "classicModeBtnBg", classicModeBtn.GetComponent<Image>());
            SetSerializedField(ui, "freezeModeBtnBg", freezeModeBtn.GetComponent<Image>());
            SetSerializedField(ui, "customDifficultyPanel", customDiffPanel);
            SetSerializedField(ui, "customSpeedSlider", customSpeedSlider);
            SetSerializedField(ui, "customSpeedValueText", customSpeedValueText);
            SetSerializedField(ui, "customCatchSlider", customCatchSlider);
            SetSerializedField(ui, "customCatchValueText", customCatchValueText);
            SetSerializedField(ui, "onlineCodeInput", codeInput);
            SetSerializedField(ui, "onlineStatusText", onlineStatusText);

            SetSerializedField(ui, "roleText", roleText);
            SetSerializedField(ui, "timerText", timerText);
            SetSerializedField(ui, "roundText", roundText);
            SetSerializedField(ui, "coinsText", coinsText);
            SetSerializedField(ui, "scoreText", scoreText);
            SetSerializedField(ui, "abilityText", abilityText);
            SetSerializedField(ui, "statusAlertText", statusAlertText);
            SetSerializedField(ui, "trackerText", trackerText);
            SetSerializedField(ui, "countdownText", countdownText);
            SetSerializedField(ui, "staminaSlider", staminaSlider);
            SetSerializedField(ui, "crosshairImage", crosshairImg);
            SetSerializedField(ui, "dangerVignette", dangerVignette);
            SetSerializedField(ui, "catchPromptObject", catchPromptObj);
            SetSerializedField(ui, "catchPromptText", catchPromptText);
            SetSerializedField(ui, "sensitivitySlider", sensSlider);
            SetSerializedField(ui, "sensitivityValueText", sensValText);
            SetSerializedField(ui, "roundSummaryText", roundSummaryText);
            SetSerializedField(ui, "winnerTitleText", winnerTitleText);
            SetSerializedField(ui, "gameOverBreakdownText", gameOverBreakdownText);

            return ui;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color bgColor)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            Image img = panel.AddComponent<Image>();
            img.color = bgColor;
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return panel;
        }

        private static GameObject CreateCard(string name, Transform parent, Vector2 anchor, Vector2 size, Color bgColor, Color borderColor)
        {
            GameObject card = new GameObject(name);
            card.transform.SetParent(parent, false);
            Image img = card.AddComponent<Image>();
            img.color = bgColor;
            Outline outline = card.AddComponent<Outline>();
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(2f, -2f);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            return card;
        }

        private static void CreateAccentBar(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
        {
            GameObject bar = new GameObject(name);
            bar.transform.SetParent(parent, false);
            Image img = bar.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            RectTransform rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int fontSize, FontStyle style, Color color, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            return txt;
        }

        private static Button CreateButton(string name, Transform parent, Font font, string label, Vector2 anchor, Vector2 size, Color bgColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            Text labelTxt = CreateText("Label", go.transform, font, label, 22, FontStyle.Bold, Color.white, new Vector2(0.5f, 0.5f), size);
            labelTxt.raycastTarget = false;
            return btn;
        }

        private static InputField CreateInputField(string name, Transform parent, Font font, string placeholder, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.14f, 0.17f, 0.23f, 1f);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            Text txt = CreateText("Text", go.transform, font, "", 20, FontStyle.Bold, Color.white, new Vector2(0.5f, 0.5f), size - new Vector2(16f, 8f));
            txt.supportRichText = false;
            Text ph = CreateText("Placeholder", go.transform, font, placeholder, 18, FontStyle.Italic, new Color(0.6f, 0.65f, 0.72f), new Vector2(0.5f, 0.5f), size - new Vector2(16f, 8f));

            InputField input = go.AddComponent<InputField>();
            input.textComponent = txt;
            input.placeholder = ph;
            return input;
        }

        private static Slider CreateSlider(string name, Transform parent, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;

            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.15f, 0.15f, 0.18f, 0.85f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(2f, 2f);
            faRt.offsetMax = new Vector2(-2f, -2f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.25f, 0.85f, 0.45f, 1f);
            RectTransform fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            Slider slider = go.AddComponent<Slider>();
            slider.fillRect = fRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.interactable = false;
            return slider;
        }

        private static Slider CreateInteractiveSlider(string name, Transform parent, Vector2 anchor, Vector2 size, float min, float max, float defaultValue)
        {
            Slider slider = CreateSlider(name, parent, anchor, size);
            slider.interactable = true;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = defaultValue;

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(slider.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(10f, 0f);
            haRt.offsetMax = new Vector2(-10f, 0f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = Color.white;
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(22f, size.y + 8f);

            slider.handleRect = hRt;
            slider.targetGraphic = handleImg;
            return slider;
        }

        private static void SetSerializedField(Object target, string fieldName, object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[TagGameBuilder] Property '{fieldName}' not found on {target.GetType().Name}");
                return;
            }

            if (value is Object objVal) prop.objectReferenceValue = objVal;
            else if (value is bool boolVal) prop.boolValue = boolVal;
            else if (value is float floatVal) prop.floatValue = floatVal;
            else if (value is int intVal) prop.intValue = intVal;

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddSceneToBuildSettings(string path)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
