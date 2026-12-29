using TMPro;
using UnityEngine;

[CreateAssetMenu(menuName="Last Protocol/UI Theme")]
public sealed class UITheme : ScriptableObject
{
    static UITheme current;
    public static UITheme Main => current ? current : current = Resources.Load<UITheme>("Protocol/UITheme");

    public Color background = new Color32(4,20,18,255), surface = new Color32(12,40,34,255),
        idle = new Color32(16,53,44,255), mint = new Color32(141,232,193,255),
        hover = new Color32(166,245,213,255), pressed = new Color32(101,204,163,255),
        paper = new Color32(242,240,232,255), muted = new Color32(145,170,161,255),
        ink = new Color32(6,23,19,255), disabled = new Color32(52,89,79,255),
        warning = new Color32(239,85,77,255);
    public Font display, body, numbers;
    public RectTransform button, section, slider, selector, slot;
    public float titleSize=100, headingSize=56, sectionSize=40, buttonSize=32, bodySize=28, smallSize=22, slotSize=18;
    public float width=1120, header=90, row=72, gap=10, inset=42, indent=130, padding=22;
    public float slotWidth=80, slotGap=10, border=1, activeBorder=2;
    public float expandTime=.18f, highlightTime=.14f, slotTime=.1f, fadeTime=.8f;
    public float pauseOpacity=.73f, settingsOpacity=.95f, slotOpacity=.76f, selectionOpacity=.24f;
    TMP_FontAsset headingFont, bodyFont, numberFont;
    public TMP_FontAsset Heading => Resolve(ref headingFont, display);
    public TMP_FontAsset Body => Resolve(ref bodyFont, body);
    public TMP_FontAsset Numbers => Resolve(ref numberFont, numbers);

    static TMP_FontAsset Resolve(ref TMP_FontAsset cache, Font source)
    {
        if (!cache)
        {
            cache = TMP_FontAsset.CreateFontAsset(source);
            cache.name = source.name;
        }
        return cache;
    }

    public static Color Alpha(Color color,float opacity)
    {
        color.a=opacity;
        return color;
    }
}