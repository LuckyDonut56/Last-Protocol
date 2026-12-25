using UnityEngine;
using UnityEngine.InputSystem;

public class TabletUse : MonoBehaviour, IInteractable
{
    [SerializeField] private TabletInteraction tabletWindow;

    void Start() => tabletWindow.Mount(transform);

    public void Interact()
    {
        tabletWindow.OpenTablet();
    }
}
