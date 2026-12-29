using UnityEngine;

public sealed class AirlockDoor : MonoBehaviour
{
    [SerializeField] Transform port, starboard, terminal;
    Transform player;
    Vector3 leftClosed, rightClosed;
    RectTransform leftIcon, rightIcon;
    float travel, holdUntil;

    void Start()
    {
        leftClosed = port.localPosition;
        rightClosed = starboard.localPosition;
        var panel = DeckUI.Box(terminal, "Door diagram", 0, 0, 1080, 500);
        panel.localPosition = new Vector3(.129f, 1.63f, -.205f);
        panel.localScale = Vector3.one * .0005f;
        panel.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        Color mint = new Color32(130, 248, 204, 255);
        Color rail = new Color32(72, 152, 135, 255);
        foreach (int side in new[] { -1, 1 })
        {
            DeckUI.Panel(panel, "Rail", 0, side * 197, 1040, 8, rail);
            DeckUI.Panel(panel, "Frame", side * 242, 0, 8, 390, rail);
        }
        leftIcon = DeckUI.Panel(panel, "Port", -116, 0, 220, 346, mint);
        rightIcon = DeckUI.Panel(panel, "Starboard", 116, 0, 220, 346, mint);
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
        float offsetPixels = 116f + 242f * slide.x / .815f;
        leftIcon.anchoredPosition = Vector2.left * offsetPixels;
        rightIcon.anchoredPosition = Vector2.right * offsetPixels;
    }
}
