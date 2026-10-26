using UnityEngine;

/// <summary>Connects the saved market scene without generating its world or UI.</summary>
[RequireComponent(typeof(PlayerAndWorldController), typeof(ShopDemoController), typeof(OfflineOnnxSpeech))]
public sealed class MarketSceneController : MonoBehaviour
{
    private ShopDemoController shop;
    private void Start()
    {
        var world = GetComponent<PlayerAndWorldController>();
        var speech = GetComponent<OfflineOnnxSpeech>();
        shop = GetComponent<ShopDemoController>();
        shop.BuildUI(transform, speech, world);
        speech.Configure(shop.RecognizedTranscriptText, shop.SpeechStatusText);
    }
    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        bool escape = UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (escape && shop != null)
        {
            if (shop.IsDialogueOpen) shop.CloseDialogue();
            else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }
#if ENABLE_INPUT_SYSTEM
        if (shop != null && !shop.IsDialogueOpen && UnityEngine.InputSystem.Mouse.current != null &&
            UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
        { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
#endif
    }
    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
