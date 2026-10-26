using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public static class MarketSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/BanBuaMarket.unity";

    [MenuItem("เมืองนี้ต้องเว้า/Open Main Scene")]
    public static void OpenMainScene()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath);
    }

    [MenuItem("เมืองนี้ต้องเว้า/Create Main Scene (if missing)")]
    public static void CreateMainScene()
    {
        if (File.Exists(ScenePath)) { Debug.Log("Main scene already exists; preserving scene edits."); return; }
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var systems = new GameObject("Market Systems");
        var world = systems.AddComponent<PlayerAndWorldController>();
        world.BuildWorld();
        var speech = systems.AddComponent<OfflineOnnxSpeech>();
        var shop = systems.AddComponent<ShopDemoController>();
        shop.BuildUI(systems.transform, speech, world);
        systems.AddComponent<MarketSceneController>();
        world.ShopNpc.parent.name = "Village Market";
        world.FollowCamera.name = "Player Camera";
        Vector3 target = world.PlayerTransform.position + new Vector3(0, 1.25f, 0);
        world.FollowCamera.transform.position = target - Quaternion.Euler(15, 0, 0) * Vector3.forward * 5.5f;
        world.FollowCamera.transform.LookAt(target);
        new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        var sun = UnityEngine.Object.FindAnyObjectByType<Light>();
        sun.name = "Afternoon Sun";
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.65f, 0.69f, 0.74f);
        var setting = new GameObject("Shop Structure").transform;
        Material wood = Material("Timber", new Color(0.36f, 0.21f, 0.12f));
        Material roof = Material("Canopy", new Color(0.7f, 0.25f, 0.15f));
        Material path = Material("Walkway", new Color(0.7f, 0.62f, 0.46f));
        Cube(setting, "Path to shop", new Vector3(0, 0.015f, -3), new Vector3(3.4f, 0.03f, 8), path);
        foreach (float x in new[] { -2f, 2f })
        foreach (float z in new[] { 1.3f, 4.9f })
            Cube(setting, "Canopy post", new Vector3(x, 1.65f, z), new Vector3(0.16f, 3.3f, 0.16f), wood);
        Cube(setting, "Shop canopy", new Vector3(0, 3.4f, 3.1f), new Vector3(4.5f, 0.18f, 4.2f), roof);
        Cube(setting, "Back shelf", new Vector3(0, 0.5f, 5f), new Vector3(4f, 1f, 0.3f), wood);
        // Boundary walls keep the player on the playable ground.
        foreach (float x in new[] { -9.7f, 9.7f })
            Cube(setting, "Boundary", new Vector3(x, 0.65f, 0), new Vector3(0.25f, 1.3f, 20), wood);
        foreach (float z in new[] { -9.7f, 9.7f })
            Cube(setting, "Boundary", new Vector3(0, 0.65f, z), new Vector3(20, 1.3f, 0.25f), wood);
        var font = Resources.Load<TMP_FontAsset>("ThaiFont SDF");
        var sign = new GameObject("Shop Sign", typeof(TextMeshPro));
        sign.transform.SetParent(setting);
        sign.transform.position = new Vector3(0, 2.85f, 1.18f);
        var label = sign.GetComponent<TextMeshPro>();
        label.font = font;
        label.text = "ร้านพี่บัว\nบักหุ่ง ลูกละ 20 บาท";
        label.fontSize = 4.5f;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(3.8f, 0.8f);
        // Persist materials created by the original world builder as real assets.
        int materialIndex = 0;
        foreach (var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        foreach (var material in renderer.sharedMaterials)
        {
            if (material == null || AssetDatabase.Contains(material) || renderer.GetComponent<TMPro.TMP_SubMesh>() != null || renderer.GetComponent<TMP_Text>() != null) continue;
            AssetDatabase.CreateAsset(material, AssetDatabase.GenerateUniqueAssetPath("Assets/Materials/Market/World_" + materialIndex++ + ".mat"));
        }
        EditorUtility.SetDirty(world);
        EditorUtility.SetDirty(shop);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Could not save main scene");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
            .Concat(EditorBuildSettings.scenes.Where(x => x.path != ScenePath).Select(x => new EditorBuildSettingsScene(x.path, false))).ToArray();
        Validate();
        Debug.Log("MARKET_SCENE_CREATED " + ScenePath);
    }

    private static Material Material(string name, Color color)
    {
        Directory.CreateDirectory("Assets/Materials/Market");
        AssetDatabase.Refresh();
        string path = "Assets/Materials/Market/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
    private static void Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
    }

    public static void Validate()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var world = UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        var shop = UnityEngine.Object.FindAnyObjectByType<ShopDemoController>();
        if (world == null || world.PlayerTransform == null || world.ShopNpc == null || world.FollowCamera == null || shop == null)
            throw new Exception("Missing serialized scene references");
        if (UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Length != 1)
            throw new Exception("Expected one scene camera");
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                throw new Exception("Missing script: " + child.name);
        shop.BuildUI(shop.transform, shop.GetComponent<OfflineOnnxSpeech>(), world);
        shop.OpenDialogue();
        if (!shop.IsDialogueOpen || !world.IsLocked) throw new Exception("Dialogue lock failed");
        shop.SubmitTextForTest("ขอซื้อบักหุ่งหนึ่งลูก");
        if (shop.Cash != 30 || shop.PapayaInBag != 1 || shop.ShopStock != 4 || !shop.QuestComplete)
            throw new Exception("Single turn purchase failed");
        shop.ResetDemo(); shop.SubmitTextForTest("ขอซื้อบักหุ่ง"); shop.SubmitTextForTest("หนึ่งลูก");
        if (shop.Cash != 30 || shop.ShopStock != 4) throw new Exception("Multi-turn purchase failed");
        foreach (string text in new[] { "มะละกอราคาเท่าไหร่", "ขอซื้อบักหุ่งสามลูก", "ขอซื้อบักหุ่งหกลูก" })
        {
            shop.ResetDemo(); shop.SubmitTextForTest(text);
            if (shop.Cash != 50 || shop.ShopStock != 5) throw new Exception("Invalid mutation: " + text);
        }
        shop.ResetDemo(); shop.SubmitTextForTest("ขอซื้อบักหุ่ง"); shop.SubmitTextForTest("ยกเลิก"); shop.SubmitTextForTest("หนึ่งลูก");
        if (shop.Cash != 50) throw new Exception("Cancel failed");
        shop.CloseDialogue();
        if (shop.IsDialogueOpen || world.IsLocked) throw new Exception("Dialogue unlock failed");
        // Reload the saved initial scene, discarding validation-only changes.
        EditorSceneManager.OpenScene(ScenePath);
        Debug.Log("MARKET_VALIDATION_PASSED: saved references, missing scripts, purchase, multiple turns, price, cash, stock, cancellation, reset, dialogue locks");
    }
}

