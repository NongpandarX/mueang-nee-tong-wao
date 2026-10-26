using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Starts the single-scene shop demo on top of the project's existing SampleScene.</summary>
[DefaultExecutionOrder(-10000)]
public sealed class DemoRuntimeBootstrap : MonoBehaviour
{
    private PlayerAndWorldController world;
    private ShopDemoController shop;
    private OfflineOnnxSpeech speech;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateForLoadedScene()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "SampleScene") return;
        if (FindAnyObjectByType<DemoRuntimeBootstrap>() != null) return;
        new GameObject("DemoRuntimeBootstrap").AddComponent<DemoRuntimeBootstrap>();
    }

    private void Awake()
    {
        DisablePreviousSampleUiAndCamera();
    }

    private void Start()
    {
        Application.targetFrameRate = 60;

        world = gameObject.AddComponent<PlayerAndWorldController>();
        world.BuildWorld();

        speech = gameObject.AddComponent<OfflineOnnxSpeech>();
        shop = gameObject.AddComponent<ShopDemoController>();
        shop.BuildUI(transform, speech, world);
        speech.Configure(shop.RecognizedTranscriptText, shop.SpeechStatusText);

        EnsureEventSystem();
    }

    private static void DisablePreviousSampleUiAndCamera()
    {
        OfflineOnnxSpeech[] previousSpeech = FindObjectsByType<OfflineOnnxSpeech>(FindObjectsInactive.Include);
        foreach (OfflineOnnxSpeech component in previousSpeech)
        {
            if (component != null && component.gameObject != null)
                component.gameObject.SetActive(false);
        }

        Canvas[] previousCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
        foreach (Canvas canvas in previousCanvases)
        {
            if (canvas != null && canvas.gameObject.name != "Shop Demo Canvas")
                canvas.gameObject.SetActive(false);
        }

        Camera[] previousCameras = FindObjectsByType<Camera>(FindObjectsInactive.Include);
        foreach (Camera camera in previousCameras)
        {
            if (camera == null) continue;
            camera.enabled = false;
            AudioListener listener = camera.GetComponent<AudioListener>();
            if (listener != null) listener.enabled = false;
        }
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        GameObject eventSystem = new GameObject("EventSystem",
            typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
    }
}


