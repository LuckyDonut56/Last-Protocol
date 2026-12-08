using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class ItemData : ScriptableObject
{
    [Header("Information")]
    public string itemName;
    public Sprite icon;

    [Header("Prefabs")]
    public GameObject worldPrefab;
    public GameObject heldPrefab;
}
