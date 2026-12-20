using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Canvas playerHud;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PanelCloseupController puzzlePanel;
    [SerializeField] private Photo photoScript;
    [SerializeField] private TabletInteraction tabletScript;

    private void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    private void Update()
    {
        if (pausePanel == null || Keyboard.current == null ||
            !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        // Пазл — закрыть по Escape
        if (puzzlePanel != null && puzzlePanel.IsOpen)
        {
            puzzlePanel.Close();
            return;
        }

        // Планшет — закрыть по Escape
        if (tabletScript != null && tabletScript.IsOpen)
        {
            tabletScript.Close();
            return;
        }

        if (photoScript && photoScript.IsOpen)
        {
            photoScript.ClosePanel();
            return;
        }

        if (pausePanel.activeSelf)
            ResumeGame();
        else
            PauseGame();
    }

    private void PauseGame()
    {
        playerController.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (playerHud) playerHud.enabled = false;
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        if ((puzzlePanel != null && puzzlePanel.IsOpen) ||
            (tabletScript != null && tabletScript.IsOpen))
            return;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1f;

        if (playerHud) playerHud.enabled = true;
        playerController.enabled = true;
    }

    public void OpenMainMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }
}