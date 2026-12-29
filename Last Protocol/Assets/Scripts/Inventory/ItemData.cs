using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class ItemData : ScriptableObject
{
    [Header("Information")]
    public string itemName;
    public Sprite icon;
    [System.NonSerialized] public TabletUse tablet;
    [System.NonSerialized] public Multimeter meter;
    [System.NonSerialized] public ThermalImager imager;

    [Header("Prefabs")]
    public GameObject worldPrefab;
    public GameObject heldPrefab;
}
