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

    readonly TMP_Text[] digits = new TMP_Text[4];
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
        var shade = DeckUI.ScreenPanel(tabletPanel.transform,new Color(.01f,.025f,.04f,.84f));
        card = DeckUI.Panel(shade,"Captain",0,0,840,640,DeckUI.Ink);
        DeckUI.Panel(card,"Top",0,318,840,4,DeckUI.Gold);
        DeckUI.Label(card,"CAPTAIN   /   PERSONAL TERMINAL",0,234,730,56,22,DeckUI.Gold);
        header = DeckUI.Label(card,"ENTER PIN",0,140,740,83,49,DeckUI.Paper);
        for (int i=0;i<4;i++)
        {
            var cell = DeckUI.Panel(card,"Digit", (i-1.5f)*113,18,91,115,new Color(.09f,.15f,.18f));
            digits[i] = DeckUI.Label(cell,"",0,0,90,110,54,DeckUI.Paper);
            DeckUI.Panel(cell,"Line",0,-56,91,3,DeckUI.Gold);
        }
        statusText = DeckUI.Label(card,Hint,0,-113,740,110,27,DeckUI.Paper);
        DeckUI.Action(card,"[ESC]  BACK",0,-238,380,Close);
        passwordInput.characterValidation = TMP_InputField.CharacterValidation.Digit;
        passwordInput.characterLimit = 4;
        passwordInput.onValueChanged.AddListener(CheckDigits);
        statusText.enableAutoSizing = true;
        statusText.fontSizeMin = 16;
        statusText.fontSizeMax = 30;
        statusText.alignment = TextAlignmentOptions.Center;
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
        statusText.color = Color.white;
        statusText.text = Hint;
        passwordInput.Select();
        passwordInput.ActivateInputField();
    }

    void CheckDigits(string digits)
    {
        if (unlocked) return;
        for (int i=0; i<4; i++)
            this.digits[i].text = i<digits.Length ? digits[i].ToString() : "";
        if (digits.Length == 4) SubmitPassword();
    }

    public void SubmitPassword()
    {
        if (!IsOpen || unlocked || passwordInput.text.Length != 4) return;
        if (passwordInput.text == correctPassword)
        {
            unlocked = true;
            passwordInput.readOnly = true;
            statusText.color = new Color32(143, 235, 187, 255);
            header.text = "ACCESS GRANTED";
            statusText.text = "Opening captain's log...";
            StartCoroutine(Finish());
            return;
        }

        statusText.color = new Color32(255, 171, 130, 255);
        CheckDigits("");
        statusText.text = "Incorrect PIN\n" + Hint;
        passwordInput.SetTextWithoutNotify("");
        passwordInput.ActivateInputField();
    }

    IEnumerator Finish()
    {
        for (int i=0;i<4;i++)
        {
            digits[i].color = statusText.color;
            yield return new WaitForSecondsRealtime(.14f);
        }
        foreach (var digit in digits) digit.transform.parent.gameObject.SetActive(false);
        header.text = "END OF DEMO";
        statusText.text = "Thank you for playing Last Protocol.";
        DeckUI.Action(card,"MAIN MENU",0,12,370,()=>{
            Time.timeScale = 1;
            SceneManager.LoadScene("MainMenu");
        });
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
