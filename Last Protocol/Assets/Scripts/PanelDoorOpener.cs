using System.Collections;
using UnityEngine;

public class PanelDoorOpener : MonoBehaviour, IInteractable
{
    [Header("Settings")]
    [SerializeField] private float openAngle = 90f;   
    [SerializeField] private float speed = 3f;  

    private bool isOpen;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Coroutine rotationRoutine;

    private void Awake()
    {
        closedRotation = transform.localRotation;
        openRotation = Quaternion.Euler(0f, openAngle, 0f) * closedRotation;
    }

    public void Interact()
    {
        isOpen = !isOpen;

        if (rotationRoutine != null)
            StopCoroutine(rotationRoutine);

        rotationRoutine = StartCoroutine(RotateTo(isOpen ? openRotation : closedRotation));
    }

    private IEnumerator RotateTo(Quaternion target)
    {
        while (Quaternion.Angle(transform.localRotation, target) > 0.1f)
        {
            transform.localRotation = Quaternion.Slerp(transform.localRotation, target, speed * Time.deltaTime);
            yield return null;
        }

        transform.localRotation = target;
        rotationRoutine = null;
    }
}
