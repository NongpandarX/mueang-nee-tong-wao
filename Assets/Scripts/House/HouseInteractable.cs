using UnityEngine;

/// <summary>
/// Interactive cultural prop, NPC, light switch, or exit door inside Pa Kham's house.
/// </summary>
public sealed class HouseInteractable : MonoBehaviour
{
    [Header("Thai Cultural & Story Info")]
    public string displayName = "สิ่งของในบ้าน";
    public string isanTerm = "";
    [TextArea(2, 4)]
    public string description = "";

    [Header("Behavior")]
    public float interactRadius = 2.4f;
    public bool isExitDoor;
    public string targetSceneName = "BanBuaVillageAssets";
    public bool isLightSwitch;
    public bool countAsDiscovery = true;

    public Vector3 AnchorPosition => transform.position;
}
