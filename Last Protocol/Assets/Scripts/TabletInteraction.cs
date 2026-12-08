using TMPro;
using UnityEngine;

public class TabletInteraction : MonoBehaviour
{
    [SerializeField] private GameObject tabletPanel;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private string correctPassword = "0427";

    public void OpenTablet()
    {
        Time.timeScale = 0f;
        playerController.enabled = false;
        tabletPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        passwordInput.text = "";
        statusText.text = "";
        passwordInput.Select();
        passwordInput.ActivateInputField();
    }

    public void SubmitPassword()
    {
        if (passwordInput.text == correctPassword)
        {
            statusText.text = "ACCESS GRANTED\nЕhe end of the zero version!";
            return;
        }

        statusText.text = "WRONG PASSWORD";
    }

    public void CloseTablet()
    {
        tabletPanel.SetActive(false);
        Time.timeScale = 0f;
        playerController.enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}