using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class RuralMapVerify
{
    private const string RequestFile = "Library/RuralMapVerify.request";
    private static double nextCheck;

    static RuralMapVerify()
    {
        EditorApplication.update += PollRequest;
    }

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
        Capture("Logs/RuralOverview.png", new Vector3(-2f, 20f, -22f), new Vector3(0f, 2.0f, 14f));
        Capture("Logs/RuralArrivalVista.png", new Vector3(-0.8f, 2.2f, -7.2f), new Vector3(0f, 1.8f, 12f));
        Capture("Logs/RuralMarket.png", new Vector3(-10f, 5.2f, -5.5f), new Vector3(3f, 1.8f, 10f));
        Capture("Logs/RuralRiverside.png", new Vector3(-12f, 6.2f, 20f), new Vector3(-2f, 0.5f, 44f));
        Capture("Logs/RuralBuaCloseUp.png", new Vector3(-1.0f, 2.1f, -2.5f), new Vector3(0.1f, 1.25f, 2.5f));
        Capture("Logs/RuralPaddyVista.png", new Vector3(-23f, 6.5f, -24f), new Vector3(-35f, 0.8f, -3f));
        Debug.Log("RURAL_VIEWS_CAPTURED: 6 Master Edition Pure Nature 2 screenshots saved in Logs/.");
    }

    private static void Capture(string path, Vector3 pos, Vector3 lookAt)
    {
        var camObj = new GameObject("TempPreviewCam");
        var cam = camObj.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt);
        cam.fieldOfView = 55f;
        cam.farClipPlane = 300f;

        var uac = camObj.AddComponent<UniversalAdditionalCameraData>();
        uac.renderPostProcessing = true;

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
