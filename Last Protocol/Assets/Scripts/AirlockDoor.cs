using TMPro;
using UnityEngine;

public sealed class AirlockDoor : MonoBehaviour
{
    [SerializeField] Transform port, starboard, terminal;
    Transform player;
    Vector3 leftClosed, rightClosed;
    TMP_Text status;
    float travel, holdUntil;

    void Start()
    {
        leftClosed = port.localPosition;
        rightClosed = starboard.localPosition;
        var panel = DeckUI.Box(terminal, "Inner door status", 0, 0, 490, 95);
        panel.localPosition = new Vector3(.298f, 1.714f, -.204f);
        panel.localScale = Vector3.one * .0005f;
        panel.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        status = DeckUI.Label(panel, "Закрыта", 0, 0, 490, 95, 60, DeckUI.Theme.mint);
    }

    void Update()
    {
        if (!player)
        {
            var controller = FindAnyObjectByType<PlayerController>();
            if (!controller) return;
            player = controller.transform;
        }

        var p = transform.InverseTransformPoint(player.position);
        var offset = p - (leftClosed + rightClosed) * .5f;
        if (p.y > -.6f && p.y < 3.6f && Mathf.Abs(offset.x) < 1.32f && Mathf.Abs(offset.z) < 2.15f)
            holdUntil = Time.time + .85f;

        bool opening = Time.time < holdUntil;
        float next = Mathf.MoveTowards(travel, opening ? 1f : 0f, Time.deltaTime * (opening ? 4.5f : 2f));
        if (next == travel) return;
        travel = next;
        var slide = Vector3.right * (.815f * Mathf.SmoothStep(0f, 1f, travel));
        port.localPosition = leftClosed - slide;
        starboard.localPosition = rightClosed + slide;
        status.text = travel == 1f ? "Открыта" : travel == 0f ? "Закрыта" : "Ход";
    }
}
