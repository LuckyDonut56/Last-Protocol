using System.Collections;
using UnityEngine;

public class DoorsControllers : MonoBehaviour
{
    [Header("Doors")]
    [SerializeField] private Transform leftPanel;
    [SerializeField] private Transform rightPanel;

    [Header("Settings")]
    [SerializeField] private AudioClip openDoorSound;
    [SerializeField] private AudioClip closeDoorSound;
    [SerializeField] private WirePuzzle WirePuzzle;
    private ReactorRoom reactor;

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
    private AudioSource doorSoundSource;

    private bool isOpen = false;

    private void Start()
    {
        leftClosedPos = leftPanel.localPosition;
        rightClosedPos = rightPanel.localPosition;

        doorSoundSource = GetComponent<AudioSource>();

        Vector3 direction = transform.right;
        Vector3 localDirection = transform.parent != null ? transform.parent.InverseTransformDirection(direction) : direction;

        leftOpenPos = leftClosedPos + localDirection * slideDistance;
        rightOpenPos = rightClosedPos - localDirection * slideDistance;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        if (closeRoutine != null)
        {
            StopCoroutine(closeRoutine);
            closeRoutine = null;
        }

        Open();
    }

    private void OnTriggerStay(Collider other)
    {
        // The player may already be waiting when the last asteroid passes.
        if (!isOpen && reactor && reactor.MissionStarted && other.CompareTag(playerTag))
            Open();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        if (autoCloseDelay > 0f)
            closeRoutine = StartCoroutine(CloseAfterDelay());
        else
            Close();
    }

    private IEnumerator CloseAfterDelay()
    {
        yield return new WaitForSeconds(autoCloseDelay);
        closeRoutine = null;
        Close();
    }

    public void BindReactor(ReactorRoom room) => reactor = room;

    public void Open()
    {
        if (reactor && !reactor.MissionStarted) return;
        if (isOpen) return;
        isOpen = true;

        if (currentRoutine != null)
            StopCoroutine(currentRoutine);

        if (doorSoundSource != null && openDoorSound != null)
        {
            doorSoundSource.clip = openDoorSound;
            doorSoundSource.time = 0f;
            doorSoundSource.Play();
        }

        currentRoutine = StartCoroutine(MovePanels(leftOpenPos, rightOpenPos));
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;

        if (currentRoutine != null)
            StopCoroutine(currentRoutine);

        if (doorSoundSource != null && closeDoorSound != null)
        {
            doorSoundSource.clip = closeDoorSound;
            doorSoundSource.time = 0f;
            doorSoundSource.Play();
        }

        currentRoutine = StartCoroutine(MovePanels(leftClosedPos, rightClosedPos));
    }

    private void Update()
    {
        if (WirePuzzle != null && WirePuzzle.IsSolved)
            Open();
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
        currentRoutine = null;
    }
}
