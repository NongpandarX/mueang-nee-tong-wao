using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class RuralMapVerify
{
    private const string RequestFile = "Library/RuralMapVerify.request";

    static RuralMapVerify()
    {
        EditorApplication.update += PollRequest;
    }

    private static double nextCheck;

    private static void PollRequest()
    {
        if (EditorApplication.timeSinceStartup < nextCheck)
            return;
        nextCheck = EditorApplication.timeSinceStartup + 2.0;
        RunIfRequested();
    }

    private static void RunIfRequested()
    {
        if (!File.Exists(RequestFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;

        if (SceneManager.GetActiveScene().name != "BanBuaVillageAssets")
            return;

        File.Delete(RequestFile);
        CaptureViews();
        MarketPlayValidation.RequestValidation();
    }

    [MenuItem("เมืองนี้ต้องเว้า/Capture Rural Village Views")]
    public static void CaptureViews()
    {
        Capture("Logs/RuralOverview.png", new Vector3(-2f, 18f, -18f), new Vector3(0f, 1.5f, 8f));
        Capture("Logs/RuralMarket.png", new Vector3(-10f, 5.5f, -5f), new Vector3(3f, 1.5f, 9f));
        Capture("Logs/RuralRiverside.png", new Vector3(-8f, 6.5f, 20f), new Vector3(0f, 1.0f, 34f));
        Capture("Logs/RuralBuaCloseUp.png", new Vector3(-1.2f, 2.2f, -2.5f), new Vector3(0.2f, 1.2f, 2.5f));
        Debug.Log("RURAL_VIEWS_CAPTURED: Logs/RuralOverview.png, Logs/RuralMarket.png, Logs/RuralRiverside.png, Logs/RuralBuaCloseUp.png");
    }

    private static void Capture(string path, Vector3 pos, Vector3 lookAt)
    {
        var camObj = new GameObject("TempPreviewCam");
        var cam = camObj.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt);
        cam.fieldOfView = 55f;
        cam.farClipPlane = 150f;

        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();

        File.WriteAllBytes(path, tex.EncodeToPNG());

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(camObj);
    }
}
// verify
