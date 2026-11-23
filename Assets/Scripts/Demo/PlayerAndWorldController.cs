using System;
using UnityEngine;
using UnityEngine.Events;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Creates the small primitive-based shop scene and controls its third-person player.
/// Add this component to a scene object (for example, DemoBootstrap). It builds once
/// on Start, and BuildWorld() can also be called by a scene integrator.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerAndWorldController : MonoBehaviour
{
    [Header("World")]
    [SerializeField] private bool buildOnStart = true;
    [SerializeField, Min(0.5f)] private float interactionRadius = 3.2f;

    [Header("Player and camera")]
    [SerializeField, Min(1f)] private float moveSpeed = 4.5f;
    [SerializeField, Min(0.1f)] private float mouseSensitivity = 0.12f;
    [SerializeField, Min(1f)] private float cameraDistance = 5.5f;
    [SerializeField] private Vector3 cameraTargetOffset = new Vector3(0f, 1.25f, 0f);
    [SerializeField] private UnityEvent onInteract = new UnityEvent();

    [SerializeField] private Transform generatedRoot;
    [SerializeField] private Transform player;
    [SerializeField] private Transform shopNpc;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Camera followCamera;
    private float cameraYaw;
    private float cameraPitch = 15f;
    private bool inputLocked;
    private Transform questGiver;

    /// <summary>Raised when E is pressed within interactionRadius of the shop NPC.</summary>
    public Func<bool> InteractionOverride { get; set; }
    public event Action InteractionRequested;
    public event Action QuestInteractionRequested;

    /// <summary>UnityEvent equivalent for Inspector-based scene wiring.</summary>
    public UnityEvent OnInteract => onInteract;

    public Transform PlayerTransform => player;
    public Transform ShopNpc => shopNpc;
    public Camera FollowCamera => followCamera;
    public bool IsLocked => inputLocked;

    public bool IsNearQuestGiver => player != null && questGiver != null &&
        (questGiver.position - player.position).sqrMagnitude <= interactionRadius * interactionRadius;
    public bool IsNearestQuestGiver => IsNearQuestGiver && (!IsNearShop ||
        (questGiver.position - player.position).sqrMagnitude < (shopNpc.position - player.position).sqrMagnitude);

    public bool IsNearShop => player != null && shopNpc != null &&
        (shopNpc.position - player.position).sqrMagnitude <= interactionRadius * interactionRadius;

    private void Start()
    {
        if (buildOnStart)
            BuildWorld();
        var giver = GameObject.Find("Quest Giver");
        if (giver != null) questGiver = giver.transform;
        SetLocked(false);
        UpdateCamera();
    }

    /// <summary>Create the generated primitive world, or return its existing player.</summary>
    public Transform BuildWorld()
    {
        if (player != null && characterController != null)
            return player;

        Transform existing = transform.Find("DemoWorldGenerated");
        if (existing != null)
        {
            generatedRoot = existing;
            player = existing.Find("Player");
            shopNpc = existing.Find("ShopNpc");
            characterController = player != null ? player.GetComponent<CharacterController>() : null;
            followCamera = Camera.main;
            if (player != null && characterController != null)
                return player;
        }

        generatedRoot = new GameObject("DemoWorldGenerated").transform;
        generatedRoot.SetParent(transform, false);

        Material groundMat = MakeMaterial(new Color(0.32f, 0.52f, 0.34f));
        Material playerMat = MakeMaterial(new Color(0.2f, 0.45f, 0.9f));
        Material npcMat = MakeMaterial(new Color(0.9f, 0.45f, 0.2f));
        Material counterMat = MakeMaterial(new Color(0.38f, 0.3f, 0.22f));
        Material obstacleMat = MakeMaterial(new Color(0.35f, 0.4f, 0.45f));
        Material papayaMat = MakeMaterial(new Color(0.96f, 0.55f, 0.12f));

        CreatePrimitive(PrimitiveType.Plane, "Ground", new Vector3(0f, 0f, 0f),
            new Vector3(2f, 1f, 2f), groundMat);
        CreatePrimitive(PrimitiveType.Cube, "ShopCounter", new Vector3(0f, 0.55f, 1.8f),
            new Vector3(3.2f, 1.1f, 0.8f), counterMat);
        CreatePrimitive(PrimitiveType.Cube, "Obstacle_Left", new Vector3(-4f, 0.55f, 2.5f),
            new Vector3(1.2f, 1.1f, 1.2f), obstacleMat);
        CreatePrimitive(PrimitiveType.Cube, "Obstacle_Right", new Vector3(4f, 0.55f, 0f),
            new Vector3(1.2f, 1.1f, 1.2f), obstacleMat);
        // Show five small papayas to match the shop's initial inventory stock.
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * 0.48f;
            CreatePrimitive(PrimitiveType.Sphere, "PapayaDisplay_" + (i + 1),
                new Vector3(x, 1.29f, 1.8f), new Vector3(0.3f, 0.38f, 0.3f), papayaMat);
        }

        GameObject npcObject = CreatePrimitive(PrimitiveType.Capsule, "ShopNpc",
            new Vector3(0f, 1f, 3.65f), Vector3.one, npcMat);
        shopNpc = npcObject.transform;

        GameObject playerObject = CreatePrimitive(PrimitiveType.Capsule, "Player",
            new Vector3(0f, 1f, -4f), Vector3.one, playerMat);
        CapsuleCollider capsule = playerObject.GetComponent<CapsuleCollider>();
        if (capsule != null)
            { if (Application.isPlaying) Destroy(capsule); else DestroyImmediate(capsule); }
        characterController = playerObject.AddComponent<CharacterController>();
        characterController.height = 2f;
        characterController.radius = 0.48f;
        characterController.center = Vector3.zero;
        characterController.stepOffset = 0.3f;
        characterController.skinWidth = 0.08f;
        player = playerObject.transform;

        followCamera = GetOrCreateCamera();
        SetupLight();
        return player;
    }

    /// <summary>Lock player movement and camera while dialogue is open; unlock cursor for UI.</summary>
    public void SetLocked(bool locked)
    {
        inputLocked = locked;
        if (!Application.isPlaying) return;
        Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = locked;
    }

    private void Update()
    {
        if (inputLocked || player == null)
            return;

        Vector2 look = Cursor.lockState == CursorLockMode.Locked ? ReadLookInput() : Vector2.zero;
        cameraYaw += look.x * mouseSensitivity;
        cameraPitch = Mathf.Clamp(cameraPitch - look.y * mouseSensitivity, -5f, 65f);

        Vector2 input = ReadMoveInput();
        Vector3 localMove = new Vector3(input.x, 0f, input.y);
        if (localMove.sqrMagnitude > 1f)
            localMove.Normalize();

        Vector3 worldMove = Quaternion.Euler(0f, cameraYaw, 0f) * localMove;
        if (worldMove.sqrMagnitude > 0.001f)
            player.rotation = Quaternion.Slerp(player.rotation, Quaternion.LookRotation(worldMove), 14f * Time.deltaTime);
        if (characterController != null && characterController.enabled)
            characterController.SimpleMove(worldMove * moveSpeed);

        if (ReadInteractPressed())
        {
            if (InteractionOverride?.Invoke() == true) return;
            if (IsNearestQuestGiver) QuestInteractionRequested?.Invoke();
            else if (IsNearShop) { InteractionRequested?.Invoke(); onInteract.Invoke(); }
        }
    }

    private void LateUpdate()
    {
        if (!inputLocked)
            UpdateCamera();
    }

    private void UpdateCamera()
    {
        if (followCamera == null || player == null)
            return;
        Quaternion orbit = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
        Vector3 target = player.position + cameraTargetOffset;
        Vector3 desiredPosition = target - orbit * Vector3.forward * cameraDistance;
        followCamera.transform.position = desiredPosition;
        followCamera.transform.rotation = Quaternion.LookRotation(target - desiredPosition, Vector3.up);
    }

    private GameObject CreatePrimitive(PrimitiveType type, string objectName, Vector3 position,
        Vector3 scale, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = objectName;
        obj.transform.SetParent(generatedRoot, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;
        return obj;
    }

    private Camera GetOrCreateCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("DemoCamera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 60f;
        return camera;
    }

    private void SetupLight()
    {
        Light light = FindAnyObjectByType<Light>();
        if (light == null)
        {
            GameObject lightObject = new GameObject("DemoSun");
            lightObject.transform.SetParent(generatedRoot, false);
            light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
        }
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        light.intensity = 1.1f;
    }

    private static Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        return new Material(shader) { color = color };
    }

    private static Vector2 ReadMoveInput()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null)
            return Vector2.zero;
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

    private static bool ReadInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }
}


