using System;
using System.IO;
using BKPureNature;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds a cohesive, modular Thai rural countryside village & traditional market
/// powered 100% by Pure Nature 2: Asian Valley (sculpted Terrain, BK/Water, BK/Vegetation,
/// BK/Sky, Environment Manager wind & volumetric clouds, ACES Post-Processing, Asian vegetables,
/// lotus riverbanks, Karst hills, and traditional Thai wooden stilt houses & bamboo stalls).
/// </summary>
[InitializeOnLoad]
public static class ThaiRuralVillageBuilder
{
    private const string RequestFile = "Library/ThaiRuralVillage.request";
    private const string ScenePath = "Assets/Scenes/BanBuaVillageAssets.unity";
    private const string RootName = "Thai Rural Village";
    private const string MaterialFolder = "Assets/Materials/ThaiRuralVillage";
    private const string TerrainAssetPath = "Assets/Art/ThaiValleyTerrain.asset";

    private const string AsianRoot = "Assets/BK/PureNature_AsianValley/";
    private const string AsianPrefabs = AsianRoot + "Prefabs/";
    private const string AsianLayers = AsianRoot + "Textures/Surfaces/Layers/";

    private static double nextCheck;

    static ThaiRuralVillageBuilder()
    {
        EditorApplication.update += PollRequest;
    }

    private static void PollRequest()
    {
        if (EditorApplication.timeSinceStartup < nextCheck)
            return;
        nextCheck = EditorApplication.timeSinceStartup + 2.0;
        ApplyRequested();
    }

    private static void ApplyRequested()
    {
        if (!File.Exists(RequestFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        if (scene.isDirty)
        {
            Debug.LogWarning("THAI_RURAL_WAITING: Save current scene changes in Edit Mode before building.");
            return;
        }

        Build();
        if (File.Exists(RequestFile))
            File.Delete(RequestFile);
    }

    [MenuItem("เมืองนี้ต้องเว้า/Build Thai Rural Village Map")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before building the Thai Rural Village map.");
            return;
        }

        EnsureFolder("Assets/Materials", "ThaiRuralVillage");
        EnsureFolder("Assets", "Art");

        var existing = GameObject.Find(RootName);
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing);

        HideLegacyVisualsCleanly();

        var p = CreatePalette();
        var root = new GameObject(RootName).transform;

        // Modular 9-zone hierarchy ready for Chapter 2+ partner handoff
        SetupPureNatureAtmosphere(Group(root, "00_Atmosphere_And_Lighting"));
        var terrain = BuildSculptedValleyTerrain(Group(root, "01_Sculpted_Valley_Terrain"));
        BuildPaKhamHomeZone(Group(root, "02_Zone_PaKham_Home"), p, terrain);
        BuildCrossroadsUncleMeeZone(Group(root, "03_Zone_Crossroads_UncleMee"), p, terrain);
        BuildOldThaiMarketZone(Group(root, "04_Zone_Old_Thai_Market"), p, terrain);
        BuildRiversideMarketAndRiverZone(Group(root, "05_Zone_Riverside_Market_And_River"), p, terrain);
        BuildVillagerHousesZone(Group(root, "06_Zone_Villager_Houses"), p, terrain);
        BuildCountrysideNatureAndPaddiesZone(Group(root, "07_Zone_Countryside_Nature_And_Paddies"), p, terrain);
        BuildChapter2ExpansionAnchors(Group(root, "08_Chapter2_Expansion_Anchors"));

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save BanBuaVillageAssets.unity after building Pure Nature 2 Asian Thai village.");

        Debug.Log("PURE_NATURE_MASTER_EDITION_SAVED: archways, Sala Rim Nam, Thiang Na huts, folding-door shophouse, 3-color ribbon longtail boats, grounded Karst horizon, dense paddies, and Chapter 2 anchors.");
    }

    private static void HideLegacyVisualsCleanly()
    {
        var assetVillage = GameObject.Find("Asset Village");
        if (assetVillage != null)
        {
            SetChildActive(assetVillage.transform, "Buildings", false);
            SetChildActive(assetVillage.transform, "Nature", false);
            SetChildActive(assetVillage.transform, "Bua Market", false);
            foreach (Transform child in assetVillage.transform)
            {
                if (child.name.StartsWith("House collision") || child.name.StartsWith("Tree collision"))
                    child.gameObject.SetActive(false);
            }
        }

        var expansion = GameObject.Find("Village Expansion");
        if (expansion != null)
        {
            SetChildActive(expansion.transform, "Paths and square", false);
            SetChildActive(expansion.transform, "Village square", false);
        }

        var oldRiverside = GameObject.Find("Thai Riverside Market");
        if (oldRiverside != null) oldRiverside.SetActive(false);

        var oldShopSign = GameObject.Find("Shop Sign");
        if (oldShopSign != null) oldShopSign.SetActive(false);

        var legacyPolish = GameObject.Find("Village Visual Polish");
        if (legacyPolish != null) legacyPolish.SetActive(false);

        // Preserve Storyboard Locations root for MarketPlayValidation, hide old meshes
        var storyboardLocations = GameObject.Find("Storyboard Locations");
        if (storyboardLocations != null)
        {
            foreach (Transform child in storyboardLocations.transform)
                child.gameObject.SetActive(false);
        }

        var structure = GameObject.Find("Shop Structure");
        if (structure != null)
        {
            foreach (Transform child in structure.transform)
            {
                if (child.name == "Boundary")
                {
                    if (child.TryGetComponent<Renderer>(out var r)) r.enabled = false;
                }
                else
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        // Disable flat legacy Ground plane visual & collider (replaced seamlessly by sculpted Terrain at y = 0)
        var world = UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        if (world != null && world.ShopNpc != null)
        {
            var ground = world.ShopNpc.parent.Find("Ground");
            if (ground != null)
            {
                if (ground.TryGetComponent<Renderer>(out var gr)) gr.enabled = false;
                if (ground.TryGetComponent<Collider>(out var gc)) gc.enabled = false;
            }
        }
    }

    private static void SetChildActive(Transform parent, string childName, bool active)
    {
        var child = parent.Find(childName);
        if (child != null) child.gameObject.SetActive(active);
    }

    // -------------------------------------------------------------------------
    // 00. PURE NATURE 2 ATMOSPHERE, WIND, CLOUDS & ACES POST-PROCESSING
    // -------------------------------------------------------------------------
    private static void SetupPureNatureAtmosphere(Transform zone)
    {
        // Sun (Afternoon Sun used by ShopDemoController for Scene 6 evening tint)
        var sun = GameObject.Find("Afternoon Sun")?.GetComponent<Light>()
                  ?? UnityEngine.Object.FindAnyObjectByType<Light>();
        if (sun != null)
        {
            sun.color = new Color(1.0f, 0.94f, 0.82f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.transform.rotation = Quaternion.Euler(36f, -38f, 0f);
            RenderSettings.sun = sun;
        }

        // Native Pure Nature 2 Asian Valley Skybox (BK/Sky)
        var asianSky = AssetDatabase.LoadAssetAtPath<Material>(AsianRoot + "Textures/Sky/Sky_AsianValley.mat");
        if (asianSky != null)
            RenderSettings.skybox = asianSky;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.60f, 0.78f, 0.92f);
        RenderSettings.ambientEquatorColor = new Color(0.76f, 0.78f, 0.70f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.35f, 0.22f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.68f, 0.82f, 0.88f);
        RenderSettings.fogDensity = 0.0038f;

        // Pure Nature 2 Environment Manager (live wind on all BK/Vegetation + volumetric clouds)
        var envPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AsianPrefabs + "Environment Manager.prefab");
        if (envPrefab != null)
        {
            var envGo = (GameObject)PrefabUtility.InstantiatePrefab(envPrefab);
            envGo.name = "BK Environment Manager";
            envGo.transform.SetParent(zone, false);
            var env = envGo.GetComponent<BK_EnvironmentManager>();
            if (env != null)
            {
                env.directionalLight = sun;
                // Keep Scene 6 sunset tinting in ShopDemoController working smoothly
                env.overrideSunColor = false;
                env.overrideFogColor = false;
                env.overrideAmbientColor = false;
                env.overrideCloudColor = true;
                env.baseWindPower = 1.8f;
                env.baseWindSpeed = 0.85f;
                env.microPower = 0.08f;
                env.renderDistance = 95f;
                env.Altitude = 220f;
                env.volumeSize = 140f;
                env.volumeSamples = 18;
            }
        }

        // Global Post-Processing Volume using Pure Nature 2 Valley_PostProcess.asset
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(AsianRoot + "Settings/Valley_PostProcess.asset");
        if (profile != null)
        {
            var volGo = new GameObject("Valley PostProcess Volume");
            volGo.transform.SetParent(zone, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
        }

        // Enable Post-Processing & Anti-Aliasing on Player Camera
        var mainCam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
        if (mainCam != null)
        {
            var uac = mainCam.GetComponent<UniversalAdditionalCameraData>() ?? mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            uac.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }
    }

    // -------------------------------------------------------------------------
    // 01. SCULPTED 220x220 UNITY TERRAIN WITH PURE NATURE 2 LAYERS
    // -------------------------------------------------------------------------
    private static Terrain BuildSculptedValleyTerrain(Transform zone)
    {
        const float size = 220f;
        const float maxHeight = 28f;
        const float baseY = -6f; // Terrain world Y = -6 => normalized height 6/28 gives exact world Y = 0.00!
        const int hRes = 257;
        const int aRes = 256;

        var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainAssetPath);
        if (td == null)
        {
            td = new TerrainData();
            AssetDatabase.CreateAsset(td, TerrainAssetPath);
        }

        td.heightmapResolution = hRes;
        td.alphamapResolution = aRes;
        td.baseMapResolution = 256;
        td.size = new Vector3(size, maxHeight, size);

        // Assign all 6 Pure Nature 2 Asian Valley TerrainLayers
        var layers = new[]
        {
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(AsianLayers + "Grass.terrainlayer"),        // 0: Main rural grass
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(AsianLayers + "Dirt.terrainlayer"),         // 1: Rural laterite roads
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(AsianLayers + "GrassDirt.terrainlayer"),    // 2: Worn market earth
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(AsianLayers + "Gravel.terrainlayer"),       // 3: Crossroads & plaza
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(AsianLayers + "Mud.terrainlayer"),          // 4: Paddy beds & riverbank
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(AsianLayers + "Grass_darker.terrainlayer"), // 5: Forest & hillside grass
        };
        td.terrainLayers = layers;

        float originX = -size * 0.5f;
        float originZ = -size * 0.5f + 16f; // Covers z = -94 .. +126

        // 1) Sculpt heightmap: perfectly flat y = 0 in playable village, real riverbed & paddy basins, rolling valley hills outside
        var heights = new float[hRes, hRes];
        for (int iz = 0; iz < hRes; iz++)
        {
            float wz = originZ + (iz / (float)(hRes - 1)) * size;
            for (int ix = 0; ix < hRes; ix++)
            {
                float wx = originX + (ix / (float)(hRes - 1)) * size;
                float y = ComputeTerrainWorldY(wx, wz);
                heights[iz, ix] = Mathf.Clamp01((y - baseY) / maxHeight);
            }
        }
        td.SetHeights(0, 0, heights);

        // 2) Paint organic splatmaps with soft feathered blending (zero hard rectangle seams!)
        var alpha = new float[aRes, aRes, layers.Length];
        for (int iz = 0; iz < aRes; iz++)
        {
            float wz = originZ + ((iz + 0.5f) / aRes) * size;
            for (int ix = 0; ix < aRes; ix++)
            {
                float wx = originX + ((ix + 0.5f) / aRes) * size;
                ComputeSplatWeights(wx, wz, out float wGrass, out float wDirt, out float wMarket, out float wGravel, out float wMud, out float wDark);
                float sum = wGrass + wDirt + wMarket + wGravel + wMud + wDark;
                if (sum <= 0.0001f) { wGrass = 1f; sum = 1f; }
                alpha[iz, ix, 0] = wGrass / sum;
                alpha[iz, ix, 1] = wDirt / sum;
                alpha[iz, ix, 2] = wMarket / sum;
                alpha[iz, ix, 3] = wGravel / sum;
                alpha[iz, ix, 4] = wMud / sum;
                alpha[iz, ix, 5] = wDark / sum;
            }
        }
        td.SetAlphamaps(0, 0, alpha);
        EditorUtility.SetDirty(td);

        var tGo = Terrain.CreateTerrainGameObject(td);
        tGo.name = "Asian Valley Terrain";
        tGo.transform.SetParent(zone, false);
        tGo.transform.position = new Vector3(originX, baseY, originZ);

        var terrain = tGo.GetComponent<Terrain>();
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 3f;
        terrain.basemapDistance = 300f;
        return terrain;
    }

    private static float ComputeTerrainWorldY(float x, float z)
    {
        float y = 0f;

        // Real river channel past z = 33.2 .. 66.5 (deepens smoothly to -2.35m for BK/Water depth & foam!)
        if (z > 32.6f && z < 69.5f)
        {
            float bankS = SmoothStep(32.6f, 36.2f, z);
            float bankN = 1f - SmoothStep(62.0f, 69.5f, z);
            float channel = bankS * bankN;
            // Gentle natural river curve & undulations
            float ripple = Mathf.PerlinNoise(x * 0.04f + 3.1f, z * 0.05f + 1.7f) * 0.35f;
            y -= channel * (2.30f + ripple);
        }

        // Sculpted terraced rice paddy basins on West (-47..-24.5) and East (24.5..47)
        bool inWestPaddy = IsInsidePaddyBasin(x, z, -35.5f, -13.5f, 10.5f, 6.5f) || IsInsidePaddyBasin(x, z, -35.5f, 4.5f, 10.5f, 6.5f);
        bool inEastPaddy = IsInsidePaddyBasin(x, z, 35.5f, -13.5f, 10.5f, 6.5f) || IsInsidePaddyBasin(x, z, 35.5f, 4.5f, 10.5f, 6.5f);
        if (inWestPaddy || inEastPaddy)
        {
            y = Mathf.Min(y, -0.26f);
        }
        else if (IsOnPaddyBund(x, z))
        {
            y = Mathf.Max(y, 0.16f);
        }

        // Far riverbank rising into gentle valley hillside (z > 67)
        if (z > 67f)
        {
            float rise = SmoothStep(67f, 95f, z);
            float noise = Mathf.PerlinNoise(x * 0.025f + 10f, z * 0.025f + 5f);
            y += rise * (4.5f + noise * 9.5f);
        }

        // Gentle rolling valley hills beyond outer playable bounds (leaving South/East/West expansion roads open!)
        float absX = Mathf.Abs(x);
        if (absX > 50f && z < 32f)
        {
            float edge = SmoothStep(50f, 88f, absX);
            // Keep east-west expansion corridor around z = -4 gently flatter
            float roadMask = 1f - 0.75f * Mathf.Exp(-Mathf.Pow((z + 4f) / 10f, 2f));
            float hill = Mathf.PerlinNoise(x * 0.03f + 4.2f, z * 0.03f + 8.1f);
            y += edge * roadMask * (3.0f + hill * 10.0f);
        }
        if (z < -42f)
        {
            float southEdge = SmoothStep(-42f, -84f, z);
            // Keep main south arrival road (x = 0) flat for future Chapter 2 road expansion!
            float roadMask = 1f - 0.85f * Mathf.Exp(-Mathf.Pow(x / 10f, 2f));
            float hill = Mathf.PerlinNoise(x * 0.03f + 1.5f, z * 0.03f + 2.3f);
            y += southEdge * roadMask * (2.5f + hill * 8.5f);
        }

        return y;
    }

    private static bool IsInsidePaddyBasin(float x, float z, float cx, float cz, float halfW, float halfL)
    {
        return Mathf.Abs(x - cx) < halfW && Mathf.Abs(z - cz) < halfL;
    }

    private static bool IsOnPaddyBund(float x, float z)
    {
        bool nearWest = Mathf.Abs(x + 35.5f) < 11.4f && z > -21f && z < 12f;
        bool nearEast = Mathf.Abs(x - 35.5f) < 11.4f && z > -21f && z < 12f;
        return (nearWest || nearEast) &&
               !IsInsidePaddyBasin(x, z, -35.5f, -13.5f, 10.5f, 6.5f) &&
               !IsInsidePaddyBasin(x, z, -35.5f, 4.5f, 10.5f, 6.5f) &&
               !IsInsidePaddyBasin(x, z, 35.5f, -13.5f, 10.5f, 6.5f) &&
               !IsInsidePaddyBasin(x, z, 35.5f, 4.5f, 10.5f, 6.5f);
    }

    private static void ComputeSplatWeights(float x, float z,
        out float wGrass, out float wDirt, out float wMarket, out float wGravel, out float wMud, out float wDark)
    {
        float n = Mathf.PerlinNoise(x * 0.09f + 13.7f, z * 0.09f + 7.3f);
        float n2 = Mathf.PerlinNoise(x * 0.04f + 2.1f, z * 0.04f + 19.4f);

        wGrass = 0.85f + n2 * 0.35f;
        wDark = Mathf.Clamp01((n2 - 0.45f) * 1.6f);
        wDirt = 0f;
        wMarket = 0f;
        wGravel = 0f;
        wMud = 0f;

        // Main north-south rural laterite road (x = 0, z = -75..31) with organic wavy wobble
        float roadX = Mathf.Sin(z * 0.06f) * 0.45f;
        float mainRoad = RoadMask(Mathf.Abs(x - roadX), 2.3f, 3.9f) * (z < 31.5f ? 1f : 0f);
        wDirt = Mathf.Max(wDirt, mainRoad * 1.4f);

        // Pa Kham home lane (z = -4, x = -22..22)
        float homeLane = RoadMask(Mathf.Abs(z + 4f), 1.9f, 3.3f) * BandMask(x, -22f, 22f, 3f);
        wDirt = Mathf.Max(wDirt, homeLane * 1.25f);

        // Crossroads lane at Uncle Mee (z = 8, x = -22..22)
        float crossLane = RoadMask(Mathf.Abs(z - 8f), 2.0f, 3.4f) * BandMask(x, -23f, 23f, 3f);
        wDirt = Mathf.Max(wDirt, crossLane * 1.25f);

        // South village crossroad (z = -21, x = -23..23)
        float southLane = RoadMask(Mathf.Abs(z + 21f), 1.8f, 3.1f) * BandMask(x, -23f, 23f, 3f);
        wDirt = Mathf.Max(wDirt, southLane * 1.15f);

        // Organic worn market square (x = -16..16, z = 0..24)
        float marketBox = BandMask(x, -16f, 16f, 4.5f) * BandMask(z, -0.5f, 24.5f, 4.0f);
        wMarket = marketBox * (1.1f + n * 0.5f);

        // Gravel accent at Uncle Mee's crossroads & riverside market approach
        float guidePlaza = Mathf.Exp(-((x + 6.5f) * (x + 6.5f) + (z - 8f) * (z - 8f)) / 24f);
        float riverPlaza = BandMask(x, -19f, 19f, 4f) * BandMask(z, 23.5f, 30.5f, 2.5f);
        wGravel = Mathf.Max(guidePlaza * 0.9f, riverPlaza * 1.05f);

        // Mud in river channel, riverbanks, and rice paddy basins/bunds
        if (z > 31.8f && z < 69.0f)
        {
            float riverMud = SmoothStep(31.8f, 34.5f, z) * (1f - SmoothStep(64.0f, 69.5f, z));
            wMud = Mathf.Max(wMud, riverMud * 3.0f);
        }
        if (IsInsidePaddyBasin(x, z, -35.5f, -13.5f, 11.6f, 7.6f) ||
            IsInsidePaddyBasin(x, z, -35.5f, 4.5f, 11.6f, 7.6f) ||
            IsInsidePaddyBasin(x, z, 35.5f, -13.5f, 11.6f, 7.6f) ||
            IsInsidePaddyBasin(x, z, 35.5f, 4.5f, 11.6f, 7.6f))
        {
            wMud = Mathf.Max(wMud, 2.6f);
        }

        // Darker forest grass on surrounding hills
        if (Mathf.Abs(x) > 45f || z > 66f || z < -38f)
            wDark += 0.9f;

        // Suppress grass where dirt/mud/market dominate
        float nonGrass = Mathf.Clamp01(wDirt + wMarket * 0.7f + wMud);
        wGrass *= (1f - nonGrass * 0.85f);
    }

    private static float RoadMask(float dist, float inner, float outer) => 1f - SmoothStep(inner, outer, dist);
    private static float BandMask(float v, float min, float max, float feather) =>
        SmoothStep(min - feather, min + feather * 0.4f, v) * (1f - SmoothStep(max - feather * 0.4f, max + feather, v));
    private static float SmoothStep(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    // -------------------------------------------------------------------------
    // SHARED MATERIALS (PURE NATURE 2 TEXTURES & WATER)
    // -------------------------------------------------------------------------
    private sealed class Palette
    {
        public Material Teak, Bamboo, PlankLight, WovenMat, ZincRoof, ClayRoof;
        public Material AwningRed, AwningCream, AwningGreen, AwningBlue, AwningOrange, AwningGold;
        public Material Pottery, PlasticBag, MetalDark, GlassJar, TruckBody, TruckTire, TruckGlass, LanternGlow;
        public Material WaterValley, WaterRicefield;
        public Color SignLight = new Color(0.98f, 0.93f, 0.76f);
    }

    private static Palette CreatePalette()
    {
        var bambooDry = LoadTex(AsianRoot + "Models/Props/Textures/Bamboo_dry_a.tga");
        var bambooNorm = LoadTex(AsianRoot + "Models/Props/Textures/Bamboo_n.tga");

        return new Palette
        {
            Teak = MakeTexturedMat("PN2_AgedTeak", new Color(0.42f, 0.27f, 0.16f), 0.10f, bambooDry, bambooNorm, new Vector2(2f, 2f)),
            Bamboo = MakeTexturedMat("PN2_BambooWeave", new Color(0.84f, 0.72f, 0.46f), 0.10f, bambooDry, bambooNorm, new Vector2(2f, 2f)),
            PlankLight = MakeTexturedMat("PN2_WoodPlank", new Color(0.68f, 0.48f, 0.30f), 0.08f, bambooDry, bambooNorm, new Vector2(3f, 2f)),
            WovenMat = MakeTexturedMat("PN2_WovenMat", new Color(0.88f, 0.76f, 0.46f), 0.06f, bambooDry, bambooNorm, new Vector2(4f, 4f)),
            ZincRoof = MakeMat("PN2_ZincRoof", new Color(0.52f, 0.56f, 0.57f), 0.36f, 0.28f),
            ClayRoof = MakeMat("PN2_ThaiClayRoof", new Color(0.64f, 0.25f, 0.14f), 0.14f, 0f),
            AwningRed = MakeMat("PN2_AwningRed", new Color(0.72f, 0.19f, 0.13f), 0.06f, 0f),
            AwningCream = MakeMat("PN2_AwningCream", new Color(0.94f, 0.88f, 0.72f), 0.06f, 0f),
            AwningGreen = MakeMat("PN2_AwningGreen", new Color(0.18f, 0.44f, 0.24f), 0.06f, 0f),
            AwningBlue = MakeMat("PN2_AwningBlue", new Color(0.18f, 0.39f, 0.60f), 0.06f, 0f),
            AwningOrange = MakeMat("PN2_AwningOrange", new Color(0.82f, 0.45f, 0.15f), 0.06f, 0f),
            AwningGold = MakeMat("PN2_AwningGold", new Color(0.92f, 0.74f, 0.20f), 0.08f, 0f),
            Pottery = MakeMat("PN2_ClayPottery", new Color(0.60f, 0.31f, 0.17f), 0.18f, 0f),
            PlasticBag = MakeMat("PN2_PlasticBag", new Color(0.95f, 0.93f, 0.88f), 0.28f, 0f),
            MetalDark = MakeMat("PN2_VintageMetal", new Color(0.22f, 0.25f, 0.24f), 0.42f, 0.4f),
            GlassJar = MakeMat("PN2_GlassJar", new Color(0.84f, 0.94f, 0.93f), 0.82f, 0.1f),
            TruckBody = MakeMat("PN2_PickupTruck", new Color(0.84f, 0.82f, 0.74f), 0.45f, 0.18f),
            TruckTire = MakeMat("PN2_TruckTire", new Color(0.12f, 0.12f, 0.13f), 0.16f, 0f),
            TruckGlass = MakeMat("PN2_TruckGlass", new Color(0.26f, 0.42f, 0.48f), 0.85f, 0.1f),
            LanternGlow = MakeEmissiveMat("PN2_LanternGlow", new Color(1.0f, 0.86f, 0.48f), new Color(1.0f, 0.70f, 0.24f) * 1.8f),
            WaterValley = AssetDatabase.LoadAssetAtPath<Material>(AsianRoot + "Models/Water/Textures/Materials/WaterValley.mat"),
            WaterRicefield = AssetDatabase.LoadAssetAtPath<Material>(AsianRoot + "Models/Water/Textures/Materials/WaterRicefield.mat"),
        };
    }

    // -------------------------------------------------------------------------
    // 02. PA KHAM'S HOME ZONE (SCENE 1 & 6)
    // -------------------------------------------------------------------------
    private static void BuildPaKhamHomeZone(Transform zone, Palette p, Terrain terrain)
    {
        BuildThaiStiltHouse(zone, "บ้านป้าคำ (Thai Stilt House)", new Vector3(-8.5f, 0f, -8.5f), 0f, p.ClayRoof, p.Teak, p.PlankLight, p);
        BuildPickupTruck(zone, "Pickup truck (Scene 1)", new Vector3(-14.2f, 0f, -2.5f), 18f, p);
        BuildSpiritHouse(zone, "ศาลพระภูมิหน้าบ้าน", new Vector3(-4.2f, 0f, -6.2f), p);

        // Pure Nature 2 bamboo yard fence, bamboo ladder, and lush ferns/flowers around house
        PlaceAsian(zone, "Props/Bamboo_barrier_1.prefab", "Home Bamboo Fence W", new Vector3(-10.5f, 0f, -1.6f), 0f, 1.0f, true, terrain);
        PlaceAsian(zone, "Props/Bamboo_barrier_2.prefab", "Home Bamboo Fence E", new Vector3(8.5f, 0f, -1.6f), 0f, 1.0f, true, terrain);
        PlaceAsian(zone, "Props/Bamboo_ladder.prefab", "House Bamboo Ladder", new Vector3(-11.4f, 0f, -7.2f), 85f, 0.9f, false, terrain);

        // Tropical garden bed beside stairs & spirit house
        PlaceAsian(zone, "Plants/Cyrtomium_1.prefab", "Home Fern 1", new Vector3(-6.0f, 0f, -5.2f), 20f, 1.1f, false, terrain);
        PlaceAsian(zone, "Plants/Cyrtomium_2.prefab", "Home Fern 2", new Vector3(-11.2f, 0f, -5.6f), 110f, 1.2f, false, terrain);
        PlaceAsian(zone, "Plants/Astilb_1.prefab", "Home Flower 1", new Vector3(-4.6f, 0f, -5.6f), 45f, 1.0f, false, terrain);
        PlaceAsian(zone, "Plants/Cardinal_1.prefab", "Home Flower 2", new Vector3(-3.8f, 0f, -6.7f), 140f, 1.0f, false, terrain);
        PlaceAsian(zone, "Trees/Bamboo2.prefab", "Home Bamboo Grove", new Vector3(-13.8f, 0f, -11.5f), 30f, 0.95f, false, terrain);
        PlaceAsian(zone, "Trees/Osmanthus1.prefab", "Home Shade Tree", new Vector3(-15.5f, 0f, -7.5f), 15f, 0.85f, false, terrain);
        AddCylinderCollider(zone, "Home Tree Col", new Vector3(-15.5f, 1f, -7.5f), 0.5f, 2.2f);

        // Seamless non-intrusive [F] entrance portal at Pa Kham's veranda stairs -> PaKhamHouseInterior.unity
        var doorPortalGo = new GameObject("Pa Kham House Entrance Portal");
        doorPortalGo.transform.SetParent(zone, false);
        doorPortalGo.transform.position = new Vector3(-8.5f, 1.0f, -4.8f);
        var portal = doorPortalGo.AddComponent<VillageHouseDoorPortal>();
        portal.interiorSceneName = "PaKhamHouseInterior";
        portal.interactRadius = 3.2f;

        var promptGo = new GameObject("Enter House Prompt");
        promptGo.transform.SetParent(doorPortalGo.transform, false);
        promptGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        var tmp = promptGo.AddComponent<TextMeshPro>();
        var thaiFont = Resources.Load<TMP_FontAsset>("ThaiFont SDF");
        if (thaiFont != null) tmp.font = thaiFont;
        tmp.text = "[F] เข้าบ้านป้าคำ";
        tmp.fontSize = 3.0f;
        tmp.color = new Color(1.0f, 0.90f, 0.48f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(4.2f, 0.9f);
        portal.worldPrompt = tmp;
    }

    // -------------------------------------------------------------------------
    // 03. CROSSROADS & UNCLE MEE ZONE (SCENE 2)
    // -------------------------------------------------------------------------
    private static void BuildCrossroadsUncleMeeZone(Transform zone, Palette p, Terrain terrain)
    {
        // Iconic golden-blooming Asian Osmanthus shade tree behind Uncle Mee (-7, 1, 8)
        PlaceAsian(zone, "Trees/Osmanthus1_yellow.prefab", "Uncle Mee Big Shade Tree", new Vector3(-8.8f, 0f, 9.8f), 25f, 1.05f, false, terrain);
        AddCylinderCollider(zone, "Uncle Mee Tree Col", new Vector3(-8.8f, 1f, 9.8f), 0.55f, 2.2f);

        // Handcrafted teak & bamboo roadside bench (grounded cleanly on y = 0)
        BuildRusticBench(zone, "Uncle Mee Bench", new Vector3(-7.0f, 0f, 8.85f), 0f, p);

        // Wooden directional signpost
        Box(zone, "Signpost pole", new Vector3(-4.5f, 1.25f, 9.1f), new Vector3(0.14f, 2.5f, 0.14f), p.Teak, true);
        Box(zone, "Sign arm E", new Vector3(-3.82f, 2.15f, 9.1f), new Vector3(1.55f, 0.34f, 0.08f), p.PlankLight, false);
        Label(zone, "ร้านป้าแสง →", new Vector3(-3.82f, 2.15f, 9.05f), 0.22f, p.SignLight, new Vector2(1.45f, 0.30f), 0f);
        Box(zone, "Sign arm N", new Vector3(-4.5f, 1.72f, 9.52f), new Vector3(0.08f, 0.34f, 1.55f), p.PlankLight, false);
        Label(zone, "ตลาดริมน้ำ ↑", new Vector3(-4.44f, 1.72f, 9.52f), 0.20f, p.SignLight, new Vector2(1.45f, 0.30f), 90f);

        // Bamboo fence, rocks & ferns around tree roots
        PlaceAsian(zone, "Props/Bamboo_barrier_1.prefab", "Crossroads Bamboo Fence", new Vector3(-11.0f, 0f, 10.6f), 25f, 1.0f, true, terrain);
        PlaceAsian(zone, "Rocks/Rock_1.prefab", "Tree Root Rock", new Vector3(-9.9f, 0f, 9.1f), 40f, 0.32f, false, terrain);
        PlaceAsian(zone, "Plants/CyrtomiumDark_1.prefab", "Tree Root Fern", new Vector3(-8.4f, 0f, 10.7f), 70f, 1.1f, false, terrain);
        PlaceAsian(zone, "Plants/Money_1.prefab", "Tree Root Groundcover", new Vector3(-7.9f, 0f, 9.5f), 15f, 1.1f, false, terrain);
    }

    // -------------------------------------------------------------------------
    // 04. OLD-FASHIONED THAI MARKET ZONE (SCENES 3, 4, 5)
    // -------------------------------------------------------------------------
    private static void BuildOldThaiMarketZone(Transform zone, Palette p, Terrain terrain)
    {
        // 0. Grand Thai Market Entrance & Riverside Archways framing the walking street sightline
        BuildThaiMarketArchway(zone, "ซุ้มประตูตลาดเก่าบ้านบัว", new Vector3(0f, 0f, -0.55f), "ตลาดเก่าบ้านบัว", p);
        BuildThaiMarketArchway(zone, "ซุ้มประตูตลาดริมน้ำ", new Vector3(0f, 0f, 24.4f), "ตลาดริมน้ำบ้านบัว", p);

        // 1. Bua's Produce Stall (ร้านผักพี่บัว) — counter top at EXACT y = 1.10 under PapayaDisplay_1..5!
        BuildBuaProduceStall(zone, p, terrain);

        // 2. Pa Saeng's Somtam & Food Stall (ร้านอาหารป้าแสง) — counter top at EXACT y = 1.15 under cookingBowl!
        BuildPaSaengRestaurant(zone, new Vector3(12.2f, 0f, 6.9f), p, terrain);

        // 3. Old Wooden Grocery Shop (ร้านชำไม้เก่ายายคำ)
        BuildOldWoodenGrocery(zone, new Vector3(-14.0f, 0f, 14.0f), 90f, p);

        // 4. Traditional Thai Coffee Stall (กาแฟโบราณ)
        BuildMarketStall(zone, "ร้านกาแฟโบราณ", new Vector3(14.0f, 0f, 15.4f), -90f,
            "กาแฟโบราณ\nโอเลี้ยง • ชาเย็น", p.AwningBlue, p.AwningCream, p, false, false, true);
        BuildRusticDiningSet(zone, "Coffee Dining Set", new Vector3(10.6f, 0f, 15.4f), 90f, p);

        // 5. Thai Desserts & Fried Banana Stall (ขนมไทย กล้วยทอด)
        BuildMarketStall(zone, "แผงขนมไทย", new Vector3(-12.0f, 0f, 3.2f), 90f,
            "ขนมไทย\nกล้วยทอด", p.AwningOrange, p.AwningCream, p, false, false, false);

        // 6. Fresh Asian Vegetables Stall (ผักสดพื้นบ้าน — real Pure Nature 2 Cabbage, Pakchoi, Radish!)
        BuildMarketStall(zone, "แผงผักสดพื้นบ้าน", new Vector3(-6.8f, 0f, 19.0f), 0f,
            "ผักสดพื้นบ้าน\nกะหล่ำ • ไชเท้า", p.AwningGreen, p.AwningCream, p, false, true, false);

        // 7. Rice & Dry Goods Stall (ข้าวสาร ของแห้ง)
        BuildMarketStall(zone, "แผงข้าวสารของแห้ง", new Vector3(7.2f, 0f, 19.0f), 0f,
            "ข้าวสาร\nพริกแห้ง • หอมกระเทียม", p.AwningRed, p.AwningCream, p, true, false, false);

        // Festive Thai market bunting & warm glowing lanterns across the market lane
        BuildMarketBuntingAndLanterns(zone, p);
    }

    private static void BuildBuaProduceStall(Transform parent, Palette p, Terrain terrain)
    {
        var stall = Group(parent, "ร้านผักพี่บัว (Bua's Produce)");
        stall.position = new Vector3(0f, 0f, 2.75f);

        foreach (float x in new[] { -1.80f, 1.80f })
        foreach (float z in new[] { -1.30f, 1.30f })
            Box(stall, "Stall post", new Vector3(x, 1.36f, z), new Vector3(0.15f, 2.72f, 0.15f), p.Teak, true);

        // Pitched striped awning + elevated valance so BOTH lines of Thai sign are 100% visible
        Box(stall, "Awning L", new Vector3(-0.96f, 3.06f, 0f), new Vector3(2.16f, 0.10f, 3.16f), p.AwningRed, false, Quaternion.Euler(0f, 0f, 15f));
        Box(stall, "Awning R", new Vector3(0.96f, 3.06f, 0f), new Vector3(2.16f, 0.10f, 3.16f), p.AwningCream, false, Quaternion.Euler(0f, 0f, -15f));
        Box(stall, "Front cross beam", new Vector3(0f, 2.70f, -1.30f), new Vector3(3.75f, 0.12f, 0.12f), p.Bamboo, false);
        for (int v = 0; v < 7; v++)
            Box(stall, "Valance " + (v + 1), new Vector3(-1.56f + v * 0.52f, 2.82f, -1.48f),
                new Vector3(0.48f, 0.20f, 0.05f), v % 2 == 0 ? p.AwningRed : p.AwningCream, false);

        for (int b = 0; b < 3; b++)
            Box(stall, "Hanging bag " + (b + 1), new Vector3(-1.15f + b * 1.15f, 2.40f, -1.25f), new Vector3(0.18f, 0.34f, 0.08f), p.PlasticBag, false);

        // Clear 2-line Thai wooden sign below valance
        Box(stall, "Sign board", new Vector3(0f, 2.32f, -1.42f), new Vector3(2.65f, 0.62f, 0.08f), p.Teak, false);
        Label(stall, "ร้านผักพี่บัว\nผักสด • บักหุ่ง", new Vector3(0f, 2.32f, -1.47f), 0.24f, p.SignLight, new Vector2(2.50f, 0.56f), 0f);

        // Grounded bamboo counter at world z = 1.80 (local z = -0.95) with top at EXACT y = 1.10!
        Box(stall, "Counter top plank", new Vector3(0f, 1.04f, -0.95f), new Vector3(3.48f, 0.12f, 0.94f), p.PlankLight, false);
        Box(stall, "Woven papaya tray", new Vector3(0f, 1.105f, -0.95f), new Vector3(2.45f, 0.03f, 0.62f), p.WovenMat, false);
        Box(stall, "Counter bamboo front", new Vector3(0f, 0.50f, -1.36f), new Vector3(3.40f, 1.00f, 0.10f), p.Bamboo, false);
        Box(stall, "Counter side L", new Vector3(-1.66f, 0.50f, -0.95f), new Vector3(0.10f, 1.00f, 0.86f), p.Teak, false);
        Box(stall, "Counter side R", new Vector3(1.66f, 0.50f, -0.95f), new Vector3(0.10f, 1.00f, 0.86f), p.Teak, false);

        // Vintage green dial scale grounded flush on counter top (y = 1.10)
        BuildDialScale(stall, new Vector3(1.42f, 1.10f, -0.95f), p);

        // Real 3D Pure Nature 2 Asian Vegetables arranged on grounded front low display shelf (y = 0.42)
        Box(stall, "Front low display bench", new Vector3(-0.25f, 0.21f, -1.68f), new Vector3(2.40f, 0.42f, 0.56f), p.PlankLight, false);
        PlaceAsianAtExactY(stall, "Plants/Cabbage_1.prefab", "Fresh Cabbage 1", new Vector3(-1.05f, 0.42f, 1.07f), 15f, 0.52f);
        PlaceAsianAtExactY(stall, "Plants/Cabbage_2.prefab", "Fresh Cabbage 2", new Vector3(-0.62f, 0.42f, 1.07f), 65f, 0.48f);
        PlaceAsianAtExactY(stall, "Plants/Pakchoi_1.prefab", "Fresh Pakchoi 1", new Vector3(-0.18f, 0.42f, 1.07f), 25f, 0.65f);
        PlaceAsianAtExactY(stall, "Plants/Pakchoi_pink_1.prefab", "Fresh Pakchoi Pink", new Vector3(0.25f, 0.42f, 1.07f), 80f, 0.65f);
        PlaceAsianAtExactY(stall, "Plants/Radish_1.prefab", "Fresh Radish", new Vector3(0.65f, 0.42f, 1.07f), 40f, 0.60f);

        // Real Pure Nature 2 bamboo bundle leaning neatly beside the left stall post
        PlaceAsian(stall, "Props/Bamboo_3.prefab", "Side Bamboo Trim", new Vector3(-2.15f, 0f, 2.2f), 12f, 0.55f, false, terrain);
    }

    private static void BuildMarketStall(Transform parent, string name, Vector3 pos, float yaw, string signText,
        Material stripeA, Material stripeB, Palette p, bool hasScale, bool hasFreshVeggies, bool hasJars)
    {
        var stall = Group(parent, name);
        stall.position = pos;
        stall.rotation = Quaternion.Euler(0f, yaw, 0f);

        foreach (float x in new[] { -1.65f, 1.65f })
        foreach (float z in new[] { -1.15f, 1.15f })
            Box(stall, "Stall post", new Vector3(x, 1.32f, z), new Vector3(0.14f, 2.64f, 0.14f), p.Teak, true);

        Box(stall, "Awning L", new Vector3(-0.88f, 3.00f, 0f), new Vector3(1.98f, 0.10f, 2.86f), stripeA, false, Quaternion.Euler(0f, 0f, 16f));
        Box(stall, "Awning R", new Vector3(0.88f, 3.00f, 0f), new Vector3(1.98f, 0.10f, 2.86f), stripeB, false, Quaternion.Euler(0f, 0f, -16f));
        Box(stall, "Cross beam", new Vector3(0f, 2.64f, -1.15f), new Vector3(3.45f, 0.12f, 0.12f), p.Bamboo, false);

        for (int v = 0; v < 6; v++)
            Box(stall, "Valance " + (v + 1), new Vector3(-1.35f + v * 0.54f, 2.74f, -1.32f),
                new Vector3(0.50f, 0.20f, 0.05f), v % 2 == 0 ? stripeA : stripeB, false);

        for (int b = 0; b < 3; b++)
            Box(stall, "Hanging bag " + (b + 1), new Vector3(-0.95f + b * 0.95f, 2.34f, -1.10f), new Vector3(0.18f, 0.34f, 0.08f), p.PlasticBag, false);

        Box(stall, "Sign board", new Vector3(0f, 2.28f, -1.25f), new Vector3(2.45f, 0.58f, 0.08f), p.Teak, false);
        Label(stall, signText, new Vector3(0f, 2.28f, -1.30f), 0.23f, p.SignLight, new Vector2(2.35f, 0.52f), 0f);

        const float counterTopY = 0.86f;
        Box(stall, "Stall counter", new Vector3(0f, 0.80f, -0.55f), new Vector3(3.10f, 0.12f, 0.92f), p.PlankLight, true);
        Box(stall, "Counter apron", new Vector3(0f, 0.40f, -0.95f), new Vector3(3.00f, 0.80f, 0.10f), p.Bamboo, true);

        if (hasScale)
        {
            BuildDialScale(stall, new Vector3(1.12f, counterTopY, -0.55f), p);
            // Rice sacks & clay jars grounded on counter top
            for (int r = 0; r < 3; r++)
                Box(stall, "Rice sack", new Vector3(-0.95f + r * 0.62f, counterTopY + 0.16f, -0.55f), new Vector3(0.46f, 0.32f, 0.44f), p.AwningCream, false);
        }

        if (hasFreshVeggies)
        {
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            PlaceAsianAtExactY(stall, "Plants/Cabbage_3.prefab", "Stall Cabbage", pos + rot * new Vector3(-0.95f, counterTopY, -0.55f), yaw, 0.52f);
            PlaceAsianAtExactY(stall, "Plants/Pakchoi_2.prefab", "Stall Pakchoi", pos + rot * new Vector3(-0.32f, counterTopY, -0.55f), yaw + 20f, 0.65f);
            PlaceAsianAtExactY(stall, "Plants/Pakchoi_pink_2.prefab", "Stall Pink Pakchoi", pos + rot * new Vector3(0.32f, counterTopY, -0.55f), yaw + 55f, 0.65f);
            PlaceAsianAtExactY(stall, "Plants/Radish_3.prefab", "Stall Radish", pos + rot * new Vector3(0.95f, counterTopY, -0.55f), yaw + 10f, 0.60f);
        }

        if (hasJars)
        {
            for (int j = 0; j < 3; j++)
            {
                var jar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                jar.name = "Coffee tin / jar";
                jar.transform.SetParent(stall, false);
                jar.transform.localPosition = new Vector3(-0.90f + j * 0.55f, counterTopY + 0.16f, -0.55f);
                jar.transform.localScale = new Vector3(0.24f, 0.16f, 0.24f);
                jar.GetComponent<Renderer>().sharedMaterial = j == 0 ? p.ZincRoof : p.GlassJar;
                RemoveCollider(jar);
            }
        }
    }

    private static void BuildPaSaengRestaurant(Transform parent, Vector3 pos, Palette p, Terrain terrain)
    {
        var rest = Group(parent, "ร้านอาหารป้าแสง (Pa Saeng's Stall)");
        rest.position = pos;

        foreach (float x in new[] { -2.2f, 2.2f })
        foreach (float z in new[] { -1.35f, 1.35f })
            Box(rest, "Post", new Vector3(x, 1.48f, z), new Vector3(0.16f, 2.96f, 0.16f), p.Teak, true);

        Box(rest, "Zinc roof", new Vector3(0f, 3.12f, 0f), new Vector3(5.1f, 0.12f, 3.5f), p.ZincRoof, false, Quaternion.Euler(10f, 0f, 0f));
        Box(rest, "Front awning trim", new Vector3(0f, 2.86f, -1.65f), new Vector3(5.1f, 0.22f, 0.08f), p.AwningRed, false);

        const float counterTopY = 1.15f;
        Box(rest, "Food counter top", new Vector3(0f, 1.09f, -0.20f), new Vector3(3.9f, 0.12f, 1.02f), p.PlankLight, true);
        Box(rest, "Counter front bamboo", new Vector3(0f, 0.54f, -0.66f), new Vector3(3.8f, 1.08f, 0.12f), p.Bamboo, true);

        // Mortar & pestle (ครกสาก) flush on counterTopY = 1.15
        var mortar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mortar.name = "Mortar (ครก)";
        mortar.transform.SetParent(rest, false);
        mortar.transform.localPosition = new Vector3(-0.85f, counterTopY + 0.18f, -0.20f);
        mortar.transform.localScale = new Vector3(0.36f, 0.18f, 0.36f);
        mortar.GetComponent<Renderer>().sharedMaterial = p.Pottery;
        RemoveCollider(mortar);

        var pestle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pestle.name = "Pestle (สาก)";
        pestle.transform.SetParent(rest, false);
        pestle.transform.localPosition = new Vector3(-0.80f, counterTopY + 0.36f, -0.20f);
        pestle.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        pestle.transform.localScale = new Vector3(0.08f, 0.24f, 0.08f);
        pestle.GetComponent<Renderer>().sharedMaterial = p.Teak;
        RemoveCollider(pestle);

        // Fresh vegetables & condiment jars on Pa Saeng's counter
        PlaceAsianAtExactY(rest, "Plants/Cabbage_1.prefab", "Cooking Cabbage", pos + new Vector3(-1.45f, counterTopY, -0.20f), 10f, 0.42f);
        for (int j = 0; j < 2; j++)
        {
            var jar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            jar.name = "Condiment jar";
            jar.transform.SetParent(rest, false);
            jar.transform.localPosition = new Vector3(1.15f + j * 0.35f, counterTopY + 0.14f, -0.20f);
            jar.transform.localScale = new Vector3(0.20f, 0.14f, 0.20f);
            jar.GetComponent<Renderer>().sharedMaterial = p.GlassJar;
            RemoveCollider(jar);
        }

        Box(rest, "Menu sign", new Vector3(0f, 2.48f, -1.40f), new Vector3(3.05f, 0.62f, 0.10f), p.Teak, false);
        Label(rest, "ร้านป้าแสง\nตำซั่ว • อาหารตามสั่ง", new Vector3(0f, 2.48f, -1.46f), 0.25f, p.SignLight, new Vector2(2.90f, 0.56f), 0f);

        for (int i = 0; i < 3; i++)
            Box(rest, "Hanging bag", new Vector3(-1.35f + i * 1.35f, 2.34f, -1.30f), new Vector3(0.18f, 0.34f, 0.08f), p.PlasticBag, false);

        BuildRusticDiningSet(parent, "Pa Saeng Dining Set", pos + new Vector3(0f, 0f, -3.5f), 0f, p);
        PlaceAsian(parent, "Plants/Cyrtomium_2.prefab", "Restaurant Fern", pos + new Vector3(2.8f, 0f, 1.0f), 30f, 1.1f, false, terrain);
    }

    private static void BuildOldWoodenGrocery(Transform parent, Vector3 pos, float yaw, Palette p)
    {
        var shop = Group(parent, "ร้านชำไม้เก่ายายคำ");
        shop.position = pos;
        shop.rotation = Quaternion.Euler(0f, yaw, 0f);

        Box(shop, "Shop deck", new Vector3(0f, 0.24f, 0f), new Vector3(5.2f, 0.48f, 4.0f), p.PlankLight, true);
        Box(shop, "Back wall", new Vector3(0f, 1.95f, -1.85f), new Vector3(5.0f, 3.0f, 0.16f), p.Teak, true);
        Box(shop, "Left wall", new Vector3(-2.42f, 1.95f, 0f), new Vector3(0.16f, 3.0f, 3.7f), p.PlankLight, true);
        Box(shop, "Right wall", new Vector3(2.42f, 1.95f, 0f), new Vector3(0.16f, 3.0f, 3.7f), p.PlankLight, true);
        Box(shop, "Front counter", new Vector3(0f, 0.98f, 1.25f), new Vector3(4.6f, 1.00f, 0.56f), p.Teak, true);
        Box(shop, "Gable L", new Vector3(-1.35f, 3.92f, 0f), new Vector3(3.0f, 0.14f, 4.5f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, 22f));
        Box(shop, "Gable R", new Vector3(1.35f, 3.92f, 0f), new Vector3(3.0f, 0.14f, 4.5f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, -22f));
        Box(shop, "Sign board", new Vector3(0f, 2.75f, 1.95f), new Vector3(3.15f, 0.62f, 0.10f), p.Teak, false);
        Label(shop, "ร้านชำยายคำ\nของชำ • ขนมโบราณ", new Vector3(0f, 2.75f, 2.01f), 0.24f, p.SignLight, new Vector2(2.95f, 0.54f), 180f);

        // Folding wooden accordion shutters (ประตูไม้บานเฟี้ยมเปิดกว้างแบบเชียงคาน)
        for (int panel = 0; panel < 3; panel++)
        {
            Box(shop, "Folding door L" + panel, new Vector3(-2.15f + panel * 0.22f, 1.85f, 1.88f + (panel % 2) * 0.08f),
                new Vector3(0.08f, 2.55f, 0.34f), p.Teak, false, Quaternion.Euler(0f, 22f, 0f));
            Box(shop, "Folding door R" + panel, new Vector3(2.15f - panel * 0.22f, 1.85f, 1.88f + (panel % 2) * 0.08f),
                new Vector3(0.08f, 2.55f, 0.34f), p.Teak, false, Quaternion.Euler(0f, -22f, 0f));
        }
        // Corrugated front porch awning (กันสาดสังกะสีหน้าร้านชำ) + porch columns
        Box(shop, "Porch zinc overhang", new Vector3(0f, 3.05f, 2.55f), new Vector3(5.4f, 0.08f, 1.55f), p.ZincRoof, false, Quaternion.Euler(14f, 0f, 0f));
        Box(shop, "Porch post L", new Vector3(-2.40f, 1.48f, 3.10f), new Vector3(0.14f, 2.96f, 0.14f), p.Teak, true);
        Box(shop, "Porch post R", new Vector3(2.40f, 1.48f, 3.10f), new Vector3(0.14f, 2.96f, 0.14f), p.Teak, true);

        // Vintage tin biscuit boxes (ขนมปี๊บสังกะสี) & glass candy jars (โหลลูกอม)
        Box(shop, "Tin biscuit box 1", new Vector3(-1.72f, 1.70f, 1.25f), new Vector3(0.32f, 0.42f, 0.30f), p.AwningRed, false);
        Box(shop, "Tin biscuit box 2", new Vector3(1.72f, 1.70f, 1.25f), new Vector3(0.32f, 0.42f, 0.30f), p.AwningGold, false);
        for (int j = 0; j < 4; j++)
        {
            var jar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            jar.name = "Candy jar";
            jar.transform.SetParent(shop, false);
            jar.transform.localPosition = new Vector3(-1.05f + j * 0.68f, 1.66f, 1.25f);
            jar.transform.localScale = new Vector3(0.24f, 0.18f, 0.24f);
            jar.GetComponent<Renderer>().sharedMaterial = p.GlassJar;
            RemoveCollider(jar);
        }
    }

    private static void BuildMarketBuntingAndLanterns(Transform parent, Palette p)
    {
        var decor = Group(parent, "Market Bunting & Lanterns");
        Vector3[] polePos =
        {
            new Vector3(-3.8f, 0f, 1.5f), new Vector3(3.8f, 0f, 1.5f),
            new Vector3(-3.8f, 0f, 12.5f), new Vector3(3.8f, 0f, 12.5f),
            new Vector3(-3.8f, 0f, 23.5f), new Vector3(3.8f, 0f, 23.5f),
            new Vector3(-14.5f, 0f, 29.0f), new Vector3(14.5f, 0f, 29.0f)
        };
        foreach (var pos in polePos)
        {
            Box(decor, "Lantern pole", pos + new Vector3(0f, 1.95f, 0f), new Vector3(0.12f, 3.9f, 0.12f), p.Teak, false);
            Box(decor, "Lantern arm", pos + new Vector3(pos.x < 0 ? 0.35f : -0.35f, 3.72f, 0f), new Vector3(0.75f, 0.08f, 0.08f), p.Bamboo, false);
            var lantern = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lantern.name = "Warm market lantern";
            lantern.transform.SetParent(decor, false);
            lantern.transform.position = pos + new Vector3(pos.x < 0 ? 0.65f : -0.65f, 3.45f, 0f);
            lantern.transform.localScale = new Vector3(0.30f, 0.36f, 0.30f);
            lantern.GetComponent<Renderer>().sharedMaterial = p.LanternGlow;
            RemoveCollider(lantern);
        }

        Material[] flagMats = { p.AwningRed, p.AwningGold, p.AwningBlue, p.AwningGreen, p.AwningOrange };
        foreach (float z in new[] { 12.5f, 23.5f })
        {
            Box(decor, "Bunting rope", new Vector3(0f, 3.78f, z), new Vector3(7.6f, 0.03f, 0.03f), p.Teak, false);
            for (int f = 0; f < 9; f++)
            {
                float fx = -3.2f + f * 0.8f;
                float sag = -0.18f * Mathf.Sin((f / 8f) * Mathf.PI);
                Box(decor, "Pennant " + (f + 1), new Vector3(fx, 3.60f + sag, z),
                    new Vector3(0.28f, 0.32f, 0.03f), flagMats[f % flagMats.Length], false, Quaternion.Euler(0f, 0f, 45f));
            }
        }
    }

    // -------------------------------------------------------------------------
    // 05. RIVERSIDE MARKET, BK/WATER RIVER, LOTUS, KARST HILLS & WATERFALL
    // -------------------------------------------------------------------------
    private static void BuildRiversideMarketAndRiverZone(Transform zone, Palette p, Terrain terrain)
    {
        // Real Pure Nature 2 BK/Water plane sitting cleanly inside our sculpted riverbed (y = -0.22)!
        var waterPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        waterPlane.name = "Asian Valley River (BK/Water)";
        waterPlane.transform.SetParent(zone, false);
        waterPlane.transform.position = new Vector3(0f, -0.22f, 51f);
        waterPlane.transform.localScale = new Vector3(22f, 1f, 3.8f); // 220m wide x 38m across!
        if (p.WaterValley != null)
            waterPlane.GetComponent<Renderer>().sharedMaterial = p.WaterValley;
        RemoveCollider(waterPlane);

        // Timber boardwalk along the sculpted riverbank (z = 29..33.2)
        for (int i = 0; i < 20; i++)
            Box(zone, "Boardwalk plank " + (i + 1), new Vector3(-19f + i * 2f, 0.05f, 31.1f),
                new Vector3(1.94f, 0.10f, 4.2f), p.PlankLight, false);

        Box(zone, "Boardwalk beam W", new Vector3(-11.5f, 0.16f, 33.1f), new Vector3(17f, 0.18f, 0.22f), p.Teak, false);
        Box(zone, "Boardwalk beam E", new Vector3(11.5f, 0.16f, 33.1f), new Vector3(17f, 0.18f, 0.22f), p.Teak, false);

        // Central wooden pier extending out over the real river water (walkable collider for MarketPlayValidation!)
        for (int i = 0; i < 4; i++)
            Box(zone, "Pier plank " + (i + 1), new Vector3(0f, 0.06f, 34.0f + i * 1.4f),
                new Vector3(4.3f, 0.12f, 1.34f), p.PlankLight, false);
        var pierWalk = Box(zone, "Pier walk surface", new Vector3(0f, 0.02f, 36.2f), new Vector3(4.4f, 0.10f, 6.8f), p.Teak, true);
        pierWalk.GetComponent<Renderer>().enabled = false;
        foreach (float x in new[] { -2.18f, 2.18f })
        foreach (float z in new[] { 34.4f, 36.6f, 38.6f })
            Box(zone, "Pier piling", new Vector3(x, -0.35f, z), new Vector3(0.20f, 2.75f, 0.20f), p.Teak, false);
        Box(zone, "Pier rail L", new Vector3(-2.18f, 0.92f, 36.5f), new Vector3(0.10f, 0.10f, 4.4f), p.Bamboo, false);
        Box(zone, "Pier rail R", new Vector3(2.18f, 0.92f, 36.5f), new Vector3(0.10f, 0.10f, 4.4f), p.Bamboo, false);

        // Riverside market stalls, umbrellas & authentic Sala Rim Nam (ศาลาริมน้ำ — Chapter 2 social landmark!)
        BuildSalaRimNam(zone, "ศาลาริมน้ำบ้านบัว", new Vector3(-17.5f, 0f, 29.8f), p);
        BuildMarketStall(zone, "แผงปลาแม่น้ำริมน้ำ", new Vector3(-9.5f, 0f, 27.5f), 180f,
            "ปลาแม่น้ำสด", p.AwningRed, p.AwningCream, p, false, false, false);
        BuildMarketStall(zone, "แผงผักผลไม้ริมน้ำ", new Vector3(9.5f, 0f, 27.5f), 180f,
            "ผักผลไม้พื้นบ้าน", p.AwningGreen, p.AwningCream, p, true, true, false);
        BuildMarketUmbrella(zone, "Umbrella W", new Vector3(-5.5f, 0f, 28.5f), p.AwningBlue, p);
        BuildMarketUmbrella(zone, "Umbrella E", new Vector3(5.5f, 0f, 28.5f), p.AwningOrange, p);

        // Floating longtail boats & real Pure Nature 2 Bamboo Rafts on water surface (y = -0.22)
        BuildLongtailBoat(zone, "Longtail boat 1", new Vector3(-11.5f, -0.14f, 40.5f), 14f, p);
        BuildLongtailBoat(zone, "Longtail boat 2", new Vector3(13.5f, -0.14f, 43.0f), -18f, p);
        PlaceAsianAtExactY(zone, "Props/Bamboo_raft.prefab", "River Bamboo Raft 1", new Vector3(6.2f, -0.24f, 38.2f), 22f, 0.95f);
        PlaceAsianAtExactY(zone, "Props/Bamboo_raftbent.prefab", "River Bamboo Raft 2", new Vector3(-6.8f, -0.24f, 43.5f), -35f, 0.90f);

        // Floating Lotus patches (กอบัวริมน้ำ) near the river shallows!
        Vector3[] lotusSpots =
        {
            new Vector3(-16f, -0.20f, 36.5f), new Vector3(-14.2f, -0.20f, 37.8f),
            new Vector3(-4.5f, -0.20f, 35.8f), new Vector3(4.8f, -0.20f, 35.2f),
            new Vector3(15.5f, -0.20f, 36.8f), new Vector3(17.2f, -0.20f, 38.0f)
        };
        for (int i = 0; i < lotusSpots.Length; i++)
            PlaceAsianAtExactY(zone, "Plants/Lotus_" + ((i % 6) + 1) + ".prefab", "River Lotus " + (i + 1), lotusSpots[i], i * 53f, 1.35f);

        // Natural Asian Valley river boulders (generates realistic white foam in BK/Water!)
        Vector3[] riverRocks =
        {
            new Vector3(-22f, 0f, 34.5f), new Vector3(-18.5f, 0f, 35.2f), new Vector3(19.5f, 0f, 34.8f),
            new Vector3(23f, 0f, 35.5f), new Vector3(-28f, 0f, 37.5f), new Vector3(28f, 0f, 37.0f)
        };
        for (int i = 0; i < riverRocks.Length; i++)
            PlaceAsian(zone, "Rocks/Rock_" + (i % 6) + ".prefab", "Riverbank Rock " + (i + 1), riverRocks[i], i * 62f, 0.55f + (i % 2) * 0.25f, false, terrain);

        // Iconic Pure Nature 2 Asian Karst Hills embedded deep underground (y = -10) so ZERO daylight gap under cliffs,
        // and framed far enough back so the gorgeous Asian Valley sky & volumetric clouds shine above the peaks!
        PlaceAsianAtExactY(zone, "Hills/AsianHill_0.prefab", "Asian Karst Hill W", new Vector3(-62f, -10f, 112f), 18f, 0.72f);
        PlaceAsianAtExactY(zone, "Hills/AsianHill_2.prefab", "Asian Karst Hill C", new Vector3(8f, -11f, 118f), -22f, 0.68f);
        PlaceAsianAtExactY(zone, "Hills/AsianHill_4.prefab", "Asian Karst Hill E", new Vector3(68f, -10f, 110f), 32f, 0.75f);
        PlaceAsianAtExactY(zone, "Hills/AsianHill_1.prefab", "Side Valley Hill W", new Vector3(-92f, -10f, 28f), 60f, 0.65f);
        PlaceAsianAtExactY(zone, "Hills/AsianHill_3.prefab", "Side Valley Hill E", new Vector3(92f, -10f, 30f), -50f, 0.65f);

        // Lush layered far-shore Osmanthus, Bamboo & BigBush treeline right along the opposite riverbank
        for (int t = -7; t <= 7; t++)
        {
            float fx = t * 9.5f;
            float fz = 67.5f + (Mathf.Abs(t) % 3) * 2.8f;
            string prefab = (Mathf.Abs(t) % 3 == 0) ? ("Trees/Osmanthus" + ((Mathf.Abs(t) % 7) + 1) + ".prefab")
                          : (Mathf.Abs(t) % 3 == 1) ? ("Trees/Bamboo" + ((Mathf.Abs(t) % 11) + 1) + ".prefab")
                          : "Trees/Osmanthus1_yellow.prefab";
            PlaceAsian(zone, prefab, "Far Shore Tree " + (t + 8), new Vector3(fx, 0f, fz), t * 47f, 1.10f + (Mathf.Abs(t) % 2) * 0.25f, false, terrain);
            PlaceAsian(zone, "Trees/BigBush" + ((Mathf.Abs(t) % 2) + 1) + ".prefab", "Far Shore Bush " + (t + 8),
                new Vector3(fx + 3.8f, 0f, 66.2f), t * 31f, 1.25f, false, terrain);
        }
    }

    // -------------------------------------------------------------------------
    // 06. VILLAGER STILT HOUSES ZONE
    // -------------------------------------------------------------------------
    private static void BuildVillagerHousesZone(Transform zone, Palette p, Terrain terrain)
    {
        BuildThaiStiltHouse(zone, "Villager House SW", new Vector3(-19.5f, 0f, -17f), 90f, p.ZincRoof, p.Teak, p.PlankLight, p);
        BuildThaiStiltHouse(zone, "Villager House SE", new Vector3(17.5f, 0f, -16f), -90f, p.ClayRoof, p.Teak, p.Bamboo, p);
        BuildThaiStiltHouse(zone, "Villager House S1", new Vector3(-14f, 0f, -28f), 0f, p.ZincRoof, p.Teak, p.PlankLight, p);
        BuildThaiStiltHouse(zone, "Villager House S2", new Vector3(14f, 0f, -28f), 0f, p.ClayRoof, p.Teak, p.PlankLight, p);
        BuildThaiStiltHouse(zone, "Villager House NW", new Vector3(-22.5f, 0f, 11f), 90f, p.ZincRoof, p.Teak, p.Bamboo, p);
        BuildThaiStiltHouse(zone, "Villager House NE", new Vector3(22.5f, 0f, 11f), -90f, p.ClayRoof, p.Teak, p.PlankLight, p);

        // Bamboo yard fences framing villager homes
        PlaceAsian(zone, "Props/Bamboo_barrier_2.prefab", "Yard Fence SE", new Vector3(12.2f, 0f, -14f), 0f, 1.0f, true, terrain);
        PlaceAsian(zone, "Props/Bamboo_barrier_3.prefab", "Yard Fence SW", new Vector3(-13.8f, 0f, -14f), 0f, 1.0f, true, terrain);
    }

    // -------------------------------------------------------------------------
    // 07. COUNTRYSIDE NATURE, BAMBOO GROVES & TERRACED RICE PADDIES
    // -------------------------------------------------------------------------
    private static void BuildCountrysideNatureAndPaddiesZone(Transform zone, Palette p, Terrain terrain)
    {
        // Sculpted terraced rice paddies + iconic Isan Thiang Na (เถียงนา) rice-field huts + bamboo footbridges!
        BuildRicePaddyBasin(zone, "West Rice Paddy 1", new Vector3(-35.5f, 0f, -13.5f), 20.5f, 12.5f, p, terrain);
        BuildRicePaddyBasin(zone, "West Rice Paddy 2", new Vector3(-35.5f, 0f, 4.5f), 20.5f, 12.5f, p, terrain);
        BuildRicePaddyBasin(zone, "East Rice Paddy 1", new Vector3(35.5f, 0f, -13.5f), 20.5f, 12.5f, p, terrain);
        BuildRicePaddyBasin(zone, "East Rice Paddy 2", new Vector3(35.5f, 0f, 4.5f), 20.5f, 12.5f, p, terrain);

        BuildThiangNaHut(zone, "เถียงนาฝั่งตะวันตก", new Vector3(-35.5f, 0.16f, -4.5f), 90f, p);
        BuildThiangNaHut(zone, "เถียงนาฝั่งตะวันออก", new Vector3(35.5f, 0.16f, -4.5f), -90f, p);
        PlaceAsian(zone, "Props/Bamboo_pass.prefab", "Paddy Bamboo Bridge W", new Vector3(-24.2f, 0f, -4.5f), 90f, 0.95f, false, terrain);
        PlaceAsian(zone, "Props/Bamboo_pass.prefab", "Paddy Bamboo Bridge E", new Vector3(24.2f, 0f, -4.5f), 90f, 0.95f, false, terrain);

        // Lush wind-swaying Asian Osmanthus shade trees throughout the village
        Vector3[] treeSpots =
        {
            new Vector3(13.5f, 0f, -10.5f), new Vector3(-18.5f, 0f, 3.0f), new Vector3(19.5f, 0f, 2.5f),
            new Vector3(-20.5f, 0f, 23.0f), new Vector3(20.5f, 0f, 23.0f), new Vector3(-11.5f, 0f, -33.5f),
            new Vector3(11.5f, 0f, -33.5f), new Vector3(-27.0f, 0f, 21.5f), new Vector3(27.0f, 0f, 21.5f),
            new Vector3(-25.0f, 0f, -26.0f), new Vector3(25.0f, 0f, -26.0f), new Vector3(8.5f, 0f, -16.0f)
        };
        for (int i = 0; i < treeSpots.Length; i++)
        {
            string treePrefab = (i % 5 == 0) ? "Trees/Osmanthus1_yellow.prefab" : ("Trees/Osmanthus" + ((i % 7) + 1) + ".prefab");
            PlaceAsian(zone, treePrefab, "Asian Tree " + (i + 1), treeSpots[i], i * 57f, 0.85f + (i % 3) * 0.12f, false, terrain);
            AddCylinderCollider(zone, "Tree Col " + (i + 1), treeSpots[i] + Vector3.up, 0.45f, 2.2f);
        }

        // Authentic Asian Bamboo groves along paddies, village perimeter & riverbank
        Vector3[] bambooSpots =
        {
            new Vector3(-44, 0, -28), new Vector3(-26, 0, -35), new Vector3(26, 0, -35), new Vector3(44, 0, -28),
            new Vector3(-47, 0, -4), new Vector3(47, 0, -4), new Vector3(-44, 0, 20), new Vector3(44, 0, 20),
            new Vector3(-25, 0, 29), new Vector3(25, 0, 29), new Vector3(-34, 0, 31), new Vector3(34, 0, 31),
            new Vector3(-18, 0, 16), new Vector3(19, 0, 16)
        };
        for (int i = 0; i < bambooSpots.Length; i++)
            PlaceAsian(zone, "Trees/Bamboo" + ((i % 11) + 1) + ".prefab", "Bamboo Grove " + (i + 1), bambooSpots[i], i * 43f, 0.92f + (i % 3) * 0.12f, false, terrain);

        // Lush bushes, ferns, wildflowers & grass tufts along roadsides and yards (100% Pure Nature 2!)
        Vector3[] bushSpots =
        {
            new Vector3(-11.5f, 0f, -3.5f), new Vector3(-4.5f, 0f, -11.5f), new Vector3(9.0f, 0f, -8.5f),
            new Vector3(15.5f, 0f, -5.5f), new Vector3(-17.5f, 0f, 8.5f), new Vector3(18.5f, 0f, 10.5f),
            new Vector3(-18.5f, 0f, 27.5f), new Vector3(18.5f, 0f, 27.5f), new Vector3(-15.5f, 0f, 21.5f),
            new Vector3(15.5f, 0f, 21.5f)
        };
        for (int i = 0; i < bushSpots.Length; i++)
            PlaceAsian(zone, "Trees/Bush" + ((i % 3) + 1) + ".prefab", "Asian Bush " + (i + 1), bushSpots[i], i * 40f, 0.85f + (i % 2) * 0.2f, false, terrain);

        Vector3[] detailSpots =
        {
            new Vector3(-3.3f, 0f, -1.0f), new Vector3(3.5f, 0f, -1.5f), new Vector3(-3.6f, 0f, -11f),
            new Vector3(3.6f, 0f, -11f), new Vector3(-9.5f, 0f, 6.0f), new Vector3(8.5f, 0f, 4.0f),
            new Vector3(-15.5f, 0f, 18.5f), new Vector3(15.5f, 0f, 19.5f), new Vector3(-21f, 0f, 28f),
            new Vector3(21f, 0f, 28f), new Vector3(-5.5f, 0f, -17f), new Vector3(5.5f, 0f, -17f)
        };
        for (int i = 0; i < detailSpots.Length; i++)
        {
            PlaceAsian(zone, "Plants/Grass_" + ((i % 5) + 1) + ".prefab", "Grass Tuft " + (i + 1), detailSpots[i], i * 65f, 1.1f, false, terrain);
            string flower = (i % 3 == 0) ? "Plants/Astilb_2.prefab" : (i % 3 == 1 ? "Plants/Cardinal_2.prefab" : "Plants/Jenny_1.prefab");
            PlaceAsian(zone, flower, "Wildflower " + (i + 1), detailSpots[i] + new Vector3(0.5f, 0f, 0.35f), i * 35f, 1.0f, false, terrain);
        }
    }

    private static void BuildRicePaddyBasin(Transform parent, string name, Vector3 center, float width, float length, Palette p, Terrain terrain)
    {
        var paddy = Group(parent, name);
        paddy.position = center;

        // Real BK/Water WaterRicefield surface sitting inside sculpted paddy depression (y = -0.09)
        var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "Ricefield Water (BK/Water)";
        water.transform.SetParent(paddy, false);
        water.transform.localPosition = new Vector3(0f, -0.09f, 0f);
        water.transform.localScale = new Vector3(width / 10f, 1f, length / 10f);
        if (p.WaterRicefield != null)
            water.GetComponent<Renderer>().sharedMaterial = p.WaterRicefield;
        RemoveCollider(water);

        // Dense, lush wind-swaying rice rows filling the flooded paddy field
        for (int ix = -4; ix <= 4; ix++)
        for (int iz = -2; iz <= 2; iz++)
        {
            Vector3 worldPos = center + new Vector3(ix * 2.15f, 0f, iz * 2.2f);
            int idx = Mathf.Abs(ix * 3 + iz * 5) % 4;
            string prefab = idx == 0 ? "Plants/RiceRow_1.prefab"
                          : idx == 1 ? "Plants/RiceGrown_1.prefab"
                          : idx == 2 ? "Plants/Rice_green_1.prefab"
                          : "Plants/RiceRow_2.prefab";
            PlaceAsianAtExactY(paddy, prefab, "Rice Row", new Vector3(worldPos.x, -0.18f, worldPos.z), (ix * 11 + iz * 17) % 20, 1.35f);
        }
    }

    // -------------------------------------------------------------------------
    // HANDCRAFTED THAI RURAL ARCHITECTURE HELPERS
    // -------------------------------------------------------------------------
    private static void BuildThaiStiltHouse(Transform parent, string name, Vector3 pos, float yaw,
        Material roofMat, Material frameMat, Material wallMat, Palette p)
    {
        var house = Group(parent, name);
        house.position = pos;
        house.rotation = Quaternion.Euler(0f, yaw, 0f);

        // Concrete plinth footings (ตอม่อปูน) + heavy timber stilts
        foreach (float x in new[] { -2.6f, 0f, 2.6f })
        foreach (float z in new[] { -2.2f, 0.4f, 2.6f })
        {
            Box(house, "Plinth", new Vector3(x, 0.10f, z), new Vector3(0.36f, 0.20f, 0.36f), p.ZincRoof, false);
            Box(house, "Stilt", new Vector3(x, 0.72f, z), new Vector3(0.22f, 1.24f, 0.22f), frameMat, false);
        }

        // Traditional shaded under-stilt bamboo day-bed (แคร่ไม้ไผ่ใต้ถุนบ้าน)
        Box(house, "Under-stilt daybed", new Vector3(-1.15f, 0.48f, 0.9f), new Vector3(1.85f, 0.10f, 1.15f), p.Bamboo, false);
        foreach (float dx in new[] { -1.95f, -0.35f })
        foreach (float dz in new[] { 0.42f, 1.38f })
            Box(house, "Daybed leg", new Vector3(dx, 0.24f, dz), new Vector3(0.10f, 0.48f, 0.10f), frameMat, false);

        Box(house, "House floor", new Vector3(0f, 1.32f, -0.4f), new Vector3(5.6f, 0.16f, 4.2f), wallMat, false);
        Box(house, "Veranda deck", new Vector3(0f, 1.28f, 2.25f), new Vector3(5.6f, 0.14f, 1.5f), frameMat, false);
        Box(house, "Veranda rail L", new Vector3(-1.8f, 1.78f, 2.92f), new Vector3(1.9f, 0.08f, 0.08f), frameMat, false);
        Box(house, "Veranda rail R", new Vector3(1.8f, 1.78f, 2.92f), new Vector3(1.9f, 0.08f, 0.08f), frameMat, false);
        foreach (float x in new[] { -2.7f, -2.1f, -1.5f, -0.9f, 0.9f, 1.5f, 2.1f, 2.7f })
            Box(house, "Rail baluster", new Vector3(x, 1.56f, 2.92f), new Vector3(0.08f, 0.56f, 0.08f), frameMat, false);

        for (int s = 0; s < 5; s++)
            Box(house, "Stair step " + (s + 1), new Vector3(0f, 0.20f + s * 0.24f, 3.85f - s * 0.22f),
                new Vector3(1.5f, 0.10f, 0.28f), wallMat, false);
        // Stair handrails (ราวบันไดไม้)
        foreach (float sx in new[] { -0.78f, 0.78f })
            Box(house, "Stair rail", new Vector3(sx, 1.15f, 3.45f), new Vector3(0.08f, 0.08f, 1.55f), frameMat, false, Quaternion.Euler(42f, 0f, 0f));

        Box(house, "Back wall", new Vector3(0f, 2.55f, -2.42f), new Vector3(5.4f, 2.4f, 0.14f), wallMat, false);
        Box(house, "Left wall", new Vector3(-2.72f, 2.55f, -0.4f), new Vector3(0.14f, 2.4f, 4.0f), wallMat, false);
        Box(house, "Right wall", new Vector3(2.72f, 2.55f, -0.4f), new Vector3(0.14f, 2.4f, 4.0f), wallMat, false);
        Box(house, "Front wall L", new Vector3(-1.7f, 2.55f, 1.55f), new Vector3(2.0f, 2.4f, 0.14f), wallMat, false);
        Box(house, "Front wall R", new Vector3(1.7f, 2.55f, 1.55f), new Vector3(2.0f, 2.4f, 0.14f), wallMat, false);
        Box(house, "Door header", new Vector3(0f, 3.35f, 1.55f), new Vector3(1.4f, 0.8f, 0.14f), wallMat, false);
        Box(house, "Open door", new Vector3(-0.68f, 2.25f, 1.95f), new Vector3(0.08f, 1.85f, 0.85f), frameMat, false);
        // Propped-open Thai louvered shutters (หน้าต่างไม้เปิดค้ำ)
        foreach (float wx in new[] { -1.75f, 1.75f })
        {
            Box(house, "Window frame", new Vector3(wx, 2.55f, 1.63f), new Vector3(0.86f, 0.96f, 0.06f), p.MetalDark, false);
            Box(house, "Propped shutter", new Vector3(wx, 2.88f, 1.96f), new Vector3(0.84f, 0.06f, 0.72f), frameMat, false, Quaternion.Euler(28f, 0f, 0f));
        }

        Box(house, "Roof L", new Vector3(-1.55f, 4.35f, 0.1f), new Vector3(3.6f, 0.14f, 6.2f), roofMat, false, Quaternion.Euler(0f, 0f, 24f));
        Box(house, "Roof R", new Vector3(1.55f, 4.35f, 0.1f), new Vector3(3.6f, 0.14f, 6.2f), roofMat, false, Quaternion.Euler(0f, 0f, -24f));
        Box(house, "Gable infill F", new Vector3(0f, 4.08f, 1.55f), new Vector3(3.2f, 0.85f, 0.12f), frameMat, false);
        Box(house, "Gable infill B", new Vector3(0f, 4.08f, -2.42f), new Vector3(3.2f, 0.85f, 0.12f), frameMat, false);
        // Decorative Thai gable finials (กาแล/ปั้นลมเล็ก)
        Box(house, "Finial L", new Vector3(-0.14f, 5.22f, 3.16f), new Vector3(0.08f, 0.42f, 0.08f), frameMat, false, Quaternion.Euler(0f, 0f, -26f));
        Box(house, "Finial R", new Vector3(0.14f, 5.22f, 3.16f), new Vector3(0.08f, 0.42f, 0.08f), frameMat, false, Quaternion.Euler(0f, 0f, 26f));
        Box(house, "Veranda eaves", new Vector3(0f, 3.45f, 2.45f), new Vector3(5.9f, 0.10f, 1.9f), roofMat, false, Quaternion.Euler(14f, 0f, 0f));
        Box(house, "Ridge beam", new Vector3(0f, 5.05f, 0.1f), new Vector3(0.18f, 0.18f, 6.3f), frameMat, false);

        var jar = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        jar.name = "Water jar";
        jar.transform.SetParent(house, false);
        jar.transform.localPosition = new Vector3(2.15f, 0.38f, 3.45f);
        jar.transform.localScale = new Vector3(0.65f, 0.76f, 0.65f);
        jar.GetComponent<Renderer>().sharedMaterial = p.Pottery;
        RemoveCollider(jar);

        var col = Box(house, "House collider", new Vector3(0f, 1.8f, 0.1f), new Vector3(5.7f, 3.6f, 5.6f), frameMat, true);
        col.GetComponent<Renderer>().enabled = false;
    }

    private static void BuildSpiritHouse(Transform parent, string name, Vector3 pos, Palette p)
    {
        var sh = Group(parent, name);
        sh.position = pos;
        Box(sh, "Pedestal base", new Vector3(0f, 0.08f, 0f), new Vector3(0.65f, 0.16f, 0.65f), p.Teak, false);
        Box(sh, "Pillar", new Vector3(0f, 0.75f, 0f), new Vector3(0.18f, 1.25f, 0.18f), p.PlankLight, true);
        Box(sh, "Shrine platform", new Vector3(0f, 1.40f, 0f), new Vector3(0.72f, 0.08f, 0.68f), p.Teak, false);
        Box(sh, "Shrine body", new Vector3(0f, 1.66f, 0f), new Vector3(0.46f, 0.44f, 0.44f), p.AwningCream, false);
        Box(sh, "Shrine roof L", new Vector3(-0.16f, 1.98f, 0f), new Vector3(0.42f, 0.06f, 0.58f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, 32f));
        Box(sh, "Shrine roof R", new Vector3(0.16f, 1.98f, 0f), new Vector3(0.42f, 0.06f, 0.58f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, -32f));
    }

    private static void BuildPickupTruck(Transform parent, string name, Vector3 pos, float yaw, Palette p)
    {
        var truck = Group(parent, name);
        truck.position = pos;
        truck.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box(truck, "Truck bed", new Vector3(0f, 0.72f, -0.7f), new Vector3(1.75f, 0.65f, 2.2f), p.TruckBody, true);
        Box(truck, "Truck cab", new Vector3(0f, 1.06f, 1.05f), new Vector3(1.72f, 1.18f, 1.45f), p.TruckBody, true);
        Box(truck, "Windshield", new Vector3(0f, 1.26f, 1.76f), new Vector3(1.48f, 0.54f, 0.08f), p.TruckGlass, false, Quaternion.Euler(-12f, 0f, 0f));
        Box(truck, "Front grill", new Vector3(0f, 0.74f, 1.80f), new Vector3(1.18f, 0.28f, 0.06f), p.MetalDark, false);
        Box(truck, "Front bumper", new Vector3(0f, 0.44f, 1.84f), new Vector3(1.82f, 0.18f, 0.16f), p.ZincRoof, false);
        Box(truck, "Rear bumper", new Vector3(0f, 0.44f, -1.84f), new Vector3(1.82f, 0.16f, 0.14f), p.ZincRoof, false);
        // Headlights & taillights + wooden bed cargo rails + bamboo luggage crate
        foreach (float lx in new[] { -0.66f, 0.66f })
        {
            Box(truck, "Headlight", new Vector3(lx, 0.76f, 1.80f), new Vector3(0.24f, 0.16f, 0.05f), p.LanternGlow, false);
            Box(truck, "Taillight", new Vector3(lx, 0.78f, -1.81f), new Vector3(0.20f, 0.22f, 0.05f), p.AwningRed, false);
            Box(truck, "Bed rail", new Vector3(lx * 1.26f, 1.15f, -0.7f), new Vector3(0.06f, 0.22f, 2.05f), p.Teak, false);
        }
        Box(truck, "Luggage box", new Vector3(0f, 1.16f, -0.55f), new Vector3(1.05f, 0.42f, 0.75f), p.Bamboo, false);
        foreach (float x in new[] { -0.85f, 0.85f })
        foreach (float z in new[] { -1.35f, 1.25f })
        {
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "Wheel";
            wheel.transform.SetParent(truck, false);
            wheel.transform.localPosition = new Vector3(x, 0.36f, z);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = new Vector3(0.72f, 0.14f, 0.72f);
            wheel.GetComponent<Renderer>().sharedMaterial = p.TruckTire;
            RemoveCollider(wheel);
        }
    }

    private static void BuildRusticBench(Transform parent, string name, Vector3 pos, float yaw, Palette p)
    {
        var bench = Group(parent, name);
        bench.position = pos;
        bench.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box(bench, "Seat plank", new Vector3(0f, 0.46f, 0f), new Vector3(2.2f, 0.10f, 0.56f), p.PlankLight, true);
        Box(bench, "Leg L", new Vector3(-0.82f, 0.22f, 0f), new Vector3(0.16f, 0.44f, 0.48f), p.Teak, false);
        Box(bench, "Leg R", new Vector3(0.82f, 0.22f, 0f), new Vector3(0.16f, 0.44f, 0.48f), p.Teak, false);
    }

    private static void BuildRusticDiningSet(Transform parent, string name, Vector3 pos, float yaw, Palette p)
    {
        var set = Group(parent, name);
        set.position = pos;
        set.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box(set, "Table top", new Vector3(0f, 0.74f, 0f), new Vector3(1.45f, 0.08f, 0.88f), p.PlankLight, true);
        foreach (float x in new[] { -0.58f, 0.58f })
        foreach (float z in new[] { -0.32f, 0.32f })
            Box(set, "Table leg", new Vector3(x, 0.36f, z), new Vector3(0.10f, 0.72f, 0.10f), p.Teak, false);
        foreach (float z in new[] { -0.78f, 0.78f })
        {
            Box(set, "Stool seat", new Vector3(0f, 0.44f, z), new Vector3(1.15f, 0.07f, 0.34f), p.Bamboo, false);
            Box(set, "Stool leg L", new Vector3(-0.42f, 0.21f, z), new Vector3(0.09f, 0.42f, 0.28f), p.Teak, false);
            Box(set, "Stool leg R", new Vector3(0.42f, 0.21f, z), new Vector3(0.09f, 0.42f, 0.28f), p.Teak, false);
        }
    }

    private static void BuildDialScale(Transform parent, Vector3 baseLocalPos, Palette p)
    {
        var scale = Group(parent, "Vintage dial scale");
        scale.localPosition = baseLocalPos;
        Box(scale, "Scale body", new Vector3(0f, 0.13f, 0f), new Vector3(0.28f, 0.26f, 0.26f), p.AwningGreen, false);
        Box(scale, "Scale dial face", new Vector3(0f, 0.14f, -0.135f), new Vector3(0.20f, 0.20f, 0.02f), p.AwningCream, false);
        Box(scale, "Scale stem", new Vector3(0f, 0.28f, 0f), new Vector3(0.06f, 0.06f, 0.06f), p.MetalDark, false);
        Box(scale, "Scale pan", new Vector3(0f, 0.32f, 0f), new Vector3(0.36f, 0.04f, 0.34f), p.ZincRoof, false);
    }

    private static void BuildMarketUmbrella(Transform parent, string name, Vector3 pos, Material fabric, Palette p)
    {
        var umb = Group(parent, name);
        umb.position = pos;
        Box(umb, "Pole", new Vector3(0f, 1.28f, 0f), new Vector3(0.08f, 2.56f, 0.08f), p.Bamboo, false);
        var canopy = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        canopy.name = "Canopy";
        canopy.transform.SetParent(umb, false);
        canopy.transform.localPosition = new Vector3(0f, 2.50f, 0f);
        canopy.transform.localScale = new Vector3(2.45f, 0.14f, 2.45f);
        canopy.GetComponent<Renderer>().sharedMaterial = fabric;
        RemoveCollider(canopy);
    }

    private static void BuildLongtailBoat(Transform parent, string name, Vector3 pos, float yaw, Palette p)
    {
        var boat = Group(parent, name);
        boat.position = pos;
        boat.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box(boat, "Hull", Vector3.zero, new Vector3(4.9f, 0.44f, 1.18f), p.Teak, false);
        Box(boat, "Raised Thai Bow", new Vector3(2.58f, 0.28f, 0f), new Vector3(1.05f, 0.28f, 0.66f), p.PlankLight, false, Quaternion.Euler(0f, 0f, 24f));
        // Iconic 3-color Thai auspicious bow ribbons (ผ้าผูกหัวเรือสามสี)
        Box(boat, "Ribbon Red", new Vector3(2.96f, 0.52f, -0.14f), new Vector3(0.08f, 0.38f, 0.08f), p.AwningRed, false, Quaternion.Euler(0f, 0f, -15f));
        Box(boat, "Ribbon Gold", new Vector3(2.98f, 0.54f, 0f), new Vector3(0.08f, 0.40f, 0.08f), p.AwningGold, false, Quaternion.Euler(0f, 0f, -12f));
        Box(boat, "Ribbon Blue", new Vector3(2.96f, 0.52f, 0.14f), new Vector3(0.08f, 0.38f, 0.08f), p.AwningBlue, false, Quaternion.Euler(0f, 0f, -18f));
        // Longtail engine & angled propeller shaft at stern
        Box(boat, "Engine block", new Vector3(-2.15f, 0.36f, 0f), new Vector3(0.55f, 0.34f, 0.42f), p.MetalDark, false);
        Box(boat, "Longtail shaft", new Vector3(-3.05f, 0.16f, 0f), new Vector3(1.65f, 0.06f, 0.06f), p.ZincRoof, false, Quaternion.Euler(0f, 0f, 14f));
        Box(boat, "Canopy", new Vector3(-0.15f, 1.22f, 0f), new Vector3(2.25f, 0.10f, 1.48f), p.AwningCream, false);
        Box(boat, "Canopy trim", new Vector3(-0.15f, 1.26f, 0f), new Vector3(2.28f, 0.04f, 0.45f), p.AwningRed, false);
        foreach (float x in new[] { -1.0f, 0.65f })
        foreach (float z in new[] { -0.58f, 0.58f })
            Box(boat, "Support", new Vector3(x, 0.64f, z), new Vector3(0.08f, 1.08f, 0.08f), p.Bamboo, false);
    }

    private static void BuildThaiMarketArchway(Transform parent, string name, Vector3 pos, string title, Palette p)
    {
        var arch = Group(parent, name);
        arch.position = pos;
        foreach (float x in new[] { -2.65f, 2.65f })
        {
            Box(arch, "Gate plinth", new Vector3(x, 0.18f, 0f), new Vector3(0.42f, 0.36f, 0.42f), p.ZincRoof, true);
            Box(arch, "Gate post", new Vector3(x, 1.85f, 0f), new Vector3(0.22f, 3.60f, 0.22f), p.Teak, true);
            var lantern = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lantern.name = "Gate lantern";
            lantern.transform.SetParent(arch, false);
            lantern.transform.localPosition = new Vector3(x * 0.85f, 3.25f, -0.35f);
            lantern.transform.localScale = new Vector3(0.32f, 0.38f, 0.32f);
            lantern.GetComponent<Renderer>().sharedMaterial = p.LanternGlow;
            RemoveCollider(lantern);
        }
        Box(arch, "Cross lintel", new Vector3(0f, 3.55f, 0f), new Vector3(5.9f, 0.20f, 0.24f), p.Teak, false);
        Box(arch, "Arch roof F", new Vector3(0f, 4.10f, -0.45f), new Vector3(6.4f, 0.12f, 1.25f), p.ClayRoof, false, Quaternion.Euler(26f, 0f, 0f));
        Box(arch, "Arch roof B", new Vector3(0f, 4.10f, 0.45f), new Vector3(6.4f, 0.12f, 1.25f), p.ClayRoof, false, Quaternion.Euler(-26f, 0f, 0f));
        Box(arch, "Arch ridge", new Vector3(0f, 4.40f, 0f), new Vector3(6.5f, 0.16f, 0.16f), p.Teak, false);
        Box(arch, "Arch sign board", new Vector3(0f, 3.45f, -0.22f), new Vector3(3.6f, 0.68f, 0.10f), p.Teak, false);
        Label(arch, title, new Vector3(0f, 3.45f, -0.28f), 0.32f, p.SignLight, new Vector2(3.4f, 0.60f), 0f);
    }

    private static void BuildSalaRimNam(Transform parent, string name, Vector3 pos, Palette p)
    {
        var sala = Group(parent, name);
        sala.position = pos;
        Box(sala, "Sala raised deck", new Vector3(0f, 0.25f, 0f), new Vector3(4.6f, 0.50f, 3.8f), p.PlankLight, true);
        // Perimeter seating benches facing the river
        Box(sala, "Bench W", new Vector3(-2.0f, 0.72f, 0f), new Vector3(0.50f, 0.12f, 3.4f), p.Bamboo, false);
        Box(sala, "Bench S", new Vector3(0f, 0.72f, -1.6f), new Vector3(3.6f, 0.12f, 0.50f), p.Bamboo, false);
        foreach (float x in new[] { -2.05f, 2.05f })
        foreach (float z in new[] { -1.65f, 1.65f })
            Box(sala, "Sala column", new Vector3(x, 1.65f, z), new Vector3(0.18f, 2.85f, 0.18f), p.Teak, true);
        Box(sala, "Sala roof L", new Vector3(-1.35f, 3.55f, 0f), new Vector3(3.2f, 0.12f, 4.5f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, 24f));
        Box(sala, "Sala roof R", new Vector3(1.35f, 3.55f, 0f), new Vector3(3.2f, 0.12f, 4.5f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, -24f));
        Box(sala, "Sala ridge", new Vector3(0f, 4.18f, 0f), new Vector3(0.18f, 0.18f, 4.6f), p.Teak, false);
        var lantern = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lantern.name = "Sala lantern";
        lantern.transform.SetParent(sala, false);
        lantern.transform.localPosition = new Vector3(0f, 2.85f, 0f);
        lantern.transform.localScale = new Vector3(0.36f, 0.42f, 0.36f);
        lantern.GetComponent<Renderer>().sharedMaterial = p.LanternGlow;
        RemoveCollider(lantern);
    }

    private static void BuildThiangNaHut(Transform parent, string name, Vector3 pos, float yaw, Palette p)
    {
        var hut = Group(parent, name);
        hut.position = pos;
        hut.rotation = Quaternion.Euler(0f, yaw, 0f);
        foreach (float x in new[] { -1.45f, 1.45f })
        foreach (float z in new[] { -1.25f, 1.25f })
            Box(hut, "Hut stilt", new Vector3(x, 1.55f, z), new Vector3(0.15f, 3.10f, 0.15f), p.Teak, true);
        Box(hut, "Raised bamboo floor", new Vector3(0f, 1.05f, 0f), new Vector3(3.25f, 0.14f, 2.85f), p.Bamboo, true);
        Box(hut, "Low rail back", new Vector3(0f, 1.48f, -1.30f), new Vector3(3.10f, 0.08f, 0.08f), p.Teak, false);
        Box(hut, "Hut roof L", new Vector3(-1.05f, 3.42f, 0f), new Vector3(2.45f, 0.10f, 3.45f), p.ZincRoof, false, Quaternion.Euler(0f, 0f, 22f));
        Box(hut, "Hut roof R", new Vector3(1.05f, 3.42f, 0f), new Vector3(2.45f, 0.10f, 3.45f), p.ZincRoof, false, Quaternion.Euler(0f, 0f, -22f));
        for (int s = 0; s < 3; s++)
            Box(hut, "Hut step", new Vector3(0f, 0.25f + s * 0.28f, 1.85f - s * 0.20f), new Vector3(0.95f, 0.08f, 0.22f), p.PlankLight, false);
    }

    private static void BuildChapter2ExpansionAnchors(Transform zone)
    {
        CreateAnchor(zone, "Anchor_Riverside_Sala_NPC", new Vector3(-17.5f, 0f, 29.8f));
        CreateAnchor(zone, "Anchor_East_RiceFarm_Hut", new Vector3(35.5f, 0.16f, -4.5f));
        CreateAnchor(zone, "Anchor_West_RiceFarm_Hut", new Vector3(-35.5f, 0.16f, -4.5f));
        CreateAnchor(zone, "Anchor_South_TempleRoad", new Vector3(0f, 0f, -45f));
        CreateAnchor(zone, "Anchor_North_BoatTravel", new Vector3(0f, 0f, 38.5f));
    }

    private static void CreateAnchor(Transform parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
    }

    // -------------------------------------------------------------------------
    // PURE NATURE 2 NATIVE PREFAB PLACEMENT (PRESERVES ALL BK/* URP SHADERS!)
    // -------------------------------------------------------------------------
    private static GameObject PlaceAsian(Transform parent, string relativePath, string name, Vector3 worldPos,
        float yaw, float uniformScale, bool keepCollider, Terrain terrain)
    {
        float groundY = terrain != null ? terrain.SampleHeight(worldPos) + terrain.transform.position.y : worldPos.y;
        return PlaceAsianAtExactY(parent, relativePath, name, new Vector3(worldPos.x, groundY, worldPos.z), yaw, uniformScale, keepCollider);
    }

    private static GameObject PlaceAsianAtExactY(Transform parent, string relativePath, string name, Vector3 worldPos,
        float yaw, float uniformScale, bool keepCollider = false)
    {
        string fullPath = AsianPrefabs + relativePath;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
        if (prefab == null)
        {
            Debug.LogWarning("Pure Nature 2 prefab not found: " + fullPath);
            return null;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * uniformScale;

        if (!keepCollider)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                col.enabled = false;
        }

        // Snap bounds bottom cleanly onto exact worldPos.y (skip for FX/WaterFall)
        if (!relativePath.StartsWith("Fx/") && !relativePath.StartsWith("Water/") && !relativePath.StartsWith("Hills/"))
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                go.transform.position += Vector3.up * (worldPos.y - bounds.min.y);
            }
        }
        return go;
    }

    private static Texture2D LoadTex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

    private static Material MakeTexturedMat(string name, Color tint, float smoothness, Texture2D albedo, Texture2D normal, Vector2 tiling)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetColor("_BaseColor", tint);
        mat.SetFloat("_Smoothness", smoothness);
        if (albedo != null)
        {
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTextureScale("_BaseMap", tiling);
        }
        if (normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.SetTextureScale("_BumpMap", tiling);
            mat.SetFloat("_BumpScale", 0.75f);
            mat.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MakeMat(string name, Color color, float smoothness, float metallic)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MakeEmissiveMat(string name, Color baseColor, Color emissionColor)
    {
        var mat = MakeMat(name, baseColor, 0.2f, 0f);
        mat.SetColor("_EmissionColor", emissionColor);
        mat.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void AddCylinderCollider(Transform parent, string name, Vector3 pos, float radius, float height)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var col = go.AddComponent<CapsuleCollider>();
        col.radius = radius;
        col.height = height;
    }

    private static Transform Group(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat,
        bool keepCollider, Quaternion rot = default)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = rot == default ? Quaternion.identity : rot;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) RemoveCollider(obj);
        return obj;
    }

    private static void Label(Transform parent, string text, Vector3 localPos, float fontSize, Color color,
        Vector2 size, float yaw)
    {
        var obj = new GameObject("Thai Sign Text", typeof(TextMeshPro));
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var tmp = obj.GetComponent<TextMeshPro>();
        tmp.font = Resources.Load<TMP_FontAsset>("ThaiFont SDF");
        tmp.text = text;
        tmp.fontSize = fontSize * 10f;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = size;
    }

    private static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            AssetDatabase.CreateFolder(parent, child);
    }

    private static void RemoveCollider(GameObject obj)
    {
        var col = obj.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
    }
}
