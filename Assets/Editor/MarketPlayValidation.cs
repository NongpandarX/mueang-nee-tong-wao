using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class MarketPlayValidation
{
    private const string StageKey = "Village.FirstMeal.Stage";
    private const string Pending = "FirstMeal.ValidationPending";
    private static readonly string[] Words = { "hungry", "where", "tamsua", "mild", "papaya", "price" };
    private static double readyAt;

    static MarketPlayValidation() => EditorApplication.playModeStateChanged += OnPlayMode;

    [MenuItem("เมืองนี้ต้องเว้า/Validate Main Scene in Play Mode")]
    public static void RequestValidation()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.name != "BanBuaVillageAssets")
        {
            Debug.LogWarning("Open the saved BanBuaVillageAssets scene in Edit Mode before validation.");
            return;
        }
        SessionState.SetBool(Pending, true);
        SessionState.SetInt(StageKey, PlayerPrefs.GetInt(StageKey, -1));
        int dialect = VillageLanguage.Load().Dialect;
        SessionState.SetInt(Pending + ".dialect", dialect);
        foreach (string word in Words)
        {
            string key = WordKey(dialect, word);
            SessionState.SetInt(key, PlayerPrefs.GetInt(key, -1));
        }
        PlayerPrefs.DeleteKey(StageKey);
        EditorApplication.EnterPlaymode();
    }

    public static void RunBatch()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/BanBuaVillageAssets.unity");
        RequestValidation();
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Pending, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            readyAt = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += Check;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update -= Check;
            RestorePrefs();
        }
    }

    private static void Check()
    {
        if (EditorApplication.timeSinceStartup < readyAt) return;
        EditorApplication.update -= Check;
        bool success = false;
        try
        {
            var shop = UnityEngine.Object.FindAnyObjectByType<ShopDemoController>();
            var world = UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
            Require(shop != null && world != null, "Gameplay controllers available");
            CheckFirstMeal(shop, world);
            success = true;
            Debug.Log("FIRST_MEAL_GAME_PASSED: title, seven storyboard events, market arrival, ending, and vocabulary.");
        }
        catch (Exception exception) { Debug.LogException(exception); }
        if (Application.isBatchMode)
        {
            RestorePrefs();
            EditorApplication.Exit(success ? 0 : 1);
        }
        else EditorApplication.ExitPlaymode();
    }

    private static string WordKey(int dialect, string word) => "Village.Word." + dialect + "." + word;

    private static void RestorePrefs()
    {
        Restore(StageKey);
        int dialect = SessionState.GetInt(Pending + ".dialect", 0);
        foreach (string word in Words) Restore(WordKey(dialect, word));
        PlayerPrefs.Save();
        SessionState.EraseBool(Pending);
    }

    private static void Restore(string key)
    {
        int oldValue = SessionState.GetInt(key, -1);
        if (oldValue < 0) PlayerPrefs.DeleteKey(key);
        else PlayerPrefs.SetInt(key, oldValue);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("First meal validation failed: " + message);
    }


    private static void CheckFirstMeal(ShopDemoController shop, PlayerAndWorldController world)
    {
        var buttons = shop.GetComponentsInChildren<Button>(true);
        Require(GameObject.Find("Storyboard Locations") != null, "Scene locations installed");
        Require(world.IsLocked && GameObject.Find("Chapter start") != null, "Title opened");
        buttons.Single(b => b.name == "Play chapter").onClick.Invoke();
        Require(!world.IsLocked, "Play starts movement");
        var controller = world.PlayerTransform.GetComponent<CharacterController>();
        void Talk(Vector3 position)
        {
            shop.CloseDialogue();
            controller.enabled = false;
            world.PlayerTransform.position = position;
            controller.enabled = true;
            Require(world.InteractionOverride(), "Chapter interaction available");
            Require(shop.IsDialogueOpen && world.IsLocked, "Nearby chapter dialogue opens");
        }
        void Pick(int choice)
        {
            var button = buttons.Single(b => b.name == "Choice " + choice);
            Require(button.gameObject.activeInHierarchy, "Choice " + choice + " is visible");
            button.onClick.Invoke();
        }

        var home = GameObject.Find("Quest Giver").transform.position;
        var guide = GameObject.Find("ลุงมี").transform.position;
        var restaurant = GameObject.Find("ป้าแสง").transform.position;
        var bua = world.ShopNpc.position;
        var gate = GameObject.Find("คานประตูตลาด");
        Require(gate != null, "Market initially locked");
        controller.enabled = false;
        world.PlayerTransform.position = new Vector3(0, 1, 30.8f);
        controller.enabled = true;
        Physics.SyncTransforms();
        Require((controller.Move(Vector3.forward * 3) & CollisionFlags.Sides) != 0,
            "Closed gate physically blocks the bridge");
        Talk(bua);
        Require(!buttons.Single(b => b.name == "Choice 1").gameObject.activeInHierarchy, "Cannot skip ahead to purchase");
        Talk(home); Pick(1);
        Talk(guide); Pick(2); Pick(1);
        Talk(restaurant); Pick(2); Pick(1); Pick(2); Pick(1); Pick(2); Pick(1);
        Require(shop.Cash == 70 && shop.PapayaInBag == 0, "Order grants ingredient funds exactly once");
        Talk(bua); Pick(2); Pick(1); Pick(1); Pick(1); Pick(2);
        Require(shop.Cash == 70 && shop.ShopStock == 5, "Cancelling confirmation has no cost");
        Pick(1); Pick(1); Pick(1);
        Require(shop.Cash == 50 && shop.PapayaInBag == 1 && shop.ShopStock == 4, "Confirmed purchase");
        Talk(restaurant); Pick(1);
        Require(shop.Cash == 20 && shop.PapayaInBag == 0, "Ingredient and food payment consumed");
        Talk(home); Pick(1);
        Require(GameObject.Find("ตำซั่วบนโต๊ะ") != null && gate.activeSelf, "Food served; market awaits acceptance");
        Talk(bua); Pick(2);
        Require(gate.activeSelf, "Declining trip leaves gate closed");
        Talk(bua); Pick(1);
        Require(!gate.activeSelf && PlayerPrefs.GetInt("Village.FirstMeal.Stage") == 7, "Market opened and chapter saved");
        shop.CloseDialogue();
        controller.enabled = false;
        world.PlayerTransform.position = new Vector3(0, 1.26f, 31.2f);
        controller.enabled = true;
        Physics.SyncTransforms();
        controller.Move(Vector3.forward * 5.2f);
        Require(world.PlayerTransform.position.z >= 35, "Open gate allows walking onto the pier");
        typeof(ShopDemoController).GetMethod("TickChapterPresentation",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(shop, null);
        Require(GameObject.Find("Chapter complete") != null && world.IsLocked, "Arrival opens ending");
        buttons.Single(b => b.name == "Keep exploring").onClick.Invoke();
        Require(!world.IsLocked, "Continue exploration unlocks movement");
        shop.ToggleJournal();
        Require(GameObject.Find("Vocabulary entry").GetComponent<TMP_Text>().text.Contains("ความหมาย"), "Learned words visible");
        shop.CloseDialogue();
    }


}

