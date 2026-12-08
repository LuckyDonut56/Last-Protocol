using UnityEngine;
using UnityEngine.InputSystem;

public class TabletUse : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TabletInteraction tabletWindow;
    [SerializeField] private float useDistance = 2f;

    private void Update()
    {
        if (Time.timeScale == 0f || playerCamera == null ||
            tabletWindow == null || Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, useDistance) &&
            hit.collider.GetComponentInParent<TabletUse>() == this)
        {
            tabletWindow.OpenTablet();
        }
    }
}