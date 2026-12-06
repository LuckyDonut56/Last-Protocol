using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Put this on an object that is ALWAYS active (not on PanelCloseup itself,
// because PanelCloseup is switched off when the panel is closed).
public class PanelCloseupController : MonoBehaviour, IInteractable
{
    [Header("What to show")]
    [SerializeField] private GameObject panelRoot; // PanelCloseup

    [Header("Player scripts to switch off while the panel is open")]
    [SerializeField] private Behaviour[] disableWhileOpen; // movement, mouse look, interaction

    private CursorLockMode previousLock;
    private bool previousVisible;
    private bool isOpen;

    public bool IsOpen => isOpen;

    private void Start()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }
    // Call from the interaction with the wall panel (or from a button/UnityEvent).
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

    // Hook this to WirePuzzle.onSolved so the panel closes by itself.
    public void CloseDelayed(float seconds)
    {
        Invoke(nameof(Close), seconds);
    }
    public void Interact()
    {
        Open();
    }
    private void Update()
    {

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
#else
        if (Input.GetKeyDown(KeyCode.Escape))
            Close();
#endif
    }
}
