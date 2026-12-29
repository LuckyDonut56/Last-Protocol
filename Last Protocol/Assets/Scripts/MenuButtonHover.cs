using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] AudioClip clickSound;
    [SerializeField] float clickVolume = .35f;
    TMP_Text label;
    UnityEngine.UI.Image strip;
    UnityEngine.UI.Button button;
    bool hovered, selected, pressed;
    float progress;
    public bool lightBackground;

    void Awake()
    {
        var t = UITheme.Main;
        label = GetComponentInChildren<TMP_Text>(true);
        button = GetComponent<UnityEngine.UI.Button>();
        button.transition = UnityEngine.UI.Selectable.Transition.None;
        var hit = GetComponent<UnityEngine.UI.Image>();
        if (hit)
        {
            hit.sprite = null;
            hit.color = Color.clear;
            hit.raycastTarget = true;
        }
        else
        {
            // Confirmation uses a TMP graphic as its button hit target.
            var caption = label.text;
            label.text = "";
            label.raycastTarget = true;
            label = DeckUI.Label(transform,caption,0,0,176,62,t.buttonSize,t.paper);
        }
        label.text = label.text.Trim().ToUpperInvariant();
        label.font = t.Heading;
        label.fontStyle = FontStyles.Normal;
        label.enableAutoSizing = false;
        label.fontSize = t.buttonSize;
        label.color = t.paper;
        if (label.alignment == TextAlignmentOptions.Left)
            label.margin = new Vector4(t.padding,0,0,0);
        strip = DeckUI.Panel(transform,"Selection",0,0,0,0,t.mint).GetComponent<UnityEngine.UI.Image>();
        strip.rectTransform.SetAsFirstSibling();
        Draw(0);
    }

    void Update()
    {
        float target = button.IsInteractable() && (hovered || selected) ? 1 : 0;
        Draw(Mathf.MoveTowards(progress,target,Time.unscaledDeltaTime / Mathf.Max(.001f,UITheme.Main.highlightTime)));
    }

    void Draw(float amount)
    {
        var t = UITheme.Main;
        progress = amount;
        float width = amount*(2-amount);
        strip.rectTransform.anchorMin = Vector2.zero;
        strip.rectTransform.anchorMax = new Vector2(width,1);
        strip.color = pressed ? t.pressed : hovered ? t.hover : t.mint;
        label.color = !button.IsInteractable() ? t.disabled : lightBackground || width>.4f ? t.ink : t.paper;
    }

    public void OnPointerEnter(PointerEventData data)
    {
        hovered = true;
        if (button.IsInteractable()) button.Select();
        if (MenuAudio.Instance) MenuAudio.Instance.Hover();
    }
    public void OnPointerExit(PointerEventData data) => hovered = false;
    public void OnSelect(BaseEventData data) => selected = true;
    public void OnDeselect(BaseEventData data) => selected = hovered = false;
    public void OnPointerDown(PointerEventData data)
    {
        pressed = true;
        if (MenuAudio.Instance) MenuAudio.Instance.Click(clickSound, clickVolume);
    }
    public void OnPointerUp(PointerEventData data) => pressed = false;
    void OnDisable()
    {
        hovered = selected = pressed = false;
        if (strip && label) Draw(0);
    }
}
