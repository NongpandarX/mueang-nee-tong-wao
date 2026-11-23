using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class AssetVillageCharacterPose
{
    const string Request="Library/AssetVillageCharacterPose.request";
    static AssetVillageCharacterPose(){EditorApplication.delayCall+=Apply;}
    static void Apply()
    {
        if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/BanBuaVillageAssets.unity"||scene.isDirty)return;
        var world=UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        var giver=GameObject.Find("Quest Giver");
        if(world==null||world.PlayerTransform==null||world.ShopNpc==null||giver==null)throw new Exception("Characters missing");
        Pose(world.PlayerTransform,"Player visual");
        Pose(world.ShopNpc,"Bua visual");
        Pose(giver.transform,"Quest giver visual");
        var oldRoot=world.ShopNpc.parent;
        foreach(string name in new[]{"Obstacle_Left","Obstacle_Right"})
        { var obstacle=oldRoot.Find(name); if(obstacle!=null)obstacle.gameObject.SetActive(false); }
        giver.transform.position=new Vector3(-4f,1f,-2f);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Pose scene save failed");
        File.Delete(Request);
        Debug.Log("ASSET_VILLAGE_POSE_SAVED: lowered arms on 3 prefab characters, removed old primitive obstacles, adjusted giver.");
    }
    static void Pose(Transform actor,string name)
    {
        var model=actor.Find(name);if(model==null)throw new Exception("Character prefab missing: "+name);
        var animator=model.GetComponent<Animator>();if(animator!=null && animator.runtimeAnimatorController==null)animator.enabled=false;
        foreach(string side in new[]{"Left","Right"})
        {
            var nodes=model.GetComponentsInChildren<Transform>(true);
            var upper=nodes.FirstOrDefault(t=>t.name=="PT_"+side+"Arm");
            var lower=nodes.FirstOrDefault(t=>t.name=="PT_"+side+"ForeArm");
            var hand=nodes.FirstOrDefault(t=>t.name=="PT_"+side+"Hand");
            if(upper==null||lower==null||hand==null)throw new Exception("Missing "+side+" arm rig for "+name);
            var direction=lower.position-upper.position;
            float sign=Mathf.Sign(actor.InverseTransformDirection(direction).x);
            if(Mathf.Abs(sign)<0.5f)sign=side=="Left"?-1:1;
            var target=actor.TransformDirection(new Vector3(sign*0.22f,-1,0.05f)).normalized;
            if(direction.sqrMagnitude>0.00001f)upper.rotation=Quaternion.FromToRotation(direction,target)*upper.rotation;
            direction=hand.position-lower.position;
            if(direction.sqrMagnitude>0.00001f)lower.rotation=Quaternion.FromToRotation(direction,target)*lower.rotation;
        }
    }
}
