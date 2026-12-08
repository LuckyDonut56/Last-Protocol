using TMPro;
using UnityEngine;

public class TabletInteraction : MonoBehaviour
{
    [SerializeField] private GameObject tabletPanel;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private string correctPassword = "0427";

    public void OpenTablet()
    {
        tabletPanel.SetActive(true);
        passwordInput.text = "";
        statusText.text = "";
        passwordInput.Select();
        passwordInput.ActivateInputField();
    }

    public void SubmitPassword()
    {
        if (passwordInput.text == correctPassword)
        {
            statusText.text = "ACCESS GRANTED";
            return;
        }

        statusText.text = "WRONG PASSWORD";
    }

    public void CloseTablet()
    {
        tabletPanel.SetActive(false);
    }
}