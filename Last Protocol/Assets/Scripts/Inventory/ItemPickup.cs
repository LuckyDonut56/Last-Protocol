using UnityEngine;

public class ItemPickup : MonoBehaviour, IInteractable
{
    public ItemData itemData;

    public void Interact()
    {
        if (InventoryManager.Instance == null)
            return;

        bool added = InventoryManager.Instance.AddItem(itemData);

        if (added)
            Destroy(gameObject);
    }
}
