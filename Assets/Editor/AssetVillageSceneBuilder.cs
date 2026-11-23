using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Creates a new asset-based village while retaining the original quest systems.</summary>
[InitializeOnLoad]
public static class AssetVillageSceneBuilder
{
    const string Request="Library/AssetVillageSceneBuilder.request";
    const string Source="Assets/Scenes/BanBuaMarket.unity";
    const string Target="Assets/Scenes/BanBuaVillageAssets.unity";
    const string Rpg="Assets/RPGPP_LT/Prefabs/";
    const string Poly="Assets/Polytope Studio/Lowpoly_Environments/Prefabs/";
    const string Characters="Assets/Polytope Studio/Lowpoly_Characters/Prefabs/Modular_NPC/Peasants_Citizens/Sets/";
    const string Materials="Assets/Materials/AssetVillage";
    static readonly Dictionary<string,Material> mapped=new Dictionary<string,Material>();
    static AssetVillageSceneBuilder(){EditorApplication.delayCall+=ApplyRequested;}
    static void ApplyRequested()
    {
        if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        var current=SceneManager.GetActiveScene();
        if(current.path!=Source || current.isDirty)
        {Debug.LogWarning("ASSET_VILLAGE_WAITING: open and save BanBuaMarket in Edit Mode first.");return;}
        Build(); File.Delete(Request);
    }
    [MenuItem("เมืองนี้ต้องเว้า/Open Asset Village")]
    public static void Open()
    {
        if(!File.Exists(Target)){Debug.LogWarning("Asset village has not been built yet.");return;}
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Target);
    }
    static void Build()
    {
        if(File.Exists(Target))throw new Exception("Target scene exists; preserving it.");
        string[] needed={
            Rpg+"Buildings/Bld_closed/rpgpp_lt_building_01.prefab",
            Rpg+"Buildings/Bld_closed/rpgpp_lt_building_02.prefab",
            Rpg+"Buildings/Bld_closed/rpgpp_lt_building_03.prefab",
            Rpg+"Buildings/Bld_closed/rpgpp_lt_building_04.prefab",
            Rpg+"Buildings/Bld_closed/rpgpp_lt_building_05.prefab",
            Rpg+"Exterior/Wood_path/rpgpp_lt_awning_standing_01a.prefab",
            Rpg+"Props/Tables/rpgpp_lt_table_01.prefab",
            Rpg+"Props/Containers/rpgpp_lt_crate_01.prefab",
            Rpg+"Props/Containers/rpgpp_lt_basket_01.prefab",
            Poly+"Trees/PT_Fruit_Tree_01_green.prefab",
            Poly+"Trees/PT_Fruit_Tree_01_apples.prefab",
            Characters+"PT_Boy_Peasant_01.prefab",
            Characters+"PT_Female_Peasant_01_a.prefab",
            Characters+"PT_Male_Peasant_01.prefab"
        };
        foreach(string path in needed)if(AssetDatabase.LoadAssetAtPath<GameObject>(path)==null)throw new Exception("Missing asset: "+path);
        var npcShader=Shader.Find("Mueang Village/ PT_Medieval Modular NPC Shader PBR");
        var foliageShader=Shader.Find("Mueang Village/PT_Vegetation_Foliage_Shader");
        var opaqueShader=Shader.Find("Mueang Village/PT_Vegetation_Opaque_Shader");
        if(npcShader==null||foliageShader==null||opaqueShader==null)throw new Exception("URP shader copies not yet imported.");
        if(!AssetDatabase.IsValidFolder(Materials))AssetDatabase.CreateFolder("Assets/Materials","AssetVillage");
        var source=SceneManager.GetActiveScene();
        if(!EditorSceneManager.SaveScene(source,Target,true))throw new Exception("Cannot copy original scene");
        var scene=EditorSceneManager.OpenScene(Target,OpenSceneMode.Single);
        var world=UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        var quest=GameObject.Find("Quest Giver");
        var village=GameObject.Find("Village Expansion");
        var structure=GameObject.Find("Shop Structure");
        if(world==null||world.PlayerTransform==null||world.ShopNpc==null||quest==null||village==null||structure==null)
            throw new Exception("Original quest/player/scene references missing.");
        var houses=village.transform.Find("Houses"); var trees=village.transform.Find("Trees");
        if(houses!=null)houses.gameObject.SetActive(false);
        if(trees!=null)trees.gameObject.SetActive(false);
        var legacy=GameObject.Find("Village Visual Polish"); if(legacy!=null)legacy.SetActive(false);
        foreach(Transform t in structure.transform)
            if(t.name=="Canopy post"||t.name=="Shop canopy"||t.name=="Back shelf")t.gameObject.SetActive(false);
        var oldCounter=world.ShopNpc.parent.Find("ShopCounter");
        if(oldCounter!=null && oldCounter.TryGetComponent<Renderer>(out var counterRenderer))counterRenderer.enabled=false;
        var root=new GameObject("Asset Village").transform;
        var buildingRoot=Group(root,"Buildings");
        Vector3[] pos={new Vector3(-14,0,12),new Vector3(14,0,12),new Vector3(-27,0,-6),new Vector3(27,0,-6),
            new Vector3(-14,0,-25),new Vector3(14,0,-25),new Vector3(-26,0,26),new Vector3(26,0,26)};
        for(int i=0;i<pos.Length;i++)
        {
            string prefab=needed[i%5];
            var obj=Place(prefab,buildingRoot,"Village house "+(i+1).ToString("00"),pos[i],i>=6?180:0,5.5f,true);
            AddBoundsCollider(obj,root,"House collision "+(i+1));
        }
        var nature=Group(root,"Nature");
        Vector2[] treePoints={new Vector2(-34,-32),new Vector2(-26,-32),new Vector2(-7,-34),new Vector2(8,-34),new Vector2(26,-33),new Vector2(35,-30),
            new Vector2(-34,-18),new Vector2(-7,-24),new Vector2(7,-24),new Vector2(34,-19),new Vector2(-35,2),new Vector2(-25,3),new Vector2(-8,7),new Vector2(8,7),new Vector2(25,3),new Vector2(35,2),
            new Vector2(-34,17),new Vector2(-6,22),new Vector2(6,22),new Vector2(34,18),new Vector2(-34,34),new Vector2(-18,34),new Vector2(-4,33),new Vector2(8,34),new Vector2(18,33),new Vector2(34,34)};
        for(int i=0;i<treePoints.Length;i++)
        {
            var t=Place(Poly+"Trees/"+(i%4==0?"PT_Fruit_Tree_01_apples.prefab":"PT_Fruit_Tree_01_green.prefab"),nature,
                "Fruit tree "+(i+1).ToString("00"),new Vector3(treePoints[i].x,0,treePoints[i].y),i*47,5.0f+(i%3)*0.5f,true);
            var trunk=new GameObject("Tree collision "+(i+1));trunk.transform.SetParent(root,false);
            trunk.transform.position=new Vector3(treePoints[i].x,1,treePoints[i].y);var c=trunk.AddComponent<CapsuleCollider>();c.radius=0.45f;c.height=2f;
        }
        var market=Group(root,"Bua Market");
        Place(Rpg+"Exterior/Wood_path/rpgpp_lt_awning_standing_01a.prefab",market,"Shop awning",new Vector3(0,0,3.2f),0,3.9f,false);
        Place(Rpg+"Props/Tables/rpgpp_lt_table_01.prefab",market,"Shop counter",new Vector3(0,0,1.8f),0,1.05f,false);
        Place(Rpg+"Props/Containers/rpgpp_lt_crate_01.prefab",market,"Crate",new Vector3(-2.3f,0,4.5f),15,0.65f,false);
        Place(Rpg+"Props/Containers/rpgpp_lt_basket_01.prefab",market,"Basket",new Vector3(2.25f,0,4.4f),-10,0.45f,false);
        Character(world.PlayerTransform,Characters+"PT_Boy_Peasant_01.prefab","Player visual",0);
        Character(world.ShopNpc,Characters+"PT_Female_Peasant_01_a.prefab","Bua visual",180);
        Character(quest.transform,Characters+"PT_Male_Peasant_01.prefab","Quest giver visual",180);
        EditorSceneManager.MarkSceneDirty(scene); AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Cannot save new village scene");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Target,true)}.Concat(
            EditorBuildSettings.scenes.Where(s=>s.path!=Target).Select(s=>new EditorBuildSettingsScene(s.path,false))).ToArray();
        Debug.Log("ASSET_VILLAGE_SAVED: separate scene, 8 prefab buildings, 26 prefab trees, market props, 3 characters, quest/speech systems retained.");
    }
    static Transform Group(Transform parent,string name){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
    static GameObject Place(string path,Transform parent,string name,Vector3 position,float yaw,float targetHeight,bool ground)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prefab==null)throw new Exception("Missing prefab: "+path);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name=name;go.transform.SetParent(parent,false);go.transform.position=position;go.transform.rotation=Quaternion.Euler(0,yaw,0);
        foreach(var col in go.GetComponentsInChildren<Collider>(true))col.enabled=false;
        foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            var old=renderer.sharedMaterials;
            for(int i=0;i<old.Length;i++)old[i]=Compatible(old[i]);
            renderer.sharedMaterials=old;
            if(renderer is SkinnedMeshRenderer skinned)skinned.updateWhenOffscreen=true;
        }
        var bounds=GetBounds(go);
        if(bounds.size.y>0.01f)
        {
            float scale=targetHeight/bounds.size.y;
            if(scale<0.01f||scale>100f)throw new Exception("Unexpected asset dimensions "+path+" "+bounds.size);
            go.transform.localScale=Vector3.one*scale;
            bounds=GetBounds(go);
            if(ground)go.transform.position+=Vector3.up*(position.y-bounds.min.y);
        }
        return go;
    }
    static void Character(Transform actor,string prefab,string name,float yaw)
    {
        var old=actor.Find("Character Visual Details");if(old!=null)old.gameObject.SetActive(false);
        if(actor.TryGetComponent<Renderer>(out var renderer))renderer.enabled=false;
        var obj=Place(prefab,actor,name,actor.position+Vector3.down,yaw,1.85f,true);
        obj.transform.localRotation=Quaternion.Euler(0,yaw,0);
    }
    static Bounds GetBounds(GameObject go)
    {
        var renderers=go.GetComponentsInChildren<Renderer>(true);
        if(renderers.Length==0)throw new Exception("Prefab has no renderer: "+go.name);
        var bounds=renderers[0].bounds;
        foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);
        return bounds;
    }
    static void AddBoundsCollider(GameObject go,Transform parent,string name)
    {
        var bounds=GetBounds(go);var collision=new GameObject(name);collision.transform.SetParent(parent,false);
        collision.transform.position=bounds.center;var box=collision.AddComponent<BoxCollider>();
        box.size=new Vector3(bounds.size.x*0.88f,bounds.size.y*0.95f,bounds.size.z*0.88f);
    }
    static Material Compatible(Material source)
    {
        if(source==null)return null;
        string asset=AssetDatabase.GetAssetPath(source),key=AssetDatabase.AssetPathToGUID(asset);
        if(string.IsNullOrEmpty(key))key=source.name;
        if(mapped.TryGetValue(key,out var cached))return cached;
        string path=Materials+"/"+source.name+"_"+key.Substring(0,Math.Min(8,key.Length))+".mat";
        var result=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(result==null)
        {
            string shader=source.shader!=null?source.shader.name:"";
            if(shader.Contains("Modular NPC Shader")) result=new Material(source){shader=Shader.Find("Mueang Village/ PT_Medieval Modular NPC Shader PBR")};
            else if(shader.Contains("Vegetation_Foliage")) result=new Material(source){shader=Shader.Find("Mueang Village/PT_Vegetation_Foliage_Shader")};
            else if(shader.Contains("Vegetation_Opaque")) result=new Material(source){shader=Shader.Find("Mueang Village/PT_Vegetation_Opaque_Shader")};
            else
            {
                result=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                if(source.HasProperty("_MainTex"))result.SetTexture("_BaseMap",source.GetTexture("_MainTex"));
                if(source.HasProperty("_Color"))result.SetColor("_BaseColor",source.GetColor("_Color"));
                if(result.HasProperty("_Smoothness"))result.SetFloat("_Smoothness",0.12f);
            }
            result.name=source.name+" URP";AssetDatabase.CreateAsset(result,path);
        }
        mapped[key]=result;return result;
    }
}
