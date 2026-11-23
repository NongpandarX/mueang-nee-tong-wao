using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class VillageCharacterPolish
{
    const string Request = "Library/VillageCharacterPolish.request";
    const string Folder = "Assets/Materials/VisualPolish";
    static VillageCharacterPolish() { EditorApplication.delayCall += Apply; }
    static void Apply()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/BanBuaMarket.unity" || scene.isDirty) return;
        var world=UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        var quest=GameObject.Find("Quest Giver");
        if(world==null || world.PlayerTransform==null || world.ShopNpc==null || quest==null)
            throw new Exception("Required characters missing.");
        var skin=Mat("Character Skin",new Color(0.83f,0.59f,0.42f));
        var hair=Mat("Character Hair",new Color(0.16f,0.11f,0.09f));
        var eyes=Mat("Character Eyes",new Color(0.09f,0.08f,0.07f));
        var playerShirt=Mat("Player Indigo",new Color(0.22f,0.37f,0.51f));
        var questShirt=Mat("Quest Mustard",new Color(0.79f,0.58f,0.22f));
        var shopShirt=Mat("Shop Rust",new Color(0.71f,0.37f,0.23f));
        var cloth=Mat("Character Linen",new Color(0.89f,0.80f,0.64f));
        Character(world.PlayerTransform,playerShirt,skin,hair,eyes,cloth,1,false);
        Character(world.ShopNpc,shopShirt,skin,hair,eyes,cloth,-1,true);
        Character(quest.transform,questShirt,skin,hair,eyes,cloth,-1,false);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save character art.");
        File.Delete(Request);
        Debug.Log("VILLAGE_CHARACTERS_SAVED: player, quest giver, shopkeeper visual details; existing collider and interaction unchanged.");
    }
    static Material Mat(string name,Color color)
    {
        string path=Folder+"/"+name+".mat"; var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat!=null) return mat;
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat=new Material(shader){name=name,color=color};
        if(mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",0.08f);
        AssetDatabase.CreateAsset(mat,path); return mat;
    }
    static void Character(Transform actor,Material shirt,Material skin,Material hair,Material eyes,Material cloth,int facing,bool apron)
    {
        if(actor.Find("Character Visual Details")!=null) return;
        if(actor.TryGetComponent<Renderer>(out var body)) body.sharedMaterial=shirt;
        var details=new GameObject("Character Visual Details").transform; details.SetParent(actor,false);
        Shape(details,PrimitiveType.Sphere,"Head",new Vector3(0,0.73f,0),new Vector3(0.72f,0.76f,0.7f),skin);
        Shape(details,PrimitiveType.Sphere,"Hair",new Vector3(0,1.02f,0),new Vector3(0.76f,0.36f,0.72f),hair);
        foreach(float x in new[]{-0.16f,0.16f})
            Shape(details,PrimitiveType.Sphere,"Eye",new Vector3(x,0.78f,0.335f*facing),new Vector3(0.085f,0.10f,0.05f),eyes);
        foreach(float x in new[]{-0.5f,0.5f})
            Shape(details,PrimitiveType.Sphere,"Hand",new Vector3(x,-0.17f,0),new Vector3(0.23f,0.27f,0.23f),skin);
        Shape(details,PrimitiveType.Cube,apron?"Apron":"Belt",new Vector3(0,-0.18f,0.40f*facing),
            apron?new Vector3(0.62f,0.65f,0.055f):new Vector3(0.66f,0.12f,0.055f),cloth);
    }
    static void Shape(Transform parent,PrimitiveType type,string name,Vector3 position,Vector3 scale,Material mat)
    {
        var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent,false);
        go.transform.localPosition=position; go.transform.localScale=scale; go.GetComponent<Renderer>().sharedMaterial=mat;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
    }
}
