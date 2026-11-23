using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class PlayerWalkSetup
{
    const string Request="Library/PlayerWalkSetup.request";
    static PlayerWalkSetup(){EditorApplication.delayCall+=Apply;}
    static void Apply()
    {
        if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/BanBuaVillageAssets.unity"||scene.isDirty)
        {Debug.LogWarning("PLAYER_WALK_WAITING: open and save BanBuaVillageAssets in Edit Mode.");return;}
        var world=UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
        if(world==null||world.PlayerTransform==null||world.PlayerTransform.Find("Player visual")==null)
            throw new Exception("Player rig missing");
        if(world.PlayerTransform.GetComponent<PlayerWalkAnimator>()==null)
            world.PlayerTransform.gameObject.AddComponent<PlayerWalkAnimator>();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Cannot save walk component");
        File.Delete(Request);
        Debug.Log("PLAYER_WALK_SETUP_SAVED: procedural animation attached to player rig.");
    }
}
