using TMPro;
using UnityEngine;

public class TabletInteraction : MonoBehaviour
{
    [SerializeField] private GameObject tabletPanel;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private string correctPassword = "0427";

    private bool isOpen;

    public bool IsOpen => isOpen;

    public void OpenTablet()
    {
        isOpen = true;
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
            statusText.text = "ACCESS GRANTED\nThe end of the zero version!";
            return;
        }

        statusText.text = "WRONG PASSWORD";
    }

    public void Close()
    {
        isOpen = false;
        tabletPanel.SetActive(false);
        Time.timeScale = 1f;
        playerController.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}