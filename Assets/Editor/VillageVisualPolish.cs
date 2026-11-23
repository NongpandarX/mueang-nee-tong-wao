using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Adds a low-poly village art pass without changing gameplay colliders.</summary>
[InitializeOnLoad]
public static class VillageVisualPolish
{
    private const string ScenePath = "Assets/Scenes/BanBuaMarket.unity";
    private const string Request = "Library/VillageVisualPolish.request";
    private const string ArtFolder = "Assets/Materials/VisualPolish";
    static VillageVisualPolish() { EditorApplication.delayCall += ApplyRequested; }

    private static void ApplyRequested()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || scene.isDirty)
        {
            Debug.LogWarning("VILLAGE_VISUAL_WAITING: open BanBuaMarket and save current changes first.");
            return;
        }
        Apply();
        File.Delete(Request);
    }

    [MenuItem("เมืองนี้ต้องเว้า/Apply Village Visual Polish")]
    public static void Apply()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
        { Debug.LogWarning("Open and save BanBuaMarket in Edit Mode first."); return; }
        var village = GameObject.Find("Village Expansion");
        var world = UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        var structure = GameObject.Find("Shop Structure");
        if (village == null || world == null || world.ShopNpc == null || world.PlayerTransform == null || structure == null)
            throw new Exception("Village/shop/player missing; visual polish not applied.");
        if (GameObject.Find("Village Visual Polish") != null)
        { Debug.Log("Village Visual Polish already exists; preserving edits."); return; }
        if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets/Materials", "VisualPolish");

        var grass = Mat("Grass Sage", new Color(0.39f,0.57f,0.35f));
        var path = Mat("Warm Sand", new Color(0.77f,0.66f,0.48f));
        var darkWood = Mat("Dark Timber", new Color(0.29f,0.18f,0.11f));
        var wood = Mat("Honey Timber", new Color(0.54f,0.33f,0.19f));
        var leaf = Mat("Leaf Deep", new Color(0.16f,0.38f,0.20f));
        var leafMid = Mat("Leaf Mid", new Color(0.25f,0.49f,0.25f));
        var leafLight = Mat("Leaf Light", new Color(0.39f,0.58f,0.29f));
        var cream = Mat("Wall Cream", new Color(0.85f,0.78f,0.64f));
        var blue = Mat("Wall Teal", new Color(0.50f,0.67f,0.64f));
        var terracotta = Mat("Roof Terracotta", new Color(0.66f,0.31f,0.22f));
        var roofBrown = Mat("Roof Brown", new Color(0.38f,0.25f,0.20f));
        var trim = Mat("Light Trim", new Color(0.89f,0.81f,0.64f));
        var glass = Mat("Window Blue", new Color(0.29f,0.48f,0.51f));
        var stone = Mat("Stone", new Color(0.64f,0.63f,0.56f));
        var basket = Mat("Basket", new Color(0.66f,0.44f,0.23f));
        var flowerYellow = Mat("Flower Yellow", new Color(0.95f,0.73f,0.25f));
        var flowerPink = Mat("Flower Pink", new Color(0.90f,0.53f,0.48f));

        var ground = world.ShopNpc.parent.Find("Ground");
        SetMaterial(ground, grass);
        var paths = village.transform.Find("Paths and square");
        if (paths != null) foreach (Transform t in paths) SetMaterial(t, path);
        foreach (Transform t in structure.transform)
        {
            if (t.name == "Boundary") SetMaterial(t, leaf);
            else if (t.name == "Path to shop") SetMaterial(t, path);
            else if (t.name == "Canopy post" || t.name == "Back shelf") SetMaterial(t, darkWood);
            else if (t.name == "Shop canopy") SetMaterial(t, terracotta);
        }

        var art = new GameObject("Village Visual Polish").transform;
        var houses = village.transform.Find("Houses");
        if (houses != null)
        {
            int i=0;
            foreach (Transform house in houses)
            {
                var walls=house.Find("House walls");
                var oldRoof=house.Find("Roof");
                SetMaterial(walls, (i%2==0) ? cream : blue);
                var roofMaterial=(i%3==0) ? roofBrown : terracotta;
                if (oldRoof!=null && oldRoof.GetComponent<Renderer>() != null)
                    oldRoof.GetComponent<Renderer>().enabled=false; // preserve collider
                var details=Group(house, "Visual Details");
                Box(details, "Roof left", new Vector3(-1.55f,3.93f,0), new Vector3(3.65f,0.20f,5.5f), roofMaterial, Quaternion.Euler(0,0,23f));
                Box(details, "Roof right", new Vector3(1.55f,3.93f,0), new Vector3(3.65f,0.20f,5.5f), roofMaterial, Quaternion.Euler(0,0,-23f));
                Box(details, "Ridge cap", new Vector3(0,4.65f,0), new Vector3(0.22f,0.20f,5.65f), darkWood, Quaternion.identity);
                Box(details, "Foundation", new Vector3(0,0.14f,0), new Vector3(6.25f,0.28f,5f), stone, Quaternion.identity);
                Box(details, "Front beam", new Vector3(0,2.95f,-2.48f), new Vector3(6.05f,0.16f,0.15f), darkWood, Quaternion.identity);
                foreach(float x in new[]{-2.85f,2.85f}) Box(details, "Corner timber", new Vector3(x,1.6f,-2.48f), new Vector3(0.18f,3.1f,0.15f), darkWood, Quaternion.identity);
                SetMaterial(house.Find("Door"), darkWood);
                foreach(Transform child in house) if(child.name=="Window") SetMaterial(child,glass);
                foreach(float x in new[]{-2f,2f})
                {
                    Box(details,"Window sill",new Vector3(x,1.23f,-2.50f),new Vector3(1.3f,0.12f,0.16f),trim,Quaternion.identity);
                    Box(details,"Window cross vertical",new Vector3(x,1.8f,-2.50f),new Vector3(0.07f,1.1f,0.14f),trim,Quaternion.identity);
                    Box(details,"Window cross horizontal",new Vector3(x,1.8f,-2.50f),new Vector3(1.1f,0.07f,0.14f),trim,Quaternion.identity);
                }
                Box(details,"Door lintel",new Vector3(0,2.23f,-2.50f),new Vector3(1.35f,0.12f,0.18f),wood,Quaternion.identity);
                i++;
            }
        }

        var trees = village.transform.Find("Trees");
        if (trees != null)
        {
            int i=0;
            foreach (Transform tree in trees)
            {
                SetMaterial(tree.Find("Trunk"),darkWood);
                var canopy=tree.Find("Canopy");
                SetMaterial(canopy,(i%3==0)?leafLight:leafMid);
                var details=Group(tree,"Foliage Details");
                Sphere(details,"Crown left",new Vector3(-0.95f,3.35f,0.25f),new Vector3(2.0f,1.8f,2.1f),leaf);
                Sphere(details,"Crown right",new Vector3(0.95f,3.65f,-0.15f),new Vector3(2.1f,2.0f,2.1f),leafMid);
                Sphere(details,"Crown top",new Vector3(0.15f,4.35f,0.15f),new Vector3(2.0f,1.7f,2.0f),leafLight);
                i++;
            }
        }

        var market=Group(art,"Market Details");
        // Awning stripes sit above the existing roof and have no colliders.
        for(int i=0;i<8;i++)
            Box(market,"Awning stripe "+(i+1),new Vector3(-1.97f+i*0.56f,3.505f,3.1f),
                new Vector3(0.48f,0.035f,4.16f),(i%2==0)?trim:terracotta,Quaternion.identity);
        Box(market,"Counter base trim",new Vector3(0,0.22f,1.36f),new Vector3(3.24f,0.16f,0.08f),darkWood,Quaternion.identity);
        Box(market,"Counter top rim",new Vector3(0,1.13f,1.36f),new Vector3(3.25f,0.12f,0.10f),wood,Quaternion.identity);
        for(int i=0;i<5;i++) Box(market,"Counter slat",new Vector3(-1.25f+i*0.62f,0.66f,1.36f),new Vector3(0.10f,0.90f,0.08f),wood,Quaternion.identity);
        Box(market,"Crate left",new Vector3(-2.5f,0.35f,4.6f),new Vector3(0.9f,0.7f,0.9f),basket,Quaternion.identity);
        Box(market,"Crate right",new Vector3(2.5f,0.35f,4.6f),new Vector3(0.9f,0.7f,0.9f),basket,Quaternion.identity);

        var flora=Group(art,"Flowers and grasses");
        Vector2[] flowers={new Vector2(-5,-5),new Vector2(5,-6),new Vector2(-6,-10),new Vector2(6,-11),new Vector2(-8,5),new Vector2(8,5),new Vector2(-17,-11),new Vector2(17,-11),new Vector2(-25,-17),new Vector2(25,-17),new Vector2(-13,13),new Vector2(13,13),new Vector2(-30,27),new Vector2(30,27)};
        for(int i=0;i<flowers.Length;i++)
        {
            var patch=Group(flora,"Flower patch "+(i+1));
            patch.localPosition=new Vector3(flowers[i].x,0,flowers[i].y);
            for(int j=0;j<5;j++)
            {
                float x=(j-2)*0.16f; float z=(j%2)*0.18f;
                Box(patch,"Stem",new Vector3(x,0.16f,z),new Vector3(0.035f,0.32f,0.035f),leaf,Quaternion.identity);
                Sphere(patch,"Blossom",new Vector3(x,0.34f,z),new Vector3(0.14f,0.12f,0.14f),(j+i)%2==0?flowerYellow:flowerPink);
            }
        }
        var props=Group(art,"Village Props");
        Bench(props,new Vector3(-7,0,-14),wood,darkWood);
        Bench(props,new Vector3(7,0,-14),wood,darkWood);
        Box(props,"Square planter",new Vector3(-5.5f,0.25f,9),new Vector3(1.2f,0.5f,1.2f),stone,Quaternion.identity);
        Sphere(props,"Planter shrub",new Vector3(-5.5f,0.76f,9),new Vector3(1.1f,0.9f,1.1f),leafMid);

        var sun=UnityEngine.Object.FindAnyObjectByType<Light>();
        if(sun != null && sun.type==LightType.Directional)
        { sun.color=new Color(1f,0.92f,0.79f); sun.intensity=1.15f; sun.shadows=LightShadows.Soft; }
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(0.65f,0.69f,0.62f);
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=new Color(0.72f,0.79f,0.76f); RenderSettings.fogStartDistance=48f; RenderSettings.fogEndDistance=110f;

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save visual polish.");
        Debug.Log("VILLAGE_VISUAL_POLISH_SAVED: stylized houses, foliage, market dressing, flowers, props, lighting; gameplay colliders preserved.");
    }
    private static Transform Group(Transform parent,string name) { var t=new GameObject(name).transform; t.SetParent(parent,false); return t; }
    private static Material Mat(string name,Color color)
    {
        string path=ArtFolder+"/"+name+".mat"; var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat!=null) return mat;
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(shader==null) throw new Exception("No suitable shader");
        mat=new Material(shader){name=name,color=color};
        if(mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",0.08f);
        if(mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",0.08f);
        AssetDatabase.CreateAsset(mat,path); return mat;
    }
    private static void SetMaterial(Transform t,Material mat) { if(t!=null && t.TryGetComponent<Renderer>(out var r)) r.sharedMaterial=mat; }
    private static void Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material,Quaternion rotation)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent,false);
        go.transform.localPosition=position; go.transform.localRotation=rotation; go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=material; UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
    }
    private static void Sphere(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name=name; go.transform.SetParent(parent,false);
        go.transform.localPosition=position; go.transform.localScale=scale; go.GetComponent<Renderer>().sharedMaterial=material;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
    }
    private static void Bench(Transform root,Vector3 position,Material wood,Material legs)
    {
        var t=Group(root,"Bench"); t.localPosition=position;
        Box(t,"Seat",new Vector3(0,0.6f,0),new Vector3(2.2f,0.14f,0.62f),wood,Quaternion.identity);
        Box(t,"Back",new Vector3(0,1.08f,0.28f),new Vector3(2.2f,0.7f,0.12f),wood,Quaternion.identity);
        foreach(float x in new[]{-0.8f,0.8f}) Box(t,"Leg",new Vector3(x,0.3f,0),new Vector3(0.14f,0.6f,0.48f),legs,Quaternion.identity);
    }
}
