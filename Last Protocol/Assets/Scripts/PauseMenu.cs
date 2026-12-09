using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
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

        // Фото — Escape не трогает, идёт дальше и открывает паузу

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

        // Контроллер включаем ВСЕГДА — фото его больше не касается.
        playerController.enabled = true;

        // Курсор: если фото открыто — оставляем видимым, иначе прячем.
        bool photoOpen = photoScript != null && photoScript.IsOpen;
        if (photoOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void OpenMainMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }
}