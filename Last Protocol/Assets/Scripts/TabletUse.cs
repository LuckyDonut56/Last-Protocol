using UnityEngine;
using UnityEngine.InputSystem;

public class TabletUse : MonoBehaviour, IInteractable
{
    [SerializeField] private TabletInteraction tabletWindow;

    public void Interact()
    {
        tabletWindow.OpenTablet();
    }
}