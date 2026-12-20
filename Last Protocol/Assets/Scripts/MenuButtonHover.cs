using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] AudioClip clickSound;
    [SerializeField] float clickVolume = .35f;
    TMP_Text label;
    string caption;
    Color normal;
    Vector2 origin;
    bool hovered, selected, showingPrompt;

    void Awake()
    {
        label = GetComponentInChildren<TMP_Text>();
        if (!label) return;
        caption = label.text.Trim();
        normal = label.color;
        origin = label.rectTransform.anchoredPosition;
    }

    void Update()
    {
        if (!label) return;
        bool active = hovered || selected;
        var accent = new Color32(229,185,79,255);
        if (active != showingPrompt)
        {
            showingPrompt = active;
            label.text = active ? "> " + caption : caption;
        }
        float speed = Time.unscaledDeltaTime * 16;
        label.color = Color.Lerp(label.color, active ? accent : normal, speed);
        var shift = active && label.alignment == TextAlignmentOptions.Left ? 12 : 0;
        label.rectTransform.anchoredPosition = Vector2.Lerp(label.rectTransform.anchoredPosition,
            origin + Vector2.right * shift, speed);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        hovered = true;
        if (MenuAudio.Instance) MenuAudio.Instance.Hover();
    }
    public void OnPointerExit(PointerEventData data) => hovered = false;
    public void OnSelect(BaseEventData data) => selected = true;
    public void OnDeselect(BaseEventData data) => selected = false;
    public void OnPointerDown(PointerEventData data)
    {
        if (MenuAudio.Instance) MenuAudio.Instance.Click(clickSound, clickVolume);
    }
    void OnDisable()
    {
        hovered = selected = false;
        if (!label) return;
        showingPrompt = false;
        label.text = caption;
        label.color = normal;
        label.rectTransform.anchoredPosition = origin;
    }
}
