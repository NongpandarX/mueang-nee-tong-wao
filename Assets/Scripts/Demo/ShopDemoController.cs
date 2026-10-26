using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Runtime UI, stateful Thai shop conversation, and testable economy for the one-shop demo.</summary>
public sealed class ShopDemoController : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private MonoBehaviour speechProviderComponent;
    [SerializeField] private PlayerAndWorldController player;
    [SerializeField] private TMP_FontAsset thaiFont;

    private ISpeechToTextProvider speechInput;
    private readonly PapayaShopState shop = new PapayaShopState();
    private readonly ShopConversationInterpreter conversation = new ShopConversationInterpreter();
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI missionText;
    [SerializeField] private TextMeshProUGUI walletText;
    [SerializeField] private TextMeshProUGUI bagText;
    [SerializeField] private TextMeshProUGUI proximityText;
    [SerializeField] private TextMeshProUGUI npcReplyText;
    [SerializeField] private TextMeshProUGUI recognizedText;
    [SerializeField] private TextMeshProUGUI speechStatusText;
    [SerializeField] private TextMeshProUGUI micButtonText;
    [SerializeField] private Button microphoneButton;
    [SerializeField] private TMP_InputField testInput;
    private bool built;
    private string lastHandledTranscript;
    private float lastHandledAt = -10f;
    private bool discardNextSpeechResult;

    public event Action<bool> DialogueStateChanged;
    public bool IsDialogueOpen { get { return dialoguePanel != null && dialoguePanel.activeSelf; } }
    public Button MicrophoneButton { get { return microphoneButton; } }
    public TMP_Text SpeechStatusText { get { return speechStatusText; } }
    public TMP_Text RecognizedTranscriptText { get { return recognizedText; } }
    public int Cash { get { return shop.Cash; } }
    public int PapayaInBag { get { return shop.PapayaInBag; } }
    public int ShopStock { get { return shop.Stock; } }
    public bool QuestComplete { get { return shop.QuestComplete; } }

    public void SetThaiFont(TMP_FontAsset font) { thaiFont = font; }

    /// <summary>Build the complete basic Canvas and bind the speech/player components.</summary>
    public void BuildUI(Transform parent, ISpeechToTextProvider speech, PlayerAndWorldController controller)
    {
        speechInput = speech;
        speechProviderComponent = speech as MonoBehaviour;
        player = controller;
        if (built) return;

        if (canvas == null)
        {
            canvas = CreateCanvas(parent);
            FindThaiFont();
            BuildHud();
            BuildDialogue();
        }
        else
        {
            foreach (Button button in dialoguePanel.GetComponentsInChildren<Button>(true))
            {
                button.onClick.RemoveAllListeners();
                switch (button.name)
                {
                    case "Close": button.onClick.AddListener(CloseDialogue); break;
                    case "Microphone": button.onClick.AddListener(OnMicrophonePressed); break;
                    case "Test submit": button.onClick.AddListener(SubmitTestText); break;
                    case "Restart": button.onClick.AddListener(ResetDemo); break;
                }
            }
            testInput.onSubmit.RemoveAllListeners();
            testInput.onSubmit.AddListener(_ => SubmitTestText());
        }
        micButtonText = microphoneButton.GetComponentInChildren<TextMeshProUGUI>(true);
        built = true;
        dialoguePanel.SetActive(false);
        RefreshHud();
        BindSpeech(speechInput);
        if (player != null)
        {
            player.InteractionRequested += OpenDialogue;
            player.SetLocked(false);
        }
        if (Application.isPlaying)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void Awake()
    {
        if (speechInput == null && speechProviderComponent != null)
            speechInput = speechProviderComponent as ISpeechToTextProvider;
        if (speechInput == null)
        {
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                ISpeechToTextProvider candidate = components[i] as ISpeechToTextProvider;
                if (candidate == null) continue;
                speechInput = candidate;
                speechProviderComponent = components[i];
                break;
            }
        }
        if (player == null)
            player = FindAnyObjectByType<PlayerAndWorldController>();
    }

    private void OnDestroy()
    {
        BindSpeech(null);
        if (player != null) player.InteractionRequested -= OpenDialogue;
    }

    private void Update()
    {
        if (!built) return;
        if (proximityText != null)
            proximityText.gameObject.SetActive(dialoguePanel != null && !dialoguePanel.activeSelf &&
                                                player != null && player.IsNearShop);
        RefreshMicrophoneButton();
    }

    public void OpenDialogue()
    {
        if (!built || dialoguePanel == null) return;
        bool wasOpen = dialoguePanel.activeSelf;
        if (player != null) player.SetLocked(true);
        dialoguePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetNpcReply("สวัสดีจ้ะ อยากซื้ออะไรบอกพี่บัวได้เลย");
        if (speechStatusText != null && speechInput == null)
            speechStatusText.text = "เสียงยังไม่พร้อม — ใช้โหมดทดสอบข้อความได้";
        else if (speechStatusText != null && String.IsNullOrEmpty(speechStatusText.text))
            speechStatusText.text = "พร้อมรับเสียง";
        if (!wasOpen && DialogueStateChanged != null) DialogueStateChanged(true);
    }

    public void CloseDialogue()
    {
        bool wasOpen = dialoguePanel != null && dialoguePanel.activeSelf;
        if (speechInput != null && (speechInput.IsRecording || speechInput.IsProcessing))
        {
            discardNextSpeechResult = true;
            if (speechInput.IsRecording) speechInput.StopRecording();
        }
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (player != null) player.SetLocked(false);
        if (Application.isPlaying)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        if (wasOpen && DialogueStateChanged != null) DialogueStateChanged(false);
    }

    public void ResetDemo()
    {
        if (speechInput != null && (speechInput.IsRecording || speechInput.IsProcessing))
        {
            discardNextSpeechResult = true;
            if (speechInput.IsRecording) speechInput.StopRecording();
        }
        shop.Reset();
        conversation.Reset();
        lastHandledTranscript = null;
        lastHandledAt = -10f;
        RefreshHud();
        SetNpcReply("เริ่มใหม่แล้วจ้ะ มีเงิน 50 บาท ภารกิจคือซื้อมะละกอ 1 ลูก");
        if (recognizedText != null) recognizedText.text = "ข้อความที่ได้ยินจะแสดงตรงนี้";
        if (testInput != null) testInput.text = String.Empty;
    }

    /// <summary>Public UnityEvent target for the mic button.</summary>
    public void ToggleMicrophone()
    {
        if (speechInput == null)
        {
            if (speechStatusText != null)
                speechStatusText.text = "เสียงยังไม่พร้อม — ใช้โหมดทดสอบข้อความด้านล่าง";
            return;
        }
        if (speechInput.IsProcessing) return;
        if (speechInput.IsRecording) speechInput.StopRecording();
        else
        {
            // A previous stop can finish without a transcript (for example, silence).
            discardNextSpeechResult = false;
            speechInput.StartRecording();
        }
        RefreshMicrophoneButton();
    }

    public void OnMicrophonePressed() { ToggleMicrophone(); }

    /// <summary>Public UnityEvent target for the text-test submit button.</summary>
    public void SubmitTestText()
    {
        if (testInput == null || String.IsNullOrWhiteSpace(testInput.text))
        {
            SetNpcReply("พิมพ์ประโยคทดสอบก่อนนะจ๊ะ");
            return;
        }
        HandlePlayerText(testInput.text, false);
        testInput.text = String.Empty;
    }

    /// <summary>Can be called by tests or other scene code; returns the NPC reply.</summary>
    public string SubmitTextForTest(string text)
    {
        string reply = conversation.Process(text, shop);
        RefreshHud();
        return reply;
    }

    /// <summary>Submit a recognized utterance or a line supplied by another input provider.</summary>
    public void ProcessPlayerText(string text) { HandlePlayerText(text, true); }

    /// <summary>Allows a scene or provider to display status when it has its own lifecycle.</summary>
    public void SetSpeechStatus(string status)
    {
        if (speechStatusText != null)
            speechStatusText.text = String.IsNullOrWhiteSpace(status) ? "พร้อมรับเสียง" : status;
    }

    private void BindSpeech(ISpeechToTextProvider speech)
    {
        if (speechInput != null)
        {
            speechInput.TranscriptReady -= OnTranscriptReady;
            speechInput.StatusChanged -= OnSpeechStatus;
        }
        speechInput = speech;
        if (speechInput != null)
        {
            speechInput.TranscriptReady += OnTranscriptReady;
            speechInput.StatusChanged += OnSpeechStatus;
        }
    }

    private void OnTranscriptReady(string text)
    {
        if (!IsDialogueOpen || discardNextSpeechResult)
        {
            discardNextSpeechResult = false;
            return;
        }
        HandlePlayerText(text, true);
    }

    private void OnSpeechStatus(string status)
    {
        if (speechStatusText != null)
            speechStatusText.text = String.IsNullOrWhiteSpace(status) ? "พร้อมรับเสียง" : status;
        RefreshMicrophoneButton();
    }

    private void HandlePlayerText(string text, bool fromSpeech)
    {
        if (String.IsNullOrWhiteSpace(text)) return;
        // Some providers can invoke completion twice for one recording. Ignore immediate repeats.
        string normalized = Regex.Replace(text.Trim(), @"\s+", "");
        if (fromSpeech && normalized == lastHandledTranscript && Time.unscaledTime - lastHandledAt < 2f)
            return;
        lastHandledTranscript = normalized;
        lastHandledAt = Time.unscaledTime;
        if (recognizedText != null)
            recognizedText.text = (fromSpeech ? "ได้ยินว่า: " : "ข้อความทดสอบ: ") + text;

        string reply = conversation.Process(text, shop);
        SetNpcReply(reply);
        RefreshHud();
    }

    private void BuildHud()
    {
        RectTransform card = Panel(canvas.transform, "Mission HUD", new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(445f, 134f),
            new Color(0.055f, 0.085f, 0.12f, 0.88f));
        missionText = Label(card, "Mission", "ภารกิจ  ซื้อมะละกอ 1 ลูกจากร้านพี่บัว", 21,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -14f), new Vector2(-36f, 36f), TextAlignmentOptions.Left);
        walletText = Label(card, "Wallet", "เงิน  50 บาท", 19, new Vector2(0f, 1f), new Vector2(0.55f, 1f),
            new Vector2(18f, -57f), new Vector2(-18f, 30f), TextAlignmentOptions.Left);
        bagText = Label(card, "Inventory", "กระเป๋า  มะละกอ 0 ลูก", 19, new Vector2(0.52f, 1f), new Vector2(1f, 1f),
            new Vector2(8f, -57f), new Vector2(-22f, 30f), TextAlignmentOptions.Left);
        proximityText = Label(canvas.transform, "Shop prompt", "กด E เพื่อพูดคุยกับพี่บัว", 26,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(460f, 48f), TextAlignmentOptions.Center);
        proximityText.fontStyle = FontStyles.Bold;
    }

    private void BuildDialogue()
    {
        dialoguePanel = Panel(canvas.transform, "Dialogue Window", new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(800f, 420f),
            new Color(0.035f, 0.055f, 0.075f, 0.96f)).gameObject;
        RectTransform root = dialoguePanel.GetComponent<RectTransform>();
        Label(root, "Shop name", "ร้านพี่บัว", 26, new Vector2(0f, 1f), new Vector2(0.65f, 1f),
            new Vector2(22f, -12f), new Vector2(-10f, 42f), TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
        Button(root, "Close", "ปิด", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -14f),
            new Vector2(94f, 42f), CloseDialogue);
        npcReplyText = Label(root, "NPC reply", "สวัสดีจ้ะ อยากซื้ออะไรบอกพี่บัวได้เลย", 22,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -61f), new Vector2(-44f, 58f), TextAlignmentOptions.Left);
        npcReplyText.maxVisibleLines = 2;
        npcReplyText.overflowMode = TextOverflowModes.Ellipsis;
        recognizedText = Label(root, "Recognized transcript", "ข้อความที่ได้ยินจะแสดงตรงนี้", 17,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -125f), new Vector2(-44f, 46f), TextAlignmentOptions.Left);
        recognizedText.maxVisibleLines = 2;
        recognizedText.overflowMode = TextOverflowModes.Ellipsis;
        recognizedText.color = new Color(0.79f, 0.88f, 0.95f, 1f);
        speechStatusText = Label(root, "Speech status", "พร้อมรับเสียง", 16,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -172f), new Vector2(-44f, 34f), TextAlignmentOptions.Left);
        speechStatusText.maxVisibleLines = 1;
        speechStatusText.overflowMode = TextOverflowModes.Ellipsis;
        microphoneButton = Button(root, "Microphone", "เริ่มพูด", new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(22f, -217f), new Vector2(210f, 48f), OnMicrophonePressed);
        Label(root, "Text test label", "โหมดทดสอบข้อความ (ใช้ได้เมื่อเสียงยังไม่พร้อม)", 16,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(250f, -213f), new Vector2(-275f, 32f), TextAlignmentOptions.Left);
        testInput = CreateInput(root, "Test input", new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(22f, -278f), new Vector2(-154f, 48f), "เช่น ขอซื้อบักหุ่งหนึ่งลูก");
        Button(root, "Test submit", "ส่งข้อความ", new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-22f, -278f), new Vector2(125f, 48f), SubmitTestText);
        Button(root, "Restart", "เริ่มใหม่", new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(22f, 16f), new Vector2(130f, 42f), ResetDemo);
        Label(root, "Mic guidance", "พูดสั้น ๆ เช่น ขอซื้อบักหุ่งหนึ่งลูก แล้วกดปุ่มหยุด", 15,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(165f, 18f), new Vector2(-180f, 36f), TextAlignmentOptions.Left);
    }

    private void RefreshHud()
    {
        if (player != null && player.ShopNpc != null)
        {
            Transform worldRoot = player.ShopNpc.parent;
            for (int i = 1; i <= PapayaShopState.StartingStock; i++)
            {
                Transform fruit = worldRoot.Find("PapayaDisplay_" + i);
                if (fruit != null) fruit.gameObject.SetActive(i <= shop.Stock);
            }
        }
        if (walletText != null) walletText.text = "เงิน  " + shop.Cash + " บาท";
        if (bagText != null) bagText.text = "กระเป๋า  มะละกอ " + shop.PapayaInBag + " ลูก";
        if (missionText != null)
            missionText.text = shop.QuestComplete ? "ภารกิจสำเร็จ  ซื้อมะละกอแล้ว" : "ภารกิจ  ซื้อมะละกอ 1 ลูกจากร้านพี่บัว";
    }

    private void RefreshMicrophoneButton()
    {
        if (micButtonText == null || microphoneButton == null) return;
        if (speechInput != null && speechInput.IsProcessing)
        {
            micButtonText.text = "กำลังประมวลผล...";
            microphoneButton.interactable = false;
            return;
        }
        microphoneButton.interactable = true;
        micButtonText.text = speechInput != null && speechInput.IsRecording ? "หยุดพูด" : "เริ่มพูด";
    }

    private void SetNpcReply(string text)
    {
        if (npcReplyText != null) npcReplyText.text = text;
    }

    private void FindThaiFont()
    {
        if (thaiFont != null) return;
        thaiFont = Resources.Load<TMP_FontAsset>("ThaiFont SDF");
        if (thaiFont != null) return;
#if UNITY_EDITOR
        thaiFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/ThaiFont SDF.asset");
        if (thaiFont != null) return;
#endif
        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < fonts.Length; i++)
        {
            if (fonts[i] != null && fonts[i].name.IndexOf("Thai", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                thaiFont = fonts[i];
                break;
            }
        }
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

    private TMP_InputField CreateInput(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size, string placeholder)
    {
        RectTransform rect = Panel(parent, name, anchorMin, anchorMax, position, size,
            new Color(0.92f, 0.95f, 0.97f, 1f));
        TMP_InputField field = rect.gameObject.AddComponent<TMP_InputField>();
        TextMeshProUGUI text = Label(rect, "Text", "", 18, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, TextAlignmentOptions.Left);
        text.color = new Color(0.08f, 0.10f, 0.13f, 1f);
        text.rectTransform.offsetMin = new Vector2(10f, 5f);
        text.rectTransform.offsetMax = new Vector2(-10f, -5f);
        TextMeshProUGUI hint = Label(rect, "Placeholder", placeholder, 17, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, TextAlignmentOptions.Left);
        hint.color = new Color(0.42f, 0.46f, 0.50f, 1f);
        hint.rectTransform.offsetMin = new Vector2(10f, 5f);
        hint.rectTransform.offsetMax = new Vector2(-10f, -5f);
        field.textComponent = text;
        field.placeholder = hint;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.onSubmit.AddListener(delegate (string _) { SubmitTestText(); });
        return field;
    }

}




