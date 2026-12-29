using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HotbarUI : MonoBehaviour
{
    public InventoryManager inventory;
    Image[] icons;
    SlotView[] views;

    sealed class SlotView
    {
        readonly Image fill;
        readonly Image[] edges = new Image[4];
        float amount;

        public SlotView(RectTransform root)
        {
            var t = UITheme.Main;
            fill = root.GetComponent<Image>();
            for(int i=0;i<4;i++)
            {
                var edge = DeckUI.Panel(root,"Edge",0,0,0,0,t.disabled);
                var anchor = i<2 ? new Vector2(.5f,i) : new Vector2(i-2,.5f);
                edge.pivot = edge.anchorMin = edge.anchorMax = anchor;
                edges[i]=edge.GetComponent<Image>();
            }
            Paint(0);
        }

        public void Update(bool selected)
        {
            float next=Mathf.MoveTowards(amount,selected?1:0,Time.unscaledDeltaTime/UITheme.Main.slotTime);
            if(next!=amount) Paint(next);
        }

        void Paint(float value)
        {
            amount=value;
            var t=UITheme.Main;
            fill.color=Color.Lerp(UITheme.Alpha(t.idle,t.slotOpacity),UITheme.Alpha(t.mint,t.selectionOpacity),amount);
            float width=Mathf.Lerp(t.border,t.activeBorder,amount);
            for(int i=0;i<4;i++)
            {
                edges[i].color=Color.Lerp(t.disabled,t.mint,amount);
                edges[i].rectTransform.sizeDelta=i<2 ? new Vector2(t.slotWidth,width) : new Vector2(width,t.slotWidth);
            }
        }
    }
    TMP_Text caption;
    RectTransform tabletHint;
    TMP_Text meterHint;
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
        var t = UITheme.Main;
        views = new SlotView[n];
        icons = new Image[n];
        shown = new ItemData[n];
        for (int i=0; i<n; i++)
        {
            var frame = DeckUI.Widget(t.slot,root,"Slot "+(i+1),(i-(n-1)*.5f)*(t.slotWidth+t.slotGap),0,t.slotWidth,t.slotWidth,Color.clear);
            views[i] = new SlotView(frame);
            var icon = DeckUI.Panel(frame,"Item",0,0,t.slotWidth-16,t.slotWidth-16,Color.white).GetComponent<Image>();
            icon.preserveAspect = true;
            icon.enabled = false;
            icons[i] = icon;
        }
        caption = DeckUI.Label(root,"",0,74,650,40,t.smallSize,DeckUI.Paper);
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        tabletHint = DeckUI.Box(canvas.transform,"Tablet controls",0,0,258,84);
        tabletHint.anchorMin = tabletHint.anchorMax = tabletHint.pivot = Vector2.right;
        tabletHint.anchoredPosition = new Vector2(-32,32);
        DeckUI.Panel(tabletHint,"Accent",-126,0,5,84,new Color32(158,220,201,255));
        var controls = DeckUI.Label(tabletHint,"ЛКМ — открыть\nQ — положить",11,0,236,84,24,
            new Color32(147,213,192,255),TextAlignmentOptions.Left);
        controls.fontStyle = FontStyles.Bold;
        tabletHint.gameObject.SetActive(false);
        meterHint=DeckUI.Label(canvas.transform,"",0,0,500,166,23,t.mint,TextAlignmentOptions.BottomRight);
        var rect=meterHint.rectTransform;
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.right;
        rect.anchoredPosition=new Vector2(-32,32);
        meterHint.gameObject.SetActive(false);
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
        var equipped = inventory.slots[next].item;
        bool showHint = equipped && equipped.tablet && inventory.enabled && Time.timeScale > 0;
        if (tabletHint.gameObject.activeSelf != showHint) tabletHint.gameObject.SetActive(showHint);
        bool showMeter = equipped && equipped.meter && equipped.meter.InHand;
        bool showImager = equipped && equipped.imager && equipped.imager.InHand;
        if (meterHint.gameObject.activeSelf != (showMeter || showImager)) meterHint.gameObject.SetActive(showMeter || showImager);
        if (showMeter) meterHint.text=equipped.meter.Hint;
        if (showImager) meterHint.text=equipped.imager.Hint;
        for (int i=0; i<icons.Length; i++)
        {
            var item = inventory.slots[i].item;
            if (item != shown[i])
            {
                shown[i] = item;
                icons[i].sprite = item ? item.icon : null;
                icons[i].enabled = icons[i].sprite;
            }
            views[i].Update(i == selected);
        }
    }
}

