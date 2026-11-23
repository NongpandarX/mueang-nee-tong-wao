using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class QuestGiverSceneSetup
{
    private const string Request = "Library/QuestGiverSceneSetup.request";
    static QuestGiverSceneSetup() { EditorApplication.delayCall += Apply; }
    [MenuItem("เมืองนี้ต้องเว้า/Add Quest Giver")]
    public static void Apply()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/BanBuaMarket.unity" || scene.isDirty)
        {
            Debug.LogWarning("QUEST_GIVER_SETUP_WAITING: open BanBuaMarket and save your scene changes first.");
            return;
        }
        if (GameObject.Find("Quest Giver") != null) { File.Delete(Request); return; }
        var village = GameObject.Find("Village Expansion");
        if (village == null) throw new Exception("Village Expansion missing");
        var npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npc.name = "Quest Giver";
        npc.transform.SetParent(village.transform, false);
        npc.transform.position = new Vector3(-3f, 1f, -7f);
        string path = "Assets/Materials/Village/Quest Giver.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = "Quest Giver", color = new Color(0.8f, 0.7f, 0.16f) };
            AssetDatabase.CreateAsset(mat, path);
        }
        npc.GetComponent<Renderer>().sharedMaterial = mat;
        var labelObject = new GameObject("Quest Giver Label", typeof(TextMeshPro));
        labelObject.transform.SetParent(npc.transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 1.65f, 0f);
        var label = labelObject.GetComponent<TextMeshPro>();
        label.font = Resources.Load<TMP_FontAsset>("ThaiFont SDF");
        label.text = "ผู้มอบภารกิจ";
        label.fontSize = 3.2f;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(4f, 0.7f);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Failed to save quest NPC");
        File.Delete(Request);
        Debug.Log("QUEST_GIVER_SCENE_SAVED: NPC at (-3, 1, -7), existing scene preserved.");
    }
}
