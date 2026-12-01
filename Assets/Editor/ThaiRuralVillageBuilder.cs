using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds a rich, grounded rural Thai countryside village, old-fashioned market stalls,
/// traditional wooden stilt houses, rice paddies, and riverside market in BanBuaVillageAssets.
/// </summary>
[InitializeOnLoad]
public static class ThaiRuralVillageBuilder
{
    private const string RequestFile = "Library/ThaiRuralVillage.request";
    private const string ScenePath = "Assets/Scenes/BanBuaVillageAssets.unity";
    private const string RootName = "Thai Rural Village";
    private const string MaterialFolder = "Assets/Materials/ThaiRuralVillage";

    private const string RpgPrefabs = "Assets/RPGPP_LT/Prefabs/";
    private const string PolyPrefabs = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/";
    private const string AsianPrefabs = "Assets/BK/PureNature_AsianValley/Prefabs/";
    private const string AsianTex = "Assets/BK/PureNature_AsianValley/Textures/Surfaces/";

    private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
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

        MaterialCache.Clear();
        EnsureFolder("Assets/Materials", "ThaiRuralVillage");

        var existing = GameObject.Find(RootName);
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing);

        HideLegacyVisualsCleanly();

        var p = CreatePalette();
        var root = new GameObject(RootName).transform;

        SetupTropicalAtmosphere(root, p);
        BuildCountrysideGroundAndRoads(root, p);
        BuildRicePaddiesAndNature(root, p);
        BuildPaKhamHomeArea(root, p);
        BuildVillagerStiltHouses(root, p);
        BuildCrossroadsUncleMee(root, p);
        BuildOldThaiMarket(root, p);
        BuildMarketBuntingAndLanterns(root, p);
        BuildRiversideMarketAndRiver(root, p);
        BuildGroundFoliageAndDetails(root, p);

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save BanBuaVillageAssets.unity after building Thai Rural Village.");

        Debug.Log("THAI_RURAL_VILLAGE_SAVED: textured countryside, grounded props, brown-trunk tropical trees, bunting, lanterns, and riverside market.");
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
        if (oldRiverside != null)
            oldRiverside.SetActive(false);

        var oldShopSign = GameObject.Find("Shop Sign");
        if (oldShopSign != null)
            oldShopSign.SetActive(false);

        var legacyPolish = GameObject.Find("Village Visual Polish");
        if (legacyPolish != null)
            legacyPolish.SetActive(false);

        // Keep "Storyboard Locations" root active for MarketPlayValidation,
        // but disable its legacy/magenta child meshes so they never overlap or clip!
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
                    if (child.TryGetComponent<Renderer>(out var r))
                        r.enabled = false;
                }
                else
                {
                    child.gameObject.SetActive(false);
                }
            }
        }
    }

    private static void SetChildActive(Transform parent, string childName, bool active)
    {
        var child = parent.Find(childName);
        if (child != null)
            child.gameObject.SetActive(active);
    }

    private sealed class Palette
    {
        public Material Grass, Laterite, MarketEarth, PaddyWater, PaddyMud;
        public Material Teak, Bamboo, BambooLight, PlankLight, ZincRoof, ClayRoof, WovenMat;
        public Material AwningRed, AwningCream, AwningGreen, AwningBlue, AwningOrange, AwningGold;
        public Material Pottery, BananaTrunk, BananaLeaf, PlasticBag, MetalDark, GlassJar, ProduceGreen, ProduceOrange;
        public Material RiverWater, TruckBody, TruckTire, TruckGlass, LanternGlow;
        public Material RpgAtlas, TreeTrunk, TreeFoliage, CloudMat;
        public Color SignLight = new Color(0.98f, 0.92f, 0.74f);
    }

    private static Palette CreatePalette()
    {
        var grassTex = LoadTex(AsianTex + "Grass_a.png");
        var grassNorm = LoadTex(AsianTex + "Grass_n.png");
        var dirtTex = LoadTex(AsianTex + "Dirt_a.png");
        var dirtNorm = LoadTex(AsianTex + "Dirt_n.png");
        var earthTex = LoadTex(AsianTex + "GrassDirt_a.png");
        var earthNorm = LoadTex(AsianTex + "GrassDirt_n.png");
        var mudTex = LoadTex(AsianTex + "Mud_a.png");
        var mudNorm = LoadTex(AsianTex + "Mud_n.png");
        var bambooDryTex = LoadTex("Assets/BK/PureNature_AsianValley/Models/Props/Textures/Bamboo_dry_a.tga");
        var bambooNorm = LoadTex("Assets/BK/PureNature_AsianValley/Models/Props/Textures/Bamboo_n.tga");
        var waterNorm = LoadTex("Assets/BK/PureNature_AsianValley/Models/Water/Textures/Water01_foam_n.png");

        return new Palette
        {
            Grass = MakeTexturedMat("RuralGrass_V2", new Color(0.74f, 0.86f, 0.62f), 0.05f, grassTex, grassNorm, new Vector2(22f, 22f)),
            Laterite = MakeTexturedMat("LateriteRoad_V2", new Color(0.92f, 0.78f, 0.60f), 0.05f, dirtTex, dirtNorm, new Vector2(6f, 16f)),
            MarketEarth = MakeTexturedMat("MarketEarth_V2", new Color(0.88f, 0.76f, 0.58f), 0.04f, earthTex, earthNorm, new Vector2(10f, 8f)),
            PaddyWater = MakeTexturedMat("PaddyWater_V2", new Color(0.24f, 0.42f, 0.30f), 0.84f, null, waterNorm, new Vector2(4f, 4f)),
            PaddyMud = MakeTexturedMat("PaddyBund_V2", new Color(0.65f, 0.56f, 0.44f), 0.08f, mudTex, mudNorm, new Vector2(4f, 4f)),
            Teak = MakeTexturedMat("AgedTeak_V2", new Color(0.46f, 0.30f, 0.19f), 0.10f, bambooDryTex, bambooNorm, new Vector2(2f, 2f)),
            Bamboo = MakeTexturedMat("WeatheredBamboo_V2", new Color(0.86f, 0.74f, 0.48f), 0.10f, bambooDryTex, bambooNorm, new Vector2(2f, 2f)),
            BambooLight = MakeTexturedMat("FreshBamboo_V2", new Color(0.94f, 0.84f, 0.56f), 0.10f, bambooDryTex, bambooNorm, new Vector2(2f, 2f)),
            PlankLight = MakeTexturedMat("OldWoodPlank_V2", new Color(0.72f, 0.52f, 0.34f), 0.08f, bambooDryTex, bambooNorm, new Vector2(3f, 2f)),
            WovenMat = MakeTexturedMat("WovenMat_V2", new Color(0.88f, 0.76f, 0.46f), 0.06f, bambooDryTex, bambooNorm, new Vector2(4f, 4f)),
            ZincRoof = MakeMat("CorrugatedZinc_V2", new Color(0.54f, 0.57f, 0.57f), 0.34f, 0.25f),
            ClayRoof = MakeMat("ThaiClayTile_V2", new Color(0.66f, 0.27f, 0.15f), 0.14f, 0f),
            AwningRed = MakeMat("AwningRed_V2", new Color(0.74f, 0.20f, 0.14f), 0.06f, 0f),
            AwningCream = MakeMat("AwningCream_V2", new Color(0.94f, 0.87f, 0.70f), 0.06f, 0f),
            AwningGreen = MakeMat("AwningGreen_V2", new Color(0.18f, 0.46f, 0.24f), 0.06f, 0f),
            AwningBlue = MakeMat("AwningBlue_V2", new Color(0.19f, 0.40f, 0.62f), 0.06f, 0f),
            AwningOrange = MakeMat("AwningOrange_V2", new Color(0.84f, 0.48f, 0.16f), 0.06f, 0f),
            AwningGold = MakeMat("AwningGold_V2", new Color(0.92f, 0.74f, 0.22f), 0.08f, 0f),
            Pottery = MakeMat("ClayPottery_V2", new Color(0.62f, 0.33f, 0.18f), 0.18f, 0f),
            BananaTrunk = MakeMat("BananaTrunk_V2", new Color(0.38f, 0.50f, 0.22f), 0.12f, 0f),
            BananaLeaf = MakeMat("BananaLeaf_V2", new Color(0.24f, 0.52f, 0.18f), 0.15f, 0f),
            PlasticBag = MakeMat("MarketPlasticBag_V2", new Color(0.94f, 0.92f, 0.87f), 0.28f, 0f),
            MetalDark = MakeMat("VintageMetal_V2", new Color(0.22f, 0.25f, 0.24f), 0.42f, 0.4f),
            GlassJar = MakeMat("CandyJar_V2", new Color(0.84f, 0.93f, 0.92f), 0.78f, 0.1f),
            ProduceGreen = MakeMat("ProduceGreen_V2", new Color(0.32f, 0.58f, 0.20f), 0.16f, 0f),
            ProduceOrange = MakeMat("ProduceOrange_V2", new Color(0.86f, 0.52f, 0.14f), 0.18f, 0f),
            RiverWater = MakeTexturedMat("RiverWater_V2", new Color(0.16f, 0.42f, 0.44f), 0.88f, null, waterNorm, new Vector2(18f, 8f)),
            TruckBody = MakeMat("PickupTruck_V2", new Color(0.82f, 0.80f, 0.72f), 0.42f, 0.15f),
            TruckTire = MakeMat("TruckTire_V2", new Color(0.12f, 0.12f, 0.13f), 0.16f, 0f),
            TruckGlass = MakeMat("TruckGlass_V2", new Color(0.28f, 0.42f, 0.48f), 0.82f, 0.1f),
            LanternGlow = MakeEmissiveMat("LanternGlow_V2", new Color(1.0f, 0.84f, 0.45f), new Color(1.0f, 0.72f, 0.28f) * 1.4f),
            CloudMat = MakeMat("TropicalCloud_V2", new Color(0.98f, 0.97f, 0.94f), 0.02f, 0f),
            RpgAtlas = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/AssetVillage/rpgpp_lt_mat_a_58d53420.mat"),
            TreeTrunk = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/AssetVillage/PT_Fruit_Tree_Opaque_mat_3922c043.mat"),
            TreeFoliage = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/AssetVillage/PT_Fruit_Tree_Foliage_Mat_0a1f4431.mat"),
        };
    }

    private static void SetupTropicalAtmosphere(Transform root, Palette p)
    {
        // Warm golden-afternoon tropical skybox
        var skyPath = MaterialFolder + "/ThaiCountrysideSky.mat";
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (skyMat == null)
        {
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                skyMat = new Material(skyShader) { name = "ThaiCountrysideSky" };
                AssetDatabase.CreateAsset(skyMat, skyPath);
            }
        }
        if (skyMat != null)
        {
            skyMat.SetFloat("_SunSize", 0.055f);
            skyMat.SetFloat("_SunSizeConvergence", 6f);
            skyMat.SetFloat("_AtmosphereThickness", 0.95f);
            skyMat.SetColor("_SkyTint", new Color(0.42f, 0.66f, 0.88f));
            skyMat.SetColor("_GroundColor", new Color(0.45f, 0.52f, 0.36f));
            skyMat.SetFloat("_Exposure", 1.18f);
            RenderSettings.skybox = skyMat;
        }

        // Rich Trilight ambient so shadows look warm & tropical instead of muddy grey
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.90f);
        RenderSettings.ambientEquatorColor = new Color(0.76f, 0.72f, 0.60f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.38f, 0.24f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.78f, 0.86f, 0.82f);
        RenderSettings.fogDensity = 0.0048f;

        var sun = GameObject.Find("Afternoon Sun")?.GetComponent<Light>()
                  ?? UnityEngine.Object.FindAnyObjectByType<Light>();
        if (sun != null)
        {
            sun.color = new Color(1.0f, 0.92f, 0.76f);
            sun.intensity = 1.38f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -36f, 0f);
        }

        // Stylized fluffy clouds high in the sky
        var sky = Group(root, "Tropical Sky Clouds");
        Vector3[] cloudPos =
        {
            new Vector3(-28f, 24f, 45f), new Vector3(18f, 27f, 52f),
            new Vector3(-8f, 25f, 62f), new Vector3(36f, 23f, 22f), new Vector3(-38f, 26f, 12f)
        };
        for (int i = 0; i < cloudPos.Length; i++)
        {
            var cloud = PlacePrefab(RpgPrefabs + (i % 2 == 0 ? "Nature/Sky/rpgpp_lt_cloud_01.prefab" : "Nature/Sky/rpgpp_lt_cloud_02.prefab"),
                sky, "Cloud " + (i + 1), cloudPos[i], i * 33f, 3.8f + (i % 2) * 1.4f, null, false, p);
            if (cloud != null)
                foreach (var r in cloud.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = p.CloudMat;
        }
    }

    private static void BuildCountrysideGroundAndRoads(Transform root, Palette p)
    {
        var world = UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        if (world != null && world.ShopNpc != null)
        {
            var ground = world.ShopNpc.parent.Find("Ground");
            if (ground != null)
            {
                ground.GetComponent<Renderer>().sharedMaterial = p.Grass;
                // Plane is 10x10: z = -8 with scaleZ = 8.2 covers z = -49..+33 (ends right at riverbank!)
                ground.localPosition = new Vector3(0f, 0f, -8f);
                ground.localScale = new Vector3(9.5f, 1f, 8.2f);
            }
        }

        var roads = Group(root, "Countryside Roads");
        // Smooth low road layers (y = 0.01..0.015 so zero z-fighting and zero step-up bumps)
        Box(roads, "Main village road", new Vector3(0f, 0.012f, -2f), new Vector3(4.8f, 0.02f, 66f), p.Laterite, false);
        Box(roads, "Pa Kham home lane", new Vector3(-2f, 0.013f, -4f), new Vector3(36f, 0.02f, 4.2f), p.Laterite, false);
        Box(roads, "Crossroads lane", new Vector3(0f, 0.014f, 8f), new Vector3(46f, 0.02f, 4.4f), p.Laterite, false);
        Box(roads, "Old market square", new Vector3(0f, 0.010f, 11.5f), new Vector3(33f, 0.016f, 22f), p.MarketEarth, false);
        Box(roads, "Riverside approach", new Vector3(0f, 0.013f, 25.5f), new Vector3(38f, 0.02f, 6.8f), p.Laterite, false);
        Box(roads, "South village lane", new Vector3(0f, 0.012f, -21f), new Vector3(44f, 0.02f, 4.0f), p.Laterite, false);
    }

    private static void BuildRicePaddiesAndNature(Transform root, Palette p)
    {
        var nature = Group(root, "Countryside Nature & Rice Paddies");

        // Rice paddies flanking west and east countryside
        BuildPaddyField(nature, "West Rice Paddy 1", new Vector3(-31f, 0.02f, -14f), 11f, 14f, p);
        BuildPaddyField(nature, "West Rice Paddy 2", new Vector3(-31f, 0.02f, 4f), 11f, 14f, p);
        BuildPaddyField(nature, "East Rice Paddy 1", new Vector3(31f, 0.02f, -14f), 11f, 14f, p);
        BuildPaddyField(nature, "East Rice Paddy 2", new Vector3(31f, 0.02f, 4f), 11f, 14f, p);

        // Bamboo groves along village perimeter & riverbank
        Vector3[] bambooSpots =
        {
            new Vector3(-36, 0, -28), new Vector3(-25, 0, -34), new Vector3(25, 0, -34), new Vector3(36, 0, -28),
            new Vector3(-37, 0, -4), new Vector3(37, 0, -4), new Vector3(-36, 0, 20), new Vector3(36, 0, 20),
            new Vector3(-24, 0, 29), new Vector3(24, 0, 29), new Vector3(-33, 0, 31), new Vector3(33, 0, 31)
        };
        for (int i = 0; i < bambooSpots.Length; i++)
        {
            string prefab = AsianPrefabs + "Trees/Bamboo" + ((i % 7) + 1) + ".prefab";
            PlacePrefab(prefab, nature, "Bamboo grove " + (i + 1), bambooSpots[i], i * 43f, 6.4f + (i % 3) * 0.8f, 0f, false, p);
        }

        // Lush brown-trunk tropical fruit/shade trees (Polytope URP materials)
        Vector3[] treeSpots =
        {
            new Vector3(-16.5f, 0, -11.5f), new Vector3(13.5f, 0, -10f), new Vector3(-18.5f, 0, 3.5f),
            new Vector3(19.5f, 0, 2.5f), new Vector3(-20.5f, 0, 23f), new Vector3(20.5f, 0, 23f),
            new Vector3(-11.5f, 0, -32f), new Vector3(11.5f, 0, -32f),
            new Vector3(-26f, 0, 20f), new Vector3(26f, 0, 20f)
        };
        for (int i = 0; i < treeSpots.Length; i++)
        {
            string treePrefab = PolyPrefabs + (i % 3 == 0 ? "Trees/PT_Fruit_Tree_01_pears.prefab" : "Trees/PT_Fruit_Tree_01_green.prefab");
            PlaceTree(treePrefab, nature, "Shade tree " + (i + 1), treeSpots[i], i * 57f, 5.8f + (i % 3) * 0.65f, p);
            AddCylinderCollider(nature, "Tree trunk col " + (i + 1), treeSpots[i] + Vector3.up, 0.45f, 2.2f);
        }

        // Banana clusters near homes & yards
        Vector3[] bananaSpots =
        {
            new Vector3(-12.5f, 0, -8.5f), new Vector3(-11.0f, 0, -10.0f),
            new Vector3(15.8f, 0, 8.6f), new Vector3(-17.8f, 0, 15.8f),
            new Vector3(-23.5f, 0, -14.5f), new Vector3(21.5f, 0, -14.5f),
            new Vector3(-15.5f, 0, 23.5f), new Vector3(15.5f, 0, 23.5f)
        };
        for (int i = 0; i < bananaSpots.Length; i++)
            BuildBananaCluster(nature, "Banana cluster " + (i + 1), bananaSpots[i], p);

        // Bamboo & rustic wooden fences along rural lanes
        PlacePrefab(AsianPrefabs + "Props/Bamboo_barrier_1.prefab", nature, "Bamboo fence home", new Vector3(-10.5f, 0, -1.6f), 0f, 1.05f, 0f, true, p);
        PlacePrefab(AsianPrefabs + "Props/Bamboo_barrier_2.prefab", nature, "Bamboo fence east", new Vector3(9.2f, 0, -1.6f), 0f, 1.05f, 0f, true, p);
        PlacePrefab(AsianPrefabs + "Props/Bamboo_barrier_1.prefab", nature, "Bamboo fence guide", new Vector3(-10.8f, 0, 10.6f), 25f, 1.05f, 0f, true, p);
        PlacePrefab(RpgPrefabs + "Exterior/Wood_path/rpgpp_lt_fence_wood_01a.prefab", nature, "Rustic fence SE", new Vector3(12f, 0, -14f), 0f, 1.0f, 0f, true, p);
        PlacePrefab(RpgPrefabs + "Exterior/Wood_path/rpgpp_lt_fence_wood_01b.prefab", nature, "Rustic fence SW", new Vector3(-14f, 0, -14f), 0f, 1.0f, 0f, true, p);

        // Village well & rustic cart
        PlacePrefab(RpgPrefabs + "Props/Misc/rpgpp_lt_well_01.prefab", nature, "Village well", new Vector3(7.5f, 0, -14.5f), 20f, 2.5f, 0f, true, p);
        PlacePrefab(RpgPrefabs + "Props/Misc/rpgpp_lt_wagon_01.prefab", nature, "Rural wooden cart", new Vector3(13.5f, 0, -2.2f), -35f, 1.35f, 0f, true, p);
    }

    private static void BuildPaddyField(Transform parent, string name, Vector3 center, float width, float length, Palette p)
    {
        var paddy = Group(parent, name);
        paddy.position = center;
        Box(paddy, "Paddy water", Vector3.zero, new Vector3(width, 0.04f, length), p.PaddyWater, false);
        Box(paddy, "Bund N", new Vector3(0, 0.08f, length * 0.5f), new Vector3(width + 0.55f, 0.16f, 0.55f), p.PaddyMud, false);
        Box(paddy, "Bund S", new Vector3(0, 0.08f, -length * 0.5f), new Vector3(width + 0.55f, 0.16f, 0.55f), p.PaddyMud, false);
        Box(paddy, "Bund W", new Vector3(-width * 0.5f, 0.08f, 0), new Vector3(0.55f, 0.16f, length), p.PaddyMud, false);
        Box(paddy, "Bund E", new Vector3(width * 0.5f, 0.08f, 0), new Vector3(0.55f, 0.16f, length), p.PaddyMud, false);

        for (int x = -1; x <= 1; x++)
        for (int z = -2; z <= 2; z++)
        {
            string ricePrefab = AsianPrefabs + ((x + z) % 2 == 0 ? "Plants/RiceGrown_1.prefab" : "Plants/Rice_green_1.prefab");
            PlacePrefab(ricePrefab, paddy, "Rice tuft", center + new Vector3(x * 3.0f, 0.02f, z * 2.4f), x * 37 + z * 19, 0.90f, 0.02f, false, p);
        }
    }

    private static void BuildBananaCluster(Transform parent, string name, Vector3 pos, Palette p)
    {
        var cluster = Group(parent, name);
        cluster.position = pos;
        for (int s = 0; s < 2; s++)
        {
            float ox = s * 0.75f;
            float oz = s * 0.45f;
            float h = 2.5f - s * 0.45f;
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Banana stem";
            trunk.transform.SetParent(cluster, false);
            trunk.transform.localPosition = new Vector3(ox, h * 0.5f, oz);
            trunk.transform.localScale = new Vector3(0.22f, h * 0.5f, 0.22f);
            trunk.GetComponent<Renderer>().sharedMaterial = p.BananaTrunk;
            RemoveCollider(trunk);

            for (int l = 0; l < 6; l++)
            {
                float angle = l * 60f + s * 25f;
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leaf.name = "Banana leaf";
                leaf.transform.SetParent(cluster, false);
                leaf.transform.localPosition = new Vector3(ox, h - 0.08f, oz) + Quaternion.Euler(0, angle, 0) * new Vector3(0, 0.14f, 0.78f);
                leaf.transform.localRotation = Quaternion.Euler(24f, angle, 0f);
                leaf.transform.localScale = new Vector3(0.44f, 0.04f, 1.45f);
                leaf.GetComponent<Renderer>().sharedMaterial = p.BananaLeaf;
                RemoveCollider(leaf);
            }
        }
    }

    private static void BuildPaKhamHomeArea(Transform root, Palette p)
    {
        var home = Group(root, "Pa Kham's Stilt House Area");
        BuildThaiStiltHouse(home, "บ้านป้าคำ (Thai Stilt House)", new Vector3(-8.5f, 0f, -8.5f), 0f, p.ClayRoof, p.Teak, p.PlankLight, p);
        BuildPickupTruck(home, "Pickup truck (Scene 1)", new Vector3(-14.2f, 0f, -2.5f), 18f, p);
        BuildSpiritHouse(home, "ศาลพระภูมิหน้าบ้าน", new Vector3(-4.2f, 0f, -6.2f), p);
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_vase_01.prefab", home, "Home clay pot 1", new Vector3(-6.2f, 0f, -5.0f), 0f, 0.55f, 0f, false, p);
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_vase_02.prefab", home, "Home clay pot 2", new Vector3(-5.6f, 0f, -5.2f), 40f, 0.45f, 0f, false, p);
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

    private static void BuildVillagerStiltHouses(Transform root, Palette p)
    {
        var houses = Group(root, "Villager Stilt Houses");
        BuildThaiStiltHouse(houses, "Villager House SW", new Vector3(-19.5f, 0f, -17f), 90f, p.ZincRoof, p.Teak, p.PlankLight, p);
        BuildThaiStiltHouse(houses, "Villager House SE", new Vector3(17.5f, 0f, -16f), -90f, p.ClayRoof, p.Teak, p.Bamboo, p);
        BuildThaiStiltHouse(houses, "Villager House S1", new Vector3(-14f, 0f, -28f), 0f, p.ZincRoof, p.Teak, p.PlankLight, p);
        BuildThaiStiltHouse(houses, "Villager House S2", new Vector3(14f, 0f, -28f), 0f, p.ClayRoof, p.Teak, p.PlankLight, p);
        BuildThaiStiltHouse(houses, "Villager House NW", new Vector3(-22.5f, 0f, 11f), 90f, p.ZincRoof, p.Teak, p.Bamboo, p);
        BuildThaiStiltHouse(houses, "Villager House NE", new Vector3(22.5f, 0f, 11f), -90f, p.ClayRoof, p.Teak, p.PlankLight, p);
    }

    private static void BuildThaiStiltHouse(Transform parent, string name, Vector3 pos, float yaw,
        Material roofMat, Material frameMat, Material wallMat, Palette p)
    {
        var house = Group(parent, name);
        house.position = pos;
        house.rotation = Quaternion.Euler(0f, yaw, 0f);

        foreach (float x in new[] { -2.6f, 0f, 2.6f })
        foreach (float z in new[] { -2.2f, 0.4f, 2.6f })
            Box(house, "Stilt", new Vector3(x, 0.65f, z), new Vector3(0.22f, 1.30f, 0.22f), frameMat, false);

        Box(house, "House floor", new Vector3(0f, 1.32f, -0.4f), new Vector3(5.6f, 0.16f, 4.2f), wallMat, false);
        Box(house, "Veranda deck", new Vector3(0f, 1.28f, 2.25f), new Vector3(5.6f, 0.14f, 1.5f), frameMat, false);

        Box(house, "Veranda rail L", new Vector3(-1.8f, 1.78f, 2.92f), new Vector3(1.9f, 0.08f, 0.08f), frameMat, false);
        Box(house, "Veranda rail R", new Vector3(1.8f, 1.78f, 2.92f), new Vector3(1.9f, 0.08f, 0.08f), frameMat, false);
        foreach (float x in new[] { -2.7f, -0.9f, 0.9f, 2.7f })
            Box(house, "Rail post", new Vector3(x, 1.56f, 2.92f), new Vector3(0.10f, 0.56f, 0.10f), frameMat, false);

        for (int s = 0; s < 5; s++)
            Box(house, "Stair step " + (s + 1), new Vector3(0f, 0.20f + s * 0.24f, 3.85f - s * 0.22f),
                new Vector3(1.5f, 0.10f, 0.28f), wallMat, false);

        Box(house, "Back wall", new Vector3(0f, 2.55f, -2.42f), new Vector3(5.4f, 2.4f, 0.14f), wallMat, false);
        Box(house, "Left wall", new Vector3(-2.72f, 2.55f, -0.4f), new Vector3(0.14f, 2.4f, 4.0f), wallMat, false);
        Box(house, "Right wall", new Vector3(2.72f, 2.55f, -0.4f), new Vector3(0.14f, 2.4f, 4.0f), wallMat, false);
        Box(house, "Front wall L", new Vector3(-1.7f, 2.55f, 1.55f), new Vector3(2.0f, 2.4f, 0.14f), wallMat, false);
        Box(house, "Front wall R", new Vector3(1.7f, 2.55f, 1.55f), new Vector3(2.0f, 2.4f, 0.14f), wallMat, false);
        Box(house, "Door header", new Vector3(0f, 3.35f, 1.55f), new Vector3(1.4f, 0.8f, 0.14f), wallMat, false);
        Box(house, "Open door", new Vector3(-0.68f, 2.25f, 1.95f), new Vector3(0.08f, 1.85f, 0.85f), frameMat, false);

        // Wooden window shutters on front walls
        Box(house, "Window L", new Vector3(-1.75f, 2.55f, 1.64f), new Vector3(0.82f, 0.92f, 0.08f), frameMat, false);
        Box(house, "Window R", new Vector3(1.75f, 2.55f, 1.64f), new Vector3(0.82f, 0.92f, 0.08f), frameMat, false);

        // Pitched Thai gable roof + closed gable triangles + eaves
        Box(house, "Roof L", new Vector3(-1.55f, 4.35f, 0.1f), new Vector3(3.6f, 0.14f, 6.2f), roofMat, false, Quaternion.Euler(0f, 0f, 24f));
        Box(house, "Roof R", new Vector3(1.55f, 4.35f, 0.1f), new Vector3(3.6f, 0.14f, 6.2f), roofMat, false, Quaternion.Euler(0f, 0f, -24f));
        Box(house, "Gable infill F", new Vector3(0f, 4.08f, 1.55f), new Vector3(3.2f, 0.85f, 0.12f), frameMat, false);
        Box(house, "Gable infill B", new Vector3(0f, 4.08f, -2.42f), new Vector3(3.2f, 0.85f, 0.12f), frameMat, false);
        Box(house, "Veranda eaves", new Vector3(0f, 3.45f, 2.45f), new Vector3(5.9f, 0.10f, 1.9f), roofMat, false, Quaternion.Euler(14f, 0f, 0f));
        Box(house, "Ridge beam", new Vector3(0f, 5.05f, 0.1f), new Vector3(0.18f, 0.18f, 6.3f), frameMat, false);

        // Grounded water jar (โอ่งน้ำหน้าบ้าน)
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

    private static void BuildPickupTruck(Transform parent, string name, Vector3 pos, float yaw, Palette p)
    {
        var truck = Group(parent, name);
        truck.position = pos;
        truck.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box(truck, "Truck bed", new Vector3(0f, 0.72f, -0.7f), new Vector3(1.75f, 0.65f, 2.2f), p.TruckBody, true);
        Box(truck, "Truck cab", new Vector3(0f, 1.05f, 1.05f), new Vector3(1.72f, 1.18f, 1.45f), p.TruckBody, true);
        Box(truck, "Windshield", new Vector3(0f, 1.25f, 1.76f), new Vector3(1.48f, 0.56f, 0.08f), p.TruckGlass, false, Quaternion.Euler(-12f, 0f, 0f));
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

    private static void BuildCrossroadsUncleMee(Transform root, Palette p)
    {
        var guideArea = Group(root, "Crossroads & Uncle Mee");
        // Uncle Mee stands at (-7, 1, 8). Large brown-trunk shade tree & stylized wooden bench right behind him!
        PlaceTree(PolyPrefabs + "Trees/PT_Fruit_Tree_01_green.prefab", guideArea, "Big shade tree", new Vector3(-8.5f, 0f, 9.8f), 20f, 7.6f, p);
        AddCylinderCollider(guideArea, "Shade tree col", new Vector3(-8.5f, 1f, 9.8f), 0.55f, 2.2f);

        // Real RPGPP stylized wooden bench grounded cleanly on y = 0
        PlacePrefab(RpgPrefabs + "Props/Benches/rpgpp_lt_bench_wood_01.prefab", guideArea, "Uncle Mee wooden bench",
            new Vector3(-7.0f, 0f, 8.85f), 0f, 0.78f, 0f, true, p);

        // Directional wooden signpost
        Box(guideArea, "Signpost pole", new Vector3(-4.5f, 1.25f, 9.1f), new Vector3(0.14f, 2.5f, 0.14f), p.Teak, true);
        Box(guideArea, "Sign arm E", new Vector3(-3.85f, 2.15f, 9.1f), new Vector3(1.5f, 0.34f, 0.08f), p.PlankLight, false);
        Label(guideArea, "ร้านป้าแสง →", new Vector3(-3.85f, 2.15f, 9.05f), 0.22f, p.SignLight, new Vector2(1.4f, 0.30f), 0f);
        Box(guideArea, "Sign arm N", new Vector3(-4.5f, 1.72f, 9.5f), new Vector3(0.08f, 0.34f, 1.5f), p.PlankLight, false);
        Label(guideArea, "ตลาดริมน้ำ ↑", new Vector3(-4.44f, 1.72f, 9.5f), 0.20f, p.SignLight, new Vector2(1.4f, 0.30f), 90f);
    }

    private static void BuildOldThaiMarket(Transform root, Palette p)
    {
        var market = Group(root, "Old Thai Village Market");

        // 1. BUA'S PRODUCE STALL (ร้านผักพี่บัว) — FULLY GROUNDED!
        // ShopCounter is at (0, 0.55, 1.8) top = 1.10; PapayaDisplay_1..5 sit at y=1.29 (bottom=1.10, z=1.8)
        // ShopNpc (Bua) is at (0, 1, 3.65); vegetableCart spawns at (2.45, 0, 3.85)
        BuildBuaProduceStall(market, p);

        // 2. PA SAENG'S SOMTAM & FOOD STALL (ร้านอาหารป้าแสง)
        // ป้าแสง stands at (12, 1, 5); cookingBowl is at (12.5, 1.23, 6.7 -> bottom=1.15)
        BuildPaSaengRestaurant(market, new Vector3(12.2f, 0f, 6.9f), p);

        // 3. Old Wooden Grocery Shop (ร้านชำไม้เก่ายายคำ)
        BuildOldWoodenGrocery(market, new Vector3(-13.8f, 0f, 13.8f), 90f, p);

        // 4. Traditional Thai Coffee Stall (กาแฟโบราณ)
        BuildMarketStall(market, "ร้านกาแฟโบราณ", new Vector3(13.8f, 0f, 15.2f), -90f,
            "กาแฟโบราณ\nโอเลี้ยง • ชาเย็น", p.AwningBlue, p.AwningCream, p, hasScale: false, hasBaskets: false, hasJars: true);
        PlaceDiningSet(market, "Coffee dining set", new Vector3(10.6f, 0f, 15.2f), 90f, p);

        // 5. Thai Desserts & Fried Banana Stall (ขนมไทย กล้วยทอด)
        BuildMarketStall(market, "แผงขนมไทย", new Vector3(-11.8f, 0f, 3.2f), 90f,
            "ขนมไทย\nกล้วยทอด", p.AwningOrange, p.AwningCream, p, hasScale: false, hasBaskets: true, hasJars: false);

        // 6. Woven Baskets & Pottery Stall (เครื่องจักสาน หม้อดิน)
        BuildMarketStall(market, "แผงเครื่องจักสาน", new Vector3(-6.8f, 0f, 18.8f), 0f,
            "เครื่องจักสาน\nหม้อดิน • กระบุง", p.AwningGreen, p.AwningCream, p, hasScale: false, hasBaskets: true, hasJars: false);
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_vase_03.prefab", market, "Pottery display 1", new Vector3(-8.8f, 0f, 18.2f), 0f, 0.72f, 0f, false, p);
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_jug_01.prefab", market, "Pottery display 2", new Vector3(-4.8f, 0f, 18.2f), 30f, 0.62f, 0f, false, p);

        // 7. Rice & Dry Goods Stall (ข้าวสาร ของแห้ง)
        BuildMarketStall(market, "แผงข้าวสารของแห้ง", new Vector3(7.2f, 0f, 18.8f), 0f,
            "ข้าวสาร\nพริกแห้ง • หอมกระเทียม", p.AwningRed, p.AwningCream, p, hasScale: true, hasBaskets: false, hasJars: false);
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_sack_open_01.prefab", market, "Rice sack open", new Vector3(5.6f, 0f, 17.5f), 20f, 0.85f, 0f, true, p);
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_sack_01.prefab", market, "Rice sack", new Vector3(8.8f, 0f, 17.5f), -15f, 0.85f, 0f, true, p);
    }

    private static void BuildBuaProduceStall(Transform parent, Palette p)
    {
        var stall = Group(parent, "ร้านผักพี่บัว (Bua's Produce)");
        stall.position = new Vector3(0f, 0f, 2.75f);

        // 4 sturdy teak posts tucked cleanly under the pitched roof (span z = 1.45..4.05)
        foreach (float x in new[] { -1.80f, 1.80f })
        foreach (float z in new[] { -1.30f, 1.30f })
            Box(stall, "Stall post", new Vector3(x, 1.36f, z), new Vector3(0.15f, 2.72f, 0.15f), p.Teak, true);

        // Pitched striped Thai canvas awning + decorative valance scallops
        Box(stall, "Awning L", new Vector3(-0.96f, 3.04f, 0f), new Vector3(2.15f, 0.10f, 3.15f), p.AwningRed, false, Quaternion.Euler(0f, 0f, 15f));
        Box(stall, "Awning R", new Vector3(0.96f, 3.04f, 0f), new Vector3(2.15f, 0.10f, 3.15f), p.AwningCream, false, Quaternion.Euler(0f, 0f, -15f));
        Box(stall, "Front cross beam", new Vector3(0f, 2.66f, -1.30f), new Vector3(3.75f, 0.12f, 0.12f), p.Bamboo, false);
        for (int v = 0; v < 7; v++)
            Box(stall, "Valance " + (v + 1), new Vector3(-1.56f + v * 0.52f, 2.80f, -1.48f),
                new Vector3(0.48f, 0.20f, 0.05f), v % 2 == 0 ? p.AwningRed : p.AwningCream, false);

        // Hanging plastic bags from eaves
        for (int b = 0; b < 3; b++)
            Box(stall, "Hanging bag " + (b + 1), new Vector3(-1.15f + b * 1.15f, 2.38f, -1.25f), new Vector3(0.18f, 0.34f, 0.08f), p.PlasticBag, false);

        // Thai wooden signboard (clear below valance so both lines are 100% readable)
        Box(stall, "Sign board", new Vector3(0f, 2.32f, -1.42f), new Vector3(2.65f, 0.62f, 0.08f), p.Teak, false);
        Label(stall, "ร้านผักพี่บัว\nผักสด • บักหุ่ง", new Vector3(0f, 2.32f, -1.47f), 0.24f, p.SignLight, new Vector2(2.5f, 0.56f), 0f);

        // REAL COUNTER RIGHT AT WORLD z = 1.80 (local z = -0.95) WITH TOP AT EXACT y = 1.10!
        // Supports the 5 PapayaDisplay_1..5 (world y=1.29, radius 0.19 -> bottom=1.10) with ZERO floating!
        Box(stall, "Counter top plank", new Vector3(0f, 1.04f, -0.95f), new Vector3(3.45f, 0.12f, 0.92f), p.PlankLight, false);
        Box(stall, "Woven papaya tray", new Vector3(0f, 1.105f, -0.95f), new Vector3(2.45f, 0.03f, 0.62f), p.WovenMat, false);
        Box(stall, "Counter front bamboo skirt", new Vector3(0f, 0.50f, -1.36f), new Vector3(3.38f, 1.00f, 0.10f), p.Bamboo, false);
        Box(stall, "Counter side L", new Vector3(-1.64f, 0.50f, -0.95f), new Vector3(0.10f, 1.00f, 0.84f), p.Teak, false);
        Box(stall, "Counter side R", new Vector3(1.64f, 0.50f, -0.95f), new Vector3(0.10f, 1.00f, 0.84f), p.Teak, false);
        Box(stall, "Counter lower shelf", new Vector3(0f, 0.34f, -0.95f), new Vector3(3.25f, 0.08f, 0.78f), p.Teak, false);

        // Vintage green dial scale (ตาชั่งเข็ม) RESTING SOLIDLY ON COUNTER TOP (y = 1.10)
        BuildDialScale(stall, new Vector3(1.42f, 1.10f, -0.95f), p);

        // Grounded woven baskets & wooden crate beside stall front (y = 0)
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_crate_01.prefab", stall, "Produce crate L",
            new Vector3(-2.35f, 0f, 2.0f), 14f, 0.68f, 0f, true, p);
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_basket_01.prefab", stall, "Ground basket L",
            new Vector3(-1.15f, 0f, 1.15f), 0f, 0.48f, 0f, false, p);
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_basket_02.prefab", stall, "Ground basket R",
            new Vector3(1.15f, 0f, 1.15f), 25f, 0.48f, 0f, false, p);
        // Fresh green produce mounds inside the ground baskets
        BuildProduceMound(stall, new Vector3(-1.15f, 0.46f, -1.60f), p.ProduceGreen);
        BuildProduceMound(stall, new Vector3(1.15f, 0.46f, -1.60f), p.ProduceOrange);
    }

    private static void BuildDialScale(Transform parent, Vector3 baseLocalPos, Palette p)
    {
        var scale = Group(parent, "Vintage dial scale");
        scale.localPosition = baseLocalPos;
        // Base sits flush at local y = 0 (surfaceY)
        Box(scale, "Scale body", new Vector3(0f, 0.13f, 0f), new Vector3(0.28f, 0.26f, 0.26f), p.AwningGreen, false);
        Box(scale, "Scale dial face", new Vector3(0f, 0.14f, -0.135f), new Vector3(0.20f, 0.20f, 0.02f), p.AwningCream, false);
        Box(scale, "Scale stem", new Vector3(0f, 0.28f, 0f), new Vector3(0.06f, 0.06f, 0.06f), p.MetalDark, false);
        Box(scale, "Scale pan", new Vector3(0f, 0.32f, 0f), new Vector3(0.36f, 0.04f, 0.34f), p.ZincRoof, false);
    }

    private static void BuildProduceMound(Transform parent, Vector3 localPos, Material mat)
    {
        for (int i = 0; i < 3; i++)
        {
            var veg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            veg.name = "Fresh produce";
            veg.transform.SetParent(parent, false);
            veg.transform.localPosition = localPos + new Vector3((i - 1) * 0.14f, 0.02f, (i % 2) * 0.08f);
            veg.transform.localScale = new Vector3(0.22f, 0.18f, 0.22f);
            veg.GetComponent<Renderer>().sharedMaterial = mat;
            RemoveCollider(veg);
        }
    }

    private static void BuildMarketStall(Transform parent, string name, Vector3 pos, float yaw, string signText,
        Material stripeA, Material stripeB, Palette p, bool hasScale, bool hasBaskets, bool hasJars)
    {
        var stall = Group(parent, name);
        stall.position = pos;
        stall.rotation = Quaternion.Euler(0f, yaw, 0f);

        foreach (float x in new[] { -1.65f, 1.65f })
        foreach (float z in new[] { -1.15f, 1.15f })
            Box(stall, "Stall post", new Vector3(x, 1.32f, z), new Vector3(0.14f, 2.64f, 0.14f), p.Teak, true);

        Box(stall, "Awning L", new Vector3(-0.88f, 2.98f, 0f), new Vector3(1.98f, 0.10f, 2.85f), stripeA, false, Quaternion.Euler(0f, 0f, 16f));
        Box(stall, "Awning R", new Vector3(0.88f, 2.98f, 0f), new Vector3(1.98f, 0.10f, 2.85f), stripeB, false, Quaternion.Euler(0f, 0f, -16f));
        Box(stall, "Cross beam", new Vector3(0f, 2.62f, -1.15f), new Vector3(3.45f, 0.12f, 0.12f), p.Bamboo, false);

        for (int v = 0; v < 6; v++)
            Box(stall, "Valance " + (v + 1), new Vector3(-1.35f + v * 0.54f, 2.74f, -1.32f),
                new Vector3(0.50f, 0.20f, 0.05f), v % 2 == 0 ? stripeA : stripeB, false);

        for (int b = 0; b < 3; b++)
            Box(stall, "Hanging bag " + (b + 1), new Vector3(-0.95f + b * 0.95f, 2.30f, -1.10f), new Vector3(0.18f, 0.34f, 0.08f), p.PlasticBag, false);

        Box(stall, "Sign board", new Vector3(0f, 2.28f, -1.25f), new Vector3(2.45f, 0.58f, 0.08f), p.Teak, false);
        Label(stall, signText, new Vector3(0f, 2.28f, -1.30f), 0.23f, p.SignLight, new Vector2(2.35f, 0.52f), 0f);

        // Counter top at EXACT y = 0.86!
        const float counterTopY = 0.86f;
        Box(stall, "Stall counter", new Vector3(0f, 0.80f, -0.55f), new Vector3(3.10f, 0.12f, 0.92f), p.PlankLight, true);
        Box(stall, "Counter apron", new Vector3(0f, 0.40f, -0.95f), new Vector3(3.00f, 0.80f, 0.10f), p.Bamboo, true);

        if (hasScale)
            BuildDialScale(stall, new Vector3(1.12f, counterTopY, -0.55f), p);

        if (hasBaskets)
        {
            Vector3 b1World = pos + Quaternion.Euler(0, yaw, 0) * new Vector3(-0.82f, counterTopY, -0.55f);
            Vector3 b2World = pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0.15f, counterTopY, -0.55f);
            PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_basket_01.prefab", stall, "Counter basket 1", b1World, yaw, 0.42f, counterTopY, false, p);
            PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_basket_02.prefab", stall, "Counter basket 2", b2World, yaw + 25f, 0.42f, counterTopY, false, p);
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

    private static void BuildPaSaengRestaurant(Transform parent, Vector3 pos, Palette p)
    {
        var rest = Group(parent, "ร้านอาหารป้าแสง (Pa Saeng's Stall)");
        rest.position = pos;

        foreach (float x in new[] { -2.2f, 2.2f })
        foreach (float z in new[] { -1.35f, 1.35f })
            Box(rest, "Post", new Vector3(x, 1.48f, z), new Vector3(0.16f, 2.96f, 0.16f), p.Teak, true);

        // Corrugated zinc roof + terracotta front awning lip
        Box(rest, "Zinc roof", new Vector3(0f, 3.12f, 0f), new Vector3(5.1f, 0.12f, 3.5f), p.ZincRoof, false, Quaternion.Euler(10f, 0f, 0f));
        Box(rest, "Front awning trim", new Vector3(0f, 2.84f, -1.65f), new Vector3(5.1f, 0.22f, 0.08f), p.AwningRed, false);

        // Main counter top at EXACT y = 1.15 (local z = -0.20 => world z = 6.70)
        // cookingBowl is at (12.5, 1.23, 6.7 -> bottom = 1.15) so it rests flush on the counter!
        const float counterTopY = 1.15f;
        Box(rest, "Food counter top", new Vector3(0f, 1.09f, -0.20f), new Vector3(3.9f, 0.12f, 1.02f), p.PlankLight, true);
        Box(rest, "Counter front bamboo", new Vector3(0f, 0.54f, -0.66f), new Vector3(3.8f, 1.08f, 0.12f), p.Bamboo, true);

        // Mortar & pestle (ครกสาก) resting flush on counterTopY = 1.15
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

        // Condiment jars flush on counter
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

        Box(rest, "Menu sign", new Vector3(0f, 2.58f, -1.40f), new Vector3(3.05f, 0.62f, 0.10f), p.Teak, false);
        Label(rest, "ร้านป้าแสง\nตำซั่ว • อาหารตามสั่ง", new Vector3(0f, 2.58f, -1.46f), 0.25f, p.SignLight, new Vector2(2.90f, 0.56f), 0f);

        for (int i = 0; i < 3; i++)
            Box(rest, "Hanging bag", new Vector3(-1.35f + i * 1.35f, 2.34f, -1.30f), new Vector3(0.18f, 0.34f, 0.08f), p.PlasticBag, false);

        // Stylized wooden dining set out front (grounded cleanly on y = 0)
        PlaceDiningSet(parent, "Pa Saeng customer table", pos + new Vector3(0f, 0f, -3.6f), 0f, p);
        PlacePrefab(RpgPrefabs + "Props/Containers/rpgpp_lt_barrel_01.prefab", parent, "Water barrel", pos + new Vector3(2.6f, 0f, -0.6f), 0f, 0.92f, 0f, true, p);
    }

    private static void PlaceDiningSet(Transform parent, string name, Vector3 pos, float yaw, Palette p)
    {
        var set = Group(parent, name);
        PlacePrefab(RpgPrefabs + "Props/Tables/rpgpp_lt_table_01.prefab", set, "Wooden table", pos, yaw, 0.85f, 0f, true, p);
        Vector3 offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, 0.95f);
        PlacePrefab(RpgPrefabs + "Props/Chairs/rpgpp_lt_chair_01a.prefab", set, "Chair A", pos + offset, yaw + 180f, 0.85f, 0f, false, p);
        PlacePrefab(RpgPrefabs + "Props/Chairs/rpgpp_lt_chair_01a.prefab", set, "Chair B", pos - offset, yaw, 0.85f, 0f, false, p);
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
        // Front counter top at y = 1.48 (deck 0.48 + counter height 1.00 -> center 0.98)
        Box(shop, "Front counter", new Vector3(0f, 0.98f, 1.25f), new Vector3(4.6f, 1.00f, 0.56f), p.Teak, true);
        Box(shop, "Gable L", new Vector3(-1.35f, 3.92f, 0f), new Vector3(3.0f, 0.14f, 4.5f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, 22f));
        Box(shop, "Gable R", new Vector3(1.35f, 3.92f, 0f), new Vector3(3.0f, 0.14f, 4.5f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, -22f));
        Box(shop, "Sign board", new Vector3(0f, 2.75f, 1.95f), new Vector3(3.15f, 0.62f, 0.10f), p.Teak, false);
        Label(shop, "ร้านชำยายคำ\nของชำ • ขนมโบราณ", new Vector3(0f, 2.75f, 2.01f), 0.24f, p.SignLight, new Vector2(2.95f, 0.54f), 180f);

        // Glass candy jars resting flush on counter top (y = 1.48)
        for (int j = 0; j < 4; j++)
        {
            var jar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            jar.name = "Candy jar";
            jar.transform.SetParent(shop, false);
            jar.transform.localPosition = new Vector3(-1.2f + j * 0.65f, 1.48f + 0.18f, 1.25f);
            jar.transform.localScale = new Vector3(0.24f, 0.18f, 0.24f);
            jar.GetComponent<Renderer>().sharedMaterial = p.GlassJar;
            RemoveCollider(jar);
        }
    }

    private static void BuildMarketBuntingAndLanterns(Transform root, Palette p)
    {
        var decor = Group(root, "Thai Market Bunting & Lanterns");

        // Wooden lantern poles along the market road & boardwalk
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
            lantern.transform.localScale = new Vector3(0.32f, 0.38f, 0.32f);
            lantern.GetComponent<Renderer>().sharedMaterial = p.LanternGlow;
            RemoveCollider(lantern);
        }

        // Festive Thai market bunting strung across the market lane at z = 12.5 and z = 23.5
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

    private static void BuildRiversideMarketAndRiver(Transform root, Palette p)
    {
        var river = Group(root, "Thai Riverside Market & River");

        // Wide shimmering river water beyond z = 32.5 (ground ends cleanly at z = 33!)
        Box(river, "River water", new Vector3(0f, -0.14f, 51f), new Vector3(130f, 0.10f, 38f), p.RiverWater, false);

        // Timber boardwalk along river edge (z = 29..33)
        for (int i = 0; i < 20; i++)
            Box(river, "Boardwalk plank " + (i + 1), new Vector3(-19f + i * 2f, 0.05f, 31f),
                new Vector3(1.94f, 0.10f, 4.2f), p.PlankLight, false);

        // Boardwalk edge beams & low wooden rail on left/right (leaving center x=-3..3 completely clear!)
        Box(river, "Boardwalk beam W", new Vector3(-11.5f, 0.16f, 33.0f), new Vector3(17f, 0.18f, 0.22f), p.Teak, false);
        Box(river, "Boardwalk beam E", new Vector3(11.5f, 0.16f, 33.0f), new Vector3(17f, 0.18f, 0.22f), p.Teak, false);

        // Central pier extending onto the river (x = -2.2..2.2, z = 33..39) — flat walkable collider for player!
        for (int i = 0; i < 4; i++)
            Box(river, "Pier plank " + (i + 1), new Vector3(0f, 0.06f, 34f + i * 1.4f),
                new Vector3(4.3f, 0.12f, 1.34f), p.PlankLight, false);
        var pierFloor = Box(river, "Pier walk surface", new Vector3(0f, 0.02f, 36.2f), new Vector3(4.4f, 0.10f, 6.8f), p.Teak, true);
        pierFloor.GetComponent<Renderer>().enabled = false;
        foreach (float x in new[] { -2.18f, 2.18f })
        foreach (float z in new[] { 34.4f, 36.6f, 38.6f })
            Box(river, "Pier piling", new Vector3(x, 0.35f, z), new Vector3(0.18f, 1.45f, 0.18f), p.Teak, false);
        Box(river, "Pier rail L", new Vector3(-2.18f, 0.92f, 36.5f), new Vector3(0.10f, 0.10f, 4.4f), p.Bamboo, false);
        Box(river, "Pier rail R", new Vector3(2.18f, 0.92f, 36.5f), new Vector3(0.10f, 0.10f, 4.4f), p.Bamboo, false);

        // Riverside stalls flanking the bridge
        BuildMarketStall(river, "แผงปลาแม่น้ำริมน้ำ", new Vector3(-9.5f, 0f, 27.5f), 180f,
            "ปลาแม่น้ำสด", p.AwningRed, p.AwningCream, p, hasScale: false, hasBaskets: true, hasJars: false);
        BuildMarketStall(river, "แผงผักผลไม้ริมน้ำ", new Vector3(9.5f, 0f, 27.5f), 180f,
            "ผักผลไม้พื้นบ้าน", p.AwningGreen, p.AwningCream, p, hasScale: true, hasBaskets: true, hasJars: false);

        BuildMarketUmbrella(river, "Umbrella W", new Vector3(-5.5f, 0f, 28.5f), p.AwningBlue, p);
        BuildMarketUmbrella(river, "Umbrella E", new Vector3(5.5f, 0f, 28.5f), p.AwningOrange, p);

        // Longtail boats & bamboo raft floating naturally on the wide blue river!
        BuildLongtailBoat(river, "Longtail boat 1", new Vector3(-11f, -0.02f, 39.5f), 14f, p);
        BuildLongtailBoat(river, "Longtail boat 2", new Vector3(12.5f, -0.02f, 42.5f), -18f, p);
        PlacePrefab(AsianPrefabs + "Props/Bamboo_raft.prefab", river, "Bamboo raft", new Vector3(6.2f, -0.05f, 37.8f), 22f, 0.35f, -0.08f, false, p);

        // Far shore bank + layered green hills & mountains across the wide river (Storyboard 07)
        Box(river, "Far river shore", new Vector3(0f, 0.18f, 72f), new Vector3(135f, 0.6f, 16f), p.Grass, false);
        PlacePrefab(RpgPrefabs + "Nature/Terrain/rpgpp_lt_mountain_01.prefab", river, "Distant mountain W", new Vector3(-34f, 0f, 84f), 15f, 19f, -0.2f, false, p);
        PlacePrefab(RpgPrefabs + "Nature/Terrain/rpgpp_lt_mountain_01.prefab", river, "Distant mountain E", new Vector3(32f, 0f, 86f), -30f, 21f, -0.2f, false, p);
        PlacePrefab(RpgPrefabs + "Nature/Terrain/rpgpp_lt_hill_small_01.prefab", river, "Distant hill C1", new Vector3(-9f, 0f, 78f), 0f, 10f, -0.2f, false, p);
        PlacePrefab(RpgPrefabs + "Nature/Terrain/rpgpp_lt_hill_small_02.prefab", river, "Distant hill C2", new Vector3(12f, 0f, 79f), 45f, 11f, -0.2f, false, p);
        for (int t = -4; t <= 4; t++)
            PlaceTree(PolyPrefabs + "Trees/PT_Fruit_Tree_01_green.prefab", river, "Far shore tree " + (t + 5),
                new Vector3(t * 11f, 0.35f, 68f), t * 47f, 6.2f + Math.Abs(t % 2) * 1.1f, p);
    }

    private static void BuildGroundFoliageAndDetails(Transform root, Palette p)
    {
        var flora = Group(root, "Grass, Shrubs, Flowers & River Rocks");

        // Lush RPGPP bushes framing yards and paths (zero collider, grounded on y = 0)
        Vector3[] shrubSpots =
        {
            new Vector3(-11.5f, 0f, -3.5f), new Vector3(-4.5f, 0f, -11.5f), new Vector3(8.5f, 0f, -8.5f),
            new Vector3(15.5f, 0f, -5.5f), new Vector3(-17.5f, 0f, 8.5f), new Vector3(18.5f, 0f, 10.5f),
            new Vector3(-18.5f, 0f, 27.5f), new Vector3(18.5f, 0f, 27.5f), new Vector3(-11.0f, 0f, 10.2f)
        };
        for (int i = 0; i < shrubSpots.Length; i++)
            PlacePrefab(RpgPrefabs + (i % 2 == 0 ? "Nature/Vegetation/Bushes/rpgpp_lt_bush_01.prefab" : "Nature/Vegetation/Bushes/rpgpp_lt_bush_02.prefab"),
                flora, "Bush " + (i + 1), shrubSpots[i], i * 40f, 0.95f + (i % 2) * 0.25f, 0f, false, p);

        // Stylized RPGPP grass tufts & colorful tropical flowers along roadsides
        Vector3[] grassSpots =
        {
            new Vector3(-3.2f, 0f, -1.0f), new Vector3(3.4f, 0f, -1.5f), new Vector3(-3.5f, 0f, -11f),
            new Vector3(3.5f, 0f, -11f), new Vector3(-9.5f, 0f, 6.0f), new Vector3(8.5f, 0f, 4.0f),
            new Vector3(-15.5f, 0f, 18.5f), new Vector3(15.5f, 0f, 19.5f), new Vector3(-21f, 0f, 28f), new Vector3(21f, 0f, 28f)
        };
        for (int i = 0; i < grassSpots.Length; i++)
        {
            PlacePrefab(RpgPrefabs + (i % 2 == 0 ? "Nature/Vegetation/Grass/rpgpp_lt_grass_small_01a.prefab" : "Nature/Vegetation/Plants/rpgpp_lt_plant_01.prefab"),
                flora, "Grass tuft " + (i + 1), grassSpots[i], i * 65f, 0.48f, 0f, false, p);
            string flower = RpgPrefabs + "Nature/Vegetation/Flowers/rpgpp_lt_flower_0" + ((i % 3) + 1) + ".prefab";
            PlacePrefab(flower, flora, "Wildflower " + (i + 1),
                grassSpots[i] + new Vector3(0.45f, 0f, 0.35f), i * 35f, 0.42f, 0f, false, p);
        }

        // River rocks lining the riverbank edges
        Vector3[] rockSpots =
        {
            new Vector3(-21f, 0f, 32.5f), new Vector3(-15f, 0f, 33.1f),
            new Vector3(15f, 0f, 33.1f), new Vector3(21f, 0f, 32.5f)
        };
        for (int i = 0; i < rockSpots.Length; i++)
            PlacePrefab(PolyPrefabs + "Rocks/PT_River_Rock_Pile_02.prefab", flora, "River rock " + (i + 1), rockSpots[i], i * 75f, 0.9f, -0.05f, false, p);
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
        Box(boat, "Hull", Vector3.zero, new Vector3(4.8f, 0.42f, 1.15f), p.Teak, false);
        Box(boat, "Bow", new Vector3(2.45f, 0.12f, 0f), new Vector3(0.85f, 0.28f, 0.72f), p.AwningRed, false, Quaternion.Euler(0f, 0f, -15f));
        Box(boat, "Canopy", new Vector3(-0.2f, 1.18f, 0f), new Vector3(2.1f, 0.10f, 1.45f), p.AwningCream, false);
        foreach (float x in new[] { -1.0f, 0.6f })
        foreach (float z in new[] { -0.58f, 0.58f })
            Box(boat, "Support", new Vector3(x, 0.62f, z), new Vector3(0.08f, 1.05f, 0.08f), p.Bamboo, false);
    }

    private static GameObject PlaceTree(string path, Transform parent, string name, Vector3 position, float yaw, float targetHeight, Palette p)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        foreach (var col in go.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string mName = mats[i].name.ToLowerInvariant();
                if (mName.Contains("foliage") || mName.Contains("leaves") || mName.Contains("leaf"))
                    mats[i] = p.TreeFoliage != null ? p.TreeFoliage : EnsureUrpMaterial(mats[i]);
                else if (mName.Contains("opaque") || mName.Contains("trunk") || mName.Contains("bark") || mName.Contains("tree") || mName.Contains("grass") || mName.Contains("flower") || mName.Contains("shrub"))
                    mats[i] = p.TreeTrunk != null ? p.TreeTrunk : EnsureUrpMaterial(mats[i]);
                else
                    mats[i] = EnsureUrpMaterial(mats[i]);
            }
            renderer.sharedMaterials = mats;
        }

        ScaleAndSnapToY(go, targetHeight, position.y);
        return go;
    }

    private static GameObject PlacePrefab(string path, Transform parent, string name, Vector3 position, float yaw,
        float targetHeight, float? snapSurfaceY, bool keepCollider, Palette p)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning("Optional prefab not found: " + path);
            return null;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (!keepCollider)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                col.enabled = false;
        }

        bool isRpg = path.Contains("RPGPP_LT");
        foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = (isRpg && p.RpgAtlas != null) ? p.RpgAtlas : EnsureUrpMaterial(mats[i]);
            renderer.sharedMaterials = mats;
        }

        ScaleAndSnapToY(go, targetHeight, snapSurfaceY);
        return go;
    }

    private static void ScaleAndSnapToY(GameObject go, float targetHeight, float? snapSurfaceY)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        if (targetHeight > 0.01f && bounds.size.y > 0.01f)
        {
            float scale = Mathf.Clamp(targetHeight / bounds.size.y, 0.05f, 30f);
            go.transform.localScale = Vector3.one * scale;
        }

        if (snapSurfaceY.HasValue)
        {
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            go.transform.position += Vector3.up * (snapSurfaceY.Value - bounds.min.y);
        }
    }

    private static Material EnsureUrpMaterial(Material mat)
    {
        if (mat == null) return null;
        string shaderName = mat.shader != null ? mat.shader.name : "";
        if (shaderName.StartsWith("Universal Render Pipeline/") || shaderName.StartsWith("Mueang Village/"))
            return mat;

        string key = mat.name + "_URP_V2";
        if (MaterialCache.TryGetValue(key, out var cached))
            return cached;

        string assetPath = MaterialFolder + "/" + SanitizeFileName(key) + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (existing != null)
        {
            MaterialCache[key] = existing;
            return existing;
        }

        var urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var copy = new Material(urpLit) { name = key };

        Texture tex = null;
        if (mat.HasProperty("_MainTex")) tex = mat.GetTexture("_MainTex");
        if (tex == null && mat.HasProperty("_BaseMap")) tex = mat.GetTexture("_BaseMap");
        if (tex != null) copy.SetTexture("_BaseMap", tex);

        string lower = mat.name.ToLowerInvariant();
        if (lower.Contains("bamboo"))
        {
            copy.SetColor("_BaseColor", new Color(0.55f, 0.74f, 0.42f));
            EnableAlphaClip(copy, 0.35f);
        }
        else if (lower.Contains("rice"))
        {
            copy.SetColor("_BaseColor", new Color(0.68f, 0.84f, 0.42f));
            EnableAlphaClip(copy, 0.30f);
        }
        else if (lower.Contains("leaf") || lower.Contains("leaves") || lower.Contains("foliage") || lower.Contains("bush"))
        {
            copy.SetColor("_BaseColor", new Color(0.45f, 0.70f, 0.36f));
            EnableAlphaClip(copy, 0.35f);
        }
        else if (lower.Contains("rock") || lower.Contains("cliff"))
        {
            copy.SetColor("_BaseColor", new Color(0.58f, 0.60f, 0.56f));
        }
        else if (mat.HasProperty("_Color"))
            copy.SetColor("_BaseColor", mat.GetColor("_Color"));
        else if (mat.HasProperty("_BaseColor"))
            copy.SetColor("_BaseColor", mat.GetColor("_BaseColor"));

        if (copy.HasProperty("_Smoothness"))
            copy.SetFloat("_Smoothness", 0.08f);

        AssetDatabase.CreateAsset(copy, assetPath);
        MaterialCache[key] = copy;
        return copy;
    }

    private static void EnableAlphaClip(Material mat, float cutoff)
    {
        if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
        if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.renderQueue = (int)RenderQueue.AlphaTest;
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

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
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
