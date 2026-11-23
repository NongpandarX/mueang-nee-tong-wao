using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class VillageCharacterHeadAdjustment
{
    const string Request="Library/VillageCharacterHeadAdjustment.request";
    static VillageCharacterHeadAdjustment(){EditorApplication.delayCall+=Apply;}
    static void Apply()
    {
        if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling) return;
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/BanBuaMarket.unity"||scene.isDirty)return;
        var world=UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        var giver=GameObject.Find("Quest Giver");
        if(world==null||giver==null)throw new Exception("Missing characters");
        foreach(var actor in new[]{world.PlayerTransform,world.ShopNpc,giver.transform})
        {
            var detail=actor.Find("Character Visual Details");
            if(detail==null)throw new Exception("Missing character details");
            foreach(Transform part in detail)
            {
                var p=part.localPosition;
                if(part.name=="Head")p.y=1.14f;
                else if(part.name=="Hair")p.y=1.43f;
                else if(part.name=="Eye")p.y=1.19f;
                else continue;
                part.localPosition=p;
            }
        }
        var label=giver.transform.Find("Quest Giver Label");
        if(label!=null)label.localPosition=new Vector3(0,2.05f,0);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Cannot save head adjustment");
        File.Delete(Request); Debug.Log("VILLAGE_HEAD_ADJUSTMENT_SAVED");
    }
}
