using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PanelCloseupController : MonoBehaviour, IInteractable
{
    [Header("What to show")]
    [SerializeField] private GameObject panelRoot; 

    [Header("Player scripts to switch off while the panel is open")]
    [SerializeField] private Behaviour[] disableWhileOpen; 

    private CursorLockMode previousLock;
    private bool previousVisible;
    private bool isOpen;

    public bool IsOpen => isOpen;

    private void Start()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            Close();
    }

    public void Open()
    {
        if (isOpen) return;
        isOpen = true;

        previousLock = Cursor.lockState;
        previousVisible = Cursor.visible;

        panelRoot.SetActive(true);
        foreach (var b in disableWhileOpen)
            if (b != null) b.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;

        panelRoot.SetActive(false);
        foreach (var b in disableWhileOpen)
            if (b != null) b.enabled = true;

        Cursor.lockState = previousLock;
        Cursor.visible = previousVisible;
    }

    public void CloseDelayed(float seconds)
    {
        Invoke(nameof(Close), seconds);
    }
    public void Interact()
    {
        Open();
    }
}
