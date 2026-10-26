using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class MarketPlayValidation
{
    private static double began;
    private static bool captured;
    private const string Request = "Library/MarketPlayValidation.request";
    static MarketPlayValidation()
    {
        EditorApplication.delayCall += Begin;
        EditorApplication.playModeStateChanged += OnState;
    }
    [MenuItem("เมืองนี้ต้องเว้า/Validate Main Scene in Play Mode")]
    public static void RequestValidation() { File.WriteAllText(Request, "requested"); Begin(); }
    private static void Begin()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (SceneManager.GetActiveScene().name != "BanBuaMarket" || SceneManager.GetActiveScene().isDirty) return;
        EditorApplication.EnterPlaymode();
    }
    private static void OnState(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
        began = EditorApplication.timeSinceStartup; captured = false;
        EditorApplication.update += Check;
    }
    private static void Check()
    {
        if (EditorApplication.timeSinceStartup - began < 3) return;
        try
        {
            if (captured)
            {
                if (EditorApplication.timeSinceStartup - began < 6) return;
                Debug.Log("MARKET_PLAY_VALIDATION_PASSED: one world/camera/canvas; serialized UI callbacks; single/multi-turn purchase; price; funds; stock; cancel; reset; dialogue lock; papaya display.");
                End(); return;
            }
            var shop = UnityEngine.Object.FindAnyObjectByType<ShopDemoController>();
            var world = UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
            Require(shop != null && world != null, "Runtime controllers");
            Require(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Length == 1, "Single camera");
            Require(UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).Length == 1, "Single UI");
            Require(UnityEngine.Object.FindAnyObjectByType<DemoRuntimeBootstrap>() == null, "No demo bootstrap");
            var cc = world.PlayerTransform.GetComponent<CharacterController>();
            cc.enabled = false; world.PlayerTransform.position = new Vector3(0, 1, 0.7f); cc.enabled = true;
            Require(world.IsNearShop, "Shop interaction range");
            shop.OpenDialogue(); Require(shop.IsDialogueOpen && world.IsLocked, "Dialogue lock");
            var input = shop.GetComponentInChildren<TMP_InputField>(true);
            var buttons = shop.GetComponentsInChildren<Button>(true);
            Action<string> send = text => { input.text = text; buttons.Single(b => b.name == "Test submit").onClick.Invoke(); };
            Action reset = () => buttons.Single(b => b.name == "Restart").onClick.Invoke();
            send("ขอซื้อบักหุ่งหนึ่งลูก"); Require(shop.Cash == 30 && shop.ShopStock == 4 && shop.QuestComplete, "Single turn");
            Require(!world.ShopNpc.parent.Find("PapayaDisplay_5").gameObject.activeSelf, "Stock visual");
            reset(); Require(shop.Cash == 50 && shop.PapayaInBag == 0 && shop.ShopStock == 5, "Reset");
            send("ขอซื้อบักหุ่ง"); send("หนึ่งลูก"); Require(shop.Cash == 30 && shop.PapayaInBag == 1, "Multi turn");
            foreach (string text in new[] { "มะละกอราคาเท่าไหร่", "ขอซื้อบักหุ่งสามลูก", "ขอซื้อบักหุ่งหกลูก" })
            { reset(); send(text); Require(shop.Cash == 50 && shop.ShopStock == 5, text); }
            reset(); send("ขอซื้อบักหุ่ง"); send("ยกเลิก"); send("หนึ่งลูก"); Require(shop.Cash == 50, "Cancel");
            buttons.Single(b => b.name == "Close").onClick.Invoke(); Require(!shop.IsDialogueOpen && !world.IsLocked, "Close unlock");
            shop.OpenDialogue(); reset(); send("ขอซื้อบักหุ่งหนึ่งลูก");
            ScreenCapture.CaptureScreenshot("Logs/MarketPlayValidation.png");
            captured = true;
        }
        catch (Exception error) { Debug.LogException(error); End(); }
    }
    private static void Require(bool condition, string message) { if (!condition) throw new Exception("Market validation failed: " + message); }
    private static void End()
    {
        EditorApplication.update -= Check;
        if (File.Exists(Request)) File.Delete(Request);
        EditorApplication.ExitPlaymode();
    }
}
