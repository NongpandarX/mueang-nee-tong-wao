using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class VillageUiThemeSetup
{
    const string Request="Library/VillageUiThemeSetup.request";
    static VillageUiThemeSetup(){EditorApplication.delayCall+=Apply;}
    static void Apply()
    {
        if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/BanBuaMarket.unity"||scene.isDirty)
        { Debug.LogWarning("UI_THEME_WAITING: open and save BanBuaMarket in Edit Mode."); return; }
        var canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include)
            .FirstOrDefault(c=>c.gameObject.name=="Game HUD" && c.gameObject.scene==scene);
        if(canvas==null||canvas.transform.Find("Mission HUD")==null||canvas.transform.Find("Dialogue Window")==null)
            throw new Exception("Expected saved HUD and shop dialogue were not found.");
        VillageUiTheme.Apply(canvas);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("UI theme save failed");
        File.Delete(Request);
        Debug.Log("VILLAGE_UI_THEME_SAVED: HUD and shop dialogue styled in place; quest panel themed at runtime.");
    }
}
