using TMPro;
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

    void Awake()
    {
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
        statusText.color = Color.white;
        statusText.text = Hint;
        passwordInput.Select();
        passwordInput.ActivateInputField();
    }

    void CheckDigits(string digits)
    {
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
            statusText.text = "ACCESS GRANTED\nEnd of demo";
            return;
        }

        statusText.color = new Color32(255, 171, 130, 255);
        statusText.text = "Incorrect PIN\n" + Hint;
        passwordInput.SetTextWithoutNotify("");
        passwordInput.ActivateInputField();
    }

    public void Close()
    {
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
