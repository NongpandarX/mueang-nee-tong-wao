using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class QuestGiverPositionSetup
{
    const string Request = "Library/QuestGiverPosition.request";
    static QuestGiverPositionSetup() { EditorApplication.delayCall += Apply; }
    static void Apply()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/BanBuaMarket.unity" || scene.isDirty) return;
        var npc = GameObject.Find("Quest Giver");
        if (npc == null) { Debug.LogError("Quest giver missing"); return; }
        npc.transform.position = new Vector3(-3f, 1f, -2f);
        EditorSceneManager.MarkSceneDirty(scene);
        if (EditorSceneManager.SaveScene(scene))
        {
            File.Delete(Request);
            Debug.Log("QUEST_GIVER_POSITION_SAVED: visible near starting path.");
        }
    }
}
