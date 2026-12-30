using UnityEngine;

// The two faces of a bulkhead can meet at an angle. Trim each rectangular
// part at the jamb while the leaf slides, keeping its leading edge intact.
[RequireComponent(typeof(BoxCollider))]
public sealed class SlidingDoorReveal : MonoBehaviour
{
    readonly struct Section
    {
        public readonly Vector3 position, size;
        public readonly MeshRenderer renderer;

        public Section(MeshRenderer part)
        {
            renderer = part;
            position = part.transform.localPosition;
            size = part.transform.localScale;
        }
    }

    Section[] sections;
    BoxCollider panel;
    Vector3 centre, dimensions;
    float side, jamb, previous;

    void Awake()
    {
        panel = GetComponent<BoxCollider>();
        centre = panel.center;
        dimensions = panel.size;
        previous = transform.localPosition.x;
        side = Mathf.Sign(previous);
        jamb = Mathf.Abs(previous) + dimensions.x * .5f;
        sections = System.Array.ConvertAll(GetComponentsInChildren<MeshRenderer>(), part => new Section(part));
    }

    void LateUpdate()
    {
        float x = transform.localPosition.x;
        if (x == previous) return;
        previous = x;
        float limit = jamb - side * x;
        float Cut(Vector3 origin, Vector3 size) =>
            Mathf.Clamp(side * origin.x + size.x * .5f - limit, 0, size.x);

        foreach (var section in sections)
        {
            var part = section.renderer;
            float cut = Cut(section.position, section.size);
            part.enabled = cut < section.size.x;
            if (!part.enabled) continue;
            part.transform.localScale = section.size - Vector3.right * cut;
            part.transform.localPosition = section.position - Vector3.right * (side * cut * .5f);
        }

        float hidden = Cut(centre, dimensions);
        panel.enabled = hidden < dimensions.x;
        if (!panel.enabled) return;
        panel.size = dimensions - Vector3.right * hidden;
        panel.center = centre - Vector3.right * (side * hidden * .5f);
    }
}
