using UnityEngine;
using UnityEngine.UI;

public class HotbarUI : MonoBehaviour
{
    [Header("Ссылки")]
    public InventoryManager inventory;

    [Header("Иконки предметов (ItemSprite)")]
    public Image[] slotIcons = new Image[6];

    [Header("Фоны ячеек (Slot)")]
    public Image[] slotBackgrounds = new Image[6];

    [Header("Цвета ячеек")]
    public Color normalColor = new Color(0.2f, 0.2f, 0.2f, 1f);
    public Color selectedColor = new Color(1f, 0.75f, 0.2f, 1f);

    private void Awake()
    {
        if (inventory == null)
            inventory = FindAnyObjectByType<InventoryManager>();
    }

    private void Update()
    {
        if (inventory == null || inventory.slots == null)
            return;

        UpdateUI();
    }

    private void UpdateUI()
    {
        for (int i = 0; i < slotIcons.Length; i++)
        {
            if (i < slotBackgrounds.Length && slotBackgrounds[i] != null)
            {
                slotBackgrounds[i].color = inventory.SelectedSlot == i ? selectedColor : normalColor;
            }

            if (slotIcons[i] == null)
                continue;

            if (i >= inventory.slots.Length || inventory.slots[i] == null)
            {
                slotIcons[i].sprite = null;
                slotIcons[i].enabled = false;
                continue;
            }

            ItemData item = inventory.slots[i].item;

            slotIcons[i].sprite = item != null ? item.icon : null;
            slotIcons[i].enabled = item != null;
        }
    }
}
