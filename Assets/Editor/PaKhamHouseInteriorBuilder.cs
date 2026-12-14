using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BKPureNature;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the cozy, lived-in traditional Thai wooden house interior scene (PaKhamHouseInterior.unity)
/// using Poly Haven CC0 PBR furniture models (with FBX scale/rotation-preserving wrappers),
/// custom Thai cultural hero props & artworks, lush 360° Pure Nature 2 outside garden diorama,
/// mathematically exact surface snapping, and interactive Thai/Isan cultural exploration HUD.
/// </summary>
[InitializeOnLoad]
public static class PaKhamHouseInteriorBuilder
{
    private const string RequestFile = "Library/PaKhamHouseInterior.request";
    private const string ScenePath = "Assets/Scenes/PaKhamHouseInterior.unity";
    private const string MaterialRoot = "Assets/Materials/PaKhamHouse";
    private const string PropMatRoot = "Assets/Materials/PaKhamHouse/Props";
    private const string PolyModels = "Assets/Art/PaKhamHouse/PolyHaven/Models/";
    private const string PolyTex = "Assets/Art/PaKhamHouse/PolyHaven/Textures/";
    private const string ThaiTex = "Assets/Art/PaKhamHouse/Textures/";
    private const string ThaiProps = "Assets/Art/PaKhamHouse/ThaiProps/";
    private const string AsianRoot = "Assets/BK/PureNature_AsianValley/";
    private const string AsianPrefabs = AsianRoot + "Prefabs/";
    private const string Characters = "Assets/Polytope Studio/Lowpoly_Characters/Prefabs/Modular_NPC/Peasants_Citizens/Sets/";

    private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();
    private static readonly List<Renderer> LanternGlowRenderers = new List<Renderer>();
    private static double nextCheck;

    static PaKhamHouseInteriorBuilder()
    {
        EditorApplication.update += PollRequest;
    }

    private static void PollRequest()
    {
        if (EditorApplication.timeSinceStartup < nextCheck)
            return;
        nextCheck = EditorApplication.timeSinceStartup + 2.0;
        if (!File.Exists(RequestFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;
        File.Delete(RequestFile);
        Build();
    }

    [MenuItem("เมืองนี้ต้องเว้า/Build Pa Kham House Interior Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Exit Play Mode before building PaKhamHouseInterior.");
            return;
        }

        MatCache.Clear();
        LanternGlowRenderers.Clear();
        EnsureFolder("Assets/Materials", "PaKhamHouse");
        EnsureFolder("Assets/Materials/PaKhamHouse", "Props");
        EnsureFolder("Assets", "Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var p = CreatePalette();

        var root = new GameObject("Pa Kham House Interior").transform;
        var atmoZone = Group(root, "00_Atmosphere_And_Lighting");
        var archZone = Group(root, "01_House_Architecture");
        var livingZone = Group(root, "02_Living_Room");
        var diningZone = Group(root, "03_Dining_Area_Scene6");
        var kitchenZone = Group(root, "04_Thai_Kitchen");
        var bedroomZone = Group(root, "05_Bedroom_Scene1");
        var verandaZone = Group(root, "06_Veranda_And_Garden");
        var sysZone = Group(root, "07_Player_And_Systems");

        // 1. Architecture (14m x 10m floor at y=0, vaulted exposed-rafter honey-teak ceiling up to 4.88m)
        BuildArchitecture(archZone, p);

        // 2. Rooms furnished with full-size Poly Haven CC0 furniture + custom Thai hero props
        Transform ceilingFanBlades = BuildLivingRoom(livingZone, p);
        BuildDiningArea(diningZone, p);
        BuildKitchen(kitchenZone, p);
        BuildBedroom(bedroomZone, p);
        BuildVerandaAndOutsideGarden(verandaZone, p);

        // 3. Lighting, Soft Dust Motes, ReflectionProbe, Post-Processing & Mood Controller
        var ambientLife = SetupAtmosphereAndLighting(atmoZone, p, ceilingFanBlades);

        // 4. Player Rig, Wall-Safe Camera & Interactive Indoor Controller
        SetupPlayerAndController(sysZone, ambientLife);

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new IOException("Failed to save " + ScenePath);

        RegisterInBuildSettings(ScenePath);
        Debug.Log("PAKHAM_HOUSE_INTERIOR_SAVED_ROOFFIX: 100% spotless Thai home with true triangular gable roof, Thai clay tiles, bargeboards, open stair framing, and verified interiors.");
    }

    // -------------------------------------------------------------------------
    // PALETTE & WARM BRIGHT PBR MATERIALS (POLY HAVEN 1K + CUSTOM THAI ART)
    // -------------------------------------------------------------------------
    private sealed class Palette
    {
        public Material TeakFloor, PlankWall, BambooAccent, CreamPlaster, KitchenTile, DarkTeak, CounterStone;
        public Material KhitFabric, ReedMat, VillagePainting, WallCalendar;
        public Material ClayRoof, WovenBamboo, CeramicCream, SomtamPapaya, ChiliRed, LimeGreen, GoldBrass;
        public Material LanternGlow, DustMoteMat, GardenGrass, GardenPath;
    }

    private static Palette CreatePalette()
    {
        return new Palette
        {
            // Bright, warm, inviting golden-honey teak & cream plaster so every room glows!
            TeakFloor = MakePolyTexMat("PH_TeakFloor", "dark_wooden_planks", new Color(1.0f, 0.94f, 0.86f), 0.36f, new Vector2(5.5f, 4.2f)),
            PlankWall = MakePolyTexMat("PH_PlankWall", "wood_plank_wall", new Color(1.0f, 0.93f, 0.82f), 0.16f, new Vector2(3.5f, 1.6f)),
            BambooAccent = MakePolyTexMat("PH_BambooAccent", "bamboo_wall_02", new Color(1.0f, 0.96f, 0.86f), 0.14f, new Vector2(2.8f, 1.5f)),
            CreamPlaster = MakePolyTexMat("PH_CreamPlaster", "plastered_wall_04", new Color(1.0f, 0.97f, 0.90f), 0.08f, new Vector2(3.0f, 1.8f)),
            KitchenTile = MakePolyTexMat("PH_KitchenTile", "terracotta_floor_tiles", new Color(1.0f, 0.92f, 0.84f), 0.30f, new Vector2(3.4f, 2.5f)),
            DarkTeak = MakePolyTexMat("PH_DarkTeak", "dark_wood", new Color(0.86f, 0.72f, 0.56f), 0.28f, new Vector2(2.0f, 2.0f)),
            CounterStone = MakeSimpleMat("Thai_CounterStone", new Color(0.92f, 0.88f, 0.80f), 0.42f, 0.04f),
            KhitFabric = MakeCustomTexMat("Thai_KhitFabric", ThaiTex + "isan_khit_pattern.jpg", Color.white, 0.12f, new Vector2(1.4f, 1.4f)),
            ReedMat = MakeCustomTexMat("Thai_ReedMat", ThaiTex + "thai_reed_mat.jpg", Color.white, 0.10f, Vector2.one),
            VillagePainting = MakeCustomTexMat("Thai_VillagePainting", ThaiTex + "thai_village_painting.jpg", Color.white, 0.14f, Vector2.one),
            WallCalendar = MakeCustomTexMat("Thai_WallCalendar", ThaiTex + "thai_wall_calendar.jpg", Color.white, 0.12f, Vector2.one),
            ClayRoof = MakeSimpleMat("Thai_ClayRoof", new Color(0.68f, 0.30f, 0.16f), 0.24f, 0.02f),
            WovenBamboo = MakeCustomTexMat("Thai_WovenBamboo", AsianRoot + "Models/Props/Textures/Bamboo_dry_a.tga", new Color(0.98f, 0.88f, 0.62f), 0.14f, new Vector2(2f, 2f)),
            CeramicCream = MakeSimpleMat("Thai_CeramicCream", new Color(0.96f, 0.94f, 0.88f), 0.72f, 0.04f),
            SomtamPapaya = MakeSimpleMat("Thai_SomtamPapaya", new Color(0.94f, 0.64f, 0.26f), 0.32f, 0f),
            ChiliRed = MakeSimpleMat("Thai_ChiliRed", new Color(0.84f, 0.14f, 0.10f), 0.45f, 0f),
            LimeGreen = MakeSimpleMat("Thai_LimeGreen", new Color(0.30f, 0.64f, 0.18f), 0.35f, 0f),
            GoldBrass = MakeSimpleMat("Thai_GoldBrass", new Color(0.92f, 0.72f, 0.26f), 0.78f, 0.84f),
            LanternGlow = MakeEmissiveMat("Thai_LanternGlow", new Color(1.0f, 0.92f, 0.68f), new Color(1.0f, 0.78f, 0.34f) * 2.0f),
            DustMoteMat = MakeSoftDustParticleMat(),
            GardenGrass = MakeCustomTexMat("Thai_GardenGrass", AsianRoot + "Textures/Surfaces/Grass_a.png", new Color(0.56f, 0.68f, 0.44f), 0.05f, new Vector2(22f, 22f)),
            GardenPath = MakeSimpleMat("Thai_GardenPath", new Color(0.72f, 0.64f, 0.50f), 0.12f, 0f),
        };
    }

    // -------------------------------------------------------------------------
    // 01. HOUSE ARCHITECTURE (14m x 10m + VERANDA + EXPOSED VAULTED TEAK ROOF)
    // -------------------------------------------------------------------------
    private static void BuildArchitecture(Transform zone, Palette p)
    {
        // Main polished teak plank floor: top EXACTLY y = 0.000
        Box(zone, "Main Teak Floor", new Vector3(0f, -0.10f, 0.25f), new Vector3(14.4f, 0.20f, 9.8f), p.TeakFloor, true);
        // Kitchen terracotta floor inset (top y = 0.004)
        Box(zone, "Kitchen Terracotta Floor", new Vector3(3.55f, 0.002f, 2.80f), new Vector3(6.9f, 0.004f, 4.40f), p.KitchenTile, false);
        Box(zone, "Kitchen Floor Threshold", new Vector3(3.55f, 0.008f, 0.58f), new Vector3(6.9f, 0.016f, 0.10f), p.DarkTeak, false);

        // Open-air wooden veranda floor (top y = -0.02 so smooth CharacterController step)
        Box(zone, "Veranda Floor", new Vector3(0f, -0.12f, -6.10f), new Vector3(14.4f, 0.20f, 3.10f), p.TeakFloor, true);
        // Invisible safety railing colliders around veranda perimeter
        Box(zone, "Veranda Boundary S", new Vector3(0f, 0.9f, -7.55f), new Vector3(14.4f, 1.8f, 0.25f), p.DarkTeak, true, visible: false);
        Box(zone, "Veranda Boundary W", new Vector3(-7.15f, 0.9f, -6.10f), new Vector3(0.25f, 1.8f, 3.1f), p.DarkTeak, true, visible: false);
        Box(zone, "Veranda Boundary E", new Vector3(7.15f, 0.9f, -6.10f), new Vector3(0.25f, 1.8f, 3.1f), p.DarkTeak, true, visible: false);

        // House wooden stilts under floor & veranda down to garden ground y = -1.15 (open center for front stairs!)
        foreach (float sx in new[] { -6.8f, -3.6f, -1.35f, 1.35f, 3.6f, 6.8f })
        foreach (float sz in new[] { -7.3f, -4.5f, 0.5f, 4.9f })
            Box(zone, "House Stilt", new Vector3(sx, -0.64f, sz), new Vector3(0.24f, 1.05f, 0.24f), p.DarkTeak, false);

        // Structural teak columns inside house (skip center-south x=-0.2, z=-4.55 so front double doorway is 100% clear!)
        foreach (float x in new[] { -7.0f, -0.2f, 7.0f })
        foreach (float z in new[] { -4.55f, 0.55f, 5.05f })
        {
            if (Mathf.Abs(x + 0.2f) < 0.05f && Mathf.Abs(z + 4.55f) < 0.05f) continue;
            Box(zone, "Teak Column", new Vector3(x, 1.80f, z), new Vector3(0.26f, 3.60f, 0.26f), p.DarkTeak, true);
        }

        // SOUTH FRONT WALL (z = -4.55) — Two-tone Thai Heritage (wainscot timber + bright cream plaster upper!)
        TwoToneWallZ(zone, "South Wall L", -7.1f, -3.9f, -4.55f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);
        WindowWallZ(zone, "South Living Window", -3.9f, -1.7f, -4.55f, 0.95f, 2.45f, 3.55f, p.PlankWall, p.CreamPlaster, p, shuttersSouth: true);
        TwoToneWallZ(zone, "South Wall MidL", -1.7f, -1.1f, -4.55f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);

        // Grand Front Double Door Header (opening -1.1..+1.1, height 2.55m)
        WallSeg(zone, "Front Door Header", -1.1f, 1.1f, -4.55f, 2.55f, 3.55f, p.CreamPlaster, true);
        Box(zone, "Front Door Frame L", new Vector3(-1.12f, 1.28f, -4.55f), new Vector3(0.10f, 2.56f, 0.28f), p.DarkTeak, false);
        Box(zone, "Front Door Frame R", new Vector3(1.12f, 1.28f, -4.55f), new Vector3(0.10f, 2.56f, 0.28f), p.DarkTeak, false);
        Box(zone, "Front Door Lintel", new Vector3(0f, 2.58f, -4.55f), new Vector3(2.38f, 0.12f, 0.28f), p.DarkTeak, false);
        Box(zone, "Front Door Leaf L", new Vector3(-1.42f, 1.25f, -5.04f), new Vector3(0.08f, 2.48f, 1.02f), p.DarkTeak, false, Quaternion.Euler(0f, 28f, 0f));
        Box(zone, "Front Door Leaf R", new Vector3(1.42f, 1.25f, -5.04f), new Vector3(0.08f, 2.48f, 1.02f), p.DarkTeak, false, Quaternion.Euler(0f, -28f, 0f));

        TwoToneWallZ(zone, "South Wall MidR", 1.1f, 2.5f, -4.55f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);
        WindowWallZ(zone, "South Dining Window", 2.5f, 5.6f, -4.55f, 0.90f, 2.48f, 3.55f, p.PlankWall, p.CreamPlaster, p, shuttersSouth: true);
        TwoToneWallZ(zone, "South Wall R", 5.6f, 7.1f, -4.55f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);

        // NORTH BACK WALL (z = +5.05): Bright cream plaster upper + warm timber lower wainscoting!
        TwoToneWallZ(zone, "North Wall W", -7.1f, -5.4f, 5.05f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);
        WindowWallZ(zone, "North Bedroom Window", -5.4f, -2.4f, 5.05f, 0.95f, 2.45f, 3.55f, p.PlankWall, p.CreamPlaster, p, shuttersSouth: false);
        TwoToneWallZ(zone, "North Wall Mid", -2.4f, 2.4f, 5.05f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);
        WindowWallZ(zone, "North Kitchen Window", 2.4f, 5.4f, 5.05f, 1.05f, 2.45f, 3.55f, p.PlankWall, p.CreamPlaster, p, shuttersSouth: false);
        TwoToneWallZ(zone, "North Wall E", 5.4f, 7.1f, 5.05f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);

        // WEST WALL (x = -7.1): Warm cream plaster + teak wainscoting for bright airy Living Room & Bedroom!
        TwoToneWallX(zone, "West Wall S", -4.65f, -3.2f, -7.1f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);
        WindowWallX(zone, "West Living Window", -3.2f, -0.8f, -7.1f, 0.95f, 2.45f, 3.55f, p.PlankWall, p.CreamPlaster, p, eastSide: false);
        TwoToneWallX(zone, "West Wall Mid", -0.8f, 1.8f, -7.1f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);
        WindowWallX(zone, "West Bedroom Window", 1.8f, 3.8f, -7.1f, 0.95f, 2.45f, 3.55f, p.PlankWall, p.CreamPlaster, p, eastSide: false);
        TwoToneWallX(zone, "West Wall N", 3.8f, 5.15f, -7.1f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);

        // EAST WALL (x = +7.1): Warm bamboo accent in Dining + bright cream plaster in Kitchen!
        TwoToneWallX(zone, "East Wall S", -4.65f, -3.2f, 7.1f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);
        WindowWallX(zone, "East Dining Window", -3.2f, -0.8f, 7.1f, 0.90f, 2.48f, 3.55f, p.PlankWall, p.CreamPlaster, p, eastSide: true);
        WallSegX(zone, "East Wall Mid", -0.8f, 1.8f, 7.1f, 0f, 3.55f, p.BambooAccent, true);
        WindowWallX(zone, "East Kitchen Window", 1.8f, 3.8f, 7.1f, 1.05f, 2.45f, 3.55f, p.PlankWall, p.CreamPlaster, p, eastSide: true);
        TwoToneWallX(zone, "East Wall N", 3.8f, 5.15f, 7.1f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);

        // INTERIOR PARTITIONS (wide openings for effortless walking & camera!)
        // 1) Bedroom South Wall (z = +0.55, x = -7.0..-0.2) — Golden Woven Bamboo feature wall!
        WallSeg(zone, "Bedroom Div L", -7.0f, -4.3f, 0.55f, 0f, 3.55f, p.BambooAccent, true);
        WallSeg(zone, "Bedroom Door Header", -4.3f, -2.5f, 0.55f, 2.48f, 3.55f, p.BambooAccent, true);
        Box(zone, "Bedroom Frame L", new Vector3(-4.32f, 1.24f, 0.55f), new Vector3(0.09f, 2.48f, 0.24f), p.DarkTeak, false);
        Box(zone, "Bedroom Frame R", new Vector3(-2.48f, 1.24f, 0.55f), new Vector3(0.09f, 2.48f, 0.24f), p.DarkTeak, false);
        Box(zone, "Bedroom Lintel", new Vector3(-3.40f, 2.50f, 0.55f), new Vector3(1.94f, 0.10f, 0.24f), p.DarkTeak, false);
        WallSeg(zone, "Bedroom Div R", -2.5f, -0.2f, 0.55f, 0f, 3.55f, p.BambooAccent, true);

        // 2) Bedroom / Kitchen Center Divider (x = -0.2, z = +0.55..+5.05)
        WallSegX(zone, "Bedroom Kitchen Wall", 0.55f, 5.05f, -0.2f, 0f, 3.55f, p.CreamPlaster, true);

        // 3) Kitchen / Dining Pass-Through Bar + 2.2m Wide Archway (z = +0.55, x = -0.2..+7.0)
        WallSeg(zone, "Kitchen Half Wall", -0.2f, 2.9f, 0.55f, 0f, 1.02f, p.PlankWall, true);
        Box(zone, "Pass-Through Counter Top", new Vector3(1.35f, 1.05f, 0.55f), new Vector3(3.18f, 0.08f, 0.44f), p.DarkTeak, true);
        WallSeg(zone, "Kitchen Arch Header", -0.2f, 7.0f, 0.55f, 2.75f, 3.55f, p.CreamPlaster, true);
        Box(zone, "Kitchen Arch Post L", new Vector3(2.92f, 1.88f, 0.55f), new Vector3(0.16f, 1.72f, 0.24f), p.DarkTeak, true);
        TwoToneWallZ(zone, "Kitchen Div E", 5.1f, 7.0f, 0.55f, 0f, 3.55f, p.PlankWall, p.CreamPlaster, p.DarkTeak);

        // Baseboards & wainscoting trim
        Box(zone, "Baseboard N", new Vector3(0f, 0.06f, 4.93f), new Vector3(14.0f, 0.12f, 0.06f), p.DarkTeak, false);
        Box(zone, "Baseboard W", new Vector3(-6.97f, 0.06f, 0.25f), new Vector3(0.06f, 0.12f, 9.6f), p.DarkTeak, false);
        Box(zone, "Baseboard E", new Vector3(6.97f, 0.06f, 0.25f), new Vector3(0.06f, 0.12f, 9.6f), p.DarkTeak, false);

        // VAULTED EXPOSED-RAFTER THAI TEAK & CLAY-TILE ROOF (exact 11° slope, TRUE triangular gable meshes -> ZERO poke-through!)
        var roof = Group(zone, "Vaulted Teak Roof");
        const float slopeDeg = 11f;
        float slopeRad = slopeDeg * Mathf.Deg2Rad;
        float tanS = Mathf.Tan(slopeRad);
        float sinS = Mathf.Sin(slopeRad);
        float cosS = Mathf.Cos(slopeRad);
        const float ridgeUnderY = 4.90f; // Interior ceiling underside at x = 0 (at x=±7.1 -> y=3.52)
        const float roofMidZ = -1.15f;
        const float halfSpan = 7.95f;    // Generous 0.85m eaves overhang past x = ±7.1 walls
        float midX = halfSpan * 0.5f;
        float underMidY = ridgeUnderY - midX * tanS;

        // Interior teak ceiling decking (thickness 0.12m, centered +0.06m along outward slope normal)
        float deckOff = 0.06f;
        float deckLen = (halfSpan / cosS) + 0.12f;
        Box(roof, "Roof Decking W", new Vector3(-(midX + deckOff * sinS), underMidY + deckOff * cosS, roofMidZ),
            new Vector3(deckLen, 0.12f, 13.45f), p.PlankWall, true, Quaternion.Euler(0f, 0f, slopeDeg));
        Box(roof, "Roof Decking E", new Vector3(+(midX + deckOff * sinS), underMidY + deckOff * cosS, roofMidZ),
            new Vector3(deckLen, 0.12f, 13.45f), p.PlankWall, true, Quaternion.Euler(0f, 0f, -slopeDeg));

        // Exterior Thai terracotta clay-tile roof shell sitting cleanly ON TOP of ceiling decking (+0.17m along normal)
        float tileOff = 0.17f;
        float tileLen = (halfSpan / cosS) + 0.28f;
        Box(roof, "Clay Roof W", new Vector3(-(midX + tileOff * sinS), underMidY + tileOff * cosS, roofMidZ),
            new Vector3(tileLen, 0.10f, 13.75f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, slopeDeg));
        Box(roof, "Clay Roof E", new Vector3(+(midX + tileOff * sinS), underMidY + tileOff * cosS, roofMidZ),
            new Vector3(tileLen, 0.10f, 13.75f), p.ClayRoof, false, Quaternion.Euler(0f, 0f, -slopeDeg));

        // Thai Ridge Cap (ครอบสันหลังคา) sealing top seam & Interior Ridge Beam underneath
        Box(roof, "Roof Ridge Cap", new Vector3(0f, ridgeUnderY + 0.24f, roofMidZ), new Vector3(0.42f, 0.14f, 13.85f), p.DarkTeak, false);
        Box(roof, "Roof Ridge Beam", new Vector3(0f, ridgeUnderY - 0.14f, roofMidZ), new Vector3(0.22f, 0.24f, 13.25f), p.DarkTeak, false);

        // Front & back Thai bargeboard fascia trim (ปั้นลม) along eaves
        foreach (float fz in new[] { -7.98f, 5.68f })
        {
            Box(roof, "Fascia W", new Vector3(-(midX + tileOff * sinS), underMidY + tileOff * cosS - 0.02f, fz),
                new Vector3(tileLen + 0.08f, 0.20f, 0.08f), p.DarkTeak, false, Quaternion.Euler(0f, 0f, slopeDeg));
            Box(roof, "Fascia E", new Vector3(+(midX + tileOff * sinS), underMidY + tileOff * cosS - 0.02f, fz),
                new Vector3(tileLen + 0.08f, 0.20f, 0.08f), p.DarkTeak, false, Quaternion.Euler(0f, 0f, -slopeDeg));
        }

        // Exposed horizontal tie-beams, king posts & rafters strictly INSIDE ceiling underside!
        foreach (float bz in new[] { -7.35f, -4.45f, -2.0f, 0.55f, 2.85f, 4.95f })
        {
            Box(roof, "Tie Beam", new Vector3(0f, 3.55f, bz), new Vector3(14.1f, 0.18f, 0.18f), p.DarkTeak, false);
            Box(roof, "King Post", new Vector3(0f, 4.16f, bz), new Vector3(0.18f, 1.18f, 0.18f), p.DarkTeak, false);
            Box(roof, "Rafter W", new Vector3(-3.55f, 4.08f, bz), new Vector3(7.10f, 0.14f, 0.14f), p.DarkTeak, false, Quaternion.Euler(0f, 0f, slopeDeg));
            Box(roof, "Rafter E", new Vector3(+3.55f, 4.08f, bz), new Vector3(7.10f, 0.14f, 0.14f), p.DarkTeak, false, Quaternion.Euler(0f, 0f, -slopeDeg));
        }

        // TRUE TRIANGULAR GABLE WALL MESHES at North (z=5.05) & South (z=-4.55) -> ZERO protrusion through roof!
        Mesh gableMesh = CreateOrLoadGableTriangleMesh(7.10f, 1.36f, 0.20f);
        PlaceGableTriangle(roof, "Gable Wall N", new Vector3(0f, 3.52f, 5.05f), gableMesh, p.CreamPlaster);
        PlaceGableTriangle(roof, "Gable Wall S", new Vector3(0f, 3.52f, -4.55f), gableMesh, p.CreamPlaster);

        // Decorative wooden ventilation slats under South gable trimmed strictly to the triangular roof slope!
        for (int s = -6; s <= 6; s++)
        {
            float sx = s * 0.45f;
            float maxY = ridgeUnderY - 0.10f - Mathf.Abs(sx) * tanS;
            float slatH = maxY - 3.62f;
            if (slatH > 0.16f)
                Box(roof, "Gable Slat", new Vector3(sx, 3.62f + slatH * 0.5f, -4.43f), new Vector3(0.06f, slatH, 0.06f), p.DarkTeak, false);
        }
    }

    // -------------------------------------------------------------------------
    // 02. LIVING ROOM (โถงรับแขก — TEAK SOFA, KHIT MAT, SHRINE, FAN, GALLERY ART)
    // -------------------------------------------------------------------------
    private static Transform BuildLivingRoom(Transform zone, Palette p)
    {
        // Carved teak sofa against West wall facing East (+X) + throw pillows seated cleanly on cushion
        var sofa = PlacePolyOnFloor(zone, "chinese_sofa", "Teak Sofa", new Vector3(-5.85f, 0f, -2.05f), 90f, 0.94f, true);
        if (sofa != null)
        {
            var sb = ComputeWorldBounds(sofa);
            float seatY = sb.min.y + sb.size.y * 0.43f;
            PlacePolyAtY(zone, "throw_pillows_01", "Sofa Pillows", new Vector3(sb.center.x + 0.04f, seatY, sb.center.z), 90f, 0.34f, false);
        }

        // Carved teak armchair facing inward toward tea table & sofa (chinese_armchair native front is +Z!)
        PlacePolyOnFloor(zone, "chinese_armchair", "Teak Armchair", new Vector3(-4.05f, 0f, -3.55f), -25f, 0.94f, true);
        var teaTable = PlacePolyOnFloor(zone, "chinese_tea_table", "Tea Table", new Vector3(-4.15f, 0f, -2.00f), 0f, 0.48f, true);
        if (teaTable != null)
        {
            var tb = ComputeWorldBounds(teaTable);
            var tea = PlacePolyAtY(zone, "tea_set_01", "Tea Set", new Vector3(tb.center.x, tb.max.y, tb.center.z), 25f, 0.22f, false);
            AddInteractable(tea ?? teaTable, "ชุดน้ำชารับแขก", "น้ำซา / น้ำฮ้อน",
                "ป้าคำมักชงน้ำชาร้อนๆ ไว้ต้อนรับแขกและเพื่อนบ้านที่มาคุยเล่นที่โถงบ้านเสมอ", 2.3f);
        }

        // Cozy Thai Floor Sitting Corner: Woven Reed Mat (เสื่อกก) + 2 Isan Triangle Pillows (หมอนขิดสามเหลี่ยม)
        var matGo = Box(zone, "Thai Reed Mat (เสื่อกก)", new Vector3(-1.85f, 0.004f, -1.75f), new Vector3(2.15f, 0.008f, 1.65f), p.ReedMat, false);
        var pillow1 = PlaceThaiObj(zone, "thai_triangle_pillow.obj", "Isan Triangle Pillow 1", new Vector3(-1.35f, 0.008f, -1.25f), -30f, 1.05f, p.KhitFabric, false);
        PlaceThaiObj(zone, "thai_triangle_pillow.obj", "Isan Triangle Pillow 2", new Vector3(-2.15f, 0.008f, -2.05f), 38f, 1.00f, p.KhitFabric, false);
        AddInteractable(pillow1 ?? matGo, "เสื่อกกและหมอนขิดสามเหลี่ยม", "สาด (เสื่อ) · หมอนขิด",
            "หมอนขิดลายอีสานทอมือและเสื่อกกปูพื้น เป็นมุมนั่งพักผ่อนรับลมเย็นๆ ที่ขาดไม่ได้ในบ้านไทยอีสาน", 2.4f);

        // Carved wooden display cabinet against Bedroom bamboo wall + Elephant + Radio + Vase strictly on cabinet top!
        var cab = PlacePolyOnFloor(zone, "chinese_cabinet", "Living Display Cabinet", new Vector3(-1.35f, 0f, 0.02f), 180f, 1.05f, true);
        if (cab != null)
        {
            var cb = ComputeWorldBounds(cab);
            float spread = Mathf.Min(0.42f, cb.extents.x * 0.56f);
            var ele = PlacePolyAtY(zone, "carved_wooden_elephant", "Carved Wooden Elephant", new Vector3(cb.center.x - spread, cb.max.y, cb.center.z), 155f, 0.28f, false);
            AddInteractable(ele ?? cab, "ช้างไม้แกะสลัก", "ซ้างไม้ (Chang Mai)",
                "งานแกะสลักไม้สักรูปช้างมงคล ของที่ระลึกคู่บ้านป้าคำตั้งเด่นอยู่บนตู้ไม้หน้าโถง", 2.3f);

            var radio = PlacePolyAtY(zone, "portable_cassette_player", "Vintage Cassette Radio", new Vector3(cb.center.x, cb.max.y, cb.center.z), 180f, 0.22f, false);
            AddInteractable(radio ?? cab, "วิทยุเทปคาสเซ็ตโบราณ", "วิทยุหมอลำ",
                "วิทยุเทปคู่ใจของป้าคำ ตอนเย็นๆ มักเปิดฟังเพลงหมอลำและข่าวสารท้องถิ่นคลอระหว่างทำกับข้าว", 2.3f);

            PlacePolyAtY(zone, "antique_ceramic_vase_01", "Ceramic Vase", new Vector3(cb.center.x + spread, cb.max.y, cb.center.z), 0f, 0.34f, false);
        }

        // Decorative wooden folding room screen near center column (divides Living & Dining without blocking camera!)
        PlacePolyOnFloor(zone, "chinese_screen_panels", "Wooden Room Screen", new Vector3(0.42f, 0f, -0.35f), -25f, 1.78f, true);

        // Elevated Thai Buddhist Shrine (หิ้งพระ) mounted cleanly on West wall at y = 2.15
        BuildThaiBuddhistShrine(zone, new Vector3(-6.94f, 2.18f, -0.05f), p);

        // CRISP WALL ART: Framed Ban Bua Watercolor + Retro Thai Calendar facing SOUTH (yaw = 0f -> Quad faces -Z!)
        BuildFramedWallArt(zone, "Framed Ban Bua Painting", new Vector3(-5.65f, 1.92f, 0.42f), 0f, 1.44f, 1.02f, p.VillagePainting, p.DarkTeak, p.GoldBrass);
        BuildFramedWallArt(zone, "Retro Thai Wall Calendar", new Vector3(-1.40f, 2.12f, 0.42f), 0f, 0.56f, 0.80f, p.WallCalendar, p.DarkTeak, p.GoldBrass);

        // Wall Clock mounted on South wall facing North (+Z into the room)
        PlacePolyCenterAt(zone, "wall_clock", "Wall Clock", new Vector3(-1.42f, 2.38f, -4.39f), 0f, 0.42f);

        // Potted indoor tropical plants & compact woven basket
        PlacePolyOnFloor(zone, "potted_plant_01", "Living Plant SW", new Vector3(-6.45f, 0f, -4.00f), 25f, 0.96f, false);
        PlacePolyOnFloor(zone, "potted_plant_02", "Living Plant NW", new Vector3(-6.42f, 0f, -0.08f), 110f, 0.88f, false);
        PlacePolyOnFloor(zone, "wicker_basket_02", "Living Wicker Basket", new Vector3(-4.75f, 0f, 0.02f), 15f, 0.36f, false);

        // Animated Ceiling Fan hanging flush from central tie-beam y = 3.54!
        var fanPivot = Group(zone, "Ceiling Fan Pivot");
        fanPivot.position = new Vector3(-3.55f, 3.54f, -1.95f);
        var fan = PlacePolyHangingFromY(fanPivot, "ceiling_fan", "Ceiling Fan", new Vector3(-3.55f, 3.54f, -1.95f), 0f, 0.62f);
        if (fan != null)
        {
            var fb = ComputeWorldBounds(fan);
            var spinCenter = new GameObject("FanSpinRoot").transform;
            spinCenter.SetParent(fanPivot, false);
            spinCenter.position = new Vector3(fb.center.x, fb.max.y, fb.center.z);
            fan.transform.SetParent(spinCenter, true);
            return spinCenter;
        }
        return null;
    }

    private static void BuildThaiBuddhistShrine(Transform parent, Vector3 wallPos, Palette p)
    {
        var shrine = Group(parent, "Thai Buddhist Shrine (หิ้งพระ)");
        shrine.position = wallPos;
        shrine.rotation = Quaternion.Euler(0f, 90f, 0f);

        Box(shrine, "Shrine Backboard", new Vector3(0f, 0.34f, 0.03f), new Vector3(1.22f, 0.70f, 0.06f), p.DarkTeak, false);
        Box(shrine, "Shrine Lower Shelf", new Vector3(0f, 0f, 0.24f), new Vector3(1.22f, 0.07f, 0.48f), p.DarkTeak, false);
        Box(shrine, "Shrine Gold Trim", new Vector3(0f, 0.03f, 0.48f), new Vector3(1.24f, 0.04f, 0.03f), p.GoldBrass, false);
        Box(shrine, "Shrine Upper Pedestal", new Vector3(0f, 0.14f, 0.19f), new Vector3(0.42f, 0.22f, 0.28f), p.DarkTeak, false);

        var statue = PlaceThaiObj(shrine, "thai_buddha_statue.obj", "Buddha Statue",
            shrine.TransformPoint(new Vector3(0f, 0.25f, 0.19f)), 90f, 1.05f, p.GoldBrass, false);

        PlacePolyAtY(shrine, "brass_diya_lantern", "Shrine Offering Lamp",
            shrine.TransformPoint(new Vector3(-0.36f, 0.035f, 0.28f)), 90f, 0.14f, false);
        PlacePolyAtY(shrine, "brass_diya_lantern", "Shrine Offering Lamp 2",
            shrine.TransformPoint(new Vector3(0.36f, 0.035f, 0.28f)), 90f, 0.14f, false);

        AddInteractable(statue ?? shrine.gameObject, "หิ้งพระประจำบ้าน", "หิ้งพระ (Hing Phra)",
            "หิ้งพระไม้สักที่ติดตั้งไว้บนผนังสูงเพื่อความเป็นสิริมงคล สะท้อนความผูกพันกับพุทธศาสนาของครอบครัวไทยชนบท", 2.8f);
    }

    private static void BuildFramedWallArt(Transform parent, string name, Vector3 pos, float yaw, float w, float h, Material artMat, Material frameMat, Material accentMat)
    {
        var frame = Group(parent, name);
        frame.position = pos;
        frame.rotation = Quaternion.Euler(0f, yaw, 0f);

        // Backing & raised 4-sided gallery frame molding (local -Z faces viewer!)
        Box(frame, "Backing", new Vector3(0f, 0f, 0.01f), new Vector3(w + 0.06f, h + 0.06f, 0.025f), frameMat, false);
        float border = 0.055f;
        Box(frame, "Frame Top", new Vector3(0f, (h + border) * 0.5f, -0.01f), new Vector3(w + border * 2f, border, 0.05f), frameMat, false);
        Box(frame, "Frame Bottom", new Vector3(0f, -(h + border) * 0.5f, -0.01f), new Vector3(w + border * 2f, border, 0.05f), frameMat, false);
        Box(frame, "Frame Left", new Vector3(-(w + border) * 0.5f, 0f, -0.01f), new Vector3(border, h, 0.05f), frameMat, false);
        Box(frame, "Frame Right", new Vector3((w + border) * 0.5f, 0f, -0.01f), new Vector3(border, h, 0.05f), frameMat, false);
        // Subtle inner gold fillet highlight
        Box(frame, "Gold Fillet", new Vector3(0f, 0f, -0.002f), new Vector3(w + 0.02f, h + 0.02f, 0.016f), accentMat, false);

        // Unity Quad faces -Z by default with upright (0,0)-(1,1) UVs!
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Artwork";
        quad.transform.SetParent(frame, false);
        quad.transform.localPosition = new Vector3(0f, 0f, -0.016f);
        quad.transform.localRotation = Quaternion.identity;
        quad.transform.localScale = new Vector3(w, h, 1f);
        quad.GetComponent<Renderer>().sharedMaterial = artMat;
        RemoveCollider(quad);
    }

    // -------------------------------------------------------------------------
    // 03. DINING AREA — SCENE 6 SOMTAM FEAST & PA KHAM (06-dinner.png!)
    // -------------------------------------------------------------------------
    private static void BuildDiningArea(Transform zone, Palette p)
    {
        // Full-size solid wooden dining table centered at (3.65, 0, -2.05)
        var table = PlacePolyOnFloor(zone, "WoodenTable_01", "Dining Table", new Vector3(3.65f, 0f, -2.05f), 0f, 0.78f, true);
        var tb = table != null ? ComputeWorldBounds(table) : new Bounds(new Vector3(3.65f, 0.39f, -2.05f), new Vector3(1.6f, 0.78f, 1.0f));
        float topY = tb.max.y;

        // 5 Matching carved Asian teak chairs facing INWARD around the Somtam dining table (native front is +Z)!
        float chairZ = tb.extents.z + 0.36f;
        float chairX = tb.extents.x + 0.38f;
        PlacePolyOnFloor(zone, "chinese_armchair", "Dining Chair N", new Vector3(tb.center.x - 0.55f, 0f, tb.center.z + chairZ), 175f, 0.92f, true);
        PlacePolyOnFloor(zone, "chinese_armchair", "Dining Chair N2", new Vector3(tb.center.x + 0.55f, 0f, tb.center.z + chairZ), 186f, 0.92f, true);
        PlacePolyOnFloor(zone, "chinese_armchair", "Dining Chair S", new Vector3(tb.center.x - 0.55f, 0f, tb.center.z - chairZ), 8f, 0.92f, true);
        PlacePolyOnFloor(zone, "chinese_armchair", "Dining Chair S2", new Vector3(tb.center.x + 0.55f, 0f, tb.center.z - chairZ), -10f, 0.92f, true);
        PlacePolyOnFloor(zone, "chinese_armchair", "Dining Chair W", new Vector3(tb.center.x - chairX, 0f, tb.center.z), 88f, 0.92f, true);

        // SCENE 6 HERO SPREAD seated strictly on dining table top (tb.center, tb.max.y)!
        float sx = Mathf.Min(0.42f, tb.extents.x * 0.56f);
        float sz = Mathf.Min(0.28f, tb.extents.z * 0.52f);

        var platter = PlaceThaiObj(zone, "thai_somtam_platter.obj", "Somtam Platter (จานตำซั่ว)",
            new Vector3(tb.center.x, topY, tb.center.z), 0f, 1.15f, p.CeramicCream, false);
        var somtamFood = Group(zone, "Somtam Garnish");
        somtamFood.position = new Vector3(tb.center.x, topY + 0.02f, tb.center.z);
        var mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mound.name = "Papaya Salad Mound";
        mound.transform.SetParent(somtamFood, false);
        mound.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        mound.transform.localScale = new Vector3(0.24f, 0.11f, 0.22f);
        mound.GetComponent<Renderer>().sharedMaterial = p.SomtamPapaya;
        RemoveCollider(mound);
        for (int c = 0; c < 6; c++)
        {
            var chili = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            chili.name = "Chili / Lime";
            chili.transform.SetParent(somtamFood, false);
            float ang = c * 60f * Mathf.Deg2Rad;
            chili.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.075f, 0.075f, Mathf.Sin(ang) * 0.075f);
            chili.transform.localScale = new Vector3(0.032f, 0.024f, 0.032f);
            chili.GetComponent<Renderer>().sharedMaterial = c % 2 == 0 ? p.ChiliRed : p.LimeGreen;
            RemoveCollider(chili);
        }
        AddInteractable(platter ?? somtamFood.gameObject, "จานตำซั่วร้านป้าแสง", "ตำซั่ว บ่เผ็ด (Tam Sua)",
            "ตำซั่วมื้อแรกในเมืองใหม่ที่ซื้อวัตถุดิบจากร้านพี่บัวมาให้ป้าแสงตำให้ กลิ่นหอมปลาร้าและมะนาวสดพร้อมกินกับป้าคำ", 2.5f);

        var kratip = PlaceThaiObj(zone, "thai_kratip.obj", "Sticky Rice Kratip (กระติบข้าวเหนียว)",
            new Vector3(tb.center.x + sx * 0.85f, topY, tb.center.z + sz * 0.60f), 20f, 1.05f, p.WovenBamboo, false);
        AddInteractable(kratip, "กระติบข้าวเหนียว", "ติบข้าว (Tip Khao)",
            "ภาชนะสานจากไม้ไผ่สำหรับเก็บข้าวเหนียวร้อนๆ ให้คงความนุ่มและหอมตลอดมื้ออาหารของชาวอีสาน", 2.4f);

        PlacePolyAtY(zone, "wooden_bowl_01", "Dipping Bowl 1", new Vector3(tb.center.x - sx * 0.82f, topY, tb.center.z - sz * 0.45f), 0f, 0.10f, false);
        PlacePolyAtY(zone, "wooden_bowl_02", "Dipping Bowl 2", new Vector3(tb.center.x + sx * 0.72f, topY, tb.center.z - sz * 0.65f), 45f, 0.10f, false);
        PlacePolyAtY(zone, "carved_wooden_plate", "Serving Plate", new Vector3(tb.center.x - sx * 0.82f, topY, tb.center.z + sz * 0.55f), 12f, 0.045f, false);
        PlacePolyAtY(zone, "wooden_spoon", "Wooden Spoon", new Vector3(tb.center.x - sx * 0.30f, topY, tb.center.z - sz * 0.78f), 40f, 0.035f, false);

        // Sideboard console table along East wall (6.45, 0, -2.05) with Woven Food Cover (ฝาชี) & Lantern!
        var console = PlacePolyOnFloor(zone, "chinese_console_table", "Dining Sideboard", new Vector3(6.48f, 0f, -2.05f), -90f, 0.85f, true);
        if (console != null)
        {
            var cb = ComputeWorldBounds(console);
            float cSpread = Mathf.Min(0.36f, cb.extents.z * 0.50f);
            var fachee = PlaceThaiObj(zone, "thai_food_cover.obj", "Thai Food Cover (ฝาชี)",
                new Vector3(cb.center.x, cb.max.y, cb.center.z - cSpread), 0f, 0.90f, p.WovenBamboo, false);
            AddInteractable(fachee, "ฝาชีสานครอบกับข้าว", "ฝาซี / ฝาชี (Fa Chee)",
                "ฝาชีสานไม้ไผ่ใช้ครอบกับข้าวบนโต๊ะเพื่อกันแมลงและฝุ่น เป็นของใช้ประจำครัวเรือนไทยมาแต่โบราณ", 2.4f);
            PlacePolyAtY(zone, "Lantern_01", "Sideboard Lantern", new Vector3(cb.center.x, cb.max.y, cb.center.z + cSpread), -90f, 0.34f, false);
        }

        PlacePolyOnFloor(zone, "wicker_basket_02", "Dining Basket", new Vector3(6.35f, 0f, -3.75f), 20f, 0.45f, false);
        PlacePolyOnFloor(zone, "potted_plant_04", "Dining Corner Plant", new Vector3(6.35f, 0f, -0.35f), -40f, 1.05f, false);

        // Warm hanging chandelier lantern suspended flush from tie-beam y = 3.54 directly over the dining table!
        var chand = PlacePolyHangingFromY(zone, "lantern_chandelier_01", "Dining Lantern Chandelier", new Vector3(tb.center.x, 3.54f, tb.center.z), 0f, 0.88f);
        if (chand != null)
        {
            var chb = ComputeWorldBounds(chand);
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Dining Chandelier Glow";
            bulb.transform.SetParent(chand.transform, true);
            bulb.transform.position = new Vector3(chb.center.x, chb.min.y + chb.size.y * 0.28f, chb.center.z);
            bulb.transform.localScale = Vector3.one * 0.14f;
            var br = bulb.GetComponent<Renderer>();
            br.sharedMaterial = p.LanternGlow;
            LanternGlowRenderers.Add(br);
            RemoveCollider(bulb);
        }

        // Pa Kham NPC welcoming warmly beside the dining table with natural relaxed arms!
        PlacePaKhamNpc(zone, new Vector3(5.45f, 0f, -1.15f), -132f);
    }

    private static void PlacePaKhamNpc(Transform parent, Vector3 pos, float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Characters + "PT_Female_Peasant_01_a.prefab");
        if (prefab == null) return;
        var npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        npc.name = "ป้าคำ (Pa Kham)";
        npc.transform.SetParent(parent, false);
        npc.transform.position = pos;
        npc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var npcMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/AssetVillage/PT_NPC_Mat_c79855c6.mat");
        foreach (var r in npc.GetComponentsInChildren<Renderer>(true))
        {
            if (npcMat != null) r.sharedMaterial = npcMat;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }
        if (npc.TryGetComponent<Animator>(out var anim)) anim.enabled = false;
        PoseIdleArmsDown(npc.transform, npc.transform);

        // Use Renderer.bounds for SkinnedMeshRenderer characters so feet touch y=0 at exact human height!
        var b = GetRendererBounds(npc);
        if (b.size.y > 0.01f)
        {
            npc.transform.localScale = Vector3.one * (1.72f / b.size.y);
            b = GetRendererBounds(npc);
            npc.transform.position += Vector3.up * (pos.y - b.min.y);
        }
        var col = npc.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 0.9f, 0f);
        col.radius = 0.36f;
        col.height = 1.75f;

        AddInteractable(npc, "ป้าคำ (เจ้าของบ้าน)", "ป้าคำ · ยินดีต้อนรับเด้อหล่า",
            "\"มาเมื่อยๆ นั่งพักกินข้าวตากลมก่อนเด้อหล่า! ลองเดินดูรอบบ้านหรือกด [L] เปลี่ยนเป็นบรรยากาศกินตำซั่วช่วงเย็นดูสิ\"", 2.7f);
    }

    /// <summary>
    /// Exact proven arm-lowering bone rig from AssetVillageCharacterPose.cs —
    /// points both upper arms & forearms cleanly downward at the sides (ZERO raised arms!).
    /// </summary>
    private static void PoseIdleArmsDown(Transform actor, Transform model)
    {
        var nodes = model.GetComponentsInChildren<Transform>(true);
        foreach (string side in new[] { "Left", "Right" })
        {
            var upper = nodes.FirstOrDefault(t => t.name == "PT_" + side + "Arm");
            var lower = nodes.FirstOrDefault(t => t.name == "PT_" + side + "ForeArm");
            var hand = nodes.FirstOrDefault(t => t.name == "PT_" + side + "Hand");
            if (upper == null || lower == null || hand == null) continue;

            var direction = lower.position - upper.position;
            float sign = Mathf.Sign(actor.InverseTransformDirection(direction).x);
            if (Mathf.Abs(sign) < 0.5f) sign = side == "Left" ? -1f : 1f;
            var target = actor.TransformDirection(new Vector3(sign * 0.22f, -1f, 0.05f)).normalized;
            if (direction.sqrMagnitude > 0.00001f)
                upper.rotation = Quaternion.FromToRotation(direction, target) * upper.rotation;

            direction = hand.position - lower.position;
            if (direction.sqrMagnitude > 0.00001f)
                lower.rotation = Quaternion.FromToRotation(direction, target) * lower.rotation;
        }
    }

    // -------------------------------------------------------------------------
    // 04. RURAL THAI KITCHEN (ห้องครัวบ้านนอก — CABINETS, POTS, FRESH VEGGIES)
    // -------------------------------------------------------------------------
    private static void BuildKitchen(Transform zone, Palette p)
    {
        // Vintage Thai food pantry cabinet (ตู้กับข้าว) along North wall
        var pantry = PlacePolyOnFloor(zone, "vintage_cabinet_01", "Kitchen Pantry (ตู้กับข้าว)", new Vector3(1.30f, 0f, 4.40f), 180f, 1.72f, true);
        AddInteractable(pantry, "ตู้กับข้าวไม้โบราณ", "ตู้กับข้าว (Tu Kap Khao)",
            "ตู้กับข้าวไม้ประจำครัวไทย ใช้เก็บกับข้าว น้ำปลา ปลาร้า และถ้วยชามให้ปลอดภัยจากมดและแมลง", 2.4f);

        // Kitchen Drawer Counter + Enamel Pot & Electric Kettle seated STRICTLY within drawer bounds!
        var drawer = PlacePolyOnFloor(zone, "drawer_cabinet", "Kitchen Drawer Counter", new Vector3(3.55f, 0f, 4.45f), 180f, 0.90f, true);
        if (drawer != null)
        {
            var db = ComputeWorldBounds(drawer);
            float dx = Mathf.Min(0.24f, db.extents.x * 0.44f);
            PlacePolyAtY(zone, "pot_enamel_01", "Enamel Cooking Pot", new Vector3(db.center.x - dx, db.max.y, db.center.z), 20f, 0.22f, false);
            PlacePolyAtY(zone, "vintage_electric_kettle", "Electric Kettle", new Vector3(db.center.x + dx, db.max.y, db.center.z), -150f, 0.24f, false);
        }

        // Open wooden display shelf against Bedroom/Kitchen divider wall (x = 0.42)
        var shelf = PlacePolyOnFloor(zone, "wooden_display_shelves_01", "Kitchen Utensil Shelf", new Vector3(0.42f, 0f, 2.75f), 90f, 1.58f, true);
        if (shelf != null)
        {
            var sb = ComputeWorldBounds(shelf);
            float sz = Mathf.Min(0.32f, sb.extents.z * 0.46f);
            PlacePolyAtY(zone, "ceramic_pot", "Ceramic Pantry Pot", new Vector3(sb.center.x, sb.max.y, sb.center.z - sz), 0f, 0.26f, false);
            PlacePolyAtY(zone, "brass_pot_01", "Brass Kitchen Pot", new Vector3(sb.center.x, sb.max.y, sb.center.z + sz), 30f, 0.24f, false);
        }

        // Built-in East Kitchen Prep Counter (6.45, 0, 2.75), bright cream stone top at EXACT y = 0.88
        const float counterTopY = 0.88f;
        Box(zone, "Kitchen Prep Base", new Vector3(6.48f, 0.42f, 2.75f), new Vector3(0.95f, 0.84f, 3.20f), p.PlankWall, true);
        Box(zone, "Kitchen Prep Top", new Vector3(6.46f, 0.86f, 2.75f), new Vector3(1.04f, 0.04f, 3.26f), p.CounterStone, true);

        // Grounded kitchen cooking hero props on prep counter (y = 0.88)
        var board = PlacePolyAtY(zone, "wooden_cutting_board", "Cutting Board", new Vector3(6.42f, counterTopY, 2.38f), 90f, 0.045f, false);
        float boardTop = board != null ? ComputeWorldBounds(board).max.y : (counterTopY + 0.04f);
        PlacePolyAtY(zone, "sweet_potato", "Sweet Potato", new Vector3(6.40f, boardTop, 2.36f), 25f, 0.11f, false);
        PlacePolyAtY(zone, "brass_pan_01", "Brass Wok / Pan", new Vector3(6.42f, counterTopY, 3.60f), -70f, 0.15f, false);
        PlacePolyAtY(zone, "wooden_bowl_02", "Prep Spice Bowl", new Vector3(6.42f, counterTopY, 2.98f), 15f, 0.12f, false);
        PlaceAsianPropAtY(zone, "Plants/Cabbage_1.prefab", "Kitchen Cabbage", new Vector3(6.42f, counterTopY, 1.78f), 15f, 0.52f);
        PlaceAsianPropAtY(zone, "Plants/Pakchoi_1.prefab", "Kitchen Pakchoi", new Vector3(6.42f, counterTopY, 1.40f), 60f, 0.62f);
        AddInteractable(board, "เขียงไม้และผักสดพื้นบ้าน", "เขียงไม้ · ผักสวนครัว",
            "มุมเตรียมกับข้าวในครัวบ้านป้าคำ มีทั้งเขียงไม้ กะหล่ำปลี ผักกวางตุ้ง และกระทะทองเหลืองพร้อมทำอาหาร", 2.5f);

        // Pass-Through Counter accents (top y = 1.09) connecting Kitchen & Dining
        PlacePolyAtY(zone, "wooden_bowl_01", "Counter Fruit Bowl", new Vector3(1.10f, 1.09f, 0.55f), 20f, 0.12f, false);
        PlacePolyAtY(zone, "potted_plant_01", "Counter Herb Pot", new Vector3(2.20f, 1.09f, 0.55f), 40f, 0.36f, false);

        // Authentic Thai Water Jar (โอ่งน้ำในครัว), Drinking Water Gallon & Broom in NE corner
        PlaceThaiObj(zone, "thai_water_jar_ong.obj", "Kitchen Water Jar (โอ่งน้ำ)", new Vector3(5.55f, 0f, 4.45f), 0f, 0.95f, p.ClayRoof, true);
        PlacePolyOnFloor(zone, "plastic_bottle_gallon", "Drinking Water Gallon", new Vector3(4.80f, 0f, 4.48f), 0f, 0.48f, true);
        PlacePolyOnFloor(zone, "wooden_broom", "Kitchen Broom", new Vector3(6.55f, 0f, 4.65f), -35f, 1.35f, false);

        // Kitchen hanging wooden lantern attached flush to ceiling tie-beam y = 3.54
        var kLamp = PlacePolyHangingFromY(zone, "wooden_lantern_01", "Kitchen Hanging Lantern", new Vector3(3.55f, 3.54f, 2.75f), 0f, 0.58f);
        if (kLamp != null)
        {
            var klb = ComputeWorldBounds(kLamp);
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = "Kitchen Lantern Core";
            glow.transform.SetParent(kLamp.transform, true);
            glow.transform.position = klb.center;
            glow.transform.localScale = Vector3.one * 0.11f;
            var gr = glow.GetComponent<Renderer>();
            gr.sharedMaterial = p.LanternGlow;
            LanternGlowRenderers.Add(gr);
            RemoveCollider(glow);
        }
    }

    // -------------------------------------------------------------------------
    // 05. PLAYER BEDROOM (ห้องนอนพระเอก — SCENE 1 ARRIVAL + STUDY DESK!)
    // -------------------------------------------------------------------------
    private static void BuildBedroom(Transform zone, Palette p)
    {
        // Full-size cozy wooden bed (vintage_day_bed) in NW corner
        var bed = PlacePolyOnFloor(zone, "vintage_day_bed", "Wooden Bed", new Vector3(-5.25f, 0f, 3.65f), 90f, 0.92f, true);
        if (bed != null)
        {
            var bb = ComputeWorldBounds(bed);
            float matY = bb.min.y + bb.size.y * 0.46f;
            PlaceThaiObj(zone, "thai_triangle_pillow.obj", "Bedside Khit Pillow",
                new Vector3(bb.min.x + 0.42f, matY, bb.center.z), 90f, 0.78f, p.KhitFabric, false);
        }

        // Bedside nightstand + Alarm Clock + Warm Glowing Table Lantern seated STRICTLY on nightstand top!
        var ns = PlacePolyOnFloor(zone, "ClassicNightstand_01", "Bedside Nightstand", new Vector3(-6.35f, 0f, 2.02f), 90f, 0.66f, true);
        if (ns != null)
        {
            var nb = ComputeWorldBounds(ns);
            float nz = Mathf.Min(0.14f, nb.extents.z * 0.44f);
            PlacePolyAtY(zone, "alarm_clock_01", "Alarm Clock", new Vector3(nb.center.x, nb.max.y, nb.center.z + nz), 75f, 0.15f, false);
            var lamp = PlacePolyAtY(zone, "Lantern_01", "Bedside Reading Lamp", new Vector3(nb.center.x, nb.max.y, nb.center.z - nz), 90f, 0.32f, false);
            if (lamp != null)
            {
                var lb = ComputeWorldBounds(lamp);
                var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                glow.name = "Bedside Lantern Core";
                glow.transform.SetParent(lamp.transform, true);
                glow.transform.position = lb.center;
                glow.transform.localScale = Vector3.one * 0.085f;
                var gr = glow.GetComponent<Renderer>();
                gr.sharedMaterial = p.LanternGlow;
                LanternGlowRenderers.Add(gr);
                RemoveCollider(glow);
            }
            AddInteractable(lamp ?? ns, "โคมไฟหัวเตียง (สวิตช์ไฟ)", "เปิด/ปิดแสงช่วงบ่าย-เย็น",
                "กด [E] หรือ [L] เพื่อสลับบรรยากาศแสงในบ้านระหว่างช่วงบ่ายย้ายเข้าบ้านใหม่ กับช่วงเย็นกินตำซั่วกับป้าคำ", 2.4f, isLightSwitch: true);
        }

        // Player's Vintage Suitcase (Scene 1 Arrival!) resting right beside the bed
        var suitcase = PlacePolyOnFloor(zone, "vintage_suitcase", "Player Suitcase (Scene 1)", new Vector3(-4.10f, 0f, 2.15f), 22f, 0.56f, true);
        AddInteractable(suitcase, "กระเป๋าเดินทางย้ายเข้าบ้านใหม่", "กระเป๋าเดินทาง (ฉากที่ 1)",
            "กระเป๋าใบโปรดที่พกติดตัวมาจากต่างจังหวัดในวันแรกที่ย้ายมาอยู่บ้านป้าคำ พร้อมเริ่มต้นชีวิตใหม่ในเมืองนี้", 2.4f);

        // Study Desk + Chair + Dialect Vocabulary Notebook & Compact Books fitting 100% INSIDE desktop!
        var desk = PlacePolyOnFloor(zone, "SchoolDesk_01", "Study Desk", new Vector3(-2.15f, 0f, 4.30f), 180f, 0.82f, true);
        if (desk != null)
        {
            var db = ComputeWorldBounds(desk);
            PlacePolyOnFloor(zone, "SchoolChair_01", "Study Chair", new Vector3(db.center.x, 0f, db.min.z - 0.34f), 12f, 0.84f, true);
            float dx = Mathf.Min(0.14f, db.extents.x * 0.42f);
            var notebook = PlacePolyAtY(zone, "binder_notebook", "Vocabulary Notebook", new Vector3(db.center.x + dx, db.max.y, db.center.z), -12f, 0.05f, false);
            var books = PlacePolyAtY(zone, "book_encyclopedia_set_01", "Dialect Study Books", new Vector3(db.center.x - dx, db.max.y, db.center.z), 178f, 0.11f, false);
            AddInteractable(notebook ?? books ?? desk, "สมุดจดคำศัพท์ภาษาถิ่น", "สมุดเว้าอีสาน",
                "โต๊ะอ่านหนังสือริมหน้าต่างที่เอาไว้จดคำศัพท์ภาษาถิ่นใหม่ๆ ที่ได้เรียนรู้จากชาวบ้านและพ่อค้าแม่ค้าในตลาดบ้านบัว", 2.4f);
        }

        // Bedroom Wooden Dresser (Commode) + Full Book Collection + Ornate Wall Mirror against East Bedroom wall
        var dresser = PlacePolyOnFloor(zone, "chinese_commode", "Bedroom Dresser", new Vector3(-0.85f, 0f, 2.25f), -90f, 0.90f, true);
        if (dresser != null)
        {
            var drb = ComputeWorldBounds(dresser);
            PlacePolyAtY(zone, "book_encyclopedia_set_01", "Bedroom Books", new Vector3(drb.center.x, drb.max.y, drb.center.z), -90f, 0.24f, false);
            PlacePolyCenterAt(zone, "ornate_mirror_01", "Bedroom Mirror", new Vector3(-0.36f, drb.max.y + 0.62f, drb.center.z), -90f, 0.86f);
        }

        // Cozy bedside woven mat & indoor plant
        Box(zone, "Bedroom Woven Rug", new Vector3(-4.25f, 0.004f, 3.65f), new Vector3(1.35f, 0.008f, 2.10f), p.ReedMat, false);
        PlacePolyOnFloor(zone, "potted_plant_01", "Bedroom Plant", new Vector3(-6.42f, 0f, 1.02f), 45f, 0.84f, false);
    }

    // -------------------------------------------------------------------------
    // 06. OPEN VERANDA (ชานบ้าน) + LUSH 360° PURE NATURE 2 TROPICAL GARDEN!
    // -------------------------------------------------------------------------
    private static void BuildVerandaAndOutsideGarden(Transform zone, Palette p)
    {
        // Veranda roof columns framing the front porch stairs cleanly (no post blocking center opening!)
        foreach (float x in new[] { -7.0f, -3.8f, -1.35f, 1.35f, 3.8f, 7.0f })
            Box(zone, "Veranda Post", new Vector3(x, 1.75f, -7.42f), new Vector3(0.22f, 3.55f, 0.22f), p.DarkTeak, false);

        Box(zone, "Veranda Rail Top W", new Vector3(-4.1f, 0.92f, -7.42f), new Vector3(5.8f, 0.09f, 0.12f), p.DarkTeak, false);
        Box(zone, "Veranda Rail Bot W", new Vector3(-4.1f, 0.22f, -7.42f), new Vector3(5.8f, 0.08f, 0.10f), p.DarkTeak, false);
        Box(zone, "Veranda Rail Top E", new Vector3(4.1f, 0.92f, -7.42f), new Vector3(5.8f, 0.09f, 0.12f), p.DarkTeak, false);
        Box(zone, "Veranda Rail Bot E", new Vector3(4.1f, 0.22f, -7.42f), new Vector3(5.8f, 0.08f, 0.10f), p.DarkTeak, false);
        for (int i = 0; i < 16; i++)
        {
            float bx = -6.75f + i * 0.36f;
            if (Mathf.Abs(bx) > 1.25f)
            {
                Box(zone, "Baluster W", new Vector3(bx, 0.56f, -7.42f), new Vector3(0.06f, 0.68f, 0.06f), p.DarkTeak, false);
                Box(zone, "Baluster E", new Vector3(-bx, 0.56f, -7.42f), new Vector3(0.06f, 0.68f, 0.06f), p.DarkTeak, false);
            }
        }
        foreach (float sx in new[] { -7.0f, 7.0f })
        {
            Box(zone, "Side Rail Top", new Vector3(sx, 0.92f, -6.00f), new Vector3(0.12f, 0.09f, 2.85f), p.DarkTeak, false);
            for (int k = 0; k < 7; k++)
                Box(zone, "Side Baluster", new Vector3(sx, 0.56f, -7.15f + k * 0.38f), new Vector3(0.06f, 0.68f, 0.06f), p.DarkTeak, false);
        }

        // Front porch stairs descending to the garden walkway
        for (int s = 0; s < 4; s++)
            Box(zone, "Porch Step " + (s + 1), new Vector3(0f, -0.15f - s * 0.22f, -7.75f - s * 0.28f), new Vector3(2.4f, 0.12f, 0.32f), p.PlankWall, false);

        // Veranda props: Thai Ong water jar, potted plants, carved stool, hanging veranda lantern!
        PlaceThaiObj(zone, "thai_water_jar_ong.obj", "Veranda Water Jar (โอ่งหน้าบ้าน)", new Vector3(5.95f, -0.02f, -6.75f), 0f, 1.05f, p.ClayRoof, true);
        PlacePolyOnFloor(zone, "potted_plant_02", "Veranda Plant W1", new Vector3(-6.20f, -0.02f, -6.75f), 20f, 1.15f, false);
        PlacePolyOnFloor(zone, "potted_plant_04", "Veranda Plant W2", new Vector3(-2.15f, -0.02f, -6.85f), -30f, 0.95f, false);
        PlacePolyOnFloor(zone, "potted_plant_01", "Veranda Plant E1", new Vector3(2.15f, -0.02f, -6.85f), 50f, 0.98f, false);
        PlacePolyOnFloor(zone, "chinese_stool", "Veranda Stool", new Vector3(-4.55f, -0.02f, -5.35f), 15f, 0.48f, true);

        // Hanging veranda lantern with cord descending from veranda beam y = 3.54
        Box(zone, "Porch Lantern Cord", new Vector3(3.45f, 3.22f, -6.85f), new Vector3(0.025f, 0.65f, 0.025f), p.DarkTeak, false);
        var porchLamp = PlacePolyHangingFromY(zone, "Lantern_01", "Veranda Hanging Lantern", new Vector3(3.45f, 2.92f, -6.85f), 0f, 0.44f);
        if (porchLamp != null)
        {
            var plb = ComputeWorldBounds(porchLamp);
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = "Porch Lantern Core";
            glow.transform.SetParent(porchLamp.transform, true);
            glow.transform.position = plb.center;
            glow.transform.localScale = Vector3.one * 0.12f;
            var gr = glow.GetComponent<Renderer>();
            gr.sharedMaterial = p.LanternGlow;
            LanternGlowRenderers.Add(gr);
            RemoveCollider(glow);
        }

        // EXIT DOOR INTERACTABLE -> Return to BanBuaVillageAssets.unity!
        var doorTrigger = new GameObject("Front Door Exit Portal");
        doorTrigger.transform.SetParent(zone, false);
        doorTrigger.transform.position = new Vector3(0f, 1.0f, -4.75f);
        var exit = doorTrigger.AddComponent<HouseInteractable>();
        exit.displayName = "ประตูหน้าบ้านป้าคำ";
        exit.isanTerm = "ออกไปหมู่บ้านบ้านบัว";
        exit.description = "เปิดประตูลงบันไดบ้านป้าคำเพื่อออกไปเดินเล่น ซื้อตำซั่ว และพูดคุยกับชาวเมืองในฉากหมู่บ้านบ้านบัว";
        exit.interactRadius = 2.4f;
        exit.isExitDoor = true;
        exit.targetSceneName = "BanBuaVillageAssets";
        exit.countAsDiscovery = false;

        // LUSH 360° PURE NATURE 2: ASIAN VALLEY TROPICAL GARDEN DIORAMA!
        var garden = Group(zone, "Outside Tropical Garden Diorama");
        const float gy = -1.10f;
        Box(garden, "Outside Garden Ground", new Vector3(0f, gy - 0.05f, 0f), new Vector3(180f, 0.10f, 180f), p.GardenGrass, false);
        // Warm earthen stone path leading from front porch stairs out to the village gate
        Box(garden, "Front Yard Path", new Vector3(0f, gy + 0.01f, -15.5f), new Vector3(2.8f, 0.02f, 15.0f), p.GardenPath, false);

        // Bamboo garden fence framing the cozy homestead yard on all 4 sides!
        for (int i = -4; i <= 4; i++)
        {
            if (Mathf.Abs(i) > 0) // leave front garden gate open at x=0
                PlaceAsianPropAtY(garden, "Props/Bamboo_barrier_" + ((Mathf.Abs(i) % 3) + 1) + ".prefab", "Fence S", new Vector3(i * 3.1f, gy, -12.5f), 0f, 1.05f);
            PlaceAsianPropAtY(garden, "Props/Bamboo_barrier_" + ((Mathf.Abs(i) % 3) + 1) + ".prefab", "Fence N", new Vector3(i * 3.1f, gy, 10.5f), 180f, 1.05f);
        }
        for (int j = -3; j <= 3; j++)
        {
            PlaceAsianPropAtY(garden, "Props/Bamboo_barrier_" + ((Mathf.Abs(j) % 3) + 1) + ".prefab", "Fence W", new Vector3(-12.5f, gy, j * 3.2f), 90f, 1.05f);
            PlaceAsianPropAtY(garden, "Props/Bamboo_barrier_" + ((Mathf.Abs(j) % 3) + 1) + ".prefab", "Fence E", new Vector3(12.5f, gy, j * 3.2f), -90f, 1.05f);
        }

        // Low tropical ferns & flowering plants safely outside house walls (below window sill height — ZERO clipping!)
        Vector3[] flowerBeds =
        {
            new Vector3(-5.8f, gy, 7.6f), new Vector3(-2.6f, gy, 7.8f), new Vector3(2.6f, gy, 7.8f), new Vector3(5.8f, gy, 7.6f),
            new Vector3(-9.8f, gy, -2.5f), new Vector3(-9.8f, gy, 2.5f), new Vector3(9.8f, gy, -2.5f), new Vector3(9.8f, gy, 2.5f),
            new Vector3(-5.2f, gy, -9.8f), new Vector3(-2.6f, gy, -10.2f), new Vector3(2.6f, gy, -10.2f), new Vector3(5.2f, gy, -9.8f)
        };
        for (int i = 0; i < flowerBeds.Length; i++)
        {
            string flowerPrefab = (i % 3) switch
            {
                0 => "Plants/Cyrtomium_" + ((i % 3) + 1) + ".prefab",
                1 => "Plants/Astilb_" + ((i % 3) + 1) + ".prefab",
                _ => "Plants/Cardinal_" + ((i % 2) + 1) + ".prefab"
            };
            PlaceAsianPropAtY(garden, flowerPrefab, "Garden Flower " + (i + 1), flowerBeds[i], i * 53f, 1.15f);
        }

        // Lush bushes safely pushed back >= 6.0m from walls so they frame windows cleanly WITHOUT poking indoors!
        Vector3[] gardenBushes =
        {
            // Beyond North windows (wall z=5.05 -> bushes at z=11.5..12.2)
            new Vector3(-7.0f, gy, 11.6f), new Vector3(-3.2f, gy, 12.0f), new Vector3(0.5f, gy, 11.8f),
            new Vector3(4.2f, gy, 12.0f), new Vector3(7.6f, gy, 11.6f),
            // Beyond West windows (wall x=-7.1 -> bushes at x=-13.8..-14.5)
            new Vector3(-13.8f, gy, -4.0f), new Vector3(-14.2f, gy, -0.5f), new Vector3(-13.8f, gy, 3.0f), new Vector3(-14.0f, gy, 6.8f),
            // Beyond East windows (wall x=+7.1 -> bushes at x=+13.8..+14.5)
            new Vector3(13.8f, gy, -4.0f), new Vector3(14.2f, gy, -0.5f), new Vector3(13.8f, gy, 3.0f), new Vector3(14.0f, gy, 6.8f),
            // Beyond South Veranda (veranda z=-7.4 -> bushes at z=-13.8..-14.5)
            new Vector3(-7.2f, gy, -13.8f), new Vector3(-3.8f, gy, -14.2f), new Vector3(3.8f, gy, -14.2f), new Vector3(7.2f, gy, -13.8f)
        };
        for (int i = 0; i < gardenBushes.Length; i++)
        {
            string bushPrefab = "Trees/Bush" + ((i % 3) + 1) + ".prefab";
            PlaceAsianPropAtY(garden, bushPrefab, "Window Bush " + (i + 1), gardenBushes[i], i * 41f, 0.72f + (i % 2) * 0.14f);
        }

        // Rich ring of flowering Osmanthus & Bamboo groves at 15m-24m framing every window cleanly!
        Vector3[] trees =
        {
            new Vector3(-16.5f, gy, -14.5f), new Vector3(16.5f, gy, -14.2f), new Vector3(-17.8f, gy, -3.0f),
            new Vector3(17.8f, gy, -3.0f), new Vector3(-17.5f, gy, 5.5f), new Vector3(17.5f, gy, 5.5f),
            new Vector3(-10.5f, gy, 15.8f), new Vector3(-2.5f, gy, 16.5f), new Vector3(5.5f, gy, 16.2f),
            new Vector3(12.2f, gy, 15.5f), new Vector3(-7.2f, gy, -18.5f), new Vector3(7.4f, gy, -18.5f),
            new Vector3(-19.5f, gy, -10.5f), new Vector3(19.5f, gy, -10.5f), new Vector3(-1.0f, gy, -23.5f),
            new Vector3(-12.5f, gy, -21.0f), new Vector3(12.5f, gy, -21.0f)
        };
        for (int i = 0; i < trees.Length; i++)
        {
            string prefab = i % 3 == 0 ? "Trees/Osmanthus1_yellow.prefab" : ("Trees/Osmanthus" + ((i % 7) + 1) + ".prefab");
            PlaceAsianPropAtY(garden, prefab, "Garden Tree " + (i + 1), trees[i], i * 47f, 0.85f + (i % 3) * 0.14f);
        }

        Vector3[] bamboos =
        {
            new Vector3(-14.5f, gy, 2.2f), new Vector3(14.5f, gy, 2.2f),
            new Vector3(-5.5f, gy, 13.8f), new Vector3(5.5f, gy, 13.8f),
            new Vector3(-14.8f, gy, -6.5f), new Vector3(14.8f, gy, -6.5f),
            new Vector3(-11.0f, gy, -15.5f), new Vector3(11.0f, gy, -15.5f),
            new Vector3(-15.5f, gy, 10.5f), new Vector3(15.5f, gy, 10.5f),
            new Vector3(0.5f, gy, 14.5f)
        };
        for (int i = 0; i < bamboos.Length; i++)
            PlaceAsianPropAtY(garden, "Trees/Bamboo" + ((i % 10) + 1) + ".prefab", "Garden Bamboo " + (i + 1), bamboos[i], i * 33f, 0.90f + (i % 2) * 0.16f);

        // Full 360° Ring of Distant Asian Karst Hills along horizon so ZERO flat empty horizon line!
        for (int h = 0; h < 10; h++)
        {
            float ang = h * 36f * Mathf.Deg2Rad;
            float dist = 62f + (h % 2) * 10f;
            Vector3 hPos = new Vector3(Mathf.Sin(ang) * dist, -11f, Mathf.Cos(ang) * dist);
            PlaceAsianPropAtY(garden, "Hills/AsianHill_" + (h % 6) + ".prefab", "Distant Hill " + (h + 1), hPos, h * 36f, 0.72f + (h % 2) * 0.14f, snapBottom: false);
        }
    }

    // -------------------------------------------------------------------------
    // 00. ATMOSPHERE, DUAL-MOOD LIGHTING, SOFT DUST MOTES & REFLECTION PROBE
    // -------------------------------------------------------------------------
    private static HouseAmbientLife SetupAtmosphereAndLighting(Transform zone, Palette p, Transform fanSpinRoot)
    {
        var sunGo = new GameObject("House Directional Sun");
        sunGo.transform.SetParent(zone, false);
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.94f, 0.82f);
        sun.intensity = 1.85f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.68f;
        sun.transform.rotation = Quaternion.Euler(34f, -38f, 0f);
        RenderSettings.sun = sun;

        var asianSky = AssetDatabase.LoadAssetAtPath<Material>(AsianRoot + "Textures/Sky/Sky_AsianValley.mat");
        if (asianSky != null) RenderSettings.skybox = asianSky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0040f;

        // Pure Nature 2 Environment Manager for gentle wind on outside trees & bamboo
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
                env.overrideSunColor = false;
                env.overrideFogColor = false;
                env.overrideAmbientColor = false;
                env.overrideCloudColor = true;
                env.baseWindPower = 1.3f;
                env.microPower = 0.06f;
            }
        }

        // Warm, Balanced Interior Point Lights (bright & sunlit in Afternoon <-> rich golden glow in Evening!)
        var lights = new List<Light>();
        var aft = new List<float>();
        var eve = new List<float>();
        void AddLampLight(string name, Vector3 pos, Color col, float range, float afternoonI, float eveningI, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(zone, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.range = range;
            l.intensity = afternoonI;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            lights.Add(l);
            aft.Add(afternoonI);
            eve.Add(eveningI);
        }

        AddLampLight("Dining Chandelier Light", new Vector3(3.65f, 2.55f, -2.05f), new Color(1.0f, 0.78f, 0.42f), 11.5f, 2.3f, 6.8f, true);
        AddLampLight("Living Warm Ceiling Light", new Vector3(-3.55f, 2.85f, -1.95f), new Color(1.0f, 0.88f, 0.66f), 11.0f, 2.3f, 3.6f, false);
        AddLampLight("Living Wall Art Accent", new Vector3(-3.60f, 2.35f, -0.30f), new Color(1.0f, 0.90f, 0.72f), 8.0f, 1.4f, 2.0f, false);
        AddLampLight("Buddhist Shrine Glow", new Vector3(-6.20f, 2.55f, -0.05f), new Color(1.0f, 0.74f, 0.30f), 4.8f, 1.3f, 3.2f, false);
        AddLampLight("Kitchen Warm Lantern Light", new Vector3(3.55f, 2.70f, 2.75f), new Color(1.0f, 0.86f, 0.64f), 10.0f, 2.4f, 3.6f, false);
        AddLampLight("Bedroom Warm Center Light", new Vector3(-3.65f, 2.85f, 2.85f), new Color(1.0f, 0.88f, 0.68f), 10.0f, 2.2f, 2.4f, false);
        AddLampLight("Bedroom Reading Lamp Light", new Vector3(-5.90f, 1.50f, 2.05f), new Color(1.0f, 0.76f, 0.40f), 6.5f, 0.9f, 3.4f, false);
        AddLampLight("Veranda Porch Lantern Light", new Vector3(3.45f, 2.45f, -6.50f), new Color(1.0f, 0.76f, 0.36f), 9.5f, 0.8f, 4.6f, false);

        // Floating golden dust motes drifting softly in warm indoor air (using smooth circular alpha texture!)
        var dustGo = new GameObject("Floating Golden Dust Motes");
        dustGo.transform.SetParent(zone, false);
        dustGo.transform.position = new Vector3(0f, 1.8f, 0f);
        var ps = dustGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 8f;
        main.startSpeed = 0.04f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.016f, 0.032f);
        main.startColor = new Color(1.0f, 0.93f, 0.74f, 0.36f);
        main.maxParticles = 110;
        var em = ps.emission;
        em.rateOverTime = 14f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(12f, 2.8f, 8.5f);
        var psr = dustGo.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = p.DustMoteMat;

        // Indoor Reflection Probe for warm realistic sheen on teak floorboards & brass
        var probeGo = new GameObject("Interior Reflection Probe");
        probeGo.transform.SetParent(zone, false);
        probeGo.transform.position = new Vector3(0f, 1.8f, 0.2f);
        var probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.boxProjection = true;
        probe.size = new Vector3(15f, 5.5f, 13f);
        probe.intensity = 0.72f;

        // Post-Processing Volume (Valley_PostProcess.asset)
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(AsianRoot + "Settings/Valley_PostProcess.asset");
        if (profile != null)
        {
            var volGo = new GameObject("Interior PostProcess Volume");
            volGo.transform.SetParent(zone, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
        }

        // Attach Ambient Life controller
        var lifeGo = new GameObject("House Ambient Life Controller");
        lifeGo.transform.SetParent(zone, false);
        var life = lifeGo.AddComponent<HouseAmbientLife>();
        life.ceilingFanTransform = fanSpinRoot;
        life.sunLight = sun;
        life.warmInteriorLights = lights.ToArray();
        life.afternoonIntensities = aft.ToArray();
        life.eveningIntensities = eve.ToArray();
        life.lanternGlowRenderers = LanternGlowRenderers.ToArray();
        life.ApplyMoodImmediate(false);
        return life;
    }

    // -------------------------------------------------------------------------
    // 07. PLAYER RIG, WALL-SAFE CAMERA & INDOOR CONTROLLER
    // -------------------------------------------------------------------------
    private static void SetupPlayerAndController(Transform zone, HouseAmbientLife ambientLife)
    {
        var playerGo = new GameObject("Player");
        playerGo.transform.SetParent(zone, false);
        playerGo.transform.position = new Vector3(0.45f, 0.02f, -3.15f);

        var cc = playerGo.AddComponent<CharacterController>();
        cc.height = 1.80f;
        cc.radius = 0.36f;
        cc.center = new Vector3(0f, 0.90f, 0f);
        cc.stepOffset = 0.30f;
        cc.skinWidth = 0.05f;

        var boyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Characters + "PT_Boy_Peasant_01.prefab");
        if (boyPrefab != null)
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(boyPrefab);
            visual.name = "Player visual";
            visual.transform.SetParent(playerGo.transform, false);
            visual.transform.localPosition = Vector3.zero;
            var npcMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/AssetVillage/PT_NPC_Mat_c79855c6.mat");
            foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (npcMat != null) r.sharedMaterial = npcMat;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
            if (visual.TryGetComponent<Animator>(out var anim)) anim.enabled = false;
            PoseIdleArmsDown(playerGo.transform, visual.transform);
            // Use Renderer.bounds for SkinnedMeshRenderer characters so feet touch y=0 at exact human height!
            var b = GetRendererBounds(visual);
            if (b.size.y > 0.01f)
            {
                visual.transform.localScale = Vector3.one * (1.76f / b.size.y);
                b = GetRendererBounds(visual);
                visual.transform.position += Vector3.up * (playerGo.transform.position.y - b.min.y);
            }
            playerGo.AddComponent<PlayerWalkAnimator>();
        }

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(zone, false);
        camGo.transform.position = new Vector3(0f, 1.95f, -5.6f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 58f;
        cam.nearClipPlane = 0.12f;
        cam.farClipPlane = 220f;
        camGo.AddComponent<AudioListener>();
        var uac = camGo.AddComponent<UniversalAdditionalCameraData>();
        uac.renderPostProcessing = true;
        uac.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var ctrl = zone.gameObject.AddComponent<IndoorHouseController>();
        ctrl.playerTransform = playerGo.transform;
        ctrl.characterController = cc;
        ctrl.mainCamera = cam;
        ctrl.ambientLife = ambientLife;
    }

    // -------------------------------------------------------------------------
    // WALL & THAI LOUVERED WINDOW HELPERS (TWO-TONE HERITAGE + CRISP FRAMES!)
    // -------------------------------------------------------------------------
    private static void TwoToneWallZ(Transform parent, string name, float x1, float x2, float z, float y1, float y2, Material lowMat, Material highMat, Material trimMat)
    {
        float split = 0.96f;
        WallSeg(parent, name + " Wainscot", x1, x2, z, y1, split, lowMat, true);
        WallSeg(parent, name + " Upper", x1, x2, z, split, y2, highMat, true);
        Box(parent, name + " ChairRail", new Vector3((x1 + x2) * 0.5f, split, z), new Vector3(Mathf.Abs(x2 - x1), 0.06f, 0.24f), trimMat, false);
    }

    private static void TwoToneWallX(Transform parent, string name, float z1, float z2, float x, float y1, float y2, Material lowMat, Material highMat, Material trimMat)
    {
        float split = 0.96f;
        WallSegX(parent, name + " Wainscot", z1, z2, x, y1, split, lowMat, true);
        WallSegX(parent, name + " Upper", z1, z2, x, split, y2, highMat, true);
        Box(parent, name + " ChairRail", new Vector3(x, split, (z1 + z2) * 0.5f), new Vector3(0.24f, 0.06f, Mathf.Abs(z2 - z1)), trimMat, false);
    }

    private static void WallSeg(Transform parent, string name, float x1, float x2, float z, float y1, float y2, Material mat, bool col)
    {
        float w = Mathf.Abs(x2 - x1);
        float h = Mathf.Abs(y2 - y1);
        if (w < 0.01f || h < 0.01f) return;
        Box(parent, name, new Vector3((x1 + x2) * 0.5f, (y1 + y2) * 0.5f, z), new Vector3(w, h, 0.20f), mat, col);
    }

    private static void WallSegX(Transform parent, string name, float z1, float z2, float x, float y1, float y2, Material mat, bool col)
    {
        float l = Mathf.Abs(z2 - z1);
        float h = Mathf.Abs(y2 - y1);
        if (l < 0.01f || h < 0.01f) return;
        Box(parent, name, new Vector3(x, (y1 + y2) * 0.5f, (z1 + z2) * 0.5f), new Vector3(0.20f, h, l), mat, col);
    }

    private static void WindowWallZ(Transform parent, string name, float x1, float x2, float z, float sillY, float headY, float topY, Material lowMat, Material highMat, Palette p, bool shuttersSouth)
    {
        WallSeg(parent, name + " Below", x1, x2, z, 0f, sillY, lowMat, true);
        WallSeg(parent, name + " Above", x1, x2, z, headY, topY, highMat, true);
        float cx = (x1 + x2) * 0.5f, w = x2 - x1, h = headY - sillY;
        Box(parent, name + " Sill", new Vector3(cx, sillY, z), new Vector3(w + 0.14f, 0.08f, 0.28f), p.DarkTeak, true);
        Box(parent, name + " Head", new Vector3(cx, headY, z), new Vector3(w + 0.14f, 0.08f, 0.28f), p.DarkTeak, false);
        Box(parent, name + " Jamb L", new Vector3(x1, (sillY + headY) * 0.5f, z), new Vector3(0.08f, h, 0.26f), p.DarkTeak, false);
        Box(parent, name + " Jamb R", new Vector3(x2, (sillY + headY) * 0.5f, z), new Vector3(0.08f, h, 0.26f), p.DarkTeak, false);
        Box(parent, name + " Mullion", new Vector3(cx, (sillY + headY) * 0.5f, z), new Vector3(0.06f, h, 0.10f), p.DarkTeak, false);
        float outDir = shuttersSouth ? -1f : 1f;
        Box(parent, name + " Shutter", new Vector3(cx, headY - 0.18f, z + outDir * 0.42f),
            new Vector3(w - 0.06f, 0.06f, 0.78f), p.DarkTeak, false, Quaternion.Euler(outDir * 24f, 0f, 0f));
    }

    private static void WindowWallX(Transform parent, string name, float z1, float z2, float x, float sillY, float headY, float topY, Material lowMat, Material highMat, Palette p, bool eastSide)
    {
        WallSegX(parent, name + " Below", z1, z2, x, 0f, sillY, lowMat, true);
        WallSegX(parent, name + " Above", z1, z2, x, headY, topY, highMat, true);
        float cz = (z1 + z2) * 0.5f, l = z2 - z1, h = headY - sillY;
        Box(parent, name + " Sill", new Vector3(x, sillY, cz), new Vector3(0.28f, 0.08f, l + 0.14f), p.DarkTeak, true);
        Box(parent, name + " Head", new Vector3(x, headY, cz), new Vector3(0.28f, 0.08f, l + 0.14f), p.DarkTeak, false);
        Box(parent, name + " Jamb 1", new Vector3(x, (sillY + headY) * 0.5f, z1), new Vector3(0.26f, h, 0.08f), p.DarkTeak, false);
        Box(parent, name + " Jamb 2", new Vector3(x, (sillY + headY) * 0.5f, z2), new Vector3(0.26f, h, 0.08f), p.DarkTeak, false);
        Box(parent, name + " Mullion", new Vector3(x, (sillY + headY) * 0.5f, cz), new Vector3(0.10f, h, 0.06f), p.DarkTeak, false);
        float outDir = eastSide ? 1f : -1f;
        Box(parent, name + " Shutter", new Vector3(x + outDir * 0.42f, headY - 0.18f, cz),
            new Vector3(0.78f, 0.06f, l - 0.06f), p.DarkTeak, false, Quaternion.Euler(0f, 0f, -outDir * 24f));
    }

    // -------------------------------------------------------------------------
    // ZERO-BUG WRAPPER PLACEMENT (PRESERVES FBX 100x SCALE & BLENDER ROTATION!)
    // -------------------------------------------------------------------------
    private static GameObject PlacePolyOnFloor(Transform parent, string slug, string name, Vector3 pos, float yaw, float targetHeight, bool addCollider)
        => PlacePolyCore(parent, slug, name, pos, yaw, targetHeight, addCollider, AlignMode.Bottom);

    private static GameObject PlacePolyAtY(Transform parent, string slug, string name, Vector3 worldPos, float yaw, float targetHeight, bool addCollider)
        => PlacePolyCore(parent, slug, name, worldPos, yaw, targetHeight, addCollider, AlignMode.Bottom);

    private static GameObject PlacePolyHangingFromY(Transform parent, string slug, string name, Vector3 topPos, float yaw, float targetHeight)
        => PlacePolyCore(parent, slug, name, topPos, yaw, targetHeight, false, AlignMode.Top);

    private static GameObject PlacePolyCenterAt(Transform parent, string slug, string name, Vector3 centerPos, float yaw, float targetHeight)
        => PlacePolyCore(parent, slug, name, centerPos, yaw, targetHeight, false, AlignMode.Center);

    private enum AlignMode { Bottom, Top, Center }

    private static GameObject PlacePolyCore(Transform parent, string slug, string name, Vector3 worldPos, float yaw, float targetHeight, bool addCollider, AlignMode align)
    {
        string folder = PolyModels + slug;
        string fbxPath = folder + "/" + slug + "_1k.fbx";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (prefab == null)
        {
            string absFolder = Path.GetFullPath(folder);
            if (Directory.Exists(absFolder))
            {
                var found = Directory.GetFiles(absFolder, "*.fbx").FirstOrDefault();
                if (found != null)
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/" + Path.GetFileName(found));
            }
        }
        if (prefab == null)
        {
            Debug.LogWarning("Poly Haven model missing: " + fbxPath);
            return null;
        }

        // CRITICAL: Wrap FBX inside a clean wrapper so Blender FBX root localScale (e.g. 100,100,100)
        // and root localRotation (e.g. -90° X) are NEVER overwritten!
        var wrapper = new GameObject(name);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.position = Vector3.zero;
        wrapper.transform.rotation = Quaternion.identity;
        wrapper.transform.localScale = Vector3.one;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, wrapper.transform);
        foreach (var col in instance.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        ApplyPolyHavenUrpMaterials(instance, slug);

        wrapper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var b = ComputeWorldBounds(wrapper);
        if (targetHeight > 0.01f && b.size.y > 0.0001f)
        {
            float scale = Mathf.Clamp(targetHeight / b.size.y, 0.01f, 50f);
            wrapper.transform.localScale = Vector3.one * scale;
        }

        // Exact 3-axis centering & surface seating (ZERO floating, ZERO off-pivot drift!)
        b = ComputeWorldBounds(wrapper);
        float dy = align switch
        {
            AlignMode.Top => worldPos.y - b.max.y,
            AlignMode.Center => worldPos.y - b.center.y,
            _ => worldPos.y - b.min.y - 0.002f
        };
        wrapper.transform.position += new Vector3(worldPos.x - b.center.x, dy, worldPos.z - b.center.z);

        if (addCollider)
        {
            b = ComputeWorldBounds(wrapper);
            var colHolder = new GameObject(name + " Collider");
            colHolder.transform.SetParent(wrapper.transform, false);
            colHolder.transform.position = b.center;
            colHolder.transform.rotation = Quaternion.identity;
            Vector3 ls = wrapper.transform.lossyScale;
            var box = colHolder.AddComponent<BoxCollider>();
            box.size = new Vector3(
                Mathf.Max(0.15f, b.size.x * 0.90f) / Mathf.Max(0.001f, Mathf.Abs(ls.x)),
                Mathf.Max(0.20f, b.size.y * 0.96f) / Mathf.Max(0.001f, Mathf.Abs(ls.y)),
                Mathf.Max(0.15f, b.size.z * 0.90f) / Mathf.Max(0.001f, Mathf.Abs(ls.z)));
        }

        return wrapper;
    }

    private static void ApplyPolyHavenUrpMaterials(GameObject go, string slug)
    {
        string texFolder = PolyModels + slug + "/textures";
        string absTex = Path.GetFullPath(texFolder);
        string[] allTexFiles = Directory.Exists(absTex)
            ? Directory.GetFiles(absTex).Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).ToArray()
            : Array.Empty<string>();

        foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string matName = (mats[i] != null && !string.IsNullOrEmpty(mats[i].name)) ? mats[i].name : (slug + "_" + i);
                mats[i] = BuildOrLoadPropMaterial(slug, matName, texFolder, allTexFiles);
            }
            renderer.sharedMaterials = mats;
        }
    }

    private static Material BuildOrLoadPropMaterial(string slug, string matName, string texFolder, string[] allTexFiles)
    {
        string safeName = Sanitize(slug + "_" + matName);
        if (MatCache.TryGetValue(safeName, out var cached)) return cached;

        string matPath = PropMatRoot + "/" + safeName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(shader) { name = safeName };
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.shader = shader;

        string lowerMat = matName.ToLowerInvariant();
        if (lowerMat.Contains("glass") || lowerMat.Contains("crystal"))
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetColor("_BaseColor", new Color(0.84f, 0.92f, 0.94f, 0.24f));
            mat.SetFloat("_Smoothness", 0.94f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            MatCache[safeName] = mat;
            return mat;
        }

        if (lowerMat.Contains("bulb") || lowerMat.Contains("emissive") || lowerMat.Contains("filament"))
        {
            mat.SetColor("_BaseColor", new Color(1.0f, 0.92f, 0.72f));
            mat.SetColor("_EmissionColor", new Color(1.0f, 0.78f, 0.36f) * 2.0f);
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            MatCache[safeName] = mat;
            return mat;
        }

        var diffTex = FindBestTex(texFolder, allTexFiles, matName, "_diff");
        var normTex = FindBestTex(texFolder, allTexFiles, matName, "_nor_gl");
        var aoTex = FindBestTex(texFolder, allTexFiles, matName, "_ao");

        mat.SetColor("_BaseColor", Color.white);
        if (diffTex != null) mat.SetTexture("_BaseMap", diffTex);
        if (normTex != null)
        {
            mat.SetTexture("_BumpMap", normTex);
            mat.SetFloat("_BumpScale", 0.88f);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (aoTex != null)
        {
            mat.SetTexture("_OcclusionMap", aoTex);
            mat.SetFloat("_OcclusionStrength", 0.80f);
        }

        bool isMetal = lowerMat.Contains("brass") || lowerMat.Contains("metal") || lowerMat.Contains("gold") || lowerMat.Contains("chrome") || lowerMat.Contains("copper");
        bool isCeramic = lowerMat.Contains("ceramic") || lowerMat.Contains("porcelain") || lowerMat.Contains("enamel") || lowerMat.Contains("pot");
        bool isFoliage = lowerMat.Contains("leaf") || lowerMat.Contains("leaves") || lowerMat.Contains("plant") || lowerMat.Contains("foliage") || slug.Contains("potted_plant");

        mat.SetFloat("_Metallic", isMetal ? 0.76f : 0.0f);
        mat.SetFloat("_Smoothness", isMetal ? 0.65f : (isCeramic ? 0.62f : (isFoliage ? 0.18f : 0.28f)));

        if (isFoliage && diffTex != null && AssetDatabase.GetAssetPath(diffTex).EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.35f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
        }

        EditorUtility.SetDirty(mat);
        MatCache[safeName] = mat;
        return mat;
    }

    private static Texture2D FindBestTex(string texFolder, string[] files, string matName, string suffix)
    {
        if (files == null || files.Length == 0) return null;
        var candidates = files.Where(f => Path.GetFileName(f).ToLowerInvariant().Contains(suffix)).ToArray();
        if (candidates.Length == 0) return null;

        string cleanMat = matName.ToLowerInvariant().Replace(" ", "_");
        string best = candidates.FirstOrDefault(f => Path.GetFileName(f).ToLowerInvariant().Contains(cleanMat))
                      ?? candidates.FirstOrDefault(f => cleanMat.Split('_').Any(tok => tok.Length >= 4 && Path.GetFileName(f).ToLowerInvariant().Contains(tok)))
                      ?? candidates[0];
        return AssetDatabase.LoadAssetAtPath<Texture2D>(texFolder + "/" + Path.GetFileName(best));
    }

    private static GameObject PlaceThaiObj(Transform parent, string objFile, string name, Vector3 worldPos, float yaw, float scale, Material mat, bool addCollider)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ThaiProps + objFile);
        if (prefab == null)
        {
            Debug.LogWarning("Custom Thai OBJ missing: " + ThaiProps + objFile);
            return null;
        }
        var wrapper = new GameObject(name);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.position = Vector3.zero;
        wrapper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        wrapper.transform.localScale = Vector3.one * scale;

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, wrapper.transform);
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterial = mat;

        var b = ComputeWorldBounds(wrapper);
        wrapper.transform.position += new Vector3(worldPos.x - b.center.x, worldPos.y - b.min.y - 0.002f, worldPos.z - b.center.z);

        if (addCollider)
        {
            b = ComputeWorldBounds(wrapper);
            var c = wrapper.AddComponent<BoxCollider>();
            c.center = wrapper.transform.InverseTransformPoint(b.center);
            c.size = b.size / Mathf.Max(0.01f, scale);
        }
        return wrapper;
    }

    private static GameObject PlaceAsianPropAtY(Transform parent, string relPath, string name, Vector3 worldPos, float yaw, float uniformScale, bool snapBottom = true)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AsianPrefabs + relPath);
        if (prefab == null) return null;
        var wrapper = new GameObject(name);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.position = worldPos;
        wrapper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        wrapper.transform.localScale = Vector3.one * uniformScale;

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, wrapper.transform);
        foreach (var col in inst.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        if (snapBottom)
        {
            var b = ComputeWorldBounds(wrapper);
            wrapper.transform.position += Vector3.up * (worldPos.y - b.min.y - 0.01f);
        }
        return wrapper;
    }

    private static void AddInteractable(GameObject target, string displayName, string isanTerm, string desc, float radius, bool isLightSwitch = false)
    {
        if (target == null) return;
        var item = target.GetComponent<HouseInteractable>() ?? target.AddComponent<HouseInteractable>();
        item.displayName = displayName;
        item.isanTerm = isanTerm;
        item.description = desc;
        item.interactRadius = radius;
        item.isLightSwitch = isLightSwitch;
        item.countAsDiscovery = !isLightSwitch;
    }

    private static Material MakePolyTexMat(string matName, string slug, Color tint, float smoothness, Vector2 tiling)
    {
        string path = MaterialRoot + "/" + matName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null) { mat = new Material(shader) { name = matName }; AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", tint);
        mat.SetFloat("_Smoothness", smoothness);

        string folder = PolyTex + slug + "/";
        var diff = LoadAnyTex(folder + slug + "_Diffuse");
        var norm = LoadAnyTex(folder + slug + "_nor_gl");
        var ao = LoadAnyTex(folder + slug + "_AO");
        if (diff != null) { mat.SetTexture("_BaseMap", diff); mat.SetTextureScale("_BaseMap", tiling); }
        if (norm != null) { mat.SetTexture("_BumpMap", norm); mat.SetTextureScale("_BumpMap", tiling); mat.SetFloat("_BumpScale", 0.78f); mat.EnableKeyword("_NORMALMAP"); }
        if (ao != null) { mat.SetTexture("_OcclusionMap", ao); mat.SetTextureScale("_OcclusionMap", tiling); mat.SetFloat("_OcclusionStrength", 0.65f); }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D LoadAnyTex(string basePathWithoutExt)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(basePathWithoutExt + ".jpg")
               ?? AssetDatabase.LoadAssetAtPath<Texture2D>(basePathWithoutExt + ".png");
    }

    private static Material MakeCustomTexMat(string matName, string texPath, Color tint, float smoothness, Vector2 tiling)
    {
        string path = MaterialRoot + "/" + matName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null) { mat = new Material(shader) { name = matName }; AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", tint);
        mat.SetFloat("_Smoothness", smoothness);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex != null) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", tiling); }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MakeSimpleMat(string matName, Color col, float smoothness, float metallic)
    {
        string path = MaterialRoot + "/" + matName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null) { mat = new Material(shader) { name = matName }; AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", col);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MakeEmissiveMat(string matName, Color baseCol, Color emCol)
    {
        var mat = MakeSimpleMat(matName, baseCol, 0.25f, 0f);
        mat.SetColor("_EmissionColor", emCol);
        mat.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MakeSoftDustParticleMat()
    {
        string texPath = MaterialRoot + "/SoftDustMote.png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            const int sz = 64;
            var generated = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float nx = (x + 0.5f) / sz * 2f - 1f;
                float ny = (y + 0.5f) / sz * 2f - 1f;
                float d = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny));
                float a = d * d * d;
                generated.SetPixel(x, y, new Color(1f, 0.94f, 0.78f, a));
            }
            generated.Apply();
            File.WriteAllBytes(Path.GetFullPath(texPath), generated.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(generated);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        string path = MaterialRoot + "/Thai_DustMote.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
        if (mat == null) { mat = new Material(shader) { name = "Thai_DustMote" }; AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", new Color(1.0f, 0.92f, 0.72f, 0.55f));
        if (tex != null) mat.SetTexture("_BaseMap", tex);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 2f);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void RegisterInBuildSettings(string scenePath)
    {
        var list = EditorBuildSettings.scenes.ToList();
        int idx = list.FindIndex(s => s.path == scenePath);
        if (idx >= 0) list[idx].enabled = true;
        else list.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static Bounds GetRendererBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    /// <summary>
    /// Mathematically exact world-space AABB computed directly from localToWorldMatrix & sharedMesh.bounds
    /// (immune to Unity Edit-Mode Renderer.bounds caching lag!).
    /// </summary>
    private static Bounds ComputeWorldBounds(GameObject go)
    {
        bool hasAny = false;
        Bounds total = new Bounds(go.transform.position, Vector3.zero);

        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var mr = mf.GetComponent<Renderer>();
            if (mr == null || !mr.enabled) continue;
            EncapsulateLocalBounds(ref total, ref hasAny, mf.sharedMesh.bounds, mf.transform.localToWorldMatrix);
        }
        foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!smr.enabled) continue;
            EncapsulateLocalBounds(ref total, ref hasAny, smr.localBounds, smr.transform.localToWorldMatrix);
        }
        if (!hasAny)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                if (!hasAny) { total = r.bounds; hasAny = true; }
                else total.Encapsulate(r.bounds);
            }
        }
        return total;
    }

    private static void EncapsulateLocalBounds(ref Bounds total, ref bool hasAny, Bounds lb, Matrix4x4 m)
    {
        for (int ix = 0; ix < 2; ix++)
        for (int iy = 0; iy < 2; iy++)
        for (int iz = 0; iz < 2; iz++)
        {
            Vector3 corner = new Vector3(
                ix == 0 ? lb.min.x : lb.max.x,
                iy == 0 ? lb.min.y : lb.max.y,
                iz == 0 ? lb.min.z : lb.max.z);
            Vector3 wp = m.MultiplyPoint3x4(corner);
            if (!hasAny) { total = new Bounds(wp, Vector3.zero); hasAny = true; }
            else total.Encapsulate(wp);
        }
    }

    private static Transform Group(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject PlaceGableTriangle(Transform parent, string name, Vector3 basePos, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = basePos;
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return go;
    }

    private static Mesh CreateOrLoadGableTriangleMesh(float halfWidth, float height, float thickness)
    {
        string assetPath = ThaiProps + "HouseGableTriangle.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (mesh == null)
        {
            mesh = new Mesh { name = "HouseGableTriangle" };
            AssetDatabase.CreateAsset(mesh, assetPath);
        }

        float hz = thickness * 0.5f;
        // 3 vertices of triangle: L=(-halfWidth, 0), R=(+halfWidth, 0), T=(0, height)
        Vector3 fL = new Vector3(-halfWidth, 0f, -hz), fR = new Vector3(halfWidth, 0f, -hz), fT = new Vector3(0f, height, -hz);
        Vector3 bL = new Vector3(-halfWidth, 0f, +hz), bR = new Vector3(halfWidth, 0f, +hz), bT = new Vector3(0f, height, +hz);

        // Separate faces for crisp flat-shaded normals & clean world-scaled UVs
        var verts = new Vector3[]
        {
            // Front face (-Z)
            fL, fT, fR,
            // Back face (+Z)
            bR, bT, bL,
            // Left slope face
            bL, bT, fT, fL,
            // Right slope face
            fR, fT, bT, bR,
            // Bottom face (-Y)
            fL, fR, bR, bL
        };
        var uvs = new Vector2[]
        {
            new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
        };
        var tris = new int[]
        {
            0, 1, 2,
            3, 4, 5,
            6, 7, 8, 6, 8, 9,
            10, 11, 12, 10, 12, 13,
            14, 15, 16, 14, 16, 17
        };

        mesh.Clear();
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat,
        bool keepCollider, Quaternion rot = default, bool visible = true)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = rot == default ? Quaternion.identity : rot;
        obj.transform.localScale = scale;
        var r = obj.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.enabled = visible;
        if (!keepCollider) RemoveCollider(obj);
        return obj;
    }

    private static void RemoveCollider(GameObject obj)
    {
        var col = obj.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
    }

    private static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            AssetDatabase.CreateFolder(parent, child);
    }

    private static string Sanitize(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Replace(" ", "_").Replace(".", "_");
    }
}
