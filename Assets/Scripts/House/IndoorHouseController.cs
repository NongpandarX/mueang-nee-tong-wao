using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Zero-bug indoor exploration controller for Pa Kham's house:
/// - Smooth WASD CharacterController movement
/// - Wall-safe SphereCast 3rd-person orbit camera + [V] 1st-person showcase mode
/// - [L] Afternoon / Evening Dinner mood switcher
/// - [E] Interactive Thai/Isan cultural vocabulary inspection HUD + exit door to village
/// </summary>
public sealed class IndoorHouseController : MonoBehaviour
{
    [Header("References")]
    public Transform playerTransform;
    public CharacterController characterController;
    public Camera mainCamera;
    public HouseAmbientLife ambientLife;
    public LayerMask cameraCollisionMask = ~0;

    [Header("Movement & Camera")]
    public float moveSpeed = 3.4f;
    public float mouseSensitivity = 0.14f;
    public float thirdPersonDistance = 2.65f;
    public float minCameraDistance = 0.55f;
    public float cameraSphereRadius = 0.22f;
    public Vector3 thirdPersonTargetOffset = new Vector3(0f, 1.48f, 0f);
    public Vector3 firstPersonEyeOffset = new Vector3(0f, 1.62f, 0f);

    private float cameraYaw = 15f;
    private float cameraPitch = 14f;
    private bool firstPerson;
    private bool uiLocked;
    private float currentCamDist;
    private Renderer[] playerRenderers;
    private HouseInteractable[] interactables;
    private HouseInteractable nearest;
    private readonly HashSet<HouseInteractable> discovered = new HashSet<HouseInteractable>();
    private int totalDiscoverables;

    // Runtime Thai HUD
    private TMP_FontAsset thaiFont;
    private TextMeshProUGUI hudMoodText;
    private TextMeshProUGUI hudProgressText;
    private GameObject promptPanel;
    private TextMeshProUGUI promptText;
    private GameObject infoPanel;
    private TextMeshProUGUI infoTitle;
    private TextMeshProUGUI infoDialect;
    private TextMeshProUGUI infoBody;
    private GameObject exitButtonObj;
    private string pendingSceneToLoad;

    private void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (characterController == null && playerTransform != null)
            characterController = playerTransform.GetComponent<CharacterController>();
        if (ambientLife == null)
            ambientLife = FindAnyObjectByType<HouseAmbientLife>();

        if (playerTransform != null)
            playerRenderers = playerTransform.GetComponentsInChildren<Renderer>(true);

        interactables = FindObjectsByType<HouseInteractable>();
        totalDiscoverables = 0;
        foreach (var item in interactables)
            if (item != null && item.countAsDiscovery) totalDiscoverables++;

        currentCamDist = thirdPersonDistance;
        BuildHud();
        UpdateHudState();
        SetCursorLocked(true);
        UpdateCamera(true);
    }

    private void Update()
    {
        if (ReadEscapePressed())
        {
            if (infoPanel != null && infoPanel.activeSelf)
                CloseInfoPanel();
            else
                SetCursorLocked(false);
            return;
        }

        if (uiLocked) return;

        if (Cursor.lockState != CursorLockMode.Locked && ReadMouseLeftDown())
        {
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                SetCursorLocked(true);
        }

        if (ReadKeyDown(KeyCode.V))
        {
            firstPerson = !firstPerson;
            SetPlayerVisible(!firstPerson);
            UpdateHudState();
        }

        if (ReadKeyDown(KeyCode.L) && ambientLife != null)
        {
            ambientLife.ToggleEveningMode();
            UpdateHudState();
        }

        if (playerTransform == null) return;

        Vector2 look = Cursor.lockState == CursorLockMode.Locked ? ReadLookInput() : Vector2.zero;
        cameraYaw += look.x * mouseSensitivity;
        cameraPitch = Mathf.Clamp(cameraPitch - look.y * mouseSensitivity, firstPerson ? -55f : -10f, 65f);

        Vector2 move = ReadMoveInput();
        if (move.sqrMagnitude > 1f) move.Normalize();
        Vector3 worldMove = Quaternion.Euler(0f, cameraYaw, 0f) * new Vector3(move.x, 0f, move.y);

        if (firstPerson)
        {
            playerTransform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
        }
        else if (worldMove.sqrMagnitude > 0.001f)
        {
            playerTransform.rotation = Quaternion.Slerp(
                playerTransform.rotation, Quaternion.LookRotation(worldMove), 14f * Time.deltaTime);
        }

        if (characterController != null && characterController.enabled)
            characterController.SimpleMove(worldMove * moveSpeed);

        UpdateNearestInteractable();

        if (nearest != null && ReadKeyDown(KeyCode.E))
            Interact(nearest);
    }

    private void LateUpdate()
    {
        if (!uiLocked)
            UpdateCamera(false);
    }

    private void UpdateCamera(bool instant)
    {
        if (mainCamera == null || playerTransform == null) return;

        if (firstPerson)
        {
            mainCamera.transform.position = playerTransform.position + firstPersonEyeOffset;
            mainCamera.transform.rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
            return;
        }

        Quaternion orbit = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
        Vector3 target = playerTransform.position + thirdPersonTargetOffset;
        Vector3 backDir = -(orbit * Vector3.forward);

        float allowedDist = thirdPersonDistance;
        var hits = Physics.SphereCastAll(target, cameraSphereRadius, backDir, thirdPersonDistance, cameraCollisionMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider == null) continue;
            if (hits[i].collider.transform.IsChildOf(playerTransform)) continue;
            if (hits[i].distance < allowedDist)
                allowedDist = Mathf.Max(minCameraDistance, hits[i].distance - 0.06f);
        }

        currentCamDist = instant ? allowedDist : Mathf.Lerp(currentCamDist, allowedDist, Time.deltaTime * 16f);
        Vector3 finalPos = target + backDir * currentCamDist;
        mainCamera.transform.position = finalPos;
        mainCamera.transform.rotation = Quaternion.LookRotation(target - finalPos, Vector3.up);
    }

    private void SetPlayerVisible(bool visible)
    {
        if (playerRenderers == null) return;
        foreach (var r in playerRenderers)
            if (r != null) r.enabled = visible;
    }

    private void UpdateNearestInteractable()
    {
        nearest = null;
        if (interactables == null || playerTransform == null) return;

        float bestSqr = float.MaxValue;
        Vector3 p = playerTransform.position;
        for (int i = 0; i < interactables.Length; i++)
        {
            var item = interactables[i];
            if (item == null || !item.gameObject.activeInHierarchy) continue;
            Vector3 diff = item.AnchorPosition - p;
            diff.y *= 0.45f;
            float sqr = diff.sqrMagnitude;
            float maxSqr = item.interactRadius * item.interactRadius;
            if (sqr <= maxSqr && sqr < bestSqr)
            {
                bestSqr = sqr;
                nearest = item;
            }
        }

        if (promptPanel != null)
        {
            bool show = nearest != null && !uiLocked;
            promptPanel.SetActive(show);
            if (show && promptText != null)
            {
                string verb = nearest.isExitDoor ? "ออกจากบ้าน" : (nearest.isLightSwitch ? "เปิด/ปิดไฟ" : "สำรวจ");
                promptText.text = $"[E] {verb}  ·  {nearest.displayName}";
            }
        }
    }

    private void Interact(HouseInteractable item)
    {
        if (item.isLightSwitch && ambientLife != null)
        {
            ambientLife.ToggleEveningMode();
            UpdateHudState();
            return;
        }

        if (item.countAsDiscovery && discovered.Add(item))
            UpdateHudState();

        uiLocked = true;
        SetCursorLocked(false);
        if (promptPanel != null) promptPanel.SetActive(false);

        if (infoPanel != null)
        {
            infoPanel.SetActive(true);
            infoTitle.text = item.displayName;
            infoDialect.text = string.IsNullOrEmpty(item.isanTerm) ? "บรรยากาศบ้านป้าคำ" : $"ภาษาถิ่น: {item.isanTerm}";
            infoBody.text = item.description;
            pendingSceneToLoad = item.isExitDoor ? item.targetSceneName : null;
            if (exitButtonObj != null) exitButtonObj.SetActive(item.isExitDoor);
        }
    }

    public void CloseInfoPanel()
    {
        uiLocked = false;
        if (infoPanel != null) infoPanel.SetActive(false);
        SetCursorLocked(true);
    }

    public void TravelToVillage()
    {
        if (string.IsNullOrEmpty(pendingSceneToLoad)) return;
        SetCursorLocked(false);
        SceneManager.LoadScene(pendingSceneToLoad);
    }

    private void SetCursorLocked(bool locked)
    {
        if (!Application.isPlaying) return;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void UpdateHudState()
    {
        if (hudMoodText != null)
        {
            string mood = (ambientLife != null && ambientLife.IsEvening) ? "ช่วงเย็น · กินตำซั่วกับป้าคำ" : "ช่วงบ่าย · ย้ายเข้าบ้านใหม่";
            string camMode = firstPerson ? "มุมมองบุคคลที่ 1" : "มุมมองบุคคลที่ 3";
            hudMoodText.text = $"{mood}   ·   {camMode}";
        }
        if (hudProgressText != null)
            hudProgressText.text = $"สำรวจสิ่งของวัฒนธรรมไทย: {discovered.Count} / {totalDiscoverables}";
    }

    private void BuildHud()
    {
        thaiFont = Resources.Load<TMP_FontAsset>("ThaiFont SDF");

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        var canvasGo = new GameObject("House Interior HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        Color bgDark = new Color(0.06f, 0.10f, 0.085f, 0.90f);
        Color gold = new Color(0.98f, 0.84f, 0.44f, 1f);
        Color cream = new Color(0.96f, 0.94f, 0.88f, 1f);

        // Top-left header card
        var header = MakePanel(canvas.transform, "HeaderCard", new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -18), new Vector2(465, 96), bgDark);
        MakeText(header, "Title", "บ้านป้าคำ · เมืองนี้ต้องเว้า", 23, gold, new Vector2(16, -10), new Vector2(430, 32), TextAlignmentOptions.Left);
        hudMoodText = MakeText(header, "Mood", "", 15, cream, new Vector2(16, -42), new Vector2(430, 24), TextAlignmentOptions.Left);
        hudProgressText = MakeText(header, "Progress", "", 15, new Color(0.68f, 0.92f, 0.72f), new Vector2(16, -66), new Vector2(430, 24), TextAlignmentOptions.Left);

        // Top-right compact controls strip
        var controls = MakePanel(canvas.transform, "ControlsBar", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -18), new Vector2(450, 44), bgDark);
        MakeText(controls, "ControlsText", "WASD เดิน · E สำรวจ · V มุมกล้อง · L แสงบ่าย/เย็น · Esc เมาส์", 14, cream, new Vector2(12, -10), new Vector2(426, 26), TextAlignmentOptions.Center);

        // Bottom-center interaction prompt
        var promptRt = MakePanel(canvas.transform, "PromptPanel", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(400, 46), bgDark);
        promptPanel = promptRt.gameObject;
        promptText = MakeText(promptRt, "PromptText", "", 19, gold, new Vector2(12, -8), new Vector2(376, 32), TextAlignmentOptions.Center);
        promptPanel.SetActive(false);

        // Center cultural inspection card
        var infoRt = MakePanel(canvas.transform, "InfoPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(580, 280), new Color(0.055f, 0.095f, 0.082f, 0.97f));
        infoPanel = infoRt.gameObject;
        infoTitle = MakeText(infoRt, "InfoTitle", "", 27, gold, new Vector2(26, -22), new Vector2(528, 38), TextAlignmentOptions.Left);
        infoDialect = MakeText(infoRt, "InfoDialect", "", 18, new Color(0.72f, 0.92f, 0.74f), new Vector2(26, -64), new Vector2(528, 28), TextAlignmentOptions.Left);
        infoBody = MakeText(infoRt, "InfoBody", "", 19, cream, new Vector2(26, -102), new Vector2(528, 108), TextAlignmentOptions.TopLeft);

        MakeButton(infoRt, "CloseBtn", "ปิด (Esc)", new Vector2(394, -220), new Vector2(160, 42), new Color(0.22f, 0.34f, 0.28f), CloseInfoPanel);
        var exitBtn = MakeButton(infoRt, "ExitVillageBtn", "ออกไปหมู่บ้านบ้านบัว", new Vector2(26, -220), new Vector2(240, 42), new Color(0.68f, 0.44f, 0.14f), TravelToVillage);
        exitButtonObj = exitBtn.gameObject;
        exitButtonObj.SetActive(false);
        infoPanel.SetActive(false);
    }

    private RectTransform MakePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = anchorMin;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return rt;
    }

    private TextMeshProUGUI MakeText(Transform parent, string name, string text, float size, Color color, Vector2 pos, Vector2 dims, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = dims;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (thaiFont != null) tmp.font = thaiFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private Button MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bg, UnityEngine.Events.UnityAction onClick)
    {
        var rt = MakePanel(parent, name, new Vector2(0, 1), new Vector2(0, 1), pos, size, bg);
        var btn = rt.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        MakeText(rt, "Label", label, 18, Color.white, new Vector2(8, -8), size - new Vector2(16, 16), TextAlignmentOptions.Center);
        return btn;
    }

    private static Vector2 ReadMoveInput()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null) return Vector2.zero;
        float x = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
        float y = (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f);
        return new Vector2(x, y);
#else
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
    }

    private static Vector2 ReadLookInput()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current == null ? Vector2.zero : Mouse.current.delta.ReadValue();
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif
    }

    private static bool ReadMouseLeftDown()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    private static bool ReadEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private static bool ReadKeyDown(KeyCode key)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null) return false;
        return key switch
        {
            KeyCode.E => Keyboard.current.eKey.wasPressedThisFrame,
            KeyCode.V => Keyboard.current.vKey.wasPressedThisFrame,
            KeyCode.L => Keyboard.current.lKey.wasPressedThisFrame,
            KeyCode.F => Keyboard.current.fKey.wasPressedThisFrame,
            _ => false
        };
#else
        return Input.GetKeyDown(key);
#endif
    }
}
