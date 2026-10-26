using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class TyphoonModelSetup
{
    private const string Request = "Library/TyphoonModelSetup.request";
    static TyphoonModelSetup() { EditorApplication.delayCall += Apply; }
    [MenuItem("เมืองนี้ต้องเว้า/Use Typhoon Isan v1")]
    public static async void Apply()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != MarketSceneBuilder.ScenePath || scene.isDirty) return;
        try
        {
            foreach (var speech in UnityEngine.Object.FindObjectsByType<OfflineOnnxSpeech>(FindObjectsInactive.Include))
            {
                if (speech.gameObject.scene != scene) continue;
                var serialized = new SerializedObject(speech);
                serialized.FindProperty("modelFolder").stringValue = "Models/whisper_typhoon_isan_v1";
                serialized.ApplyModifiedProperties();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Cannot save model selection");
            File.Delete(Request);
            string folder = Path.Combine(Application.streamingAssetsPath, "Models/whisper_typhoon_isan_v1");
            string result = await Task.Run(() => {
                using (var model = new WhisperOnnx(folder)) return model.ExportNotice;
            });
            Debug.Log("TYPHOON_MODEL_LOAD_PASSED: " + result + ". Encoder/decoder sessions and tokenizer loaded; microphone accuracy not tested.");
            File.WriteAllText("Logs/TyphoonModelLoad.txt", "PASS: " + result + "\nScene selection saved. ONNX sessions and tokenizer initialized; no microphone/inference accuracy test.");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            File.WriteAllText("Logs/TyphoonModelLoad.txt", "FAIL: " + error);
        }
    }
}
