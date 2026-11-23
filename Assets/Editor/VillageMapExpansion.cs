using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds the editable village around the existing shop without replacing the scene.</summary>
[InitializeOnLoad]
public static class VillageMapExpansion
{
    private const string Request = "Library/VillageMapExpansion.request";
    private const string ScenePath = "Assets/Scenes/BanBuaMarket.unity";
    private const string RootName = "Village Expansion";
    static VillageMapExpansion() { EditorApplication.delayCall += ApplyRequested; }
    private static void ApplyRequested()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || scene.isDirty)
        {
            Debug.Log("VILLAGE_EXPANSION_WAITING: open BanBuaMarket and save existing edits, then use menu เมืองนี้ต้องเว้า/Expand Village Map.");
            return;
        }
        Expand();
        File.Delete(Request);
    }

    [MenuItem("เมืองนี้ต้องเว้า/Expand Village Map")]
    public static void Expand()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
        { Debug.LogWarning("Open BanBuaMarket in Edit Mode first."); return; }
        if (scene.isDirty)
        { Debug.LogWarning("Save current scene changes before expanding the village."); return; }
        foreach (var obj in scene.GetRootGameObjects())
            if (obj.name == RootName) { Debug.Log("Village Expansion already exists; preserving scene edits."); return; }
        var world = UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        var structure = GameObject.Find("Shop Structure");
        if (world == null || world.PlayerTransform == null || world.ShopNpc == null || structure == null)
            throw new Exception("Cannot expand: existing shop/player/structure not found.");
        var ground = world.ShopNpc.parent.Find("Ground");
        if (ground == null) throw new Exception("Existing ground missing.");
        // The source Plane is 10 by 10 units. Scale to 80 by 80 units.
        ground.localScale = new Vector3(8f, 1f, 8f);
        int moved = 0;
        foreach (Transform child in structure.transform)
        {
            if (child.name != "Boundary") continue;
            var pos = child.position; var scale = child.localScale;
            if (Mathf.Abs(pos.x) > 9f) { pos.x = Mathf.Sign(pos.x) * 39.7f; scale.z = 80; }
            else if (Mathf.Abs(pos.z) > 9f) { pos.z = Mathf.Sign(pos.z) * 39.7f; scale.x = 80; }
            child.position = pos; child.localScale = scale; moved++;
        }
        if (moved != 4) throw new Exception("Expected four existing boundaries; save was not attempted.");
        string materialFolder = "Assets/Materials/Village";
        if (!AssetDatabase.IsValidFolder(materialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "Village");
        var grass = Material(materialFolder, "Grass", new Color(0.30f, 0.52f, 0.30f));
        var earth = Material(materialFolder, "Path", new Color(0.72f, 0.62f, 0.44f));
        var wood = Material(materialFolder, "Wood", new Color(0.37f, 0.23f, 0.13f));
        var leaf = Material(materialFolder, "Leaves", new Color(0.16f, 0.43f, 0.19f));
        var leafLight = Material(materialFolder, "Leaves Light", new Color(0.28f, 0.55f, 0.22f));
        var wall = Material(materialFolder, "House Cream", new Color(0.79f, 0.70f, 0.53f));
        var wallBlue = Material(materialFolder, "House Blue", new Color(0.50f, 0.66f, 0.68f));
        var roof = Material(materialFolder, "Roof Clay", new Color(0.64f, 0.24f, 0.16f));
        var roofDark = Material(materialFolder, "Roof Brown", new Color(0.35f, 0.24f, 0.19f));
        var window = Material(materialFolder, "Window", new Color(0.21f, 0.35f, 0.38f));
        var stone = Material(materialFolder, "Stone", new Color(0.55f, 0.54f, 0.49f));
        ground.GetComponent<Renderer>().sharedMaterial = grass;
        var root = new GameObject(RootName).transform;
        var roads = Group(root, "Paths and square");
        Box(roads, "Main north-south road", new Vector3(0f, 0.01f, -18f), new Vector3(5f, 0.02f, 40f), earth, false);
        Box(roads, "Village crossroad", new Vector3(0f, 0.012f, -14f), new Vector3(61f, 0.02f, 5.5f), earth, false);
        Box(roads, "Market side road", new Vector3(0f, 0.014f, 9f), new Vector3(53f, 0.02f, 4.5f), earth, false);
        Box(roads, "West lane", new Vector3(-21f, 0.013f, -2.5f), new Vector3(4.5f, 0.02f, 28f), earth, false);
        Box(roads, "East lane", new Vector3(21f, 0.013f, -2.5f), new Vector3(4.5f, 0.02f, 28f), earth, false);
        var houses = Group(root, "Houses");
        House(houses, "House west 1", new Vector3(-14, 0, -7), wall, roof, wood, window, 0);
        House(houses, "House west 2", new Vector3(-29, 0, -7), wallBlue, roofDark, wood, window, 0);
        House(houses, "House east 1", new Vector3(14, 0, -7), wallBlue, roof, wood, window, 0);
        House(houses, "House east 2", new Vector3(29, 0, -7), wall, roofDark, wood, window, 0);
        House(houses, "House south west", new Vector3(-14, 0, -24), wall, roofDark, wood, window, 0);
        House(houses, "House south east", new Vector3(14, 0, -24), wallBlue, roof, wood, window, 0);
        House(houses, "House north west", new Vector3(-15, 0, 20), wallBlue, roofDark, wood, window, 180);
        House(houses, "House north east", new Vector3(15, 0, 20), wall, roof, wood, window, 180);
        var trees = Group(root, "Trees");
        Vector2[] points = { new Vector2(-35,-33),new Vector2(-28,-30),new Vector2(-22,-34),new Vector2(-8,-34), new Vector2(8,-34),new Vector2(22,-34),new Vector2(30,-31),new Vector2(35,-34), new Vector2(-34,-20),new Vector2(-28,-23),new Vector2(-6,-25),new Vector2(6,-25),new Vector2(28,-22),new Vector2(35,-19), new Vector2(-35,0),new Vector2(-27,1),new Vector2(-9,7),new Vector2(9,7),new Vector2(27,1),new Vector2(35,0), new Vector2(-33,18),new Vector2(-26,23),new Vector2(-9,24),new Vector2(9,25),new Vector2(26,24),new Vector2(34,18), new Vector2(-34,34),new Vector2(-24,32),new Vector2(-14,34),new Vector2(-4,32),new Vector2(5,34),new Vector2(15,33),new Vector2(25,33),new Vector2(34,34) };
        for (int i=0; i<points.Length; i++) Tree(trees, "Tree " + (i+1).ToString("00"), points[i], wood, i%3==0?leafLight:leaf, 0.85f + (i%4)*0.09f);
        var square = Group(root, "Village square");
        Box(square, "Well base", new Vector3(0,0.35f,-21), new Vector3(2.4f,0.7f,2.4f), stone, true);
        Box(square, "Well top", new Vector3(0,0.8f,-21), new Vector3(1.9f,0.25f,1.9f), wood, false);
        Box(square, "Well post left", new Vector3(-0.9f,1.55f,-21), new Vector3(0.16f,1.6f,0.16f), wood, true);
        Box(square, "Well post right", new Vector3(0.9f,1.55f,-21), new Vector3(0.16f,1.6f,0.16f), wood, true);
        Box(square, "Well canopy", new Vector3(0,2.4f,-21), new Vector3(2.5f,0.2f,1.4f), roof, false);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Unable to save expanded village.");
        Debug.Log("VILLAGE_EXPANSION_SAVED: 80x80 village, 8 houses, 34 trees, paths, well, shop preserved.");
    }
    private static Transform Group(Transform parent, string name) { var t=new GameObject(name).transform; t.SetParent(parent,false); return t; }
    private static Material Material(string folder, string name, Color color)
    {
        string path=folder+"/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat!=null) return mat;
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if(shader==null) throw new Exception("No suitable shader found");
        mat=new Material(shader){name=name,color=color}; AssetDatabase.CreateAsset(mat,path); return mat;
    }
    private static GameObject Box(Transform parent,string name,Vector3 pos,Vector3 scale,Material mat,bool collider)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name=name; obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos; obj.transform.localScale=scale; obj.GetComponent<Renderer>().sharedMaterial=mat;
        if(!collider) UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>()); return obj;
    }
    private static void House(Transform parent,string name,Vector3 position,Material wall,Material roof,Material wood,Material glass,float yaw)
    {
        var h=Group(parent,name); h.localPosition=position; h.localRotation=Quaternion.Euler(0,yaw,0);
        Box(h,"House walls",new Vector3(0,1.6f,0),new Vector3(6f,3.2f,4.8f),wall,true);
        Box(h,"Roof",new Vector3(0,3.35f,0),new Vector3(6.7f,0.35f,5.5f),roof,true);
        Box(h,"Door",new Vector3(0,1.1f,-2.43f),new Vector3(1.2f,2.2f,0.08f),wood,false);
        foreach(float x in new[]{-2f,2f}) Box(h,"Window",new Vector3(x,1.8f,-2.43f),new Vector3(1.1f,1.1f,0.08f),glass,false);
        Box(h,"Doorstep",new Vector3(0,0.12f,-2.85f),new Vector3(1.9f,0.24f,0.8f),wood,true);
    }
    private static void Tree(Transform parent,string name,Vector2 p,Material trunk,Material foliage,float size)
    {
        var t=Group(parent,name); t.localPosition=new Vector3(p.x,0,p.y); t.localScale=Vector3.one*size;
        var stem=GameObject.CreatePrimitive(PrimitiveType.Cylinder); stem.name="Trunk"; stem.transform.SetParent(t,false); stem.transform.localPosition=new Vector3(0,1.4f,0); stem.transform.localScale=new Vector3(0.6f,1.4f,0.6f); stem.GetComponent<Renderer>().sharedMaterial=trunk;
        var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere); crown.name="Canopy"; crown.transform.SetParent(t,false); crown.transform.localPosition=new Vector3(0,3.6f,0); crown.transform.localScale=new Vector3(3.3f,2.8f,3.3f); crown.GetComponent<Renderer>().sharedMaterial=foliage; UnityEngine.Object.DestroyImmediate(crown.GetComponent<Collider>());
    }
}
