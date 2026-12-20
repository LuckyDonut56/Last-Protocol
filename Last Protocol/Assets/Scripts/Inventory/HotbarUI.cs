using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HotbarUI : MonoBehaviour
{
    public InventoryManager inventory;
    Image[] frames, icons;
    TMP_Text caption;
    ItemData[] shown;
    int selected = -1;

    void Start()
    {
        if (!inventory) inventory = InventoryManager.Instance;
        foreach (Transform child in transform) child.gameObject.SetActive(false);
        var root = DeckUI.Box(transform.parent,"Equipment",0,82,700,90);
        root.anchorMin = root.anchorMax = new Vector2(.5f,0);
        root.anchoredPosition = new Vector2(0,82);
        int n = inventory.slots.Length;
        frames = new Image[n];
        icons = new Image[n];
        shown = new ItemData[n];
        for (int i=0; i<n; i++)
        {
            var frame = DeckUI.Panel(root,"Slot "+(i+1),(i-(n-1)*.5f)*87,0,76,76,Color.clear);
            frames[i] = frame.GetComponent<Image>();
            DeckUI.Panel(frame,"Inset",0,0,72,72,new Color(.03f,.06f,.08f,.75f));
            var icon = DeckUI.Panel(frame,"Item",4,-4,50,50,Color.white).GetComponent<Image>();
            icon.preserveAspect = true;
            icon.enabled = false;
            icons[i] = icon;
            DeckUI.Label(frame,(i+1).ToString(),-25,24,20,22,16,DeckUI.Paper);
        }
        caption = DeckUI.Label(root,"",0,74,650,40,23,DeckUI.Paper);
    }

    void Update()
    {
        int next = inventory.SelectedSlot;
        if (next != selected || shown[next] != inventory.slots[next].item)
        {
            selected = next;
            var item = inventory.slots[selected].item;
            caption.text = item ? item.itemName : "";
        }
        for (int i=0; i<icons.Length; i++)
        {
            var item = inventory.slots[i].item;
            if (item != shown[i])
            {
                shown[i] = item;
                icons[i].sprite = item ? item.icon : null;
                icons[i].enabled = icons[i].sprite;
            }
            bool active = i == selected;
            Color target = active ? DeckUI.Gold : new Color(.53f,.65f,.7f,item ? .58f : .18f);
            float speed = Time.deltaTime*16;
            frames[i].color = Color.Lerp(frames[i].color,target,speed);
            var rect = frames[i].rectTransform;
            rect.localScale = Vector3.Lerp(rect.localScale,Vector3.one*(active?1.1f:1),speed);
        }
    }
}
