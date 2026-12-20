using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public static class DeckUI
{
    public static readonly Color Gold = new Color32(229,185,79,255);
    public static readonly Color Paper = new Color32(230,237,235,255);
    public static readonly Color Ink = new Color32(10,19,24,248);
    static TMP_FontAsset mono;

    public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.gameObject.layer = 5;
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,y);
        return r;
    }

    public static RectTransform Panel(Transform parent,string name,float x,float y,float w,float h,Color color)
    {
        var r = Box(parent,name,x,y,w,h);
        var image = r.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return r;
    }

    public static RectTransform ScreenPanel(Transform parent, Color tint)
    {
        var r = Panel(parent,"Overlay",0,0,0,0,tint);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.GetComponent<Image>().raycastTarget = true;
        return r;
    }

    public static TMP_Text Label(Transform parent,string text,float x,float y,float w,float h,
        float size,Color color,TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        if (!mono)
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
                if (t.font && t.font.name.StartsWith("IBMPlexMono")) { mono = t.font; break; }
        var label = Box(parent,"Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        if (mono) label.font = mono;
        label.fontSize = size;
        label.color = color;
        label.text = text;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    public static Button Action(Transform parent,string text,float x,float y,float w,UnityAction click)
    {
        var r = Panel(parent,text,x,y,w,62,Color.clear);
        var image = r.GetComponent<Image>();
        image.raycastTarget = true;
        var button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        Label(r,text,0,0,w,60,27,Paper);
        r.gameObject.AddComponent<MenuButtonHover>();
        button.onClick.AddListener(click);
        return button;
    }
}
