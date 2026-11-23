using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ShopDemoController : MonoBehaviour
{
    [SerializeField] private PlayerAndWorldController player;
    [SerializeField] private TMP_FontAsset thaiFont;
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI missionText, walletText, bagText, proximityText, npcReplyText;

    private readonly PapayaShopState shop = new PapayaShopState();
    private bool built;
    private GameObject questPanel;
    private TextMeshProUGUI questMessage;
    private Button questButton;

    public event Action<bool> DialogueStateChanged;
    public bool IsDialogueOpen => IsOpen(dialoguePanel) || IsOpen(questPanel) || IsOpen(journal)
        || IsOpen(mealMap) || IsOpen(chapterMenu) || IsOpen(chapterEnding);
    public int Cash => shop.Cash;
    public int PapayaInBag => shop.PapayaInBag;
    public int ShopStock => shop.Stock;
    public bool QuestComplete => shop.QuestComplete;
    public bool QuestAccepted => shop.QuestAccepted;
    public bool QuestReadyToTurnIn => shop.ReadyToTurnIn;

    private static bool IsOpen(GameObject panel) => panel != null && panel.activeSelf;
    public void SetThaiFont(TMP_FontAsset font) => thaiFont = font;

    public void BuildUI(Transform parent, PlayerAndWorldController controller)
    {
        if (built) return;
        player = controller;
        FindThaiFont();
        if (canvas == null)
        {
            canvas = CreateCanvas(parent);
            BuildHud();
            BuildDialogue();
        }
        else
        {
            foreach (Button button in dialoguePanel.GetComponentsInChildren<Button>(true))
            {
                if (button.name != "Close" && button.name != "Restart") continue;
                button.onClick.RemoveAllListeners();
                if (button.name == "Close") button.onClick.AddListener(CloseDialogue);
                else button.onClick.AddListener(ResetDemo);
            }
        }
        if (Application.isPlaying) BuildQuestPanel();
        VillageUiTheme.Apply(canvas);
        if (!Application.isPlaying) return;
        BuildLanguageUi();
        BuildFirstMeal();
        if (firstMeal) BuildChapterPresentation();
        built = true;
        dialoguePanel.SetActive(false);
        RefreshHud();
        if (player != null)
        {
            player.InteractionRequested += OpenDialogue;
            player.QuestInteractionRequested += OpenQuestDialogue;
            player.SetLocked(false);
        }
        if (firstMeal) ShowChapterMenu();
    }

    private void OnDestroy()
    {
        if (player == null) return;
        player.InteractionRequested -= OpenDialogue;
        player.QuestInteractionRequested -= OpenQuestDialogue;
        if (firstMeal) player.InteractionOverride = null;
    }

    private void Update()
    {
        if (!built) return;
        CheckJournalShortcut();
        if (firstMeal)
        {
            UpdateMealInteraction();
            TickChapterPresentation();
            return;
        }
        if (proximityText == null) return;
        bool nearQuest = player != null && player.IsNearestQuestGiver;
        proximityText.text = nearQuest ? "กด E เพื่อคุยกับผู้มอบภารกิจ" : "กด E เพื่อคุยกับพี่บัว";
        proximityText.gameObject.SetActive(!IsDialogueOpen && player != null && (nearQuest || player.IsNearShop));
    }

    public void OpenDialogue() => OpenConversation(shop.QuestAccepted ? "shop" : "beforeQuest", "ร้านพี่บัว");

    public void OpenConversation(string startLineId, string speaker)
    {
        if (!built || IsDialogueOpen || language.FindLine(startLineId) == null) return;
        dialoguePanel.transform.Find("Shop name").GetComponent<TMP_Text>().text = speaker;
        dialoguePanel.SetActive(true);
        player?.SetLocked(true);
        learningText.text = "";
        ShowLine(startLineId);
        DialogueStateChanged?.Invoke(true);
    }

    public void CloseDialogue()
    {
        bool wasOpen = IsDialogueOpen;
        foreach (var panel in new[] { dialoguePanel, questPanel, journal, mealMap, chapterMenu, chapterEnding })
            if (panel != null) panel.SetActive(false);
        player?.SetLocked(false);
        if (wasOpen) DialogueStateChanged?.Invoke(false);
    }

    public void ResetDemo()
    {
        if (firstMeal)
        {
            PlayerPrefs.DeleteKey(MealSave);
            PlayerPrefs.Save();
            endingShown = false;
            RestoreFirstMeal();
            ReturnToChapterSpawn();
            RefreshHud();
            CloseDialogue();
            return;
        }
        shop.Reset();
        RefreshHud();
        RefreshQuestDialogue();
        learningText.text = "";
        ShowLine("beforeQuest");
    }

    public void OpenQuestDialogue()
    {
        if (!built || IsDialogueOpen) return;
        questPanel.SetActive(true);
        player?.SetLocked(true);
        RefreshQuestDialogue();
        DialogueStateChanged?.Invoke(true);
    }

    public void OnQuestAction()
    {
        if (!shop.QuestAccepted) shop.AcceptQuest();
        else if (shop.ReadyToTurnIn) shop.TurnInQuest();
        RefreshHud();
        RefreshQuestDialogue();
    }

    private void RefreshQuestDialogue()
    {
        if (questMessage == null) return;
        string id = shop.QuestComplete ? "questDone" : shop.ReadyToTurnIn ? "questTurnIn"
            : shop.QuestAccepted ? "questActive" : "questOffer";
        questMessage.text = QuestLine(id);
        questButton.gameObject.SetActive(!shop.QuestAccepted || shop.ReadyToTurnIn);
        questButton.GetComponentInChildren<TMP_Text>(true).text = shop.ReadyToTurnIn ? "ส่งภารกิจ" : "รับภารกิจ";
    }

    private void BuildQuestPanel()
    {
        Vector2 center = new Vector2(.5f, .5f);
        Vector2 top = new Vector2(0, 1);
        var root = Panel(canvas.transform, "Quest Window", center, center, Vector2.zero,
            new Vector2(680, 270), new Color(.075f, .13f, .105f, .97f));
        questPanel = root.gameObject;
        Label(root, "Quest giver name", "ผู้มอบภารกิจ", 26, top, top,
            new Vector2(24, -17), new Vector2(500, 42), TextAlignmentOptions.Left);
        Button(root, "Quest close", "ปิด", top, top, new Vector2(576, -18), new Vector2(78, 40), CloseDialogue);
        questMessage = Label(root, "Quest message", "", 22, top, top,
            new Vector2(24, -70), new Vector2(632, 105), TextAlignmentOptions.Left);
        questButton = Button(root, "Quest action", "", top, top, new Vector2(24, -199), new Vector2(190, 48), OnQuestAction);
        questPanel.SetActive(false);
    }

    private void BuildHud()
    {
        Vector2 top = new Vector2(0, 1);
        var root = Panel(canvas.transform, "Mission HUD", top, top, new Vector2(22, -22),
            new Vector2(420, 126), new Color(.075f, .13f, .105f, .94f));
        missionText = Label(root, "Mission", "", 20, top, top,
            new Vector2(18, -16), new Vector2(385, 48), TextAlignmentOptions.Left);
        walletText = Label(root, "Wallet", "", 18, top, top,
            new Vector2(18, -72), new Vector2(165, 40), TextAlignmentOptions.Left);
        bagText = Label(root, "Inventory", "", 18, top, top,
            new Vector2(190, -72), new Vector2(208, 40), TextAlignmentOptions.Left);
        var bottom = new Vector2(.5f, 0);
        proximityText = Label(canvas.transform, "Shop prompt", "", 24, bottom, bottom,
            new Vector2(0, 56), new Vector2(500, 48), TextAlignmentOptions.Center);
    }

    private void BuildDialogue()
    {
        var bottom = new Vector2(.5f, 0);
        var top = new Vector2(0, 1);
        var root = Panel(canvas.transform, "Dialogue Window", bottom, bottom, new Vector2(0, 20),
            new Vector2(800, 390), new Color(.075f, .13f, .105f, .97f));
        dialoguePanel = root.gameObject;
        Label(root, "Shop name", "ร้านพี่บัว", 26, top, top,
            new Vector2(26, -16), new Vector2(530, 42), TextAlignmentOptions.Left);
        Button(root, "Close", "ปิด", top, top, new Vector2(696, -18), new Vector2(78, 40), CloseDialogue);
        npcReplyText = Label(root, "NPC reply", "", 22, top, top,
            new Vector2(26, -68), new Vector2(748, 55), TextAlignmentOptions.Left);
        Button(root, "Restart", "เริ่มใหม่", top, top, new Vector2(26, -329), new Vector2(125, 42), ResetDemo);
    }

    private void RefreshHud()
    {
        if (player != null && player.ShopNpc != null)
        {
            for (int i = 1; i <= PapayaShopState.StartingStock; i++)
            {
                var fruit = player.ShopNpc.parent.Find("PapayaDisplay_" + i);
                if (fruit != null) fruit.gameObject.SetActive(i <= shop.Stock);
            }
        }
        walletText.text = "เงิน  " + shop.Cash + " บาท";
        bagText.text = "กระเป๋า  มะละกอ " + shop.PapayaInBag + " ลูก";
        if (firstMeal) { UpdateMealHud(); return; }
        missionText.text = shop.QuestComplete ? "ภารกิจสำเร็จ  ส่ง" + PapayaTerm + "แล้ว"
            : shop.ReadyToTurnIn ? "ภารกิจ  กลับไปส่ง" + PapayaTerm
            : shop.QuestAccepted ? "ภารกิจ  ซื้อ" + PapayaTerm + " 1 ลูกจากร้านพี่บัว"
            : "ภารกิจ  คุยกับผู้มอบภารกิจ";
    }

    private void SetNpcReply(string value) => npcReplyText.text = value;

    private void FindThaiFont()
    {
        if (thaiFont != null) return;
        thaiFont = Resources.Load<TMP_FontAsset>("ThaiFont SDF");
#if UNITY_EDITOR
        if (thaiFont == null)
            thaiFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/ThaiFont SDF.asset");
#endif
    }


    private Canvas CreateCanvas(Transform parent)
    {
        GameObject go = new GameObject("Game HUD", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        if (parent != null) go.transform.SetParent(parent, false);
        Canvas created = go.GetComponent<Canvas>();
        created.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        return created;
    }

    private RectTransform Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPosition, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = new Vector2(anchorMin.x, anchorMin.y);
        rect.anchoredPosition = anchoredPosition; rect.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return rect;
    }

    private TextMeshProUGUI Label(Transform parent, string name, string value, float size,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 dimensions,
        TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = new Vector2(anchorMin.x, anchorMin.y);
        rect.anchoredPosition = anchoredPosition; rect.sizeDelta = dimensions;
        TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
        label.text = value; label.fontSize = size; label.color = Color.white; label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal; label.raycastTarget = false;
        if (thaiFont != null) label.font = thaiFont;
        return label;
    }

    private Button Button(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = Panel(parent, name, anchorMin, anchorMax, position, size,
            new Color(0.12f, 0.36f, 0.49f, 1f));
        Button button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.12f, 0.36f, 0.49f, 1f);
        colors.highlightedColor = new Color(0.19f, 0.48f, 0.62f, 1f);
        colors.pressedColor = new Color(0.07f, 0.26f, 0.37f, 1f);
        button.colors = colors;
        button.onClick.AddListener(action);
        TextMeshProUGUI caption = Label(rect, name + " Text", text, 18, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        caption.rectTransform.offsetMin = new Vector2(6f, 4f);
        caption.rectTransform.offsetMax = new Vector2(-6f, -4f);
        return button;
    }

    }


