using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    [Header("Inventory")]
    public InventorySlot[] slots = new InventorySlot[5];

    [Header("Player")]
    public Transform handPoint;

    private int selectedSlot = 0;
    private GameObject currentItem;

    public int SelectedSlot => selectedSlot;

    private void Awake()
    {
        Instance = this;

        for (int i = 0; i < slots.Length; i++)
            if (slots[i] == null)
                slots[i] = new InventorySlot();
    }

    private void Start()
    {
        SelectSlot(0);
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (keys == null || Time.timeScale == 0 || Cursor.lockState != CursorLockMode.Locked) return;
        for (int i = 0; i < slots.Length && i < 9; i++)
            if (keys[Key.Digit1 + i].wasPressedThisFrame)
                SelectSlot(i);

        float scroll = Mouse.current?.scroll.ReadValue().y ?? 0f;

        var selected = slots[selectedSlot].item;
        if (selected && selected.meter && selected.meter.HandleInput(scroll))
            scroll = 0;
        if (selected && selected.imager) selected.imager.HandleInput();

        if (scroll > 0)
            SelectSlot((selectedSlot - 1 + slots.Length) % slots.Length);
        else if (scroll < 0)
            SelectSlot((selectedSlot + 1) % slots.Length);

        if (keys.qKey.wasPressedThisFrame)
            RemoveSelectedItem();
        else if (Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            var item = slots[selectedSlot].item;
            if (item && item.tablet) item.tablet.OpenCarried();
        }
    }

    public bool AddItem(ItemData item)
    {
        if (item == null)
            return false;

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i].IsEmpty())
            {
                slots[i].SetItem(item);

                if (i == selectedSlot)
                    EquipSelectedItem();

                return true;
            }
        }

        return false;
    }

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= slots.Length)
            return;

        selectedSlot = index;

        EquipSelectedItem();
    }

    private void EquipSelectedItem()
    {
        if (currentItem != null)
        {
            Destroy(currentItem);
            currentItem = null;
        }

        ItemData item = slots[selectedSlot].item;

        if (item == null || item.heldPrefab == null)
            return;

        currentItem = Instantiate(item.heldPrefab, handPoint.position, handPoint.rotation, handPoint);

        //currentItem.transform.localPosition = Vector3.zero;
        //currentItem.transform.localRotation = Quaternion.identity;
    }

    public bool Consume(ItemData item)
    {
        int index = System.Array.FindIndex(slots, slot => slot.item == item);
        if (!item || index < 0) return false;
        slots[index].Clear();
        if (index == selectedSlot) EquipSelectedItem();
        return true;
    }

    public void RemoveSelectedItem()
    {
        var item = slots[selectedSlot].item;
        if (item && item.tablet && !item.tablet.TryDrop()) return;
        if (item && item.meter && !item.meter.TryDrop()) return;
        if (item && item.imager && !item.imager.TryDrop()) return;
        if (item && ServerRoom.Current && ServerRoom.Current.ReturnPart(item)) return;
        if (item && !item.tablet && FindAnyObjectByType<ReactorRoom>() is ReactorRoom reactor && reactor.Needs(item)) return;
        slots[selectedSlot].Clear();
        EquipSelectedItem();
    }
}
