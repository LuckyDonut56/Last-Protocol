using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine;

public class TabletInteraction : MonoBehaviour
{
    [SerializeField] GameObject tabletPanel;
    [SerializeField] TMP_InputField passwordInput;
    [SerializeField] TMP_Text statusText;
    [SerializeField] PlayerController playerController;
    [SerializeField] string correctPassword = "2171";
    public bool IsOpen { get; private set; }
    bool unlocked;
    bool restoreInventory;
    const string Hint = "Hint: Her year of birth";

    readonly Graphic[] dots = new Graphic[4];
    RectTransform keypad;
    TMP_FontAsset tabletFont;
    static readonly Color TextColor = new Color32(0,34,36,255);
    RectTransform card;
    TMP_Text header;
    Canvas hud;

    void Awake()
    {
        hud = FindAnyObjectByType<HotbarUI>(FindObjectsInactive.Include)?.GetComponentInParent<Canvas>();
        var background = tabletPanel.GetComponent<Image>();
        if (background) background.color = Color.clear;
        foreach (Transform child in tabletPanel.transform)
            if (child != passwordInput.transform) child.gameObject.SetActive(false);
        var hidden = passwordInput.gameObject.AddComponent<CanvasGroup>();
        hidden.alpha = 0;
        hidden.blocksRaycasts = false;
        tabletFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        card = DeckUI.ScreenPanel(tabletPanel.transform,Color.white);
        card.name = "TabletScreen";
        StatusBar();
        header = Text(card,"Enter PIN",0,345,820,62);
        keypad = DeckUI.Box(card,"Keypad",0,0,640,1080);
        for (int i=0;i<4;i++)
        {
            var ring = Circle(keypad,(i-1.5f)*70,259,31,TextColor);
            dots[i] = Circle(ring.transform,0,0,23,Color.white);
        }
        for (int i=0;i<10;i++)
        {
            string digit = i.ToString();
            int index = i==0 ? 10 : i-1;
            var key = Circle(keypad,(index%3-1)*188,125-(index/3)*146,124,Color.white);
            key.name = "Digit "+digit;
            Text(key.transform,digit,0,0,124,60);
            Bind(key,()=>EditPin(digit),new Color32(235,235,235,255));
        }
        var cancel = Text(keypad,"Cancel",-188,-313,170,37);
        Bind(cancel,Close,TextColor);
        var erase = DeckUI.Panel(keypad,"Backspace",188,-313,124,124,Color.clear);
        var icon = DeckUI.Box(erase,"Delete",0,0,84,54);
        Line(icon,-35,11,31,45);
        Line(icon,-35,-11,31,-45);
        Line(icon,6,22,62,0);
        Line(icon,6,-22,62,0);
        Line(icon,36,0,46,90);
        Line(icon,7,0,28,45);
        Line(icon,7,0,28,-45);
        Bind(erase.GetComponent<Image>(),()=>EditPin(null),Color.clear);
        statusText = Text(card,"",0,-449,860,26);
        passwordInput.onFocusSelectAll = false;
        passwordInput.characterValidation = TMP_InputField.CharacterValidation.Digit;
        passwordInput.characterLimit = 4;
        passwordInput.onValueChanged.AddListener(CheckDigits);
        statusText.enableAutoSizing = true;
        statusText.fontSizeMin = 16;
        statusText.fontSizeMax = 30;
        statusText.alignment = TextAlignmentOptions.Center;
    }

    TMP_Text Text(Transform parent,string value,float x,float y,float width,float size)
    {
        var label = DeckUI.Label(parent,value,x,y,width,size*1.7f,size,TextColor);
        label.font = tabletFont;
        label.fontStyle = FontStyles.Bold;
        return label;
    }

    static Graphic Circle(Transform parent,float x,float y,float diameter,Color color)
    {
        var circle = DeckUI.Box(parent,"Circle",x,y,diameter,diameter).gameObject.AddComponent<SliderThumb>();
        circle.color = color;
        circle.raycastTarget = false;
        return circle;
    }

    static void Line(Transform parent,float x,float y,float length,float angle)
    {
        DeckUI.Panel(parent,"Stroke",x,y,length,4,TextColor).localRotation = Quaternion.Euler(0,0,angle);
    }

    void StatusBar()
    {
        var clock = Text(card,"09:41",104,-48,152,35);
        clock.rectTransform.anchorMin = clock.rectTransform.anchorMax = Vector2.up;
        var battery = DeckUI.Panel(card,"Battery",-80,-48,56,28,TextColor);
        battery.anchorMin = battery.anchorMax = Vector2.one;
        DeckUI.Panel(battery,"Inset",0,0,50,22,Color.white);
        DeckUI.Panel(battery,"Charge",-2,0,41,16,TextColor);
        DeckUI.Panel(battery,"Terminal",31,0,4,12,TextColor);
        var padlock = DeckUI.Box(card,"Lock",0,-45,40,40);
        padlock.anchorMin = padlock.anchorMax = new Vector2(.5f,1);
        Circle(padlock,0,9,22,TextColor);
        Circle(padlock,0,9,15,Color.white);
        DeckUI.Panel(padlock,"Body",0,-7,32,25,TextColor);
        DeckUI.Panel(padlock,"Inset",0,-7,25,18,Color.white);
    }

    static void Bind(Graphic graphic,UnityEngine.Events.UnityAction action,Color normal)
    {
        graphic.raycastTarget = true;
        graphic.color = Color.white;
        var button = graphic.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        button.navigation = new Navigation {mode=Navigation.Mode.None};
        var colors = button.colors;
        colors.normalColor = colors.selectedColor = normal;
        colors.highlightedColor = normal == Color.clear ? new Color(0,0,0,.04f) : normal*.9f;
        colors.pressedColor = normal == Color.clear ? new Color(0,0,0,.1f) : normal*.72f;
        colors.fadeDuration = .07f;
        button.colors = colors;
        button.onClick.AddListener(action);
    }

    void EditPin(string digit)
    {
        if (!IsOpen || unlocked) return;
        string pin = passwordInput.text;
        if (digit != null) passwordInput.text = pin + digit;
        else if (pin.Length>0) passwordInput.text = pin.Substring(0,pin.Length-1);
        passwordInput.caretPosition = passwordInput.text.Length;
    }

    public void OpenTablet()
    {
        if (hud) hud.enabled = false;
        IsOpen = true;
        var inventory = InventoryManager.Instance;
        restoreInventory = inventory && inventory.enabled;
        if (restoreInventory) inventory.enabled = false;
        Time.timeScale = 0f;
        playerController.enabled = false;
        tabletPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (unlocked) return;
        passwordInput.SetTextWithoutNotify("");
        CheckDigits("");
        statusText.color = UITheme.Main.ink;
        statusText.text = "";
        passwordInput.Select();
        passwordInput.ActivateInputField();
    }

    void CheckDigits(string digits)
    {
        if (unlocked) return;
        for (int i=0; i<4; i++)
            dots[i].color = i<digits.Length ? TextColor : Color.white;
        if (digits.Length>0) statusText.text = "";
        if (digits.Length == 4) SubmitPassword();
    }

    public void SubmitPassword()
    {
        if (!IsOpen || unlocked || passwordInput.text.Length != 4) return;
        if (passwordInput.text == correctPassword)
        {
            unlocked = true;
            passwordInput.readOnly = true;
            keypad.gameObject.SetActive(false);
            statusText.color = UITheme.Main.idle;
            header.text = "ACCESS GRANTED";
            statusText.text = "Opening captain's log...";
            StartCoroutine(Finish());
            return;
        }

        statusText.color = UITheme.Main.warning;
        CheckDigits("");
        statusText.text = "Incorrect PIN\n" + Hint;
        passwordInput.SetTextWithoutNotify("");
        passwordInput.ActivateInputField();
    }

    IEnumerator Finish()
    {
        yield return new WaitForSecondsRealtime(.56f);
        header.text = "END OF DEMO";
        statusText.text = "Thank you for playing Last Protocol.";
        var main = DeckUI.Action(card,"MAIN MENU",0,12,370,()=>{
            Time.timeScale = 1;
            SceneManager.LoadScene("MainMenu");
        });
        main.GetComponent<MenuButtonHover>().lightBackground = true;
    }

    void Update()
    {
        if (IsOpen && !unlocked && !passwordInput.isFocused &&
            UnityEngine.InputSystem.Mouse.current?.leftButton.wasReleasedThisFrame == true)
            passwordInput.ActivateInputField();
    }

    public void Close()
    {
        if (hud) hud.enabled = true;
        IsOpen = false;
        if (restoreInventory && InventoryManager.Instance)
            InventoryManager.Instance.enabled = true;
        tabletPanel.SetActive(false);
        Time.timeScale = 1f;
        playerController.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
