using System.Collections;
using UnityEngine;

public class AutoDoor : MonoBehaviour
{
    [Header("Doors")]
    [SerializeField] private Transform leftPanel;
    [SerializeField] private Transform rightPanel;

    [Header("Movement Settings")]
    [SerializeField] private float slideDistance = 1.5f;
    [SerializeField] private float speed = 3f;
    [SerializeField] private float autoCloseDelay = 2f;

    [Header("Trigger")]
    [SerializeField] private string playerTag = "Player";

    private Vector3 leftClosedPos;
    private Vector3 rightClosedPos;
    private Vector3 leftOpenPos;
    private Vector3 rightOpenPos;

    private Coroutine currentRoutine;
    private Coroutine closeRoutine;

    private void Start()
    {
        leftClosedPos = leftPanel.localPosition;
        rightClosedPos = rightPanel.localPosition;

        leftOpenPos = leftClosedPos - Vector3.left * slideDistance;
        rightOpenPos = rightClosedPos - Vector3.right * slideDistance;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        if (closeRoutine != null) StopCoroutine(closeRoutine);
        Open();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        if (autoCloseDelay > 0f)
            closeRoutine = StartCoroutine(CloseAfterDelay());
    }

    private IEnumerator CloseAfterDelay()
    {
        yield return new WaitForSeconds(autoCloseDelay);
        Close();
    }

    public void Open()
    {
        if (currentRoutine != null) StopCoroutine(currentRoutine);
        currentRoutine = StartCoroutine(MovePanels(leftOpenPos, rightOpenPos));
    }

    public void Close()
    {
        if (currentRoutine != null) StopCoroutine(currentRoutine);
        currentRoutine = StartCoroutine(MovePanels(leftClosedPos, rightClosedPos));
    }

    private IEnumerator MovePanels(Vector3 targetLeft, Vector3 targetRight)
    {
        while (Vector3.Distance(leftPanel.localPosition, targetLeft) > 0.001f || Vector3.Distance(rightPanel.localPosition, targetRight) > 0.001f)
        {
            leftPanel.localPosition = Vector3.MoveTowards(leftPanel.localPosition, targetLeft, speed * Time.deltaTime);
            rightPanel.localPosition = Vector3.MoveTowards(rightPanel.localPosition, targetRight, speed * Time.deltaTime);
            yield return null;
        }

        leftPanel.localPosition = targetLeft;
        rightPanel.localPosition = targetRight;
    }
}