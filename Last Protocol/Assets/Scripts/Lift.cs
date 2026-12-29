using UnityEngine;

public class CircularElevator : MonoBehaviour
{
    [SerializeField] Transform lowerPoint, bottomPoint, topPoint;
    [SerializeField] float elevatorSpeed = 2f;
    [SerializeField] AudioSource elevatorAudio;

    Rigidbody platform;
    PlayerController player;
    CharacterController body;
    LiftButton[] buttons;
    Vector3 passengerOffset;
    int deck = 1, destination;
    bool moving;

    Vector3 Stop(int index) => (index == 0 ? lowerPoint : index == 1 ? bottomPoint : topPoint).position;

    void Start()
    {
        platform = GetComponent<Rigidbody>();
        player = FindAnyObjectByType<PlayerController>();
        body = player.GetComponent<CharacterController>();
        buttons = GetComponentsInChildren<LiftButton>();
        platform.position = Stop(deck);
        UpdateButtons();
    }

    public bool CanMove(int direction) => !moving && deck + direction >= 0 && deck + direction <= 2;

    public bool OnBoard()
    {
        if (!body || !body.enabled || !body.isGrounded) return false;
        var center = body.bounds.center;
        var offset = center - platform.position;
        offset.y = 0;
        return offset.magnitude + body.radius <= 1.36f &&
            Physics.Raycast(center, Vector3.down, out var hit, body.height / 2 + .2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.rigidbody == platform;
    }

    public void Travel(int direction)
    {
        if (!CanMove(direction) || !OnBoard()) return;
        destination = deck + direction;
        passengerOffset = body.transform.position - platform.position;
        moving = player.RidingLift = true;
        UpdateButtons();
        if (elevatorAudio) elevatorAudio.Play();
    }

    void UpdateButtons()
    {
        foreach (var button in buttons) button.Refresh();
    }

    void FixedUpdate()
    {
        if (!moving) return;
        Vector3 target = Stop(destination);
        if (platform.position != target)
        {
            platform.MovePosition(Vector3.MoveTowards(platform.position, target, elevatorSpeed * Time.fixedDeltaTime));
            return;
        }
        platform.position = target;
        body.transform.position = target + passengerOffset;
        deck = destination;
        moving = player.RidingLift = false;
        UpdateButtons();
        if (elevatorAudio) elevatorAudio.Stop();
    }

    void LateUpdate()
    {
        // Follow the interpolated platform, including while the inventory is open.
        if (moving) body.transform.position = transform.position + passengerOffset;
    }
}
