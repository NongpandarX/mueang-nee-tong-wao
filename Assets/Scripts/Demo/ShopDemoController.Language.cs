using System;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class ShopDemoController
{
    private VillageLanguage language;
    private GameObject journal;
    private TextMeshProUGUI journalText;
    private TextMeshProUGUI dialectText;
    private TextMeshProUGUI learningText;
    private UnityEngine.UI.Button[] choices;
    private UnityEngine.UI.Button moreChoices;
    private string lineId;
    private int choicePage;
    private int wordPage;

    private void BuildLanguageUi()
    {
        language = VillageLanguage.Load();
        Vector2 top = new Vector2(0, 1);
        var root = dialoguePanel.transform;
        foreach (string name in new[] { "Recognized transcript", "Speech status", "Microphone",
            "Text test label", "Test input", "Test submit", "Mic guidance" })
        {
            var old = root.Find(name);
            if (old != null) old.gameObject.SetActive(false);
        }

        learningText = Label(root, "Learned word", "", 17, top, top,
            new Vector2(26, -120), new Vector2(748, 30), TextAlignmentOptions.Left);
        learningText.color = new Color(0.91f, 0.69f, 0.35f);
        choices = new UnityEngine.UI.Button[3];
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            choices[i] = Button(root, "Choice " + (i + 1), "", top, top,
                new Vector2(26, -152 - 54 * i), new Vector2(748, 46), () => Choose(index));
        }
        moreChoices = Button(root, "More choices", "ตัวเลือกถัดไป", top, top,
            new Vector2(600, -329), new Vector2(174, 42), () =>
            {
                choicePage = (choicePage + 1) % ((ChoiceCount + choices.Length - 1) / choices.Length);
                RenderChoices();
            });

        Vector2 center = new Vector2(0.5f, 0.5f);
        journal = Panel(canvas.transform, "Vocabulary Journal", center, center, Vector2.zero,
            new Vector2(680, 350), new Color(0.075f, 0.13f, 0.105f, 0.98f)).gameObject;
        root = journal.transform;
        Label(root, "Title", "คลังคำศัพท์", 27, top, top,
            new Vector2(24, -18), new Vector2(480, 42), TextAlignmentOptions.Left);
        journalText = Label(root, "Vocabulary entry", "", 23, top, top,
            new Vector2(24, -82), new Vector2(632, 156), TextAlignmentOptions.TopLeft);
        var dialectButton = Button(root, "Change dialect", "", top, top,
            new Vector2(24, -274), new Vector2(235, 48), () =>
            {
                language.NextDialect();
                wordPage = 0;
                RefreshJournal();
                RefreshHud();
            });
        dialectText = dialectButton.GetComponentInChildren<TextMeshProUGUI>();
        Button(root, "Next word", "คำถัดไป", top, top,
            new Vector2(278, -274), new Vector2(138, 48), () => { wordPage++; RefreshJournal(); });
        Button(root, "Close journal", "ปิด", top, top,
            new Vector2(550, -18), new Vector2(106, 42), CloseDialogue);
        journal.SetActive(false);
        Label(canvas.transform, "Vocabulary hint", "กด K เปิดคลังคำศัพท์และเลือกภาษาถิ่น", 18,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -25),
            new Vector2(330, 38), TextAlignmentOptions.Right);
    }

    private int ChoiceCount => language.FindLine(lineId)?.choices?.Length ?? 0;

    private void ShowLine(string id)
    {
        lineId = id;
        choicePage = 0;
        SetNpcReply(language.Text(id) ?? "ไม่พบข้อความบทสนทนา");
        RenderChoices();
    }

    private void RenderChoices()
    {
        var options = language.FindLine(lineId)?.choices;
        for (int i = 0; i < choices.Length; i++)
        {
            int index = choicePage * choices.Length + i;
            bool visible = index < ChoiceCount;
            choices[i].gameObject.SetActive(visible);
            if (visible) choices[i].GetComponentInChildren<TextMeshProUGUI>().text =
                options[index].label?.Get(language.Dialect);
        }
        moreChoices.gameObject.SetActive(ChoiceCount > choices.Length);
    }

    private void Choose(int index)
    {
        if (!dialoguePanel.activeSelf) return;
        int selected = choicePage * choices.Length + index;
        if (selected >= ChoiceCount) return;
        var choice = language.FindLine(lineId).choices[selected];
        if (!string.IsNullOrEmpty(choice.action) && (!firstMeal || !ApplyMealAction(choice.action)))
        {
            SetNpcReply("ยังทำรายการไม่ได้ ลองตรวจเป้าหมายและสิ่งของในกระเป๋าก่อน");
            return;
        }
        if (choice.buyQuantity > 0)
        {
            var result = shop.TryPurchase(choice.buyQuantity, Guid.NewGuid().ToString());
            if (result != ShopPurchaseResult.Success)
            {
                SetNpcReply(result switch
                {
                    ShopPurchaseResult.NotEnoughMoney => "เงินไม่พอจ้ะ",
                    ShopPurchaseResult.OutOfStock => "ของในร้านมีไม่พอจ้ะ",
                    _ => "ยังซื้อไม่ได้จ้ะ"
                });
                return;
            }
        }
        var word = language.Unlock(choice.unlock);
        learningText.text = word == null ? "" : "คำใหม่ในคลัง  " + word.term.Get(language.Dialect);
        RefreshHud();
        if (string.IsNullOrEmpty(choice.next)) CloseDialogue();
        else ShowLine(choice.next);
    }

    private void CheckJournalShortcut()
    {
#if ENABLE_INPUT_SYSTEM
        bool pressed = UnityEngine.InputSystem.Keyboard.current?.kKey.wasPressedThisFrame == true;
#else
        bool pressed = Input.GetKeyDown(KeyCode.K);
#endif
        if (pressed) ToggleJournal();
    }

    public void ToggleJournal()
    {
        if (!built) return;
        if (journal.activeSelf) { CloseDialogue(); return; }
        if (IsDialogueOpen) return;
        journal.SetActive(true);
        player?.SetLocked(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        RefreshJournal();
        DialogueStateChanged?.Invoke(true);
    }

    private void RefreshJournal()
    {
        var words = language.words.Where(word => language.IsUnlocked(word.id)).ToArray();
        dialectText.text = "เปลี่ยนภาษา  ·  " + language.Name;
        if (words.Length == 0)
        {
            journalText.text = "ยังไม่มีคำที่ปลดล็อกในภาษานี้";
            return;
        }
        wordPage %= words.Length;
        var word = words[wordPage];
        journalText.text = $"{wordPage + 1}/{words.Length}   {word.term.Get(language.Dialect)}\n" +
            $"ความหมาย  {word.meaning}\nตัวอย่าง  {word.example?.Get(language.Dialect)}";
    }

    private string PapayaTerm => Array.Find(language.words, word => word.id == "papaya")?.term?.Get(language.Dialect) ?? "มะละกอ";
    private string QuestLine(string id) => language.Text(id)?.Replace("{word}", PapayaTerm) ?? "";
}
