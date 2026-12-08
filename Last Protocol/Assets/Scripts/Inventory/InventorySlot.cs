using System;

[Serializable]
public class InventorySlot
{
    public ItemData item;

    public bool IsEmpty()
    {
        return item == null;
    }

    public void Clear()
    {
        item = null;
    }

    public void SetItem(ItemData newItem)
    {
        item = newItem;
    }
}
