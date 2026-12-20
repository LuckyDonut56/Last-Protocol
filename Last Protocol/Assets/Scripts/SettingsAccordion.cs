using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class SettingsAccordion : MonoBehaviour
{
    class Section
    {
        public string name;
        public RectTransform block, content;
        public CanvasGroup group;
        public Image background;
        public Button header;
        public TMP_Text label;
        public float height, from, current;
    }

    readonly Section[] sections = new Section[3];
    UITheme T => UITheme.Main;
    float elapsed;
    int open = 1;

    public RectTransform Add(int index,string name,int rows)
    {
        var s = sections[index] = new Section { name=name, height=rows*T.row+T.padding };
        s.block = DeckUI.Widget(T.section,transform,name,0,0,T.width,T.header,T.idle);
        s.background = s.block.GetComponent<Image>();
        s.block.pivot = new Vector2(.5f,1);
        var head = DeckUI.Widget(T.button,s.block,"Header",0,-T.header/2,T.width,T.header,Color.clear);
        head.anchorMin = head.anchorMax = new Vector2(.5f,1);
        s.header = head.GetComponent<Button>();
        var colors = s.header.colors;
        colors.normalColor = colors.disabledColor = Color.clear;
        colors.highlightedColor = colors.selectedColor = UITheme.Alpha(T.hover,.14f);
        colors.pressedColor = UITheme.Alpha(T.pressed,.35f);
        colors.fadeDuration = T.highlightTime;
        s.header.colors = colors;
        s.header.transition = Selectable.Transition.ColorTint;
        s.header.onClick.AddListener(()=>Select(index));
        s.label = DeckUI.Label(head,"",0,0,T.width-2*T.inset,T.header,T.sectionSize,T.paper,TextAlignmentOptions.Left);
        s.label.font = T.Heading;
        s.content = DeckUI.Box(s.block,"Rows",0,-T.header,T.width,s.height);
        s.content.pivot = s.content.anchorMin = s.content.anchorMax = new Vector2(.5f,1);
        s.group = s.content.gameObject.AddComponent<CanvasGroup>();
        return s.content;
    }

    public void Initialize()
    {
        Select(open);
        elapsed = T.expandTime;
        Layout(1);
    }

    void Select(int index)
    {
        open = index;
        sections[index].header.Select();
        elapsed = 0;
        foreach (var s in sections)
        {
            bool active = s == sections[open];
            s.from = s.current;
            s.group.interactable = s.group.blocksRaycasts = active;
            s.header.targetGraphic.color = active ? Color.clear : Color.white;
            s.label.text = (active ? "−   " : "+   ") + s.name;
        }
    }

    void Update()
    {
        if (elapsed >= T.expandTime) return;
        elapsed += Time.unscaledDeltaTime;
        float remaining = 1-Mathf.Clamp01(elapsed/T.expandTime);
        Layout(1-remaining*remaining*remaining);
    }

    void Layout(float amount)
    {
        float y = 260;
        foreach (var s in sections)
        {
            bool active = s == sections[open];
            s.current = Mathf.Lerp(s.from,active ? 1 : 0,amount);
            float height = T.header+s.height*s.current;
            s.block.sizeDelta = new Vector2(T.width,height);
            s.block.anchoredPosition = new Vector2(0,y);
            bool expanded = active || s.current>0;
            s.background.color = expanded ? T.mint : T.idle;
            s.label.color = expanded ? T.ink : T.paper;
            s.content.gameObject.SetActive(expanded);
            y -= height+T.gap;
        }
    }
}