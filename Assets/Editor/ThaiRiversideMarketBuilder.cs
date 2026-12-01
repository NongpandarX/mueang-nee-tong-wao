using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Adds a small traditional Thai riverside market to the asset village.</summary>
public static class ThaiRiversideMarketBuilder
{
    private const string ScenePath = "Assets/Scenes/BanBuaVillageAssets.unity";
    private const string RootName = "Thai Riverside Market";
    private const string MaterialFolder = "Assets/Materials/ThaiMarket";

    [MenuItem("เมืองนี้ต้องเว้า/Build Thai Riverside Market")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (GameObject.Find(RootName) != null)
        {
            Debug.Log("Thai riverside market already exists; preserving scene edits.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Materials", "ThaiMarket");

        var teak = MakeMaterial("Aged Teak", new Color(0.30f, 0.17f, 0.095f));
        var timber = MakeMaterial("Honey Bamboo", new Color(0.53f, 0.34f, 0.19f));
        var cream = MakeMaterial("Market Canvas", new Color(0.91f, 0.79f, 0.57f));
        var red = MakeMaterial("Market Vermilion", new Color(0.67f, 0.20f, 0.13f));
        var green = MakeMaterial("Market Leaf", new Color(0.21f, 0.40f, 0.20f));
        var sand = MakeMaterial("Market Pottery", new Color(0.65f, 0.37f, 0.21f));
        var produce = MakeMaterial("Market Produce", new Color(0.76f, 0.66f, 0.25f));
        var fish = MakeMaterial("Market Fish", new Color(0.68f, 0.73f, 0.70f));
        var stone = MakeMaterial("Market Stone", new Color(0.48f, 0.47f, 0.40f));

        var root = new GameObject(RootName).transform;
        var boardwalk = Group(root, "Riverside timber boardwalk");
        // A low timber landing links the market stalls to the existing bridge.
        for (int i = 0; i < 18; i++)
            Box(boardwalk, "Boardwalk plank " + (i + 1), new Vector3(-17f + i * 2f, 0.09f, 30.2f),
                new Vector3(1.94f, 0.16f, 4.5f), timber);
        Box(boardwalk, "River edge beam", new Vector3(0, 0.18f, 32.38f), new Vector3(36f, 0.25f, 0.24f), teak);
        Box(boardwalk, "Village edge beam", new Vector3(0, 0.18f, 28.02f), new Vector3(36f, 0.25f, 0.24f), teak);
        for (int i = 0; i < 10; i++)
            Box(boardwalk, "Dock piling " + (i + 1), new Vector3(-16f + i * 3.55f, -0.28f, 32.2f),
                new Vector3(0.30f, 0.85f, 0.30f), teak);

        var shops = Group(root, "Old village shops");
        BuildGrocery(shops, new Vector3(-20f, 0f, 24.1f), teak, timber, red, cream, sand, stone);

        var stalls = Group(root, "Market stalls");
        Stall(stalls, "Bua's produce stall", new Vector3(-10f, 0f, 25.1f), "ผัก • บักหุ่ง", teak, timber, cream, red, green, produce, 0);
        Stall(stalls, "Rice and dry goods", new Vector3(-4f, 0f, 25.1f), "ข้าวสาร • ของแห้ง", teak, timber, cream, green, red, produce, 1);
        Stall(stalls, "River fish stall", new Vector3(7f, 0f, 25.1f), "ปลาแม่น้ำ", teak, timber, cream, red, green, fish, 2);
        Stall(stalls, "Pottery and baskets", new Vector3(13f, 0f, 25.1f), "หม้อดิน • เครื่องจักสาน", teak, timber, cream, green, red, sand, 3);

        BuildRiverBoat(Group(root, "Longtail market boat"), new Vector3(3f, -0.25f, 38.5f), teak, red, cream);

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
            throw new IOException("Could not save the Thai riverside market scene.");
        Debug.Log("THAI_RIVERSIDE_MARKET_SAVED: timber boardwalk, four traditional stalls, old grocery shop and longtail boat.");
    }

    private static void Stall(Transform parent, string name, Vector3 position, string sign,
        Material teak, Material timber, Material cream, Material stripeA, Material stripeB,
        Material goods, int goodsType)
    {
        var stall = Group(parent, name);
        stall.localPosition = position;
        // Posts and a simple pitched timber awning, kept clear of the central bridge approach.
        foreach (float x in new[] { -1.45f, 1.45f })
        foreach (float z in new[] { -1.05f, 1.05f })
            Box(stall, "Teak post", new Vector3(x, 1.48f, z), new Vector3(0.16f, 2.96f, 0.16f), teak);
        Box(stall, "Stall cross beam", new Vector3(0, 2.55f, 0), new Vector3(3.15f, 0.18f, 2.36f), teak);
        Box(stall, "Awning left slope", new Vector3(-0.77f, 2.94f, 0), new Vector3(1.8f, 0.16f, 2.55f), stripeA, Quaternion.Euler(0, 0, 17));
        Box(stall, "Awning right slope", new Vector3(0.77f, 2.94f, 0), new Vector3(1.8f, 0.16f, 2.55f), stripeB, Quaternion.Euler(0, 0, -17));
        Box(stall, "Counter", new Vector3(0, 0.82f, 0.45f), new Vector3(2.85f, 0.18f, 0.78f), timber);
        Box(stall, "Counter front", new Vector3(0, 0.46f, 0.78f), new Vector3(2.8f, 0.64f, 0.11f), teak);
        Box(stall, "Sign board", new Vector3(0, 2.24f, -1.22f), new Vector3(2.5f, 0.48f, 0.12f), teak);
        Label(stall, sign, new Vector3(0, 2.24f, -1.285f), 0.30f, cream, new Vector2(2.35f, 0.38f));
        Goods(stall, goods, goodsType);
        // Small canvas tabs make the awnings read as hand-built market covers.
        for (int i = 0; i < 7; i++)
            Box(stall, "Awning valance " + (i + 1), new Vector3(-1.28f + i * 0.427f, 2.70f, 1.20f),
                new Vector3(0.40f, 0.36f, 0.08f), i % 2 == 0 ? stripeA : stripeB);
    }

    private static void BuildGrocery(Transform parent, Vector3 position, Material teak, Material timber,
        Material roof, Material canvas, Material pottery, Material stone)
    {
        var shop = Group(parent, "Grandma Kham's old grocery");
        shop.localPosition = position;
        Box(shop, "Raised stone footing", new Vector3(0, 0.22f, 0), new Vector3(5.4f, 0.44f, 4.25f), stone);
        Box(shop, "Shop floor", new Vector3(0, 0.52f, 0), new Vector3(5.25f, 0.18f, 4.1f), timber);
        Box(shop, "Back wall", new Vector3(0, 2.05f, -1.75f), new Vector3(5.0f, 3.0f, 0.18f), teak);
        Box(shop, "Left wall", new Vector3(-2.42f, 2.05f, 0), new Vector3(0.18f, 3.0f, 3.5f), timber);
        Box(shop, "Right wall", new Vector3(2.42f, 2.05f, 0), new Vector3(0.18f, 3.0f, 3.5f), timber);
        Box(shop, "Front counter", new Vector3(0, 1.15f, 1.40f), new Vector3(4.7f, 0.90f, 0.48f), teak);
        Box(shop, "Counter top", new Vector3(0, 1.64f, 1.36f), new Vector3(5.0f, 0.14f, 0.72f), timber);
        foreach (float x in new[] { -2.2f, 2.2f })
            Box(shop, "Porch post", new Vector3(x, 1.75f, 2.08f), new Vector3(0.18f, 3.3f, 0.18f), teak);
        Box(shop, "Gable left", new Vector3(-1.30f, 3.93f, 0), new Vector3(2.9f, 0.20f, 4.55f), roof, Quaternion.Euler(0, 0, 25));
        Box(shop, "Gable right", new Vector3(1.30f, 3.93f, 0), new Vector3(2.9f, 0.20f, 4.55f), roof, Quaternion.Euler(0, 0, -25));
        Box(shop, "Ridge timber", new Vector3(0, 4.52f, 0), new Vector3(0.20f, 0.24f, 4.65f), teak);
        Box(shop, "Shop sign", new Vector3(0, 2.65f, 2.20f), new Vector3(3.15f, 0.62f, 0.14f), teak);
        Label(shop, "ร้านชำ\nยายคำ", new Vector3(0, 2.65f, 2.12f), 0.38f, canvas, new Vector2(3f, 0.55f));
        Box(shop, "Short entrance step", new Vector3(0, 0.25f, 2.55f), new Vector3(1.8f, 0.25f, 0.75f), timber);
        Pot(shop, new Vector3(-1.75f, 0.85f, 1.15f), pottery);
        Pot(shop, new Vector3(1.78f, 0.85f, 1.12f), pottery);
    }

    private static void Goods(Transform stall, Material goods, int type)
    {
        for (int i = 0; i < 6; i++)
        {
            float x = -1.04f + (i % 3) * 1.04f;
            float z = 0.22f + (i / 3) * 0.42f;
            var item = GameObject.CreatePrimitive(type == 2 ? PrimitiveType.Capsule : PrimitiveType.Sphere);
            item.name = type == 2 ? "Fresh river fish" : "Market produce";
            item.transform.SetParent(stall, false);
            item.transform.localPosition = new Vector3(x, 1.04f, z);
            item.transform.localScale = type == 2 ? new Vector3(0.24f, 0.12f, 0.48f) : new Vector3(0.31f, 0.26f, 0.31f);
            item.GetComponent<Renderer>().sharedMaterial = goods;
            RemoveCollider(item);
        }
        if (type == 1)
        {
            for (int i = 0; i < 3; i++)
                Box(stall, "Rice sack", new Vector3(-0.70f + i * 0.7f, 1.05f, 0.55f), new Vector3(0.48f, 0.34f, 0.42f), goods);
        }
        else if (type == 3)
        {
            Pot(stall, new Vector3(-0.75f, 1.05f, 0.36f), goods);
            Pot(stall, new Vector3(0.75f, 1.05f, 0.36f), goods);
        }
    }

    private static void BuildRiverBoat(Transform parent, Vector3 position, Material wood, Material red, Material cream)
    {
        var boat = Group(parent, "Thai longtail boat");
        boat.localPosition = position;
        Box(boat, "Boat hull", Vector3.zero, new Vector3(4.8f, 0.46f, 1.15f), wood, Quaternion.Euler(0, 0, -4));
        Box(boat, "Bow", new Vector3(2.35f, 0.04f, 0), new Vector3(0.75f, 0.28f, 0.70f), red, Quaternion.Euler(0, 0, -18));
        Box(boat, "Canopy", new Vector3(-0.15f, 1.25f, 0), new Vector3(2.1f, 0.14f, 1.5f), cream);
        foreach (float x in new[] { -0.95f, 0.65f })
        foreach (float z in new[] { -0.62f, 0.62f })
            Box(boat, "Canopy support", new Vector3(x, 0.82f, z), new Vector3(0.10f, 0.86f, 0.10f), wood);
    }

    private static void Pot(Transform parent, Vector3 position, Material material)
    {
        var pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pot.name = "Earthenware pot";
        pot.transform.SetParent(parent, false);
        pot.transform.localPosition = position;
        pot.transform.localScale = new Vector3(0.40f, 0.32f, 0.40f);
        pot.GetComponent<Renderer>().sharedMaterial = material;
        RemoveCollider(pot);
    }

    private static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material, Quaternion rotation = default(Quaternion))
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localRotation = rotation == default(Quaternion) ? Quaternion.identity : rotation;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        RemoveCollider(obj);
        return obj;
    }

    private static void Label(Transform parent, string text, Vector3 position, float size, Material color, Vector2 bounds)
    {
        var obj = new GameObject("Thai sign lettering", typeof(TextMeshPro));
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        var label = obj.GetComponent<TextMeshPro>();
        label.font = Resources.Load<TMP_FontAsset>("ThaiFont SDF");
        label.text = text;
        label.fontSize = size;
        label.color = color.color;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = bounds;
    }

    private static Material MakeMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (shader == null) throw new IOException("No supported material shader is available.");
        material = new Material(shader) { name = name, color = color };
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void RemoveCollider(GameObject obj)
    {
        var collider = obj.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
    }
}
