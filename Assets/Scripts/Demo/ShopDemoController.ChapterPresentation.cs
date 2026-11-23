using TMPro;
using UnityEngine;

public sealed partial class ShopDemoController
{
    private GameObject chapterMenu;
    private GameObject chapterEnding;
    private TMP_Text startCaption;
    private TMP_Text chapterNotice;
    private GameObject cookingBowl;
    private Transform vegetableCart;
    private Light villageSun;
    private Color daylight;
    private float daylightIntensity;
    private float noticeUntil;
    private bool endingShown;
    private Vector3 chapterSpawn;

    private void BuildChapterPresentation()
    {
        chapterSpawn = player.PlayerTransform.position;
        var center = new Vector2(.5f, .5f);
        var top = new Vector2(0, 1);
        var backdrop = new Color(.055f, .095f, .083f, .99f);
        var menu = Panel(canvas.transform, "Chapter start", center, center, Vector2.zero,
            new Vector2(720, 392), backdrop);
        chapterMenu = menu.gameObject;
        ChapterLabel(menu, "Game title", "เมืองนี้ต้องเว้า", 41, 38, 70);
        ChapterLabel(menu, "Chapter title", "บทที่ 1  มื้อแรกในเมืองใหม่", 25, 120, 50);
        ChapterLabel(menu, "Controls", "WASD เดิน   E คุย   K คลังคำศัพท์   M แผนที่", 18, 188, 40);
        var start = Button(menu, "Play chapter", "เล่น", top, top,
            new Vector2(190, -250), new Vector2(340, 53), StartChapter);
        startCaption = start.GetComponentInChildren<TMP_Text>();
        Button(menu, "New chapter", "เริ่มบทใหม่", top, top,
            new Vector2(240, -323), new Vector2(240, 44), () =>
            {
                ResetDemo();
                StartChapter();
            });

        var ending = Panel(canvas.transform, "Chapter complete", center, center, Vector2.zero,
            new Vector2(720, 340), backdrop);
        chapterEnding = ending.gameObject;
        ChapterLabel(ending, "Ending title", "จบบท  มื้อแรกในเมืองใหม่", 34, 40, 65);
        ChapterLabel(ending, "Ending summary", "ทำอาหารมื้อแรกสำเร็จ และเดินทางมาถึงตลาดริมน้ำแล้ว", 22, 122, 63);
        Button(ending, "Keep exploring", "เดินสำรวจต่อ", top, top,
            new Vector2(103, -229), new Vector2(236, 54), CloseDialogue);
        Button(ending, "Back to title", "กลับหน้าแรก", top, top,
            new Vector2(381, -229), new Vector2(236, 54), ShowChapterMenu);
        chapterEnding.SetActive(false);

        chapterNotice = Label(canvas.transform, "Chapter event", "", 22,
            new Vector2(.5f, 1), new Vector2(.5f, 1),
            new Vector2(0, -76), new Vector2(650, 54), TextAlignmentOptions.Center);
        chapterNotice.color = new Color(1f, .86f, .56f);
        chapterNotice.gameObject.SetActive(false);

        var locations = GameObject.Find("First Meal — locations").transform;
        cookingBowl = MealProp(locations, "ชามตำซั่วร้านป้าแสง", new Vector3(12.5f, 1.23f, 6.7f),
            new Vector3(.62f, .16f, .62f), new Color(.88f, .53f, .28f), PrimitiveType.Sphere);
        cookingBowl.GetComponent<Collider>().enabled = false;
        vegetableCart = new GameObject("รถเข็นผักพี่บัว").transform;
        vegetableCart.SetParent(locations);
        vegetableCart.position = new Vector3(2.45f, 0, 3.85f);
        var wood = new Color(.46f, .25f, .12f);
        MealProp(vegetableCart, "กระบะรถเข็น", vegetableCart.position + Vector3.up * .64f,
            new Vector3(1.25f, .24f, 1.8f), wood);
        foreach (float side in new[] { -.66f, .66f })
        {
            var wheel = MealProp(vegetableCart, "ล้อรถเข็น",
                vegetableCart.position + new Vector3(side, .36f, 0),
                new Vector3(.74f, .10f, .74f), wood, PrimitiveType.Cylinder);
            wheel.transform.rotation = Quaternion.Euler(0, 0, 90);
        }
        for (int i = 0; i < 3; i++)
            MealProp(vegetableCart, "ผลไม้บนรถเข็น",
                vegetableCart.position + new Vector3((i - 1) * .28f, .86f, .12f),
                new Vector3(.22f, .22f, .33f), new Color(.48f, .62f, .24f), PrimitiveType.Sphere);
        var lightObject = GameObject.Find("Afternoon Sun");
        if (lightObject != null)
        {
            villageSun = lightObject.GetComponent<Light>();
            daylight = villageSun.color;
            daylightIntensity = villageSun.intensity;
        }
        RefreshChapterPresentation();
    }

    private void ChapterLabel(Transform parent, string name, string value, int size, float y, float height)
    {
        var top = new Vector2(0, 1);
        var label = Label(parent, name, value, size, top, top,
            new Vector2(24, -y), new Vector2(672, height), TextAlignmentOptions.Center);
        label.color = new Color(1f, .9f, .72f);
    }

    private void ShowChapterMenu()
    {
        CloseDialogue();
        startCaption.text = mealStage == MealStage.Home ? "เริ่มเล่น" : "เล่นต่อ";
        chapterMenu.SetActive(true);
        player.SetLocked(true);
    }

    private void ReturnToChapterSpawn()
    {
        var controller = player.PlayerTransform.GetComponent<CharacterController>();
        controller.enabled = false;
        player.PlayerTransform.position = chapterSpawn;
        controller.enabled = true;
    }

    private void StartChapter()
    {
        CloseDialogue();
        ShowChapterNotice(mealStage == MealStage.Home ? "มื้อแรกในเมืองใหม่" : "จุดหมาย  " + StopName(MealTarget));
    }

    private void ShowChapterNotice(string message)
    {
        chapterNotice.text = message;
        chapterNotice.gameObject.SetActive(true);
        noticeUntil = Time.unscaledTime + 3.5f;
    }

    private void RefreshChapterPresentation()
    {
        if (chapterMenu == null) return;
        cookingBowl.SetActive(mealStage == MealStage.Dinner);
        vegetableCart.gameObject.SetActive(mealStage >= MealStage.Invite);
        vegetableCart.position = mealStage == MealStage.Market
            ? new Vector3(1.95f, .26f, 37.1f) : new Vector3(2.45f, 0, 3.85f);
        if (villageSun != null)
        {
            bool evening = mealStage == MealStage.Dinner;
            villageSun.color = evening ? new Color(1f, .70f, .48f) : daylight;
            villageSun.intensity = evening ? daylightIntensity * .60f : daylightIntensity;
        }
        mealStops[(int)MealStop.Gate].position = mealStage == MealStage.Market
            ? new Vector3(0, 1, 36.4f) : new Vector3(0, 1, 31);
    }

    private void TickChapterPresentation()
    {
        if (chapterNotice.gameObject.activeSelf && Time.unscaledTime >= noticeUntil)
            chapterNotice.gameObject.SetActive(false);
        if (endingShown || IsDialogueOpen || mealStage != MealStage.Market) return;
        var position = player.PlayerTransform.position;
        if (position.z < 35f || position.z > 39.8f || Mathf.Abs(position.x) > 2.75f) return;
        endingShown = true;
        chapterEnding.SetActive(true);
        player.SetLocked(true);
        DialogueStateChanged?.Invoke(true);
    }
}

