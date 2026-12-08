using UnityEngine;

public class PlayerInterfaces : MonoBehaviour
{
    [SerializeField] private float interactDistance = 3f;

    private Camera playerCamera;

    private void Start()
    {
        playerCamera = GetComponentInChildren<Camera>();
    }

    void Update()
    {
        RaycastHit hit;

        if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out hit, interactDistance))
        {
            IInteractable interactable = hit.collider.GetComponent<IInteractable>();

            if (interactable != null && Input.GetKeyDown(KeyCode.E))
                interactable.Interact();
        }
    }
}
