using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Non-intrusive [F] door trigger placed by Pa Kham's house stairs in BanBuaVillageAssets
/// so players can walk inside PaKhamHouseInterior without interfering with [E] FirstMeal quests.
/// </summary>
public sealed class VillageHouseDoorPortal : MonoBehaviour
{
    public string interiorSceneName = "PaKhamHouseInterior";
    public float interactRadius = 3.2f;
    public TextMeshPro worldPrompt;

    private PlayerAndWorldController world;

    private void Start()
    {
        world = FindAnyObjectByType<PlayerAndWorldController>();
        if (worldPrompt != null) worldPrompt.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (world == null || world.PlayerTransform == null || world.IsLocked)
        {
            if (worldPrompt != null && worldPrompt.gameObject.activeSelf)
                worldPrompt.gameObject.SetActive(false);
            return;
        }

        float sqr = (world.PlayerTransform.position - transform.position).sqrMagnitude;
        bool near = sqr <= interactRadius * interactRadius;
        if (worldPrompt != null && worldPrompt.gameObject.activeSelf != near)
            worldPrompt.gameObject.SetActive(near);

        if (near && worldPrompt != null && Camera.main != null)
            worldPrompt.transform.forward = Camera.main.transform.forward;

        if (near && ReadEnterPressed())
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(interiorSceneName);
        }
    }

    private static bool ReadEnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F);
#endif
    }
}
