using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerInterfaces playerInterfaces;
    [SerializeField] private InventoryManager inventoryManager;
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

        if (puzzlePanel != null && puzzlePanel.IsOpen)
        {
            puzzlePanel.Close();
            return;
        }

        if (tabletScript != null && tabletScript.IsOpen)
        {
            tabletScript.Close();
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
        playerInterfaces.enabled = false;
        inventoryManager.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        bool anyBlockingPanel = (puzzlePanel != null && puzzlePanel.IsOpen) ||
                                (tabletScript != null && tabletScript.IsOpen);

        if (anyBlockingPanel)
            return;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1f;

        bool photoOpen = photoScript != null && photoScript.IsOpen;

        if (photoOpen)
        {
            playerController.enabled = false;
            playerInterfaces.enabled = false;
            inventoryManager.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            playerController.enabled = true;
            playerInterfaces.enabled = true;
            inventoryManager.enabled = true;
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