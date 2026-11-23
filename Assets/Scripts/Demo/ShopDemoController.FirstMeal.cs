using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class ShopDemoController
{
    private enum MealStage { Home, Guide, Order, Buy, Return, Dinner, Invite, Market }
    private enum MealStop { Home, Guide, Restaurant, Bua, Gate }
    private const string MealSave = "Village.FirstMeal.Stage";
    private const int MealPrice = 30;
    private bool firstMeal;
    private MealStage mealStage;
    private int mealBags;
    private Transform[] mealStops;
    private GameObject mealOnTable;
    private GameObject mealGate;
    private GameObject mealMap;
    private TextMeshProUGUI mealMapText;
    private TextMeshPro mealMarker;

    private void BuildFirstMeal()
    {
        firstMeal = SceneManager.GetActiveScene().name == "BanBuaVillageAssets";
        if (!firstMeal) return;
        var home = GameObject.Find("Quest Giver").transform;
        var bua = player.ShopNpc;
        var chapter = new GameObject("First Meal — locations").transform;
        var guide = CreateMealNpc(chapter, home.Find("Quest giver visual"), "ลุงมี", new Vector3(-7, 1, 8));
        var restaurant = CreateMealNpc(chapter, bua.Find("Bua visual"), "ป้าแสง", new Vector3(12, 1, 5));
        var gate = new GameObject("ทางเข้าตลาดริมน้ำ").transform;
        gate.SetParent(chapter);
        gate.position = new Vector3(0, 1, 31);
        mealStops = new[] { home, guide, restaurant, bua, gate };
        var oldHomeLabel = home.Find("Quest Giver Label");
        if (oldHomeLabel != null) oldHomeLabel.gameObject.SetActive(false);
        mealGate = MealProp(chapter, "คานประตูตลาด", new Vector3(0, 1.25f, 32),
            new Vector3(6, .26f, .35f), new Color(.43f, .25f, .12f));
        MealProp(chapter, "เสาประตูซ้าย", new Vector3(-3, 1.35f, 32), new Vector3(.28f, 2.7f, .28f), new Color(.43f, .25f, .12f));
        MealProp(chapter, "เสาประตูขวา", new Vector3(3, 1.35f, 32), new Vector3(.28f, 2.7f, .28f), new Color(.43f, .25f, .12f));
        MealProp(chapter, "โต๊ะหน้าบ้าน", new Vector3(-6, .42f, -3), new Vector3(1.5f, .84f, .8f), new Color(.43f, .25f, .12f));
        mealOnTable = MealProp(chapter, "ตำซั่วบนโต๊ะ", new Vector3(-6, .91f, -3),
            new Vector3(.48f, .14f, .48f), new Color(.82f, .56f, .25f), PrimitiveType.Sphere);

        mealMarker = new GameObject("ป้ายจุดหมาย", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        mealMarker.transform.SetParent(chapter);
        mealMarker.font = thaiFont;
        mealMarker.fontSize = 3;
        mealMarker.alignment = TextAlignmentOptions.Center;
        mealMarker.color = new Color(1f, .85f, .44f);

        var center = new Vector2(.5f, .5f);
        var top = new Vector2(0, 1);
        var map = Panel(canvas.transform, "First Meal Map", center, center, Vector2.zero,
            new Vector2(660, 392), new Color(.075f, .13f, .105f, .98f));
        mealMap = map.gameObject;
        Label(map, "Map title", "แผนที่หมู่บ้าน · มื้อแรกในเมืองใหม่", 25, top, top,
            new Vector2(24, -18), new Vector2(490, 50), TextAlignmentOptions.Left);
        mealMapText = Label(map, "Map locations", "", 23, top, top,
            new Vector2(24, -76), new Vector2(612, 285), TextAlignmentOptions.TopLeft);
        Button(map, "Close map", "ปิด", top, top, new Vector2(548, -20), new Vector2(90, 42), CloseDialogue);
        mealMap.SetActive(false);
        canvas.transform.Find("Vocabulary hint").GetComponent<TMP_Text>().text = "K คลังคำศัพท์   ·   M แผนที่";

        player.InteractionOverride = InteractWithMealStop;
        RestoreFirstMeal();
    }

    private static Transform CreateMealNpc(Transform parent, Transform visual, string name, Vector3 position)
    {
        var npc = new GameObject(name).transform;
        npc.SetParent(parent);
        npc.position = position;
        if (visual != null)
        {
            var clone = Instantiate(visual, npc);
            clone.localPosition = visual.localPosition;
            clone.localRotation = visual.localRotation;
            clone.localScale = visual.localScale;
        }
        else
        {
            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.transform.SetParent(npc, false);
        }
        return npc;
    }

    private static GameObject MealProp(Transform parent, string name, Vector3 position, Vector3 size,
        Color color, PrimitiveType shape = PrimitiveType.Cube)
    {
        var prop = GameObject.CreatePrimitive(shape);
        prop.name = name;
        prop.transform.SetParent(parent);
        prop.transform.position = position;
        prop.transform.localScale = size;
        var renderer = prop.GetComponent<Renderer>();
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", color);
        properties.SetColor("_Color", color);
        renderer.SetPropertyBlock(properties);
        return prop;
    }

    private MealStop MealTarget => mealStage switch
    {
        MealStage.Home or MealStage.Dinner => MealStop.Home,
        MealStage.Guide => MealStop.Guide,
        MealStage.Order or MealStage.Return => MealStop.Restaurant,
        MealStage.Buy or MealStage.Invite => MealStop.Bua,
        _ => MealStop.Gate
    };

    private static string StopName(MealStop stop) => stop switch
    {
        MealStop.Home => "ป้าคำ · บ้าน",
        MealStop.Guide => "ลุงมี · ทางแยก",
        MealStop.Restaurant => "ป้าแสง · ร้านอาหาร",
        MealStop.Bua => "พี่บัว · ร้านผัก",
        _ => "ทางเข้าตลาดริมน้ำ"
    };

    private int NearbyMealStop()
    {
        int nearest = -1;
        float distance = 3.2f * 3.2f;
        for (int i = 0; i < mealStops.Length; i++)
        {
            float candidate = (mealStops[i].position - player.PlayerTransform.position).sqrMagnitude;
            if (candidate > distance) continue;
            nearest = i;
            distance = candidate;
        }
        return nearest;
    }

    private bool InteractWithMealStop()
    {
        int nearby = NearbyMealStop();
        if (nearby < 0) return true;
        var stop = (MealStop)nearby;
        string line = (stop, mealStage) switch
        {
            (MealStop.Home, MealStage.Home) => "ch_home",
            (MealStop.Guide, MealStage.Guide) => "ch_guide",
            (MealStop.Guide, _) when mealStage >= MealStage.Order => "ch_directions",
            (MealStop.Restaurant, MealStage.Order) => "ch_order",
            (MealStop.Restaurant, MealStage.Return) => "ch_return",
            (MealStop.Bua, MealStage.Buy) => "ch_bua",
            (MealStop.Home, MealStage.Dinner) => "ch_dinner",
            (MealStop.Bua, MealStage.Invite) => "ch_invite",
            (MealStop.Gate, MealStage.Market) => "ch_market",
            (MealStop.Gate, _) => "ch_gate",
            _ => "ch_wait"
        };
        OpenConversation(line, StopName(stop));
        return true;
    }

    private bool ApplyMealAction(string action)
    {
        switch (action, mealStage)
        {
            case ("Accept", MealStage.Home):
                shop.AcceptQuest();
                AdvanceMeal(MealStage.Guide);
                return true;
            case ("Directions", MealStage.Guide):
                AdvanceMeal(MealStage.Order);
                return true;
            case ("Order", MealStage.Order):
                shop.GrantIngredientMoney();
                AdvanceMeal(MealStage.Buy);
                return true;
            case ("Buy", MealStage.Buy):
                if (shop.TryPurchase(1, "first-meal-papaya") != ShopPurchaseResult.Success) return false;
                AdvanceMeal(MealStage.Return);
                return true;
            case ("Cook", MealStage.Return):
                if (!shop.TryExchangeIngredientForMeal(MealPrice)) return false;
                mealBags = 1;
                AdvanceMeal(MealStage.Dinner);
                return true;
            case ("Dinner", MealStage.Dinner):
                if (mealBags != 1) return false;
                mealBags = 0;
                AdvanceMeal(MealStage.Invite);
                return true;
            case ("UnlockMarket", MealStage.Invite):
                AdvanceMeal(MealStage.Market);
                return true;
            default:
                return false;
        }
    }

    private void RestoreFirstMeal()
    {
        mealStage = (MealStage)Mathf.Clamp(PlayerPrefs.GetInt(MealSave), 0, (int)MealStage.Market);
        shop.Reset();
        if (mealStage >= MealStage.Guide) shop.AcceptQuest();
        if (mealStage >= MealStage.Buy) shop.GrantIngredientMoney();
        if (mealStage >= MealStage.Return) shop.TryPurchase(1, "first-meal-papaya");
        if (mealStage >= MealStage.Dinner) shop.TryExchangeIngredientForMeal(MealPrice);
        mealBags = mealStage == MealStage.Dinner ? 1 : 0;
        UpdateMealProps();
    }

    private void AdvanceMeal(MealStage stage)
    {
        mealStage = stage;
        PlayerPrefs.SetInt(MealSave, (int)stage);
        PlayerPrefs.Save();
        UpdateMealProps();
        ShowChapterNotice(mealStage == MealStage.Market ? "เปิดประตูแล้ว · เดินไปที่ท่าน้ำ" : "จุดหมายใหม่ · " + StopName(MealTarget));
    }

    private void UpdateMealProps()
    {
        RefreshChapterPresentation();
        mealGate.SetActive(mealStage != MealStage.Market);
        mealOnTable.SetActive(mealStage >= MealStage.Invite);
        mealMarker.text = "◆ " + StopName(MealTarget);
        mealMarker.transform.position = mealStops[(int)MealTarget].position + Vector3.up * 2.55f;
    }

    private void UpdateMealHud()
    {
        missionText.text = mealStage switch
        {
            MealStage.Home => "มื้อแรกในเมืองใหม่ · คุยกับป้าคำ",
            MealStage.Guide => "ถามทางไปร้านป้าแสงจากลุงมี",
            MealStage.Order => "สั่งตำซั่ว 1 จาน ไม่เผ็ด",
            MealStage.Buy => "ซื้อ" + PapayaTerm + " 1 ลูกจากพี่บัว",
            MealStage.Return => "ส่งวัตถุดิบให้ป้าแสงและรับอาหาร",
            MealStage.Dinner => "นำถุงตำซั่วกลับบ้านให้ป้าคำ",
            MealStage.Invite => "เช้าวันใหม่ · คุยกับพี่บัวเรื่องตลาดริมน้ำ",
            _ => "จบบท · เปิดทางสู่ตลาดริมน้ำแล้ว"
        };
        if (mealBags > 0) bagText.text = "กระเป๋า  อาหาร 1 ถุง";
    }

    private void UpdateMealInteraction()
    {
        int nearby = NearbyMealStop();
        proximityText.gameObject.SetActive(!IsDialogueOpen && nearby >= 0);
        if (nearby >= 0) proximityText.text = "กด E · " + StopName((MealStop)nearby);
        if (player.FollowCamera != null) mealMarker.transform.rotation = player.FollowCamera.transform.rotation;
#if ENABLE_INPUT_SYSTEM
        bool pressed = UnityEngine.InputSystem.Keyboard.current?.mKey.wasPressedThisFrame == true;
#else
        bool pressed = Input.GetKeyDown(KeyCode.M);
#endif
        if (!pressed) return;
        if (mealMap.activeSelf) { CloseDialogue(); return; }
        if (IsDialogueOpen) return;
        string restaurant = mealStage >= MealStage.Order ? "ขวาของตลาด · ร้านป้าแสง" : "ร้านอาหาร · ถามทางลุงมี";
        string market = mealStage == MealStage.Market ? "เปิดแล้ว" : "ยังปิด";
        mealMapText.text = $"เหนือ · ประตูตลาดริมน้ำ ({market})\n\n" +
            $"กลาง · ลุงมีอยู่ใต้ต้นไม้ฝั่งซ้าย  /  ร้านพี่บัว\n{restaurant}\n\nใต้ · บ้านป้าคำ\n\n" +
            "จุดหมายตอนนี้  ◆ " + StopName(MealTarget);
        mealMap.SetActive(true);
        player.SetLocked(true);
        DialogueStateChanged?.Invoke(true);
    }
}
