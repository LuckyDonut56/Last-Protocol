using System.Collections;
using UnityEngine;

public class CircularElevator : MonoBehaviour
{
    [Header("movement points")]
    [SerializeField] private Transform bottomPoint;
    [SerializeField] private Transform topPoint;

    [Header("Settings")]
    [SerializeField] private float elevatorSpeed = 2f;
    [SerializeField] private float raiseDelay = 0.5f;
    [SerializeField] private float lowerDelay = 1f;

    [Header("Player")]
    [SerializeField] private string playerTag = "Player";

    [Header("Audio")]
    [SerializeField] private AudioSource elevatorAudio;

    private CharacterController currentPlayer;

    private MeshCollider platformCollider;
    private Rigidbody rb;

    private Coroutine elevatorRoutine;

    private Vector3 previousPosition;

    private bool isAtTop;
    private bool isMoving;
    private bool canActivate = true;

    private void Awake()
    {
        platformCollider = GetComponent<MeshCollider>();
        rb = GetComponent<Rigidbody>();

        platformCollider.isTrigger = false;
    }

    private void Start()
    {
        if (bottomPoint == null || topPoint == null)
        {
            enabled = false;
            return;
        }

        rb.position = bottomPoint.position;

        previousPosition = transform.position;
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag(playerTag))
            return;

        CharacterController controller = other.GetComponent<CharacterController>();

        if (controller == null)
            return;

        if (!IsStandingOnPlatform(controller))
        {
            if (currentPlayer == controller && !isMoving)
            {
                currentPlayer = null;
                canActivate = true;
            }

            return;
        }

        if (currentPlayer == controller)
            return;

        if (!canActivate || isMoving)
            return;

        currentPlayer = controller;
        canActivate = false;

        if (isAtTop)
            StartElevatorRoutine(LowerElevator());
        else
            StartElevatorRoutine(RaiseElevator());
    }

    private void OnTriggerExit(Collider other)
    {
        CharacterController controller = other.GetComponent<CharacterController>();

        if (controller == null)
            controller = other.GetComponentInParent<CharacterController>();

        if (controller == null || currentPlayer != controller)
            return;

        currentPlayer = null;
        canActivate = true;
    }

    private bool IsStandingOnPlatform(CharacterController controller)
    {
        if (controller == null)
            return false;

        Vector3 origin = controller.bounds.center;

        float distance = controller.height * 0.5f + 0.6f;

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return hit.collider == platformCollider;

        return false;
    }

    private IEnumerator RaiseElevator()
    {
        isMoving = true;

        yield return new WaitForSeconds(raiseDelay);

        if (currentPlayer == null)
        {
            isMoving = false;
            canActivate = true;
            elevatorRoutine = null;
            yield break;
        }

        elevatorAudio.Play();

        while (Vector3.Distance(rb.position, topPoint.position) > 0.01f)
        {
            Vector3 nextPosition = Vector3.MoveTowards(rb.position, topPoint.position, elevatorSpeed * Time.fixedDeltaTime);
            rb.MovePosition(nextPosition);

            yield return new WaitForFixedUpdate();
        }

        rb.position = topPoint.position;

        isAtTop = true;
        isMoving = false;
        elevatorRoutine = null;
    }

    private IEnumerator LowerElevator()
    {
        isMoving = true;

        yield return new WaitForSeconds(lowerDelay);

        if (currentPlayer == null)
        {
            isMoving = false;
            canActivate = true;
            elevatorRoutine = null;
            yield break;
        }

        elevatorAudio.Play();

        while (Vector3.Distance(rb.position, bottomPoint.position) > 0.01f)
        {
            Vector3 nextPosition = Vector3.MoveTowards(rb.position, bottomPoint.position, elevatorSpeed * Time.fixedDeltaTime);
            rb.MovePosition(nextPosition);

            yield return new WaitForFixedUpdate();
        }

        rb.position = bottomPoint.position;

        isAtTop = false;
        isMoving = false;
        elevatorRoutine = null;
    }

    private void StartElevatorRoutine(IEnumerator routine)
    {
        if (elevatorRoutine != null)
            StopCoroutine(elevatorRoutine);

        elevatorRoutine = StartCoroutine(routine);
    }

    private void LateUpdate()
    {
        Vector3 platformDelta = transform.position - previousPosition;

        if (currentPlayer != null && currentPlayer.enabled)
            currentPlayer.Move(platformDelta);

        previousPosition = transform.position;
    }
}
