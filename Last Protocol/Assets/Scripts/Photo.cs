using System;
using UnityEngine;

public class Photo : MonoBehaviour, IInteractable
{
    [SerializeField] private GameObject photoPanel;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private InventoryManager inventoryManager;

    private bool isOpen;

    public bool IsOpen => isOpen;
    
    public void Interact()
    {
        isOpen = true;
        photoPanel.SetActive(true);
        Time.timeScale = 0f;
        playerController.enabled = false;
        inventoryManager.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ClosePanel()
    {
        isOpen = false;
        photoPanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        playerController.enabled = true;
        inventoryManager.enabled = true;
    }
}
