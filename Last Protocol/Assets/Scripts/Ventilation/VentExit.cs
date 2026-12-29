using System.Collections;
using UnityEngine;

public sealed class VentExit : MonoBehaviour, IInteractable
{
    VentCover entrance;
    public bool Open { get; private set; }
    public bool CanKick => entrance.Removed && !Open &&
        entrance.transform.parent.InverseTransformPoint(entrance.player.transform.position).z > 2.015f &&
        transform.InverseTransformPoint(entrance.player.transform.position).z < 0;

    public static void Install(VentCover gate, Transform template)
    {
        var frame = new GameObject("Hall grille").transform;
        frame.SetParent(gate.transform.parent, false);
        // Follow the tangent of the curved hall wall, recessed inside the opening.
        frame.localPosition = new Vector3(0, .4f, 3.692f);
        frame.localRotation = Quaternion.Euler(0, 40, 0);
        var grille = Instantiate(template, frame, false);
        grille.localScale = new Vector3(1.18f, 1, 1);
        foreach (Transform part in grille)
            if (part.name == "Screw") Destroy(part.gameObject);
        frame.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.35f, .8f, .09f);
        frame.gameObject.AddComponent<VentExit>().entrance = gate;
    }

    public void Interact()
    {
        if (!CanKick) return;
        Open = true;
        StartCoroutine(Kick());
    }

    IEnumerator Kick()
    {
        var start = transform.position;
        for (float t = 0; t < .09f; t += Time.deltaTime)
        {
            transform.position = start - transform.forward * (.025f * Mathf.Sin(Mathf.PI * t / .09f));
            yield return null;
        }
        transform.position = start;
        GetComponent<BoxCollider>().enabled = false;
        yield return Fall(transform, true);
    }

    // Rotate about the lower edge, then settle on the floor. No loose rigidbody in the crawl path.
    public static IEnumerator Fall(Transform panel, bool kicked)
    {
        var start = panel.position;
        var rotation = panel.rotation;
        float sign = kicked ? 1 : -1;
        var outward = panel.forward * sign;
        float travel = kicked ? .72f : .28f;
        var bottom = start - Vector3.up * .395f;
        float floor = bottom.y - .12f;
        if (Physics.Raycast(bottom + outward * (travel + .395f) + Vector3.up * .12f,
                Vector3.down, out var hit, .6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            floor = hit.point.y;
        float rest = floor + (kicked ? .02f : .08f);
        float duration = kicked ? .41f : .58f;
        void Pose(float slide, float tilt, float drop)
        {
            var edge = bottom + outward * (travel * slide);
            edge.y = Mathf.Lerp(bottom.y, rest, drop);
            var turn = rotation * Quaternion.Euler(sign * tilt, 0, 0);
            panel.SetPositionAndRotation(edge + turn * Vector3.up * .395f, turn);
        }
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float u = t / duration;
            Pose(u * (2 - u), 90 * (kicked ? u : u * (.22f + .78f * u)), u * u);
            yield return null;
        }
        for (float t = 0; t < .18f; t += Time.deltaTime)
        {
            float u = t / .18f;
            Pose(1, 90 - 5 * 4 * u * (1 - u), 1);
            yield return null;
        }
        Pose(1, 90, 1);
    }
}
