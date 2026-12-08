using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private TMP_Text buttonText;
    private string normalText;
    private Color normalColor;

    private readonly Color hoverColor = new Color32(101, 217, 255, 255);

    private void Awake()
    {
        buttonText = GetComponentInChildren<TMP_Text>();

        if (buttonText == null)
        {
            Debug.LogError("Button text not found!", this);
            return;
        }

        normalText = buttonText.text;
        normalColor = buttonText.color;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (buttonText == null) return;

        buttonText.text = "> " + normalText;
        buttonText.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (buttonText == null) return;

        buttonText.text = normalText;
        buttonText.color = normalColor;
    }
}